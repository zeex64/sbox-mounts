using IWEngine.T6.Loaders;

namespace IWEngine.T6.Gameplay.Weapons;

/// <summary>
/// Evaluates Treyarch T6 (Black Ops II) 72-bone first-person viewmodel animations and retargets
/// arm, wrist, and finger poses directly onto Sandbox's first-person human arms
/// (<c>weapons/shared/first_person/v_first_person_arms_human.vmdl</c>), with live fallback/toggle
/// to authentic Black Ops II SEAL Team 6 viewhands (<c>c_usa_mp_seal6_longsleeve_viewhands</c>).
/// </summary>
internal sealed class Bo2ViewModelHands
{
	public const string DefaultSandboxHandsPath = "weapons/shared/first_person/v_first_person_arms_human.vmdl";
	public const string DefaultBo2HandsModel = "c_usa_mp_seal6_longsleeve_viewhands";

	readonly T6ModelLoader.ParsedModel _bo2Rig;
	readonly Dictionary<string, int> _bo2BoneIndex = new( StringComparer.OrdinalIgnoreCase );
	readonly Transform[] _bo2WorldPose;

	Model _sandboxArmsModel;
	int _sbBoneCount;
	readonly Dictionary<string, int> _sbBoneIndex = new( StringComparer.OrdinalIgnoreCase );
	readonly Transform[] _sbBindWorld;
	readonly int[] _sbParent;

	// Exact bone-to-bone mapping from Sandbox human first-person arms -> BO2 T6 ViewHands bones
	static readonly (string SandboxBone, string Bo2Bone, string Bo2ChildBone, bool IsRight)[] MappedBones =
	[
		// Left arm + hand
		("arm_upper_L", "j_shoulder_le", "j_elbow_le", false),
		("arm_lower_L", "j_elbow_le", "j_wrist_le", false),
		("hand_L", "j_wrist_le", "j_mid_le_1", false),

		// Left fingers
		("finger_thumb_0_L", "j_thumb_le_1", "j_thumb_le_2", false),
		("finger_thumb_1_L", "j_thumb_le_2", "j_thumb_le_3", false),
		("finger_thumb_2_L", "j_thumb_le_3", null, false),
		("finger_index_0_L", "j_index_le_1", "j_index_le_2", false),
		("finger_index_1_L", "j_index_le_2", "j_index_le_3", false),
		("finger_index_2_L", "j_index_le_3", null, false),
		("finger_middle_0_L", "j_mid_le_1", "j_mid_le_2", false),
		("finger_middle_1_L", "j_mid_le_2", "j_mid_le_3", false),
		("finger_middle_2_L", "j_mid_le_3", null, false),
		("finger_ring_0_L", "j_ring_le_1", "j_ring_le_2", false),
		("finger_ring_1_L", "j_ring_le_2", "j_ring_le_3", false),
		("finger_ring_2_L", "j_ring_le_3", null, false),
		("finger_pinky_0_L", "j_pinky_le_1", "j_pinky_le_2", false),
		("finger_pinky_1_L", "j_pinky_le_2", "j_pinky_le_3", false),
		("finger_pinky_2_L", "j_pinky_le_3", null, false),

		// Right arm + hand
		("arm_upper_R", "j_shoulder_ri", "j_elbow_ri", true),
		("arm_lower_R", "j_elbow_ri", "j_wrist_ri", true),
		("hand_R", "j_wrist_ri", "j_mid_ri_1", true),

		// Right fingers
		("finger_thumb_0_R", "j_thumb_ri_1", "j_thumb_ri_2", true),
		("finger_thumb_1_R", "j_thumb_ri_2", "j_thumb_ri_3", true),
		("finger_thumb_2_R", "j_thumb_ri_3", null, true),
		("finger_index_0_R", "j_index_ri_1", "j_index_ri_2", true),
		("finger_index_1_R", "j_index_ri_2", "j_index_ri_3", true),
		("finger_index_2_R", "j_index_ri_3", null, true),
		("finger_middle_0_R", "j_mid_ri_1", "j_mid_ri_2", true),
		("finger_middle_1_R", "j_mid_ri_2", "j_mid_ri_3", true),
		("finger_middle_2_R", "j_mid_ri_3", null, true),
		("finger_ring_0_R", "j_ring_ri_1", "j_ring_ri_2", true),
		("finger_ring_1_R", "j_ring_ri_2", "j_ring_ri_3", true),
		("finger_ring_2_R", "j_ring_ri_3", null, true),
		("finger_pinky_0_R", "j_pinky_ri_1", "j_pinky_ri_2", true),
		("finger_pinky_1_R", "j_pinky_ri_2", "j_pinky_ri_3", true),
		("finger_pinky_2_R", "j_pinky_ri_3", null, true),
	];

