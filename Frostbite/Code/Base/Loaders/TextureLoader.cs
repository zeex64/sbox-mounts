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
		int surfaces = tex.Type == FrostbiteTextureType.Cube ? 6 : 1;

		// Determine how many valid mips exist starting from mip 0 (largest) in the chunk.
		int validMips = 0;
		int totalNeeded = 0;
		var mipByteCounts = new int[tex.MipCount];
		for ( int mip = 0; mip < tex.MipCount; mip++ )
		{
			int mw = Math.Max( 1, tex.Width >> mip );
			int mh = Math.Max( 1, tex.Height >> mip );
			int expectedFaceSize = TextureResource.MipByteSize( mw, mh, unitBytes, compressed );
			int faceBytes = expectedFaceSize;
			int levelBytes = faceBytes * surfaces;
			if ( totalNeeded + levelBytes > rawPixels.Length )
				break;
			mipByteCounts[mip] = faceBytes;
			totalNeeded += levelBytes;
			validMips++;
		}

		if ( validMips == 0 )
		{
			// Fallback: take top mip slice directly if chunk is single-surface/single-mip
			int topSize = TextureResource.MipByteSize( tex.Width, tex.Height, unitBytes, compressed );
			if ( rawPixels.Length < topSize )
				throw new InvalidDataException( $"Texture '{resource.Name}' chunk too small ({rawPixels.Length} < {topSize})." );
			validMips = 1;
			surfaces = 1;
			mipByteCounts[0] = topSize;
		}

		// Frostbite stores mips largest-first (mip 0, mip 1, ..., mip N-1), with all faces of a mip contiguous.
		// s&box Texture.WithData expects smallest-first (mip N-1 down to mip 0), with all faces of each mip contiguous.
		var mipOffsets = new int[validMips];
		int cursor = 0;
		for ( int mip = 0; mip < validMips; mip++ )
		{
			mipOffsets[mip] = cursor;
			cursor += mipByteCounts[mip] * surfaces;
		}

		byte[] uploadData;
		if ( !needsExpand && validMips == 1 )
		{
			uploadData = rawPixels.Length == mipByteCounts[0] * surfaces
				? rawPixels
				: rawPixels.AsSpan( 0, mipByteCounts[0] * surfaces ).ToArray();
		}
		else
		{
			using var ms = new MemoryStream( needsExpand ? cursor * (4 / Math.Max( 1, unitBytes )) : cursor );
			for ( int mip = validMips - 1; mip >= 0; mip-- )
			{
				int levelLen = mipByteCounts[mip] * surfaces;
				var span = rawPixels.AsSpan( mipOffsets[mip], levelLen );
				if ( needsExpand )
					ms.Write( TextureResource.ExpandToRgba( span, tex.RawFormat ) );
				else
					ms.Write( span );
			}
			uploadData = ms.ToArray();
		}

		return surfaces == 6
			? Texture.CreateCube( tex.Width, tex.Height, format ).WithName( Path ).WithMips( validMips ).WithStaticUsage().WithData( uploadData ).Finish()
			: Texture.Create( tex.Width, tex.Height, format ).WithName( Path ).WithMips( validMips ).WithStaticUsage().WithData( uploadData ).Finish();
	}
}
