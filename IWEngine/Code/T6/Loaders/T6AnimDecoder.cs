using IWEngine.Formats;
using IWEngine.T6;
using IWEngine.Zone;

namespace IWEngine.T6.Loaders;

/// <summary>
/// Decodes Treyarch T6 (Black Ops II) <c>XAnimParts</c> keyframe streams into ready-to-sample
/// bone rotation/translation tracks and animation notifies.
/// </summary>
internal sealed class T6AnimClip
{
	public sealed class BoneTrack
	{
		public string BoneName { get; init; }
		public bool HasRotation { get; set; }
		public bool HasTranslation { get; set; }
		public ushort[] RotFrames { get; set; }
		public Rotation[] RotValues { get; set; }
		public ushort[] TransFrames { get; set; }
		public Vector3[] TransValues { get; set; }
	}

	public readonly record struct Notify( string Name, float Time );

	public string Name { get; init; }
	public int NumFrames { get; init; }
	public float FrameRate { get; init; }
	public float Duration => FrameRate > 0.01f ? Math.Max( 1, NumFrames ) / FrameRate : 0f;
	public bool IsLooping { get; init; }
	public bool IsDelta { get; init; }
	public bool IsAdditive => false;
	public byte AssetType { get; init; }
	public List<Notify> Notifies { get; init; } = [];
	public Dictionary<string, BoneTrack> Tracks { get; init; } = new( StringComparer.OrdinalIgnoreCase );

	public bool SampleBone( string boneName, float frame, out Rotation rot, out bool hasRot, out Vector3 trans, out bool hasTrans )
	{
		if ( !Tracks.TryGetValue( boneName, out var track ) )
		{
			rot = Rotation.Identity;
			trans = Vector3.Zero;
			hasRot = false;
			hasTrans = false;
			return false;
		}

		hasRot = track.HasRotation && track.RotValues is { Length: > 0 };
		rot = hasRot ? SampleRotation( track.RotFrames, track.RotValues, frame ) : Rotation.Identity;

		hasTrans = track.HasTranslation && track.TransValues is { Length: > 0 };
		trans = hasTrans ? SampleTranslation( track.TransFrames, track.TransValues, frame ) : Vector3.Zero;
		return hasRot || hasTrans;
	}

	static Rotation SampleRotation( ushort[] frames, Rotation[] values, float frame )
	{
		if ( values.Length == 1 || frames == null || frames.Length <= 1 )
			return values[0];

		if ( frame <= frames[0] ) return values[0];
		int last = frames.Length - 1;
		if ( frame >= frames[last] ) return values[last];

		int lo = 0, hi = last;
		while ( lo + 1 < hi )
		{
			int mid = (lo + hi) >> 1;
			if ( frames[mid] <= frame ) lo = mid;
			else hi = mid;
		}

		float span = frames[hi] - frames[lo];
		float t = span > 1e-4f ? (frame - frames[lo]) / span : 0f;
		return Rotation.Slerp( values[lo], values[hi], Math.Clamp( t, 0f, 1f ) );
	}

	static Vector3 SampleTranslation( ushort[] frames, Vector3[] values, float frame )
	{
		if ( values.Length == 1 || frames == null || frames.Length <= 1 )
			return values[0];

		if ( frame <= frames[0] ) return values[0];
		int last = frames.Length - 1;
		if ( frame >= frames[last] ) return values[last];

		int lo = 0, hi = last;
		while ( lo + 1 < hi )
		{
			int mid = (lo + hi) >> 1;
			if ( frames[mid] <= frame ) lo = mid;
			else hi = mid;
		}

		float span = frames[hi] - frames[lo];
		float t = span > 1e-4f ? (frame - frames[lo]) / span : 0f;
		return Vector3.Lerp( values[lo], values[hi], Math.Clamp( t, 0f, 1f ) );
	}
}

internal static class T6AnimDecoder
{
	const int PartNoQuat = 0;
	const int PartHalfQuat = 1;
	const int PartFullQuat = 2;
	const int PartHalfQuatNoSize = 3;
	const int PartFullQuatNoSize = 4;
	const int PartSmallTrans = 5;
	const int PartFullTrans = 6;
	const int PartTransNoSize = 7;
	const int PartNoTrans = 8;
	const int PartAll = 9;

