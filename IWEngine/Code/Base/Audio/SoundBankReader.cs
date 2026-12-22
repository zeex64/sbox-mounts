namespace IWEngine.Formats;

/// <summary>
/// Reads Call of Duty: Black Ops II (.sabl loaded and .sabs streamed) SoundAssetBank files.
/// </summary>
internal sealed class SoundBankFile : IDisposable
{
	const uint Magic = 0x32534142; // 'B','A','S','2' -> actually check endianness! '2SAB' = 0x3258... let's accept both '2SAB' / '2UXS'
	const uint ExpectedVersion = 14;

	public static readonly int[] SampleRates = [8000, 12000, 16000, 24000, 32000, 44100, 48000, 96000, 192000];

	public enum SoundFormat : byte
	{
		Pcm = 0,
		Mp3 = 4,
		Xma4 = 5,
		Flac = 8,
	}

	public readonly record struct BankEntry(
		uint Id,
		uint Size,
		uint Offset,
		uint FrameCount,
		byte FrameRateIndex,
		byte ChannelCount,
		byte Looping,
		byte Format )
	{
		public int SampleRate => FrameRateIndex < SampleRates.Length ? SampleRates[FrameRateIndex] : 48000;
	}

	readonly Stream _stream;
	readonly object _lock = new();
	readonly Dictionary<uint, BankEntry> _entries = [];

	public string Name { get; }
	public int Count => _entries.Count;
	public IEnumerable<BankEntry> Entries => _entries.Values;

	SoundBankFile( string name, Stream stream, List<BankEntry> entries )
	{
		Name = name;
		_stream = stream;
		foreach ( var e in entries )
			_entries[e.Id] = e;
	}

	public static SoundBankFile Open( string name, Stream stream )
	{
		Span<byte> hdr = stackalloc byte[0x48];
		ReadExact( stream, hdr );

		uint magic = BinaryPrimitives.ReadUInt32LittleEndian( hdr[0..] );
		uint version = BinaryPrimitives.ReadUInt32LittleEndian( hdr[4..] );
		uint entrySize = BinaryPrimitives.ReadUInt32LittleEndian( hdr[8..] );
		uint entryCount = BinaryPrimitives.ReadUInt32LittleEndian( hdr[0x14..] );
		long entryOffset = BinaryPrimitives.ReadInt64LittleEndian( hdr[0x28..] );

		// Magic is "2UX#" (0x23585532)
		if ( magic != 0x23585532 && magic != 0x53585532 && magic != 0x42415332 )
			throw new InvalidDataException( $"Unknown SoundBank magic 0x{magic:X8} in {name}." );
		if ( entrySize != 20 )
			throw new InvalidDataException( $"Unexpected SoundBank entry size {entrySize} in {name}." );

		var entries = new List<BankEntry>( (int)entryCount );
		if ( entryCount > 0 )
		{
			stream.Position = entryOffset;
			var raw = new byte[entryCount * 20];
			ReadExact( stream, raw );
			for ( int i = 0; i < entryCount; i++ )
			{
				int o = i * 20;
				entries.Add( new BankEntry(
					BinaryPrimitives.ReadUInt32LittleEndian( raw.AsSpan( o + 0, 4 ) ),
					BinaryPrimitives.ReadUInt32LittleEndian( raw.AsSpan( o + 4, 4 ) ),
					BinaryPrimitives.ReadUInt32LittleEndian( raw.AsSpan( o + 8, 4 ) ),
					BinaryPrimitives.ReadUInt32LittleEndian( raw.AsSpan( o + 12, 4 ) ),
					raw[o + 16],
					raw[o + 17],
					raw[o + 18],
					raw[o + 19] ) );
			}
		}

		return new SoundBankFile( name, stream, entries );
	}

	public bool TryGetEntry( uint id, out BankEntry entry ) => _entries.TryGetValue( id, out entry );

	public byte[] ReadEntryBytes( BankEntry entry )
	{
		var data = new byte[entry.Size];
		lock ( _lock )
		{
			_stream.Position = entry.Offset;
			ReadExact( _stream, data );
		}
		return data;
	}

	static void ReadExact( Stream stream, Span<byte> buffer )
	{
		int total = 0;
		while ( total < buffer.Length )
		{
			int r = stream.Read( buffer[total..] );
			if ( r <= 0 ) throw new EndOfStreamException( "Unexpected EOF reading SoundBank." );
			total += r;
		}
	}

	public void Dispose() => _stream.Dispose();
}
