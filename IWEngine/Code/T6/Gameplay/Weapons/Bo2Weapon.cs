namespace IWEngine.T6.Gameplay.Weapons;

/// <summary>
/// Full-featured Call of Duty: Black Ops II weapon component integrated with Sandbox's
/// <see cref="BaseCombatWeapon"/> inventory, supporting hitscan firearms, shotguns, snipers,
/// explosive launchers, the Zombies Ray Gun, melee weapons, Pack-a-Punch upgrades, ADS zoom,
/// recoil, BO2 audio, and first-person retargeted Sandbox hands.
/// </summary>
[Title( "Black Ops II Weapon" )]
[Category( "IW Engine / Black Ops II" )]
public sealed class Bo2Weapon : BaseCombatWeapon
{
	[Property] public string WeaponId { get; set; } = "an94_mp";
	[Property] public bool IsPackAPunched { get; set; }

	Bo2WeaponDef _def;
	Bo2ViewModel _viewModel;
	SkinnedModelRenderer _worldRenderer;

	public int AmmoInClip { get; private set; }
	public int ReserveAmmo { get; private set; }
	public new bool IsReloading { get; private set; }
	public float AdsFraction { get; private set; }
	public Bo2WeaponDef Definition => _def ??= Bo2WeaponCatalog.Find( WeaponId ) ?? Bo2WeaponCatalog.All[0];

	public string DisplayTitle => IsPackAPunched ? Definition.PackAPunchTitle : Definition.Title;

	TimeUntil _nextFire;
	TimeUntil _reloadEnd;
	bool _triggerHeld;

	protected override void OnStart()
	{
		base.OnStart();
		ApplyDefinition();
	}

	public void Configure( Bo2WeaponDef def, bool packAPunched = false )
	{
		WeaponId = def.Id;
		_def = def;
		IsPackAPunched = packAPunched;
		ApplyDefinition();
	}

	public void UpgradePackAPunch()
	{
		if ( IsPackAPunched ) return;
		IsPackAPunched = true;
		var d = Definition;
		AmmoInClip = Math.Max( d.ClipSize * 2, 1 );
		ReserveAmmo = Math.Max( d.ReserveAmmo * 2, 60 );
		if ( _viewModel.IsValid() ) _viewModel.IsPackAPunched = true;
		BlackOps2Mount.Active?.Assets?.PlaySoundMatching( "zmb_perks_packa_upgrade", "packa", WorldPosition, 1.0f, spatial: false );
	}

	void ApplyDefinition()
	{
		var d = Definition;
		int clipMult = IsPackAPunched ? 2 : 1;
		AmmoInClip = d.ClipSize * clipMult;
		ReserveAmmo = d.ReserveAmmo * clipMult;

		var wm = BlackOps2Mount.Active?.Assets?.LoadModel(
			string.IsNullOrEmpty( d.WorldModel ) ? d.ViewModel : d.WorldModel,
			d.ZoneName,
			withCollision: false );

		if ( wm != null )
		{
			_worldRenderer = GameObject.GetComponentInChildren<SkinnedModelRenderer>() ?? GameObject.AddComponent<SkinnedModelRenderer>();
			_worldRenderer.Model = wm;
		}
	}

	protected override void OnEquipped()
	{
		base.OnEquipped();
		ApplyDefinition();
		IsReloading = false;
		AdsFraction = 0f;

		if ( _worldRenderer.IsValid() )
			_worldRenderer.Enabled = !IsFirstPersonOwner();

		EnsureViewModel();
		_viewModel?.PlayPullout();
	}

	protected override void OnHolstered()
	{
		base.OnHolstered();
		IsReloading = false;
		AdsFraction = 0f;
		DestroyBo2ViewModel();
	}

	protected override void OnDisabled()
	{
		base.OnDisabled();
		DestroyBo2ViewModel();
	}

	protected override void OnDestroy()
	{
		DestroyBo2ViewModel();
		base.OnDestroy();
	}

