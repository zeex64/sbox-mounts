using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace Frostbite;

/// <summary>Manages Frostbite TOC/CAS archives, indexed EBX/Resource/Chunk entries, and cached disk index.</summary>
internal sealed class FrostbiteData : IDisposable
{
	const int CacheVersion = 2;

	public BaseFileSystem Files { get; }
	public GameLayout Layout { get; }

	public List<NativeBundle> Bundles { get; } = [];
	public List<NativeAsset> Assets { get; } = [];

	readonly Dictionary<string, int> ebxIndex = new( StringComparer.OrdinalIgnoreCase );
	readonly Dictionary<string, int> resourceNameIndex = new( StringComparer.OrdinalIgnoreCase );
	readonly Dictionary<ulong, int> resourceIdIndex = [];
	readonly Dictionary<uint, List<int>> resourceTypeIndex = [];
	readonly Dictionary<Guid, int> chunkIndex = [];
	readonly Dictionary<string, int> bundleNameIndex = new( StringComparer.OrdinalIgnoreCase );

	readonly ConcurrentDictionary<string, Stream> openStreams = new( StringComparer.OrdinalIgnoreCase );

	public FrostbiteData( BaseFileSystem files, string mountIdent )
	{
		Files = files;
		Layout = GameLayout.Read( files, includePatch: true );
		LoadOrBuildIndex( mountIdent );
	}

	public NativeAsset FindEbx( string name ) =>
		name is not null && ebxIndex.TryGetValue( name, out int idx ) ? Assets[idx] : null;

	public NativeAsset FindResource( string name ) =>
		name is not null && resourceNameIndex.TryGetValue( name, out int idx ) ? Assets[idx] : null;

	public NativeAsset FindResource( ulong resourceId ) =>
		resourceId != 0 && resourceIdIndex.TryGetValue( resourceId, out int idx ) ? Assets[idx] : null;

	public NativeAsset FindChunk( Guid guid ) =>
		guid != Guid.Empty && chunkIndex.TryGetValue( guid, out int idx ) ? Assets[idx] : null;

	public IReadOnlyList<int> GetResourcesByType( uint resourceType ) =>
		resourceTypeIndex.TryGetValue( resourceType, out var list ) ? list : [];

	public IEnumerable<NativeAsset> AllEbx() =>
		ebxIndex.Values.Select( i => Assets[i] );

	public IEnumerable<NativeAsset> AllResourcesOfType( uint resourceType ) =>
		GetResourcesByType( resourceType ).Select( i => Assets[i] );

	internal int AddOrReplaceBundle( string name, int superbundle, bool overlay )
	{
		if ( bundleNameIndex.TryGetValue( name, out int existing ) )
		{
			if ( overlay )
			{
				Bundles[existing] = new NativeBundle { Name = name, Superbundle = superbundle };
			}
			return existing;
		}
		int idx = Bundles.Count;
		Bundles.Add( new NativeBundle { Name = name, Superbundle = superbundle } );
		bundleNameIndex[name] = idx;
		return idx;
	}

	internal int MergeAsset( NativeAsset asset, int bundleIndex, bool overlay )
	{
		int idx;
		bool exists = asset.Kind switch
		{
			AssetKind.Ebx => ebxIndex.TryGetValue( asset.Name, out idx ),
			AssetKind.Resource => resourceNameIndex.TryGetValue( asset.Name, out idx ),
			AssetKind.Chunk => chunkIndex.TryGetValue( asset.Guid, out idx ),
			_ => (idx = -1) >= 0
		};

		if ( !exists )
		{
			idx = Assets.Count;
			if ( bundleIndex >= 0 ) asset.Bundles.Add( bundleIndex );
			Assets.Add( asset );

			switch ( asset.Kind )
			{
				case AssetKind.Ebx:
					ebxIndex[asset.Name] = idx;
					break;
				case AssetKind.Resource:
					resourceNameIndex[asset.Name] = idx;
					if ( asset.ResourceId != 0 ) resourceIdIndex[asset.ResourceId] = idx;
					if ( !resourceTypeIndex.TryGetValue( asset.ResourceType, out var list ) )
						resourceTypeIndex[asset.ResourceType] = list = [];
					list.Add( idx );
					break;
				case AssetKind.Chunk:
					chunkIndex[asset.Guid] = idx;
					break;
			}
			return idx;
		}

		var existing = Assets[idx];
		if ( overlay )
		{
			var prevBundles = existing.Bundles;
			Assets[idx] = asset;
			foreach ( var b in prevBundles )
				if ( !asset.Bundles.Contains( b ) )
					asset.Bundles.Add( b );
			existing = asset;
			if ( asset.Kind == AssetKind.Resource && asset.ResourceId != 0 )
				resourceIdIndex[asset.ResourceId] = idx;
		}
		else
		{
			if ( existing.OriginalSize == 0 ) existing.OriginalSize = asset.OriginalSize;
			if ( existing.LogicalSize == 0 ) existing.LogicalSize = asset.LogicalSize;
			if ( existing.Location.Size == 0 && asset.Location.Size != 0 ) existing.Location = asset.Location;
			if ( existing.ResourceMeta is null && asset.ResourceMeta is not null ) existing.ResourceMeta = asset.ResourceMeta;
		}

		if ( bundleIndex >= 0 && !existing.Bundles.Contains( bundleIndex ) )
			existing.Bundles.Add( bundleIndex );

		return idx;
	}

