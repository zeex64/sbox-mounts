namespace Frostbite;

internal sealed record InstallChunk( Guid Id, string Name, uint PersistentIndex, bool AlwaysInstalled, List<string> Superbundles );

internal sealed class GameLayout
{
	public uint Head { get; set; }
	public bool PersistentCatalogs { get; set; }
	public List<string> Superbundles { get; } = [];
	public List<InstallChunk> InstallChunks { get; } = [];
	public Dictionary<uint, int> PersistentCatalogMap { get; } = [];
	public List<string> DataRoots { get; } = ["Data"];
	public List<string> PatchRoots { get; } = ["Patch"];
	public bool HasClassicCatalogs => classicSha1Locations.Count > 0;

	readonly Dictionary<(uint Catalog, ushort Cas, bool Patch), string> resolvedCasPaths = [];
	readonly Dictionary<string, CasLocation> classicSha1Locations = new( StringComparer.Ordinal );
	readonly Dictionary<string, (CasLocation Base, CasLocation Delta)> classicSha1Deltas = new( StringComparer.Ordinal );
	BaseFileSystem files;

	public bool TryResolveClassicSha1( byte[] sha1, out CasLocation location, out CasLocation? deltaLocation )
	{
		deltaLocation = null;
		if ( sha1 is null || sha1.Length != 20 ) { location = default; return false; }
		var key = Convert.ToHexString( sha1 );
		if ( classicSha1Deltas.TryGetValue( key, out var d ) )
		{
			location = d.Base;
			deltaLocation = d.Delta;
			return true;
		}
		return classicSha1Locations.TryGetValue( key, out location );
	}

	public string CasPath( uint persistentIndex, ushort casIndex, bool patch )
	{
		if ( !PersistentCatalogMap.TryGetValue( persistentIndex, out int idx ) )
			throw new KeyNotFoundException( $"Unknown Frostbite persistent catalog {persistentIndex}." );

		var key = (persistentIndex, casIndex, patch);
		lock ( resolvedCasPaths )
		{
			if ( resolvedCasPaths.TryGetValue( key, out var cached ) ) return cached;
		}

		var chunk = InstallChunks[idx];
		var primaryRoots = patch ? PatchRoots : DataRoots;
		var fallbackRoots = patch ? DataRoots : PatchRoots;
		string found = null;

		foreach ( var root in primaryRoots )
		{
			var candidate = $"{root}/Win32/{chunk.Name}/cas_{casIndex:D2}.cas";
			if ( files is null || files.FileExists( candidate ) ) { found = candidate; break; }
		}
		if ( found is null && files is not null )
		{
			foreach ( var root in fallbackRoots )
			{
				var candidate = $"{root}/Win32/{chunk.Name}/cas_{casIndex:D2}.cas";
				if ( files.FileExists( candidate ) ) { found = candidate; break; }
			}
		}

		found ??= $"{(patch ? "Patch" : "Data")}/Win32/{chunk.Name}/cas_{casIndex:D2}.cas";
		lock ( resolvedCasPaths ) resolvedCasPaths[key] = found;
		return found;
	}