	public static T6AnimClip Decode( ZoneMemory mem, ZonePtr animPtr )
	{
		if ( animPtr.IsNull )
			return null;

		string name = mem.ReadStringField( animPtr, T6Offsets.XAnimParts.name ) ?? $"xanim_{animPtr.Block}_{animPtr.Offset:x}";
		int dataByteCount = mem.ReadUInt16( animPtr, T6Offsets.XAnimParts.dataByteCount );
		int dataShortCount = mem.ReadUInt16( animPtr, T6Offsets.XAnimParts.dataShortCount );
		int dataIntCount = mem.ReadUInt16( animPtr, T6Offsets.XAnimParts.dataIntCount );
		int randomDataByteCount = mem.ReadUInt16( animPtr, T6Offsets.XAnimParts.randomDataByteCount );
		int numFrames = mem.ReadUInt16( animPtr, T6Offsets.XAnimParts.numframes );
		bool isLoop = mem.ReadByte( animPtr, T6Offsets.XAnimParts.bLoop ) != 0;
		bool isDelta = mem.ReadByte( animPtr, T6Offsets.XAnimParts.bDelta ) != 0;
		int notifyCount = mem.ReadByte( animPtr, T6Offsets.XAnimParts.notifyCount );
		byte assetType = mem.ReadByte( animPtr, T6Offsets.XAnimParts.assetType );
		int randomDataShortCount = (int)mem.ReadUInt32( animPtr, T6Offsets.XAnimParts.randomDataShortCount );
		int indexCount = (int)mem.ReadUInt32( animPtr, T6Offsets.XAnimParts.indexCount );
		float framerate = mem.ReadSingle( animPtr, T6Offsets.XAnimParts.framerate );
		if ( !float.IsFinite( framerate ) || framerate <= 0.01f )
			framerate = 30f;

		Span<int> boneCount = stackalloc int[10];
		for ( int i = 0; i < 10; i++ )
			boneCount[i] = mem.ReadByte( animPtr, T6Offsets.XAnimParts.boneCount + i );

		int totalBones = boneCount[PartAll];
		var namesPtr = mem.ReadPtr( animPtr, T6Offsets.XAnimParts.names );
		var dataBytePtr = mem.ReadPtr( animPtr, T6Offsets.XAnimParts.dataByte );
		var dataShortPtr = mem.ReadPtr( animPtr, T6Offsets.XAnimParts.dataShort );
		var dataIntPtr = mem.ReadPtr( animPtr, T6Offsets.XAnimParts.dataInt );
		var randomDataShortPtr = mem.ReadPtr( animPtr, T6Offsets.XAnimParts.randomDataShort );
		var randomDataBytePtr = mem.ReadPtr( animPtr, T6Offsets.XAnimParts.randomDataByte );
		var indicesPtr = mem.ReadPtr( animPtr, T6Offsets.XAnimParts.indices );
		var notifyPtr = mem.ReadPtr( animPtr, T6Offsets.XAnimParts.notify );

		var tracks = new T6AnimClip.BoneTrack[totalBones];
		for ( int i = 0; i < totalBones; i++ )
		{
			string bName = $"bone_{i}";
			if ( !namesPtr.IsNull )
			{
				string s = mem.GetScriptString( mem.ReadUInt16( namesPtr, i * 2 ) );
				if ( !string.IsNullOrEmpty( s ) )
					bName = s;
			}
			tracks[i] = new T6AnimClip.BoneTrack { BoneName = bName };
		}

		var dataByte = !dataBytePtr.IsNull && dataByteCount > 0 ? mem.GetSpan( dataBytePtr, dataByteCount ) : ReadOnlySpan<byte>.Empty;
		short[] dataShort = ReadInt16Array( mem, dataShortPtr, dataShortCount );
		int[] dataInt = ReadInt32Array( mem, dataIntPtr, dataIntCount );
		var randByte = !randomDataBytePtr.IsNull && randomDataByteCount > 0 ? mem.GetSpan( randomDataBytePtr, randomDataByteCount ) : ReadOnlySpan<byte>.Empty;
		short[] randShort = ReadInt16Array( mem, randomDataShortPtr, randomDataShortCount );
		ushort[] indices = ReadUInt16Array( mem, indicesPtr, indexCount );

		bool useByteIndices = numFrames < 256;
		int dbPos = 0, dsPos = 0, diPos = 0, rbPos = 0, rsPos = 0, idxPos = 0;

		ushort[] ReadPackedIndices( ushort storedSize, ReadOnlySpan<byte> db )
		{
			int count = storedSize + 1;
			var result = new ushort[count];
			if ( useByteIndices )
			{
				for ( int k = 0; k < count && dbPos < db.Length; k++ )
					result[k] = db[dbPos++];
				return result;
			}
			if ( storedSize >= 64 )
			{
				for ( int k = 0; k < count && idxPos < indices.Length; k++ )
					result[k] = indices[idxPos++];
				int skip = ((count - 2) / 256) + 2;
				dsPos = Math.Min( dataShort.Length, dsPos + skip );
				return result;
			}
			for ( int k = 0; k < count && dsPos < dataShort.Length; k++ )
				result[k] = (ushort)dataShort[dsPos++];
			return result;
		}

		Vector3 ReadFloat3()
		{
			float x = diPos < dataInt.Length ? BitConverter.Int32BitsToSingle( dataInt[diPos++] ) : 0f;
			float y = diPos < dataInt.Length ? BitConverter.Int32BitsToSingle( dataInt[diPos++] ) : 0f;
			float z = diPos < dataInt.Length ? BitConverter.Int32BitsToSingle( dataInt[diPos++] ) : 0f;
			return new Vector3( x, y, z );
		}

		try
		{
			int boneIndex = boneCount[PartNoQuat];

			for ( int i = 0; i < boneCount[PartHalfQuat] && boneIndex < totalBones; i++, boneIndex++ )
			{
				if ( dsPos >= dataShort.Length ) break;
				ushort storedSize = (ushort)dataShort[dsPos++];
				int frameCount = storedSize + 1;
				var frameIndices = ReadPackedIndices( storedSize, dataByte );
				var rots = new Rotation[frameCount];
				for ( int f = 0; f < frameCount && rsPos + 1 < randShort.Length; f++ )
				{
					rots[f] = T6Packing.UnpackQuat2( randShort[rsPos], randShort[rsPos + 1] );
					rsPos += 2;
				}
				tracks[boneIndex].HasRotation = true;
				tracks[boneIndex].RotFrames = frameIndices;
				tracks[boneIndex].RotValues = rots;
			}

			for ( int i = 0; i < boneCount[PartFullQuat] && boneIndex < totalBones; i++, boneIndex++ )
			{
				if ( dsPos >= dataShort.Length ) break;
				ushort storedSize = (ushort)dataShort[dsPos++];
				int frameCount = storedSize + 1;
				var frameIndices = ReadPackedIndices( storedSize, dataByte );
				var rots = new Rotation[frameCount];
				for ( int f = 0; f < frameCount && rsPos + 3 < randShort.Length; f++ )
				{
					rots[f] = T6Packing.UnpackQuat4( randShort[rsPos], randShort[rsPos + 1], randShort[rsPos + 2], randShort[rsPos + 3] );
					rsPos += 4;
				}
				tracks[boneIndex].HasRotation = true;
				tracks[boneIndex].RotFrames = frameIndices;
				tracks[boneIndex].RotValues = rots;
			}

			for ( int i = 0; i < boneCount[PartHalfQuatNoSize] && boneIndex < totalBones; i++, boneIndex++ )
			{
				if ( dsPos + 1 >= dataShort.Length ) break;
				var rot = T6Packing.UnpackQuat2( dataShort[dsPos], dataShort[dsPos + 1] );
				dsPos += 2;
				tracks[boneIndex].HasRotation = true;
				tracks[boneIndex].RotFrames = [0];
				tracks[boneIndex].RotValues = [rot];
			}

			for ( int i = 0; i < boneCount[PartFullQuatNoSize] && boneIndex < totalBones; i++, boneIndex++ )
			{
				if ( dsPos + 3 >= dataShort.Length ) break;
				var rot = T6Packing.UnpackQuat4( dataShort[dsPos], dataShort[dsPos + 1], dataShort[dsPos + 2], dataShort[dsPos + 3] );
				dsPos += 4;
				tracks[boneIndex].HasRotation = true;
				tracks[boneIndex].RotFrames = [0];
				tracks[boneIndex].RotValues = [rot];
			}

			for ( int i = 0; i < boneCount[PartSmallTrans]; i++ )
			{
				if ( dbPos >= dataByte.Length || dsPos >= dataShort.Length ) break;
				int b = dataByte[dbPos++];
				ushort storedSize = (ushort)dataShort[dsPos++];
				int frameCount = storedSize + 1;
				var mins = ReadFloat3();
				var size = ReadFloat3();
				var frameIndices = ReadPackedIndices( storedSize, dataByte );
				var vals = new Vector3[frameCount];
				for ( int f = 0; f < frameCount && rbPos + 2 < randByte.Length; f++ )
				{
					vals[f] = new Vector3(
						mins.x + randByte[rbPos + 0] * size.x,
						mins.y + randByte[rbPos + 1] * size.y,
						mins.z + randByte[rbPos + 2] * size.z );
					rbPos += 3;
				}
				if ( b < totalBones )
				{
					tracks[b].HasTranslation = true;
					tracks[b].TransFrames = frameIndices;
					tracks[b].TransValues = vals;
				}
			}

			for ( int i = 0; i < boneCount[PartFullTrans]; i++ )
			{
				if ( dbPos >= dataByte.Length || dsPos >= dataShort.Length ) break;
				int b = dataByte[dbPos++];
				ushort storedSize = (ushort)dataShort[dsPos++];
				int frameCount = storedSize + 1;
				var mins = ReadFloat3();
				var size = ReadFloat3();
				var frameIndices = ReadPackedIndices( storedSize, dataByte );
				var vals = new Vector3[frameCount];
				for ( int f = 0; f < frameCount && rsPos + 2 < randShort.Length; f++ )
				{
					ushort vx = (ushort)randShort[rsPos + 0];
					ushort vy = (ushort)randShort[rsPos + 1];
					ushort vz = (ushort)randShort[rsPos + 2];
					vals[f] = new Vector3(
						mins.x + vx * size.x,
						mins.y + vy * size.y,
						mins.z + vz * size.z );
					rsPos += 3;
				}
				if ( b < totalBones )
				{
					tracks[b].HasTranslation = true;
					tracks[b].TransFrames = frameIndices;
					tracks[b].TransValues = vals;
				}
			}

			for ( int i = 0; i < boneCount[PartTransNoSize]; i++ )
			{
				if ( dbPos >= dataByte.Length ) break;
				int b = dataByte[dbPos++];
				var c = ReadFloat3();
				if ( b < totalBones )
				{
					tracks[b].HasTranslation = true;
					tracks[b].TransFrames = [0];
					tracks[b].TransValues = [c];
				}
			}

			dbPos = Math.Min( dataByte.Length, dbPos + boneCount[PartNoTrans] );
		}
		catch { }

		var notifies = new List<T6AnimClip.Notify>( notifyCount );
		if ( !notifyPtr.IsNull && notifyCount > 0 )
		{
			for ( int i = 0; i < notifyCount; i++ )
			{
				var nPtr = notifyPtr.Add( i * T6Offsets.XAnimNotifyInfo.Size );
				string nName = mem.GetScriptString( mem.ReadUInt16( nPtr, T6Offsets.XAnimNotifyInfo.name ) );
				float time = mem.ReadSingle( nPtr, T6Offsets.XAnimNotifyInfo.time );
				if ( !string.IsNullOrEmpty( nName ) )
					notifies.Add( new T6AnimClip.Notify( nName, time ) );
			}
		}

		var dict = new Dictionary<string, T6AnimClip.BoneTrack>( totalBones, StringComparer.OrdinalIgnoreCase );
		foreach ( var tr in tracks )
		{
			if ( !string.IsNullOrEmpty( tr.BoneName ) )
				dict[tr.BoneName] = tr;
		}

		return new T6AnimClip
		{
			Name = name,
			NumFrames = Math.Max( 1, numFrames ),
			FrameRate = framerate,
			IsLooping = isLoop,
			IsDelta = isDelta,
			AssetType = assetType,
			Notifies = notifies,
			Tracks = dict,
		};
	}

