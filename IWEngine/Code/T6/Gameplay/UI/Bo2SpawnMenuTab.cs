using IWEngine.T6.Gameplay.Entities;
using IWEngine.T6.Gameplay.Npcs;
using IWEngine.T6.Gameplay.Weapons;
using Sandbox.UI;

namespace IWEngine.T6.Gameplay.UI;

/// <summary>
/// Automatically injects a native, organized <b>Black Ops II</b> tab directly into Sandbox's Q-menu
/// (<c>SpawnMenu</c> <see cref="TabPanel"/>) on every map whenever Call of Duty: Black Ops II (<c>bo2</c>) is mounted.
/// Provides categorized BO2 Weapons (with Pack-a-Punch right-click), Zombies &amp; Faction NPCs,
/// Interactive Entities (Mystery Box, Pack-a-Punch, Perk-a-Cola machines), Maps launcher,
/// and Settings (including the live 1st-Person Sandbox Hands toggle).
/// </summary>
public sealed class Bo2SpawnMenuInjector : GameObjectSystem<Bo2SpawnMenuInjector>
{
	static TabPanel _lastSpawnTabs;
	static Tab _lastBo2Tab;
	static Bo2SpawnMenuPage _lastBo2Page;

	RealTimeSince _nextScan = 0f;

	public Bo2SpawnMenuInjector( Scene scene ) : base( scene )
	{
		Listen( Stage.StartUpdate, 60, OnUpdate, "Bo2SpawnMenuInject" );
	}

	public override void Dispose()
	{
		_lastSpawnTabs = null;
		_lastBo2Tab = null;
		_lastBo2Page = null;
		base.Dispose();
	}

	void OnUpdate()
	{
		if ( Application.IsDedicatedServer || Scene is null || Scene.IsEditor )
			return;

		if ( _nextScan < 0.35f )
			return;
		_nextScan = 0f;

		if ( BlackOps2Mount.Active is not { IsMounted: true } )
			return;

		if ( _lastSpawnTabs.IsValid() && _lastBo2Tab.IsValid() && _lastBo2Page.IsValid() )
			return;

		_lastSpawnTabs = null;
		_lastBo2Tab = null;
		_lastBo2Page = null;
		TryInjectIntoSpawnMenu();
	}

	void TryInjectIntoSpawnMenu()
	{
		foreach ( var pc in Scene.GetAllComponents<PanelComponent>() )
		{
			if ( !pc.IsValid() || pc.Panel is null )
				continue;

			var spawnTabs = pc.Panel.Descendants.OfType<TabPanel>().FirstOrDefault( t => t.IsValid() && t.HasClass( "spawnmenuleft" ) );
			if ( !spawnTabs.IsValid() || spawnTabs.TabBar is null )
				continue;

			if ( !spawnTabs.TabBar.Tabs.Any() )
				return;

			var existing = spawnTabs.TabBar.Tabs.FirstOrDefault( t => t.IsValid() && t.UserData is Bo2SpawnMenuPage );
			if ( existing.IsValid() )
			{
				_lastSpawnTabs = spawnTabs;
				_lastBo2Tab = existing;
				_lastBo2Page = existing.UserData as Bo2SpawnMenuPage;
				return;
			}

			var page = new Bo2SpawnMenuPage();
			var tab = spawnTabs.AddTab( "Black Ops II", page, "local_fire_department" );
			if ( tab is null )
			{
				page.Delete( true );
				return;
			}

			tab.UserData = page;
			tab.Tooltip = null;

			var sizeBtn = spawnTabs.TabBar.Children.FirstOrDefault( c => c.IsValid() && c.HasClass( "icon-size-button" ) );
			if ( sizeBtn.IsValid() )
				spawnTabs.TabBar.SetChildIndex( sizeBtn, spawnTabs.TabBar.ChildrenCount - 1 );

			_lastSpawnTabs = spawnTabs;
			_lastBo2Tab = tab;
			_lastBo2Page = page;
			return;
		}
	}

	public static bool OpenBo2Tab( string sectionKey = null )
	{
		if ( !_lastSpawnTabs.IsValid() || !_lastBo2Tab.IsValid() || !_lastBo2Page.IsValid() )
			return false;

		_lastSpawnTabs.TabBar?.SelectTab( _lastBo2Tab );
		if ( !string.IsNullOrEmpty( sectionKey ) )
			_lastBo2Page.SelectSection( sectionKey );
		return true;
	}
}

