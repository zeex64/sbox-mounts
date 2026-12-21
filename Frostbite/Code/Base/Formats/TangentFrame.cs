namespace Frostbite;

/// <summary>Decodes Skate's 32-bit packed vertex tangent frame (vertex usage 0x34, formats 12/13).</summary>
internal static class TangentFrameDecoder
{
	const double ComponentScale = 255.0 * 1.4142135623730951; // 255 * sqrt(2)

	static readonly (int A, int B)[] MinorAxes = [(2, 1), (2, 1), (0, 2), (0, 2), (0, 1), (0, 1)];
	static readonly (int Axis, double Sign)[] ReferenceAxes = [(2, 1.0), (2, -1.0), (0, 1.0), (0, -1.0), (0, -1.0), (0, 1.0)];

	public static (Vector3 Normal, Vector4 Tangent) Decode( byte b0, byte b1, byte b2, byte b3 )
	{
		int face = Math.Min( b3 & 7, 5 );
		double first = (((b3 >> 4) & 1) * 256 + b0) - 256.0;
		double second = (((b3 >> 5) & 1) * 256 + b1) - 256.0;

		double nx = 0, ny = 0, nz = 0;
		void SetAxis( int axis, double val )
		{
			if ( axis == 0 ) nx = val;
			else if ( axis == 1 ) ny = val;
			else nz = val;
		}

		double v0 = first / ComponentScale;
		double v1 = second / ComponentScale;
		SetAxis( MinorAxes[face].A, v0 );
		SetAxis( MinorAxes[face].B, v1 );
		double rest = Math.Max( 0.0, 1.0 - v0 * v0 - v1 * v1 );
		SetAxis( face / 2, ((face & 1) != 0 ? -1.0 : 1.0) * Math.Sqrt( rest ) );

		// Reference vector projected onto tangent plane
		double rx = 0, ry = 0, rz = 0;
		var refInfo = ReferenceAxes[face];
		if ( refInfo.Axis == 0 ) rx = refInfo.Sign;
		else if ( refInfo.Axis == 1 ) ry = refInfo.Sign;
		else rz = refInfo.Sign;

		double d = rx * nx + ry * ny + rz * nz;
		double r1x = rx - nx * d;
		double r1y = ry - ny * d;
		double r1z = rz - nz * d;
		double r1Len = Math.Sqrt( r1x * r1x + r1y * r1y + r1z * r1z );
		if ( r1Len > 1e-12 )
		{
			r1x /= r1Len; r1y /= r1Len; r1z /= r1Len;
		}
		else
		{
			r1x = rx; r1y = ry; r1z = rz;
		}

		// r2 = normal x r1
		double r2x = ny * r1z - nz * r1y;
		double r2y = nz * r1x - nx * r1z;
		double r2z = nx * r1y - ny * r1x;

		double angle = (((b3 >> 6) & 3) * 90.0 + b2 * (90.0 / 255.0)) * (Math.PI / 180.0);
		double ca = Math.Cos( angle );
		double sa = Math.Sin( angle );

		var normal = new Vector3( (float)nx, (float)ny, (float)nz );
		var tangent = new Vector3(
			(float)(r1x * ca + r2x * sa),
			(float)(r1y * ca + r2y * sa),
			(float)(r1z * ca + r2z * sa) );
		float bitangentSign = (b3 & 0x08) != 0 ? -1f : 1f;

		return (normal, new Vector4( tangent.x, tangent.y, tangent.z, bitangentSign ));
	}
}
