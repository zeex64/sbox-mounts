using IWEngine.T6.Loaders;

namespace IWEngine.T6.Gameplay.Weapons;

/// <summary>
/// First-person Black Ops II viewmodel controller: renders the animated BO2 weapon alongside either
/// retargeted Sandbox first-person human hands (default) or native BO2 SEAL viewhands, with smooth
/// ADS aiming, recoil kickback, walk/sprint bob, and muzzle flash lighting.
/// </summary>
public sealed class Bo2ViewModel : Component
{
	/// <summary>
	/// Uses Sandbox's first-person human arms retargeted onto Black Ops II weapon animations instead of BO2 arms.
	/// Enabled by default; toggleable live in the Black Ops II Q-menu Settings tab.
	/// </summary>
	public static bool UseSandboxHands { get; set; } = true;

	/// <summary>
	/// Optional toggle for custom BO2 dynamic crosshair.
	/// </summary>
	public static bool ShowCrosshair { get; set; } = true;

	Bo2WeaponDef _def;
	T6ModelLoader.ParsedModel _weaponParsed;
	Bo2ViewModelHands _handsRetargeter;

	GameObject _weaponGo;
	SkinnedModelRenderer _weaponRenderer;

	GameObject _sandboxHandsGo;
	SkinnedModelRenderer _sandboxHandsRenderer;

	GameObject _bo2HandsGo;
	SkinnedModelRenderer _bo2HandsRenderer;

	GameObject _muzzleLightGo;
	PointLight _muzzleLight;
	float _muzzleLightTimer;

	T6AnimClip _idleClip;
	T6AnimClip _fireClip;
	T6AnimClip _reloadClip;
	T6AnimClip _pulloutClip;
	T6AnimClip _sprintClip;

	T6AnimClip _activeClip;
	float _animTime;
	bool _activeLoop = true;

	// Procedural feel state
	public float AdsFraction { get; set; }
	public float SprintFraction { get; set; }
	public Vector3 MoveVelocity { get; set; }
	public bool IsPackAPunched { get; set; }

	float _recoilKick;
	float _recoilPitch;
	float _recoilRoll;
	float _bobPhase;
	Vector2 _sway;
	Rotation _lastCamRot;
	bool _hasLastCamRot;
	bool _appliedSandboxHandsState;

	public void Initialize( Bo2WeaponDef def )
	{
		_def = def;
		var mount = BlackOps2Mount.Active;
		if ( mount?.Assets == null || def == null ) return;

		var assets = mount.Assets;

		// 1. Load BO2 weapon viewmodel
		var weaponModel = assets.LoadModel( def.ViewModel, def.ZoneName, withCollision: false, forceSkinned: true );
		_weaponParsed = assets.GetParsedModel( def.ViewModel, def.ZoneName );

		_weaponGo = new GameObject( GameObject, true, $"BO2_VM_{def.Id}" );
		_weaponGo.NetworkMode = NetworkMode.Never;
		_weaponRenderer = _weaponGo.AddComponent<SkinnedModelRenderer>();
		_weaponRenderer.Model = weaponModel;
		_weaponRenderer.UseAnimGraph = false;
		_weaponRenderer.RenderType = ModelRenderer.ShadowRenderType.Off;
		_weaponRenderer.RenderOptions.Overlay = true;
		_weaponRenderer.RenderOptions.Game = false;

		// 2. Load BO2 ViewHands rig + model (used as animation reference AND fallback BO2 arms)
		var bo2HandsModel = assets.LoadModel( Bo2ViewModelHands.DefaultBo2HandsModel, "faction_seals_mp", withCollision: false, forceSkinned: true );
		var bo2HandsParsed = assets.GetParsedModel( Bo2ViewModelHands.DefaultBo2HandsModel, "faction_seals_mp" );

		_bo2HandsGo = new GameObject( GameObject, true, "BO2_NativeHands" );
		_bo2HandsGo.NetworkMode = NetworkMode.Never;
		_bo2HandsRenderer = _bo2HandsGo.AddComponent<SkinnedModelRenderer>();
		_bo2HandsRenderer.Model = bo2HandsModel;
		_bo2HandsRenderer.UseAnimGraph = false;
		_bo2HandsRenderer.RenderType = ModelRenderer.ShadowRenderType.Off;
		_bo2HandsRenderer.RenderOptions.Overlay = true;
		_bo2HandsRenderer.RenderOptions.Game = false;

		// 3. Load Sandbox first-person human hands for retargeting
		var sbHandsModel = Model.Load( Bo2ViewModelHands.DefaultSandboxHandsPath );
		_sandboxHandsGo = new GameObject( GameObject, true, "BO2_SandboxHands" );
		_sandboxHandsGo.NetworkMode = NetworkMode.Never;
		_sandboxHandsRenderer = _sandboxHandsGo.AddComponent<SkinnedModelRenderer>();
		_sandboxHandsRenderer.Model = sbHandsModel;
		_sandboxHandsRenderer.UseAnimGraph = false;
		_sandboxHandsRenderer.RenderType = ModelRenderer.ShadowRenderType.Off;
		_sandboxHandsRenderer.RenderOptions.Overlay = true;
		_sandboxHandsRenderer.RenderOptions.Game = false;

		_handsRetargeter = new Bo2ViewModelHands( bo2HandsParsed, sbHandsModel );

		// 4. Muzzle flash light
		_muzzleLightGo = new GameObject( GameObject, true, "BO2_MuzzleLight" );
		_muzzleLightGo.NetworkMode = NetworkMode.Never;
		_muzzleLight = _muzzleLightGo.AddComponent<PointLight>();
		_muzzleLight.Radius = 220f;
		_muzzleLight.LightColor = def.IsRayGun ? new Color( 0.25f, 1.0f, 0.35f ) : new Color( 1.0f, 0.72f, 0.35f );
		_muzzleLight.Enabled = false;

		// 5. Load matching T6 XAnim clips
		string stem = def.AnimStem;
		_idleClip = assets.LoadAnim( $"viewmodel_{stem}_idle", def.ZoneName )
			?? assets.LoadAnim( "viewmodel_an94_idle", "common_mp" );
		_fireClip = assets.LoadAnim( $"viewmodel_{stem}_fire", def.ZoneName )
			?? assets.LoadAnim( $"viewmodel_{stem}_ads_fire", def.ZoneName );
		_reloadClip = assets.LoadAnim( $"viewmodel_{stem}_reload", def.ZoneName )
			?? assets.LoadAnim( $"viewmodel_{stem}_reload_empty", def.ZoneName );
		_pulloutClip = assets.LoadAnim( $"viewmodel_{stem}_pullout", def.ZoneName )
			?? assets.LoadAnim( $"viewmodel_{stem}_first_raise", def.ZoneName );
		_sprintClip = assets.LoadAnim( $"viewmodel_{stem}_sprint_loop", def.ZoneName );

		ApplyHandsMode( force: true );
		PlayPullout();
	}

