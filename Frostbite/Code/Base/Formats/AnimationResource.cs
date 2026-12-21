using System.Buffers.Binary;
using System.Text;

namespace Frostbite;

internal sealed class AnimationChannel
{
	public List<ushort> Frames { get; } = [];
	public List<Vector4> Values { get; } = [];
}

internal sealed class DecodedAntClip
{
	public List<AnimationChannel> Rotations { get; } = [];
	public List<AnimationChannel> Vectors { get; } = [];
	public List<AnimationChannel> Scalars { get; } = [];
}

internal sealed class BakedAnimationClip
{
	public string Name;
	public float Fps;
	public bool Looping;
	public int FrameCount;
	public int BoneCount;
	public Transform[] FrameTransforms; // FrameCount * BoneCount (local transforms in s&box space)
}

/// <summary>
/// Decodes Frostbite ANT animation resources (0x4088BF7E: Eclipse, Frame, VBR, Raw)
/// and resolves stripped-REFL RigAsset / DofSet / ClipControllerAsset / ChannelToDofAsset bindings
/// into per-frame local bone transforms in s&amp;box space.
/// </summary>
internal sealed class AnimationLibrary
{
	public const uint AnimationResourceTypeHash = 0x4088BF7E;

	static readonly Guid TypeClipController = new( "1b4fee39-b54a-bbb3-7341-7843ed8f943f" );
	static readonly Guid TypeEclipseAnim = new( "94638252-52d9-431d-da11-faee855ea117" );
	static readonly Guid TypeRigAsset = new( "eff09df1-81da-e67e-6e55-f06f5aec2b88" );
	static readonly Guid TypeDofSet = new( "c2e4a3c8-1fd2-5f78-c699-04a4e87a5aea" );
	static readonly Guid TypeChannelToDof = new( "f889f113-f698-65f1-fbe5-42369fde8988" );

	static readonly int[][] QuatLanes = [[1, 2, 3], [0, 2, 3], [0, 1, 3], [0, 1, 2]];

	readonly FrostbiteData data;
	readonly Dictionary<Guid, string> animGuidToName = [];
	readonly Dictionary<string, Dictionary<uint, string>> rigDofNamesCache = new( StringComparer.OrdinalIgnoreCase );
	readonly Dictionary<string, uint[]> channelToDofCache = new( StringComparer.OrdinalIgnoreCase );
	bool builtGuidIndex;

	public AnimationLibrary( FrostbiteData data )
	{
		this.data = data;
	}

	void EnsureGuidIndex()
	{
		if ( builtGuidIndex ) return;
		builtGuidIndex = true;

		foreach ( var ebx in data.AllEbx() )
		{
			var n = ebx.Name;
			if ( !n.StartsWith( "animation/", StringComparison.OrdinalIgnoreCase ) &&
				!n.StartsWith( "_af/", StringComparison.OrdinalIgnoreCase ) )
				continue;
			// Only index rig, dof, skeleton, channeltodof, and clip files (fast!)
			if ( n.StartsWith( "animation/", StringComparison.OrdinalIgnoreCase ) &&
				!n.Contains( "rig", StringComparison.OrdinalIgnoreCase ) &&
				!n.Contains( "ds", StringComparison.OrdinalIgnoreCase ) &&
				!n.Contains( "dof", StringComparison.OrdinalIgnoreCase ) &&
				!n.Contains( "skeleton", StringComparison.OrdinalIgnoreCase ) )
				continue;

			try
			{
				var id = EbxDocument.ReadRootIdentity( data.ReadAsset( ebx ) );
				if ( id.FileGuid != Guid.Empty )
					animGuidToName[id.FileGuid] = n;
			}
			catch { }
		}
	}