	bool IsFirstPersonOwner()
	{
		if ( Application.IsDedicatedServer ) return false;
		var cam = Scene?.Camera;
		if ( !cam.IsValid() ) return false;
		var owner = GameObject.Root;
		return owner.IsValid() && !owner.IsProxy;
	}

	void EnsureViewModel()
	{
		if ( !IsFirstPersonOwner() ) return;
		if ( _viewModel.IsValid() ) return;

		var vmGo = new GameObject( true, $"BO2_ViewModel_{Definition.Id}" );
		vmGo.NetworkMode = NetworkMode.Never;
		_viewModel = vmGo.AddComponent<Bo2ViewModel>();
		_viewModel.IsPackAPunched = IsPackAPunched;
		_viewModel.Initialize( Definition );
	}

	void DestroyBo2ViewModel()
	{
		if ( _viewModel.IsValid() )
			_viewModel.GameObject.Destroy();
		_viewModel = null;
	}

	protected override void OnControl()
	{
		var d = Definition;
		float dt = Math.Clamp( Time.Delta, 0f, 0.05f );

		// Finish reload
		if ( IsReloading && _reloadEnd <= 0f )
		{
			IsReloading = false;
			int maxClip = d.ClipSize * (IsPackAPunched ? 2 : 1);
			int needed = maxClip - AmmoInClip;
			int take = Math.Min( needed, ReserveAmmo );
			AmmoInClip += take;
			ReserveAmmo -= take;
		}

		// ADS toggle/hold
		bool wantsAds = Input.Down( "attack2" ) && !IsReloading && !d.IsMelee;
		AdsFraction = MathX.Lerp( AdsFraction, wantsAds ? 1f : 0f, dt * 11f );

		// Manual reload
		int cap = d.ClipSize * (IsPackAPunched ? 2 : 1);
		if ( Input.Pressed( "reload" ) && !IsReloading && !d.IsMelee && AmmoInClip < cap && ReserveAmmo > 0 )
		{
			StartReload();
		}

		// Fire
		bool fireInput = d.FullAuto ? Input.Down( "attack1" ) : Input.Pressed( "attack1" );
		if ( fireInput && !IsReloading && _nextFire <= 0f )
		{
			if ( d.IsMelee )
			{
				DoMeleeAttack();
			}
			else if ( AmmoInClip > 0 )
			{
				FireWeapon();
			}
			else if ( ReserveAmmo > 0 )
			{
				StartReload();
			}
		}

		_triggerHeld = Input.Down( "attack1" );
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();

		if ( _viewModel.IsValid() && Scene?.Camera.IsValid() == true )
		{
			_viewModel.AdsFraction = AdsFraction;
			_viewModel.IsPackAPunched = IsPackAPunched;

			var pc = GameObject.Root.GetComponentInChildren<PlayerController>();
			if ( pc.IsValid() )
			{
				_viewModel.MoveVelocity = pc.Velocity;
				bool sprinting = Input.Down( "run" ) && pc.Velocity.WithZ( 0 ).Length > 180f && AdsFraction < 0.1f;
				_viewModel.SprintFraction = MathX.Lerp( _viewModel.SprintFraction, sprinting ? 1f : 0f, Time.Delta * 10f );
			}

			_viewModel.UpdateForCamera( Scene.Camera );
		}
	}

	protected override void ModifyCamera( CameraComponent camera, ref CameraView view )
	{
		base.ModifyCamera( camera, ref view );
		if ( AdsFraction > 0.01f )
		{
			float targetFov = Definition.AdsFov;
			view.FieldOfView = MathX.Lerp( view.FieldOfView, targetFov, AdsFraction );
		}
	}

	void StartReload()
	{
		IsReloading = true;
		_reloadEnd = Math.Max( 0.4f, Definition.ReloadTime );
		_viewModel?.PlayReload();
		BlackOps2Mount.Active?.Assets?.PlaySoundMatching( "wpn_reload", "reload", WorldPosition, 0.7f, spatial: false );
	}