/// <summary>
/// Native Sandbox Q-menu tab for Call of Duty: Black Ops II.
/// </summary>
public sealed class Bo2SpawnMenuPage : Panel
{
	static StyleSheet _sheet;
	static readonly Dictionary<string, Texture> _thumbCache = new( StringComparer.OrdinalIgnoreCase );
	static readonly HashSet<string> _thumbFailed = new( StringComparer.OrdinalIgnoreCase );

	readonly Queue<(string ThumbPath, Panel Target)> _thumbQueue = new();
	int _thumbsInFlight;
	const int MaxThumbsInFlight = 6;

	Panel _sidebar;
	Panel _workspace;
	Label _heldLabel;
	Label _toastLabel;
	TextEntry _searchEntry;
	RealTimeSince _toastAge = 10f;

	string _activeSection = "weapons:All";
	string _searchQuery = "";
	bool _initialized;

	public Bo2SpawnMenuPage()
	{
		AddClass( "bo2-root" );
		_sheet ??= Sandbox.UI.StyleSheet.FromString( Css );
		StyleSheet.Add( _sheet );
	}

	static Label MakeLabel( Panel parent, string text, string cls = null )
	{
		var lbl = new Label { Text = text };
		if ( !string.IsNullOrEmpty( cls ) ) lbl.AddClass( cls );
		parent.AddChild( lbl );
		return lbl;
	}

	protected override void OnAfterTreeRender( bool firstTime )
	{
		base.OnAfterTreeRender( firstTime );
		if ( !_initialized )
		{
			_initialized = true;
			BuildLayout();
			RebuildWorkspace();
		}
	}

	public override void Tick()
	{
		base.Tick();

		if ( _toastLabel.IsValid() )
			_toastLabel.SetClass( "visible", _toastAge < 2.8f );

		if ( _heldLabel.IsValid() )
		{
			var held = GetHeldWeapon();
			_heldLabel.Text = held.IsValid() ? $"EQUIPPED: {held.DisplayTitle.ToUpperInvariant()}" : "NO BO2 WEAPON EQUIPPED";
		}

		DrainThumbQueue();
	}

	public void SelectSection( string key )
	{
		if ( string.IsNullOrEmpty( key ) ) return;
		_activeSection = key;
		RebuildSidebar();
		RebuildWorkspace();
	}

	void BuildLayout()
	{
		DeleteChildren( true );

		// Header bar
		var header = Add.Panel( "bo2-header" );
		var brand = header.Add.Panel( "bo2-brand" );
		MakeLabel( brand, "CALL OF DUTY", "bo2-brand-sub" );
		MakeLabel( brand, "BLACK OPS II", "bo2-brand-title" );

		_heldLabel = MakeLabel( header, "NO BO2 WEAPON EQUIPPED", "bo2-held-pill" );

		_searchEntry = new TextEntry();
		_searchEntry.AddClass( "bo2-search" );
		_searchEntry.Placeholder = "Search weapons, zombies, perks, maps...";
		_searchEntry.AddEventListener( "onchange", () =>
		{
			_searchQuery = _searchEntry.Text?.Trim() ?? "";
			RebuildWorkspace();
		} );
		header.AddChild( _searchEntry );

		// Body (sidebar + workspace)
		var body = Add.Panel( "bo2-body" );
		_sidebar = body.Add.Panel( "bo2-sidebar" );
		_workspace = body.Add.Panel( "bo2-workspace" );

		_toastLabel = MakeLabel( this, "", "bo2-toast" );

		RebuildSidebar();
	}

