namespace IWEngine.T6.Gameplay.Weapons;

public enum Bo2WeaponCategory
{
	AssaultRifle,
	Smg,
	Lmg,
	Shotgun,
	Sniper,
	Pistol,
	Launcher,
	WonderAndSpecial,
	Melee,
}

public sealed record Bo2WeaponDef(
	string Id,
	string Title,
	string PackAPunchTitle,
	Bo2WeaponCategory Category,
	string ZoneName,
	string ViewModel,
	string WorldModel,
	string FireSound,
	string AnimStem,
	float Damage,
	float Rpm,
	int ClipSize,
	int ReserveAmmo,
	bool FullAuto,
	float ReloadTime,
	float AdsFov,
	float RecoilPitch,
	float RecoilYaw,
	int Pellets = 1,
	float Spread = 0.016f,
	bool IsExplosive = false,
	bool IsRayGun = false,
	bool IsMelee = false,
	Vector3 AdsOffset = default )
{
	public string WorldModelMountPath => string.IsNullOrEmpty( WorldModel )
		? $"mount://bo2/models/weapons/{ViewModel}.vmdl"
		: $"mount://bo2/models/weapons/{WorldModel}.vmdl";

	public string ViewModelMountPath => $"mount://bo2/models/weapons/{ViewModel}.vmdl";
	public float CycleTime => Rpm > 1f ? 60f / Rpm : 0.45f;
}

