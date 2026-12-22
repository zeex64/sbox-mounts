namespace IWEngine.T6.Gameplay.Npcs;

public enum Bo2NpcTeam
{
	Zombie,
	Allied,
	Hostile,
}

public sealed record Bo2NpcDef(
	string Id,
	string Title,
	string Faction,
	Bo2NpcTeam Team,
	string ZoneName,
	string BodyModel,
	string HeadModel,
	string WeaponId,
	float MaxHealth,
	float MoveSpeed,
	float AttackDamage,
	float AttackRange,
	string IdleAnim,
	string MoveAnim )
{
	public string BodyModelMountPath => $"mount://bo2/models/npcs/{BodyModel}.vmdl";
}

/// <summary>
/// Verified catalog of Black Ops II Zombies and Multiplayer Faction Soldier NPCs.
/// </summary>
public static class Bo2NpcCatalog
{
	public static readonly Bo2NpcDef[] All =
	[
		// ── Zombies (TranZit) ───────────────────────────────────────
		new( "zm_walker", "TranZit Zombie", "Zombies", Bo2NpcTeam.Zombie, "so_zsurvival_zm_transit",
			"c_zom_zombie1_body01", "c_zom_zombie_head_a", null,
			MaxHealth: 150, MoveSpeed: 95f, AttackDamage: 22f, AttackRange: 64f,
			IdleAnim: "ai_zombie_idle_v1_delta", MoveAnim: "ai_zombie_walk_v1" ),
		new( "zm_runner", "TranZit Sprinter", "Zombies", Bo2NpcTeam.Zombie, "so_zsurvival_zm_transit",
			"c_zom_zombie1_body02", "c_zom_zombie_head_k", null,
			MaxHealth: 130, MoveSpeed: 190f, AttackDamage: 25f, AttackRange: 64f,
			IdleAnim: "ai_zombie_idle_v1_delta", MoveAnim: "ai_zombie_run_v2" ),
		new( "zm_hellhound", "Hellhound", "Zombies", Bo2NpcTeam.Zombie, "so_zsurvival_zm_transit",
			"zombie_wolf", null, null,
			MaxHealth: 110, MoveSpeed: 245f, AttackDamage: 28f, AttackRange: 60f,
			IdleAnim: "ai_zombie_idle_v1_delta", MoveAnim: "ai_zombie_run_v3" ),

		// ── Allied MP Factions ──────────────────────────────────────
		new( "seals_assault", "SEAL Team 6 Assault", "Allies", Bo2NpcTeam.Allied, "faction_seals_mp",
			"c_usa_mp_seal6_assault_fb", null, "an94_mp",
			MaxHealth: 180, MoveSpeed: 165f, AttackDamage: 14f, AttackRange: 1400f,
			IdleAnim: "pb_stand_alert", MoveAnim: "pb_combatrun_forward_loop" ),
		new( "seals_sniper", "SEAL Team 6 Sniper", "Allies", Bo2NpcTeam.Allied, "faction_seals_mp",
			"c_usa_mp_seal6_sniper_fb", null, "ballista_mp",
			MaxHealth: 160, MoveSpeed: 155f, AttackDamage: 45f, AttackRange: 2200f,
			IdleAnim: "pb_stand_ads", MoveAnim: "pb_combatrun_forward_loop" ),
		new( "fbi_assault", "FBI SWAT Assault", "Allies", Bo2NpcTeam.Allied, "faction_fbi_mp",
			"c_usa_mp_fbi_assault_fb", null, "hk416_mp",
			MaxHealth: 180, MoveSpeed: 165f, AttackDamage: 14f, AttackRange: 1400f,
			IdleAnim: "pb_stand_alert", MoveAnim: "pb_combatrun_forward_loop" ),
		new( "fbi_smg", "FBI SWAT Breacher", "Allies", Bo2NpcTeam.Allied, "faction_fbi_mp",
			"c_usa_mp_fbi_smg_fb", null, "insas_mp",
			MaxHealth: 170, MoveSpeed: 180f, AttackDamage: 12f, AttackRange: 1100f,
			IdleAnim: "pb_stand_alert", MoveAnim: "pb_combatrun_forward_loop" ),
		new( "isa_lmg", "ISA Heavy Gunner", "Allies", Bo2NpcTeam.Allied, "faction_isa_mp",
			"c_usa_mp_isa_lmg_fb", null, "lsat_mp",
			MaxHealth: 240, MoveSpeed: 140f, AttackDamage: 16f, AttackRange: 1500f,
			IdleAnim: "pb_stand_alert", MoveAnim: "pb_combatrun_forward_loop" ),

		// ── Hostile MP Factions ─────────────────────────────────────
		new( "pmc_assault", "Mercs Assault", "Hostiles", Bo2NpcTeam.Hostile, "faction_pmc_mp",
			"c_mul_mp_pmc_assault_fb", null, "scar_mp",
			MaxHealth: 160, MoveSpeed: 160f, AttackDamage: 12f, AttackRange: 1350f,
			IdleAnim: "pb_stand_alert", MoveAnim: "pb_combatrun_forward_loop" ),
		new( "pmc_shotgun", "Mercs Breacher", "Hostiles", Bo2NpcTeam.Hostile, "faction_pmc_mp",
			"c_mul_mp_pmc_shotgun_fb", null, "870mcs_mp",
			MaxHealth: 175, MoveSpeed: 175f, AttackDamage: 24f, AttackRange: 650f,
			IdleAnim: "pb_stand_alert", MoveAnim: "pb_combatrun_forward_loop" ),
		new( "pla_assault", "SDC Soldier", "Hostiles", Bo2NpcTeam.Hostile, "faction_pla_mp",
			"c_chn_mp_pla_assault_fb", null, "type95_mp",
			MaxHealth: 160, MoveSpeed: 160f, AttackDamage: 12f, AttackRange: 1350f,
			IdleAnim: "pb_stand_alert", MoveAnim: "pb_combatrun_forward_loop" ),
		new( "cordis_assault", "Cordis Die Fighter", "Hostiles", Bo2NpcTeam.Hostile, "faction_cd_mp",
			"c_mul_mp_cordis_assault_fb", null, "xm8_mp",
			MaxHealth: 160, MoveSpeed: 165f, AttackDamage: 13f, AttackRange: 1350f,
			IdleAnim: "pb_stand_alert", MoveAnim: "pb_combatrun_forward_loop" ),
		new( "cordis_lmg", "Cordis Die Heavy", "Hostiles", Bo2NpcTeam.Hostile, "faction_cd_mp",
			"c_mul_mp_cordis_lmg_fb", null, "hamr_mp",
			MaxHealth: 230, MoveSpeed: 140f, AttackDamage: 15f, AttackRange: 1450f,
			IdleAnim: "pb_stand_alert", MoveAnim: "pb_combatrun_forward_loop" ),
	];

	public static Bo2NpcDef Find( string id ) =>
		All.FirstOrDefault( n => n.Id.Equals( id, StringComparison.OrdinalIgnoreCase ) );
}