	void RebuildSidebar()
	{
		if ( !_sidebar.IsValid() ) return;
		_sidebar.DeleteChildren( true );

		AddSideHeader( "ARMORY" );
		AddSideButton( "All Weapons", "weapons:All", Bo2WeaponCatalog.All.Length );
		foreach ( Bo2WeaponCategory cat in Enum.GetValues<Bo2WeaponCategory>() )
		{
			int count = Bo2WeaponCatalog.All.Count( w => w.Category == cat );
			if ( count > 0 )
				AddSideButton( Bo2WeaponCatalog.CategoryTitle( cat ), $"weapons:{cat}", count );
		}

		AddSideHeader( "COMBATANTS" );
		AddSideButton( "All NPCs", "npcs:All", Bo2NpcCatalog.All.Length );
		AddSideButton( "Zombies", "npcs:Zombies", Bo2NpcCatalog.All.Count( n => n.Team == Bo2NpcTeam.Zombie ) );
		AddSideButton( "Allied Factions", "npcs:Allies", Bo2NpcCatalog.All.Count( n => n.Team == Bo2NpcTeam.Allied ) );
		AddSideButton( "Hostile Factions", "npcs:Hostiles", Bo2NpcCatalog.All.Count( n => n.Team == Bo2NpcTeam.Hostile ) );

		AddSideHeader( "ZOMBIES & SANDBOX" );
		AddSideButton( "Machines & Entities", "entities:All", Bo2EntityCatalog.All.Length );
		AddSideButton( "Maps", "maps:All", BlackOps2Mount.Active?.DiscoveredMaps.Count ?? 0 );

		AddSideHeader( "SYSTEM" );
		AddSideButton( "Settings", "settings", 0 );
	}

	void AddSideHeader( string title )
	{
		MakeLabel( _sidebar, title, "bo2-side-header" );
	}

	void AddSideButton( string label, string key, int count )
	{
		var btn = _sidebar.Add.Panel( "bo2-side-btn" );
		btn.SetClass( "active", _activeSection == key );
		MakeLabel( btn, label, "bo2-side-btn-label" );
		if ( count > 0 )
			MakeLabel( btn, count.ToString(), "bo2-side-btn-count" );
		btn.AddEventListener( "onclick", () => SelectSection( key ) );
	}

	void RebuildWorkspace()
	{
		if ( !_workspace.IsValid() ) return;
		_workspace.DeleteChildren( true );
		_thumbQueue.Clear();

		if ( _activeSection == "settings" )
		{
			BuildSettingsView();
			return;
		}

		if ( _activeSection.StartsWith( "weapons:" ) )
		{
			BuildWeaponsView( _activeSection["weapons:".Length..] );
			return;
		}

		if ( _activeSection.StartsWith( "npcs:" ) )
		{
			BuildNpcsView( _activeSection["npcs:".Length..] );
			return;
		}

		if ( _activeSection.StartsWith( "entities:" ) )
		{
			BuildEntitiesView();
			return;
		}

		if ( _activeSection.StartsWith( "maps:" ) )
		{
			BuildMapsView();
		}
	}

	void BuildWeaponsView( string filter )
	{
		MakeLabel( _workspace, "Left-click: Equip Weapon   |   Right-click: Equip Pack-a-Punched", "bo2-hint" );
		var grid = _workspace.Add.Panel( "bo2-grid" );

		var items = Bo2WeaponCatalog.All.Where( w =>
			(filter == "All" || w.Category.ToString() == filter)
			&& (string.IsNullOrEmpty( _searchQuery )
				|| w.Title.Contains( _searchQuery, StringComparison.OrdinalIgnoreCase )
				|| w.PackAPunchTitle.Contains( _searchQuery, StringComparison.OrdinalIgnoreCase )
				|| w.Id.Contains( _searchQuery, StringComparison.OrdinalIgnoreCase )) );

		foreach ( var w in items )
		{
			var card = grid.Add.Panel( "bo2-card" );
			var thumb = card.Add.Panel( "bo2-card-thumb" );
			QueueThumb( w.WorldModelMountPath, thumb );

			MakeLabel( card, w.Title, "bo2-card-title" );
			MakeLabel( card, $"{Bo2WeaponCatalog.CategoryTitle( w.Category )}  •  {(w.IsMelee ? "MELEE" : $"{w.ClipSize} RDS")}", "bo2-card-sub" );

			card.AddEventListener( "onclick", () =>
			{
				var player = GetLocalPlayer();
				if ( !player.IsValid() ) { ShowToast( "No local player found" ); return; }
				Bo2Weapon.GiveToPlayer( player, w, packAPunched: false );
				ShowToast( $"EQUIPPED {w.Title.ToUpperInvariant()}" );
			} );

			card.AddEventListener( "onrightclick", () =>
			{
				var player = GetLocalPlayer();
				if ( !player.IsValid() ) { ShowToast( "No local player found" ); return; }
				Bo2Weapon.GiveToPlayer( player, w, packAPunched: true );
				ShowToast( $"PACK-A-PUNCHED: {w.PackAPunchTitle.ToUpperInvariant()}" );
			} );
		}
	}

