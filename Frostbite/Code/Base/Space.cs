using System.Numerics;

namespace Frostbite;

/// <summary>
/// Converts from Frostbite's right-handed metres (X right, Y up, Z back / -Z forward)
/// to s&amp;box's right-handed inches (X forward, Y left, Z up).
/// Determinant of the basis change is +1 (pure rotation, preserves triangle winding).
/// </summary>
internal static class Space
{
	public const float Scale = 39.3700787f;

	public static Vector3 Direction( float x, float y, float z ) => new( -z, -x, y );
	public static Vector3 Direction( Vector3 v ) => new( -v.z, -v.x, v.y );
	public static Vector3 Position( float x, float y, float z ) => new( -z * Scale, -x * Scale, y * Scale );
	public static Vector3 Position( Vector3 v ) => new( -v.z * Scale, -v.x * Scale, v.y * Scale );

	public static Rotation Rotate( float qx, float qy, float qz, float qw ) =>
		new( -qz, -qx, qy, qw );

	public static Rotation Rotate( Quaternion q ) =>
		new( -q.Z, -q.X, q.Y, q.W );

	/// <summary>
	/// Converts a Frostbite LinearTransform (rows: right, up, forward, trans in metres)
	/// into an s&amp;box Matrix4x4 (in inches).
	/// For basis change C mapping (x,y,z) -> (-z, -x, y): M_sbox = C^T * M_fb * C.
	/// </summary>
	public static Matrix4x4 FromLinearTransform( Vector3 right, Vector3 up, Vector3 forward, Vector3 trans )
	{
		// Rows of M_fb are: r0 = right, r1 = up, r2 = forward, r3 = trans
		// Rows of C^T * M_fb are: (-r2, -r0, r1)
		// Columns transformed by C: v -> (-v.z, -v.x, v.y)
		var sx = Direction( -forward );
		var sy = Direction( -right );
		var sz = Direction( up );
		var st = Position( trans );
		return new Matrix4x4(
			sx.x, sx.y, sx.z, 0,
			sy.x, sy.y, sy.z, 0,
			sz.x, sz.y, sz.z, 0,
			st.x, st.y, st.z, 1 );
	}

	/// <summary>Converts a Frostbite 4x4 row-vector matrix (metres) to s&amp;box Matrix4x4 (inches).</summary>
	public static Matrix4x4 FromFrostbiteMatrix( Matrix4x4 m )
	{
		var right = new Vector3( m.M11, m.M12, m.M13 );
		var up = new Vector3( m.M21, m.M22, m.M23 );
		var forward = new Vector3( m.M31, m.M32, m.M33 );
		var trans = new Vector3( m.M41, m.M42, m.M43 );
		return FromLinearTransform( right, up, forward, trans );
	}

	public static Vector3 TransformPoint( this Matrix4x4 matrix, Vector3 v )
	{
		var r = System.Numerics.Vector3.Transform( new System.Numerics.Vector3( v.x, v.y, v.z ), matrix );
		return new Vector3( r.X, r.Y, r.Z );
	}

	public static Vector3 TransformNormal( this Matrix4x4 matrix, Vector3 v )
	{
		var r = System.Numerics.Vector3.TransformNormal( new System.Numerics.Vector3( v.x, v.y, v.z ), matrix );
		var res = new Vector3( r.X, r.Y, r.Z );
		float len = res.Length;
		return len > 1e-6f ? res / len : Vector3.Up;
	}

	public static Matrix4x4 NormalMatrix( Matrix4x4 matrix )
	{
		matrix.Translation = System.Numerics.Vector3.Zero;
		return Matrix4x4.Invert( matrix, out var inv ) ? Matrix4x4.Transpose( inv ) : matrix;
	}

	public static bool TryDecompose( this Matrix4x4 matrix, out Transform transform )
	{
		var x = new Vector3( matrix.M11, matrix.M12, matrix.M13 );
		var y = new Vector3( matrix.M21, matrix.M22, matrix.M23 );
		var z = new Vector3( matrix.M31, matrix.M32, matrix.M33 );
		var scale = new Vector3( x.Length, y.Length, z.Length );
		var position = new Vector3( matrix.M41, matrix.M42, matrix.M43 );

		if ( !float.IsFinite( scale.x ) || !float.IsFinite( scale.y ) || !float.IsFinite( scale.z ) ||
			scale.x < 1e-5f || scale.y < 1e-5f || scale.z < 1e-5f )
		{
			transform = new Transform( position, Rotation.Identity, Vector3.One );
			return false;
		}

		x /= scale.x;
		y /= scale.y;
		z /= scale.z;

		if ( Vector3.Dot( Vector3.Cross( x, y ), z ) < 0 )
		{
			scale.x = -scale.x;
			x = -x;
		}

		var rot = Quaternion.Normalize( Quaternion.CreateFromRotationMatrix( new Matrix4x4(
			x.x, x.y, x.z, 0,
			y.x, y.y, y.z, 0,
			z.x, z.y, z.z, 0,
			0, 0, 0, 1 ) ) );

		transform = new Transform( position, new Rotation( rot.X, rot.Y, rot.Z, rot.W ), scale );
		const float tol = 0.02f;
		return MathF.Abs( Vector3.Dot( x, y ) ) < tol &&
			MathF.Abs( Vector3.Dot( y, z ) ) < tol &&
			MathF.Abs( Vector3.Dot( x, z ) ) < tol;
	}
}
