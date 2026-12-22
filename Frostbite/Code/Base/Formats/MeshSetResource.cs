using System.Buffers.Binary;

namespace Frostbite;

internal enum FrostbiteMeshKind : byte
{
	Rigid = 0,
	Skinned = 1,
	Composite = 2
}

internal sealed class MeshSectionData
{
	public string Name;
	public int SectionIndex;
	public ushort MaterialIndex;
	public ulong MaterialKey;
	public byte RenderCategories;
	public bool ShadowOnly;
	public bool DepthOnly => (RenderCategories & 0x07) == 0 && (RenderCategories & 0x18) != 0;

	public Vector3[] Positions;
	public Vector3[] Normals;
	public Vector4[] Tangents;
	public Vector2[] UVs;
	public Vector2[] UV1s;
	public Color32[] Colors;
	public int[] Indices;

	/// <summary>Bone palette mapping section-local bone indices to skeleton bone indices (skinned meshes).</summary>
	public ushort[] BonePalette;
	/// <summary>4 bone indices (skeleton indices after palette lookup) per vertex.</summary>
	public ushort[] BoneIndices;
	/// <summary>4 normalized bone weights (0..255) per vertex.</summary>
	public byte[] BoneWeights;
}

internal sealed class MeshSetResource
{
	public const uint ResourceTypeHash = 0x49B156D4;

	public FrostbiteMeshKind Kind { get; init; }
	public int BoneCount { get; init; }
	public int LodIndex { get; init; }
	public Vector3 BoundsMin { get; init; }
	public Vector3 BoundsMax { get; init; }
	public List<MeshSectionData> Sections { get; } = [];

	readonly record struct LayoutInfo(
		FrostbiteMeshKind Kind, int LodCount, int LodSize, int SectionSize,
		int LodPointerTable, int BoundsMinOffset, int BoundsMaxOffset,
		int DeclarationOffset, int ChunkIdOffset, int MaterialKeyOffset,
		int BoneCount, bool AbsolutePointers, bool IsClassicFb3 = false );

	static LayoutInfo ReadLayout( ReadOnlySpan<byte> data )
	{
		if ( data.Length < 0xC0 )
			throw new InvalidDataException( "MeshSet payload too small." );

		uint sectionSizeHeader = BinaryPrimitives.ReadUInt32LittleEndian( data.Slice( 8, 4 ) );
		uint headerZero = BinaryPrimitives.ReadUInt32LittleEndian( data.Slice( 12, 4 ) );

		if ( sectionSizeHeader is (0x180u or 0x170u) && headerZero == 0 )
		{
			byte kind = data[0x7C];
			uint rootSize = BinaryPrimitives.ReadUInt32LittleEndian( data.Slice( 0, 4 ) );
			uint lodSize = BinaryPrimitives.ReadUInt32LittleEndian( data.Slice( 4, 4 ) );
			bool isBf6 = sectionSizeHeader == 0x170u;

			uint expectedRoot = isBf6
				? (kind == 0 ? 0xB0u : 0xC0u)
				: (kind == 0 ? 0xC0u : 0xD0u);
			if ( kind > 2 || (rootSize != expectedRoot && rootSize != expectedRoot + 0x10u && rootSize != expectedRoot - 0x10u) )
				throw new NotSupportedException( $"Unsupported current Frostbite MeshSet (kind={kind}, rootSize=0x{rootSize:X}, secSize=0x{sectionSizeHeader:X})." );

			int lodCountOff = isBf6 ? 0xA4 : 0xB4;
			int boneCountOff = isBf6 ? 0xB4 : 0xC4;
			int lodCount = BinaryPrimitives.ReadUInt16LittleEndian( data.Slice( lodCountOff, 2 ) );
			if ( lodCount <= 0 || lodCount > 7 )
				throw new InvalidDataException( $"Invalid MeshSet LOD count {lodCount}." );
			int boneCount = kind == 1 && boneCountOff + 2 <= data.Length
				? BinaryPrimitives.ReadUInt16LittleEndian( data.Slice( boneCountOff, 2 ) )
				: 0;

			return new LayoutInfo( (FrostbiteMeshKind)kind, lodCount, (int)lodSize, (int)sectionSizeHeader,
				0x30, 0x10, 0x20,
				isBf6 ? 0x64 : 0x70,
				0x74,
				isBf6 ? 0x130 : 0x138,
				boneCount, false );
		}

		// Classic Frostbite 3 MeshSet (Mirror's Edge Catalyst, SWBF 2015, etc.):
		// lod0 pointer @ 0x20 == 0x90, lodCount (u16) @ 0x8C, meshType (u32) @ lod0+0x00, sectionSize = 0x130, decl @ +0x4C.
		ulong classicLod0 = BinaryPrimitives.ReadUInt64LittleEndian( data.Slice( 0x20, 8 ) );
		if ( classicLod0 == 0x90 && data.Length >= 0x140 )
		{
			uint classicKind = BinaryPrimitives.ReadUInt32LittleEndian( data.Slice( 0x90, 4 ) );
			int lodCount = BinaryPrimitives.ReadUInt16LittleEndian( data.Slice( 0x8C, 2 ) );
			if ( classicKind <= 2 && lodCount is > 0 and <= 7 )
			{
				int lodSize = classicKind == 0 ? 0xB0 : 0xC0;
				return new LayoutInfo( (FrostbiteMeshKind)classicKind, lodCount, lodSize, 0x130,
					0x20, 0x00, 0x10, 0x4C, 0x64, -1, 0, true, IsClassicFb3: true );
			}
		}

		{
			byte kind = data[0x6C];
			int lodCount = BinaryPrimitives.ReadUInt16LittleEndian( data.Slice( 0x9C, 2 ) );
			int lodSize = kind == 0 ? 0xA0 : 0xB0;
			if ( kind > 2 || lodCount <= 0 || lodCount > 6 )
				throw new NotSupportedException( $"Unsupported legacy Frostbite MeshSet (kind={kind}, lodCount={lodCount})." );
			int boneCount = kind == 1 ? BinaryPrimitives.ReadUInt16LittleEndian( data.Slice( 0xAC, 2 ) ) : 0;
			return new LayoutInfo( (FrostbiteMeshKind)kind, lodCount, lodSize, 0xF0,
				0x20, 0x00, 0x10, 0x54, 0x68, 0xB8, boneCount, true );
		}
	}