	// Per-bone bind rotation offset (maps Sandbox bone local axis onto BO2 bone direction)
	readonly Dictionary<int, Rotation> _sbRotOffset = [];
	readonly Dictionary<int, float> _sbBoneLength = [];

	public Bo2ViewModelHands( T6ModelLoader.ParsedModel bo2Rig, Model sandboxArms )
	{
		_bo2Rig = bo2Rig;
		int n = bo2Rig?.Bones.Count ?? 0;
		_bo2WorldPose = new Transform[n];

		for ( int i = 0; i < n; i++ )
		{
			var b = bo2Rig.Bones[i];
			_bo2BoneIndex.TryAdd( b.Name, i );
			_bo2WorldPose[i] = new Transform( b.GlobalPosition, b.GlobalRotation );
		}

		if ( sandboxArms != null && !sandboxArms.IsError )
		{
			_sandboxArmsModel = sandboxArms;
			var all = sandboxArms.Bones.AllBones;
			_sbBoneCount = all.Count;
			_sbBindWorld = new Transform[_sbBoneCount];
			_sbParent = new int[_sbBoneCount];

			for ( int i = 0; i < _sbBoneCount; i++ )
			{
				var bone = all[i];
				_sbBoneIndex[bone.Name] = i;
				_sbBindWorld[i] = bone.LocalTransform;
				_sbParent[i] = bone.Parent?.Index ?? -1;
			}

			ComputeBindOffsets();
		}
	}

	void ComputeBindOffsets()
	{
		if ( _bo2Rig == null || _sandboxArmsModel == null ) return;

		// Evaluate BO2 bind pose first
		for ( int i = 0; i < _bo2Rig.Bones.Count; i++ )
			_bo2WorldPose[i] = new Transform( _bo2Rig.Bones[i].GlobalPosition, _bo2Rig.Bones[i].GlobalRotation );

		foreach ( var (sbName, bo2Name, bo2Child, isRight) in MappedBones )
		{
			if ( !_sbBoneIndex.TryGetValue( sbName, out int sbIdx ) ) continue;
			if ( !_bo2BoneIndex.TryGetValue( bo2Name, out int bo2Idx ) ) continue;

			var sbBone = _sandboxArmsModel.Bones.AllBones[sbIdx];
			var sbBindRot = _sbBindWorld[sbIdx].Rotation;
			var bo2BindRot = _bo2WorldPose[bo2Idx].Rotation;

			// Compute bind-space alignment delta: sbRot = bo2Rot * offset
			// For hands, align palm basis directly from index/pinky/middle knuckles for exact weapon grip!
			if ( sbName is "hand_L" or "hand_R" )
			{
				var sbFrame = BuildSandboxPalmFrame( isRight );
				var bo2Frame = BuildBo2PalmFrame( isRight );
				if ( sbFrame.HasValue && bo2Frame.HasValue )
				{
					// bo2Frame * delta = sbFrame  =>  delta = Inverse(bo2Frame) * sbFrame
					// And store relative to bo2BindRot: sbBindRot in bo2Frame space
					var rotInBo2Frame = bo2Frame.Value.Inverse * sbFrame.Value;
					var sbLocalInFrame = sbFrame.Value.Inverse * sbBindRot;
					_sbRotOffset[sbIdx] = (bo2BindRot.Inverse * bo2Frame.Value) * rotInBo2Frame * sbLocalInFrame;
					continue;
				}
			}

			// For limbs & fingers with a child bone, align the Sandbox bone's child-aim axis onto BO2's child-aim axis
			if ( !string.IsNullOrEmpty( bo2Child ) && _bo2BoneIndex.TryGetValue( bo2Child, out int bo2ChildIdx ) && sbBone.HasChildren )
			{
				var sbChildPos = sbBone.Children[0].LocalTransform.Position;
				var sbDir = (sbChildPos - _sbBindWorld[sbIdx].Position);
				float sbLen = sbDir.Length;
				_sbBoneLength[sbIdx] = sbLen;

				var bo2Dir = _bo2WorldPose[bo2ChildIdx].Position - _bo2WorldPose[bo2Idx].Position;
				if ( sbLen > 0.05f && bo2Dir.Length > 0.05f )
				{
					// Express child direction in each bone's local space
					var sbAxisLocal = sbBindRot.Inverse * sbDir.Normal;
					var bo2AxisLocal = bo2BindRot.Inverse * bo2Dir.Normal;
					var align = Rotation.FromToRotation( sbAxisLocal, bo2AxisLocal );
					// Mirror roll correction on right-hand fingers (matching Apex ViewModelHandRig)
					if ( isRight && sbName.StartsWith( "finger_" ) )
						align = align * Rotation.FromRoll( 180f );
					_sbRotOffset[sbIdx] = align;
					continue;
				}
			}

			// Fallback: pure bind delta
			_sbRotOffset[sbIdx] = bo2BindRot.Inverse * sbBindRot;
		}
	}

