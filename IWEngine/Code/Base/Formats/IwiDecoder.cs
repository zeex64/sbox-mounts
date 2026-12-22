namespace IWEngine.Formats;

/// <summary>
/// Decodes Infinity Ward / Treyarch IWI image containers (v27) and inline DXGI textures.
/// IWI stores mip levels from smallest to largest; this decoder returns mip chains ordered largest-to-smallest
/// ready for s&amp;box GPU texture upload, decompressing BC4/BC5/RGB24/L8/A8/LA16 to RGBA8888 as needed.
/// </summary>
internal static class IwiDecoder
{
	public sealed class DecodedImage
	{
		public int Width { get; init; }
		public int Height { get; init; }
		public int MipCount { get; init; }
		public bool IsCubeMap { get; init; }
		public bool IsSrgb { get; init; }
		public bool ClampU { get; init; }
		public bool ClampV { get; init; }
		public bool IsDxt5NormalSwizzle { get; init; }
		public ImageFormat Format { get; init; }
		public byte[] Data { get; init; }
	}

	// IWI v27 format codes (T6)
	const byte FmtRgba = 0x01;
	const byte FmtRgb = 0x02;
	const byte FmtLumAlpha = 0x03;
	const byte FmtLum = 0x04;
	const byte FmtAlpha = 0x05;
	const byte FmtDxt1 = 0x0B;
	const byte FmtDxt3 = 0x0C;
	const byte FmtDxt5 = 0x0D;
	const byte FmtDxn = 0x0E;
	const byte FmtRgba16F = 0x13;

	public static DecodedImage Decode( ReadOnlySpan<byte> bytes, bool isSrgb = false, bool isNormalMap = false )
	{
		if ( bytes.Length < 4 || bytes[0] != 'I' || bytes[1] != 'W' || bytes[2] != 'i' )
			throw new InvalidDataException( "Invalid IWI magic." );

		byte version = bytes[3];
		if ( version == 27 )
			return DecodeV27( bytes, isSrgb, isNormalMap );

		throw new NotSupportedException( $"Unsupported IWI version {version}." );
	}