	void ApplyHandsMode( bool force = false )
	{
		if ( !force && _appliedSandboxHandsState == UseSandboxHands )
			return;

		_appliedSandboxHandsState = UseSandboxHands;
		bool useSb = UseSandboxHands && _sandboxHandsRenderer.IsValid() && _sandboxHandsRenderer.Model != null && !_sandboxHandsRenderer.Model.IsError;

		if ( _sandboxHandsGo.IsValid() ) _sandboxHandsGo.Enabled = useSb;
		if ( _bo2HandsGo.IsValid() ) _bo2HandsGo.Enabled = !useSb;
	}

	public void PlayPullout()
	{
		if ( _pulloutClip != null )
		{
			_activeClip = _pulloutClip;
			_animTime = 0f;
			_activeLoop = false;
		}
		else
		{
			PlayIdle();
		}
	}

	public void PlayIdle()
	{
		_activeClip = _idleClip;
		_animTime = 0f;
		_activeLoop = true;
	}

	public void PlayFire()
	{
		if ( _fireClip != null )
		{
			_activeClip = _fireClip;
			_animTime = 0f;
			_activeLoop = false;
		}

		_recoilKick = Math.Min( _recoilKick + (_def?.IsMelee == true ? -3.5f : 1.6f), 4.2f );
		_recoilPitch = Math.Min( _recoilPitch + (_def?.RecoilPitch ?? 0.8f) * 2.2f, 10f );
		_recoilRoll += Random.Shared.Float( -1.8f, 1.8f );

		if ( _def?.IsMelee != true && _muzzleLight.IsValid() )
		{
			_muzzleLight.LightColor = IsPackAPunched
				? new Color( 1.0f, 0.25f, 0.85f )
				: (_def?.IsRayGun == true ? new Color( 0.2f, 1.0f, 0.35f ) : new Color( 1.0f, 0.72f, 0.35f ));
			_muzzleLight.Enabled = true;
			_muzzleLightTimer = 0.055f;
		}
	}

	public void PlayReload()
	{
		if ( _reloadClip != null )
		{
			_activeClip = _reloadClip;
			_animTime = 0f;
			_activeLoop = false;
		}
	}