/// <summary>
/// Curated catalog of iconic Call of Duty: Black Ops II Multiplayer &amp; Zombies weapons
/// verified directly against live <c>common_mp.ff</c> and <c>zm_transit.ff</c> asset tables.
/// </summary>
public static class Bo2WeaponCatalog
{
	public static readonly Bo2WeaponDef[] All =
	[
		// ── Assault Rifles ──────────────────────────────────────────
		new( "an94_mp", "AN-94", "Actuated Neutralizer 94000", Bo2WeaponCategory.AssaultRifle, "common_mp",
			"t6_wpn_ar_an94_view", "t6_wpn_ar_an94_world", "wpn_an94_fire_plr", "an94",
			Damage: 40, Rpm: 625, ClipSize: 30, ReserveAmmo: 180, FullAuto: true, ReloadTime: 2.2f, AdsFov: 52f, RecoilPitch: 0.72f, RecoilYaw: 0.28f ),
		new( "hk416_mp", "M27", "M27 Tactical", Bo2WeaponCategory.AssaultRifle, "common_mp",
			"t6_wpn_ar_hk416_view", "t6_wpn_ar_hk416_world", "wpn_hk416_fire_plr", "hk416",
			Damage: 33, Rpm: 750, ClipSize: 30, ReserveAmmo: 180, FullAuto: true, ReloadTime: 2.0f, AdsFov: 52f, RecoilPitch: 0.48f, RecoilYaw: 0.18f ),
		new( "scar_mp", "SCAR-H", "Agarthan Reaper", Bo2WeaponCategory.AssaultRifle, "common_mp",
			"t6_wpn_ar_scarh_view", "t6_wpn_ar_scarh_world", "wpn_scar_fire_plr", "scar_h",
			Damage: 45, Rpm: 625, ClipSize: 30, ReserveAmmo: 180, FullAuto: true, ReloadTime: 2.3f, AdsFov: 52f, RecoilPitch: 0.92f, RecoilYaw: 0.36f ),
		new( "xm8_mp", "M8A1", "Micro Aerator", Bo2WeaponCategory.AssaultRifle, "common_mp",
			"t6_wpn_ar_xm8_view", "t6_wpn_ar_xm8_world", "wpn_xm8_lfe", "xm8",
			Damage: 35, Rpm: 900, ClipSize: 32, ReserveAmmo: 192, FullAuto: true, ReloadTime: 2.1f, AdsFov: 50f, RecoilPitch: 0.55f, RecoilYaw: 0.20f ),
		new( "type95_mp", "Type 25", "Strain 25", Bo2WeaponCategory.AssaultRifle, "common_mp",
			"t6_wpn_ar_type95_view", "t6_wpn_ar_type95_world", "wpn_type95_fire_plr", "type95_ar",
			Damage: 33, Rpm: 937, ClipSize: 30, ReserveAmmo: 180, FullAuto: true, ReloadTime: 2.15f, AdsFov: 52f, RecoilPitch: 0.62f, RecoilYaw: 0.30f ),
		new( "sa58_mp", "FAL OSW", "WN", Bo2WeaponCategory.AssaultRifle, "common_mp",
			"t6_wpn_ar_sa58_view", "t6_wpn_ar_sa58_world", "wpn_sa58_fire_plr", "sa58",
			Damage: 55, Rpm: 480, ClipSize: 25, ReserveAmmo: 150, FullAuto: false, ReloadTime: 2.2f, AdsFov: 48f, RecoilPitch: 1.05f, RecoilYaw: 0.25f ),
		new( "sig556_mp", "SWAT-556", "SWAT-556 Mk II", Bo2WeaponCategory.AssaultRifle, "common_mp",
			"t6_wpn_ar_sig556_view", "t6_wpn_ar_sig556_world", "wpn_sig556_LFE", "sig556",
			Damage: 40, Rpm: 680, ClipSize: 30, ReserveAmmo: 180, FullAuto: true, ReloadTime: 2.2f, AdsFov: 52f, RecoilPitch: 0.60f, RecoilYaw: 0.22f ),
		new( "tar21_mp", "MTAR", "Malevolent Taxonomic Anodized Redeemer", Bo2WeaponCategory.AssaultRifle, "common_mp",
			"t6_wpn_ar_x95l_view", "t6_wpn_ar_x95l_world", "wpn_tar21_fire_plr", "tar21",
			Damage: 40, Rpm: 750, ClipSize: 30, ReserveAmmo: 180, FullAuto: true, ReloadTime: 2.2f, AdsFov: 52f, RecoilPitch: 0.70f, RecoilYaw: 0.28f ),
		new( "galil_zm", "Galil", "Lamentation", Bo2WeaponCategory.AssaultRifle, "zm_transit",
			"t6_wpn_ar_galil_view", "t6_wpn_ar_galil_world", "wpn_galil_fire_plr", "galil_t6",
			Damage: 42, Rpm: 750, ClipSize: 35, ReserveAmmo: 245, FullAuto: true, ReloadTime: 2.4f, AdsFov: 52f, RecoilPitch: 0.68f, RecoilYaw: 0.26f ),
		new( "m16_zm", "M16A1", "Skullcrusher", Bo2WeaponCategory.AssaultRifle, "zm_transit",
			"t6_wpn_ar_m16a2_view", "t6_wpn_ar_m16a2_world", "wpn_m16_fire_plr", "m16a2",
			Damage: 38, Rpm: 750, ClipSize: 30, ReserveAmmo: 180, FullAuto: true, ReloadTime: 2.1f, AdsFov: 50f, RecoilPitch: 0.58f, RecoilYaw: 0.20f ),

		// ── SMGs ────────────────────────────────────────────────────
		new( "insas_mp", "MSMC", "MSMC Spec-Ops", Bo2WeaponCategory.Smg, "common_mp",
			"t6_wpn_smg_msmc_view", "t6_wpn_smg_msmc_world", "wpn_insas_fire_plr", "msmc",
			Damage: 40, Rpm: 750, ClipSize: 30, ReserveAmmo: 180, FullAuto: true, ReloadTime: 1.85f, AdsFov: 56f, RecoilPitch: 0.72f, RecoilYaw: 0.34f ),
		new( "pdw57_mp", "PDW-57", "Predictive Death Wish 57000", Bo2WeaponCategory.Smg, "common_mp",
			"t6_wpn_smg_pdw57_view", "t6_wpn_smg_pdw57_world", "wpn_pdw57_fire_plr", "pdw57",
			Damage: 35, Rpm: 750, ClipSize: 50, ReserveAmmo: 200, FullAuto: true, ReloadTime: 2.0f, AdsFov: 56f, RecoilPitch: 0.58f, RecoilYaw: 0.28f ),
		new( "mp7_mp", "MP7", "MP7-SD", Bo2WeaponCategory.Smg, "common_mp",
			"t6_wpn_smg_mp7_view", "t6_wpn_smg_mp7_world", "wpn_mp7_fire_plr", "mp7",
			Damage: 33, Rpm: 937, ClipSize: 40, ReserveAmmo: 200, FullAuto: true, ReloadTime: 1.9f, AdsFov: 56f, RecoilPitch: 0.52f, RecoilYaw: 0.25f ),
		new( "vector_mp", "Vector K10", "Vector K10 Kriss", Bo2WeaponCategory.Smg, "common_mp",
			"t6_wpn_smg_vector_view", "t6_wpn_smg_vector_world", "wpn_vector_fire_plr", "vector",
			Damage: 33, Rpm: 937, ClipSize: 36, ReserveAmmo: 180, FullAuto: true, ReloadTime: 1.85f, AdsFov: 56f, RecoilPitch: 0.45f, RecoilYaw: 0.22f ),
		new( "evoskorpion_mp", "Skorpion EVO", "EVO-X", Bo2WeaponCategory.Smg, "common_mp",
			"t6_wpn_smg_scorpion_view", "t6_wpn_smg_scorpion_world", "wpn_evoskorpion_fire_plr", "scorpion",
			Damage: 30, Rpm: 1200, ClipSize: 32, ReserveAmmo: 192, FullAuto: true, ReloadTime: 1.9f, AdsFov: 56f, RecoilPitch: 0.68f, RecoilYaw: 0.40f ),
		new( "qcw05_mp", "Chicom CQB", "Chicom Cataclysmic Quadruple Burst", Bo2WeaponCategory.Smg, "common_mp",
			"t6_wpn_smg_chicom_view", "t6_wpn_smg_chicom_world", "wpn_qcw05_fire_plr", "qcw05",
			Damage: 33, Rpm: 1000, ClipSize: 36, ReserveAmmo: 180, FullAuto: true, ReloadTime: 1.85f, AdsFov: 56f, RecoilPitch: 0.50f, RecoilYaw: 0.24f ),
		new( "ak74u_zm", "AK-74u", "AK74fu2", Bo2WeaponCategory.Smg, "zm_transit",
			"t6_wpn_smg_ak74u_view", "t6_wpn_smg_ak74u_world", "wpn_ak74u_fire_plr", "ak74u_t6",
			Damage: 38, Rpm: 750, ClipSize: 20, ReserveAmmo: 160, FullAuto: true, ReloadTime: 2.0f, AdsFov: 55f, RecoilPitch: 0.70f, RecoilYaw: 0.30f ),
		new( "mp5k_zm", "MP5", "MP115 Kollider", Bo2WeaponCategory.Smg, "zm_transit",
			"t6_wpn_smg_mp5_view", "t6_wpn_smg_mp5_world", "wpn_mp5k_fire_plr", "mp5",
			Damage: 35, Rpm: 750, ClipSize: 30, ReserveAmmo: 180, FullAuto: true, ReloadTime: 2.0f, AdsFov: 56f, RecoilPitch: 0.56f, RecoilYaw: 0.26f ),

		// ── LMGs ────────────────────────────────────────────────────
		new( "lsat_mp", "LSAT", "FSIRT", Bo2WeaponCategory.Lmg, "common_mp",
			"t6_wpn_lmg_lsat_view", "t6_wpn_lmg_lsat_world", "wpn_lsat_fire_plr", "lsat",
			Damage: 40, Rpm: 750, ClipSize: 100, ReserveAmmo: 300, FullAuto: true, ReloadTime: 3.4f, AdsFov: 50f, RecoilPitch: 0.78f, RecoilYaw: 0.35f ),
		new( "hamr_mp", "HAMR", "SLDG HAMR", Bo2WeaponCategory.Lmg, "common_mp",
			"t6_wpn_lmg_hamr_view", "t6_wpn_lmg_hamr_world", "wpn_hamr_fire_plr", "hamr",
			Damage: 42, Rpm: 625, ClipSize: 75, ReserveAmmo: 225, FullAuto: true, ReloadTime: 2.9f, AdsFov: 50f, RecoilPitch: 0.75f, RecoilYaw: 0.32f ),
		new( "mk48_mp", "Mk 48", "Mako 48", Bo2WeaponCategory.Lmg, "common_mp",
			"t6_wpn_lmg_mk48_view", "t6_wpn_lmg_mk48_world", "wpn_mk48_fire_plr", "mk48",
			Damage: 48, Rpm: 625, ClipSize: 100, ReserveAmmo: 300, FullAuto: true, ReloadTime: 3.6f, AdsFov: 50f, RecoilPitch: 0.85f, RecoilYaw: 0.32f ),
		new( "rpd_zm", "RPD", "Relativistic Punishment Device", Bo2WeaponCategory.Lmg, "zm_transit",
			"t6_wpn_lmg_rpd_view", "t6_wpn_lmg_rpd_world", "wpn_rpd_fire_plr", "rpd",
			Damage: 44, Rpm: 750, ClipSize: 100, ReserveAmmo: 300, FullAuto: true, ReloadTime: 3.5f, AdsFov: 50f, RecoilPitch: 0.80f, RecoilYaw: 0.34f ),

		// ── Shotguns ────────────────────────────────────────────────
		new( "870mcs_mp", "Remington 870 MCS", "Refitted-870 Mechanical Cranium Sequencer", Bo2WeaponCategory.Shotgun, "common_mp",
			"t6_wpn_shotty_870mcs_view", "t6_wpn_shotty_870mcs_world", "wpn_870mcs_fire_plr", "870mcs",
			Damage: 24, Rpm: 95, ClipSize: 8, ReserveAmmo: 48, FullAuto: false, ReloadTime: 2.4f, AdsFov: 58f, RecoilPitch: 2.8f, RecoilYaw: 0.8f, Pellets: 8, Spread: 0.065f ),
		new( "ksg_mp", "KSG", "Mist Maker", Bo2WeaponCategory.Shotgun, "common_mp",
			"t6_wpn_shotty_ksg_view", "t6_wpn_shotty_ksg_world", "wpn_ksg_fire_plr", "ksg",
			Damage: 120, Rpm: 110, ClipSize: 14, ReserveAmmo: 56, FullAuto: false, ReloadTime: 2.5f, AdsFov: 54f, RecoilPitch: 2.4f, RecoilYaw: 0.5f, Pellets: 1, Spread: 0.012f ),
		new( "saiga12_mp", "S12", "Synthetic Dozen", Bo2WeaponCategory.Shotgun, "common_mp",
			"t6_wpn_shotty_saiga_view", "t6_wpn_shotty_saiga_world", "wpn_saiga12_fire_plr", "saiga12",
			Damage: 18, Rpm: 360, ClipSize: 10, ReserveAmmo: 60, FullAuto: false, ReloadTime: 2.2f, AdsFov: 58f, RecoilPitch: 2.0f, RecoilYaw: 0.7f, Pellets: 8, Spread: 0.075f ),
		new( "srm1216_mp", "M1216", "Mesmerizer", Bo2WeaponCategory.Shotgun, "common_mp",
			"t6_wpn_shotty_srm1216_view", "t6_wpn_shotty_srm1216_world", "wpn_srm1216_fire_plr", "srm1216",
			Damage: 16, Rpm: 420, ClipSize: 16, ReserveAmmo: 64, FullAuto: true, ReloadTime: 2.6f, AdsFov: 58f, RecoilPitch: 1.8f, RecoilYaw: 0.65f, Pellets: 8, Spread: 0.08f ),
		new( "rottweil72_zm", "Olympia", "Hades", Bo2WeaponCategory.Shotgun, "zm_transit",
			"t6_wpn_shotty_olympia_view", "t6_wpn_shotty_olympia_world", "wpn_rottweil72_fire_plr", "olympia",
			Damage: 28, Rpm: 210, ClipSize: 2, ReserveAmmo: 38, FullAuto: false, ReloadTime: 2.1f, AdsFov: 58f, RecoilPitch: 3.1f, RecoilYaw: 0.9f, Pellets: 8, Spread: 0.06f ),

		// ── Snipers ─────────────────────────────────────────────────
		new( "dsr50_mp", "DSR 50", "Dead Specimen Reactor 5000", Bo2WeaponCategory.Sniper, "common_mp",
			"t6_wpn_sniper_dsr50_view", "t6_wpn_sniper_dsr50_world", "wpn_dsr50_fire_plr", "dsr50",
			Damage: 115, Rpm: 55, ClipSize: 5, ReserveAmmo: 35, FullAuto: false, ReloadTime: 2.8f, AdsFov: 20f, RecoilPitch: 3.5f, RecoilYaw: 0.6f, Spread: 0.004f ),
		new( "ballista_mp", "Ballista", "Infused Arbalest", Bo2WeaponCategory.Sniper, "common_mp",
			"t6_wpn_sniper_ballista_view", "t6_wpn_sniper_ballista_world", "wpn_ballista_fire_plr", "ballista",
			Damage: 100, Rpm: 68, ClipSize: 7, ReserveAmmo: 42, FullAuto: false, ReloadTime: 2.5f, AdsFov: 22f, RecoilPitch: 2.9f, RecoilYaw: 0.5f, Spread: 0.004f ),
		new( "svu_mp", "SVU-AS", "Shadowy Veil Utilizer", Bo2WeaponCategory.Sniper, "common_mp",
			"t6_wpn_sniper_svu_view", "t6_wpn_sniper_svu_world", "wpn_svu_fire_plr", "svu_as",
			Damage: 72, Rpm: 300, ClipSize: 12, ReserveAmmo: 60, FullAuto: false, ReloadTime: 2.4f, AdsFov: 26f, RecoilPitch: 1.2f, RecoilYaw: 0.3f, Spread: 0.005f ),
		new( "as50_mp", "XPR-50", "XPR-50 Anti-Materiel", Bo2WeaponCategory.Sniper, "common_mp",
			"t6_wpn_sniper_xpr50_view", "t6_wpn_sniper_xpr50_world", "wpn_as50_fire_plr", "as50",
			Damage: 105, Rpm: 200, ClipSize: 8, ReserveAmmo: 40, FullAuto: false, ReloadTime: 2.9f, AdsFov: 22f, RecoilPitch: 2.8f, RecoilYaw: 0.55f, Spread: 0.005f ),
		new( "barretm82_zm", "Barrett M82A1", "Macro Annihilator", Bo2WeaponCategory.Sniper, "zm_transit",
			"t6_wpn_sniper_m82_view", "t6_wpn_sniper_m82_world", "wpn_barrettm82_fire_plr", "m82",
			Damage: 130, Rpm: 220, ClipSize: 5, ReserveAmmo: 40, FullAuto: false, ReloadTime: 3.1f, AdsFov: 20f, RecoilPitch: 3.8f, RecoilYaw: 0.7f, Spread: 0.005f ),

		// ── Pistols ─────────────────────────────────────────────────
		new( "beretta93r_mp", "B23R", "B34R", Bo2WeaponCategory.Pistol, "common_mp",
			"t6_wpn_pistol_b2023r_view", "t6_wpn_pistol_b2023r_world", "wpn_beretta93r_LFE", "b23r",
			Damage: 38, Rpm: 800, ClipSize: 15, ReserveAmmo: 90, FullAuto: true, ReloadTime: 1.65f, AdsFov: 60f, RecoilPitch: 0.85f, RecoilYaw: 0.30f ),
		new( "fiveseven_mp", "Five-seveN", "Ultra", Bo2WeaponCategory.Pistol, "common_mp",
			"t6_wpn_pistol_fiveseven_view", "t6_wpn_pistol_fiveseven_world", "wpn_fiveseven_fire_plr", "fiveseven",
			Damage: 42, Rpm: 520, ClipSize: 20, ReserveAmmo: 120, FullAuto: false, ReloadTime: 1.6f, AdsFov: 60f, RecoilPitch: 0.75f, RecoilYaw: 0.22f ),
		new( "fnp45_mp", "TAC-45", "TAC-45 Operator", Bo2WeaponCategory.Pistol, "common_mp",
			"t6_wpn_pistol_fnp45_view", "t6_wpn_pistol_fnp45_world", "wpn_fnp45_fire_plr", "fnp45",
			Damage: 52, Rpm: 480, ClipSize: 10, ReserveAmmo: 80, FullAuto: false, ReloadTime: 1.65f, AdsFov: 60f, RecoilPitch: 0.95f, RecoilYaw: 0.28f ),
		new( "kard_mp", "KAP-40", "Karmic Atom Perforator-4000", Bo2WeaponCategory.Pistol, "common_mp",
			"t6_wpn_pistol_kard_view", "t6_wpn_pistol_kard_world", "wpn_kard_fire_plr", "kard",
			Damage: 34, Rpm: 937, ClipSize: 15, ReserveAmmo: 90, FullAuto: true, ReloadTime: 1.7f, AdsFov: 60f, RecoilPitch: 0.80f, RecoilYaw: 0.38f ),
		new( "judge_mp", "Executioner", "Voice of Justice", Bo2WeaponCategory.Pistol, "common_mp",
			"t6_wpn_pistol_judge_view", "t6_wpn_pistol_judge_world", "wpn_judge_fire_plr", "judge",
			Damage: 22, Rpm: 360, ClipSize: 5, ReserveAmmo: 45, FullAuto: false, ReloadTime: 2.3f, AdsFov: 60f, RecoilPitch: 2.2f, RecoilYaw: 0.75f, Pellets: 6, Spread: 0.075f ),
		new( "m1911_zm", "M1911", "Mustang & Sally", Bo2WeaponCategory.Pistol, "zm_transit",
			"t6_wpn_pistol_m1911_view", "t6_wpn_pistol_m1911_world", "wpn_1911_fire_plr", "m1911",
			Damage: 36, Rpm: 500, ClipSize: 8, ReserveAmmo: 80, FullAuto: false, ReloadTime: 1.6f, AdsFov: 60f, RecoilPitch: 0.85f, RecoilYaw: 0.24f ),
		new( "python_zm", "Python", "Cobra", Bo2WeaponCategory.Pistol, "zm_transit",
			"t6_wpn_pistol_python_view", "t6_wpn_pistol_python_world", "wpn_python_fire_plr", "python_sw",
			Damage: 95, Rpm: 240, ClipSize: 6, ReserveAmmo: 60, FullAuto: false, ReloadTime: 2.4f, AdsFov: 56f, RecoilPitch: 2.5f, RecoilYaw: 0.45f ),

		// ── Launchers ───────────────────────────────────────────────
		new( "usrpg_zm", "RPG", "Rocket Propelled Grievance", Bo2WeaponCategory.Launcher, "zm_transit",
			"t6_wpn_launch_usrpg_view", "t6_wpn_launch_usrpg_world", "wpn_rpg_fire_plr", "usrpg",
			Damage: 260, Rpm: 90, ClipSize: 1, ReserveAmmo: 12, FullAuto: false, ReloadTime: 2.8f, AdsFov: 54f, RecoilPitch: 4.5f, RecoilYaw: 0.8f, IsExplosive: true ),
		new( "smaw_mp", "SMAW", "SMAW Heavy", Bo2WeaponCategory.Launcher, "common_mp",
			"t6_wpn_launch_smaw_view", "t6_wpn_launch_smaw_world", "wpn_rpg_fire_plr", "smaw",
			Damage: 280, Rpm: 80, ClipSize: 1, ReserveAmmo: 10, FullAuto: false, ReloadTime: 3.0f, AdsFov: 48f, RecoilPitch: 4.8f, RecoilYaw: 0.8f, IsExplosive: true ),
		new( "m32_mp", "War Machine", "Dystopic Demolisher", Bo2WeaponCategory.Launcher, "common_mp",
			"t6_wpn_launch_m32_view", "t6_wpn_launch_m32_world", "wpn_m32_fire_plr", "m32",
			Damage: 185, Rpm: 200, ClipSize: 6, ReserveAmmo: 24, FullAuto: false, ReloadTime: 3.2f, AdsFov: 54f, RecoilPitch: 2.4f, RecoilYaw: 0.5f, IsExplosive: true ),

		// ── Wonder Weapons & Special ────────────────────────────────
		new( "ray_gun_zm", "Ray Gun", "Porter's X2 Ray Gun", Bo2WeaponCategory.WonderAndSpecial, "zm_transit",
			"t6_wpn_zmb_raygun_view", "weapon_usa_ray_gun", "wpn_rgun_fire_plr", "raygun",
			Damage: 220, Rpm: 181, ClipSize: 20, ReserveAmmo: 160, FullAuto: true, ReloadTime: 2.3f, AdsFov: 58f, RecoilPitch: 1.6f, RecoilYaw: 0.35f, IsRayGun: true ),
		new( "minigun_mp", "Death Machine", "Meat Grinder", Bo2WeaponCategory.WonderAndSpecial, "common_mp",
			"t6_wpn_minigun_view", "t6_wpn_minigun_world", "wpn_lsat_fire_plr", "minigun_t6",
			Damage: 35, Rpm: 1400, ClipSize: 200, ReserveAmmo: 600, FullAuto: true, ReloadTime: 3.6f, AdsFov: 62f, RecoilPitch: 0.55f, RecoilYaw: 0.45f, Spread: 0.035f ),
		new( "crossbow_mp", "Crossbow", "Awful Lawton", Bo2WeaponCategory.WonderAndSpecial, "common_mp",
			"t6_wpn_crossbow_view", "t6_wpn_crossbow_world", "wpn_crossbow_fire_plr", "crossbow_t6",
			Damage: 160, Rpm: 70, ClipSize: 1, ReserveAmmo: 16, FullAuto: false, ReloadTime: 1.9f, AdsFov: 52f, RecoilPitch: 1.5f, RecoilYaw: 0.25f, IsExplosive: true ),

		// ── Melee ───────────────────────────────────────────────────
		new( "knife_mp", "Combat Knife", "Combat Knife", Bo2WeaponCategory.Melee, "common_mp",
			"t6_wpn_knife_base_view", "t6_wpn_ballistic_knife_world", "wpn_bal_knife_fire_plr", "ballistic_knife_t6",
			Damage: 100, Rpm: 110, ClipSize: 0, ReserveAmmo: 0, FullAuto: false, ReloadTime: 0f, AdsFov: 70f, RecoilPitch: 0.5f, RecoilYaw: 0.2f, IsMelee: true ),
		new( "knife_ballistic_mp", "Ballistic Knife", "The Krauss Refibrillator", Bo2WeaponCategory.Melee, "common_mp",
			"t6_wpn_ballistic_knife_view", "t6_wpn_ballistic_knife_world", "wpn_bal_knife_fire_plr", "ballistic_knife_t6",
			Damage: 120, Rpm: 120, ClipSize: 1, ReserveAmmo: 10, FullAuto: false, ReloadTime: 1.5f, AdsFov: 68f, RecoilPitch: 0.8f, RecoilYaw: 0.2f, IsMelee: true ),
		new( "tazer_knuckles_zm", "Galvaknuckles", "Galvaknuckles", Bo2WeaponCategory.Melee, "zm_transit",
			"t6_wpn_taser_knuckles_view", "t6_wpn_taser_knuckles_world", "wpn_bal_knife_fire_plr", "taser_knuckles",
			Damage: 180, Rpm: 105, ClipSize: 0, ReserveAmmo: 0, FullAuto: false, ReloadTime: 0f, AdsFov: 70f, RecoilPitch: 1.0f, RecoilYaw: 0.3f, IsMelee: true ),
	];

	public static Bo2WeaponDef Find( string id ) =>
		All.FirstOrDefault( w => w.Id.Equals( id, StringComparison.OrdinalIgnoreCase ) );

	public static string CategoryTitle( Bo2WeaponCategory cat ) => cat switch
	{
		Bo2WeaponCategory.AssaultRifle => "Assault Rifles",
		Bo2WeaponCategory.Smg => "SMGs",
		Bo2WeaponCategory.Lmg => "LMGs",
		Bo2WeaponCategory.Shotgun => "Shotguns",
		Bo2WeaponCategory.Sniper => "Snipers",
		Bo2WeaponCategory.Pistol => "Pistols",
		Bo2WeaponCategory.Launcher => "Launchers",
		Bo2WeaponCategory.WonderAndSpecial => "Wonder & Special",
		Bo2WeaponCategory.Melee => "Melee",
		_ => "Weapons",
	};
}
