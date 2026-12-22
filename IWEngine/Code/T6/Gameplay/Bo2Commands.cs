using IWEngine.T6.Gameplay.Entities;
using IWEngine.T6.Gameplay.Npcs;
using IWEngine.T6.Gameplay.UI;
using IWEngine.T6.Gameplay.Weapons;

namespace IWEngine.T6.Gameplay;

/// <summary>
/// Developer &amp; player console commands for Call of Duty: Black Ops II (<c>bo2</c>).
/// </summary>
public static class Bo2Commands
{
	[ConCmd( "bo2_give", Help = "Equip a Black Ops II weapon (e.g. bo2_give an94_mp, bo2_give ray_gun_zm 1)." )]
	public static void GiveWeapon( string weaponId = "an94_mp", bool packAPunched = false )
	{
		var def = Bo2WeaponCatalog.Find( weaponId );
		if ( def == null )
		{
			Log.Warning( $"[BO2] Unknown weapon '{weaponId}'. Available: {string.Join( ", ", Bo2WeaponCatalog.All.Select( w => w.Id ) )}" );
			return;
		}

		var scene = Game.ActiveScene;
		var player = scene?.GetAllComponents<PlayerController>().FirstOrDefault()?.GameObject;
		if ( !player.IsValid() )
		{
			Log.Warning( "[BO2] No PlayerController found in active scene." );
			return;
		}

		Bo2Weapon.GiveToPlayer( player, def, packAPunched );
		Log.Info( $"[BO2] Equipped {def.Title}{(packAPunched ? " (Pack-a-Punched)" : "")}." );
	}

	[ConCmd( "bo2_spawn_npc", Help = "Spawn a Black Ops II NPC in front of the camera (e.g. bo2_spawn_npc zm_walker)." )]
	public static void SpawnNpc( string npcId = "zm_walker" )
	{
		var def = Bo2NpcCatalog.Find( npcId );
		if ( def == null )
		{
			Log.Warning( $"[BO2] Unknown NPC '{npcId}'. Available: {string.Join( ", ", Bo2NpcCatalog.All.Select( n => n.Id ) )}" );
			return;
		}

		var (pos, rot) = GetSpawnPose();
		Bo2Npc.Spawn( Game.ActiveScene, def, pos, rot );
		Log.Info( $"[BO2] Spawned NPC {def.Title} at {pos}." );
	}

	[ConCmd( "bo2_spawn_entity", Help = "Spawn a Black Ops II interactive entity (e.g. mystery_box, pack_a_punch, perk_juggernog)." )]
	public static void SpawnEntity( string entityId = "mystery_box" )
	{
		var def = Bo2EntityCatalog.Find( entityId );
		if ( def == null )
		{
			Log.Warning( $"[BO2] Unknown entity '{entityId}'. Available: {string.Join( ", ", Bo2EntityCatalog.All.Select( e => e.Id ) )}" );
			return;
		}

		var (pos, rot) = GetSpawnPose();
		Bo2EntityCatalog.Spawn( Game.ActiveScene, def, pos, rot );
		Log.Info( $"[BO2] Spawned entity {def.Title} at {pos}." );
	}

	[ConCmd( "bo2_hands", Help = "Toggle first-person weapon hands (1 = Sandbox Hands retargeted, 0 = BO2 SEAL arms)." )]
	public static void SetHandsMode( int useSandboxHands = 1 )
	{
		Bo2ViewModel.UseSandboxHands = useSandboxHands != 0;
		Log.Info( $"[BO2] 1st-Person Weapon Hands: {(Bo2ViewModel.UseSandboxHands ? "Sandbox Human Arms (Retargeted)" : "BO2 SEAL Team 6 Arms")}" );
	}

	[ConCmd( "bo2_map", Help = "Load a Black Ops II map (e.g. bo2_map mp_nuketown_2020, bo2_map zm_transit)." )]
	public static void LoadMap( string zoneName = "mp_nuketown_2020" )
	{
		var mount = BlackOps2Mount.Active;
		if ( mount == null || !mount.IsMounted )
		{
			Log.Warning( "[BO2] Black Ops II mount is not active." );
			return;
		}

		var entry = mount.DiscoveredMaps.FirstOrDefault( m => m.ZoneName.Equals( zoneName, StringComparison.OrdinalIgnoreCase ) );
		if ( string.IsNullOrEmpty( entry.ScenePath ) )
		{
			Log.Warning( $"[BO2] Unknown map '{zoneName}'. Discovered: {string.Join( ", ", mount.DiscoveredMaps.Select( m => m.ZoneName ) )}" );
			return;
		}

		Log.Info( $"[BO2] Loading map '{entry.DisplayName}' (mount://bo2/{entry.ScenePath})..." );
		Game.ActiveScene?.Load( $"mount://bo2/{entry.ScenePath}" );
	}

	[ConCmd( "bo2_menu", Help = "Open the Black Ops II Q-menu tab." )]
	public static void OpenMenu( string section = null )
	{
		Bo2SpawnMenuInjector.OpenBo2Tab( section );
	}

	static (Vector3 Pos, Rotation Rot) GetSpawnPose()
	{
		var scene = Game.ActiveScene;
		var cam = scene?.Camera;
		if ( !cam.IsValid() ) return (Vector3.Zero, Rotation.Identity);

		var tr = scene.Trace.Ray( cam.WorldPosition, cam.WorldPosition + cam.WorldRotation.Forward * 600f )
			.WithoutTags( "player", "playercontroller" )
			.Run();

		Vector3 pos = tr.Hit ? tr.HitPosition + tr.Normal * 4f : cam.WorldPosition + cam.WorldRotation.Forward * 160f;
		var rot = Rotation.FromYaw( cam.WorldRotation.Yaw() + 180f );
		return (pos, rot);
	}
}