	Rotation? BuildBo2PalmFrame( bool isRight )
	{
		string s = isRight ? "ri" : "le";
		if ( !_bo2BoneIndex.TryGetValue( $"j_wrist_{s}", out int w )
			|| !_bo2BoneIndex.TryGetValue( $"j_index_{s}_1", out int idx )
			|| !_bo2BoneIndex.TryGetValue( $"j_pinky_{s}_1", out int pnk ) )
			return null;

		var wp = _bo2WorldPose[w].Position;
		var ip = _bo2WorldPose[idx].Position;
		var pp = _bo2WorldPose[pnk].Position;

		var fwd = (((ip + pp) * 0.5f) - wp).Normal;
		var across = isRight ? (ip - pp).Normal : (pp - ip).Normal;
		var up = Vector3.Cross( fwd, across ).Normal;
		if ( fwd.LengthSquared < 0.01f || up.LengthSquared < 0.01f ) return null;
		return Rotation.LookAt( fwd, up );
	}

	Rotation? BuildSandboxPalmFrame( bool isRight )
	{
		string s = isRight ? "R" : "L";
		if ( !_sbBoneIndex.TryGetValue( $"hand_{s}", out int w )
			|| !_sbBoneIndex.TryGetValue( $"finger_index_0_{s}", out int idx )
			|| !_sbBoneIndex.TryGetValue( $"finger_pinky_0_{s}", out int pnk ) )
			return null;

		var wp = _sbBindWorld[w].Position;
		var ip = _sbBindWorld[idx].Position;
		var pp = _sbBindWorld[pnk].Position;

		var fwd = (((ip + pp) * 0.5f) - wp).Normal;
		var across = isRight ? (ip - pp).Normal : (pp - ip).Normal;
		var up = Vector3.Cross( fwd, across ).Normal;
		if ( fwd.LengthSquared < 0.01f || up.LengthSquared < 0.01f ) return null;
		return Rotation.LookAt( fwd, up );
	}