	static int ReadPointer( ReadOnlySpan<byte> data, int offset, int requiredLength, bool absolute )
	{
		ulong raw = BinaryPrimitives.ReadUInt64LittleEndian( data.Slice( offset, 8 ) );
		if ( raw == 0 ) throw new InvalidDataException( "Null MeshSet pointer." );
		ulong val = absolute ? raw : raw + 16;
		if ( val > (ulong)data.Length || (ulong)requiredLength > (ulong)data.Length - val )
			throw new InvalidDataException( $"MeshSet pointer 0x{val:X} out of bounds." );
		return (int)val;
	}

	static string ReadStringPtr( ReadOnlySpan<byte> data, int offset, bool absolute )
	{
		try
		{
			int ptr = ReadPointer( data, offset, 1, absolute );
			return BinaryReaderEx.ReadCStringAt( data, ptr );
		}
		catch
		{
			return string.Empty;
		}
	}

	public static MeshSetResource Read( ReadOnlySpan<byte> resource, Func<Guid, int, byte[]> readChunk, int? preferredLod = null, byte[] resourceMeta = null )
	{
		var layout = ReadLayout( resource );
		var bMin = new Vector3(
			BinaryPrimitives.ReadSingleLittleEndian( resource.Slice( layout.BoundsMinOffset, 4 ) ),
			BinaryPrimitives.ReadSingleLittleEndian( resource.Slice( layout.BoundsMinOffset + 4, 4 ) ),
			BinaryPrimitives.ReadSingleLittleEndian( resource.Slice( layout.BoundsMinOffset + 8, 4 ) ) );
		var bMax = new Vector3(
			BinaryPrimitives.ReadSingleLittleEndian( resource.Slice( layout.BoundsMaxOffset, 4 ) ),
			BinaryPrimitives.ReadSingleLittleEndian( resource.Slice( layout.BoundsMaxOffset + 4, 4 ) ),
			BinaryPrimitives.ReadSingleLittleEndian( resource.Slice( layout.BoundsMaxOffset + 8, 4 ) ) );

		int inlineDataBase = resourceMeta is { Length: >= 8 }
			? (int)BinaryPrimitives.ReadUInt32LittleEndian( resourceMeta.AsSpan( 0, 4 ) )
			: -1;

		int attempts = preferredLod.HasValue ? 1 : layout.LodCount;
		Exception lastError = null;

		for ( int attempt = 0; attempt < attempts; attempt++ )
		{
			int lodIdx = preferredLod ?? attempt;
			if ( (uint)lodIdx >= (uint)layout.LodCount ) continue;

			try
			{
				return ReadLod( resource, layout, bMin, bMax, lodIdx, readChunk, inlineDataBase );
			}
			catch ( Exception ex )
			{
				lastError = ex;
			}
		}

		throw lastError ?? new InvalidDataException( "No readable MeshSet LOD found." );
	}

