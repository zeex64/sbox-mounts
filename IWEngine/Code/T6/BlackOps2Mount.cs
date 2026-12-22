using IWEngine.T6.Gameplay.Entities;
using IWEngine.T6.Gameplay.Npcs;
using IWEngine.T6.Gameplay.Weapons;

namespace IWEngine.T6;

/// <summary>
/// Call of Duty: Black Ops II (Treyarch T6 / IW Engine) game mount for s&amp;box.
/// Supports Multiplayer (202990), Zombies (212910), and Singleplayer (202970) from a shared Steam install.
/// </summary>
public sealed class BlackOps2Mount : BaseGameMount
{
	public const long AppIdSp = 202970;
	public const long AppIdMp = 202990;
	public const long AppIdZm = 212910;

	public override string Ident => "bo2";
	public override string Title => "Call of Duty: Black Ops II";
	public override long? SteamAppId => AppIdMp;

	BaseFileSystem _fileSystem;
	BlackOps2AssetManager _assets;
	List<MapEntry> _discoveredMaps;

	internal BlackOps2AssetManager Assets
	{
		get
		{
			if ( _assets == null && _fileSystem != null )
				_assets = new BlackOps2AssetManager( _fileSystem );
			return _assets;
		}
	}

	public static BlackOps2Mount Active => Sandbox.Mounting.Directory.Get( "bo2" ) as BlackOps2Mount;

	/// <summary>
	/// Discovered playable BO2 maps categorized by mode (MP / Zombies / Campaign).
	/// </summary>
	public readonly record struct MapEntry( string ZoneName, string DisplayName, string Category, string ScenePath );

	public IReadOnlyList<MapEntry> DiscoveredMaps
	{
		get
		{
			if ( _discoveredMaps == null || _discoveredMaps.Count == 0 )
				RebuildDiscoveredMaps();
			return _discoveredMaps ?? [];
		}
	}

	void RebuildDiscoveredMaps()
	{
		var list = new List<MapEntry>();
		var assets = Assets;
		if ( assets != null )
		{
			foreach ( var zoneName in assets.FastFiles.Keys.OrderBy( k => k, StringComparer.OrdinalIgnoreCase ) )
			{
				if ( !TryClassifyMap( zoneName, out var category, out var displayName ) )
					continue;
				string scenePath = $"maps/{category.ToLowerInvariant()}/{zoneName}.scene";
				list.Add( new MapEntry( zoneName, displayName, category, scenePath ) );
			}
		}
		_discoveredMaps = list;
	}

	protected override void Initialize( InitializeContext context )
	{
		long[] appIds = [AppIdMp, AppIdZm, AppIdSp];
		foreach ( var appId in appIds )
		{
			if ( !context.IsAppInstalled( appId ) )
				continue;

			var fs = context.GetFileSystem( appId );
			if ( fs is null || !fs.DirectoryExists( "zone" ) )
				continue;

			_fileSystem = fs;
			IsInstalled = true;
			return;
		}
	}

	protected override Task Mount( MountContext context )
	{
		_assets?.Dispose();
		_assets = new BlackOps2AssetManager( _fileSystem );
		RebuildDiscoveredMaps();

		// 1. Register all playable MP, Zombies, and Campaign maps as s&box Scenes
		foreach ( var map in DiscoveredMaps )
		{
			context.Add( ResourceType.Scene, map.ScenePath, new Bo2MapSceneLoader( this, map.ZoneName ) );
		}

		// 2. Register Weapon world & view models so thumbnails & SpawnMenu work natively
		foreach ( var w in Bo2WeaponCatalog.All )
		{
			if ( !string.IsNullOrEmpty( w.WorldModel ) )
				context.Add( ResourceType.Model, $"models/weapons/{w.WorldModel}.vmdl", new Bo2ModelLoader( this, w.WorldModel, w.ZoneName, withCollision: true ) );
			if ( !string.IsNullOrEmpty( w.ViewModel ) )
				context.Add( ResourceType.Model, $"models/weapons/{w.ViewModel}.vmdl", new Bo2ModelLoader( this, w.ViewModel, w.ZoneName, withCollision: false, forceSkinned: true ) );
		}

		// 3. Register NPC character models (Zombies + MP Factions)
		foreach ( var npc in Bo2NpcCatalog.All )
		{
			if ( !string.IsNullOrEmpty( npc.BodyModel ) )
				context.Add( ResourceType.Model, $"models/npcs/{npc.BodyModel}.vmdl", new Bo2ModelLoader( this, npc.BodyModel, npc.ZoneName, withCollision: true, forceSkinned: true ) );
		}

		// 4. Register iconic interactive BO2 entities & Zombies props
		foreach ( var ent in Bo2EntityCatalog.All )
		{
			if ( !string.IsNullOrEmpty( ent.ModelName ) )
				context.Add( ResourceType.Model, $"models/props/{ent.ModelName}.vmdl", new Bo2ModelLoader( this, ent.ModelName, ent.ZoneName, withCollision: true ) );
		}

		// 5. Register SEAL viewhands model
		context.Add( ResourceType.Model, "models/hands/c_usa_mp_seal6_longsleeve_viewhands.vmdl",
			new Bo2ModelLoader( this, "c_usa_mp_seal6_longsleeve_viewhands", "faction_seals_mp", withCollision: false, forceSkinned: true ) );

		IsMounted = true;
		return Task.CompletedTask;
	}

