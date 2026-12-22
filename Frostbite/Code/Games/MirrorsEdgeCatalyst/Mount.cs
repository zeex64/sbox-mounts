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

		// Iconic City of Glass districts, missions & full open world inside sp_maincity
		RegisterMap( context, usedPaths, "anchor", "levels/sp/sp_maincity", "Anchor District",
			MainCityFilter,
			defaultSpawn: new Vector3( -21200, -14600, 3800 ),
			spatialBounds: BBox.FromPositionAndSize( new Vector3( -21500, -14800, 3400 ), new Vector3( 22000, 22000, 18000 ) ) );

		RegisterMap( context, usedPaths, "downtown", "levels/sp/sp_maincity", "Downtown & Zephyr Transit Hub",
			MainCityFilter,
			defaultSpawn: new Vector3( -11550, 560, 3200 ),
			spatialBounds: BBox.FromPositionAndSize( new Vector3( -11550, 560, 3000 ), new Vector3( 24000, 24000, 18000 ) ) );

		RegisterMap( context, usedPaths, "benefactor", "levels/sp/sp_maincity", "Anansi Tower (Benefactor)",
			MainCityFilter,
			defaultSpawn: new Vector3( -9500, -24314, 23200 ),
			spatialBounds: BBox.FromPositionAndSize( new Vector3( -9500, -24314, 16000 ), new Vector3( 24000, 24000, 32000 ) ) );

		RegisterMap( context, usedPaths, "theshard", "levels/sp/sp_maincity", "The Shard",
			MainCityFilter,
			defaultSpawn: new Vector3( 116000, -34520, 63900 ),
			spatialBounds: BBox.FromPositionAndSize( new Vector3( 116000, -34520, 42000 ), new Vector3( 44000, 44000, 88000 ) ) );

		RegisterMap( context, usedPaths, "trainstation", "levels/sp/sp_maincity", "Zephyr Transit Hub (Interior)",
			n => n.Contains( "/trainstation", StringComparison.OrdinalIgnoreCase ) );

		RegisterMap( context, usedPaths, "release", "levels/sp/sp_maincity", "Release & Rezoning",
			MainCityFilter,
			defaultSpawn: new Vector3( -26200, 684, 2400 ),
			spatialBounds: BBox.FromPositionAndSize( new Vector3( -26200, 684, 2400 ), new Vector3( 22000, 22000, 18000 ) ) );

		RegisterMap( context, usedPaths, "city_of_glass", "levels/sp/sp_maincity", "City of Glass (Full Open World)",
			MainCityFilter,
			defaultSpawn: new Vector3( -21200, -14600, 3800 ) );
	}

	static void RegisterMap( MountContext context, HashSet<string> usedPaths, string ident, string levelPrefix, string title,
		Func<string, bool> filter = null, Vector3? defaultSpawn = null, BBox? spatialBounds = null )
	{
		var path = MakeUniquePath( usedPaths, "maps", ident );
		context.Add( ResourceType.Scene, path, new MapLoader( levelPrefix, title, filter, defaultSpawn, spatialBounds ) );
	}
}
