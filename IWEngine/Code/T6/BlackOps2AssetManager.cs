using IWEngine.Formats;
using IWEngine.T6.Loaders;
using IWEngine.Zone;

namespace IWEngine.T6;

/// <summary>
/// Manages Black Ops II FastFile zones, <c>.ipak</c> image archives, <c>.sabl</c>/<c>.sabs</c> sound banks,
/// and cached GPU/CPU resources (textures, materials, models, animations, audio) on demand.
/// </summary>
internal sealed class BlackOps2AssetManager : IDisposable
{
	readonly BaseFileSystem _fs;
	readonly object _lock = new();

	readonly Dictionary<string, string> _ffPaths = new( StringComparer.OrdinalIgnoreCase );
	readonly Dictionary<string, string> _ipakPaths = new( StringComparer.OrdinalIgnoreCase );
	readonly Dictionary<string, string> _soundBankPaths = new( StringComparer.OrdinalIgnoreCase );

	readonly Dictionary<string, ZoneMemory> _loadedZones = new( StringComparer.OrdinalIgnoreCase );
	readonly Dictionary<string, IPakArchive> _openIpaks = new( StringComparer.OrdinalIgnoreCase );
	readonly Dictionary<string, SoundBankFile> _openBanks = new( StringComparer.OrdinalIgnoreCase );
	readonly Dictionary<string, T6AnimClip> _animCache = new( StringComparer.OrdinalIgnoreCase );

	public T6TextureLoader Textures { get; } = new();
	public T6MaterialLoader Materials { get; }
	public T6ModelLoader Models { get; }
	public T6SoundLoader Sounds { get; } = new();
	public T6MapLoader Maps { get; }

	public IReadOnlyDictionary<string, string> FastFiles => _ffPaths;

	public BlackOps2AssetManager( BaseFileSystem fs )
	{
		_fs = fs;
		Materials = new T6MaterialLoader( Textures );
		Models = new T6ModelLoader( Materials );
		Maps = new T6MapLoader( Textures, Materials, Models );
		ScanInstall();
	}

	void ScanInstall()
	{
		// Scan zone/all and zone/english (or any language subfolder)
		ScanFastFilesIn( "zone/all" );
		foreach ( var dir in _fs.FindDirectory( "zone" ) )
		{
			string clean = dir.Replace( '\\', '/' ).Trim( '/' );
			string last = clean.Contains( '/' ) ? clean[(clean.LastIndexOf( '/' ) + 1)..] : clean;
			if ( !last.Equals( "all", StringComparison.OrdinalIgnoreCase ) )
				ScanFastFilesIn( $"zone/{last}" );
		}

		// Scan sound/
		if ( _fs.DirectoryExists( "sound" ) )
		{
			foreach ( var file in _fs.FindFile( "sound", "*", false ) )
			{
				string ext = Path.GetExtension( file )?.ToLowerInvariant();
				if ( ext is ".sabl" or ".sabs" )
				{
					string key = file.Replace( '\\', '/' );
					_soundBankPaths.TryAdd( key, $"sound/{key}" );
				}
			}
		}
	}

	void ScanFastFilesIn( string dir )
	{
		if ( !_fs.DirectoryExists( dir ) ) return;
		foreach ( var file in _fs.FindFile( dir, "*", false ) )
		{
			string ext = Path.GetExtension( file )?.ToLowerInvariant();
			string nameNoExt = Path.GetFileNameWithoutExtension( file );
			string full = $"{dir}/{file.Replace( '\\', '/' )}";
			if ( ext == ".ff" )
				_ffPaths.TryAdd( nameNoExt, full );
			else if ( ext == ".ipak" )
				_ipakPaths.TryAdd( nameNoExt, full );
		}
	}

	public bool HasZone( string zoneName ) => _ffPaths.ContainsKey( zoneName );

	/// <summary>
	/// Lazily decompresses and loads a Black Ops II FastFile zone into managed <see cref="ZoneMemory"/>.
	/// </summary>
	public ZoneMemory GetOrLoadZone( string zoneName )
	{
		if ( string.IsNullOrEmpty( zoneName ) ) return null;

		lock ( _lock )
		{
			if ( _loadedZones.TryGetValue( zoneName, out var cached ) )
				return cached;
		}

		if ( !_ffPaths.TryGetValue( zoneName, out var ffPath ) )
			return null;

		try
		{
			using var stream = _fs.OpenRead( ffPath );
			var raw = T6FastFile.Decompress( stream, zoneName );
			var mem = new ZoneMemory( raw );
			var walker = new T6ZoneWalker( mem );
			walker.LoadZone();

			Sounds.IndexZoneSoundBanks( mem );

			lock ( _lock )
				_loadedZones[zoneName] = mem;

			return mem;
		}
		catch ( Exception ex )
		{
			Log.Warning( $"[BO2] Failed to load zone '{zoneName}': {ex.Message}" );
			return null;
		}
	}

