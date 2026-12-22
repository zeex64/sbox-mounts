using IWEngine.Audio;
using IWEngine.Formats;
using IWEngine.T6;
using IWEngine.Zone;

namespace IWEngine.T6.Loaders;

/// <summary>
/// Resolves Treyarch T6 (Black Ops II) <c>SndBank</c> sound aliases and decodes PCM/FLAC entries
/// from <c>.sabl</c>/<c>.sabs</c> archives into s&amp;box <see cref="SoundFile"/> instances.
/// </summary>
internal sealed class T6SoundLoader
{
	public sealed class SoundAliasInfo
	{
		public string AliasName { get; init; }
		public List<uint> AssetIds { get; } = [];
		public List<string> FileNames { get; } = [];
		public float Volume { get; set; } = 0.85f;
		public float PitchMin { get; set; } = 0.96f;
		public float PitchMax { get; set; } = 1.04f;
		public bool Looping { get; set; }
	}

	readonly Dictionary<string, SoundAliasInfo> _aliases = new( StringComparer.OrdinalIgnoreCase );
	readonly Dictionary<uint, SoundFile> _soundFileCache = [];
	readonly object _lock = new();

	public int AliasCount => _aliases.Count;

	/// <summary>
	/// Indexes all <c>SndBank</c> alias lists inside a loaded zone.
	/// </summary>
	public void IndexZoneSoundBanks( ZoneMemory mem )
	{
		foreach ( var (_, bankPtr) in mem.GetAssetsOfType( T6AssetType.SndBank ) )
		{
			if ( bankPtr.IsNull ) continue;
			uint aliasListCount = mem.ReadUInt32( bankPtr, T6Offsets.SndBank.aliasCount );
			var aliasListPtr = mem.ReadPtr( bankPtr, T6Offsets.SndBank.alias );
			if ( aliasListPtr.IsNull || aliasListCount == 0 ) continue;

			for ( uint i = 0; i < aliasListCount; i++ )
			{
				var listPtr = aliasListPtr.Add( (int)(i * T6Offsets.SndAliasList.Size) );
				string listName = mem.ReadStringField( listPtr, T6Offsets.SndAliasList.name );
				int count = mem.ReadInt32( listPtr, T6Offsets.SndAliasList.count );
				var headPtr = mem.ReadPtr( listPtr, T6Offsets.SndAliasList.head );
				if ( string.IsNullOrEmpty( listName ) || headPtr.IsNull || count <= 0 )
					continue;

				SoundAliasInfo info;
				lock ( _lock )
				{
					if ( !_aliases.TryGetValue( listName, out info ) )
						_aliases[listName] = info = new SoundAliasInfo { AliasName = listName };
				}

				for ( int k = 0; k < count; k++ )
				{
					var aPtr = headPtr.Add( k * T6Offsets.SndAlias.Size );
					uint assetId = mem.ReadUInt32( aPtr, T6Offsets.SndAlias.assetId );
					string fileName = mem.ReadStringField( aPtr, T6Offsets.SndAlias.assetFileName );
					uint flags = mem.ReadUInt32( aPtr, T6Offsets.SndAlias.flags );
					ushort volMax = mem.ReadUInt16( aPtr, T6Offsets.SndAlias.volMax );

					if ( assetId != 0 && !info.AssetIds.Contains( assetId ) )
						info.AssetIds.Add( assetId );
					if ( !string.IsNullOrEmpty( fileName ) && !info.FileNames.Contains( fileName ) )
						info.FileNames.Add( fileName );

					if ( volMax > 0 )
						info.Volume = Math.Clamp( volMax / 65535f, 0.1f, 1f );
					if ( (flags & 1u) != 0 )
						info.Looping = true;
				}
			}
		}
	}

	public bool TryGetAlias( string aliasName, out SoundAliasInfo info )
	{
		lock ( _lock )
			return _aliases.TryGetValue( aliasName, out info );
	}

	public IEnumerable<SoundAliasInfo> SearchAliases( string substring )
	{
		lock ( _lock )
		{
			return _aliases.Values
				.Where( a => a.AssetIds.Count > 0 && a.AliasName.Contains( substring, StringComparison.OrdinalIgnoreCase ) )
				.ToList();
		}
	}