	/// <summary>Loads DOF ID -> DOF Name (e.g. "Hips.q", "Hips.t", "Deck.q") from a stripped-REFL RigAsset.</summary>
	public Dictionary<uint, string> LoadRigDofNames( string rigEbxName )
	{
		if ( string.IsNullOrEmpty( rigEbxName ) ) return null;
		if ( rigDofNamesCache.TryGetValue( rigEbxName, out var cached ) ) return cached;

		EnsureGuidIndex();
		var asset = data.FindEbx( rigEbxName );
		if ( asset is null ) return rigDofNamesCache[rigEbxName] = null;

		var doc = EbxRawDocument.TryParse( data.ReadAsset( asset ) );
		if ( doc is null ) return rigDofNamesCache[rigEbxName] = null;

		var rigInst = doc.Instances.FirstOrDefault( i => i.TypeGuid == TypeRigAsset );
		if ( rigInst.TypeGuid != TypeRigAsset ) return rigDofNamesCache[rigEbxName] = null;

		// Verified RigAsset offsets:
		//   +0x38 PTR -> DofSets[] (external IMPORTs, 8B each)
		//   +0x48 PTR -> DofIds[] (uint32, 4B each)
		//   +0x50 PTR -> DofSetIdIndices[] (uint32, 4B each)
		if ( !doc.TryReadArray( rigInst.Offset + 0x38, out var dofSetsArr ) ||
			!doc.TryReadArray( rigInst.Offset + 0x48, out var dofIdsArr ) ||
			!doc.TryReadArray( rigInst.Offset + 0x50, out var dofStartsArr ) ||
			dofSetsArr.Count != dofStartsArr.Count )
			return rigDofNamesCache[rigEbxName] = null;

		var dofIds = new uint[dofIdsArr.Count];
		for ( int i = 0; i < dofIds.Length; i++ )
			dofIds[i] = BinaryPrimitives.ReadUInt32LittleEndian( doc.Bytes.AsSpan( doc.EbxdStart + (int)dofIdsArr.Offset + i * 4, 4 ) );

		var starts = new uint[dofStartsArr.Count];
		for ( int i = 0; i < starts.Length; i++ )
			starts[i] = BinaryPrimitives.ReadUInt32LittleEndian( doc.Bytes.AsSpan( doc.EbxdStart + (int)dofStartsArr.Offset + i * 4, 4 ) );

		var map = new Dictionary<uint, string>( dofIds.Length );
		for ( int s = 0; s < dofSetsArr.Count; s++ )
		{
			if ( !doc.TryReadImport( dofSetsArr.Offset + (uint)(s * 8), out var setImp ) ) continue;
			if ( !animGuidToName.TryGetValue( setImp.FileGuid, out var setName ) ) continue;
			var setAsset = data.FindEbx( setName );
			if ( setAsset is null ) continue;

			var setDoc = EbxRawDocument.TryParse( data.ReadAsset( setAsset ) );
			if ( setDoc is null || setDoc.Arrays.Length == 0 ) continue;

			// DofSet LayoutData is an array of ulong (8 bytes each)
			var layoutArr = setDoc.Arrays[0];
			int byteLen = layoutArr.Count * 8;
			int layoutStart = setDoc.EbxdStart + (int)layoutArr.Offset;
			if ( byteLen < 0x20 || layoutStart + byteLen > setDoc.EbxdEnd ) continue;

			var layout = setDoc.Bytes.AsSpan( layoutStart, byteLen );
			uint start = starts[s];
			uint end = s + 1 < starts.Length ? starts[s + 1] : (uint)dofIds.Length;
			uint count = BinaryPrimitives.ReadUInt32LittleEndian( layout.Slice( 4, 4 ) ) + 1;
			uint stringsOff = BinaryPrimitives.ReadUInt32LittleEndian( layout.Slice( 0x10, 4 ) );
			uint stringsLen = BinaryPrimitives.ReadUInt32LittleEndian( layout.Slice( 0x14, 4 ) );
			uint stringsEnd = stringsOff + stringsLen;

			if ( start > end || end > dofIds.Length || count != end - start || stringsEnd > (uint)byteLen )
				continue;

			for ( uint i = 0; i < count; i++ )
			{
				int entryOff = 0x20 + (int)i * 0x20;
				if ( entryOff + 16 > byteLen ) break;
				uint nameRel = BinaryPrimitives.ReadUInt32LittleEndian( layout.Slice( entryOff + 12, 4 ) );
				int strPos = (int)(stringsOff + nameRel);
				if ( strPos < 0 || strPos >= (int)stringsEnd ) continue;
				int nul = layout.Slice( strPos, (int)stringsEnd - strPos ).IndexOf( (byte)0 );
				if ( nul <= 0 ) continue;
				var dofName = Encoding.ASCII.GetString( layout.Slice( strPos, nul ) );
				map.TryAdd( dofIds[start + i], dofName );
			}
		}

		return rigDofNamesCache[rigEbxName] = map;
	}