	public static GameLayout Read( BaseFileSystem files, bool includePatch = true )
	{
		var layout = new GameLayout { files = files };

		// Discover DLC roots under Update/*/Data and Update/*/Patch (used by Battlefield 6, etc.)
		if ( files.DirectoryExists( "Update" ) )
		{
			foreach ( var dlc in files.FindDirectory( "Update" ).OrderBy( d => d, StringComparer.OrdinalIgnoreCase ) )
			{
				var dRoot = $"Update/{dlc}/Data";
				if ( files.DirectoryExists( dRoot ) ) layout.DataRoots.Add( dRoot );
				var pRoot = $"Update/{dlc}/Patch";
				if ( files.DirectoryExists( pRoot ) ) layout.PatchRoots.Add( pRoot );
			}
		}

		void Ingest( string path, bool primary )
		{
			if ( !files.FileExists( path ) ) return;
			var bytes = files.ReadAllBytes( path );
			var doc = DbCodec.Read( bytes );
			if ( doc is null ) throw new InvalidDataException( $"Failed to parse Frostbite layout '{path}'." );

			if ( primary ) layout.Head = doc.GetUInt32( "head" );
			if ( doc.Find( "layeredInstallChunkFiles" ) is not null || doc.Find( "unlayeredInstallChunkFiles" ) is not null )
				layout.PersistentCatalogs = true;

			if ( doc.GetList( "superBundles" ) is { } sbs )
			{
				foreach ( var entry in sbs.OfType<DbObject>() )
				{
					var name = entry.GetString( "name" )?.ToLowerInvariant();
					if ( !string.IsNullOrEmpty( name ) && !layout.Superbundles.Contains( name ) )
						layout.Superbundles.Add( name );
				}
			}

			var manifest = doc.GetObject( "installManifest" );
			var chunks = manifest?.GetList( "installChunks" );
			if ( chunks is null ) return;

			foreach ( var entry in chunks.OfType<DbObject>() )
			{
				if ( entry.GetBool( "testDLC" ) ) continue;
				var id = entry.GetGuid( "id" );
				var name = entry.GetString( "name" ) ?? string.Empty;
				bool hasPersistent = entry.Find( "persistentIndex" ) is not null;
				var persistentIndex = hasPersistent ? entry.GetUInt32( "persistentIndex" ) : (uint)layout.InstallChunks.Count;
				var alwaysInstalled = entry.GetBool( "alwaysInstalled" );
				var sbList = new List<string>();
				if ( entry.GetList( "superbundles" ) is { } chunkSbs )
				{
					foreach ( var val in chunkSbs.OfType<string>() )
						sbList.Add( val.ToLowerInvariant() );
				}

				int existingIndex = layout.InstallChunks.FindIndex( c => c.Name == name );
				if ( existingIndex < 0 )
				{
					existingIndex = layout.InstallChunks.Count;
					if ( !hasPersistent ) persistentIndex = (uint)existingIndex;
					layout.InstallChunks.Add( new InstallChunk( id, name, persistentIndex, alwaysInstalled, sbList ) );
				}
				else
				{
					if ( !hasPersistent ) persistentIndex = layout.InstallChunks[existingIndex].PersistentIndex;
					var target = layout.InstallChunks[existingIndex];
					foreach ( var sb in sbList )
						if ( !target.Superbundles.Contains( sb ) )
							target.Superbundles.Add( sb );
				}
				layout.PersistentCatalogMap[persistentIndex] = existingIndex;
			}
		}

		Ingest( "Data/layout.toc", true );
		if ( includePatch ) Ingest( "Patch/layout.toc", true );

		// Load Classic Frostbite 3 cas.cat catalogs (Mirror's Edge Catalyst, SWBF, BF1, etc.)
		layout.LoadClassicCatalogs( includePatch );
		return layout;
	}

	void LoadClassicCatalogs( bool includePatch )
	{
		if ( files is null || InstallChunks.Count == 0 ) return;

		// Pass 1: Load all base Data/*/cas.cat entries first
		var pendingPatches = new List<(string Target, string Base, string Delta)>();
		void ReadCat( string catPath, uint chunkIdx, bool isPatch )
		{
			if ( !files.FileExists( catPath ) ) return;
			ReadOnlySpan<byte> bytes;
			try { bytes = files.ReadAllBytes( catPath ); } catch { return; }
			int off = 0;
			if ( bytes.Length >= 0x22C )
			{
				uint magic = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( 0, 4 ) );
				if ( magic is 0x01CED100 or 0x03CED100 ) off = 0x22C;
			}
			if ( off + 24 > bytes.Length ) return;
			// Verify "NyanNyanNyanNyan"
			if ( bytes[off] != (byte)'N' || bytes[off + 1] != (byte)'y' || bytes[off + 2] != (byte)'a' || bytes[off + 3] != (byte)'n' )
				return;

			int pos = off + 16;
			uint entryCount = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( pos, 4 ) );
			uint patchCount = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( pos + 4, 4 ) );
			pos += 8;

			for ( uint i = 0; i < entryCount && pos + 36 <= bytes.Length; i++ )
			{
				var sha = Convert.ToHexString( bytes.Slice( pos, 20 ) );
				uint casOff = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( pos + 20, 4 ) );
				uint casSz = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( pos + 24, 4 ) );
				uint casIdx = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( pos + 32, 4 ) );
				classicSha1Locations[sha] = new CasLocation( isPatch, chunkIdx, (ushort)casIdx, casOff, casSz );
				pos += 36;
			}

			for ( uint i = 0; i < patchCount && pos + 60 <= bytes.Length; i++ )
			{
				var targetSha = Convert.ToHexString( bytes.Slice( pos, 20 ) );
				var baseSha = Convert.ToHexString( bytes.Slice( pos + 20, 20 ) );
				var deltaSha = Convert.ToHexString( bytes.Slice( pos + 40, 20 ) );
				pendingPatches.Add( (targetSha, baseSha, deltaSha) );
				pos += 60;
			}
		}

		for ( int i = 0; i < InstallChunks.Count; i++ )
		{
			var c = InstallChunks[i];
			foreach ( var root in DataRoots )
				ReadCat( $"{root}/Win32/{c.Name}/cas.cat", c.PersistentIndex, isPatch: false );
		}
		if ( includePatch )
		{
			for ( int i = 0; i < InstallChunks.Count; i++ )
			{
				var c = InstallChunks[i];
				foreach ( var root in PatchRoots )
					ReadCat( $"{root}/Win32/{c.Name}/cas.cat", c.PersistentIndex, isPatch: true );
			}
		}

		foreach ( var (target, baseSha, deltaSha) in pendingPatches )
		{
			if ( classicSha1Locations.TryGetValue( baseSha, out var baseLoc ) &&
				classicSha1Locations.TryGetValue( deltaSha, out var deltaLoc ) )
			{
				classicSha1Deltas[target] = (baseLoc, deltaLoc);
			}
		}
	}
}