	/// <summary>
	/// Loads a <see cref="SoundFile"/> for a T6 sound alias (picking a random variation if multiple exist).
	/// </summary>
	public SoundFile LoadAlias( string aliasName, IReadOnlyList<SoundBankFile> banks )
	{
		if ( string.IsNullOrEmpty( aliasName ) || banks == null || banks.Count == 0 )
			return null;

		SoundAliasInfo info;
		lock ( _lock )
		{
			if ( !_aliases.TryGetValue( aliasName, out info ) || info.AssetIds.Count == 0 )
				return null;
		}

		// Pick a random variation
		int startIdx = info.AssetIds.Count > 1 ? Random.Shared.Next( info.AssetIds.Count ) : 0;
		for ( int i = 0; i < info.AssetIds.Count; i++ )
		{
			uint id = info.AssetIds[(startIdx + i) % info.AssetIds.Count];
			var sf = LoadByAssetId( id, aliasName, info.Looping, banks );
			if ( sf != null ) return sf;
		}

		return null;
	}

	public SoundFile LoadByAssetId( uint assetId, string debugName, bool loop, IReadOnlyList<SoundBankFile> banks )
	{
		if ( assetId == 0 ) return null;

		lock ( _lock )
		{
			if ( _soundFileCache.TryGetValue( assetId, out var cached ) )
				return cached;
		}

		for ( int i = 0; i < banks.Count; i++ )
		{
			var bank = banks[i];
			if ( bank == null || !bank.TryGetEntry( assetId, out var entry ) )
				continue;

			var pcm = DecodeBankEntry( bank, entry );
			if ( pcm.Pcm16 == null || pcm.Pcm16.Length == 0 )
				continue;

			var sf = SoundFile.FromPcm(
				$"bo2/sound/{debugName}_{assetId:x8}.vsnd",
				pcm.Pcm16,
				new SoundFile.PcmOptions
				{
					Rate = (uint)pcm.SampleRate,
					Channels = Math.Clamp( pcm.Channels, 1, 2 ),
					Bits = 16,
					Loop = loop || entry.Looping != 0,
				} );

			if ( sf != null )
			{
				lock ( _lock )
					_soundFileCache[assetId] = sf;
				return sf;
			}
		}

		return null;
	}

	public static FlacDecoder.DecodedPcm DecodeBankEntry( SoundBankFile bank, SoundBankFile.BankEntry entry )
	{
		byte[] raw;
		try { raw = bank.ReadEntryBytes( entry ); }
		catch { return default; }

		if ( raw == null || raw.Length == 0 )
			return default;

		int rate = entry.SampleRate;
		int ch = Math.Clamp( (int)entry.ChannelCount, 1, 2 );

		if ( entry.Format == (byte)SoundBankFile.SoundFormat.Pcm )
		{
			return new FlacDecoder.DecodedPcm( raw, rate, ch );
		}

		if ( entry.Format == (byte)SoundBankFile.SoundFormat.Flac )
		{
			try { return FlacDecoder.Decode( raw, rate, ch ); }
			catch { return default; }
		}

		return default;
	}

	/// <summary>
	/// Plays a BO2 sound alias in the active scene at <paramref name="worldPos"/>.
	/// </summary>
	public SoundHandle PlayAlias( string aliasName, Vector3 worldPos, IReadOnlyList<SoundBankFile> banks, float volumeScale = 1f, bool spatial = true )
	{
		if ( Application.IsHeadless ) return null;
		var sf = LoadAlias( aliasName, banks );
		if ( sf == null ) return null;

		TryGetAlias( aliasName, out var info );
		var ev = new SoundEvent
		{
			Sounds = [sf],
			Volume = (info?.Volume ?? 0.85f) * volumeScale,
			Pitch = info != null ? Random.Shared.Float( info.PitchMin, info.PitchMax ) : 1f,
			UI = !spatial,
			Distance = spatial ? 2400f : 0f,
			Falloff = spatial ? 1f : 0f,
		};

		return spatial ? Sound.Play( ev, worldPos ) : Sound.Play( ev );
	}

	public void Clear()
	{
		lock ( _lock )
		{
			_aliases.Clear();
			_soundFileCache.Clear();
		}
	}
}