	/// <summary>
	/// Opens and returns relevant <c>.ipak</c> archives for a zone (shared base/mp/zm/sp/so + zone-specific).
	/// </summary>
	public List<IPakArchive> GetIpaksForZone( string zoneName )
	{
		var names = new List<string>();
		if ( !string.IsNullOrEmpty( zoneName ) )
		{
			names.Add( zoneName );
			if ( zoneName.StartsWith( "mp_", StringComparison.OrdinalIgnoreCase ) )
				names.AddRange( ["mp", "base", "dlc0", "patch_mp"] );
			else if ( zoneName.StartsWith( "zm_", StringComparison.OrdinalIgnoreCase ) || zoneName.StartsWith( "so_", StringComparison.OrdinalIgnoreCase ) )
				names.AddRange( ["zm", "so", "base", "mp", "dlc0", "patch_zm"] );
			else
				names.AddRange( ["sp", "base", "mp", "zm", "so"] );
		}
		else
		{
			names.AddRange( ["base", "mp", "zm", "so", "sp", "dlc0"] );
		}

		var result = new List<IPakArchive>();
		var added = new HashSet<string>( StringComparer.OrdinalIgnoreCase );
		foreach ( var n in names )
		{
			if ( !added.Add( n ) ) continue;
			var arc = GetOrOpenIpak( n );
			if ( arc != null ) result.Add( arc );
		}

		// Also include any other available ipaks (e.g. map-specific or dlc ipaks) as low-priority fallbacks
		foreach ( var key in _ipakPaths.Keys )
		{
			if ( !added.Add( key ) ) continue;
			if ( key.StartsWith( "patch", StringComparison.OrdinalIgnoreCase ) || key.StartsWith( "dlc", StringComparison.OrdinalIgnoreCase ) )
			{
				var arc = GetOrOpenIpak( key );
				if ( arc != null ) result.Add( arc );
			}
		}

		return result;
	}

	IPakArchive GetOrOpenIpak( string name )
	{
		lock ( _lock )
		{
			if ( _openIpaks.TryGetValue( name, out var existing ) )
				return existing;
		}

		if ( !_ipakPaths.TryGetValue( name, out var relPath ) )
			return null;

		try
		{
			var stream = _fs.OpenRead( relPath );
			var arc = IPakArchive.Open( name, stream );
			lock ( _lock )
				_openIpaks[name] = arc;
			return arc;
		}
		catch ( Exception ex )
		{
			Log.Warning( $"[BO2] Failed to open IPAK '{name}': {ex.Message}" );
			return null;
		}
	}

	/// <summary>
	/// Returns open sound banks for playback (common root + mp/zm common + english voice banks).
	/// </summary>
	public List<SoundBankFile> GetCoreSoundBanks()
	{
		string[] preferred =
		[
			"cmn_root.all.sabl",
			"cmn_root.all.sabs",
			"mpl_common.all.sabl",
			"mpl_common.all.sabs",
			"zmb_common.all.sabl",
			"zmb_common.all.sabs",
			"zmb_transit.all.sabl",
			"zmb_transit.all.sabs",
			"mpl_code_post_gfx.all.sabl",
			"mpl_code_post_gfx.english.sabs",
			"cmn_root.english.sabs",
		];

		var list = new List<SoundBankFile>();
		foreach ( var name in preferred )
		{
			var bank = GetOrOpenSoundBank( name );
			if ( bank != null ) list.Add( bank );
		}
		return list;
	}

	SoundBankFile GetOrOpenSoundBank( string fileName )
	{
		lock ( _lock )
		{
			if ( _openBanks.TryGetValue( fileName, out var existing ) )
				return existing;
		}

		if ( !_soundBankPaths.TryGetValue( fileName, out var relPath ) )
			return null;

		try
		{
			var stream = _fs.OpenRead( relPath );
			var bank = SoundBankFile.Open( fileName, stream );
			lock ( _lock )
				_openBanks[fileName] = bank;
			return bank;
		}
		catch
		{
			return null;
		}
	}