	/// <summary>
	/// Evaluates the BO2 72-bone viewmodel rig at <paramref name="frame"/> of <paramref name="clip"/>
	/// and returns the animated <c>tag_weapon</c> transform in viewmodel space.
	/// </summary>
	public Transform EvaluateBo2Pose( T6AnimClip clip, float frame )
	{
		if ( _bo2Rig == null || _bo2Rig.Bones.Count == 0 )
			return Transform.Zero;

		bool additive = clip?.IsAdditive ?? false;

		for ( int i = 0; i < _bo2Rig.Bones.Count; i++ )
		{
			var bone = _bo2Rig.Bones[i];
			Vector3 localPos = bone.LocalPosition;
			Rotation localRot = bone.LocalRotation;

			if ( clip != null && clip.SampleBone( bone.Name, frame, out var aRot, out bool hasRot, out var aTrans, out bool hasTrans ) )
			{
				if ( additive )
				{
					if ( hasRot ) localRot = localRot * aRot;
					if ( hasTrans ) localPos += aTrans;
				}
				else
				{
					if ( hasRot ) localRot = aRot;
					if ( hasTrans ) localPos = aTrans;
				}
			}

			var localTx = new Transform( localPos, localRot );
			if ( bone.ParentIndex >= 0 && bone.ParentIndex < i )
				_bo2WorldPose[i] = _bo2WorldPose[bone.ParentIndex].ToWorld( localTx );
			else
				_bo2WorldPose[i] = localTx;
		}

		if ( _bo2BoneIndex.TryGetValue( "tag_weapon", out int weaponTag ) )
			return _bo2WorldPose[weaponTag];
		return Transform.Zero;
	}

	/// <summary>
	/// Applies the evaluated BO2 pose directly to a native BO2 ViewHands <see cref="SkinnedModelRenderer"/>.
	/// </summary>
	public void ApplyToBo2Hands( SkinnedModelRenderer handsRenderer )
	{
		if ( !handsRenderer.IsValid() || !handsRenderer.SceneModel.IsValid() || _bo2Rig == null )
			return;

		var sm = handsRenderer.SceneModel;
		int count = Math.Min( _bo2Rig.Bones.Count, handsRenderer.Model?.BoneCount ?? 0 );
		for ( int i = 0; i < count; i++ )
		{
			sm.SetBoneOverride( i, _bo2WorldPose[i] );
		}
	}

