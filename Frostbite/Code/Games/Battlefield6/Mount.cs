namespace Frostbite.Battlefield6;

public sealed class Mount : GameMount
{
	public override string Ident => "bf6";
	public override string Title => "Battlefield 6";
	public override long? SteamAppId => 2807960;

	internal override bool IsCharacterModel( string name ) =>
		name.StartsWith( "characters/", StringComparison.OrdinalIgnoreCase ) ||
		name.Contains( "/characters/", StringComparison.OrdinalIgnoreCase );

	internal override Material CreateMaterial( string path, ResolvedMaterialData data ) =>
		Bf6Material.Create( this, path, data );

	internal override void OnMountExtras( MountContext context, HashSet<string> usedPaths )
	{
		// Auto-discover Battlefield 6 multiplayer & campaign levels
		var registered = new HashSet<string>( StringComparer.OrdinalIgnoreCase );
		foreach ( var sb in Data.Layout.Superbundles )
		{
			int levelsIdx = sb.IndexOf( "/levels/", StringComparison.OrdinalIgnoreCase );
			if ( levelsIdx < 0 ) continue;
			var parts = sb[(levelsIdx + "/levels/".Length)..].Split( '/', StringSplitOptions.RemoveEmptyEntries );
			if ( parts.Length == 0 ) continue;
			var mapId = parts[^1];
			if ( !mapId.StartsWith( "mp_", StringComparison.OrdinalIgnoreCase ) &&
				!mapId.StartsWith( "sp_", StringComparison.OrdinalIgnoreCase ) )
				continue;
			if ( !registered.Add( mapId ) ) continue;

			// Find matching EBX level prefix
			var levelPrefix = $"levels/{mapId}";
			if ( !Data.AllEbx().Any( e => e.Name.StartsWith( levelPrefix + "/", StringComparison.OrdinalIgnoreCase ) ) )
			{
				// Check nested level path like glaciermp/levels/mp_firestorm
				var sample = Data.AllEbx().FirstOrDefault( e =>
					e.Name.Contains( $"/levels/{mapId}/", StringComparison.OrdinalIgnoreCase ) );
				if ( sample is null ) continue;
				int end = sample.Name.IndexOf( $"/{mapId}/", StringComparison.OrdinalIgnoreCase );
				levelPrefix = sample.Name[..(end + mapId.Length + 1)];
			}

			var pretty = FormatMapTitle( mapId );
			var path = MakeUniquePath( usedPaths, "maps", mapId );
			context.Add( ResourceType.Scene, path, new MapLoader( levelPrefix, pretty ) );
		}
	}

	static string FormatMapTitle( string mapId )
	{
		var raw = mapId;
		if ( raw.StartsWith( "mp_", StringComparison.OrdinalIgnoreCase ) ||
			raw.StartsWith( "sp_", StringComparison.OrdinalIgnoreCase ) )
			raw = raw[3..];
		var words = raw.Split( '_', StringSplitOptions.RemoveEmptyEntries );
		return string.Join( ' ', words.Select( w => char.ToUpperInvariant( w[0] ) + w[1..] ) );
	}
}
