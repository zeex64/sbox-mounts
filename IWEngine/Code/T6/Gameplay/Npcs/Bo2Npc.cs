using IWEngine.T6.Gameplay.Weapons;
using IWEngine.T6.Loaders;

namespace IWEngine.T6.Gameplay.Npcs;

/// <summary>
/// Autonomous Black Ops II NPC component supporting Zombies (melee chase &amp; swipe) and
/// Multiplayer Faction Soldiers (Allied &amp; Hostile ranged combat with BO2 weapons, tracers,
/// T6 XAnim skeletal playback, damage/health, and physics death collapse).
/// </summary>
[Title( "Black Ops II NPC" )]
[Category( "IW Engine / Black Ops II" )]
public sealed class Bo2Npc : Component, Component.IDamageable
{
	[Property] public string NpcId { get; set; } = "zm_walker";

	public Bo2NpcDef Definition { get; private set; }
	public float Health { get; private set; }
	public bool IsDead { get; private set; }

	SkinnedModelRenderer _bodyRenderer;
	T6ModelLoader.ParsedModel _bodyParsed;
	string _headAttachBone = "j_spine4";
	Transform[] _bonePose;
	Dictionary<string, int> _boneIndex = new( StringComparer.OrdinalIgnoreCase );

	GameObject _headGo;
	GameObject _weaponGo;

	T6AnimClip _idleClip;
	T6AnimClip _moveClip;
	float _animTime;
	bool _isMoving;

	CharacterController _cc;
	GameObject _target;
	TimeUntil _nextTargetScan;
	TimeUntil _nextAttack;
	TimeUntil _nextGroan;
	float _deathTimer;

	public static Bo2Npc Spawn( Scene scene, Bo2NpcDef def, Vector3 position, Rotation rotation )
	{
		if ( !scene.IsValid() || def == null ) return null;

		var go = new GameObject( true, $"BO2_NPC_{def.Title}" );
		go.WorldPosition = position;
		go.WorldRotation = rotation;
		go.Tags.Add( "npc" );
		go.Tags.Add( "bo2_npc" );

		var npc = go.AddComponent<Bo2Npc>();
		npc.NpcId = def.Id;
		npc.Setup( def );
		return npc;
	}

	protected override void OnStart()
	{
		if ( Definition == null )
			Setup( Bo2NpcCatalog.Find( NpcId ) ?? Bo2NpcCatalog.All[0] );
	}