internal readonly record struct CasLocation( bool Patch, uint InstallChunk, ushort Archive, uint Offset, uint Size );

internal enum AssetKind : byte
{
	Ebx = 0,
	Resource = 1,
	Chunk = 2
}

internal sealed class NativeAsset
{
	public AssetKind Kind;
	public string Name;
	public Guid Guid;
	public ulong ResourceId;
	public uint ResourceType;
	public byte[] ResourceMeta;
	public ulong OriginalSize;
	public uint LogicalOffset;
	public uint LogicalSize;
	public CasLocation Location;
	public bool HasDelta;
	public CasLocation DeltaLocation;
	public List<int> Bundles { get; } = [];
}

internal sealed class NativeBundle
{
	public string Name;
	public int Superbundle;
	public List<int> AssetIndices { get; } = [];
}

/// <summary>Parses Frostbite binary TOC files, Huffman-compressed bundle names, bundle wrappers, and binary superbundles.</summary>
internal static class TocReader
{
	const uint StandardMagic = 0xED1CEDB8;
	const uint FifaMagic = 0xC3889333;
	const uint Salt = 0x7065636E;

	sealed class HuffmanDecoder
	{
		readonly struct Node( uint value, int left = -1, int right = -1 )
		{
			public readonly uint Value = value;
			public readonly int Left = left;
			public readonly int Right = right;
			public bool IsLeaf => Left < 0 && Right < 0;
		}

		readonly List<Node> nodes = [];
		int[] words = [];
		int root = -1;

		public void ReadData( ref BinaryReaderEx reader, int count )
		{
			words = new int[count];
			for ( int i = 0; i < count; i++ ) words[i] = reader.I32( bigEndian: true );
		}

		public void ReadTable( ref BinaryReaderEx reader, int count )
		{
			var byValue = new Dictionary<uint, int>( count );
			int left = -1;
			uint nodeValue = 0;
			for ( int i = 0; i < count; i++ )
			{
				uint value = reader.U32( bigEndian: true );
				if ( !byValue.TryGetValue( value, out int node ) )
				{
					node = nodes.Count;
					nodes.Add( new Node( value ) );
					byValue[value] = node;
				}

				if ( left < 0 )
				{
					left = node;
				}
				else
				{
					int parent = nodes.Count;
					nodes.Add( new Node( nodeValue, left, node ) );
					byValue.TryAdd( nodeValue, parent );
					nodeValue++;
					root = parent;
					left = -1;
				}
			}
		}

		public string Decode( int bitIndex )
		{
			if ( root < 0 || words.Length == 0 )
				throw new InvalidOperationException( "Huffman decoder not initialized." );

			var chars = new List<char>( 64 );
			while ( true )
			{
				int nodeIndex = root;
				while ( !nodes[nodeIndex].IsLeaf )
				{
					int wordIdx = bitIndex >> 5;
					if ( (uint)wordIdx >= (uint)words.Length )
						throw new EndOfStreamException( "Huffman name exceeds bitstream." );
					uint bit = ((uint)words[wordIdx] >> (bitIndex & 31)) & 1u;
					nodeIndex = bit == 0 ? nodes[nodeIndex].Left : nodes[nodeIndex].Right;
					bitIndex++;
				}
				char c = (char)(~nodes[nodeIndex].Value & 0xFF);
				if ( c == '\0' ) return new string( chars.ToArray() );
				chars.Add( c );
			}
		}
	}

