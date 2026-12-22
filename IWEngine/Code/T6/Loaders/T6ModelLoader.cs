using IWEngine.Formats;
using IWEngine.T6;
using IWEngine.Zone;

namespace IWEngine.T6.Loaders;

/// <summary>
/// Parses Treyarch T6 (Black Ops II) <c>XModel</c> assets (geometry, normals, tangents, UVs,
/// vertex colors, bone hierarchy, 1..4-bone skin weights, and collision) into s&amp;box <see cref="Model"/>s.
/// </summary>
internal sealed class T6ModelLoader
{
	const int SizeOfDObjSkelMat = 64;

	public struct IwStaticVertex
	{
		[VertexLayout.Position] public Vector3 Position;
		[VertexLayout.Normal] public Vector3 Normal;
		[VertexLayout.Tangent] public Vector4 Tangent;
		[VertexLayout.TexCoord] public Vector2 TexCoord;
		[VertexLayout.Color] public Color32 Color;
	}

	public struct IwSkinnedVertex
	{
		[VertexLayout.Position] public Vector3 Position;
		[VertexLayout.Normal] public Vector3 Normal;
		[VertexLayout.Tangent] public Vector4 Tangent;
		[VertexLayout.TexCoord] public Vector2 TexCoord;
		[VertexLayout.Color] public Color32 Color;
		[VertexLayout.BlendIndices] public Color32 BlendIndices;
		[VertexLayout.BlendWeight] public Color32 BlendWeights;
	}

	public sealed class BoneInfo
	{
		public string Name { get; init; }
		public int ParentIndex { get; init; }
		public Vector3 LocalPosition { get; init; }
		public Rotation LocalRotation { get; init; }
		public Vector3 GlobalPosition { get; init; }
		public Rotation GlobalRotation { get; init; }
	}

	public sealed class SurfaceData
	{
		public ZonePtr MaterialPtr { get; init; }
		public string MaterialName { get; init; }
		public IwSkinnedVertex[] Vertices { get; init; }
		public int[] Indices { get; init; }
		public bool HasSkinning { get; init; }
	}

	public sealed class ParsedModel
	{
		public string Name { get; init; }
		public BBox Bounds { get; init; }
		public List<BoneInfo> Bones { get; init; } = [];
		public List<SurfaceData> Surfaces { get; init; } = [];
		public bool IsSkinned { get; init; }
	}

	readonly T6MaterialLoader _materials;
	readonly Dictionary<string, Model> _modelCache = new( StringComparer.OrdinalIgnoreCase );
	readonly Dictionary<string, ParsedModel> _parsedCache = new( StringComparer.OrdinalIgnoreCase );
	readonly object _lock = new();

	public T6ModelLoader( T6MaterialLoader materials )
	{
		_materials = materials;
	}

	public bool TryGetParsed( string name, out ParsedModel parsed )
	{
		lock ( _lock )
			return _parsedCache.TryGetValue( name, out parsed );
	}

