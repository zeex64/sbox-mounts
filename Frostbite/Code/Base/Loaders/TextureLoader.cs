namespace Frostbite;

internal sealed class TextureLoader( NativeAsset resource ) : ResourceLoader<GameMount>
{
	protected override object Load()
	{
		var headerBytes = Host.Data.ReadAsset( resource );
		var tex = TextureResource.Read( headerBytes, resource.ResourceMeta );
		if ( !TextureResource.TryMapFormat( tex.RawFormat, out var format, out int unitBytes, out bool compressed, out bool needsExpand ) )
			throw new NotSupportedException( $"Unsupported Frostbite texture format ordinal {tex.RawFormat} for '{resource.Name}'." );

		var chunk = Host.Data.FindChunk( tex.ChunkId );
		if ( chunk is null )
			throw new FileNotFoundException( $"Texture chunk {tex.ChunkId} not found for '{resource.Name}'." );

		var rawPixels = Host.Data.ReadAsset( chunk );
		// Frostbite stores Texture2DArray / Cube / Texture3D mip chains mip-major:
		// [mip 0 slice 0..S-1][mip 1 slice 0..S-1]... so each mip advances by faceBytes * chunkSurfaces.
		// When creating a 2D texture from a Texture2DArray (e.g. Skate clothing *_c_ta), we extract slice 0
		// from every mip level so GPU mipmapping samples slice 0 cleanly instead of bleeding into slice 1!
		int chunkSurfaces = Math.Max( 1, tex.SurfaceCount );
		int outSurfaces = tex.Type == FrostbiteTextureType.Cube ? 6 : 1;

		// Find the highest-resolution mip level (startMip >= 0) that fits in the available chunk
		// (handles games like Battlefield 6 where base chunks start at mip 1+ when HRES DLC streams mip 0).
		int startMip = 0;
		bool foundStart = false;
		for ( int candidate = 0; candidate < tex.MipCount; candidate++ )
		{
			int cw = Math.Max( 1, tex.Width >> candidate );
			int ch = Math.Max( 1, tex.Height >> candidate );
			int topLevelBytes = TextureResource.MipByteSize( cw, ch, unitBytes, compressed ) * chunkSurfaces;
			if ( topLevelBytes <= rawPixels.Length )
			{
				startMip = candidate;
				foundStart = true;
				break;
			}
		}
		if ( !foundStart )
		{
			// Fallback if chunk holds only a single surface
			chunkSurfaces = 1;
			outSurfaces = 1;
			for ( int candidate = 0; candidate < tex.MipCount; candidate++ )
			{
				int cw = Math.Max( 1, tex.Width >> candidate );
				int ch = Math.Max( 1, tex.Height >> candidate );
				if ( TextureResource.MipByteSize( cw, ch, unitBytes, compressed ) <= rawPixels.Length )
				{
					startMip = candidate;
					break;
				}
			}
		}

		int outWidth = Math.Max( 1, tex.Width >> startMip );
		int outHeight = Math.Max( 1, tex.Height >> startMip );
		int maxMips = tex.MipCount - startMip;

		// Determine how many valid mips exist starting from startMip (largest available) in the chunk.
		int validMips = 0;
		int totalNeeded = 0;
		var mipFaceBytes = new int[maxMips];
		var mipChunkStride = new int[maxMips];
		for ( int mip = 0; mip < maxMips; mip++ )
		{
			int mw = Math.Max( 1, outWidth >> mip );
			int mh = Math.Max( 1, outHeight >> mip );
			int faceBytes = TextureResource.MipByteSize( mw, mh, unitBytes, compressed );
			int strideBytes = faceBytes * chunkSurfaces;
			if ( totalNeeded + strideBytes > rawPixels.Length )
				break;
			mipFaceBytes[mip] = faceBytes;
			mipChunkStride[mip] = strideBytes;
			totalNeeded += strideBytes;
			validMips++;
		}

		if ( validMips == 0 )
		{
			int topSize = TextureResource.MipByteSize( outWidth, outHeight, unitBytes, compressed );
			if ( rawPixels.Length < topSize )
				throw new InvalidDataException( $"Texture '{resource.Name}' chunk too small ({rawPixels.Length} < {topSize})." );
			validMips = 1;
			chunkSurfaces = 1;
			outSurfaces = 1;
			mipFaceBytes[0] = topSize;
			mipChunkStride[0] = topSize;
		}

		// Frostbite stores mips largest-first (mip 0, mip 1, ..., mip N-1), with all slices of a mip contiguous.
		// s&box Texture.WithData expects smallest-first (mip N-1 down to mip 0), with all output faces contiguous.
		var mipOffsets = new int[validMips];
		int cursor = 0;
		int outTotalBytes = 0;
		for ( int mip = 0; mip < validMips; mip++ )
		{
			mipOffsets[mip] = cursor;
			cursor += mipChunkStride[mip];
			outTotalBytes += mipFaceBytes[mip] * outSurfaces;
		}

		byte[] uploadData;
		if ( !needsExpand && validMips == 1 )
		{
			int len = mipFaceBytes[0] * outSurfaces;
			uploadData = rawPixels.Length == len
				? rawPixels
				: rawPixels.AsSpan( 0, len ).ToArray();
		}
		else
		{
			using var ms = new MemoryStream( needsExpand ? outTotalBytes * (4 / Math.Max( 1, unitBytes )) : outTotalBytes );
			for ( int mip = validMips - 1; mip >= 0; mip-- )
			{
				int copyLen = mipFaceBytes[mip] * outSurfaces;
				var span = rawPixels.AsSpan( mipOffsets[mip], copyLen );
				if ( needsExpand )
					ms.Write( TextureResource.ExpandToRgba( span, tex.RawFormat ) );
				else
					ms.Write( span );
			}
			uploadData = ms.ToArray();
		}

		return outSurfaces == 6
			? Texture.CreateCube( outWidth, outHeight, format ).WithName( Path ).WithMips( validMips ).WithStaticUsage().WithData( uploadData ).Finish()
			: Texture.Create( outWidth, outHeight, format ).WithName( Path ).WithMips( validMips ).WithStaticUsage().WithData( uploadData ).Finish();
	}
}