	static DecodedImage DecodeV27( ReadOnlySpan<byte> bytes, bool isSrgb, bool isNormalMap )
	{
		const int HeaderSize = 64;
		if ( bytes.Length < HeaderSize )
			throw new InvalidDataException( "IWI v27 header truncated." );

		byte fmt = bytes[4];
		byte flags = bytes[5];
		int width = BinaryPrimitives.ReadUInt16LittleEndian( bytes.Slice( 6, 2 ) );
		int height = BinaryPrimitives.ReadUInt16LittleEndian( bytes.Slice( 8, 2 ) );
		bool noMips = (flags & 0x02) != 0;
		bool isCube = (flags & 0x04) != 0;
		bool clampU = (flags & 0x40) != 0;
		bool clampV = (flags & 0x80) != 0;
		int faces = isCube ? 6 : 1;

		if ( width <= 0 || height <= 0 )
			throw new InvalidDataException( $"Invalid IWI v27 dimensions {width}x{height}." );

		var (gpuFormat, blockSize, bpp) = MapIwiFormat( fmt );
		int maxDim = Math.Max( width, height );
		int totalMips = noMips ? 1 : (int)Math.Floor( Math.Log2( maxDim ) ) + 1;

		var mipOffsets = new (int Offset, int Size, int W, int H)[totalMips];
		int pos = HeaderSize;
		int loadedMips = 0;

		for ( int mip = totalMips - 1; mip >= 0; mip-- )
		{
			int mw = Math.Max( 1, width >> mip );
			int mh = Math.Max( 1, height >> mip );
			int faceSize = CalcMipSize( mw, mh, blockSize, bpp );
			int levelSize = faceSize * faces;
			if ( pos + levelSize > bytes.Length )
				break;

			mipOffsets[mip] = (pos, levelSize, mw, mh);
			pos += levelSize;
			loadedMips++;
		}

		if ( loadedMips == 0 )
			throw new InvalidDataException( "IWI v27 contains no readable mip levels." );

		int topMip = totalMips - loadedMips;
		int outW = Math.Max( 1, width >> topMip );
		int outH = Math.Max( 1, height >> topMip );
		int outMipCount = loadedMips;

		if ( fmt == FmtDxn )
		{
			return DecodeBc5ToRgba( bytes, mipOffsets, topMip, outMipCount, outW, outH, faces, isCube, clampU, clampV );
		}

		if ( fmt is FmtRgb or FmtLum or FmtAlpha or FmtLumAlpha )
		{
			return DecodeExpandedToRgba( bytes, fmt, mipOffsets, topMip, outMipCount, outW, outH, faces, isCube, isSrgb, clampU, clampV );
		}

		int totalOutBytes = 0;
		for ( int i = 0; i < outMipCount; i++ )
			totalOutBytes += mipOffsets[topMip + i].Size;

		var outData = new byte[totalOutBytes];
		if ( !isCube )
		{
			// s&box Texture2DBuilder expects mip chains ordered smallest -> largest (matching native IWI / VTF layout)
			int dst = 0;
			for ( int i = outMipCount - 1; i >= 0; i-- )
			{
				var m = mipOffsets[topMip + i];
				bytes.Slice( m.Offset, m.Size ).CopyTo( outData.AsSpan( dst, m.Size ) );
				dst += m.Size;
			}
		}
		else
		{
			int dst = 0;
			for ( int i = outMipCount - 1; i >= 0; i-- )
			{
				var m = mipOffsets[topMip + i];
				int faceSize = m.Size / 6;
				for ( int face = 0; face < 6; face++ )
				{
					bytes.Slice( m.Offset + face * faceSize, faceSize ).CopyTo( outData.AsSpan( dst, faceSize ) );
					dst += faceSize;
				}
			}
		}

		return new DecodedImage
		{
			Width = outW,
			Height = outH,
			MipCount = outMipCount,
			IsCubeMap = isCube,
			IsSrgb = isSrgb,
			ClampU = clampU,
			ClampV = clampV,
			IsDxt5NormalSwizzle = isNormalMap && fmt == FmtDxt5,
			Format = gpuFormat,
			Data = outData,
		};
	}

	static DecodedImage DecodeBc5ToRgba(
		ReadOnlySpan<byte> bytes,
		(int Offset, int Size, int W, int H)[] mips,
		int topMip,
		int mipCount,
		int outW,
		int outH,
		int faces,
		bool isCube,
		bool clampU,
		bool clampV )
	{
		int totalOut = 0;
		for ( int i = 0; i < mipCount; i++ )
		{
			var m = mips[topMip + i];
			totalOut += m.W * m.H * 4 * faces;
		}

		var outData = new byte[totalOut];
		int dst = 0;

		for ( int i = mipCount - 1; i >= 0; i-- )
		{
			var m = mips[topMip + i];
			int faceSrcSize = m.Size / faces;
			for ( int face = 0; face < faces; face++ )
			{
				var src = bytes.Slice( m.Offset + face * faceSrcSize, faceSrcSize );
				DecompressBc5Mip( src, m.W, m.H, outData.AsSpan( dst, m.W * m.H * 4 ) );
				dst += m.W * m.H * 4;
			}
		}

		return new DecodedImage
		{
			Width = outW,
			Height = outH,
			MipCount = mipCount,
			IsCubeMap = isCube,
			IsSrgb = false,
			ClampU = clampU,
			ClampV = clampV,
			IsDxt5NormalSwizzle = false,
			Format = ImageFormat.RGBA8888,
			Data = outData,
		};
	}