	public static ParsedModel ParseModel( ZoneMemory mem, ZonePtr modelPtr )
	{
		if ( modelPtr.IsNull )
			return null;

		string name = mem.ReadStringField( modelPtr, T6Offsets.XModel.name ) ?? $"xmodel_{modelPtr.Block}_{modelPtr.Offset:x}";
		int numBones = mem.ReadByte( modelPtr, T6Offsets.XModel.numBones );
		int numRootBones = mem.ReadByte( modelPtr, T6Offsets.XModel.numRootBones );
		int numLods = mem.ReadInt16( modelPtr, T6Offsets.XModel.numLods );
		var boneNamesPtr = mem.ReadPtr( modelPtr, T6Offsets.XModel.boneNames );
		var parentListPtr = mem.ReadPtr( modelPtr, T6Offsets.XModel.parentList );
		var quatsPtr = mem.ReadPtr( modelPtr, T6Offsets.XModel.quats );
		var transPtr = mem.ReadPtr( modelPtr, T6Offsets.XModel.trans );
		var baseMatPtr = mem.ReadPtr( modelPtr, T6Offsets.XModel.baseMat );
		var surfsPtr = mem.ReadPtr( modelPtr, T6Offsets.XModel.surfs );
		var matHandlesPtr = mem.ReadPtr( modelPtr, T6Offsets.XModel.materialHandles );

		var mins = new Vector3(
			mem.ReadSingle( modelPtr, T6Offsets.XModel.mins + 0 ),
			mem.ReadSingle( modelPtr, T6Offsets.XModel.mins + 4 ),
			mem.ReadSingle( modelPtr, T6Offsets.XModel.mins + 8 ) );
		var maxs = new Vector3(
			mem.ReadSingle( modelPtr, T6Offsets.XModel.maxs + 0 ),
			mem.ReadSingle( modelPtr, T6Offsets.XModel.maxs + 4 ),
			mem.ReadSingle( modelPtr, T6Offsets.XModel.maxs + 8 ) );

		var bones = new List<BoneInfo>( numBones );
		for ( int b = 0; b < numBones; b++ )
		{
			string bName = $"bone_{b}";
			if ( !boneNamesPtr.IsNull )
			{
				ushort ssIdx = mem.ReadUInt16( boneNamesPtr, b * 2 );
				string s = mem.GetScriptString( ssIdx );
				if ( !string.IsNullOrEmpty( s ) )
					bName = s;
			}

			int parentIdx = -1;
			if ( b >= numRootBones && !parentListPtr.IsNull )
			{
				byte delta = mem.ReadByte( parentListPtr, b - numRootBones );
				int candidate = b - delta;
				if ( candidate >= 0 && candidate < numBones && candidate != b )
					parentIdx = candidate;
			}

			Vector3 globalPos = Vector3.Zero;
			Rotation globalRot = Rotation.Identity;
			if ( !baseMatPtr.IsNull )
			{
				int bmOff = b * 32;
				float qx = mem.ReadSingle( baseMatPtr, bmOff + 0 );
				float qy = mem.ReadSingle( baseMatPtr, bmOff + 4 );
				float qz = mem.ReadSingle( baseMatPtr, bmOff + 8 );
				float qw = mem.ReadSingle( baseMatPtr, bmOff + 12 );
				float qLen = MathF.Sqrt( qx * qx + qy * qy + qz * qz + qw * qw );
				if ( qLen > 1e-5f )
					globalRot = new Rotation( qx / qLen, qy / qLen, qz / qLen, qw / qLen );

				globalPos = new Vector3(
					mem.ReadSingle( baseMatPtr, bmOff + 16 ),
					mem.ReadSingle( baseMatPtr, bmOff + 20 ),
					mem.ReadSingle( baseMatPtr, bmOff + 24 ) );
			}

			Vector3 localPos = Vector3.Zero;
			Rotation localRot = Rotation.Identity;
			if ( !baseMatPtr.IsNull )
			{
				if ( parentIdx >= 0 && parentIdx < bones.Count )
				{
					var parentTx = new Transform( bones[parentIdx].GlobalPosition, bones[parentIdx].GlobalRotation );
					var localTx = parentTx.ToLocal( new Transform( globalPos, globalRot ) );
					localPos = localTx.Position;
					localRot = localTx.Rotation;
				}
				else
				{
					localPos = globalPos;
					localRot = globalRot;
				}
			}
			else if ( b >= numRootBones )
			{
				int rel = b - numRootBones;
				if ( !transPtr.IsNull )
				{
					int tOff = rel * 12;
					localPos = new Vector3(
						mem.ReadSingle( transPtr, tOff + 0 ),
						mem.ReadSingle( transPtr, tOff + 4 ),
						mem.ReadSingle( transPtr, tOff + 8 ) );
				}
				if ( !quatsPtr.IsNull )
				{
					int qOff = rel * 8;
					localRot = T6Packing.UnpackQuat4(
						mem.ReadInt16( quatsPtr, qOff + 0 ),
						mem.ReadInt16( quatsPtr, qOff + 2 ),
						mem.ReadInt16( quatsPtr, qOff + 4 ),
						mem.ReadInt16( quatsPtr, qOff + 6 ) );
				}
			}
			else
			{
				localPos = globalPos;
				localRot = globalRot;
			}

			bones.Add( new BoneInfo
			{
				Name = bName,
				ParentIndex = parentIdx,
				LocalPosition = localPos,
				LocalRotation = localRot,
				GlobalPosition = globalPos,
				GlobalRotation = globalRot,
			} );
		}

		var surfaces = new List<SurfaceData>();
		bool anySkinned = numBones > 1;
		Vector3 calcMin = new( float.MaxValue );
		Vector3 calcMax = new( float.MinValue );

		if ( numLods > 0 && !surfsPtr.IsNull )
		{
			int lodSurfCount = mem.ReadUInt16( modelPtr, T6Offsets.XModel.lodInfo + T6Offsets.XModelLodInfo.numsurfs );
			int lodSurfStart = mem.ReadUInt16( modelPtr, T6Offsets.XModel.lodInfo + T6Offsets.XModelLodInfo.surfIndex );

			for ( int s = 0; s < lodSurfCount; s++ )
			{
				int surfGlobalIdx = lodSurfStart + s;
				var surfPtr = surfsPtr.Add( surfGlobalIdx * T6Offsets.XSurface.Size );

				int vertCount = mem.ReadUInt16( surfPtr, T6Offsets.XSurface.vertCount );
				int triCount = mem.ReadUInt16( surfPtr, T6Offsets.XSurface.triCount );
				var vertsPtr = mem.ReadPtr( surfPtr, T6Offsets.XSurface.verts0 );
				var trisPtr = mem.ReadPtr( surfPtr, T6Offsets.XSurface.triIndices );
				if ( vertCount <= 0 || triCount <= 0 || vertsPtr.IsNull || trisPtr.IsNull )
					continue;

				var matPtr = !matHandlesPtr.IsNull ? mem.ReadPtr( matHandlesPtr, surfGlobalIdx * 4 ) : ZonePtr.Null;
				string matName = !matPtr.IsNull
					? (mem.ReadStringField( matPtr, T6Offsets.Material.info + T6Offsets.MaterialInfo.name ) ?? "")
					: "";

				var verts = new IwSkinnedVertex[vertCount];
				var vSpan = mem.GetSpan( vertsPtr, vertCount * T6Offsets.GfxPackedVertex.Size );
				for ( int v = 0; v < vertCount; v++ )
				{
					int o = v * T6Offsets.GfxPackedVertex.Size;
					var pos = new Vector3(
						BinaryPrimitives.ReadSingleLittleEndian( vSpan.Slice( o + 0, 4 ) ),
						BinaryPrimitives.ReadSingleLittleEndian( vSpan.Slice( o + 4, 4 ) ),
						BinaryPrimitives.ReadSingleLittleEndian( vSpan.Slice( o + 8, 4 ) ) );
					float binormalSign = BinaryPrimitives.ReadSingleLittleEndian( vSpan.Slice( o + 12, 4 ) );
					uint colorPacked = BinaryPrimitives.ReadUInt32LittleEndian( vSpan.Slice( o + 16, 4 ) );
					uint uvPacked = BinaryPrimitives.ReadUInt32LittleEndian( vSpan.Slice( o + 20, 4 ) );
					uint normPacked = BinaryPrimitives.ReadUInt32LittleEndian( vSpan.Slice( o + 24, 4 ) );
					uint tangPacked = BinaryPrimitives.ReadUInt32LittleEndian( vSpan.Slice( o + 28, 4 ) );

					var normal = T6Packing.UnpackUnitVec( normPacked );
					var tangent = T6Packing.UnpackUnitVec( tangPacked );
					var uv = T6Packing.UnpackTexCoords( uvPacked );
					var col = T6Packing.UnpackGfxColor( colorPacked );

					calcMin = Vector3.Min( calcMin, pos );
					calcMax = Vector3.Max( calcMax, pos );

					verts[v] = new IwSkinnedVertex
					{
						Position = pos,
						Normal = normal,
						Tangent = new Vector4( tangent.x, tangent.y, tangent.z, binormalSign >= 0f ? 1f : -1f ),
						TexCoord = uv,
						Color = col,
						BlendIndices = new Color32( 0, 0, 0, 0 ),
						BlendWeights = new Color32( 255, 0, 0, 0 ),
					};
				}

				bool surfHasSkinning = PopulateVertexWeights( mem, surfPtr, verts, Math.Max( 1, numBones ) );
				if ( surfHasSkinning ) anySkinned = true;

				var indices = new int[triCount * 3];
				var tSpan = mem.GetSpan( trisPtr, triCount * 6 );
				for ( int t = 0; t < triCount; t++ )
				{
					int i0 = BinaryPrimitives.ReadUInt16LittleEndian( tSpan.Slice( t * 6 + 0, 2 ) );
					int i1 = BinaryPrimitives.ReadUInt16LittleEndian( tSpan.Slice( t * 6 + 2, 2 ) );
					int i2 = BinaryPrimitives.ReadUInt16LittleEndian( tSpan.Slice( t * 6 + 4, 2 ) );
					if ( i0 >= vertCount || i1 >= vertCount || i2 >= vertCount )
						i0 = i1 = i2 = 0;

					indices[t * 3 + 0] = i0;
					indices[t * 3 + 1] = i2;
					indices[t * 3 + 2] = i1;
				}

				surfaces.Add( new SurfaceData
				{
					MaterialPtr = matPtr,
					MaterialName = matName,
					Vertices = verts,
					Indices = indices,
					HasSkinning = surfHasSkinning,
				} );
			}
		}

		var bbox = calcMin.x <= calcMax.x
			? new BBox( calcMin, calcMax )
			: new BBox( mins, maxs );

		return new ParsedModel
		{
			Name = name,
			Bounds = bbox,
			Bones = bones,
			Surfaces = surfaces,
			IsSkinned = anySkinned && bones.Count > 1,
		};
	}

