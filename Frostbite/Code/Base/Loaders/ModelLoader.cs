namespace Frostbite;

internal sealed class ModelLoader( NativeAsset meshResource, NativeAsset meshEbx, NativeAsset physicsResource ) : ResourceLoader<GameMount>
{
	protected override object Load()
	{
		var rawBytes = Host.Data.ReadAsset( meshResource );
		var meshSet = MeshSetResource.Read( rawBytes, ( guid, required ) =>
		{
			var chunk = Host.Data.FindChunk( guid );
			return chunk is null ? null : Host.Data.ReadAsset( chunk );
		} );

		EbxDocument ebxDoc = null;
		if ( meshEbx is not null )
		{
			try { ebxDoc = EbxDocument.Read( Host.Data.ReadAsset( meshEbx ) ); } catch { }
		}

		var builder = Model.Builder.WithName( Path );
		bool isSkinned = meshSet.Kind == FrostbiteMeshKind.Skinned &&
			meshSet.Sections.Any( s => s.BoneIndices is not null && s.BoneWeights is not null );

		SkeletonResource skeleton = null;
		Dictionary<ushort, byte> boneRemap = null;
		int finalBoneCount = 0;

		if ( isSkinned )
		{
			skeleton = Host.ResolveSkeletonForMesh( meshResource.Name, ebxDoc );
			if ( skeleton is not null && skeleton.Bones.Count > 0 )
			{
				// s&box supports up to 256 bones in Byte4 BlendIndices; if skeleton > 255 bones,
				// remap only the bones actually referenced by this mesh (+ their ancestors) cleanly!
				if ( skeleton.Bones.Count <= 255 )
				{
					foreach ( var b in skeleton.Bones )
					{
						var parentName = b.Parent >= 0 ? skeleton.Bones[b.Parent].Name : null;
						builder.AddBone( b.Name, b.ModelPose.Position, b.ModelPose.Rotation, parentName );
					}
					finalBoneCount = skeleton.Bones.Count;
				}
				else
				{
					var needed = new SortedSet<int> { 0 };
					foreach ( var sec in meshSet.Sections )
					{
						if ( sec.BoneIndices is null || sec.BoneWeights is null ) continue;
						for ( int i = 0; i < sec.BoneIndices.Length; i++ )
						{
							if ( sec.BoneWeights[i] == 0 ) continue;
							int b = sec.BoneIndices[i];
							while ( b >= 0 && b < skeleton.Bones.Count && needed.Add( b ) )
								b = skeleton.Bones[b].Parent;
						}
					}

					boneRemap = new Dictionary<ushort, byte>( needed.Count );
					var addedNames = new Dictionary<int, string>( needed.Count );
					foreach ( int origIdx in needed )
					{
						if ( finalBoneCount >= 255 ) break;
						var b = skeleton.Bones[origIdx];
						string parentName = b.Parent >= 0 && addedNames.TryGetValue( b.Parent, out var pn ) ? pn : null;
						builder.AddBone( b.Name, b.ModelPose.Position, b.ModelPose.Rotation, parentName );
						boneRemap[(ushort)origIdx] = (byte)finalBoneCount;
						addedNames[origIdx] = b.Name;
						finalBoneCount++;
					}
				}
			}
			else
			{
				// Fallback flat skeleton when no SkeletonAsset is linked
				int maxBone = Math.Clamp( meshSet.BoneCount, 1, 255 );
				for ( int b = 0; b < maxBone; b++ )
					builder.AddBone( b == 0 ? "root" : $"bone_{b}", Vector3.Zero, Rotation.Identity, b == 0 ? null : "root" );
				finalBoneCount = maxBone;
			}
		}

		// Attach animations for skinned character / skateboard models (Phase 4)
		if ( isSkinned && skeleton is not null )
		{
			Host.AttachAnimations( builder, meshResource.Name, skeleton, boneRemap, finalBoneCount );
		}

		int addedMeshes = 0;
		var allCollisionPoints = new List<Vector3>();

		foreach ( var section in meshSet.Sections )
		{
			if ( section.DepthOnly || section.ShadowOnly || section.Indices.Length < 3 ) continue;

			var matData = Host.Materials.Resolve( meshResource, section.MaterialKey, section.Name, ebxDoc );
			var material = Host.GetOrCreateMaterial( matData );

			var mesh = new Mesh( material );
			if ( isSkinned && section.BoneIndices is not null )
			{
				var verts = Geometry.BuildSkinnedVertices( section, finalBoneCount, boneRemap );
				mesh.Bounds = Geometry.ComputeBounds( verts );
				mesh.CreateVertexBuffer( verts.Length, verts );
				if ( allCollisionPoints.Count < 8192 )
					for ( int i = 0; i < verts.Length; i += Math.Max( 1, verts.Length / 256 ) )
						allCollisionPoints.Add( verts[i].Position );
			}
			else
			{
				var verts = Geometry.BuildRigidVertices( section );
				mesh.Bounds = Geometry.ComputeBounds( verts );
				mesh.CreateVertexBuffer( verts.Length, verts );
				if ( allCollisionPoints.Count < 8192 )
					for ( int i = 0; i < verts.Length; i += Math.Max( 1, verts.Length / 256 ) )
						allCollisionPoints.Add( verts[i].Position );
			}
			mesh.CreateIndexBuffer( section.Indices.Length, section.Indices );
			builder.AddMesh( mesh );
			addedMeshes++;
		}

		if ( addedMeshes == 0 )
		{
			// Retry without depth-only filtering if every section was depth/shadow only
			foreach ( var section in meshSet.Sections )
			{
				if ( section.Indices.Length < 3 ) continue;
				var matData = Host.Materials.Resolve( meshResource, section.MaterialKey, section.Name, ebxDoc );
				var material = Host.GetOrCreateMaterial( matData );
				var verts = Geometry.BuildRigidVertices( section );
				var mesh = new Mesh( material ) { Bounds = Geometry.ComputeBounds( verts ) };
				mesh.CreateVertexBuffer( verts.Length, verts );
				mesh.CreateIndexBuffer( section.Indices.Length, section.Indices );
				builder.AddMesh( mesh );
				addedMeshes++;
			}
		}

		// Add physics collision: prefer native PhysicsResource if available, else convex hull / bounds
		bool addedPhysics = false;
		if ( !isSkinned && physicsResource is not null )
		{
			try
			{
				var phys = PhysicsResource.TryRead( Host.Data.ReadAsset( physicsResource ) );
				if ( phys is not null && phys.Parts.Count > 0 )
				{
					var body = builder.AddBody( phys.IsDynamic ? 50f : 0f, Surface.FindByName( "default" ) );
					foreach ( var part in phys.Parts )
					{
						var transformed = new Vector3[part.Vertices.Length];
						for ( int i = 0; i < part.Vertices.Length; i++ )
							transformed[i] = part.Transform.PointToWorld( part.Vertices[i] );
						if ( phys.IsDynamic )
							body.AddHull( transformed );
						else
						{
							var uintIndices = new uint[part.Indices.Length];
							for ( int i = 0; i < part.Indices.Length; i++ ) uintIndices[i] = (uint)part.Indices[i];
							body.AddMesh( transformed, uintIndices, default );
						}
					}
					addedPhysics = true;
				}
			}
			catch { }
		}

		if ( !addedPhysics && allCollisionPoints.Count >= 4 )
		{
			var bMin = Space.Position( meshSet.BoundsMin );
			var bMax = Space.Position( meshSet.BoundsMax );
			var lo = Vector3.Min( bMin, bMax );
			var hi = Vector3.Max( bMin, bMax );
			var size = hi - lo;
			if ( size.x > 0.5f && size.y > 0.5f && size.z > 0.5f )
			{
				var body = builder.AddBody( isSkinned ? 70f : 25f, Surface.FindByName( "default" ) );
				body.AddHull( allCollisionPoints.ToArray() );
			}
		}

		return builder.Create();
	}
}