	readonly record struct BundleSource( string Name, ulong Offset, uint Size, bool InlineData );

	static CasLocation ReadLocation( ref BinaryReaderEx reader, GameLayout layout )
	{
		reader.U8();
		bool patch = reader.U8() != 0;
		uint catalog;
		ushort cas;
		if ( layout.PersistentCatalogs )
		{
			catalog = reader.U32( bigEndian: true );
			reader.U8();
			cas = reader.U8();
		}
		else
		{
			catalog = reader.U8();
			cas = reader.U8();
		}
		return new CasLocation( patch, catalog, cas, 0, 0 );
	}

	static List<NativeAsset> ReadBinaryBundle( ReadOnlySpan<byte> data )
	{
		var header = new BinaryReaderEx( data );
		uint size = header.U32( bigEndian: true );
		uint magic = header.U32( bigEndian: true ) ^ Salt;
		bool bigEndian = true;
		if ( magic is not (StandardMagic or FifaMagic) )
		{
			header.Seek( 4 );
			magic = header.U32( bigEndian: false ) ^ Salt;
			bigEndian = false;
		}
		if ( magic is not (StandardMagic or FifaMagic) )
			throw new InvalidDataException( $"Unsupported Frostbite binary bundle magic 0x{magic:X8}." );

		uint totalCount = header.U32( bigEndian );
		uint ebxCount = header.U32( bigEndian );
		uint resCount = header.U32( bigEndian );
		uint chunkCount = header.U32( bigEndian );
		int stringsOffset = (int)header.U32( bigEndian ) - 0x20;
		header.U32( bigEndian ); // metaOffset
		header.U32( bigEndian ); // metaSize

		if ( size < 0x20 || (long)size + 4 > data.Length )
			throw new InvalidDataException( "Invalid binary bundle size." );

		var body = data.Slice( header.Position, (int)(size - 0x20) );
		var reader = new BinaryReaderEx( body );

		// Skip SHA1 table (20 bytes per entry)
		reader.Skip( (int)totalCount * 20 );

		var assets = new List<NativeAsset>( (int)totalCount );

		for ( uint i = 0; i < ebxCount; i++ )
		{
			int nameOffset = (int)reader.U32( bigEndian );
			uint originalSize = reader.U32( bigEndian );
			assets.Add( new NativeAsset
			{
				Kind = AssetKind.Ebx,
				Name = BinaryReaderEx.ReadCStringAt( body, stringsOffset + nameOffset ).ToLowerInvariant(),
				OriginalSize = originalSize
			} );
		}

		int resStart = assets.Count;
		for ( uint i = 0; i < resCount; i++ )
		{
			int nameOffset = (int)reader.U32( bigEndian );
			uint originalSize = reader.U32( bigEndian );
			assets.Add( new NativeAsset
			{
				Kind = AssetKind.Resource,
				Name = BinaryReaderEx.ReadCStringAt( body, stringsOffset + nameOffset ).ToLowerInvariant(),
				OriginalSize = originalSize
			} );
		}

		for ( int i = 0; i < resCount; i++ ) assets[resStart + i].ResourceType = reader.U32( bigEndian );
		for ( int i = 0; i < resCount; i++ ) assets[resStart + i].ResourceMeta = reader.Bytes( 16 );
		for ( int i = 0; i < resCount; i++ ) assets[resStart + i].ResourceId = reader.U64( bigEndian );

		for ( uint i = 0; i < chunkCount; i++ )
		{
			var guid = reader.ReadGuid( bigEndian );
			uint logicalOffset = reader.U32( bigEndian );
			uint logicalSize = reader.U32( bigEndian );
			assets.Add( new NativeAsset
			{
				Kind = AssetKind.Chunk,
				Guid = guid,
				Name = guid.ToString( "D" ),
				LogicalOffset = logicalOffset,
				LogicalSize = logicalSize,
				OriginalSize = (logicalOffset & 0xFFFFu) | logicalSize
			} );
		}

		return assets;
	}