	void Setup( Bo2NpcDef def )
	{
		Definition = def;
		Health = def.MaxHealth;
		IsDead = false;

		var assets = BlackOps2Mount.Active?.Assets;
		if ( assets == null ) return;

		var bodyModel = assets.LoadModel( def.BodyModel, def.ZoneName, withCollision: false, forceSkinned: true );
		_bodyParsed = assets.GetParsedModel( def.BodyModel, def.ZoneName );

		_bodyRenderer = GameObject.AddComponent<SkinnedModelRenderer>();
		_bodyRenderer.Model = bodyModel;
		_bodyRenderer.UseAnimGraph = false;

		if ( _bodyParsed != null )
		{
			_bonePose = new Transform[_bodyParsed.Bones.Count];
			_boneIndex.Clear();
			for ( int i = 0; i < _bodyParsed.Bones.Count; i++ )
			{
				_boneIndex.TryAdd( _bodyParsed.Bones[i].Name, i );
				_bonePose[i] = new Transform( _bodyParsed.Bones[i].GlobalPosition, _bodyParsed.Bones[i].GlobalRotation );
			}
		}

		// Attach separate zombie head model onto its exact authored root bone (e.g. j_spine4)
		if ( !string.IsNullOrEmpty( def.HeadModel ) )
		{
			var headModel = assets.LoadModel( def.HeadModel, def.ZoneName, withCollision: false, forceSkinned: false );
			var headParsed = assets.GetParsedModel( def.HeadModel, def.ZoneName );
			if ( headParsed?.Bones.Count > 0 && !string.IsNullOrEmpty( headParsed.Bones[0].Name ) )
				_headAttachBone = headParsed.Bones[0].Name;
			if ( headModel != null )
			{
				_headGo = new GameObject( GameObject, true, "Head" );
				var hr = _headGo.AddComponent<ModelRenderer>();
				hr.Model = headModel;
			}
		}

		// Attach BO2 world weapon for armed faction soldiers
		if ( !string.IsNullOrEmpty( def.WeaponId ) )
		{
			var wdef = Bo2WeaponCatalog.Find( def.WeaponId );
			if ( wdef != null && !string.IsNullOrEmpty( wdef.WorldModel ) )
			{
				var wModel = assets.LoadModel( wdef.WorldModel, wdef.ZoneName, withCollision: false );
				if ( wModel != null )
				{
					_weaponGo = new GameObject( GameObject, true, "Weapon" );
					var wr = _weaponGo.AddComponent<ModelRenderer>();
					wr.Model = wModel;
				}
			}
		}

		// Movement & collision capsule
		_cc = GameObject.AddComponent<CharacterController>();
		_cc.Radius = 15f;
		_cc.Height = def.Id == "zm_hellhound" ? 36f : 68f;
		_cc.StepHeight = 18f;

		var col = GameObject.AddComponent<CapsuleCollider>();
		col.Start = new Vector3( 0, 0, 15f );
		col.End = new Vector3( 0, 0, Math.Max( 24f, _cc.Height - 15f ) );
		col.Radius = 15f;

		// Load T6 XAnim clips
		_idleClip = assets.LoadAnim( def.IdleAnim, def.ZoneName );
		_moveClip = assets.LoadAnim( def.MoveAnim, def.ZoneName );
		_nextGroan = Random.Shared.Float( 1.5f, 5f );
	}

	protected override void OnUpdate()
	{
		if ( Definition == null ) return;

		if ( IsDead )
		{
			_deathTimer += Time.Delta;
			if ( _deathTimer > 12f )
				GameObject.Destroy();
			return;
		}

		if ( _nextTargetScan <= 0f )
		{
			_nextTargetScan = 0.45f;
			_target = AcquireTarget();
		}

		UpdateAI();
		UpdateSkeletalAnimation();

		if ( Definition.Team == Bo2NpcTeam.Zombie && _nextGroan <= 0f )
		{
			_nextGroan = Random.Shared.Float( 3.5f, 8.0f );
			BlackOps2Mount.Active?.Assets?.PlaySoundMatching( "zmb_vocals_zombie_amb", "zmb_vocals", WorldPosition, 0.7f );
		}
	}

	GameObject AcquireTarget()
	{
		GameObject best = null;
		float bestDistSq = 2800f * 2800f;

		// Check players (Zombies & Hostiles target players)
		if ( Definition.Team is Bo2NpcTeam.Zombie or Bo2NpcTeam.Hostile )
		{
			foreach ( var pc in Scene.GetAllComponents<PlayerController>() )
			{
				if ( !pc.IsValid() ) continue;
				float dSq = Vector3.DistanceBetweenSquared( WorldPosition, pc.WorldPosition );
				if ( dSq < bestDistSq )
				{
					bestDistSq = dSq;
					best = pc.GameObject;
				}
			}
		}

		// Check opposing BO2 NPCs
		foreach ( var other in Scene.GetAllComponents<Bo2Npc>() )
		{
			if ( !other.IsValid() || other == this || other.IsDead || other.Definition == null )
				continue;
			if ( other.Definition.Team == Definition.Team )
				continue;

			float dSq = Vector3.DistanceBetweenSquared( WorldPosition, other.WorldPosition );
			if ( dSq < bestDistSq )
			{
				bestDistSq = dSq;
				best = other.GameObject;
			}
		}

		return best;
	}

