using System.Buffers.Binary;
using System.Numerics;

namespace Frostbite;

internal sealed class SkeletonBone
{
	public string Name;
	public int Parent;
	public Transform LocalPose;
	public Transform ModelPose;
	public Matrix4x4 LocalMatrix;
	public Matrix4x4 ModelMatrix;
}

/// <summary>
/// Reads Frostbite SkeletonAsset EBX documents (both full-REFL and stripped-REFL EBXD+EFIX+EBXX)
/// into named bone hierarchies in s&amp;box space.
/// </summary>
internal sealed class SkeletonResource
{
	// Verified Skate SkeletonAsset TypeGuid
	static readonly Guid TypeSkeletonAsset = new( "59756961-ac30-f064-bfb2-cd0fe47bd38d" );
	static readonly Guid TypeLinearTransform = new( "06ce1d10-9a4e-fc64-2a9f-a9d482576ffa" );

	public string Name { get; init; }
	public List<SkeletonBone> Bones { get; } = [];
	public Dictionary<string, int> BoneIndexByName { get; } = new( StringComparer.OrdinalIgnoreCase );

	public static SkeletonResource TryRead( FrostbiteData data, string skeletonEbxName )
	{
		var asset = data.FindEbx( skeletonEbxName );
		if ( asset is null ) return null;
		return TryRead( data, asset );
	}

	public static SkeletonResource TryRead( FrostbiteData data, NativeAsset skeletonAsset )
	{
		try
		{
			var bytes = data.ReadAsset( skeletonAsset );

			// Fast path: stripped-REFL SkeletonAsset parser (used by current Skate builds)
			var rawDoc = EbxRawDocument.TryParse( bytes );
			if ( rawDoc is not null )
			{
				var rawSkel = TryReadRaw( skeletonAsset.Name, rawDoc );
				if ( rawSkel is not null ) return rawSkel;
			}

			// Fallback: full REFL EBX parser
			var doc = EbxDocument.Read( bytes );
			return TryRead( skeletonAsset.Name, doc );
		}
		catch
		{
			return null;
		}
	}

	public static SkeletonResource TryReadRaw( string name, EbxRawDocument doc )
	{
		if ( doc is null || doc.Instances.Length == 0 ) return null;

		var root = doc.Instances.FirstOrDefault( i => i.TypeGuid == TypeSkeletonAsset );
		if ( root.TypeGuid != TypeSkeletonAsset )
			root = doc.Instances[0];

		// Verified SkeletonAsset offsets:
		//   +0x38 PTR -> BoneNames[] (string pointers, 8B each)
		//   +0x60 PTR -> Hierarchy[] (int32 parent indices, 4B each)
		//   +0x48 PTR -> LocalPose[] (LinearTransform, 64B each)
		//   +0x28 PTR -> ModelPose[] (LinearTransform, 64B each)
		if ( !doc.TryReadArray( root.Offset + 0x38, out var namesArr ) || namesArr.Count <= 0 || namesArr.Count > 4096 )
			return null;

		int count = namesArr.Count;
		var boneNames = new string[count];
		for ( int i = 0; i < count; i++ )
		{
			var s = doc.TryReadString( namesArr.Offset + (uint)(i * 8) );
			boneNames[i] = string.IsNullOrWhiteSpace( s ) ? $"bone_{i}" : s;
		}

		// Verify first name looks like a real string (ASCII printable)
		if ( !boneNames[0].All( c => c >= 32 && c < 127 ) ) return null;

		var hierarchy = new int[count];
		Array.Fill( hierarchy, -1 );
		if ( doc.TryReadArray( root.Offset + 0x60, out var hierArr ) && hierArr.Count == count )
		{
			for ( int i = 0; i < count; i++ )
			{
				int p = BinaryPrimitives.ReadInt32LittleEndian( doc.Bytes.AsSpan( doc.EbxdStart + (int)hierArr.Offset + i * 4, 4 ) );
				hierarchy[i] = (p >= -1 && p < i) ? p : -1;
			}
		}

		bool hasLocal = doc.TryReadArray( root.Offset + 0x48, out var localArr ) &&
			localArr.Count == count && localArr.ElementTypeGuid == TypeLinearTransform;
		bool hasModel = doc.TryReadArray( root.Offset + 0x28, out var modelArr ) &&
			modelArr.Count == count && modelArr.ElementTypeGuid == TypeLinearTransform;

		var skel = new SkeletonResource { Name = name };
		var usedNames = new HashSet<string>( StringComparer.OrdinalIgnoreCase );

		for ( int i = 0; i < count; i++ )
		{
			var bName = boneNames[i];
			if ( !usedNames.Add( bName ) )
			{
				int suffix = 2;
				while ( !usedNames.Add( $"{bName}_{suffix}" ) ) suffix++;
				bName = $"{bName}_{suffix}";
			}

			int parent = hierarchy[i];
			Matrix4x4 localMat = hasLocal ? doc.ReadLinearTransformSbox( localArr.Offset + (uint)(i * 64) ) : Matrix4x4.Identity;
			Matrix4x4 modelMat = hasModel
				? doc.ReadLinearTransformSbox( modelArr.Offset + (uint)(i * 64) )
				: (parent >= 0 ? localMat * skel.Bones[parent].ModelMatrix : localMat);

			localMat.TryDecompose( out var localTf );
			modelMat.TryDecompose( out var modelTf );

			skel.BoneIndexByName.TryAdd( bName, i );
			skel.Bones.Add( new SkeletonBone
			{
				Name = bName,
				Parent = parent,
				LocalMatrix = localMat,
				ModelMatrix = modelMat,
				LocalPose = new Transform( localTf.Position, localTf.Rotation ),
				ModelPose = new Transform( modelTf.Position, modelTf.Rotation )
			} );
		}

		return skel;
	}

