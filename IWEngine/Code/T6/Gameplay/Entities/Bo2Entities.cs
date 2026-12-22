using IWEngine.T6.Gameplay.Weapons;

namespace IWEngine.T6.Gameplay.Entities;

public enum Bo2EntityKind
{
	MysteryBox,
	PackAPunch,
	PerkJuggernog,
	PerkSpeedCola,
	PerkDoubleTap,
	PerkStaminUp,
	PerkQuickRevive,
	MaxAmmo,
	ExplosiveBarrel,
}

public sealed record Bo2EntityDef(
	string Id,
	string Title,
	string Subtitle,
	Bo2EntityKind Kind,
	string ZoneName,
	string ModelName,
	Color GlowColor )
{
	public string ModelMountPath => $"mount://bo2/models/props/{ModelName}.vmdl";
}

/// <summary>
/// Interactive Call of Duty: Black Ops II Zombies &amp; Sandbox entities (Mystery Box, Pack-a-Punch,
/// Perk-a-Cola machines, Max Ammo, Explosive Barrel).
/// </summary>
public static class Bo2EntityCatalog
{
	public static readonly Bo2EntityDef[] All =
	[
		new( "mystery_box", "Mystery Box", "Press E for a random BO2 weapon (incl. Ray Gun!)",
			Bo2EntityKind.MysteryBox, "common_mp", "t6_wpn_briefcase_bomb_world", new Color( 0.35f, 0.75f, 1.0f ) ),
		new( "pack_a_punch", "Pack-a-Punch", "Press E to upgrade your held BO2 weapon (2.25x DMG, 2x Mag)",
			Bo2EntityKind.PackAPunch, "zm_transit", "zombie_vending_doubletap2_on", new Color( 0.9f, 0.25f, 1.0f ) ),
		new( "perk_juggernog", "Juggernog Machine", "Press E to boost player durability & heal",
			Bo2EntityKind.PerkJuggernog, "zm_transit", "zombie_vending_jugg_on", new Color( 1.0f, 0.2f, 0.2f ) ),
		new( "perk_speedcola", "Speed Cola Machine", "Press E to refill & prime held BO2 weapon",
			Bo2EntityKind.PerkSpeedCola, "zm_transit", "zombie_vending_sleight", new Color( 0.2f, 1.0f, 0.35f ) ),
		new( "perk_doubletap", "Double Tap Root Beer II", "Press E to supercharge weapon ammo",
			Bo2EntityKind.PerkDoubleTap, "zm_transit", "zombie_vending_doubletap2_on", new Color( 1.0f, 0.65f, 0.15f ) ),
		new( "perk_staminup", "Stamin-Up Machine", "Press E for sprint boost & full heal",
			Bo2EntityKind.PerkStaminUp, "zm_transit", "zombie_vending_marathon_on", new Color( 1.0f, 0.9f, 0.2f ) ),
		new( "perk_revive", "Quick Revive Machine", "Press E for Quick Revive refreshment",
			Bo2EntityKind.PerkQuickRevive, "zm_transit", "zombie_vending_revive_on", new Color( 0.25f, 0.7f, 1.0f ) ),
		new( "max_ammo", "Max Ammo Crate", "Press E to refill all BO2 weapons to full ammo",
			Bo2EntityKind.MaxAmmo, "common_zm", "zombie_bomb", new Color( 1.0f, 0.85f, 0.2f ) ),
		new( "explosive_barrel", "Explosive Supply Crate", "Shoot to detonate with fiery splash damage",
			Bo2EntityKind.ExplosiveBarrel, "common_mp", "t6_wpn_grenade_supply_world", new Color( 1.0f, 0.35f, 0.1f ) ),
	];

	public static Bo2EntityDef Find( string id ) =>
		All.FirstOrDefault( e => e.Id.Equals( id, StringComparison.OrdinalIgnoreCase ) );

	public static GameObject Spawn( Scene scene, Bo2EntityDef def, Vector3 position, Rotation rotation )
	{
		if ( !scene.IsValid() || def == null ) return null;

		var go = new GameObject( true, $"BO2_{def.Title}" );
		go.WorldPosition = position;
		go.WorldRotation = rotation;

		var model = BlackOps2Mount.Active?.Assets?.LoadModel( def.ModelName, def.ZoneName, withCollision: true );
		var mr = go.AddComponent<ModelRenderer>();
		mr.Model = model ?? Model.Load( "models/dev/box.vmdl" );

		if ( model != null )
		{
			var mc = go.AddComponent<ModelCollider>();
			mc.Model = model;
			mc.Static = def.Kind != Bo2EntityKind.ExplosiveBarrel;
		}
		else
		{
			var bc = go.AddComponent<BoxCollider>();
			bc.Scale = new Vector3( 36, 36, 64 );
			bc.Center = new Vector3( 0, 0, 32 );
		}

		var lightGo = new GameObject( go, true, "Glow" );
		lightGo.LocalPosition = new Vector3( 0, 0, 48f );
		var lt = lightGo.AddComponent<PointLight>();
		lt.Radius = 160f;
		lt.LightColor = def.GlowColor;

		if ( def.Kind == Bo2EntityKind.ExplosiveBarrel )
		{
			var rb = go.AddComponent<Rigidbody>();
			rb.MassOverride = 45f;
			go.AddComponent<Bo2ExplosiveBarrel>();
		}
		else
		{
			var inter = go.AddComponent<Bo2InteractiveMachine>();
			inter.EntityId = def.Id;
		}

		return go;
	}
}