	void BuildNpcsView( string filter )
	{
		MakeLabel( _workspace, "Click to spawn NPC at crosshair (Zombies & Hostiles fight Players and Allies!)", "bo2-hint" );
		var grid = _workspace.Add.Panel( "bo2-grid" );

		var items = Bo2NpcCatalog.All.Where( n =>
			(filter == "All" || n.Faction.Equals( filter, StringComparison.OrdinalIgnoreCase ))
			&& (string.IsNullOrEmpty( _searchQuery )
				|| n.Title.Contains( _searchQuery, StringComparison.OrdinalIgnoreCase )
				|| n.Faction.Contains( _searchQuery, StringComparison.OrdinalIgnoreCase )) );

		foreach ( var npc in items )
		{
			var card = grid.Add.Panel( "bo2-card" );
			var thumb = card.Add.Panel( "bo2-card-thumb" );
			QueueThumb( npc.BodyModelMountPath, thumb );

			MakeLabel( card, npc.Title, "bo2-card-title" );
			MakeLabel( card, $"{npc.Faction}  •  {npc.MaxHealth:0} HP", "bo2-card-sub" );

			card.AddEventListener( "onclick", () =>
			{
				var (pos, rot) = GetSpawnTransformAtCrosshair();
				Bo2Npc.Spawn( Game.ActiveScene, npc, pos, rot );
				ShowToast( $"SPAWNED {npc.Title.ToUpperInvariant()}" );
			} );
		}
	}

	void BuildEntitiesView()
	{
		MakeLabel( _workspace, "Click to spawn interactive Black Ops II machine/entity at crosshair (Press E in-world to use!)", "bo2-hint" );
		var grid = _workspace.Add.Panel( "bo2-grid" );

		var items = Bo2EntityCatalog.All.Where( e =>
			string.IsNullOrEmpty( _searchQuery )
			|| e.Title.Contains( _searchQuery, StringComparison.OrdinalIgnoreCase )
			|| e.Subtitle.Contains( _searchQuery, StringComparison.OrdinalIgnoreCase ) );

		foreach ( var ent in items )
		{
			var card = grid.Add.Panel( "bo2-card" );
			var thumb = card.Add.Panel( "bo2-card-thumb" );
			QueueThumb( ent.ModelMountPath, thumb );

			MakeLabel( card, ent.Title, "bo2-card-title" );
			MakeLabel( card, ent.Subtitle, "bo2-card-sub" );

			card.AddEventListener( "onclick", () =>
			{
				var (pos, rot) = GetSpawnTransformAtCrosshair();
				Bo2EntityCatalog.Spawn( Game.ActiveScene, ent, pos, rot );
				ShowToast( $"SPAWNED {ent.Title.ToUpperInvariant()}" );
			} );
		}
	}

	void BuildMapsView()
	{
		var mount = BlackOps2Mount.Active;
		if ( mount == null || mount.DiscoveredMaps.Count == 0 )
		{
			MakeLabel( _workspace, "No Black Ops II maps discovered.", "bo2-hint" );
			return;
		}

		MakeLabel( _workspace, "Click any Black Ops II map to load it immediately (Multiplayer, Zombies & Campaign)", "bo2-hint" );
		var grid = _workspace.Add.Panel( "bo2-grid" );

		var maps = mount.DiscoveredMaps.Where( m =>
			string.IsNullOrEmpty( _searchQuery )
			|| m.DisplayName.Contains( _searchQuery, StringComparison.OrdinalIgnoreCase )
			|| m.ZoneName.Contains( _searchQuery, StringComparison.OrdinalIgnoreCase )
			|| m.Category.Contains( _searchQuery, StringComparison.OrdinalIgnoreCase ) );

		foreach ( var map in maps )
		{
			var card = grid.Add.Panel( "bo2-card bo2-map-card" );
			MakeLabel( card, map.Category.ToUpperInvariant(), "bo2-map-badge" );
			MakeLabel( card, map.DisplayName, "bo2-card-title" );
			MakeLabel( card, map.ZoneName, "bo2-card-sub" );

			card.AddEventListener( "onclick", () =>
			{
				ShowToast( $"LOADING {map.DisplayName.ToUpperInvariant()}..." );
				Game.ActiveScene?.Load( $"mount://bo2/{map.ScenePath}" );
			} );
		}
	}