	public static SkeletonResource TryRead( string name, EbxDocument doc )
	{
		var root = doc.Root?.Object;
		if ( root is null ) return null;

		var boneNames = root.GetArray( "BoneNames" )?.OfType<string>().ToList();
		var hierarchy = root.GetArray( "Hierarchy" )?.Select( x => (int)Convert.ToInt64( x ) ).ToList();
		var localPoses = root.GetArray( "LocalPose" )?.OfType<EbxObject>().ToList();
		var modelPoses = root.GetArray( "ModelPose" )?.OfType<EbxObject>().ToList();

		if ( boneNames is null || boneNames.Count == 0 ) return null;

		var skel = new SkeletonResource { Name = name };
		var usedNames = new HashSet<string>( StringComparer.OrdinalIgnoreCase );

		for ( int i = 0; i < boneNames.Count; i++ )
		{
			var bName = string.IsNullOrWhiteSpace( boneNames[i] ) ? $"bone_{i}" : boneNames[i];
			if ( !usedNames.Add( bName ) )
			{
				int suffix = 2;
				while ( !usedNames.Add( $"{bName}_{suffix}" ) ) suffix++;
				bName = $"{bName}_{suffix}";
			}

			int parent = (hierarchy is not null && i < hierarchy.Count) ? hierarchy[i] : -1;
			if ( parent >= i ) parent = -1;

			Matrix4x4 localMat = Matrix4x4.Identity;
			if ( localPoses is not null && i < localPoses.Count )
				localMat = ReadLinearTransformSbox( localPoses[i] );

			Matrix4x4 modelMat = modelPoses is not null && i < modelPoses.Count
				? ReadLinearTransformSbox( modelPoses[i] )
				: (parent >= 0 ? localMat * skel.Bones[parent].ModelMatrix : localMat);

			localMat.TryDecompose( out var localTf );
			modelMat.TryDecompose( out var modelTf );

			skel.BoneIndexByName.TryAdd( bName, i );
			skel.Bones.Add( new SkeletonBone
			{
				Name = bName,
				Parent = parent,
				LocalMatrix = localMat,
				ModelMatrix = modelMat,
				LocalPose = new Transform( localTf.Position, localTf.Rotation ),
				ModelPose = new Transform( modelTf.Position, modelTf.Rotation )
			} );
		}

		return skel;
	}

	static Matrix4x4 ReadLinearTransformSbox( EbxObject lt )
	{
		var right = lt.GetVec3( "right", new Vector3( 1, 0, 0 ) );
		var up = lt.GetVec3( "up", new Vector3( 0, 1, 0 ) );
		var forward = lt.GetVec3( "forward", new Vector3( 0, 0, 1 ) );
		var trans = lt.GetVec3( "trans", Vector3.Zero );
		return Space.FromLinearTransform( right, up, forward, trans );
	}
}