	public byte[] ReadSegment( string path, long offset, int size )
	{
		if ( size <= 0 ) return [];
		var stream = openStreams.GetOrAdd( path, p => Files.OpenRead( p ) );
		var buffer = new byte[size];
		lock ( stream )
		{
			stream.Position = offset;
			stream.ReadExactly( buffer );
		}
		return buffer;
	}

	public byte[] ReadCasRaw( CasLocation location )
	{
		var path = Layout.CasPath( location.InstallChunk, location.Archive, location.Patch );
		return ReadSegment( path, location.Offset, (int)location.Size );
	}

	public byte[] ReadAsset( NativeAsset asset )
	{
		var raw = ReadCasRaw( asset.Location );
		if ( asset.HasDelta )
		{
			var deltaRaw = ReadCasRaw( asset.DeltaLocation );
			return CasCodec.ApplyDelta( raw, deltaRaw );
		}
		return CasCodec.Decode( raw, (int)Math.Min( asset.OriginalSize, 64 * 1024 * 1024 ) );
	}

	string ComputeCacheKey( string mountIdent )
	{
		var sb = new StringBuilder();
		sb.Append( $"frostbite:{mountIdent}:v{CacheVersion}:head={Layout.Head}:" );
		foreach ( var superbundle in Layout.Superbundles )
		{
			foreach ( var root in Layout.DataRoots.Concat( Layout.PatchRoots ) )
			{
				var path = $"{root}/{superbundle}.toc";
				if ( Files.FileExists( path ) )
					sb.Append( $"{path}={Files.FileSize( path )};" );
			}
		}
		var hash = Convert.ToHexString( SHA256.HashData( Encoding.UTF8.GetBytes( sb.ToString() ) ) );
		return $"frostbite:{mountIdent}:v{CacheVersion}:{hash}";
	}

	void LoadOrBuildIndex( string mountIdent )
	{
		var key = ComputeCacheKey( mountIdent );
		if ( TryReadCache( key ) ) return;

		for ( int i = 0; i < Layout.Superbundles.Count; i++ )
		{
			var sb = Layout.Superbundles[i];
			foreach ( var root in Layout.DataRoots )
			{
				var dataPath = $"{root}/{sb}.toc";
				if ( Files.FileExists( dataPath ) )
				{
					try { TocReader.ProcessToc( this, i, dataPath, overlay: false ); }
					catch ( Exception ex ) { Log.Warning( $"Frostbite: failed to index {dataPath}: {ex.Message}" ); }
				}
			}
			foreach ( var root in Layout.PatchRoots )
			{
				var patchPath = $"{root}/{sb}.toc";
				if ( Files.FileExists( patchPath ) )
				{
					try { TocReader.ProcessToc( this, i, patchPath, overlay: true ); }
					catch ( Exception ex ) { Log.Warning( $"Frostbite: failed to index {patchPath}: {ex.Message}" ); }
				}
			}
		}

		TryWriteCache( key );
	}