	/// <summary>
	/// Loads a BO2 <c>XModel</c> from a specific zone (or searches common MP/ZM/Faction zones).
	/// </summary>
	public Model LoadModel( string modelName, string preferredZone = null, bool withCollision = true, bool forceSkinned = false )
	{
		if ( string.IsNullOrEmpty( modelName ) ) return null;

		var zonesToCheck = new List<string>();
		if ( !string.IsNullOrEmpty( preferredZone ) ) zonesToCheck.Add( preferredZone );
		zonesToCheck.AddRange( ["common_mp", "zm_transit", "so_zsurvival_zm_transit", "faction_seals_mp", "faction_fbi_mp", "faction_isa_mp", "faction_pmc_mp", "faction_pla_mp", "faction_cd_mp", "common_zm", "common"] );

		foreach ( var z in zonesToCheck.Distinct( StringComparer.OrdinalIgnoreCase ) )
		{
			var mem = GetOrLoadZone( z );
			if ( mem == null ) continue;

			if ( TryFindAsset( mem, T6AssetType.XModel, modelName, out var ptr ) )
			{
				var ipaks = GetIpaksForZone( z );
				var model = Models.LoadModel( mem, ptr, ipaks, withCollision, forceSkinned );
				if ( model != null ) return model;
			}
		}

		return null;
	}

	public T6ModelLoader.ParsedModel GetParsedModel( string modelName, string preferredZone = null )
	{
		if ( Models.TryGetParsed( modelName, out var cached ) )
			return cached;

		LoadModel( modelName, preferredZone, withCollision: false, forceSkinned: true );
		Models.TryGetParsed( modelName, out cached );
		return cached;
	}

	/// <summary>
	/// Loads and caches a decoded T6 <c>XAnimParts</c> clip by name across core zones.
	/// </summary>
	public T6AnimClip LoadAnim( string animName, string preferredZone = null )
	{
		if ( string.IsNullOrEmpty( animName ) ) return null;

		lock ( _lock )
		{
			if ( _animCache.TryGetValue( animName, out var cached ) )
				return cached;
		}

		var zonesToCheck = new List<string>();
		if ( !string.IsNullOrEmpty( preferredZone ) ) zonesToCheck.Add( preferredZone );
		zonesToCheck.AddRange( ["common_mp", "so_zsurvival_zm_transit", "zm_transit", "common_zm", "common"] );

		foreach ( var z in zonesToCheck.Distinct( StringComparer.OrdinalIgnoreCase ) )
		{
			var mem = GetOrLoadZone( z );
			if ( mem == null ) continue;

			if ( TryFindAsset( mem, T6AssetType.XAnimParts, animName, out var ptr ) )
			{
				var clip = T6AnimDecoder.Decode( mem, ptr );
				if ( clip != null )
				{
					lock ( _lock )
						_animCache[animName] = clip;
					return clip;
				}
			}
		}

		return null;
	}

	/// <summary>
	/// Ensures core MP &amp; ZM sound alias tables are indexed and plays a BO2 sound alias.
	/// </summary>
	public SoundHandle PlaySound( string aliasName, Vector3 worldPos, float volumeScale = 1f, bool spatial = true )
	{
		if ( string.IsNullOrEmpty( aliasName ) ) return null;

		if ( !Sounds.TryGetAlias( aliasName, out _ ) )
		{
			GetOrLoadZone( "common_mp" );
			if ( !Sounds.TryGetAlias( aliasName, out _ ) )
				GetOrLoadZone( "zm_transit" );
		}

		return Sounds.PlayAlias( aliasName, worldPos, GetCoreSoundBanks(), volumeScale, spatial );
	}

	/// <summary>
	/// Plays the first matching sound alias containing <paramref name="keyword"/> (fallback for weapon fire / zombie audio).
	/// </summary>
	public SoundHandle PlaySoundMatching( string exactAlias, string fallbackKeyword, Vector3 worldPos, float volumeScale = 1f, bool spatial = true )
	{
		var h = PlaySound( exactAlias, worldPos, volumeScale, spatial );
		if ( h != null ) return h;

		if ( !string.IsNullOrEmpty( fallbackKeyword ) )
		{
			var match = Sounds.SearchAliases( fallbackKeyword ).FirstOrDefault();
			if ( match != null )
				return Sounds.PlayAlias( match.AliasName, worldPos, GetCoreSoundBanks(), volumeScale, spatial );
		}

		return null;
	}

	static bool TryFindAsset( ZoneMemory mem, int assetType, string name, out ZonePtr ptr )
	{
		if ( mem.TryGetAsset( assetType, name, out ptr ) )
			return true;
		if ( !name.StartsWith( ',' ) && mem.TryGetAsset( assetType, "," + name, out ptr ) )
			return true;
		if ( name.StartsWith( ',' ) && mem.TryGetAsset( assetType, name[1..], out ptr ) )
			return true;
		ptr = ZonePtr.Null;
		return false;
	}

	public void Dispose()
	{
		lock ( _lock )
		{
			foreach ( var ipak in _openIpaks.Values ) ipak.Dispose();
			foreach ( var bank in _openBanks.Values ) bank.Dispose();
			_openIpaks.Clear();
			_openBanks.Clear();
			_loadedZones.Clear();
			_animCache.Clear();
		}
		Textures.Clear();
		Materials.Clear();
		Models.Clear();
		Sounds.Clear();
	}
}