	/// <summary>
	/// Retargets the evaluated BO2 viewmodel pose onto Sandbox's first-person human arms
	/// (<c>v_first_person_arms_human.vmdl</c>) via exact bone-space &amp; palm-frame matching!
	/// </summary>
	public void ApplyToSandboxHands( SkinnedModelRenderer sbHandsRenderer )
	{
		if ( !sbHandsRenderer.IsValid() || !sbHandsRenderer.SceneModel.IsValid() || _sandboxArmsModel == null || _bo2Rig == null )
			return;

		var sm = sbHandsRenderer.SceneModel;
		var pose = new Transform[_sbBoneCount];
		var solved = new bool[_sbBoneCount];

		// 1. Solve mapped arm, hand, and finger bones directly from BO2 animated skeleton
		foreach ( var (sbName, bo2Name, bo2Child, isRight) in MappedBones )
		{
			if ( !_sbBoneIndex.TryGetValue( sbName, out int sbIdx ) ) continue;
			if ( !_bo2BoneIndex.TryGetValue( bo2Name, out int bo2Idx ) ) continue;

			var bo2Tx = _bo2WorldPose[bo2Idx];
			Rotation targetRot;

			if ( sbName is "hand_L" or "hand_R" )
			{
				var animPalm = BuildBo2PalmFrame( isRight );
				var sbBindPalm = BuildSandboxPalmFrame( isRight );
				if ( animPalm.HasValue && sbBindPalm.HasValue )
				{
					var sbLocalInPalm = sbBindPalm.Value.Inverse * _sbBindWorld[sbIdx].Rotation;
					targetRot = animPalm.Value * sbLocalInPalm;
				}
				else
				{
					targetRot = bo2Tx.Rotation * _sbRotOffset.GetValueOrDefault( sbIdx, Rotation.Identity );
				}
			}
			else if ( !string.IsNullOrEmpty( bo2Child ) && _bo2BoneIndex.TryGetValue( bo2Child, out int bo2ChildIdx )
				&& _sbRotOffset.TryGetValue( sbIdx, out var off ) )
			{
				targetRot = bo2Tx.Rotation * off;
			}
			else
			{
				targetRot = bo2Tx.Rotation * _sbRotOffset.GetValueOrDefault( sbIdx, Rotation.Identity );
			}

			pose[sbIdx] = new Transform( bo2Tx.Position, targetRot );
			solved[sbIdx] = true;
		}

		// 2. Solve forearm twist bones smoothly between arm_lower and hand
		foreach ( var side in new[] { "L", "R" } )
		{
			if ( !_sbBoneIndex.TryGetValue( $"arm_lower_{side}", out int lowerIdx ) || !solved[lowerIdx] ) continue;
			if ( !_sbBoneIndex.TryGetValue( $"hand_{side}", out int handIdx ) || !solved[handIdx] ) continue;

			for ( int t = 1; t <= 3; t++ )
			{
				if ( _sbBoneIndex.TryGetValue( $"arm_lower_{side}_twist_{t}", out int twistIdx ) )
				{
					float frac = t / 4f;
					pose[twistIdx] = new Transform(
						Vector3.Lerp( pose[lowerIdx].Position, pose[handIdx].Position, frac ),
						Rotation.Slerp( pose[lowerIdx].Rotation, pose[handIdx].Rotation, frac ) );
					solved[twistIdx] = true;
				}
			}
		}

		// 3. Propagate any remaining unmapped helper/clavicle/root bones from parent bind-local delta
		for ( int i = 0; i < _sbBoneCount; i++ )
		{
			if ( solved[i] ) continue;
			int p = _sbParent[i];
			if ( p >= 0 && p < i && solved[p] )
			{
				var bindLocal = _sbBindWorld[p].ToLocal( _sbBindWorld[i] );
				pose[i] = pose[p].ToWorld( bindLocal );
				solved[i] = true;
			}
			else
			{
				pose[i] = _sbBindWorld[i];
			}
		}

		// 4. Push final model-space bone overrides onto Sandbox arms SceneModel
		for ( int i = 0; i < _sbBoneCount; i++ )
		{
			sm.SetBoneOverride( i, pose[i] );
		}
	}

	/// <summary>
	/// Drives animated weapon bones (<c>j_gun</c>, <c>j_bolt</c>, <c>tag_clip</c>, <c>tag_clip1</c>, etc.)
	/// on the BO2 weapon <see cref="SkinnedModelRenderer"/> relative to <c>tag_weapon</c>.
	/// </summary>
	public void ApplyToWeaponModel( SkinnedModelRenderer weaponRenderer, T6ModelLoader.ParsedModel weaponParsed, T6AnimClip clip, float frame )
	{
		if ( !weaponRenderer.IsValid() || !weaponRenderer.SceneModel.IsValid() || weaponParsed == null )
			return;

		var sm = weaponRenderer.SceneModel;
		int n = Math.Min( weaponParsed.Bones.Count, weaponRenderer.Model?.BoneCount ?? 0 );
		var wPose = new Transform[n];
		bool additive = clip?.IsAdditive ?? false;

		for ( int i = 0; i < n; i++ )
		{
			var bone = weaponParsed.Bones[i];
			Vector3 lp = bone.LocalPosition;
			Rotation lr = bone.LocalRotation;

			if ( clip != null && i > 0 && clip.SampleBone( bone.Name, frame, out var aRot, out bool hasRot, out var aTrans, out bool hasTrans ) )
			{
				if ( additive )
				{
					if ( hasRot ) lr = lr * aRot;
					if ( hasTrans ) lp += aTrans;
				}
				else
				{
					if ( hasRot ) lr = aRot;
					if ( hasTrans ) lp = aTrans;
				}
			}

			var localTx = new Transform( lp, lr );
			if ( bone.ParentIndex >= 0 && bone.ParentIndex < i )
				wPose[i] = wPose[bone.ParentIndex].ToWorld( localTx );
			else
				wPose[i] = localTx;

			sm.SetBoneOverride( i, wPose[i] );
		}
	}
}