	bool TryReadCache( string key )
	{
		try
		{
			if ( !FileSystem.Cache.TryGet( key, out var bytes ) ) return false;
			using var ms = new MemoryStream( bytes, writable: false );
			using var reader = new BinaryReader( ms, Encoding.UTF8 );

			int version = reader.ReadInt32();
			if ( version != CacheVersion ) return false;

			int bundleCount = reader.ReadInt32();
			Bundles.Capacity = bundleCount;
			for ( int i = 0; i < bundleCount; i++ )
			{
				var name = reader.ReadString();
				int sb = reader.ReadInt32();
				int count = reader.ReadInt32();
				var bundle = new NativeBundle { Name = name, Superbundle = sb };
				bundle.AssetIndices.Capacity = count;
				for ( int j = 0; j < count; j++ ) bundle.AssetIndices.Add( reader.ReadInt32() );
				Bundles.Add( bundle );
				bundleNameIndex[name] = i;
			}

			int assetCount = reader.ReadInt32();
			Assets.Capacity = assetCount;
			for ( int i = 0; i < assetCount; i++ )
			{
				var kind = (AssetKind)reader.ReadByte();
				var asset = new NativeAsset { Kind = kind };
				if ( kind == AssetKind.Chunk )
				{
					asset.Guid = new Guid( reader.ReadBytes( 16 ) );
					asset.Name = asset.Guid.ToString( "D" );
					asset.LogicalOffset = reader.ReadUInt32();
					asset.LogicalSize = reader.ReadUInt32();
				}
				else
				{
					asset.Name = reader.ReadString();
					asset.OriginalSize = reader.ReadUInt64();
					if ( kind == AssetKind.Resource )
					{
						asset.ResourceId = reader.ReadUInt64();
						asset.ResourceType = reader.ReadUInt32();
						int metaLen = reader.ReadByte();
						asset.ResourceMeta = metaLen > 0 ? reader.ReadBytes( metaLen ) : null;
					}
				}

				bool patch = reader.ReadBoolean();
				uint installChunk = reader.ReadUInt32();
				ushort archive = reader.ReadUInt16();
				uint offset = reader.ReadUInt32();
				uint size = reader.ReadUInt32();
				asset.Location = new CasLocation( patch, installChunk, archive, offset, size );

				asset.HasDelta = reader.ReadBoolean();
				if ( asset.HasDelta )
				{
					bool dPatch = reader.ReadBoolean();
					uint dChunk = reader.ReadUInt32();
					ushort dArchive = reader.ReadUInt16();
					uint dOffset = reader.ReadUInt32();
					uint dSize = reader.ReadUInt32();
					asset.DeltaLocation = new CasLocation( dPatch, dChunk, dArchive, dOffset, dSize );
				}

				int bCount = reader.ReadInt32();
				for ( int j = 0; j < bCount; j++ ) asset.Bundles.Add( reader.ReadInt32() );

				Assets.Add( asset );
				switch ( kind )
				{
					case AssetKind.Ebx:
						ebxIndex[asset.Name] = i;
						break;
					case AssetKind.Resource:
						resourceNameIndex[asset.Name] = i;
						if ( asset.ResourceId != 0 ) resourceIdIndex[asset.ResourceId] = i;
						if ( !resourceTypeIndex.TryGetValue( asset.ResourceType, out var list ) )
							resourceTypeIndex[asset.ResourceType] = list = [];
						list.Add( i );
						break;
					case AssetKind.Chunk:
						chunkIndex[asset.Guid] = i;
						break;
				}
			}

			return Assets.Count > 0;
		}
		catch ( Exception ex )
		{
			Log.Trace( $"Frostbite cache read skipped: {ex.Message}" );
			Bundles.Clear();
			Assets.Clear();
			ebxIndex.Clear();
			resourceNameIndex.Clear();
			resourceIdIndex.Clear();
			resourceTypeIndex.Clear();
			chunkIndex.Clear();
			bundleNameIndex.Clear();
			return false;
		}
	}

	void TryWriteCache( string key )
	{
		try
		{
			using var ms = new MemoryStream();
			using var writer = new BinaryWriter( ms, Encoding.UTF8 );
			writer.Write( CacheVersion );

			writer.Write( Bundles.Count );
			foreach ( var bundle in Bundles )
			{
				writer.Write( bundle.Name );
				writer.Write( bundle.Superbundle );
				writer.Write( bundle.AssetIndices.Count );
				foreach ( var idx in bundle.AssetIndices ) writer.Write( idx );
			}

			writer.Write( Assets.Count );
			foreach ( var asset in Assets )
			{
				writer.Write( (byte)asset.Kind );
				if ( asset.Kind == AssetKind.Chunk )
				{
					writer.Write( asset.Guid.ToByteArray() );
					writer.Write( asset.LogicalOffset );
					writer.Write( asset.LogicalSize );
				}
				else
				{
					writer.Write( asset.Name );
					writer.Write( asset.OriginalSize );
					if ( asset.Kind == AssetKind.Resource )
					{
						writer.Write( asset.ResourceId );
						writer.Write( asset.ResourceType );
						byte metaLen = (byte)(asset.ResourceMeta?.Length ?? 0);
						writer.Write( metaLen );
						if ( metaLen > 0 ) writer.Write( asset.ResourceMeta );
					}
				}

				writer.Write( asset.Location.Patch );
				writer.Write( asset.Location.InstallChunk );
				writer.Write( asset.Location.Archive );
				writer.Write( asset.Location.Offset );
				writer.Write( asset.Location.Size );

				writer.Write( asset.HasDelta );
				if ( asset.HasDelta )
				{
					writer.Write( asset.DeltaLocation.Patch );
					writer.Write( asset.DeltaLocation.InstallChunk );
					writer.Write( asset.DeltaLocation.Archive );
					writer.Write( asset.DeltaLocation.Offset );
					writer.Write( asset.DeltaLocation.Size );
				}

				writer.Write( asset.Bundles.Count );
				foreach ( var b in asset.Bundles ) writer.Write( b );
			}

			FileSystem.Cache.Set( key, ms.ToArray() );
		}
		catch ( Exception ex )
		{
			Log.Trace( $"Frostbite cache write skipped: {ex.Message}" );
		}
	}

	public void Dispose()
	{
		foreach ( var stream in openStreams.Values )
		{
			try { stream.Dispose(); } catch { }
		}
		openStreams.Clear();
	}
}