	static void DecompressBc5Mip( ReadOnlySpan<byte> src, int w, int h, Span<byte> dst )
	{
		int bxCount = Math.Max( 1, (w + 3) / 4 );
		int byCount = Math.Max( 1, (h + 3) / 4 );
		Span<byte> rBlock = stackalloc byte[16];
		Span<byte> gBlock = stackalloc byte[16];

		int srcPos = 0;
		for ( int by = 0; by < byCount; by++ )
		{
			for ( int bx = 0; bx < bxCount; bx++ )
			{
				if ( srcPos + 16 > src.Length ) return;
				DecodeBc4Block( src.Slice( srcPos, 8 ), rBlock );
				DecodeBc4Block( src.Slice( srcPos + 8, 8 ), gBlock );
				srcPos += 16;

				for ( int py = 0; py < 4; py++ )
				{
					int y = by * 4 + py;
					if ( y >= h ) break;
					for ( int px = 0; px < 4; px++ )
					{
						int x = bx * 4 + px;
						if ( x >= w ) break;
						int bi = py * 4 + px;
						int di = (y * w + x) * 4;
						dst[di + 0] = rBlock[bi];
						dst[di + 1] = gBlock[bi];
						dst[di + 2] = 255;
						dst[di + 3] = 255;
					}
				}
			}
		}
	}

	static void DecompressBc4Mip( ReadOnlySpan<byte> src, int w, int h, Span<byte> dst )
	{
		int bxCount = Math.Max( 1, (w + 3) / 4 );
		int byCount = Math.Max( 1, (h + 3) / 4 );
		Span<byte> cBlock = stackalloc byte[16];

		int srcPos = 0;
		for ( int by = 0; by < byCount; by++ )
		{
			for ( int bx = 0; bx < bxCount; bx++ )
			{
				if ( srcPos + 8 > src.Length ) return;
				DecodeBc4Block( src.Slice( srcPos, 8 ), cBlock );
				srcPos += 8;

				for ( int py = 0; py < 4; py++ )
				{
					int y = by * 4 + py;
					if ( y >= h ) break;
					for ( int px = 0; px < 4; px++ )
					{
						int x = bx * 4 + px;
						if ( x >= w ) break;
						byte v = cBlock[py * 4 + px];
						int di = (y * w + x) * 4;
						dst[di + 0] = v;
						dst[di + 1] = v;
						dst[di + 2] = v;
						dst[di + 3] = 255;
					}
				}
			}
		}
	}

	static void DecodeBc4Block( ReadOnlySpan<byte> blk, Span<byte> out16 )
	{
		byte a0 = blk[0];
		byte a1 = blk[1];
		Span<byte> lut = stackalloc byte[8];
		lut[0] = a0;
		lut[1] = a1;

		if ( a0 > a1 )
		{
			lut[2] = (byte)((6 * a0 + 1 * a1 + 3) / 7);
			lut[3] = (byte)((5 * a0 + 2 * a1 + 3) / 7);
			lut[4] = (byte)((4 * a0 + 3 * a1 + 3) / 7);
			lut[5] = (byte)((3 * a0 + 4 * a1 + 3) / 7);
			lut[6] = (byte)((2 * a0 + 5 * a1 + 3) / 7);
			lut[7] = (byte)((1 * a0 + 6 * a1 + 3) / 7);
		}
		else
		{
			lut[2] = (byte)((4 * a0 + 1 * a1 + 2) / 5);
			lut[3] = (byte)((3 * a0 + 2 * a1 + 2) / 5);
			lut[4] = (byte)((2 * a0 + 3 * a1 + 2) / 5);
			lut[5] = (byte)((1 * a0 + 4 * a1 + 2) / 5);
			lut[6] = 0;
			lut[7] = 255;
		}

		ulong bits = (ulong)blk[2]
			| ((ulong)blk[3] << 8)
			| ((ulong)blk[4] << 16)
			| ((ulong)blk[5] << 24)
			| ((ulong)blk[6] << 32)
			| ((ulong)blk[7] << 40);

		for ( int i = 0; i < 16; i++ )
		{
			out16[i] = lut[(int)((bits >> (i * 3)) & 7)];
		}
	}