	public static void ProcessToc( FrostbiteData data, int superbundleIndex, string tocPath, bool overlay )
	{
		if ( !data.Files.FileExists( tocPath ) ) return;
		var tocBytes = data.Files.ReadAllBytes( tocPath );
		var reader = new BinaryReaderEx( tocBytes );

		uint fileMagic = reader.U32();
		if ( fileMagic is 0x01CED100 or 0x03CED100 && reader.Length >= 0x22C )
			reader.Seek( 0x22C );
		else
			reader.Seek( 0 );

		int start = reader.Position;
		// Classic Frostbite 3 DbObject TOC (Mirror's Edge Catalyst, SWBF, BF1): starts with 0x82 (anonymous DbObject)
		if ( start < tocBytes.Length && tocBytes[start] == 0x82 )
		{
			ProcessClassicDbToc( data, superbundleIndex, tocPath, tocBytes.Slice( start ), overlay );
			return;
		}
		int bundleHashMapOffset = (int)reader.U32( true ) + start;
		int bundleDataOffset = (int)reader.U32( true ) + start;
		int bundleCount = reader.I32( true );
		int chunkHashMapOffset = (int)reader.U32( true ) + start;
		int chunkGuidOffset = (int)reader.U32( true ) + start;
		int chunkCount = reader.I32( true );
		reader.U32( true );
		reader.U32( true );
		int namesOffset = (int)reader.U32( true ) + start;
		int chunkDataOffset = (int)reader.U32( true ) + start;
		int dataCount = reader.I32( true );
		uint flags = reader.U32( true );
		bool compressedNames = (flags & 4u) != 0;

		HuffmanDecoder huffman = null;
		if ( compressedNames )
		{
			int namesCount = (int)reader.U32( true );
			int tableCount = (int)reader.U32( true );
			int tableOffset = (int)reader.U32( true ) + start;
			if ( bundleCount > 0 )
			{
				huffman = new HuffmanDecoder();
				reader.Seek( namesOffset );
				huffman.ReadData( ref reader, namesCount );
				reader.Seek( tableOffset );
				huffman.ReadTable( ref reader, tableCount );
			}
		}

		var sources = new List<BundleSource>( Math.Max( 0, bundleCount ) );
		if ( bundleCount > 0 )
		{
			reader.Seek( bundleDataOffset );
			for ( int i = 0; i < bundleCount; i++ )
			{
				int nameOffset = reader.I32( true );
				uint bundleSize = reader.U32( true );
				ulong bundleOffset = reader.U64( true );
				string name = compressedNames
					? huffman.Decode( nameOffset )
					: BinaryReaderEx.ReadCStringAt( tocBytes, namesOffset + nameOffset );

				if ( bundleSize != uint.MaxValue && bundleOffset != ulong.MaxValue )
				{
					sources.Add( new BundleSource(
						name.ToLowerInvariant(),
						bundleOffset,
						bundleSize & ~0xC0000000u,
						(bundleSize & 0xC0000000u) == 0x40000000u ) );
				}
			}
		}

		var fullChunkLocations = new Dictionary<Guid, CasLocation>();
		if ( chunkCount > 0 )
		{
			int stride = data.Layout.PersistentCatalogs ? 4 : 3;
			int locationCount = dataCount / stride;
			reader.Seek( chunkGuidOffset );
			var ids = new Guid[locationCount];
			for ( int i = 0; i < chunkCount; i++ )
			{
				var id = reader.ReadReversedGuid();
				int encoded = reader.I32( true );
				if ( encoded != -1 )
				{
					int locator = (int)((uint)encoded & 0xFFFFFFu) / stride;
					if ( (uint)locator < (uint)ids.Length ) ids[locator] = id;
				}
			}

			reader.Seek( chunkDataOffset );
			for ( int i = 0; i < locationCount; i++ )
			{
				var loc = ReadLocation( ref reader, data.Layout );
				uint offset = reader.U32( true );
				uint size = reader.U32( true );
				loc = loc with { Offset = offset, Size = size };

				var guid = ids[i];
				fullChunkLocations[guid] = loc;
				data.MergeAsset( new NativeAsset
				{
					Kind = AssetKind.Chunk,
					Guid = guid,
					Name = guid.ToString( "D" ),
					Location = loc
				}, -1, overlay );
			}
		}

		var sbPath = Path.ChangeExtension( tocPath, ".sb" );
		foreach ( var source in sources )
		{
			ReadOnlySpan<byte> sourceBytes;
			byte[] externalSource = null;
			if ( source.InlineData )
			{
				sourceBytes = tocBytes.Slice( start + (int)source.Offset, (int)source.Size );
			}
			else
			{
				externalSource = data.ReadSegment( sbPath, (long)source.Offset, (int)source.Size );
				sourceBytes = externalSource;
			}

			var wrapper = new BinaryReaderEx( sourceBytes );
			int binaryOffset = wrapper.I32( true );
			int binarySize = wrapper.I32( true );
			int locationOffset = (int)wrapper.U32( true );
			int totalCount = (int)wrapper.U32( true );
			int dataOffset = (int)wrapper.U32( true );
			wrapper.Skip( 12 );

			wrapper.Seek( locationOffset );
			var locationFlags = wrapper.Bytes( totalCount );

			wrapper.Seek( dataOffset );
			CasLocation currentLocation = default;
			int locationIndex = 0;
			ReadOnlySpan<byte> bundleBytes;
			byte[] externalBundle = null;

			if ( binaryOffset != 0 || binarySize != 0 )
			{
				bundleBytes = sourceBytes.Slice( binaryOffset, binarySize );
			}
			else
			{
				if ( locationFlags.Length > 0 && locationFlags[0] != 0 )
					currentLocation = ReadLocation( ref wrapper, data.Layout );
				uint offset = wrapper.U32( true );
				uint size = wrapper.U32( true );
				currentLocation = currentLocation with { Offset = offset, Size = size };
				externalBundle = data.ReadCasRaw( currentLocation );
				bundleBytes = externalBundle;
				locationIndex = 1;
			}

			var assets = ReadBinaryBundle( bundleBytes );
			int bundleIndex = data.AddOrReplaceBundle( source.Name, superbundleIndex, overlay );

			foreach ( var asset in assets )
			{
				if ( locationIndex < locationFlags.Length && locationFlags[locationIndex++] != 0 )
					currentLocation = ReadLocation( ref wrapper, data.Layout );
				uint offset = wrapper.U32( true );
				uint size = wrapper.U32( true );
				currentLocation = currentLocation with { Offset = offset, Size = size };
				asset.Location = currentLocation;

				// Preserve full TOC chunk location (highest mip payload) for texture chunks.
				if ( asset.Kind == AssetKind.Chunk && fullChunkLocations.TryGetValue( asset.Guid, out var fullLoc ) )
					asset.Location = fullLoc;

				int assetIndex = data.MergeAsset( asset, bundleIndex, overlay );
				data.Bundles[bundleIndex].AssetIndices.Add( assetIndex );
			}
		}
	}