	void UpdateAI()
	{
		if ( !_cc.IsValid() ) return;
		float dt = Math.Clamp( Time.Delta, 0f, 0.05f );
		Vector3 wishVel = Vector3.Zero;
		_isMoving = false;

		if ( _target.IsValid() )
		{
			var toTarget = _target.WorldPosition - WorldPosition;
			float dist = toTarget.WithZ( 0 ).Length;
			var flatDir = dist > 1f ? toTarget.WithZ( 0 ).Normal : WorldRotation.Forward;

			// Smoothly face target
			var desiredRot = Rotation.LookAt( flatDir, Vector3.Up );
			WorldRotation = Rotation.Slerp( WorldRotation, desiredRot, dt * 8f );

			float stopDist = Definition.Team == Bo2NpcTeam.Zombie ? 46f : Math.Min( 320f, Definition.AttackRange * 0.5f );
			if ( dist > stopDist )
			{
				wishVel = flatDir * Definition.MoveSpeed;
				_isMoving = true;
			}

			// Attack if in range
			if ( dist <= Definition.AttackRange && _nextAttack <= 0f )
			{
				PerformAttack( _target );
			}
		}

		// Gravity + character movement
		if ( _cc.IsOnGround )
			_cc.Velocity = wishVel;
		else
			_cc.Velocity = _cc.Velocity.WithX( wishVel.x ).WithY( wishVel.y ) + Vector3.Down * (780f * dt);

		_cc.Move();
	}

	void PerformAttack( GameObject target )
	{
		if ( Definition.Team == Bo2NpcTeam.Zombie )
		{
			_nextAttack = 1.05f;
			BlackOps2Mount.Active?.Assets?.PlaySoundMatching( "zmb_vocals_zombie_attack", "zmb_vocals", WorldPosition, 0.85f );
			DealDamage( target, Definition.AttackDamage, (target.WorldPosition - WorldPosition).Normal );
			return;
		}

		// Ranged firearm burst
		var wdef = Bo2WeaponCatalog.Find( Definition.WeaponId );
		_nextAttack = wdef != null ? Math.Max( 0.22f, wdef.CycleTime * 2.2f ) : 0.45f;

		var muzzlePos = WorldPosition + Vector3.Up * 54f + WorldRotation.Forward * 24f;
		var aimPos = target.WorldPosition + Vector3.Up * 44f;
		var dir = (aimPos - muzzlePos + Vector3.Random * 26f).Normal;

		BlackOps2Mount.Active?.Assets?.PlaySoundMatching( wdef?.FireSound ?? "wpn_an94_fire_plr", "fire", muzzlePos, 0.75f );

		var tr = Scene.Trace.Ray( muzzlePos, muzzlePos + dir * (Definition.AttackRange + 200f) )
			.IgnoreGameObjectHierarchy( GameObject )
			.Run();

		Bo2TracerBeam.Spawn( Scene, muzzlePos, tr.Hit ? tr.HitPosition : muzzlePos + dir * 2000f, false );

		if ( tr.Hit && tr.GameObject.IsValid() )
			DealDamage( tr.GameObject, Definition.AttackDamage, dir );
	}

	void DealDamage( GameObject target, float damage, Vector3 dir )
	{
		var info = new DamageInfo( damage, GameObject, GameObject )
		{
			Position = target.WorldPosition + Vector3.Up * 36f,
		};

		foreach ( var d in target.Components.GetAll<IDamageable>( FindMode.Enabled | FindMode.InAncestors ) )
		{
			d.OnDamage( info );
			break;
		}
	}