	static DecodedImage DecodeExpandedToRgba(
		ReadOnlySpan<byte> bytes,
		byte fmt,
		(int Offset, int Size, int W, int H)[] mips,
		int topMip,
		int mipCount,
		int outW,
		int outH,
		int faces,
		bool isCube,
		bool isSrgb,
		bool clampU,
		bool clampV )
	{
		int totalOut = 0;
		for ( int i = 0; i < mipCount; i++ )
		{
			var m = mips[topMip + i];
			totalOut += m.W * m.H * 4 * faces;
		}

		var outData = new byte[totalOut];
		int dst = 0;

		for ( int i = mipCount - 1; i >= 0; i-- )
		{
			var m = mips[topMip + i];
			int faceSrcSize = m.Size / faces;
			for ( int face = 0; face < faces; face++ )
			{
				var src = bytes.Slice( m.Offset + face * faceSrcSize, faceSrcSize );
				int pxCount = m.W * m.H;

				for ( int p = 0; p < pxCount; p++ )
				{
					switch ( fmt )
					{
						case FmtRgb:
							outData[dst++] = src[p * 3 + 2];
							outData[dst++] = src[p * 3 + 1];
							outData[dst++] = src[p * 3 + 0];
							outData[dst++] = 255;
							break;
						case FmtLum:
							byte l = src[p];
							outData[dst++] = l;
							outData[dst++] = l;
							outData[dst++] = l;
							outData[dst++] = 255;
							break;
						case FmtAlpha:
							outData[dst++] = 255;
							outData[dst++] = 255;
							outData[dst++] = 255;
							outData[dst++] = src[p];
							break;
						case FmtLumAlpha:
							byte la = src[p * 2 + 0];
							byte a = src[p * 2 + 1];
							outData[dst++] = la;
							outData[dst++] = la;
							outData[dst++] = la;
							outData[dst++] = a;
							break;
					}
				}
			}
		}

		return new DecodedImage
		{
			Width = outW,
			Height = outH,
			MipCount = mipCount,
			IsCubeMap = isCube,
			IsSrgb = isSrgb,
			ClampU = clampU,
			ClampV = clampV,
			Format = ImageFormat.RGBA8888,
			Data = outData,
		};
	}

	/// <summary>
	/// Decodes an inline DXGI GfxImageLoadDef embedded directly in a FastFile (lightmaps, reflection probes, small maps).
	/// </summary>
	public static DecodedImage DecodeDxgi( ReadOnlySpan<byte> data, int width, int height, int levelCount, int dxgiFormat, bool isCube, bool isSrgb, bool isNormalMap )
	{
		if ( width <= 0 || height <= 0 || data.Length == 0 )
			return null;

		var (gpuFormat, blockSize, bpp, isBgra, isBc4, isBc5) = MapDxgiFormat( dxgiFormat );
		if ( gpuFormat == ImageFormat.None && !isBc4 && !isBc5 )
			return null;

		int faces = isCube ? 6 : 1;
		int mips = Math.Max( 1, levelCount );
		int expected = 0;
		int validMips = 0;

		for ( int m = 0; m < mips; m++ )
		{
			int mw = Math.Max( 1, width >> m );
			int mh = Math.Max( 1, height >> m );
			int sz = CalcMipSize( mw, mh, blockSize, bpp ) * faces;
			if ( expected + sz > data.Length )
				break;
			expected += sz;
			validMips++;
		}

		if ( validMips == 0 )
			return null;

		if ( isBc4 || isBc5 )
		{
			int totalOut = 0;
			for ( int m = 0; m < validMips; m++ )
				totalOut += Math.Max( 1, width >> m ) * Math.Max( 1, height >> m ) * 4 * faces;

			var expanded = new byte[totalOut];
			int srcPos = 0;
			int dstPos = 0;
			for ( int f = 0; f < faces; f++ )
			{
				for ( int m = 0; m < validMips; m++ )
				{
					int mw = Math.Max( 1, width >> m );
					int mh = Math.Max( 1, height >> m );
					int sz = CalcMipSize( mw, mh, blockSize, bpp );
					if ( isBc5 )
						DecompressBc5Mip( data.Slice( srcPos, sz ), mw, mh, expanded.AsSpan( dstPos, mw * mh * 4 ) );
					else
						DecompressBc4Mip( data.Slice( srcPos, sz ), mw, mh, expanded.AsSpan( dstPos, mw * mh * 4 ) );
					srcPos += sz;
					dstPos += mw * mh * 4;
				}
			}

			return new DecodedImage
			{
				Width = width,
				Height = height,
				MipCount = validMips,
				IsCubeMap = isCube,
				IsSrgb = false,
				IsDxt5NormalSwizzle = false,
				Format = ImageFormat.RGBA8888,
				Data = expanded,
			};
		}

		var outData = data[..expected].ToArray();

		if ( isBgra )
		{
			for ( int i = 0; i + 3 < outData.Length; i += 4 )
			{
				(outData[i], outData[i + 2]) = (outData[i + 2], outData[i]);
			}
		}

		return new DecodedImage
		{
			Width = width,
			Height = height,
			MipCount = validMips,
			IsCubeMap = isCube,
			IsSrgb = isSrgb || dxgiFormat is 29 or 72 or 75 or 78 or 91,
			IsDxt5NormalSwizzle = isNormalMap && dxgiFormat is 77 or 78,
			Format = gpuFormat,
			Data = outData,
		};
	}