	static void ProcessClassicDbToc( FrostbiteData data, int superbundleIndex, string tocPath, ReadOnlySpan<byte> payload, bool overlay )
	{
		var tocDoc = DbCodec.Read( payload );
		if ( tocDoc is null ) return;

		// 1. Index top-level chunks (e.g. chunks0.toc)
		if ( tocDoc.GetList( "chunks" ) is { } tocChunks )
		{
			foreach ( var entry in tocChunks.OfType<DbObject>() )
			{
				var id = entry.GetGuid( "id" );
				var sha1 = entry.Find( "sha1" ) as byte[];
				if ( id == Guid.Empty || sha1 is null ) continue;
				if ( !data.Layout.TryResolveClassicSha1( sha1, out var loc, out var deltaLoc ) ) continue;

				data.MergeAsset( new NativeAsset
				{
					Kind = AssetKind.Chunk,
					Guid = id,
					Name = id.ToString( "D" ),
					Location = loc,
					HasDelta = deltaLoc.HasValue,
					DeltaLocation = deltaLoc ?? default
				}, -1, overlay );
			}
		}

		// 2. Index bundles from companion .sb file
		var bundles = tocDoc.GetList( "bundles" );
		if ( bundles is null || bundles.Count == 0 ) return;

		var sbPath = Path.ChangeExtension( tocPath, ".sb" );
		if ( !data.Files.FileExists( sbPath ) ) return;

		foreach ( var bObj in bundles.OfType<DbObject>() )
		{
			if ( bObj.GetBool( "base" ) || bObj.GetBool( "delta" ) ) continue;
			var id = bObj.GetString( "id" )?.ToLowerInvariant();
			long offset = bObj.Find( "offset" ) is long ol ? ol : (bObj.Find( "offset" ) is int oi ? oi : 0L);
			int size = bObj.Find( "size" ) is int si ? si : (bObj.Find( "size" ) is long sl ? (int)sl : 0);
			if ( string.IsNullOrEmpty( id ) || size <= 0 ) continue;

			byte[] sbBytes;
			try { sbBytes = data.ReadSegment( sbPath, offset, size ); } catch { continue; }
			if ( sbBytes.Length == 0 || sbBytes[0] != 0x82 ) continue;

			DbObject bundleDoc;
			try { bundleDoc = DbCodec.Read( sbBytes ); } catch { continue; }
			if ( bundleDoc is null ) continue;

			int bundleIndex = data.AddOrReplaceBundle( id, superbundleIndex, overlay );

			if ( bundleDoc.GetList( "ebx" ) is { } ebxList )
			{
				foreach ( var e in ebxList.OfType<DbObject>() )
				{
					var name = e.GetString( "name" )?.ToLowerInvariant();
					var sha1 = e.Find( "sha1" ) as byte[];
					if ( string.IsNullOrEmpty( name ) || sha1 is null ) continue;
					if ( !data.Layout.TryResolveClassicSha1( sha1, out var loc, out var deltaLoc ) ) continue;

					ulong origSize = e.Find( "originalSize" ) is long osl ? (ulong)osl : e.GetUInt32( "originalSize" );
					int idx = data.MergeAsset( new NativeAsset
					{
						Kind = AssetKind.Ebx,
						Name = name,
						OriginalSize = origSize,
						Location = loc,
						HasDelta = deltaLoc.HasValue,
						DeltaLocation = deltaLoc ?? default
					}, bundleIndex, overlay );
					data.Bundles[bundleIndex].AssetIndices.Add( idx );
				}
			}

			if ( bundleDoc.GetList( "res" ) is { } resList )
			{
				foreach ( var r in resList.OfType<DbObject>() )
				{
					var name = r.GetString( "name" )?.ToLowerInvariant();
					var sha1 = r.Find( "sha1" ) as byte[];
					if ( string.IsNullOrEmpty( name ) || sha1 is null ) continue;
					if ( !data.Layout.TryResolveClassicSha1( sha1, out var loc, out var deltaLoc ) ) continue;

					ulong origSize = r.Find( "originalSize" ) is long osl ? (ulong)osl : r.GetUInt32( "originalSize" );
					uint resType = r.GetUInt32( "resType" );
					ulong resRid = r.Find( "resRid" ) is long rl ? (ulong)rl : r.GetUInt32( "resRid" );
					var resMeta = r.Find( "resMeta" ) as byte[];

					int idx = data.MergeAsset( new NativeAsset
					{
						Kind = AssetKind.Resource,
						Name = name,
						OriginalSize = origSize,
						ResourceType = resType,
						ResourceId = resRid,
						ResourceMeta = resMeta,
						Location = loc,
						HasDelta = deltaLoc.HasValue,
						DeltaLocation = deltaLoc ?? default
					}, bundleIndex, overlay );
					data.Bundles[bundleIndex].AssetIndices.Add( idx );
				}
			}

			if ( bundleDoc.GetList( "chunks" ) is { } chunkList )
			{
				foreach ( var c in chunkList.OfType<DbObject>() )
				{
					var cid = c.GetGuid( "id" );
					var sha1 = c.Find( "sha1" ) as byte[];
					if ( cid == Guid.Empty || sha1 is null ) continue;
					if ( !data.Layout.TryResolveClassicSha1( sha1, out var loc, out var deltaLoc ) ) continue;

					uint logOff = c.GetUInt32( "logicalOffset" );
					uint logSz = c.GetUInt32( "logicalSize" );
					int idx = data.MergeAsset( new NativeAsset
					{
						Kind = AssetKind.Chunk,
						Guid = cid,
						Name = cid.ToString( "D" ),
						LogicalOffset = logOff,
						LogicalSize = logSz,
						OriginalSize = (logOff & 0xFFFFu) | logSz,
						Location = loc,
						HasDelta = deltaLoc.HasValue,
						DeltaLocation = deltaLoc ?? default
					}, bundleIndex, overlay );
					data.Bundles[bundleIndex].AssetIndices.Add( idx );
				}
			}
		}
	}
}
