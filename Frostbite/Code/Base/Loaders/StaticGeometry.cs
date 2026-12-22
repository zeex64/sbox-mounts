using System.Runtime.InteropServices;

namespace Frostbite;

/// <summary>
/// Batches static level geometry by material using AggregateRenderer for high-performance rendering of large Frostbite maps,
/// and builds a static PhysicsGroupDescription for world collision.
/// </summary>
internal sealed class StaticGeometry
{
	public sealed record Part( FrostbiteVertex[] Vertices, int[] Indices, BBox Bounds );

	readonly record struct Fragment( Part Part, Transform Transform )
	{
		public bool IsMirrored => Transform.Scale.x * Transform.Scale.y * Transform.Scale.z < 0;
		public BBox Bounds => Part.Bounds.Transform( Transform );
	}

	readonly Dictionary<(Material Material, bool Shadows), List<Fragment>> batches = [];
	readonly List<(Vector3[] Verts, uint[] Indices)> collisionMeshes = [];

	public int FragmentCount { get; private set; }

	public void Add( Part part, Transform transform, Material material, bool shadows = true )
	{
		if ( material is null || part is null || part.Indices.Length < 3 ) return;
		if ( !batches.TryGetValue( (material, shadows), out var list ) )
			batches[(material, shadows)] = list = [];
		list.Add( new Fragment( part, transform ) );
		FragmentCount++;
	}

	public void AddCollisionMesh( Vector3[] localVerts, int[] indices, Transform transform )
	{
		if ( localVerts is null || indices is null || indices.Length < 3 ) return;
		var world = new Vector3[localVerts.Length];
		for ( int i = 0; i < localVerts.Length; i++ )
			world[i] = transform.PointToWorld( localVerts[i] );

		bool mirrored = transform.Scale.x * transform.Scale.y * transform.Scale.z < 0;
		var uIndices = new uint[indices.Length];
		if ( mirrored )
		{
			for ( int i = 0; i + 2 < indices.Length; i += 3 )
			{
				uIndices[i] = (uint)indices[i];
				uIndices[i + 1] = (uint)indices[i + 2];
				uIndices[i + 2] = (uint)indices[i + 1];
			}
		}
		else
		{
			for ( int i = 0; i < indices.Length; i++ )
				uIndices[i] = (uint)indices[i];
		}

		collisionMeshes.Add( (world, uIndices) );
	}

	public List<PhysicsGroupDescription> CreatePhysics( GameObject parent, string baseName )
	{
		var groups = new List<PhysicsGroupDescription>();
		if ( collisionMeshes.Count == 0 ) return groups;

		var surface = Surface.FindByName( "concrete" ) ?? Surface.FindByName( "default" );
		const int maxTrianglesPerGroup = 40_000;

		var body = new PhysicsBodyBuilder { Surface = surface, Mass = 1000 };
		int triCount = 0;

		void Flush()
		{
			if ( triCount == 0 ) return;
			var desc = PhysicsGroupDescription.Create( $"{baseName}/world_{groups.Count}.vphys", [body], [surface] );
			if ( desc is not null )
			{
				var go = new GameObject( true, $"Collision {groups.Count}" ) { Parent = parent, IsStatic = true };
				go.Tags.Add( "world" );
				var collider = go.AddComponent<PhysicsCollider>();
				collider.Physics = desc;
				collider.Static = true;
				groups.Add( desc );
			}
			body = new PhysicsBodyBuilder { Surface = surface, Mass = 1000 };
			triCount = 0;
		}

		foreach ( var (verts, indices) in collisionMeshes )
		{
			int tris = indices.Length / 3;
			if ( triCount > 0 && triCount + tris > maxTrianglesPerGroup )
				Flush();
			body.AddMesh( verts, indices, default );
			triCount += tris;
		}

		Flush();
		return groups;
	}

	public List<Model> Build( GameObject parent, string path )
	{
		const int maxUniqueVertsPerBatch = 180_000;
		const int maxUniqueIndicesPerBatch = 450_000;
		int maxFragsPerBatch = Math.Min( AggregateRenderer.MaxFragments, 1024 );

		var models = new List<Model>();
		foreach ( var ((material, shadows), fragments) in batches )
		{
			if ( material.GetFeature( "F_TRANSLUCENT" ) != 0 )
			{
				models.AddRange( BuildTranslucentMerged( parent, $"{path}/translucent_{models.Count}", material, shadows, fragments ) );
				continue;
			}

			var chunk = new List<Fragment>();
			var seenParts = new HashSet<Part>( ReferenceEqualityComparer.Instance );
			var seenIdxKeys = new HashSet<(Part, bool)>();
			int uniqueVerts = 0;
			int uniqueIndices = 0;

			void FlushBatch()
			{
				if ( chunk.Count == 0 ) return;
				models.Add( BuildBatch( parent, $"{path}/static_{models.Count}", material, shadows, chunk.ToArray() ) );
				chunk.Clear();
				seenParts.Clear();
				seenIdxKeys.Clear();
				uniqueVerts = 0;
				uniqueIndices = 0;
			}

			foreach ( var frag in fragments )
			{
				int addV = seenParts.Contains( frag.Part ) ? 0 : frag.Part.Vertices.Length;
				int addI = seenIdxKeys.Contains( (frag.Part, frag.IsMirrored) ) ? 0 : frag.Part.Indices.Length;
				if ( chunk.Count > 0 && (chunk.Count >= maxFragsPerBatch || uniqueVerts + addV > maxUniqueVertsPerBatch || uniqueIndices + addI > maxUniqueIndicesPerBatch) )
					FlushBatch();

				chunk.Add( frag );
				if ( seenParts.Add( frag.Part ) ) uniqueVerts += frag.Part.Vertices.Length;
				if ( seenIdxKeys.Add( (frag.Part, frag.IsMirrored) ) ) uniqueIndices += frag.Part.Indices.Length;
			}
			FlushBatch();
		}
		return models;
	}