	static MeshSetResource ReadLod( ReadOnlySpan<byte> data, LayoutInfo layout, Vector3 bMin, Vector3 bMax,
		int lodIdx, Func<Guid, int, byte[]> readChunk, int inlineDataBase )
	{
		int lod = ReadPointer( data, layout.LodPointerTable + lodIdx * 8, layout.LodSize, layout.AbsolutePointers );
		int sectionCount = (int)BinaryPrimitives.ReadUInt32LittleEndian( data.Slice( lod + 8, 4 ) );
		if ( sectionCount <= 0 || sectionCount > data.Length / layout.SectionSize )
			throw new InvalidDataException( "MeshSet LOD has no valid sections." );

		int sectionsPtr = ReadPointer( data, lod + 12, sectionCount * layout.SectionSize, layout.AbsolutePointers );

		var renderCategories = new byte[sectionCount];
		ReadOnlySpan<int> categoryFields = [0x14, 0x20, 0x2C, 0x38, 0x44];
		for ( int cat = 0; cat < categoryFields.Length; cat++ )
		{
			int field = lod + categoryFields[cat];
			int count = (int)BinaryPrimitives.ReadUInt32LittleEndian( data.Slice( field, 4 ) );
			if ( count <= 0 ) continue;
			int listPtr = ReadPointer( data, field + 4, count, layout.AbsolutePointers );
			for ( int e = 0; e < count; e++ )
			{
				byte sec = data[listPtr + e];
				if ( sec < sectionCount )
					renderCategories[sec] |= (byte)(1 << cat);
			}
		}

		int indexBytes = (int)BinaryPrimitives.ReadUInt32LittleEndian( data.Slice( lod + 0x58, 4 ) );
		int vertexBytes = (int)BinaryPrimitives.ReadUInt32LittleEndian( data.Slice( lod + 0x5C, 4 ) );
		int requiredBytes = indexBytes + vertexBytes;
		if ( requiredBytes <= 0 ) throw new InvalidDataException( "Empty MeshSet LOD buffers." );

		uint indexFormat = BinaryPrimitives.ReadUInt32LittleEndian( data.Slice( lod + 0x54, 4 ) );
		int indexUnit = indexFormat == 33 ? 2 : indexFormat == 46 ? 4 : 0;
		if ( indexUnit == 0 ) throw new NotSupportedException( $"Unsupported index format {indexFormat}." );

		var chunkId = new Guid( data.Slice( lod + layout.ChunkIdOffset, 16 ) );
		ReadOnlySpan<byte> chunk;
		if ( chunkId == Guid.Empty )
		{
			if ( inlineDataBase <= 0 || inlineDataBase >= data.Length )
				throw new NotSupportedException( "Inline MeshSet geometry missing resourceMeta offset." );

			int inlineOff = inlineDataBase;
			for ( int prev = 0; prev < lodIdx; prev++ )
			{
				int pLod = ReadPointer( data, layout.LodPointerTable + prev * 8, layout.LodSize, layout.AbsolutePointers );
				var pCid = new Guid( data.Slice( pLod + layout.ChunkIdOffset, 16 ) );
				if ( pCid != Guid.Empty ) continue;
				int pIdx = (int)BinaryPrimitives.ReadUInt32LittleEndian( data.Slice( pLod + 0x58, 4 ) );
				int pVtx = (int)BinaryPrimitives.ReadUInt32LittleEndian( data.Slice( pLod + 0x5C, 4 ) );
				inlineOff = (inlineOff + pIdx + pVtx + 15) & ~15;
			}
			if ( inlineOff + requiredBytes > data.Length )
				throw new InvalidDataException( $"Inline MeshSet LOD {lodIdx} truncated ({inlineOff}+{requiredBytes} > {data.Length})." );
			chunk = data.Slice( inlineOff, requiredBytes );
		}
		else
		{
			var chunkBytes = readChunk( chunkId, requiredBytes );
			if ( chunkBytes is null || chunkBytes.Length < requiredBytes )
				throw new InvalidDataException( $"MeshSet chunk {chunkId} truncated ({chunkBytes?.Length ?? 0} < {requiredBytes})." );
			chunk = chunkBytes.AsSpan();
		}

		var mesh = new MeshSetResource
		{
			Kind = layout.Kind,
			BoneCount = layout.BoneCount,
			LodIndex = lodIdx,
			BoundsMin = bMin,
			BoundsMax = bMax
		};

		for ( int secIdx = 0; secIdx < sectionCount; secIdx++ )
		{
			int sec = sectionsPtr + secIdx * layout.SectionSize;
			int triangles = (int)BinaryPrimitives.ReadUInt32LittleEndian( data.Slice( sec + 0x20, 4 ) );
			int vertices = (int)BinaryPrimitives.ReadUInt32LittleEndian( data.Slice( sec + 0x2C, 4 ) );
			if ( triangles <= 0 || vertices <= 0 ) continue;
			byte primType = data[sec + (layout.IsClassicFb3 ? 0x31 : 0x1F)];
			if ( primType != 3 ) continue; // Must be triangle list

			int decl = sec + layout.DeclarationOffset;
			int elemCount = data[decl + (layout.IsClassicFb3 ? 0x50 : 0x60)];
			int streamCount = data[decl + (layout.IsClassicFb3 ? 0x51 : 0x61)];
			if ( elemCount <= 0 || elemCount > 16 || streamCount <= 0 || streamCount > 16 ) continue;

			var preceding = new int[16];
			var strides = new int[16];
			int totalStride = 0;
			bool validStreams = true;
			if ( layout.IsClassicFb3 )
			{
				// Classic FB3 stores up to 4 streams at decl+0x40 (4 bytes each: stride, classification)
				// or single interleaved stream stride at sec+0x30.
				for ( int s = 0; s < streamCount; s++ )
				{
					preceding[s] = totalStride;
					int stStride = data[decl + 0x40 + s * 4];
					if ( stStride == 0 && s == 0 ) stStride = data[sec + 0x30];
					strides[s] = stStride;
					if ( strides[s] == 0 ) { validStreams = false; break; }
					totalStride += strides[s];
				}
			}
			else
			{
				for ( int s = 0; s < streamCount; s++ )
				{
					preceding[s] = totalStride;
					strides[s] = data[decl + 0x40 + s * 2];
					if ( strides[s] == 0 || data[decl + 0x41 + s * 2] != 0 ) { validStreams = false; break; }
					totalStride += strides[s];
				}
			}
			if ( !validStreams ) continue;

			int vertexOffset = (int)BinaryPrimitives.ReadUInt32LittleEndian( data.Slice( sec + 0x28, 4 ) );
			int startIndex = (int)BinaryPrimitives.ReadUInt32LittleEndian( data.Slice( sec + 0x24, 4 ) );
			if ( (long)vertexOffset + (long)vertices * totalStride > vertexBytes ) continue;
			if ( (long)startIndex * indexUnit + (long)triangles * 3 * indexUnit > indexBytes ) continue;

			int posStream = -1, uvStream = -1, uv1Stream = -1, tfStream = -1, nrmStream = -1, tanStream = -1, colStream = -1;
			int bi0Stream = -1, bi1Stream = -1, bw0Stream = -1, bw1Stream = -1;
			byte posFmt = 0, posOff = 0, uvFmt = 0, uvOff = 0, uv1Fmt = 0, uv1Off = 0;
			byte tfFmt = 0, tfOff = 0, nrmFmt = 0, nrmOff = 0, tanFmt = 0, tanOff = 0, colFmt = 0, colOff = 0;
			byte bi0Fmt = 0, bi0Off = 0, bi1Fmt = 0, bi1Off = 0, bw0Fmt = 0, bw0Off = 0, bw1Fmt = 0, bw1Off = 0;

			for ( int e = 0; e < elemCount; e++ )
			{
				int at = decl + e * 4;
				byte usage = data[at];
				byte fmt = data[at + 1];
				byte off = data[at + 2];
				byte st = data[at + 3];
				if ( st >= streamCount ) continue;

				switch ( usage )
				{
					case 1: posStream = st; posFmt = fmt; posOff = off; break;
					case 2: bi0Stream = st; bi0Fmt = fmt; bi0Off = off; break;
					case 3: bi1Stream = st; bi1Fmt = fmt; bi1Off = off; break;
					case 4: bw0Stream = st; bw0Fmt = fmt; bw0Off = off; break;
					case 5: bw1Stream = st; bw1Fmt = fmt; bw1Off = off; break;
					case 6: nrmStream = st; nrmFmt = fmt; nrmOff = off; break;
					case 7: tanStream = st; tanFmt = fmt; tanOff = off; break;
					case 9: if ( !layout.IsClassicFb3 ) { tanStream = st; tanFmt = fmt; tanOff = off; } break;
					case 0x1E: colStream = st; colFmt = fmt; colOff = off; break;
					case 0x21: uvStream = st; uvFmt = fmt; uvOff = off; break;
					case 0x22: uv1Stream = st; uv1Fmt = fmt; uv1Off = off; break;
					case 0x34: tfStream = st; tfFmt = fmt; tfOff = off; break;
				}
			}

			if ( posStream < 0 || posFmt is not (3 or 7 or 8) ) continue;

			int StreamBase( int stream, int off ) => vertexOffset + preceding[stream] * vertices + off;

			var name = ReadStringPtr( data, sec + (layout.IsClassicFb3 ? 0x10 : 8), layout.AbsolutePointers );
			var section = new MeshSectionData
			{
				Name = name,
				SectionIndex = secIdx,
				MaterialIndex = BinaryPrimitives.ReadUInt16LittleEndian( data.Slice( sec + (layout.IsClassicFb3 ? 0x18 : 0x1C), 2 ) ),
				MaterialKey = layout.MaterialKeyOffset >= 0 ? BinaryPrimitives.ReadUInt64LittleEndian( data.Slice( sec + layout.MaterialKeyOffset, 8 ) ) : 0ul,
				RenderCategories = renderCategories[secIdx],
				ShadowOnly = uvStream < 0 && (name.EndsWith( "_Shadow", StringComparison.OrdinalIgnoreCase ) || string.IsNullOrEmpty( name )),
				Positions = new Vector3[vertices],
				Indices = new int[triangles * 3]
			};

			// Read bone palette for skinned meshes
			if ( layout.Kind == FrostbiteMeshKind.Skinned )
			{
				int boneCount = layout.IsClassicFb3
					? BinaryPrimitives.ReadUInt16LittleEndian( data.Slice( sec + 0x42, 2 ) )
					: BinaryPrimitives.ReadUInt16LittleEndian( data.Slice( sec + 0x18, 2 ) );
				if ( boneCount > 0 && boneCount <= 512 )
				{
					try
					{
						int palPtr = ReadPointer( data, sec + (layout.IsClassicFb3 ? 0x44 : 0x10), boneCount * 2, layout.AbsolutePointers );
						section.BonePalette = new ushort[boneCount];
						for ( int b = 0; b < boneCount; b++ )
							section.BonePalette[b] = BinaryPrimitives.ReadUInt16LittleEndian( data.Slice( palPtr + b * 2, 2 ) );
					}
					catch { }
				}
			}

			// Positions
			int pBase = StreamBase( posStream, posOff );
			int pStride = strides[posStream];
			for ( int v = 0; v < vertices; v++ )
			{
				int at = pBase + v * pStride;
				float x, y, z;
				if ( posFmt is (7 or 8) )
				{
					x = (float)BitConverter.UInt16BitsToHalf( BinaryPrimitives.ReadUInt16LittleEndian( chunk.Slice( at, 2 ) ) );
					y = (float)BitConverter.UInt16BitsToHalf( BinaryPrimitives.ReadUInt16LittleEndian( chunk.Slice( at + 2, 2 ) ) );
					z = (float)BitConverter.UInt16BitsToHalf( BinaryPrimitives.ReadUInt16LittleEndian( chunk.Slice( at + 4, 2 ) ) );
				}
				else
				{
					x = BinaryPrimitives.ReadSingleLittleEndian( chunk.Slice( at, 4 ) );
					y = BinaryPrimitives.ReadSingleLittleEndian( chunk.Slice( at + 4, 4 ) );
					z = BinaryPrimitives.ReadSingleLittleEndian( chunk.Slice( at + 8, 4 ) );
				}
				section.Positions[v] = new Vector3(
					float.IsFinite( x ) ? x : 0,
					float.IsFinite( y ) ? y : 0,
					float.IsFinite( z ) ? z : 0 );
			}

			// Indices
			int idxBase = vertexBytes + startIndex * indexUnit;
			for ( int i = 0; i < section.Indices.Length; i++ )
			{
				int at = idxBase + i * indexUnit;
				int val = indexUnit == 2
					? BinaryPrimitives.ReadUInt16LittleEndian( chunk.Slice( at, 2 ) )
					: (int)BinaryPrimitives.ReadUInt32LittleEndian( chunk.Slice( at, 4 ) );
				section.Indices[i] = val < vertices ? val : 0;
			}

			// UV0
			if ( uvStream >= 0 && uvFmt is (2 or 6 or 8) )
			{
				int uBase = StreamBase( uvStream, uvOff );
				int uStride = strides[uvStream];
				bool isHalf = uvFmt is (6 or 8);
				section.UVs = new Vector2[vertices];
				for ( int v = 0; v < vertices; v++ )
				{
					int at = uBase + v * uStride;
					float u = isHalf
						? (float)BitConverter.UInt16BitsToHalf( BinaryPrimitives.ReadUInt16LittleEndian( chunk.Slice( at, 2 ) ) )
						: BinaryPrimitives.ReadSingleLittleEndian( chunk.Slice( at, 4 ) );
					float tv = isHalf
						? (float)BitConverter.UInt16BitsToHalf( BinaryPrimitives.ReadUInt16LittleEndian( chunk.Slice( at + 2, 2 ) ) )
						: BinaryPrimitives.ReadSingleLittleEndian( chunk.Slice( at + 4, 4 ) );
					section.UVs[v] = new Vector2( float.IsFinite( u ) ? u : 0, float.IsFinite( tv ) ? tv : 0 );
				}
			}

			// UV1
			if ( uv1Stream >= 0 && uv1Fmt is (2 or 6) )
			{
				int uBase = StreamBase( uv1Stream, uv1Off );
				int uStride = strides[uv1Stream];
				bool isHalf = uv1Fmt == 6;
				section.UV1s = new Vector2[vertices];
				for ( int v = 0; v < vertices; v++ )
				{
					int at = uBase + v * uStride;
					float u = isHalf
						? (float)BitConverter.UInt16BitsToHalf( BinaryPrimitives.ReadUInt16LittleEndian( chunk.Slice( at, 2 ) ) )
						: BinaryPrimitives.ReadSingleLittleEndian( chunk.Slice( at, 4 ) );
					float tv = isHalf
						? (float)BitConverter.UInt16BitsToHalf( BinaryPrimitives.ReadUInt16LittleEndian( chunk.Slice( at + 2, 2 ) ) )
						: BinaryPrimitives.ReadSingleLittleEndian( chunk.Slice( at + 4, 4 ) );
					section.UV1s[v] = new Vector2( float.IsFinite( u ) ? u : 0, float.IsFinite( tv ) ? tv : 0 );
				}
			}

			// Vertex colors
			if ( colStream >= 0 && colFmt is (4 or 8 or 12 or 13) )
			{
				int cBase = StreamBase( colStream, colOff );
				int cStride = strides[colStream];
				section.Colors = new Color32[vertices];
				for ( int v = 0; v < vertices; v++ )
				{
					int at = cBase + v * cStride;
					if ( colFmt is (12 or 13) )
					{
						section.Colors[v] = new Color32( chunk[at], chunk[at + 1], chunk[at + 2], chunk[at + 3] );
					}
					else if ( colFmt == 8 )
					{
						byte r = ToByte( (float)BitConverter.UInt16BitsToHalf( BinaryPrimitives.ReadUInt16LittleEndian( chunk.Slice( at, 2 ) ) ) );
						byte g = ToByte( (float)BitConverter.UInt16BitsToHalf( BinaryPrimitives.ReadUInt16LittleEndian( chunk.Slice( at + 2, 2 ) ) ) );
						byte b = ToByte( (float)BitConverter.UInt16BitsToHalf( BinaryPrimitives.ReadUInt16LittleEndian( chunk.Slice( at + 4, 2 ) ) ) );
						byte a = ToByte( (float)BitConverter.UInt16BitsToHalf( BinaryPrimitives.ReadUInt16LittleEndian( chunk.Slice( at + 6, 2 ) ) ) );
						section.Colors[v] = new Color32( r, g, b, a );
					}
					else
					{
						byte r = ToByte( BinaryPrimitives.ReadSingleLittleEndian( chunk.Slice( at, 4 ) ) );
						byte g = ToByte( BinaryPrimitives.ReadSingleLittleEndian( chunk.Slice( at + 4, 4 ) ) );
						byte b = ToByte( BinaryPrimitives.ReadSingleLittleEndian( chunk.Slice( at + 8, 4 ) ) );
						byte a = ToByte( BinaryPrimitives.ReadSingleLittleEndian( chunk.Slice( at + 12, 4 ) ) );
						section.Colors[v] = new Color32( r, g, b, a );
					}
				}
			}

			// Tangent frames (normal + tangent + bitangent sign)
			if ( tfStream >= 0 && tfFmt is (12 or 13) )
			{
				int tBase = StreamBase( tfStream, tfOff );
				int tStride = strides[tfStream];
				section.Normals = new Vector3[vertices];
				section.Tangents = new Vector4[vertices];
				for ( int v = 0; v < vertices; v++ )
				{
					int at = tBase + v * tStride;
					var (n, t) = TangentFrameDecoder.Decode( chunk[at], chunk[at + 1], chunk[at + 2], chunk[at + 3] );
					section.Normals[v] = n;
					section.Tangents[v] = t;
				}
			}
			else if ( nrmStream >= 0 && nrmFmt is (3 or 4 or 8) )
			{
				int nBase = StreamBase( nrmStream, nrmOff );
				int nStride = strides[nrmStream];
				bool nHalf = nrmFmt == 8;
				section.Normals = new Vector3[vertices];
				for ( int v = 0; v < vertices; v++ )
				{
					int at = nBase + v * nStride;
					float nx = nHalf ? (float)BitConverter.UInt16BitsToHalf( BinaryPrimitives.ReadUInt16LittleEndian( chunk.Slice( at, 2 ) ) ) : BinaryPrimitives.ReadSingleLittleEndian( chunk.Slice( at, 4 ) );
					float ny = nHalf ? (float)BitConverter.UInt16BitsToHalf( BinaryPrimitives.ReadUInt16LittleEndian( chunk.Slice( at + 2, 2 ) ) ) : BinaryPrimitives.ReadSingleLittleEndian( chunk.Slice( at + 4, 4 ) );
					float nz = nHalf ? (float)BitConverter.UInt16BitsToHalf( BinaryPrimitives.ReadUInt16LittleEndian( chunk.Slice( at + 4, 2 ) ) ) : BinaryPrimitives.ReadSingleLittleEndian( chunk.Slice( at + 8, 4 ) );
					var n = new Vector3( float.IsFinite( nx ) ? nx : 0, float.IsFinite( ny ) ? ny : 1, float.IsFinite( nz ) ? nz : 0 );
					section.Normals[v] = n.LengthSquared > 1e-6f ? n.Normal : Vector3.Up;
				}

				if ( tanStream >= 0 && tanFmt is (3 or 4 or 8) )
				{
					int tBase = StreamBase( tanStream, tanOff );
					int tStride = strides[tanStream];
					bool tHalf = tanFmt == 8;
					section.Tangents = new Vector4[vertices];
					for ( int v = 0; v < vertices; v++ )
					{
						int at = tBase + v * tStride;
						float tx = tHalf ? (float)BitConverter.UInt16BitsToHalf( BinaryPrimitives.ReadUInt16LittleEndian( chunk.Slice( at, 2 ) ) ) : BinaryPrimitives.ReadSingleLittleEndian( chunk.Slice( at, 4 ) );
						float ty = tHalf ? (float)BitConverter.UInt16BitsToHalf( BinaryPrimitives.ReadUInt16LittleEndian( chunk.Slice( at + 2, 2 ) ) ) : BinaryPrimitives.ReadSingleLittleEndian( chunk.Slice( at + 4, 4 ) );
						float tz = tHalf ? (float)BitConverter.UInt16BitsToHalf( BinaryPrimitives.ReadUInt16LittleEndian( chunk.Slice( at + 4, 2 ) ) ) : BinaryPrimitives.ReadSingleLittleEndian( chunk.Slice( at + 8, 4 ) );
						float tw = tHalf ? (float)BitConverter.UInt16BitsToHalf( BinaryPrimitives.ReadUInt16LittleEndian( chunk.Slice( at + 6, 2 ) ) ) : (tanFmt == 4 ? BinaryPrimitives.ReadSingleLittleEndian( chunk.Slice( at + 12, 4 ) ) : 1f);
						var tv = new Vector3( float.IsFinite( tx ) ? tx : 1, float.IsFinite( ty ) ? ty : 0, float.IsFinite( tz ) ? tz : 0 );
						tv = tv.LengthSquared > 1e-6f ? tv.Normal : Vector3.Forward;
						section.Tangents[v] = new Vector4( tv.x, tv.y, tv.z, tw < 0f ? -1f : 1f );
					}
				}
				else
				{
					section.Tangents = ComputeDefaultTangents( section.Normals );
				}
			}
			else
			{
				section.Normals = ComputeSmoothNormals( section.Positions, section.Indices );
				section.Tangents = ComputeDefaultTangents( section.Normals );
			}

			// Skinning weights & indices (keep top 4 influences for s&box SkinnedVertex)
			if ( bi0Stream >= 0 && bw0Stream >= 0 )
			{
				int bi0Base = StreamBase( bi0Stream, bi0Off );
				int bi0Stride = strides[bi0Stream];
				bool bi0Wide = bi0Fmt == 23;
				int bw0Base = StreamBase( bw0Stream, bw0Off );
				int bw0Stride = strides[bw0Stream];

				bool hasSecond = bi1Stream >= 0 && bw1Stream >= 0;
				int bi1Base = hasSecond ? StreamBase( bi1Stream, bi1Off ) : 0;
				int bi1Stride = hasSecond ? strides[bi1Stream] : 0;
				bool bi1Wide = bi1Fmt == 23;
				int bw1Base = hasSecond ? StreamBase( bw1Stream, bw1Off ) : 0;
				int bw1Stride = hasSecond ? strides[bw1Stream] : 0;

				section.BoneIndices = new ushort[vertices * 4];
				section.BoneWeights = new byte[vertices * 4];

				Span<ushort> tmpIdx = stackalloc ushort[8];
				Span<byte> tmpWgt = stackalloc byte[8];

				for ( int v = 0; v < vertices; v++ )
				{
					int count = hasSecond ? 8 : 4;
					for ( int k = 0; k < 4; k++ )
					{
						int raw = bi0Wide
							? BinaryPrimitives.ReadUInt16LittleEndian( chunk.Slice( bi0Base + v * bi0Stride + k * 2, 2 ) )
							: chunk[bi0Base + v * bi0Stride + k];
						tmpIdx[k] = MapBone( raw, section.BonePalette );
						tmpWgt[k] = chunk[bw0Base + v * bw0Stride + k];
					}
					if ( hasSecond )
					{
						for ( int k = 0; k < 4; k++ )
						{
							int raw = bi1Wide
								? BinaryPrimitives.ReadUInt16LittleEndian( chunk.Slice( bi1Base + v * bi1Stride + k * 2, 2 ) )
								: chunk[bi1Base + v * bi1Stride + k];
							tmpIdx[4 + k] = MapBone( raw, section.BonePalette );
							tmpWgt[4 + k] = chunk[bw1Base + v * bw1Stride + k];
						}
						// Sort descending by weight so we keep the 4 strongest influences
						for ( int a = 0; a < 4; a++ )
						{
							int best = a;
							for ( int b = a + 1; b < count; b++ )
								if ( tmpWgt[b] > tmpWgt[best] ) best = b;
							if ( best != a )
							{
								(tmpWgt[a], tmpWgt[best]) = (tmpWgt[best], tmpWgt[a]);
								(tmpIdx[a], tmpIdx[best]) = (tmpIdx[best], tmpIdx[a]);
							}
						}
					}

					int sum = tmpWgt[0] + tmpWgt[1] + tmpWgt[2] + tmpWgt[3];
					if ( sum <= 0 )
					{
						section.BoneIndices[v * 4] = 0;
						section.BoneWeights[v * 4] = 255;
					}
					else if ( sum == 255 )
					{
						for ( int k = 0; k < 4; k++ )
						{
							section.BoneIndices[v * 4 + k] = tmpIdx[k];
							section.BoneWeights[v * 4 + k] = tmpWgt[k];
						}
					}
					else
					{
						int rem = 255;
						for ( int k = 0; k < 4; k++ )
						{
							section.BoneIndices[v * 4 + k] = tmpIdx[k];
							byte w = k == 3 ? (byte)Math.Clamp( rem, 0, 255 ) : (byte)Math.Clamp( (int)MathF.Round( tmpWgt[k] * 255f / sum ), 0, rem );
							section.BoneWeights[v * 4 + k] = w;
							rem -= w;
						}
					}
				}
			}

			mesh.Sections.Add( section );
		}

		if ( mesh.Sections.Count == 0 )
			throw new InvalidDataException( "MeshSet LOD had no usable sections." );

		return mesh;
	}