	uint[] LoadChannelToDofIds( Guid fileGuid )
	{
		EnsureGuidIndex();
		if ( !animGuidToName.TryGetValue( fileGuid, out var name ) )
		{
			// Fast direct lookup for _af/<guid-prefix>/toolchanneltodofassetdata
			var gStr = fileGuid.ToString( "D" );
			name = $"_af/{gStr[..18]}/toolchanneltodofassetdata";
		}

		if ( channelToDofCache.TryGetValue( name, out var cached ) ) return cached;
		var asset = data.FindEbx( name );
		if ( asset is null ) return channelToDofCache[name] = null;

		var doc = EbxRawDocument.TryParse( data.ReadAsset( asset ) );
		if ( doc is null || doc.Arrays.Length == 0 ) return channelToDofCache[name] = null;

		var arr = doc.Arrays[0];
		if ( arr.Count <= 0 || doc.EbxdStart + arr.Offset + arr.Count * 4 > doc.EbxdEnd )
			return channelToDofCache[name] = null;

		var ids = new uint[arr.Count];
		for ( int i = 0; i < arr.Count; i++ )
			ids[i] = BinaryPrimitives.ReadUInt32LittleEndian( doc.Bytes.AsSpan( doc.EbxdStart + (int)arr.Offset + i * 4, 4 ) );

		return channelToDofCache[name] = ids;
	}