	static bool PopulateVertexWeights( ZoneMemory mem, ZonePtr surfPtr, IwSkinnedVertex[] verts, int boneCount )
	{
		int vertListCount = mem.ReadByte( surfPtr, T6Offsets.XSurface.vertListCount );
		var vertListPtr = mem.ReadPtr( surfPtr, T6Offsets.XSurface.vertList );
		int handled = 0;
		bool assigned = false;

		if ( !vertListPtr.IsNull && vertListCount > 0 )
		{
			for ( int i = 0; i < vertListCount; i++ )
			{
				var vlPtr = vertListPtr.Add( i * T6Offsets.XRigidVertList.Size );
				ushort boneOff = mem.ReadUInt16( vlPtr, T6Offsets.XRigidVertList.boneOffset );
				ushort count = mem.ReadUInt16( vlPtr, T6Offsets.XRigidVertList.vertCount );
				byte boneIdx = ClampBone( boneOff / SizeOfDObjSkelMat, boneCount );

				for ( int k = 0; k < count && handled < verts.Length; k++, handled++ )
				{
					verts[handled].BlendIndices = new Color32( boneIdx, 0, 0, 0 );
					verts[handled].BlendWeights = new Color32( 255, 0, 0, 0 );
				}
				assigned = true;
			}
		}

		int viOff = T6Offsets.XSurface.vertInfo;
		int c1 = mem.ReadUInt16( surfPtr, viOff + 0 );
		int c2 = mem.ReadUInt16( surfPtr, viOff + 2 );
		int c3 = mem.ReadUInt16( surfPtr, viOff + 4 );
		int c4 = mem.ReadUInt16( surfPtr, viOff + 6 );
		var blendPtr = mem.ReadPtr( surfPtr, viOff + T6Offsets.XSurfaceVertexInfo.vertsBlend );

		if ( !blendPtr.IsNull && (c1 + c2 + c3 + c4) > 0 )
		{
			int off = 0;
			for ( int i = 0; i < c1 && handled < verts.Length; i++, handled++ )
			{
				byte b0 = ClampBone( mem.ReadUInt16( blendPtr, off ) / SizeOfDObjSkelMat, boneCount );
				off += 2;
				verts[handled].BlendIndices = new Color32( b0, 0, 0, 0 );
				verts[handled].BlendWeights = new Color32( 255, 0, 0, 0 );
			}
			for ( int i = 0; i < c2 && handled < verts.Length; i++, handled++ )
			{
				byte b0 = ClampBone( mem.ReadUInt16( blendPtr, off + 0 ) / SizeOfDObjSkelMat, boneCount );
				byte b1 = ClampBone( mem.ReadUInt16( blendPtr, off + 2 ) / SizeOfDObjSkelMat, boneCount );
				float w1 = mem.ReadUInt16( blendPtr, off + 4 ) / 65535f;
				float w0 = Math.Clamp( 1f - w1, 0f, 1f );
				off += 6;
				PackWeights( ref verts[handled], b0, w0, b1, w1, 0, 0f, 0, 0f );
			}
			for ( int i = 0; i < c3 && handled < verts.Length; i++, handled++ )
			{
				byte b0 = ClampBone( mem.ReadUInt16( blendPtr, off + 0 ) / SizeOfDObjSkelMat, boneCount );
				byte b1 = ClampBone( mem.ReadUInt16( blendPtr, off + 2 ) / SizeOfDObjSkelMat, boneCount );
				float w1 = mem.ReadUInt16( blendPtr, off + 4 ) / 65535f;
				byte b2 = ClampBone( mem.ReadUInt16( blendPtr, off + 6 ) / SizeOfDObjSkelMat, boneCount );
				float w2 = mem.ReadUInt16( blendPtr, off + 8 ) / 65535f;
				float w0 = Math.Clamp( 1f - w1 - w2, 0f, 1f );
				off += 10;
				PackWeights( ref verts[handled], b0, w0, b1, w1, b2, w2, 0, 0f );
			}
			for ( int i = 0; i < c4 && handled < verts.Length; i++, handled++ )
			{
				byte b0 = ClampBone( mem.ReadUInt16( blendPtr, off + 0 ) / SizeOfDObjSkelMat, boneCount );
				byte b1 = ClampBone( mem.ReadUInt16( blendPtr, off + 2 ) / SizeOfDObjSkelMat, boneCount );
				float w1 = mem.ReadUInt16( blendPtr, off + 4 ) / 65535f;
				byte b2 = ClampBone( mem.ReadUInt16( blendPtr, off + 6 ) / SizeOfDObjSkelMat, boneCount );
				float w2 = mem.ReadUInt16( blendPtr, off + 8 ) / 65535f;
				byte b3 = ClampBone( mem.ReadUInt16( blendPtr, off + 10 ) / SizeOfDObjSkelMat, boneCount );
				float w3 = mem.ReadUInt16( blendPtr, off + 12 ) / 65535f;
				float w0 = Math.Clamp( 1f - w1 - w2 - w3, 0f, 1f );
				off += 14;
				PackWeights( ref verts[handled], b0, w0, b1, w1, b2, w2, b3, w3 );
			}
			assigned = true;
		}

		return assigned;
	}