	static (ImageFormat Format, int BlockSize, int Bpp) MapIwiFormat( byte fmt ) => fmt switch
	{
		FmtDxt1 => (ImageFormat.DXT1, 8, 0),
		FmtDxt3 => (ImageFormat.DXT3, 16, 0),
		FmtDxt5 => (ImageFormat.DXT5, 16, 0),
		FmtDxn => (ImageFormat.RGBA8888, 16, 0),
		FmtRgba => (ImageFormat.RGBA8888, 0, 4),
		FmtRgb => (ImageFormat.RGBA8888, 0, 3),
		FmtLumAlpha => (ImageFormat.RGBA8888, 0, 2),
		FmtLum => (ImageFormat.RGBA8888, 0, 1),
		FmtAlpha => (ImageFormat.RGBA8888, 0, 1),
		FmtRgba16F => (ImageFormat.RGBA16161616F, 0, 8),
		_ => throw new NotSupportedException( $"Unsupported IWI v27 format 0x{fmt:X2}." )
	};

	static (ImageFormat Format, int BlockSize, int Bpp, bool IsBgra, bool IsBc4, bool IsBc5) MapDxgiFormat( int dxgi ) => dxgi switch
	{
		10 => (ImageFormat.RGBA16161616F, 0, 8, false, false, false),
		28 or 29 => (ImageFormat.RGBA8888, 0, 4, false, false, false),
		87 or 91 => (ImageFormat.RGBA8888, 0, 4, true, false, false),
		61 or 65 => (ImageFormat.I8, 0, 1, false, false, false),
		71 or 72 => (ImageFormat.DXT1, 8, 0, false, false, false),
		74 or 75 => (ImageFormat.DXT3, 16, 0, false, false, false),
		77 or 78 => (ImageFormat.DXT5, 16, 0, false, false, false),
		80 => (ImageFormat.RGBA8888, 8, 0, false, true, false),
		83 => (ImageFormat.RGBA8888, 16, 0, false, false, true),
		_ => (ImageFormat.None, 0, 0, false, false, false),
	};

	static int CalcMipSize( int w, int h, int blockSize, int bpp )
	{
		if ( blockSize > 0 )
		{
			int bx = Math.Max( 1, (w + 3) / 4 );
			int by = Math.Max( 1, (h + 3) / 4 );
			return bx * by * blockSize;
		}
		return w * h * bpp;
	}
}