	void BuildSettingsView()
	{
		var wrap = _workspace.Add.Panel( "bo2-settings" );
		MakeLabel( wrap, "BLACK OPS II SETTINGS", "bo2-settings-title" );

		// 1st-Person Weapon Hands live toggle (matching Apex Settings tab!)
		AddToggleRow(
			wrap,
			"1st-Person Weapon Hands",
			"Retarget Sandbox human first-person arms onto Black Ops II weapon animations (or switch to native BO2 SEAL viewhands).",
			Bo2ViewModel.UseSandboxHands,
			"Sandbox Hands",
			"BO2 Arms",
			val =>
			{
				Bo2ViewModel.UseSandboxHands = val;
				ShowToast( val ? "HANDS: SANDBOX HUMAN ARMS (RETARGETED)" : "HANDS: BO2 SEAL TEAM 6 ARMS" );
				RebuildWorkspace();
			} );

		// Dynamic Crosshair toggle
		AddToggleRow(
			wrap,
			"BO2 Tactical Crosshair",
			"Display amber/Pack-a-Punch dynamic hipfire crosshair on Black Ops II weapons.",
			Bo2ViewModel.ShowCrosshair,
			"Enabled",
			"Disabled",
			val =>
			{
				Bo2ViewModel.ShowCrosshair = val;
				ShowToast( val ? "CROSSHAIR ENABLED" : "CROSSHAIR DISABLED" );
				RebuildWorkspace();
			} );

		// Quick Pack-a-Punch button
		var papRow = wrap.Add.Panel( "bo2-setting-row" );
		var papText = papRow.Add.Panel( "bo2-setting-text" );
		MakeLabel( papText, "Instant Pack-a-Punch", "bo2-setting-name" );
		MakeLabel( papText, "Upgrade your currently equipped Black Ops II weapon (2.25x damage, 2x magazine, plasma tracers).", "bo2-setting-desc" );
		var papBtn = MakeLabel( papRow, "PACK-A-PUNCH HELD WEAPON", "bo2-action-btn" );
		papBtn.AddEventListener( "onclick", () =>
		{
			var held = GetHeldWeapon();
			if ( !held.IsValid() )
			{
				ShowToast( "Equip a Black Ops II weapon first!" );
				return;
			}
			held.UpgradePackAPunch();
			ShowToast( $"UPGRADED TO {held.DisplayTitle.ToUpperInvariant()}!" );
		} );
	}

	void AddToggleRow( Panel parent, string title, string desc, bool value, string onLabel, string offLabel, Action<bool> onChanged )
	{
		var row = parent.Add.Panel( "bo2-setting-row" );
		var text = row.Add.Panel( "bo2-setting-text" );
		MakeLabel( text, title, "bo2-setting-name" );
		MakeLabel( text, desc, "bo2-setting-desc" );

		var pill = row.Add.Panel( "bo2-toggle-pill" );
		var optOn = MakeLabel( pill, onLabel, "bo2-toggle-opt" );
		optOn.SetClass( "active", value );
		optOn.AddEventListener( "onclick", () => onChanged( true ) );

		var optOff = MakeLabel( pill, offLabel, "bo2-toggle-opt" );
		optOff.SetClass( "active", !value );
		optOff.AddEventListener( "onclick", () => onChanged( false ) );
	}

	void QueueThumb( string mountPath, Panel target )
	{
		if ( string.IsNullOrEmpty( mountPath ) || !target.IsValid() ) return;
		string thumbUrl = $"thumb:{mountPath}";

		if ( _thumbCache.TryGetValue( thumbUrl, out var cached ) && cached != null )
		{
			target.Style.SetBackgroundImage( cached );
			return;
		}
		if ( _thumbFailed.Contains( thumbUrl ) )
			return;

		_thumbQueue.Enqueue( (thumbUrl, target) );
	}

	void DrainThumbQueue()
	{
		while ( _thumbsInFlight < MaxThumbsInFlight && _thumbQueue.Count > 0 )
		{
			var (url, target) = _thumbQueue.Dequeue();
			if ( !target.IsValid() ) continue;
			if ( _thumbCache.TryGetValue( url, out var cached ) && cached != null )
			{
				target.Style.SetBackgroundImage( cached );
				continue;
			}
			if ( _thumbFailed.Contains( url ) ) continue;

			_thumbsInFlight++;
			_ = LoadThumbAsync( url, target );
		}
	}