	static byte ClampBone( int index, int boneCount )
	{
		if ( index < 0 ) return 0;
		if ( index >= boneCount ) return (byte)Math.Min( boneCount - 1, 255 );
		return (byte)Math.Min( index, 255 );
	}

	static void PackWeights( ref IwSkinnedVertex v, byte b0, float w0, byte b1, float w1, byte b2, float w2, byte b3, float w3 )
	{
		float sum = w0 + w1 + w2 + w3;
		if ( sum < 1e-5f )
		{
			v.BlendIndices = new Color32( b0, 0, 0, 0 );
			v.BlendWeights = new Color32( 255, 0, 0, 0 );
			return;
		}
		float scale = 255f / sum;
		int iw1 = Math.Clamp( (int)MathF.Round( w1 * scale ), 0, 255 );
		int iw2 = Math.Clamp( (int)MathF.Round( w2 * scale ), 0, 255 );
		int iw3 = Math.Clamp( (int)MathF.Round( w3 * scale ), 0, 255 );
		int iw0 = Math.Clamp( 255 - iw1 - iw2 - iw3, 0, 255 );

		v.BlendIndices = new Color32( b0, b1, b2, b3 );
		v.BlendWeights = new Color32( (byte)iw0, (byte)iw1, (byte)iw2, (byte)iw3 );
	}