	static ushort MapBone( int rawIndex, ushort[] palette )
	{
		if ( palette is not null && (uint)rawIndex < (uint)palette.Length )
			return palette[rawIndex];
		return (ushort)Math.Clamp( rawIndex, 0, ushort.MaxValue );
	}

	static byte ToByte( float v ) => (byte)Math.Clamp( (int)MathF.Round( (float.IsFinite( v ) ? v : 0f) * 255f ), 0, 255 );

	static Vector3[] ComputeSmoothNormals( Vector3[] pos, int[] indices )
	{
		var normals = new Vector3[pos.Length];
		for ( int i = 0; i + 2 < indices.Length; i += 3 )
		{
			int a = indices[i], b = indices[i + 1], c = indices[i + 2];
			var e1 = pos[b] - pos[a];
			var e2 = pos[c] - pos[a];
			var n = Vector3.Cross( e1, e2 );
			normals[a] += n;
			normals[b] += n;
			normals[c] += n;
		}
		for ( int i = 0; i < normals.Length; i++ )
		{
			float len = normals[i].Length;
			normals[i] = len > 1e-6f ? normals[i] / len : new Vector3( 0, 1, 0 );
		}
		return normals;
	}

	static Vector4[] ComputeDefaultTangents( Vector3[] normals )
	{
		var tangents = new Vector4[normals.Length];
		for ( int i = 0; i < normals.Length; i++ )
		{
			var n = normals[i];
			var up = MathF.Abs( n.y ) < 0.99f ? new Vector3( 0, 1, 0 ) : new Vector3( 1, 0, 0 );
			var t = Vector3.Cross( up, n ).Normal;
			tangents[i] = new Vector4( t.x, t.y, t.z, 1f );
		}
		return tangents;
	}
}