	void UpdateSkeletalAnimation()
	{
		if ( !_bodyRenderer.IsValid() || !_bodyRenderer.SceneModel.IsValid() || _bodyParsed == null || _bonePose == null )
			return;

		var clip = (_isMoving ? _moveClip : _idleClip) ?? _moveClip ?? _idleClip;
		if ( clip != null )
		{
			_animTime += Time.Delta;
			float dur = Math.Max( clip.Duration, 0.1f );
			_animTime %= dur;
		}

		float frame = clip != null ? _animTime * clip.FrameRate : 0f;
		bool additive = clip?.IsAdditive ?? false;
		var sm = _bodyRenderer.SceneModel;
		var rootWorld = WorldTransform;
		int count = Math.Min( _bodyParsed.Bones.Count, _bodyRenderer.Model?.BoneCount ?? 0 );

		for ( int i = 0; i < count; i++ )
		{
			var bone = _bodyParsed.Bones[i];
			Vector3 lp = bone.LocalPosition;
			Rotation lr = bone.LocalRotation;

			if ( clip != null && clip.SampleBone( bone.Name, frame, out var aRot, out bool hasRot, out var aTrans, out bool hasTrans ) )
			{
				if ( additive )
				{
					if ( hasRot ) lr = lr * aRot;
					if ( hasTrans ) lp += aTrans;
				}
				else
				{
					if ( hasRot ) lr = aRot;
					if ( hasTrans && bone.ParentIndex >= 0 )
					{
						// Character root bone (j_mainroot) translation in CoD XAnim is a delta relative to bind height
						bool isRoot = bone.Name.Equals( "j_mainroot", StringComparison.OrdinalIgnoreCase ) || bone.ParentIndex == 0;
						lp = isRoot ? bone.LocalPosition + aTrans : aTrans;
					}
				}
			}

			var localTx = new Transform( lp, lr );
			if ( bone.ParentIndex >= 0 && bone.ParentIndex < i )
				_bonePose[i] = _bonePose[bone.ParentIndex].ToWorld( localTx );
			else
				_bonePose[i] = localTx;

			sm.SetBoneOverride( i, _bonePose[i] );
		}

		// Attach separate zombie head model onto its exact authored root bone (e.g. j_spine4)
		if ( _headGo.IsValid() )
		{
			if ( _boneIndex.TryGetValue( _headAttachBone, out int hIdx )
				|| _boneIndex.TryGetValue( "j_spine4", out hIdx )
				|| _boneIndex.TryGetValue( "j_neck", out hIdx )
				|| _boneIndex.TryGetValue( "j_head", out hIdx ) )
			{
				_headGo.WorldTransform = rootWorld.ToWorld( _bonePose[hIdx] );
			}
		}

		if ( _weaponGo.IsValid() )
		{
			if ( _boneIndex.TryGetValue( "tag_weapon_right", out int wIdx ) || _boneIndex.TryGetValue( "j_wrist_ri", out wIdx ) )
				_weaponGo.WorldTransform = rootWorld.ToWorld( _bonePose[wIdx] );
		}
	}

	public void OnDamage( in DamageInfo damage )
	{
		if ( IsDead ) return;
		Health -= damage.Damage;

		if ( Health <= 0f )
		{
			var push = (WorldPosition - damage.Position).Normal;
			Die( push.LengthSquared > 0.01f ? push : -WorldRotation.Forward );
		}
	}

	void Die( Vector3 force )
	{
		IsDead = true;
		_deathTimer = 0f;

		if ( Definition.Team == Bo2NpcTeam.Zombie )
			BlackOps2Mount.Active?.Assets?.PlaySoundMatching( "zmb_vocals_zombie_death", "zmb_vocals", WorldPosition, 0.9f );

		if ( _cc.IsValid() ) _cc.Enabled = false;

		// Physical collapse with impulse
		var rb = GameObject.AddComponent<Rigidbody>();
		rb.MassOverride = 65f;
		rb.ApplyImpulse( (force.Normal + Vector3.Up * 0.35f) * 420f );
		rb.AngularVelocity = new Vector3( Random.Shared.Float( -4f, 4f ), Random.Shared.Float( -4f, 4f ), 0f );
	}
}