/// <summary>
/// Interactive pressable BO2 machine / pickup (Mystery Box, Pack-a-Punch, Perk-a-Cola, Max Ammo).
/// </summary>
public sealed class Bo2InteractiveMachine : Component, Component.IPressable
{
	[Property] public string EntityId { get; set; } = "mystery_box";
	TimeUntil _cooldown;

	public bool CanPress( Component.IPressable.Event e ) => _cooldown <= 0f;

	public bool Press( Component.IPressable.Event e )
	{
		if ( _cooldown > 0f ) return false;
		_cooldown = 1.25f;

		var def = Bo2EntityCatalog.Find( EntityId );
		if ( def == null ) return false;

		var player = e.Source?.GameObject?.Root
			?? Scene.GetAllComponents<PlayerController>().FirstOrDefault()?.GameObject;
		if ( !player.IsValid() ) return false;

		switch ( def.Kind )
		{
			case Bo2EntityKind.MysteryBox:
			{
				var pool = Bo2WeaponCatalog.All.Where( w => !w.IsMelee ).ToArray();
				var pick = pool[Random.Shared.Next( pool.Length )];
				Bo2Weapon.GiveToPlayer( player, pick );
				BlackOps2Mount.Active?.Assets?.PlaySoundMatching( "zmb_music_box", "box", WorldPosition, 1.0f );
				Log.Info( $"[BO2 Mystery Box] Awarded {pick.Title}!" );
				break;
			}
			case Bo2EntityKind.PackAPunch:
			{
				var held = player.GetComponentInChildren<Bo2Weapon>();
				if ( held.IsValid() )
				{
					held.UpgradePackAPunch();
					Log.Info( $"[BO2 Pack-a-Punch] Upgraded weapon to {held.DisplayTitle}!" );
				}
				else
				{
					// If not holding a BO2 weapon, award Porter's X2 Ray Gun!
					var rg = Bo2WeaponCatalog.Find( "ray_gun_zm" );
					if ( rg != null ) Bo2Weapon.GiveToPlayer( player, rg, packAPunched: true );
				}
				break;
			}
			case Bo2EntityKind.PerkJuggernog:
			case Bo2EntityKind.PerkSpeedCola:
			case Bo2EntityKind.PerkDoubleTap:
			case Bo2EntityKind.PerkStaminUp:
			case Bo2EntityKind.PerkQuickRevive:
			case Bo2EntityKind.MaxAmmo:
			{
				BlackOps2Mount.Active?.Assets?.PlaySoundMatching( "zmb_perks_bottle_drink", "perk", WorldPosition, 1.0f );
				// Refill all held BO2 weapons
				foreach ( var w in player.GetComponentsInChildren<Bo2Weapon>( true ) )
					w.Configure( w.Definition, w.IsPackAPunched );
				Log.Info( $"[BO2] Activated {def.Title}!" );
				break;
			}
		}

		return true;
	}
}

public sealed class Bo2ExplosiveBarrel : Component, Component.IDamageable
{
	float _health = 45f;
	bool _detonated;

	public void OnDamage( in DamageInfo damage )
	{
		if ( _detonated ) return;
		_health -= damage.Damage;
		if ( _health <= 0f )
			Detonate( damage.Attacker );
	}

	void Detonate( GameObject attacker )
	{
		_detonated = true;
		var pos = WorldPosition + Vector3.Up * 20f;
		BlackOps2Mount.Active?.Assets?.PlaySoundMatching( "exp_barrel", "exp", pos, 1.0f );

		const float Radius = 280f;
		foreach ( var col in Scene.FindInPhysics( new Sphere( pos, Radius ) ) )
		{
			if ( !col.IsValid() || col == GameObject ) continue;
			float dist = Vector3.DistanceBetween( pos, col.WorldPosition );
			float falloff = Math.Clamp( 1f - dist / Radius, 0.15f, 1f );
			var dir = (col.WorldPosition - pos).Normal;
			var info = new DamageInfo( 240f * falloff, attacker ?? GameObject, GameObject )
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
				rb.ApplyImpulse( (dir + Vector3.Up * 0.45f).Normal * (1000f * falloff) );
		}

		var flash = new GameObject( true, "BO2_BarrelBlast" );
		flash.WorldPosition = pos;
		var lt = flash.AddComponent<PointLight>();
		lt.Radius = 460f;
		lt.LightColor = new Color( 1.0f, 0.55f, 0.15f );
		flash.AddComponent<Bo2TimedDestroy>().Lifetime = 0.25f;

		GameObject.Destroy();
	}
}