	void FireWeapon()
	{
		var d = Definition;
		_nextFire = d.CycleTime;
		AmmoInClip = Math.Max( 0, AmmoInClip - 1 );

		_viewModel?.PlayFire();

		// Play authentic BO2 gunfire audio
		BlackOps2Mount.Active?.Assets?.PlaySoundMatching( d.FireSound, "fire_plr", WorldPosition, 0.95f, spatial: false );

		// Apply camera recoil kick
		var pc = GameObject.Root.GetComponentInChildren<PlayerController>();
		if ( pc.IsValid() )
		{
			float adsMul = MathX.Lerp( 1f, 0.55f, AdsFraction );
			var eye = pc.EyeAngles;
			eye.pitch -= d.RecoilPitch * adsMul;
			eye.yaw += Random.Shared.Float( -d.RecoilYaw, d.RecoilYaw ) * adsMul;
			pc.EyeAngles = eye;
		}

		var ray = GetAimRay();
		float dmg = d.Damage * (IsPackAPunched ? 2.25f : 1.0f);

		if ( d.IsRayGun )
		{
			SpawnProjectile( ray, speed: 1600f, damage: dmg, radius: 135f, isRayGun: true );
			return;
		}

		if ( d.IsExplosive )
		{
			SpawnProjectile( ray, speed: 1350f, damage: dmg, radius: 220f, isRayGun: false );
			return;
		}

		// Hitscan pellets / bullets
		float spread = d.Spread * MathX.Lerp( 1f, 0.12f, AdsFraction );
		for ( int p = 0; p < Math.Max( 1, d.Pellets ); p++ )
		{
			var dir = (ray.Forward + Vector3.Random * spread).Normal;
			var tr = Scene.Trace.Ray( ray.Position, ray.Position + dir * 12000f )
				.IgnoreGameObjectHierarchy( GameObject.Root )
				.UseHitboxes()
				.Run();

			if ( tr.Hit )
			{
				ApplyHitDamage( tr.GameObject, tr.HitPosition, dir, dmg );
				SpawnImpactEffect( tr.HitPosition, tr.Normal, IsPackAPunched );
			}

			// Visual bullet tracer
			if ( p == 0 )
				Bo2TracerBeam.Spawn( Scene, ray.Position + ray.Forward * 18f + Vector3.Down * 4f, tr.Hit ? tr.HitPosition : ray.Position + dir * 4000f, IsPackAPunched );
		}
	}

	void DoMeleeAttack()
	{
		var d = Definition;
		_nextFire = d.CycleTime;
		_viewModel?.PlayFire();
		BlackOps2Mount.Active?.Assets?.PlaySoundMatching( d.FireSound, "knife", WorldPosition, 0.9f, spatial: false );

		var ray = GetAimRay();
		var tr = Scene.Trace.Ray( ray.Position, ray.Position + ray.Forward * 88f )
			.Radius( 12f )
			.IgnoreGameObjectHierarchy( GameObject.Root )
			.Run();

		if ( tr.Hit )
		{
			ApplyHitDamage( tr.GameObject, tr.HitPosition, ray.Forward, d.Damage );
			SpawnImpactEffect( tr.HitPosition, tr.Normal, false );
		}
	}

	Ray GetAimRay()
	{
		if ( Scene?.Camera.IsValid() == true )
			return new Ray( Scene.Camera.WorldPosition, Scene.Camera.WorldRotation.Forward );
		return new Ray( WorldPosition + Vector3.Up * 56f, WorldRotation.Forward );
	}

	void ApplyHitDamage( GameObject target, Vector3 hitPos, Vector3 dir, float damage )
	{
		if ( !target.IsValid() ) return;
		var dmgInfo = new DamageInfo( damage, GameObject.Root, GameObject )
		{
			Position = hitPos,
		};

		foreach ( var d in target.Components.GetAll<IDamageable>( FindMode.Enabled | FindMode.InAncestors ) )
		{
			d.OnDamage( dmgInfo );
			break;
		}

		var rb = target.Components.Get<Rigidbody>( FindMode.Enabled | FindMode.InAncestors );
		if ( rb.IsValid() )
			rb.ApplyImpulseAt( hitPos, dir * (damage * 180f) );
	}