	/// <summary>
	/// Loads and bakes a Frostbite ClipControllerAsset (Eclipse animation) onto a target skeleton
	/// with optional bone remapping (for &gt;255 bone skeletons).
	/// </summary>
	public BakedAnimationClip LoadClipForSkeleton( string clipEbxName, string friendlyName, SkeletonResource skeleton, Dictionary<ushort, byte> boneRemap, int finalBoneCount, bool looping = true, int maxFrames = 180 )
	{
		if ( skeleton is null || finalBoneCount <= 0 ) return null;
		var clipAsset = data.FindEbx( clipEbxName );
		if ( clipAsset is null ) return null;

		var doc = EbxRawDocument.TryParse( data.ReadAsset( clipAsset ) );
		if ( doc is null ) return null;

		var ctrl = doc.Instances.FirstOrDefault( i => i.TypeGuid == TypeClipController );
		var animInst = doc.Instances.FirstOrDefault( i => i.TypeGuid == TypeEclipseAnim );
		if ( ctrl.TypeGuid != TypeClipController || animInst.TypeGuid != TypeEclipseAnim )
			return null;

		// Read RigRef (+0x38 IMPORT), TimeScale (+0x50 float), FPS (+0x54 float)
		if ( !doc.TryReadImport( ctrl.Offset + 0x38, out var rigImp ) ) return null;
		EnsureGuidIndex();
		if ( !animGuidToName.TryGetValue( rigImp.FileGuid, out var rigName ) ) return null;

		var dofNames = LoadRigDofNames( rigName );
		if ( dofNames is null || dofNames.Count == 0 ) return null;

		float timeScale = BinaryPrimitives.ReadSingleLittleEndian( doc.Bytes.AsSpan( doc.EbxdStart + (int)ctrl.Offset + 0x50, 4 ) );
		float fps = BinaryPrimitives.ReadSingleLittleEndian( doc.Bytes.AsSpan( doc.EbxdStart + (int)ctrl.Offset + 0x54, 4 ) );
		if ( !float.IsFinite( fps ) || fps <= 0f || fps > 240f ) fps = 60f;
		if ( !float.IsFinite( timeScale ) || timeScale <= 0f ) timeScale = 1f;

		// Read ChannelToDofAsset (+0x28 IMPORT), ResourceId (+0x38 RESREF), EndFrame (+0x50 uint)
		if ( !doc.TryReadImport( animInst.Offset + 0x28, out var mapImp ) ) return null;
		var channelDofs = LoadChannelToDofIds( mapImp.FileGuid );
		if ( channelDofs is null ) return null;

		if ( !doc.TryReadResourceRef( animInst.Offset + 0x38, out ulong resId ) ) return null;
		var animRes = data.FindResource( resId );
		if ( animRes is null || animRes.ResourceType != AnimationResourceTypeHash ) return null;

		var animBytes = data.ReadAsset( animRes );
		var decoded = DecodeEclipse( animBytes );
		if ( decoded is null ) return null;

		int totalChannels = decoded.Rotations.Count + decoded.Vectors.Count + decoded.Scalars.Count;
		if ( channelDofs.Length != totalChannels ) return null;

		uint endFrame = BinaryPrimitives.ReadUInt32LittleEndian( doc.Bytes.AsSpan( doc.EbxdStart + (int)animInst.Offset + 0x50, 4 ) );
		if ( endFrame == 0 )
		{
			foreach ( var ch in decoded.Rotations )
				if ( ch.Frames.Count > 0 ) endFrame = Math.Max( endFrame, ch.Frames[^1] );
		}
		if ( endFrame == 0 || endFrame > 65535 ) return null;

		// Build target bone index -> SkeletonBone mapping
		var targetBones = new SkeletonBone[finalBoneCount];
		var boneNameToTarget = new Dictionary<string, int>( finalBoneCount, StringComparer.OrdinalIgnoreCase );
		if ( boneRemap is null )
		{
			for ( int i = 0; i < finalBoneCount && i < skeleton.Bones.Count; i++ )
			{
				targetBones[i] = skeleton.Bones[i];
				boneNameToTarget[skeleton.Bones[i].Name] = i;
			}
		}
		else
		{
			foreach ( var (origIdx, newIdx) in boneRemap )
			{
				if ( newIdx < finalBoneCount && origIdx < skeleton.Bones.Count )
				{
					targetBones[newIdx] = skeleton.Bones[origIdx];
					boneNameToTarget[skeleton.Bones[origIdx].Name] = newIdx;
				}
			}
		}

		// Map channels to target bones
		var rotTrackForBone = new Dictionary<int, AnimationChannel>();
		var posTrackForBone = new Dictionary<int, AnimationChannel>();
		int chIdx = 0;
		foreach ( var ch in decoded.Rotations )
		{
			uint dof = channelDofs[chIdx++];
			if ( dofNames.TryGetValue( dof, out var dName ) && dName.EndsWith( ".q" ) &&
				boneNameToTarget.TryGetValue( dName[..^2], out int targetIdx ) )
			{
				rotTrackForBone[targetIdx] = ch;
			}
		}
		foreach ( var ch in decoded.Vectors )
		{
			uint dof = channelDofs[chIdx++];
			if ( dofNames.TryGetValue( dof, out var dName ) && dName.EndsWith( ".t" ) &&
				boneNameToTarget.TryGetValue( dName[..^2], out int targetIdx ) )
			{
				posTrackForBone[targetIdx] = ch;
			}
		}

		if ( rotTrackForBone.Count == 0 && posTrackForBone.Count == 0 )
			return null;

		// Sample at 30 FPS (or clip FPS if lower) capped at maxFrames for fast model build & low memory
		float targetFps = Math.Min( fps * timeScale, 30f );
		double durationSec = endFrame / (fps * timeScale);
		int frameCount = Math.Clamp( (int)Math.Ceiling( durationSec * targetFps ) + 1, 2, maxFrames );
		var transforms = new Transform[frameCount * finalBoneCount];

		for ( int f = 0; f < frameCount; f++ )
		{
			double srcFrame = frameCount > 1 ? (double)f / (frameCount - 1) * endFrame : 0.0;
			int row = f * finalBoneCount;

			for ( int b = 0; b < finalBoneCount; b++ )
			{
				var bone = targetBones[b];
				var localPos = bone?.LocalPose.Position ?? Vector3.Zero;
				var localRot = bone?.LocalPose.Rotation ?? Rotation.Identity;

				if ( rotTrackForBone.TryGetValue( b, out var rCh ) )
				{
					var qFb = SampleChannel( rCh, srcFrame, isQuat: true );
					// Frostbite RH Y-up -> s&box RH Z-up: axis (x, y, z) -> (-z, -x, y)
					localRot = new Rotation( -qFb.z, -qFb.x, qFb.y, qFb.w ).Normal;
				}
				if ( posTrackForBone.TryGetValue( b, out var pCh ) )
				{
					var bName = bone?.Name ?? "";
					bool isRootMotion = bName is "Reference" or "AITrajectory" or "Trajectory" or "TrajectoryEnd" or "Connect" or "Connect2" or "Ground";
					if ( !isRootMotion )
					{
						var tFb = SampleChannel( pCh, srcFrame, isQuat: false );
						localPos = Space.Position( new Vector3( tFb.x, tFb.y, tFb.z ) );
					}
				}

				transforms[row + b] = new Transform( localPos, localRot );
			}
		}

		return new BakedAnimationClip
		{
			Name = friendlyName,
			Fps = targetFps,
			Looping = looping,
			FrameCount = frameCount,
			BoneCount = finalBoneCount,
			FrameTransforms = transforms
		};
	}