	public void UpdateForCamera( CameraComponent camera )
	{
		if ( !camera.IsValid() ) return;
		ApplyHandsMode();

		float dt = Math.Clamp( Time.Delta, 0f, 0.05f );

		// Advance animation clock
		if ( _activeClip != null )
		{
			_animTime += dt;
			float dur = Math.Max( _activeClip.Duration, 0.05f );
			if ( _animTime >= dur )
			{
				if ( _activeLoop || _activeClip.IsLooping )
					_animTime %= dur;
				else
					PlayIdle();
			}
		}

		// Smooth decay of recoil & muzzle flash
		_recoilKick = MathX.Lerp( _recoilKick, 0f, dt * 14f );
		_recoilPitch = MathX.Lerp( _recoilPitch, 0f, dt * 12f );
		_recoilRoll = MathX.Lerp( _recoilRoll, 0f, dt * 12f );

		if ( _muzzleLightTimer > 0f )
		{
			_muzzleLightTimer -= dt;
			if ( _muzzleLightTimer <= 0f && _muzzleLight.IsValid() )
				_muzzleLight.Enabled = false;
		}

		// Look sway
		var camRot = camera.WorldRotation;
		if ( _hasLastCamRot )
		{
			var deltaAng = (_lastCamRot.Inverse * camRot).Angles();
			_sway = Vector2.Lerp( _sway, new Vector2( Math.Clamp( deltaAng.yaw, -6f, 6f ), Math.Clamp( deltaAng.pitch, -6f, 6f ) ), dt * 12f );
		}
		_lastCamRot = camRot;
		_hasLastCamRot = true;

		// Walk bob
		float speed = MoveVelocity.WithZ( 0 ).Length;
		if ( speed > 20f )
			_bobPhase += dt * Math.Clamp( speed / 26f, 4f, 11f );
		float bobScale = Math.Clamp( speed / 220f, 0f, 1f ) * (1f - AdsFraction * 0.8f);
		float bobX = MathF.Cos( _bobPhase ) * 0.45f * bobScale;
		float bobZ = MathF.Abs( MathF.Sin( _bobPhase ) ) * -0.45f * bobScale;

		// Hip-fire -> ADS -> Sprint viewmodel placement in camera-local space
		// BO2 tag_view origin sits at camera eye (X forward, Y left, Z up)
		Vector3 hipOffset = new( -0.6f, -1.2f, -0.8f );
		Vector3 adsOffset = _def?.AdsOffset != default ? _def.AdsOffset : new Vector3( -1.8f, 3.65f, 1.35f );
		Vector3 sprintOffset = new( -0.5f, 2.5f, -2.0f );

		Vector3 localPos = Vector3.Lerp( hipOffset, adsOffset, AdsFraction );
		localPos = Vector3.Lerp( localPos, sprintOffset, SprintFraction * (1f - AdsFraction) );
		localPos += new Vector3( -_recoilKick, bobX + _sway.x * 0.14f, bobZ - _sway.y * 0.10f );

		var localRot = Rotation.From(
			-_recoilPitch + SprintFraction * (1f - AdsFraction) * 14f,
			_sway.x * 0.35f + SprintFraction * (1f - AdsFraction) * 28f,
			_recoilRoll + SprintFraction * (1f - AdsFraction) * -14f );

		var rigRootWorld = camera.WorldTransform.ToWorld( new Transform( localPos, localRot ) );
		WorldTransform = rigRootWorld;

		// Evaluate BO2 animation pose & drive hands + weapon bones
		var evalClip = (SprintFraction > 0.65f && AdsFraction < 0.1f && _activeClip == _idleClip && _sprintClip != null)
			? _sprintClip
			: _activeClip;
		float frame = evalClip != null ? _animTime * evalClip.FrameRate : 0f;

		if ( _handsRetargeter != null )
		{
			var tagWeaponLocal = _handsRetargeter.EvaluateBo2Pose( evalClip, frame );
			var weaponWorld = rigRootWorld.ToWorld( tagWeaponLocal );

			if ( _weaponGo.IsValid() )
			{
				_weaponGo.WorldTransform = weaponWorld;
				_handsRetargeter.ApplyToWeaponModel( _weaponRenderer, _weaponParsed, evalClip, frame );
			}

			if ( _appliedSandboxHandsState && _sandboxHandsGo.IsValid() )
			{
				_sandboxHandsGo.WorldTransform = rigRootWorld;
				_handsRetargeter.ApplyToSandboxHands( _sandboxHandsRenderer );
			}
			else if ( _bo2HandsGo.IsValid() )
			{
				_bo2HandsGo.WorldTransform = rigRootWorld;
				_handsRetargeter.ApplyToBo2Hands( _bo2HandsRenderer );
			}

			if ( _muzzleLightGo.IsValid() )
				_muzzleLightGo.WorldPosition = weaponWorld.PointToWorld( new Vector3( 24f, 0f, 3f ) );
		}
	}

	protected override void OnDestroy()
	{
		_weaponGo?.Destroy();
		_sandboxHandsGo?.Destroy();
		_bo2HandsGo?.Destroy();
		_muzzleLightGo?.Destroy();
	}
}