	void SpawnProjectile( Ray ray, float speed, float damage, float radius, bool isRayGun )
	{
		var go = new GameObject( true, isRayGun ? "BO2_RayGunBolt" : "BO2_Rocket" );
		go.WorldPosition = ray.Position + ray.Forward * 24f;
		go.WorldRotation = Rotation.LookAt( ray.Forward );
		var proj = go.AddComponent<Bo2Projectile>();
		proj.Initialize( GameObject.Root, ray.Forward * speed, damage, radius, isRayGun, IsPackAPunched );
	}

	void SpawnImpactEffect( Vector3 pos, Vector3 normal, bool pap )
	{
		var go = new GameObject( true, "BO2_ImpactFlash" );
		go.WorldPosition = pos + normal * 2f;
		var lt = go.AddComponent<PointLight>();
		lt.Radius = 70f;
		lt.LightColor = pap ? new Color( 1f, 0.3f, 0.9f ) : new Color( 1f, 0.8f, 0.45f );
		var kill = go.AddComponent<Bo2TimedDestroy>();
		kill.Lifetime = 0.08f;
	}

	public override void DrawCrosshair( Painter painter, Vector2 center )
	{
		if ( !Bo2ViewModel.ShowCrosshair || AdsFraction > 0.7f )
			return;

		using var scope = painter.Scope();
		float gap = 14f + (1f - AdsFraction) * 6f;
		float len = 10f;
		var col = IsPackAPunched ? new Color( 1f, 0.45f, 0.95f, 0.9f ) : new Color( 1f, 0.85f, 0.45f, 0.9f );
		painter.Stroke = Stroke.Solid( col, 2f );
		painter.Line( center + Vector2.Left * (gap + len), center + Vector2.Left * gap );
		painter.Line( center + Vector2.Right * (gap + len), center + Vector2.Right * gap );
		painter.Line( center + Vector2.Up * (gap + len), center + Vector2.Up * gap );
		painter.Line( center + Vector2.Down * (gap + len), center + Vector2.Down * gap );
	}

	/// <summary>
	/// Gives and immediately equips a Black Ops II weapon to the local player (or spawns it at their feet if no inventory exists).
	/// </summary>
	public static Bo2Weapon GiveToPlayer( GameObject playerObj, Bo2WeaponDef def, bool packAPunched = false )
	{
		if ( !playerObj.IsValid() || def == null ) return null;

		var inventory = playerObj.Root.GetComponentInChildren<BaseInventoryComponent>();
		if ( inventory.IsValid() )
		{
			foreach ( var existing in inventory.Items )
			{
				if ( existing is Bo2Weapon bw && bw.WeaponId.Equals( def.Id, StringComparison.OrdinalIgnoreCase ) )
				{
					if ( packAPunched ) bw.UpgradePackAPunch();
					inventory.Switch( bw, allowHolster: false );
					return bw;
				}
			}
		}

		var go = new GameObject( true, $"bo2_wpn_{def.Id}" );
		go.WorldPosition = playerObj.WorldPosition + Vector3.Up * 36f;
		var weapon = go.AddComponent<Bo2Weapon>();
		weapon.Configure( def, packAPunched );

		if ( inventory.IsValid() )
		{
			if ( inventory.Add( weapon ) )
				inventory.Switch( weapon, allowHolster: false );
		}

		return weapon;
	}
}

/// <summary>
/// Ray Gun plasma bolt &amp; RPG/SMAW/War Machine explosive projectile.
/// </summary>
public sealed class Bo2Projectile : Component
{
	GameObject _attacker;
	Vector3 _velocity;
	float _damage;
	float _radius;
	bool _isRayGun;
	bool _isPap;
	float _life = 4.5f;

