namespace Frostbite;

internal enum FrostbiteTextureType : uint
{
	Texture2D = 0,
	Cube = 1,
	Texture3D = 2,
	Texture2DArray = 3
}

internal sealed class TextureResource
{
	public const uint ResourceTypeHash = 0x6BDE20BA;

	public uint Version { get; init; }
	public FrostbiteTextureType Type { get; init; }
	public uint RawFormat { get; init; }
	public ushort Flags { get; init; }
	public int Width { get; init; }
	public int Height { get; init; }
	public int Depth { get; init; }
	public int Slices { get; init; }
	public int MipCount { get; init; }
	public int FirstMip { get; init; }
	public Guid ChunkId { get; init; }
	public uint[] MipSizes { get; init; }
	public uint ChunkSize { get; init; }
	public bool IsSrgb => (Flags & 2u) != 0;

	public int SurfaceCount => Type switch
	{
		FrostbiteTextureType.Texture2D => 1,
		FrostbiteTextureType.Cube => 6,
		FrostbiteTextureType.Texture2DArray or FrostbiteTextureType.Texture3D => Math.Max( 1, Depth ),
		_ => Math.Max( 1, Slices )
	};

	public static TextureResource Read( ReadOnlySpan<byte> header, ReadOnlySpan<byte> metadata )
	{
		if ( header.Length is not (128 or 144 or 180) )
			throw new InvalidDataException( $"Unsupported Frostbite texture header length {header.Length}." );
		if ( metadata.Length < 8 )
			throw new InvalidDataException( "Truncated texture resource metadata." );

		var meta = new BinaryReaderEx( metadata );
		uint version = meta.U32();
		if ( version is < 9 or > 13 )
			throw new NotSupportedException( $"Unsupported Frostbite texture resource version {version}." );

		bool compact = header.Length == 128;
		bool extended = header.Length == 180;
		var reader = new BinaryReaderEx( header );
		reader.Skip( 8 );
		var type = (FrostbiteTextureType)reader.U32();
		uint rawFormat = (uint)reader.I32();
		if ( version >= 12 ) reader.Skip( 4 );
		ushort flags = reader.U16();
		int width = reader.U16();
		int height = reader.U16();
		int depth = reader.U16();
		int slices = reader.U16();
		int mipCount = reader.U8();
		int firstMip = reader.U8();
		if ( !compact ) reader.Skip( extended ? 8 : 4 );
		var chunkId = reader.ReadGuid();

		var mipSizes = new uint[15];
		for ( int i = 0; i < 15; i++ ) mipSizes[i] = reader.U32();
		uint chunkSize = reader.U32();

		if ( width <= 0 || height <= 0 || width > 16384 || height > 16384 )
			throw new InvalidDataException( $"Invalid texture dimensions {width}x{height}." );
		if ( mipCount <= 0 || mipCount > 15 )
			throw new InvalidDataException( $"Invalid texture mip count {mipCount}." );

		return new TextureResource
		{
			Version = version,
			Type = type,
			RawFormat = rawFormat,
			Flags = flags,
			Width = width,
			Height = height,
			Depth = depth,
			Slices = slices,
			MipCount = mipCount,
			FirstMip = firstMip,
			ChunkId = chunkId,
			MipSizes = mipSizes,
			ChunkSize = chunkSize
		};
	}