	public Model LoadModel( ZoneMemory mem, ZonePtr modelPtr, IReadOnlyList<IPakArchive> ipaks, bool withCollision = true, bool forceSkinned = false )
	{
		if ( modelPtr.IsNull )
			return null;

		string name = mem.ReadStringField( modelPtr, T6Offsets.XModel.name ) ?? $"xmodel_{modelPtr.Block}_{modelPtr.Offset:x}";
		string cacheKey = $"{name}|{(withCollision ? 1 : 0)}|{(forceSkinned ? 1 : 0)}";

		lock ( _lock )
		{
			if ( _modelCache.TryGetValue( cacheKey, out var cached ) )
				return cached;
		}

		var parsed = ParseModel( mem, modelPtr );
		if ( parsed == null || parsed.Surfaces.Count == 0 )
			return null;

		lock ( _lock )
			_parsedCache[name] = parsed;

		var model = BuildSboxModel( mem, parsed, ipaks, withCollision, forceSkinned );

		lock ( _lock )
			_modelCache[cacheKey] = model;

		return model;
	}

	Model BuildSboxModel( ZoneMemory mem, ParsedModel parsed, IReadOnlyList<IPakArchive> ipaks, bool withCollision, bool forceSkinned )
	{
		var builder = Model.Builder.WithName( parsed.Name );
		bool skinned = (parsed.IsSkinned || forceSkinned) && parsed.Bones.Count > 0;

		if ( skinned )
		{
			var usedNames = new HashSet<string>( StringComparer.OrdinalIgnoreCase );
			var finalBoneNames = new string[parsed.Bones.Count];
			for ( int i = 0; i < parsed.Bones.Count; i++ )
			{
				string bn = parsed.Bones[i].Name;
				if ( string.IsNullOrWhiteSpace( bn ) ) bn = $"bone_{i}";
				if ( !usedNames.Add( bn ) )
				{
					bn = $"{bn}_{i}";
					usedNames.Add( bn );
				}
				finalBoneNames[i] = bn;
			}

			for ( int i = 0; i < parsed.Bones.Count; i++ )
			{
				var bone = parsed.Bones[i];
				string parentName = bone.ParentIndex >= 0 && bone.ParentIndex < i ? finalBoneNames[bone.ParentIndex] : null;
				builder.AddBone( finalBoneNames[i], bone.GlobalPosition, bone.GlobalRotation, parentName );
			}
		}

		var collVerts = withCollision ? new List<Vector3>() : null;
		var collIndices = withCollision ? new List<int>() : null;

		foreach ( var surf in parsed.Surfaces )
		{
			var mat = _materials.LoadMaterial( mem, surf.MaterialPtr, ipaks );
			var mesh = new Mesh( mat );

			if ( skinned )
			{
				mesh.CreateVertexBuffer<IwSkinnedVertex>( surf.Vertices.Length, surf.Vertices );
			}
			else
			{
				var staticVerts = new IwStaticVertex[surf.Vertices.Length];
				for ( int i = 0; i < surf.Vertices.Length; i++ )
				{
					var sv = surf.Vertices[i];
					staticVerts[i] = new IwStaticVertex
					{
						Position = sv.Position,
						Normal = sv.Normal,
						Tangent = sv.Tangent,
						TexCoord = sv.TexCoord,
						Color = sv.Color,
					};
				}
				mesh.CreateVertexBuffer<IwStaticVertex>( staticVerts.Length, staticVerts );
			}

			mesh.CreateIndexBuffer( surf.Indices.Length, surf.Indices );
			mesh.Bounds = parsed.Bounds;
			builder.AddMesh( mesh );

			if ( withCollision && collVerts.Count < 12000 )
			{
				int baseV = collVerts.Count;
				for ( int i = 0; i < surf.Vertices.Length; i++ )
					collVerts.Add( surf.Vertices[i].Position );
				for ( int i = 0; i < surf.Indices.Length; i++ )
					collIndices.Add( baseV + surf.Indices[i] );
			}
		}

		if ( withCollision && collVerts.Count >= 3 && collIndices.Count >= 3 )
		{
			if ( skinned || collIndices.Count > 18000 )
			{
				var size = parsed.Bounds.Size;
				if ( size.x > 0.1f && size.y > 0.1f && size.z > 0.1f )
					builder.AddCollisionBox( size * 0.5f, parsed.Bounds.Center );
			}
			else
			{
				builder.AddCollisionMesh( collVerts.ToArray(), collIndices.ToArray() );
			}
		}

		return builder.Create();
	}

	public void Clear()
	{
		lock ( _lock )
		{
			_modelCache.Clear();
			_parsedCache.Clear();
		}
	}
}