	async Task LoadThumbAsync( string url, Panel target )
	{
		try
		{
			var tex = await Texture.LoadAsync( url );
			if ( tex != null && tex.IsValid && !tex.IsError )
			{
				_thumbCache[url] = tex;
				if ( target.IsValid() )
					target.Style.SetBackgroundImage( tex );
			}
			else
			{
				_thumbFailed.Add( url );
			}
		}
		catch
		{
			_thumbFailed.Add( url );
		}
		finally
		{
			_thumbsInFlight = Math.Max( 0, _thumbsInFlight - 1 );
		}
	}

	GameObject GetLocalPlayer()
	{
		var scene = Game.ActiveScene;
		if ( !scene.IsValid() ) return null;
		return scene.GetAllComponents<PlayerController>().FirstOrDefault( p => p.IsValid() && !p.IsProxy )?.GameObject
			?? scene.GetAllComponents<PlayerController>().FirstOrDefault( p => p.IsValid() )?.GameObject;
	}

	Bo2Weapon GetHeldWeapon()
	{
		var player = GetLocalPlayer();
		if ( !player.IsValid() ) return null;
		return player.GetComponentsInChildren<Bo2Weapon>( false ).FirstOrDefault( w => w.IsValid() && w.Active );
	}

	(Vector3 Pos, Rotation Rot) GetSpawnTransformAtCrosshair()
	{
		var scene = Game.ActiveScene;
		var cam = scene?.Camera;
		if ( !cam.IsValid() )
			return (Vector3.Zero, Rotation.Identity);

		var tr = scene.Trace.Ray( cam.WorldPosition, cam.WorldPosition + cam.WorldRotation.Forward * 1200f )
			.WithoutTags( "player", "playercontroller" )
			.Run();

		Vector3 pos = tr.Hit ? tr.HitPosition + tr.Normal * 4f : cam.WorldPosition + cam.WorldRotation.Forward * 180f;
		var rot = Rotation.FromYaw( cam.WorldRotation.Yaw() + 180f );
		return (pos, rot);
	}

	void ShowToast( string msg )
	{
		if ( !_toastLabel.IsValid() ) return;
		_toastLabel.Text = msg;
		_toastAge = 0f;
	}