	static List<Model> BuildTranslucentMerged( GameObject parent, string baseName, Material material, bool shadows, List<Fragment> fragments )
	{
		const int maxVertsPerChunk = 150_000;
		var result = new List<Model>();
		var vertices = new List<FrostbiteVertex>();
		var indices = new List<int>();

		void Flush()
		{
			if ( indices.Count < 3 ) return;
			var bounds = Geometry.ComputeBounds( CollectionsMarshal.AsSpan( vertices ) );
			var mesh = new Mesh( material ) { Bounds = bounds };
			mesh.CreateVertexBuffer( vertices.Count, vertices );
			mesh.CreateIndexBuffer( indices.Count, indices );
			var model = Model.Builder.WithName( $"{baseName}_{result.Count}" ).WithViewBounds( bounds ).AddMesh( mesh ).Create();
			var go = new GameObject( false, "Translucent geometry" ) { Parent = parent, IsStatic = true };
			go.Tags.Add( "world" );
			var renderer = go.AddComponent<ModelRenderer>();
			renderer.Model = model;
			renderer.RenderType = shadows ? ModelRenderer.ShadowRenderType.On : ModelRenderer.ShadowRenderType.Off;
			go.Enabled = true;
			result.Add( model );
			vertices.Clear();
			indices.Clear();
		}

		foreach ( var fragment in fragments )
		{
			var part = fragment.Part;
			if ( vertices.Count > 0 && vertices.Count + part.Vertices.Length > maxVertsPerChunk )
				Flush();

			int firstVert = vertices.Count;
			var tf = fragment.Transform;
			bool mirrored = fragment.IsMirrored;
			foreach ( var v in part.Vertices )
			{
				var pos = tf.PointToWorld( v.Position );
				var nrm = tf.NormalToWorld( v.Normal ).Normal;
				var td = tf.NormalToWorld( new Vector3( v.Tangent.x, v.Tangent.y, v.Tangent.z ) ).Normal;
				vertices.Add( new FrostbiteVertex
				{
					Position = pos,
					Normal = nrm,
					Tangent = new Vector4( td.x, td.y, td.z, v.Tangent.w ),
					TexCoord = v.TexCoord,
					Color = v.Color
				} );
			}

			int firstIdx = indices.Count;
			for ( int i = 0; i < part.Indices.Length; i++ )
				indices.Add( part.Indices[i] + firstVert );
			if ( mirrored )
				Geometry.FlipWinding( CollectionsMarshal.AsSpan( indices )[firstIdx..] );
		}

		Flush();
		return result;
	}

	static Model BuildBatch( GameObject parent, string name, Material material, bool shadows, Fragment[] batch )
	{
		var vertices = new List<FrostbiteVertex>();
		var indices = new List<int>();
		var firstVertices = new Dictionary<Part, int>( ReferenceEqualityComparer.Instance );
		var firstIndices = new Dictionary<(int FirstVertex, bool Mirrored), int>();
		var bounds = batch[0].Bounds;

		foreach ( var fragment in batch )
		{
			bounds = bounds.AddBBox( fragment.Bounds );
			if ( firstVertices.TryAdd( fragment.Part, vertices.Count ) )
				vertices.AddRange( fragment.Part.Vertices );
			if ( !firstIndices.TryAdd( (firstVertices[fragment.Part], fragment.IsMirrored), indices.Count ) )
				continue;
			int first = indices.Count;
			indices.AddRange( fragment.Part.Indices );
			if ( fragment.IsMirrored )
				Geometry.FlipWinding( CollectionsMarshal.AsSpan( indices )[first..] );
		}

		var mesh = new Mesh( material ) { Bounds = bounds };
		mesh.CreateVertexBuffer( vertices.Count, vertices );
		mesh.CreateIndexBuffer( indices.Count, indices );
		mesh.SetVertexRange( 0, batch[0].Part.Vertices.Length );
		mesh.SetIndexRange( 0, batch[0].Part.Indices.Length );

		for ( int i = 1; i < batch.Length; i++ )
		{
			var fragment = batch[i];
			int firstVertex = firstVertices[fragment.Part];
			mesh.AddSubMesh( material, firstIndices[(firstVertex, fragment.IsMirrored)], fragment.Part.Indices.Length, firstVertex, fragment.Part.Vertices.Length );
		}

		var model = Model.Builder.WithName( name ).WithViewBounds( bounds ).AddMesh( mesh ).Create();
		var go = new GameObject( false, "Static geometry" ) { Parent = parent, IsStatic = true };
		go.Tags.Add( "world" );
		var renderer = go.AddComponent<AggregateRenderer>();
		renderer.Model = model;
		renderer.Fragments = [.. batch.Select( f => new AggregateFragmentInfo( f.Part.Bounds ) { LocalTransform = f.Transform } )];
		renderer.RenderType = shadows ? ModelRenderer.ShadowRenderType.On : ModelRenderer.ShadowRenderType.Off;
		go.Enabled = true;
		return model;
	}
}