	static short[] ReadInt16Array( ZoneMemory mem, ZonePtr ptr, int count )
	{
		if ( ptr.IsNull || count <= 0 ) return [];
		var bytes = mem.GetSpan( ptr, count * 2 );
		var arr = new short[count];
		for ( int i = 0; i < count; i++ )
			arr[i] = BinaryPrimitives.ReadInt16LittleEndian( bytes.Slice( i * 2, 2 ) );
		return arr;
	}

	static ushort[] ReadUInt16Array( ZoneMemory mem, ZonePtr ptr, int count )
	{
		if ( ptr.IsNull || count <= 0 ) return [];
		var bytes = mem.GetSpan( ptr, count * 2 );
		var arr = new ushort[count];
		for ( int i = 0; i < count; i++ )
			arr[i] = BinaryPrimitives.ReadUInt16LittleEndian( bytes.Slice( i * 2, 2 ) );
		return arr;
	}

	static int[] ReadInt32Array( ZoneMemory mem, ZonePtr ptr, int count )
	{
		if ( ptr.IsNull || count <= 0 ) return [];
		var bytes = mem.GetSpan( ptr, count * 4 );
		var arr = new int[count];
		for ( int i = 0; i < count; i++ )
			arr[i] = BinaryPrimitives.ReadInt32LittleEndian( bytes.Slice( i * 4, 4 ) );
		return arr;
	}
}
