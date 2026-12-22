namespace IWEngine.Formats;

/// <summary>
/// Bit-exact Treyarch T6 (Black Ops II) packed vertex, quaternion, and color unpacking utilities.
/// </summary>
internal static class T6Packing
{
	/// <summary>
	/// Unpacks a T6 32-bit "third-based" 10-10-10 PackedUnitVec into a normalized <see cref="Vector3"/>.
	/// </summary>
	public static Vector3 UnpackUnitVec( uint packed )
	{
		uint u0 = (packed >> 0) & 0x3FFu;
		uint u1 = (packed >> 10) & 0x3FFu;
		uint u2 = (packed >> 20) & 0x3FFu;

		float x = (BitConverter.UInt32BitsToSingle( u0 - 2u * (u0 & 0x200u) + 0x40400000u ) - 3.0f) * 8208.0312f;
		float y = (BitConverter.UInt32BitsToSingle( u1 - 2u * (u1 & 0x200u) + 0x40400000u ) - 3.0f) * 8208.0312f;
		float z = (BitConverter.UInt32BitsToSingle( u2 - 2u * (u2 & 0x200u) + 0x40400000u ) - 3.0f) * 8208.0312f;

		var v = new Vector3( x, y, z );
		float len = v.Length;
		if ( !float.IsFinite( len ) || len < 1e-5f )
			return Vector3.Up;
		return v / len;
	}

	/// <summary>
	/// Unpacks a T6 32-bit PackedTexCoords (two IEEE-754 half floats: U in low 16 bits, V in high 16 bits).
	/// </summary>
	public static Vector2 UnpackTexCoords( uint packed )
	{
		ushort lo = (ushort)(packed & 0xFFFFu);
		ushort hi = (ushort)((packed >> 16) & 0xFFFFu);
		float u = (float)BitConverter.UInt16BitsToHalf( lo );
		float v = (float)BitConverter.UInt16BitsToHalf( hi );
		if ( !float.IsFinite( u ) ) u = 0f;
		if ( !float.IsFinite( v ) ) v = 0f;
		return new Vector2( u, v );
	}

	/// <summary>
	/// Unpacks a T6 32-bit GfxColor (RGBA8888) into a <see cref="Color32"/>.
	/// </summary>
	public static Color32 UnpackGfxColor( uint packed )
	{
		byte r = (byte)(packed & 0xFFu);
		byte g = (byte)((packed >> 8) & 0xFFu);
		byte b = (byte)((packed >> 16) & 0xFFu);
		byte a = (byte)((packed >> 24) & 0xFFu);
		return new Color32( r, g, b, a );
	}

	/// <summary>
	/// Converts a signed 16-bit quantized quaternion component into [-1, 1].
	/// </summary>
	public static float QuatInt16ToFloat( short q )
	{
		return q == short.MinValue ? -1.0f : q / 32767.0f;
	}

	/// <summary>
	/// Unpacks a 4-component int16 quaternion into a normalized <see cref="Rotation"/>.
	/// </summary>
	public static Rotation UnpackQuat4( short x, short y, short z, short w )
	{
		float fx = QuatInt16ToFloat( x );
		float fy = QuatInt16ToFloat( y );
		float fz = QuatInt16ToFloat( z );
		float fw = QuatInt16ToFloat( w );
		float len = MathF.Sqrt( fx * fx + fy * fy + fz * fz + fw * fw );
		if ( len < 1e-5f )
			return Rotation.Identity;
		float inv = 1.0f / len;
		return new Rotation( fx * inv, fy * inv, fz * inv, fw * inv );
	}

	/// <summary>
	/// Unpacks a 2-component Z-axis half-quaternion (z, w) into a normalized <see cref="Rotation"/>.
	/// </summary>
	public static Rotation UnpackQuat2( short z, short w )
	{
		float fz = QuatInt16ToFloat( z );
		float fw = QuatInt16ToFloat( w );
		float len = MathF.Sqrt( fz * fz + fw * fw );
		if ( len < 1e-5f )
			return Rotation.Identity;
		float inv = 1.0f / len;
		return new Rotation( 0f, 0f, fz * inv, fw * inv );
	}
}