	public void Initialize( GameObject attacker, Vector3 velocity, float damage, float radius, bool isRayGun, bool isPap )
	{
		_attacker = attacker;
		_velocity = velocity;
		_damage = damage;
		_radius = radius;
		_isRayGun = isRayGun;
		_isPap = isPap;

		var light = GameObject.AddComponent<PointLight>();
		light.Radius = isRayGun ? 180f : 140f;
		light.LightColor = isRayGun
			? (isPap ? new Color( 1f, 0.15f, 0.2f ) : new Color( 0.15f, 1.0f, 0.3f ))
			: new Color( 1.0f, 0.65f, 0.2f );

		var mr = GameObject.AddComponent<ModelRenderer>();
		mr.Model = Model.Load( "models/dev/sphere.vmdl" );
		mr.Tint = light.LightColor;
		GameObject.WorldScale = isRayGun ? new Vector3( 0.14f ) : new Vector3( 0.18f );
	}

	protected override void OnFixedUpdate()
	{
		_life -= Time.Delta;
		if ( _life <= 0f ) { GameObject.Destroy(); return; }

		if ( !_isRayGun )
			_velocity += Vector3.Down * (260f * Time.Delta);

		var next = WorldPosition + _velocity * Time.Delta;
		var tr = Scene.Trace.Ray( WorldPosition, next )
			.Radius( 6f )
			.IgnoreGameObjectHierarchy( _attacker )
			.Run();

		if ( tr.Hit )
		{
			Explode( tr.HitPosition );
			return;
		}

		WorldPosition = next;
	}

	void Explode( Vector3 pos )
	{
		BlackOps2Mount.Active?.Assets?.PlaySoundMatching( _isRayGun ? "wpn_rgun_exp" : "exp_rpg", "exp", pos, 1.0f );

		// Splash damage
		foreach ( var col in Scene.FindInPhysics( new Sphere( pos, _radius ) ) )
		{
			if ( !col.IsValid() ) continue;
			float dist = Vector3.DistanceBetween( pos, col.WorldPosition );
			float falloff = Math.Clamp( 1f - dist / _radius, 0.2f, 1f );
			var dir = (col.WorldPosition - pos).Normal;
			var info = new DamageInfo( _damage * falloff, _attacker, GameObject )
			{
				Position = pos,
			};

			foreach ( var d in col.Components.GetAll<IDamageable>( FindMode.Enabled | FindMode.InAncestors ) )
			{
				d.OnDamage( info );
				break;
			}

			var rb = col.Components.Get<Rigidbody>( FindMode.Enabled | FindMode.InAncestors );
			if ( rb.IsValid() )
				rb.ApplyImpulse( (dir + Vector3.Up * 0.4f).Normal * (850f * falloff) );
		}

		// Brief explosion flash
		var flash = new GameObject( true, "BO2_ExplosionFlash" );
		flash.WorldPosition = pos + Vector3.Up * 10f;
		var lt = flash.AddComponent<PointLight>();
		lt.Radius = _radius * 2.5f;
		lt.LightColor = _isRayGun
			? (_isPap ? new Color( 1f, 0.2f, 0.25f ) : new Color( 0.2f, 1f, 0.35f ))
			: new Color( 1f, 0.6f, 0.15f );
		flash.AddComponent<Bo2TimedDestroy>().Lifetime = 0.22f;

		GameObject.Destroy();
	}
}

internal sealed class Bo2TracerBeam : Component
{
	Vector3 _start;
	Vector3 _end;
	Color _color;
	float _life = 0.06f;

	public static void Spawn( Scene scene, Vector3 start, Vector3 end, bool pap )
	{
		if ( !scene.IsValid() ) return;
		var go = new GameObject( true, "BO2_Tracer" );
		go.NetworkMode = NetworkMode.Never;
		var t = go.AddComponent<Bo2TracerBeam>();
		t._start = start;
		t._end = end;
		t._color = pap ? new Color( 1f, 0.3f, 0.9f ) : new Color( 1f, 0.85f, 0.45f );
	}

	protected override void OnUpdate()
	{
		_life -= Time.Delta;
		if ( _life <= 0f ) { GameObject.Destroy(); return; }
		DebugOverlay.Line( _start, _end, _color );
	}
}

public sealed class Bo2TimedDestroy : Component
{
	public float Lifetime { get; set; } = 0.15f;

	protected override void OnUpdate()
	{
		Lifetime -= Time.Delta;
		if ( Lifetime <= 0f )
			GameObject.Destroy();
	}
}