	/// <summary>Decodes a Frostbite Eclipse animation binary resource (0x4088BF7E).</summary>
	public static DecodedAntClip DecodeEclipse( ReadOnlySpan<byte> bytes )
	{
		if ( bytes.Length < 80 ) return null;

		uint dataSize = BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( 0x38, 4 ) );
		uint dataOffset = BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( 0x3C, 4 ) );
		uint qFormat = BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( 0x24, 4 ) );
		uint vFormat = BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( 0x28, 4 ) );
		uint fFormat = BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( 0x2C, 4 ) );
		uint timeFormat = BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( 0x30, 4 ) );

		if ( dataOffset < 80 || dataOffset > (uint)bytes.Length || dataSize > (uint)bytes.Length - dataOffset ||
			qFormat > 3 || vFormat > 2 || fFormat > 2 || timeFormat > 1 )
			return null;

		var payload = bytes.Slice( (int)dataOffset, (int)dataSize );
		var result = new DecodedAntClip();

		if ( !ReadEclipseTable( bytes, payload, dataOffset, qFormat, vFormat, fFormat, timeFormat, 0, 4, 12, result.Rotations, 0 ) ) return null;
		if ( !ReadEclipseTable( bytes, payload, dataOffset, qFormat, vFormat, fFormat, timeFormat, 12, 16, 48, result.Vectors, 1 ) ) return null;
		if ( !ReadEclipseTable( bytes, payload, dataOffset, qFormat, vFormat, fFormat, timeFormat, 0x18, 0x1C, 20, result.Scalars, 2 ) ) return null;
		return result;
	}

	static bool ReadEclipseTable( ReadOnlySpan<byte> bytes, ReadOnlySpan<byte> payload, uint dataOffset,
		uint qFormat, uint vFormat, uint fFormat, uint timeFormat,
		int countAt, int offsetAt, int stride, List<AnimationChannel> output, int kind )
	{
		uint count = BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( countAt, 4 ) );
		uint start = BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( offsetAt, 4 ) );
		if ( count > 65535 ) return false;
		if ( count > 0 && (start < 80 || start > dataOffset || count > (dataOffset - start) / (uint)stride) )
			return false;

		for ( uint c = 0; c < count; c++ )
		{
			int at = (int)start + (int)c * stride;
			uint keys = BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( at, 4 ) );
			if ( keys == 0 || keys > 65536 ) return false;

			var ch = new AnimationChannel();
			if ( kind == 0 && keys == 1 )
			{
				ch.Frames.Add( 0 );
				ch.Values.Add( UnpackQuat64( BinaryPrimitives.ReadUInt64LittleEndian( bytes.Slice( at + 4, 8 ) ) ) );
			}
			else if ( kind > 0 && keys == 2 )
			{
				uint first = BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( at + 4, 4 ) );
				uint last = BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( at + 8, 4 ) );
				ch.Frames.Add( (ushort)Math.Min( first, 65535 ) );
				ch.Frames.Add( (ushort)Math.Min( last, 65535 ) );
				for ( int k = 0; k < 2; k++ )
				{
					int vBase = at + (kind == 1 ? 16 + k * 16 : 12 + k * 4);
					float x = BinaryPrimitives.ReadSingleLittleEndian( bytes.Slice( vBase, 4 ) );
					float y = kind == 1 ? BinaryPrimitives.ReadSingleLittleEndian( bytes.Slice( vBase + 4, 4 ) ) : 0f;
					float z = kind == 1 ? BinaryPrimitives.ReadSingleLittleEndian( bytes.Slice( vBase + 8, 4 ) ) : 0f;
					ch.Values.Add( new Vector4( x, y, z, 0f ) );
				}
			}
			else
			{
				uint tOff = BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( at + 4, 4 ) );
				uint vOff = BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( at + 8, 4 ) );
				for ( uint k = 0; k < keys; k++ )
				{
					ushort frame = timeFormat != 0
						? BinaryPrimitives.ReadUInt16BigEndian( payload.Slice( (int)tOff + (int)k * 2, 2 ) )
						: payload[(int)tOff + (int)k];
					ch.Frames.Add( frame );
				}

				for ( uint k = 0; k < keys; k++ )
				{
					if ( kind == 0 )
					{
						Vector4 q;
						if ( qFormat == 0 )
						{
							int p = (int)vOff + (int)k * 4;
							byte a = payload[p], b = payload[p + 1], c0 = payload[p + 2], d = payload[p + 3];
							q = ReconstructQuat( d & 3,
								((a | ((b >> 6) << 8)) - 512.0f) * 0.0013824179768562317f,
								(((b & 63) | ((c0 >> 4) << 6)) - 512.0f) * 0.0013824179768562317f,
								(((c0 & 15) | ((d >> 2) << 4)) - 512.0f) * 0.0013824179768562317f );
						}
						else if ( qFormat == 1 )
						{
							int p = (int)vOff + (int)k * 6;
							ushort a = BinaryPrimitives.ReadUInt16BigEndian( payload.Slice( p, 2 ) );
							ushort b = BinaryPrimitives.ReadUInt16BigEndian( payload.Slice( p + 2, 2 ) );
							ushort c0 = BinaryPrimitives.ReadUInt16BigEndian( payload.Slice( p + 4, 2 ) );
							q = ReconstructQuat( ((a & 1) << 1) | (b & 1),
								((a & ~1u) - 32768.0f) * 2.157951530534774e-5f,
								((b & ~1u) - 32768.0f) * 2.157951530534774e-5f,
								(c0 - 32768.0f) * 2.157951530534774e-5f );
						}
						else if ( qFormat == 2 )
						{
							q = UnpackQuat64( BinaryPrimitives.ReadUInt64LittleEndian( payload.Slice( (int)vOff + (int)k * 8, 8 ) ) );
						}
						else
						{
							int p = (int)vOff + (int)k * 16;
							q = new Vector4(
								BinaryPrimitives.ReadSingleLittleEndian( payload.Slice( p, 4 ) ),
								BinaryPrimitives.ReadSingleLittleEndian( payload.Slice( p + 4, 4 ) ),
								BinaryPrimitives.ReadSingleLittleEndian( payload.Slice( p + 8, 4 ) ),
								BinaryPrimitives.ReadSingleLittleEndian( payload.Slice( p + 12, 4 ) ) );
						}
						ch.Values.Add( q );
					}
					else
					{
						uint fmt = kind == 1 ? vFormat : fFormat;
						int dims = kind == 1 ? 3 : 1;
						int width = fmt == 0 ? 1 : fmt == 1 ? 2 : 4;
						float vx = 0, vy = 0, vz = 0;
						for ( int d = 0; d < dims; d++ )
						{
							int p = (int)vOff + ((int)k * dims + d) * width;
							float val;
							if ( fmt == 2 )
							{
								val = BinaryPrimitives.ReadSingleLittleEndian( payload.Slice( p, 4 ) );
							}
							else
							{
								float min = BinaryPrimitives.ReadSingleLittleEndian( bytes.Slice( at + (kind == 1 ? 16 : 12) + d * 4, 4 ) );
								float max = BinaryPrimitives.ReadSingleLittleEndian( bytes.Slice( at + (kind == 1 ? 32 : 16) + d * 4, 4 ) );
								float q = fmt != 0
									? BinaryPrimitives.ReadUInt16BigEndian( payload.Slice( p, 2 ) ) / 65535.0f
									: payload[p] / 255.0f;
								val = min + q * (max - min);
							}
							if ( d == 0 ) vx = val;
							else if ( d == 1 ) vy = val;
							else vz = val;
						}
						ch.Values.Add( new Vector4( vx, vy, vz, 0f ) );
					}
				}
			}
			output.Add( ch );
		}
		return true;
	}

	/// <summary>Decodes a single-frame Frostbite FrameAnimation pose resource (0x4088BF7E).</summary>
	public static DecodedAntClip DecodeFrame( ReadOnlySpan<byte> bytes )
	{
		if ( bytes.Length < 20 ) return null;
		uint floatCount = BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( 0, 4 ) );
		uint vecCount = BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( 4, 4 ) );
		uint quatCount = BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( 8, 4 ) );
		uint entries = BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( 12, 4 ) );
		uint dataOff = BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( 16, 4 ) );
		if ( dataOff + entries * 16 > (uint)bytes.Length ) return null;

		var result = new DecodedAntClip();
		int at = (int)dataOff;

		for ( uint c = 0; c < quatCount; c++, at += 16 )
		{
			var v = new Vector4(
				BinaryPrimitives.ReadSingleLittleEndian( bytes.Slice( at, 4 ) ),
				BinaryPrimitives.ReadSingleLittleEndian( bytes.Slice( at + 4, 4 ) ),
				BinaryPrimitives.ReadSingleLittleEndian( bytes.Slice( at + 8, 4 ) ),
				BinaryPrimitives.ReadSingleLittleEndian( bytes.Slice( at + 12, 4 ) ) );
			var ch = new AnimationChannel();
			ch.Frames.Add( 0 );
			ch.Values.Add( NormalizeVec4( v ) );
			result.Rotations.Add( ch );
		}
		for ( uint c = 0; c < vecCount; c++, at += 16 )
		{
			var v = new Vector4(
				BinaryPrimitives.ReadSingleLittleEndian( bytes.Slice( at, 4 ) ),
				BinaryPrimitives.ReadSingleLittleEndian( bytes.Slice( at + 4, 4 ) ),
				BinaryPrimitives.ReadSingleLittleEndian( bytes.Slice( at + 8, 4 ) ),
				0f );
			var ch = new AnimationChannel();
			ch.Frames.Add( 0 );
			ch.Values.Add( v );
			result.Vectors.Add( ch );
		}
		for ( uint c = 0; c < floatCount; c++, at += 4 )
		{
			var ch = new AnimationChannel();
			ch.Frames.Add( 0 );
			ch.Values.Add( new Vector4( BinaryPrimitives.ReadSingleLittleEndian( bytes.Slice( at, 4 ) ), 0, 0, 0 ) );
			result.Scalars.Add( ch );
		}
		return result;
	}

	static Vector4 UnpackQuat64( ulong packed ) =>
		ReconstructQuat( (int)(packed & 3),
			((packed >> 43) - 1048576.0f) * 6.743499056938163e-7f,
			(((packed >> 22) & 0x1FFFFF) - 1048576.0f) * 6.743499056938163e-7f,
			(((packed >> 2) & 0xFFFFF) - 524288.0f) * 1.3487003798218211e-6f );

	static Vector4 ReconstructQuat( int largest, float c0, float c1, float c2 )
	{
		var lanes = QuatLanes[largest & 3];
		float[] q = new float[4];
		q[lanes[0]] = c0;
		q[lanes[1]] = c1;
		q[lanes[2]] = c2;
		double sum = (double)c0 * c0 + (double)c1 * c1 + (double)c2 * c2;
		q[largest & 3] = (float)Math.Sqrt( Math.Max( 0.0, 1.0 - sum ) );
		return new Vector4( q[0], q[1], q[2], q[3] );
	}

	static Vector4 NormalizeVec4( Vector4 v )
	{
		float len = MathF.Sqrt( v.x * v.x + v.y * v.y + v.z * v.z + v.w * v.w );
		return len > 1e-6f ? v / len : new Vector4( 0, 0, 0, 1 );
	}

	static Vector4 SampleChannel( AnimationChannel ch, double frame, bool isQuat )
	{
		if ( ch.Frames.Count == 1 || frame <= ch.Frames[0] ) return ch.Values[0];
		if ( frame >= ch.Frames[^1] ) return ch.Values[^1];

		int lo = 0, hi = ch.Frames.Count - 1;
		while ( lo + 1 < hi )
		{
			int mid = (lo + hi) >> 1;
			if ( ch.Frames[mid] <= frame ) lo = mid;
			else hi = mid;
		}

		float t = (float)((frame - ch.Frames[lo]) / Math.Max( 1e-5, ch.Frames[hi] - ch.Frames[lo] ));
		var a = ch.Values[lo];
		var b = ch.Values[hi];
		if ( isQuat )
		{
			float dot = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;
			if ( dot < 0f ) b = -b;
			return NormalizeVec4( a + (b - a) * t );
		}
		return a + (b - a) * t;
	}
}