	const string Css = @"
.bo2-root {
	width: 100%;
	height: 100%;
	flex-direction: column;
	background-color: #0b0e13;
	color: #e6ebf2;
	font-family: Poppins, Roboto, sans-serif;
	overflow: hidden;
}
.bo2-header {
	height: 58px;
	padding: 0 18px;
	flex-direction: row;
	align-items: center;
	justify-content: space-between;
	background-color: #11161f;
	border-bottom: 2px solid #f58220;
	flex-shrink: 0;
}
.bo2-brand {
	flex-direction: column;
}
.bo2-brand-sub {
	font-size: 10px;
	font-weight: 700;
	letter-spacing: 2px;
	color: #f58220;
}
.bo2-brand-title {
	font-size: 20px;
	font-weight: 900;
	letter-spacing: 1px;
	color: #ffffff;
}
.bo2-held-pill {
	padding: 5px 12px;
	background-color: #1c2432;
	border: 1px solid #f5822088;
	border-radius: 4px;
	font-size: 12px;
	font-weight: 700;
	color: #ffad5c;
}
.bo2-search {
	width: 260px;
	height: 32px;
	padding: 0 10px;
	background-color: #090c10;
	border: 1px solid #2b3545;
	border-radius: 4px;
	color: #ffffff;
	font-size: 13px;
}
.bo2-body {
	flex-grow: 1;
	flex-direction: row;
	overflow: hidden;
}
.bo2-sidebar {
	width: 215px;
	flex-shrink: 0;
	flex-direction: column;
	padding: 12px 10px;
	background-color: #0e131b;
	border-right: 1px solid #202a38;
	overflow-y: scroll;
	gap: 3px;
}
.bo2-side-header {
	margin-top: 10px;
	margin-bottom: 4px;
	padding-left: 8px;
	font-size: 10px;
	font-weight: 800;
	letter-spacing: 1.6px;
	color: #f58220;
}
.bo2-side-btn {
	flex-direction: row;
	align-items: center;
	justify-content: space-between;
	padding: 7px 10px;
	border-radius: 4px;
	cursor: pointer;
	background-color: transparent;
}
.bo2-side-btn:hover {
	background-color: #1a2230;
}
.bo2-side-btn.active {
	background-color: #f5822026;
	border-left: 3px solid #f58220;
}
.bo2-side-btn-label {
	font-size: 13px;
	font-weight: 600;
	color: #dce3ec;
}
.bo2-side-btn-count {
	font-size: 11px;
	font-weight: 700;
	color: #8b99ad;
}
.bo2-workspace {
	flex-grow: 1;
	flex-direction: column;
	padding: 14px 18px;
	overflow-y: scroll;
	gap: 10px;
}
.bo2-hint {
	font-size: 12px;
	color: #96a4b8;
	padding: 6px 10px;
	background-color: #121822;
	border-left: 3px solid #f58220;
	border-radius: 3px;
	flex-shrink: 0;
}
.bo2-grid {
	flex-direction: row;
	flex-wrap: wrap;
	gap: 10px;
}
.bo2-card {
	width: 174px;
	height: 162px;
	padding: 8px;
	flex-direction: column;
	background-color: #131923;
	border: 1px solid #222d3d;
	border-radius: 6px;
	cursor: pointer;
}
.bo2-card:hover {
	background-color: #1a2332;
	border-color: #f58220;
}
.bo2-map-card {
	height: 92px;
	justify-content: center;
	gap: 4px;
}
.bo2-map-badge {
	font-size: 10px;
	font-weight: 800;
	color: #f58220;
	letter-spacing: 1px;
}
.bo2-card-thumb {
	width: 100%;
	height: 98px;
	background-color: #0b0f15;
	border-radius: 4px;
	background-size: contain;
	background-position: center;
	background-repeat: no-repeat;
	margin-bottom: 6px;
}
.bo2-card-title {
	font-size: 13px;
	font-weight: 700;
	color: #ffffff;
	white-space: nowrap;
	overflow: hidden;
}
.bo2-card-sub {
	font-size: 11px;
	color: #8b9ab0;
	white-space: nowrap;
	overflow: hidden;
}
.bo2-settings {
	flex-direction: column;
	gap: 12px;
	max-width: 720px;
}
.bo2-settings-title {
	font-size: 18px;
	font-weight: 800;
	color: #f58220;
	letter-spacing: 1px;
}
.bo2-setting-row {
	flex-direction: row;
	align-items: center;
	justify-content: space-between;
	padding: 14px 16px;
	background-color: #131923;
	border: 1px solid #222d3d;
	border-radius: 6px;
	gap: 16px;
}
.bo2-setting-text {
	flex-direction: column;
	gap: 3px;
	flex-grow: 1;
}
.bo2-setting-name {
	font-size: 14px;
	font-weight: 700;
	color: #ffffff;
}
.bo2-setting-desc {
	font-size: 12px;
	color: #8b9ab0;
}
.bo2-toggle-pill {
	flex-direction: row;
	background-color: #0a0d12;
	border: 1px solid #2b3545;
	border-radius: 5px;
	overflow: hidden;
	flex-shrink: 0;
}
.bo2-toggle-opt {
	padding: 7px 14px;
	font-size: 12px;
	font-weight: 700;
	color: #8b9ab0;
	cursor: pointer;
}
.bo2-toggle-opt.active {
	background-color: #f58220;
	color: #0b0e13;
}
.bo2-action-btn {
	padding: 8px 14px;
	background-color: #f58220;
	color: #0b0e13;
	font-size: 12px;
	font-weight: 800;
	border-radius: 5px;
	cursor: pointer;
	flex-shrink: 0;
}
.bo2-action-btn:hover {
	background-color: #ff9c42;
}
.bo2-toast {
	position: absolute;
	bottom: 16px;
	right: 18px;
	padding: 8px 14px;
	background-color: #f58220;
	color: #0b0e13;
	font-size: 12px;
	font-weight: 800;
	border-radius: 5px;
	opacity: 0;
	transition: opacity 0.2s ease;
	pointer-events: none;
}
.bo2-toast.visible {
	opacity: 1;
}
";
}
