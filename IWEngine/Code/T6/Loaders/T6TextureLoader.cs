using IWEngine.Formats;
using IWEngine.T6;
using IWEngine.Zone;

namespace IWEngine.T6.Loaders;

/// <summary>
/// Resolves and decodes Treyarch T6 (Black Ops II) <c>GfxImage</c> assets from inline FastFile
/// <c>GfxImageLoadDef</c> payloads or external <c>.ipak</c> IWI v27 archives, uploading them as s&amp;box GPU textures.
/// </summary>
internal sealed class T6TextureLoader
{
	public sealed class TextureEntry
	{
		public Texture Texture { get; init; }
		public bool IsDxt5NormalSwizzle { get; init; }
		public bool IsCubeMap { get; init; }
		public int Width { get; init; }
		public int Height { get; init; }
	}

	readonly Dictionary<string, TextureEntry> _cache = new( StringComparer.OrdinalIgnoreCase );
	readonly object _lock = new();

	public bool TryGetCached( string name, out TextureEntry entry )
	{
		lock ( _lock )
			return _cache.TryGetValue( name, out entry );
	}

	/// <summary>
	/// Decodes a T6 <c>GfxImage</c> struct in <paramref name="mem"/> without creating a GPU texture.
	/// </summary>
	public static IwiDecoder.DecodedImage DecodeGfxImage(
		ZoneMemory mem,
		ZonePtr imagePtr,
		IReadOnlyList<IPakArchive> ipaks,
		bool isSrgb,
		bool isNormalMap )
	{
		if ( imagePtr.IsNull )
			return null;

		byte mapType = mem.ReadByte( imagePtr, T6Offsets.GfxImage.mapType );
		byte semantic = mem.ReadByte( imagePtr, T6Offsets.GfxImage.semantic );
		byte streaming = mem.ReadByte( imagePtr, T6Offsets.GfxImage.streaming );
		int width = mem.ReadUInt16( imagePtr, T6Offsets.GfxImage.width );
		int height = mem.ReadUInt16( imagePtr, T6Offsets.GfxImage.height );
		byte levelCount = mem.ReadByte( imagePtr, T6Offsets.GfxImage.levelCount );
		uint nameHash = mem.ReadUInt32( imagePtr, T6Offsets.GfxImage.hash );
		int streamedPartCount = mem.ReadInt32( imagePtr, T6Offsets.GfxImage.streamedPartCount );
		bool isCube = mapType == 5; // MAPTYPE_CUBE
		bool norm = isNormalMap || semantic == 5; // TS_NORMAL_MAP
		bool srgb = isSrgb && !norm;

		// 1. Streamed image -> look up highest-resolution part in IPAK archives
		if ( streaming != 0 && ipaks is { Count: > 0 } )
		{
			int count = Math.Clamp( streamedPartCount, 0, 4 );
			uint[] partHashes = new uint[count];
			int[] partAreas = new int[count];
			for ( int p = 0; p < count; p++ )
			{
				int partOff = T6Offsets.GfxImage.streamedParts + p * T6Offsets.GfxStreamedPartInfo.Size;
				partHashes[p] = mem.ReadUInt32( imagePtr, partOff + T6Offsets.GfxStreamedPartInfo.hash );
				int pw = mem.ReadUInt16( imagePtr, partOff + T6Offsets.GfxStreamedPartInfo.width );
				int ph = mem.ReadUInt16( imagePtr, partOff + T6Offsets.GfxStreamedPartInfo.height );
				partAreas[p] = pw * ph;
			}

			Array.Sort( partAreas, partHashes );
			for ( int p = count - 1; p >= 0; p-- )
			{
				uint dataHash = partHashes[p];
				if ( dataHash == 0 ) continue;
				if ( TryDecodeFromIpaks( ipaks, nameHash, dataHash, srgb, norm, out var decoded ) )
					return decoded;
			}

			if ( nameHash != 0 && TryDecodeFromIpaksByNameHash( ipaks, nameHash, srgb, norm, out var fallback ) )
				return fallback;
		}

		// 2. Inline GfxImageLoadDef (lightmaps, reflection probes, small UI/FX textures)
		var loadDefPtr = mem.ReadPtr( imagePtr, T6Offsets.GfxImage.texture );
		if ( !loadDefPtr.IsNull )
		{
			byte ldLevels = mem.ReadByte( loadDefPtr, T6Offsets.GfxImageLoadDef.levelCount );
			int dxgiFormat = mem.ReadInt32( loadDefPtr, T6Offsets.GfxImageLoadDef.format );
			int resSize = mem.ReadInt32( loadDefPtr, T6Offsets.GfxImageLoadDef.resourceSize );
			if ( resSize > 0 )
			{
				var raw = mem.GetSpan( loadDefPtr.Add( T6Offsets.GfxImageLoadDef.data ), resSize );
				if ( raw.Length >= 4 && raw[0] == 'I' && raw[1] == 'W' && raw[2] == 'i' )
				{
					try { return IwiDecoder.Decode( raw, srgb, norm ); } catch { }
				}

				var dxgi = IwiDecoder.DecodeDxgi( raw, width, height, ldLevels > 0 ? ldLevels : levelCount, dxgiFormat, isCube, srgb, norm );
				if ( dxgi != null )
					return dxgi;
			}
		}

		// 3. Fallback: try IPAK even if streaming byte was 0
		if ( nameHash != 0 && ipaks is { Count: > 0 } && TryDecodeFromIpaksByNameHash( ipaks, nameHash, srgb, norm, out var late ) )
			return late;

		return null;
	}