	/// <summary>Maps Frostbite TextureFormat ordinal to s&amp;box ImageFormat and block/pixel stride.</summary>
	public static bool TryMapFormat( uint ordinal, out ImageFormat format, out int unitBytes, out bool compressed, out bool needsRgbaExpand )
	{
		needsRgbaExpand = false;
		switch ( ordinal )
		{
			case 6: // R8_UNORM
			case 7: // R8_SNORM
			case 8: // R8_SRGB
				format = ImageFormat.RGBA8888; unitBytes = 1; compressed = false; needsRgbaExpand = true; return true;
			case 11: // R8G8_UNORM
			case 12: // R8G8_SNORM
			case 13: // R8G8_SRGB
				format = ImageFormat.RGBA8888; unitBytes = 2; compressed = false; needsRgbaExpand = true; return true;
			case 16: // R8G8B8_UNORM
			case 17: // R8G8B8_SRGB
				format = ImageFormat.RGBA8888; unitBytes = 3; compressed = false; needsRgbaExpand = true; return true;
			case 18: // R8G8B8A8_UNORM
			case 19: // R8G8B8A8_SNORM
			case 20: // R8G8B8A8_SRGB
				format = ImageFormat.RGBA8888; unitBytes = 4; compressed = false; return true;
			case 23: // B8G8R8A8_UNORM
			case 24: // B8G8R8A8_SRGB
				format = ImageFormat.BGRA8888; unitBytes = 4; compressed = false; return true;
			case 40: // R16G16B16A16_FLOAT
				format = ImageFormat.RGBA16161616F; unitBytes = 8; compressed = false; return true;
			case 41: // R16G16B16A16_UNORM
				format = ImageFormat.RGBA16161616; unitBytes = 8; compressed = false; return true;
			case 45: // R32_FLOAT
				format = ImageFormat.R32F; unitBytes = 4; compressed = false; return true;
			case 51: // R32G32B32A32_FLOAT
				format = ImageFormat.RGBA32323232F; unitBytes = 16; compressed = false; return true;
			case 54: // BC1_UNORM
			case 55: // BC1_SRGB
			case 56: // BC1A_UNORM
			case 57: // BC1A_SRGB
				format = ImageFormat.DXT1; unitBytes = 8; compressed = true; return true;
			case 58: // BC2_UNORM
			case 59: // BC2_SRGB
				format = ImageFormat.DXT3; unitBytes = 16; compressed = true; return true;
			case 60: // BC3_UNORM
			case 61: // BC3_SRGB
				format = ImageFormat.DXT5; unitBytes = 16; compressed = true; return true;
			case 62: // BC4_UNORM
				format = ImageFormat.ATI1N; unitBytes = 8; compressed = true; return true;
			case 63: // BC5_UNORM
				format = ImageFormat.ATI2N; unitBytes = 16; compressed = true; return true;
			case 64: // BC6U_FLOAT
			case 65: // BC6S_FLOAT
				format = ImageFormat.BC6H; unitBytes = 16; compressed = true; return true;
			case 66: // BC7_UNORM
			case 67: // BC7_SRGB
				format = ImageFormat.BC7; unitBytes = 16; compressed = true; return true;
			default:
				format = ImageFormat.RGBA8888; unitBytes = 0; compressed = false; return false;
		}
	}

	public static int MipByteSize( int width, int height, int unitBytes, bool compressed )
	{
		if ( compressed )
			return Math.Max( 1, (width + 3) / 4 ) * Math.Max( 1, (height + 3) / 4 ) * unitBytes;
		return Math.Max( 1, width ) * Math.Max( 1, height ) * unitBytes;
	}

	public static byte[] ExpandToRgba( ReadOnlySpan<byte> src, uint ordinal )
	{
		switch ( ordinal )
		{
			case 6:
			case 7:
			case 8:
			{
				var dst = new byte[src.Length * 4];
				for ( int i = 0; i < src.Length; i++ )
				{
					dst[i * 4] = src[i];
					dst[i * 4 + 1] = src[i];
					dst[i * 4 + 2] = src[i];
					dst[i * 4 + 3] = 255;
				}
				return dst;
			}
			case 11:
			case 12:
			case 13:
			{
				int count = src.Length / 2;
				var dst = new byte[count * 4];
				for ( int i = 0; i < count; i++ )
				{
					dst[i * 4] = src[i * 2];
					dst[i * 4 + 1] = src[i * 2 + 1];
					dst[i * 4 + 2] = 0;
					dst[i * 4 + 3] = 255;
				}
				return dst;
			}
			case 16:
			case 17:
			{
				int count = src.Length / 3;
				var dst = new byte[count * 4];
				for ( int i = 0; i < count; i++ )
				{
					dst[i * 4] = src[i * 3];
					dst[i * 4 + 1] = src[i * 3 + 1];
					dst[i * 4 + 2] = src[i * 3 + 2];
					dst[i * 4 + 3] = 255;
				}
				return dst;
			}
			default:
				return src.ToArray();
		}
	}
}