	static bool TryClassifyMap( string zoneName, out string category, out string displayName )
	{
		category = null;
		displayName = null;
		string lower = zoneName.ToLowerInvariant();

		// Exclude system/common/patch/faction/gump/localized/encounter-subzone FastFiles
		if ( lower.StartsWith( "common" ) || lower.StartsWith( "code_" ) || lower.StartsWith( "patch" )
			|| lower.StartsWith( "faction_" ) || lower.StartsWith( "en_" ) || lower.StartsWith( "so_" )
			|| lower.EndsWith( "_patch" ) || lower.EndsWith( "_load" ) || lower.Contains( "_gump_" )
			|| lower is "frontend" or "ui_mp" or "ui_zm" or "ui" )
		{
			return false;
		}

		if ( lower.StartsWith( "mp_" ) )
		{
			category = "Multiplayer";
			displayName = FriendlyMpName( lower );
			return true;
		}

		if ( lower.StartsWith( "zm_" ) )
		{
			category = "Zombies";
			displayName = FriendlyZmName( lower );
			return true;
		}

		// Known SP campaign levels
		string[] spMaps =
		[
			"angola", "angola_2", "afghanistan", "blackout", "haiti", "karma", "karma_2",
			"la_1", "la_1b", "la_2", "monsoon", "nicaragua", "pakistan", "pakistan_2", "pakistan_3",
			"panama", "panama_2", "panama_3", "yemen"
		];
		if ( Array.IndexOf( spMaps, lower ) >= 0 )
		{
			category = "Campaign";
			displayName = FormatTitle( lower );
			return true;
		}

		return false;
	}

	static string FriendlyMpName( string lower ) => lower switch
	{
		"mp_nuketown_2020" => "Nuketown 2020",
		"mp_hijacked" => "Hijacked",
		"mp_raid" => "Raid",
		"mp_slums" => "Slums",
		"mp_express" => "Express",
		"mp_carrier" => "Carrier",
		"mp_dockside" => "Cargo",
		"mp_drone" => "Drone",
		"mp_la" => "Aftermath",
		"mp_meltdown" => "Meltdown",
		"mp_nightclub" => "Plaza",
		"mp_overflow" => "Overflow",
		"mp_socotra" => "Yemen (MP)",
		"mp_turbine" => "Turbine",
		"mp_village" => "Standoff",
		_ => FormatTitle( lower[3..] )
	};

	static string FriendlyZmName( string lower ) => lower switch
	{
		"zm_transit" => "TranZit (Green Run)",
		"zm_nuked" => "Nuketown Zombies",
		"zm_highrise" => "Die Rise",
		"zm_prison" => "Mob of the Dead",
		"zm_buried" => "Buried",
		"zm_tomb" => "Origins",
		_ => FormatTitle( lower[3..] )
	};

	static string FormatTitle( string raw )
	{
		var parts = raw.Split( '_', StringSplitOptions.RemoveEmptyEntries );
		for ( int i = 0; i < parts.Length; i++ )
			parts[i] = char.ToUpperInvariant( parts[i][0] ) + parts[i][1..];
		return string.Join( ' ', parts );
	}

	sealed class Bo2MapSceneLoader( BlackOps2Mount mount, string zoneName ) : SceneLoader<BlackOps2Mount>
	{
		protected override void BuildScene()
		{
			var mem = mount.Assets?.GetOrLoadZone( zoneName );
			if ( mem == null )
				throw new FileNotFoundException( $"Could not load Black Ops II map zone '{zoneName}'." );

			var ipaks = mount.Assets.GetIpaksForZone( zoneName );
			mount.Assets.Maps.PopulateScene( mem, ipaks, zoneName );
		}
	}

	sealed class Bo2ModelLoader( BlackOps2Mount mount, string modelName, string preferredZone, bool withCollision, bool forceSkinned = false )
		: ResourceLoader<BlackOps2Mount>
	{
		protected override object Load()
		{
			var model = mount.Assets?.LoadModel( modelName, preferredZone, withCollision, forceSkinned );
			if ( model == null )
				throw new FileNotFoundException( $"Could not load Black Ops II model '{modelName}'." );
			return model;
		}
	}
}
