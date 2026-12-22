namespace Frostbite.MirrorsEdgeCatalyst;

public sealed class Mount : GameMount
{
	public override string Ident => "mec";
	public override string Title => "Mirror's Edge Catalyst";
	public override long? SteamAppId => 1233570;

	internal override bool IsCharacterModel( string name ) =>
		name.StartsWith( "characters/", StringComparison.OrdinalIgnoreCase );

	internal override Material CreateMaterial( string path, ResolvedMaterialData data ) =>
		MecMaterial.Create( this, path, data );

	internal override void OnMountExtras( MountContext context, HashSet<string> usedPaths )
	{
		static bool MainCityFilter( string n ) =>
			!n.Contains( "/vista", StringComparison.OrdinalIgnoreCase ) &&
			!n.Contains( "baubledestruction", StringComparison.OrdinalIgnoreCase ) &&
			!n.Contains( "postraid", StringComparison.OrdinalIgnoreCase ) &&
			!n.Contains( "cityalert", StringComparison.OrdinalIgnoreCase );

		const string MecClouds = "levels/sp/sp_maincity/lighting/textures/clouds/sky_02_cloudlayer_d";

		// Derived from MEC native VisualEnvironments (ve_tod_1200, ve_tod_sunrotation, ve_tod_1700, ve_skycity, ve_benefactor)
		var cityOfGlassDay = new MapLightingProfile(
			SunAngles: new Angles( 52, 134, 0 ),
			SunColor: new Color( 1.00f, 0.97f, 0.91f ) * 1.95f,
			SkyBounceColor: new Color( 0.28f, 0.48f, 0.82f ) * 0.78f,
			AmbientColor: new Color( 0.12f, 0.16f, 0.24f ),
			ZenithColor: new Color( 0.07f, 0.30f, 0.78f ),
			HorizonColor: new Color( 0.60f, 0.82f, 0.98f ),
			GroundColor: new Color( 0.36f, 0.52f, 0.70f ),
			CloudColor: new Color( 1.00f, 0.99f, 0.98f ),
			CloudOpacity: 0.48f,
			SkyExposure: 1.15f,
			CloudTexture: MecClouds,
			FogColor: new Color( 0.66f, 0.83f, 0.97f ),
			FogStartDistance: 8500f,
			FogEndDistance: 95000f,
			FogHeight: 16000f,
			FogFalloff: 1.55f,
			MaxLocalLights: 80 );

		var anansiAfternoon = new MapLightingProfile(
			SunAngles: new Angles( 36, 148, 0 ),
			SunColor: new Color( 1.00f, 0.92f, 0.80f ) * 2.05f,
			SkyBounceColor: new Color( 0.26f, 0.42f, 0.74f ) * 0.74f,
			AmbientColor: new Color( 0.13f, 0.16f, 0.23f ),
			ZenithColor: new Color( 0.08f, 0.26f, 0.68f ),
			HorizonColor: new Color( 0.72f, 0.82f, 0.94f ),
			GroundColor: new Color( 0.36f, 0.48f, 0.64f ),
			CloudColor: new Color( 1.00f, 0.95f, 0.88f ),
			CloudOpacity: 0.50f,
			SkyExposure: 1.12f,
			CloudTexture: MecClouds,
			FogColor: new Color( 0.74f, 0.84f, 0.94f ),
			FogStartDistance: 9500f,
			FogEndDistance: 100000f,
			FogHeight: 38000f,
			FogFalloff: 1.5f,
			MaxLocalLights: 96 );

		var shardSunset = new MapLightingProfile(
			SunAngles: new Angles( 24, 220, 0 ),
			SunColor: new Color( 1.00f, 0.74f, 0.48f ) * 2.25f,
			SkyBounceColor: new Color( 0.28f, 0.38f, 0.68f ) * 0.76f,
			AmbientColor: new Color( 0.14f, 0.14f, 0.22f ),
			ZenithColor: new Color( 0.08f, 0.16f, 0.44f ),
			HorizonColor: new Color( 0.98f, 0.62f, 0.38f ),
			GroundColor: new Color( 0.30f, 0.34f, 0.50f ),
			CloudColor: new Color( 1.00f, 0.80f, 0.58f ),
			CloudOpacity: 0.55f,
			SkyExposure: 1.08f,
			CloudTexture: "levels/sp/sp_maincity/lighting/textures/clouds/sky_03_cloudlayer_d",
			FogColor: new Color( 0.88f, 0.64f, 0.50f ),
			FogStartDistance: 12000f,
			FogEndDistance: 120000f,
			FogHeight: 74000f,
			FogFalloff: 1.4f,
			MaxLocalLights: 80 );

		var zephyrInterior = new MapLightingProfile(
			SunAngles: new Angles( 54, 132, 0 ),
			SunColor: new Color( 0.98f, 0.96f, 0.92f ) * 1.45f,
			SkyBounceColor: new Color( 0.36f, 0.52f, 0.76f ) * 0.72f,
			AmbientColor: new Color( 0.22f, 0.25f, 0.30f ),
			ZenithColor: new Color( 0.08f, 0.30f, 0.76f ),
			HorizonColor: new Color( 0.60f, 0.82f, 0.98f ),
			GroundColor: new Color( 0.36f, 0.50f, 0.68f ),
			CloudColor: new Color( 1.00f, 0.99f, 0.98f ),
			CloudOpacity: 0.40f,
			SkyExposure: 1.15f,
			CloudTexture: MecClouds,
			FogColor: new Color( 0.66f, 0.82f, 0.96f ),
			FogStartDistance: 12000f,
			FogEndDistance: 95000f,
			FogHeight: 16000f,
			FogFalloff: 1.6f,
			MaxLocalLights: 128 );

		// Iconic City of Glass districts, missions & full open world inside sp_maincity
		RegisterMap( context, usedPaths, "anchor", "levels/sp/sp_maincity", "Anchor District",
			MainCityFilter,
			defaultSpawn: new Vector3( -21200, -14600, 3800 ),
			spatialBounds: BBox.FromPositionAndSize( new Vector3( -21500, -14800, 3400 ), new Vector3( 22000, 22000, 18000 ) ),
			lighting: cityOfGlassDay );

		RegisterMap( context, usedPaths, "downtown", "levels/sp/sp_maincity", "Downtown & Zephyr Transit Hub",
			MainCityFilter,
			defaultSpawn: new Vector3( -11550, 560, 3200 ),
			spatialBounds: BBox.FromPositionAndSize( new Vector3( -11550, 560, 3000 ), new Vector3( 24000, 24000, 18000 ) ),
			lighting: cityOfGlassDay );

		RegisterMap( context, usedPaths, "benefactor", "levels/sp/sp_maincity", "Anansi Tower (Benefactor)",
			MainCityFilter,
			defaultSpawn: new Vector3( -9500, -24314, 23200 ),
			spatialBounds: BBox.FromPositionAndSize( new Vector3( -9500, -24314, 16000 ), new Vector3( 24000, 24000, 32000 ) ),
			lighting: anansiAfternoon );

		RegisterMap( context, usedPaths, "theshard", "levels/sp/sp_maincity", "The Shard",
			MainCityFilter,
			defaultSpawn: new Vector3( 116000, -34520, 63900 ),
			spatialBounds: BBox.FromPositionAndSize( new Vector3( 116000, -34520, 42000 ), new Vector3( 44000, 44000, 88000 ) ),
			lighting: shardSunset );

		RegisterMap( context, usedPaths, "trainstation", "levels/sp/sp_maincity", "Zephyr Transit Hub (Interior)",
			n => n.Contains( "/trainstation", StringComparison.OrdinalIgnoreCase ),
			lighting: zephyrInterior );

		RegisterMap( context, usedPaths, "release", "levels/sp/sp_maincity", "Release & Rezoning",
			MainCityFilter,
			defaultSpawn: new Vector3( -26200, 684, 2400 ),
			spatialBounds: BBox.FromPositionAndSize( new Vector3( -26200, 684, 2400 ), new Vector3( 22000, 22000, 18000 ) ),
			lighting: cityOfGlassDay );

		RegisterMap( context, usedPaths, "city_of_glass", "levels/sp/sp_maincity", "City of Glass (Full Open World)",
			MainCityFilter,
			defaultSpawn: new Vector3( -21200, -14600, 3800 ),
			lighting: cityOfGlassDay );
	}

	static void RegisterMap( MountContext context, HashSet<string> usedPaths, string ident, string levelPrefix, string title,
		Func<string, bool> filter = null, Vector3? defaultSpawn = null, BBox? spatialBounds = null, MapLightingProfile lighting = null )
	{
		var path = MakeUniquePath( usedPaths, "maps", ident );
		context.Add( ResourceType.Scene, path, new MapLoader( levelPrefix, title, filter, defaultSpawn, spatialBounds, lighting ) );
	}
}