	static bool TryDecodeFromIpaks( IReadOnlyList<IPakArchive> ipaks, uint nameHash, uint dataHash, bool srgb, bool norm, out IwiDecoder.DecodedImage result )
	{
		for ( int i = 0; i < ipaks.Count; i++ )
		{
			var ipak = ipaks[i];
			if ( ipak == null ) continue;
			if ( ipak.TryRead( nameHash, dataHash, out var iwiBytes ) && iwiBytes.Length >= 64 )
			{
				try
				{
					result = IwiDecoder.Decode( iwiBytes, srgb, norm );
					if ( result != null ) return true;
				}
				catch { }
			}
		}

		result = null;
		return false;
	}

	static bool TryDecodeFromIpaksByNameHash( IReadOnlyList<IPakArchive> ipaks, uint nameHash, bool srgb, bool norm, out IwiDecoder.DecodedImage result )
	{
		for ( int i = 0; i < ipaks.Count; i++ )
		{
			var ipak = ipaks[i];
			if ( ipak == null ) continue;
			if ( ipak.TryReadByNameHash( nameHash, out var iwiBytes ) && iwiBytes.Length >= 64 )
			{
				try
				{
					result = IwiDecoder.Decode( iwiBytes, srgb, norm );
					if ( result != null ) return true;
				}
				catch { }
			}
		}

		result = null;
		return false;
	}

	/// <summary>
	/// Loads or retrieves a cached s&amp;box GPU <see cref="Texture"/> for a T6 <c>GfxImage</c>.
	/// </summary>
	public TextureEntry LoadTexture(
		ZoneMemory mem,
		ZonePtr imagePtr,
		IReadOnlyList<IPakArchive> ipaks,
		bool isSrgb = true,
		bool isNormalMap = false )
	{
		if ( imagePtr.IsNull )
			return null;

		string name = mem.ReadStringField( imagePtr, T6Offsets.GfxImage.name ) ?? $"img_{imagePtr.Block}_{imagePtr.Offset:x}";
		string cacheKey = $"{name}|{(isSrgb ? 1 : 0)}|{(isNormalMap ? 1 : 0)}";

		lock ( _lock )
		{
			if ( _cache.TryGetValue( cacheKey, out var cached ) )
				return cached;
		}

		var decoded = DecodeGfxImage( mem, imagePtr, ipaks, isSrgb, isNormalMap );
		if ( decoded == null || decoded.Data == null || decoded.Data.Length == 0 )
			return null;

		var tex = UploadToGpu( name, decoded );
		if ( tex == null )
			return null;

		var entry = new TextureEntry
		{
			Texture = tex,
			IsDxt5NormalSwizzle = decoded.IsDxt5NormalSwizzle,
			IsCubeMap = decoded.IsCubeMap,
			Width = decoded.Width,
			Height = decoded.Height,
		};

		lock ( _lock )
		{
			_cache[cacheKey] = entry;
			_cache.TryAdd( name, entry );
		}

		return entry;
	}

	public static Texture UploadToGpu( string name, IwiDecoder.DecodedImage decoded )
	{
		if ( decoded == null || decoded.Width <= 0 || decoded.Height <= 0 || decoded.Data == null || decoded.Data.Length == 0 )
			return null;

		var fmt = decoded.Format;
		if ( !decoded.IsSrgb && fmt == ImageFormat.RGBA8888 )
			fmt = ImageFormat.RGBA8888_LINEAR;

		if ( decoded.IsCubeMap && decoded.Width == decoded.Height )
		{
			return new TextureCubeBuilder()
				.WithName( name )
				.WithFormat( fmt )
				.WithSize( decoded.Width, decoded.Height )
				.WithData( decoded.Data, decoded.Data.Length )
				.WithMips( decoded.MipCount )
				.WithStaticUsage()
				.Finish();
		}

		return new Texture2DBuilder()
			.WithName( name )
			.WithFormat( fmt )
			.WithSize( decoded.Width, decoded.Height )
			.WithData( decoded.Data, decoded.Data.Length )
			.WithMips( decoded.MipCount )
			.WithStaticUsage()
			.Finish();
	}

	public void Clear()
	{
		lock ( _lock )
			_cache.Clear();
	}
}
