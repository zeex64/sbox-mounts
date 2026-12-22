using IWEngine.Crypto;

namespace IWEngine.Formats;

/// <summary>
/// Reads Call of Duty: Black Ops II (.ipak) streamed image archives.
/// Entries are keyed by (nameHash, dataHash) and stored as 128-byte block headers + LZO1X/raw sub-blocks.
/// </summary>
internal sealed class IPakArchive : IDisposable
{
	const uint MagicLittleEndian = 0x4950414B; // 'K','A','P','I' in LE = 0x4950414B? Wait: MakeMagic32('K','A','P','I')
	const uint ExpectedVersion = 0x50000;
	const uint IndexSectionType = 1;
	const uint DataSectionType = 2;
	const int BlockHeaderSize = 128;

	public readonly record struct Entry( uint DataHash, uint NameHash, uint Offset, uint Size );

	readonly Stream _stream;
	readonly object _lock = new();
	readonly long _dataOffset;
	readonly Dictionary<ulong, Entry> _entries = [];
	readonly Dictionary<uint, List<Entry>> _entriesByNameHash = [];

	public string Name { get; }
	public int Count => _entries.Count;

	IPakArchive( string name, Stream stream, long dataOffset, List<Entry> entries )
	{
		Name = name;
		_stream = stream;
		_dataOffset = dataOffset;

		foreach ( var e in entries )
		{
			ulong key = ((ulong)e.NameHash << 32) | e.DataHash;
			_entries[key] = e;

			if ( !_entriesByNameHash.TryGetValue( e.NameHash, out var list ) )
				_entriesByNameHash[e.NameHash] = list = [];
			list.Add( e );
		}
	}

	public static uint HashName( string name )
	{
		uint hash = 0;
		foreach ( char c in name )
			hash = (33u * hash) ^ ((byte)c | 0x20u);
		return hash;
	}

	public static IPakArchive Open( string name, Stream stream )
	{
		Span<byte> hdr = stackalloc byte[16];
		ReadExact( stream, hdr );

		// Little-endian magic bytes on disk are 'K','A','P','I' (0x4950414B)
		uint magic = BinaryPrimitives.ReadUInt32LittleEndian( hdr[0..] );
		if ( magic != 0x4950414B && magic != 0x4B415049 )
			throw new InvalidDataException( $"Invalid IPAK magic 0x{magic:X8} in {name}." );

		uint version = BinaryPrimitives.ReadUInt32LittleEndian( hdr[4..] );
		if ( version != ExpectedVersion )
			throw new InvalidDataException( $"Unsupported IPAK version 0x{version:X} in {name}." );

		uint sectionCount = BinaryPrimitives.ReadUInt32LittleEndian( hdr[12..] );
		uint indexOffset = 0, indexCount = 0;
		uint dataOffset = 0;
		bool hasIndex = false, hasData = false;

		Span<byte> sec = stackalloc byte[16];
		for ( uint i = 0; i < sectionCount; i++ )
		{
			ReadExact( stream, sec );
			uint type = BinaryPrimitives.ReadUInt32LittleEndian( sec[0..] );
			uint offset = BinaryPrimitives.ReadUInt32LittleEndian( sec[4..] );
			uint itemCount = BinaryPrimitives.ReadUInt32LittleEndian( sec[12..] );

			if ( type == IndexSectionType )
			{
				indexOffset = offset;
				indexCount = itemCount;
				hasIndex = true;
			}
			else if ( type == DataSectionType )
			{
				dataOffset = offset;
				hasData = true;
			}
		}

		if ( !hasIndex || !hasData )
			throw new InvalidDataException( $"IPAK {name} is missing index or data section." );

		stream.Position = indexOffset;
		var indexBytes = new byte[indexCount * 16];
		ReadExact( stream, indexBytes );

		var entries = new List<Entry>( (int)indexCount );
		for ( int i = 0; i < indexCount; i++ )
		{
			int o = i * 16;
			uint dataHash = BinaryPrimitives.ReadUInt32LittleEndian( indexBytes.AsSpan( o + 0, 4 ) );
			uint nameHash = BinaryPrimitives.ReadUInt32LittleEndian( indexBytes.AsSpan( o + 4, 4 ) );
			uint offset = BinaryPrimitives.ReadUInt32LittleEndian( indexBytes.AsSpan( o + 8, 4 ) );
			uint size = BinaryPrimitives.ReadUInt32LittleEndian( indexBytes.AsSpan( o + 12, 4 ) );
			entries.Add( new Entry( dataHash, nameHash, offset, size ) );
		}

		return new IPakArchive( name, stream, dataOffset, entries );
	}

	public bool TryRead( uint nameHash, uint dataHash, out byte[] data )
	{
		ulong key = ((ulong)nameHash << 32) | dataHash;
		if ( _entries.TryGetValue( key, out var entry ) )
		{
			data = ReadEntry( entry );
			return data is not null;
		}

		data = null;
		return false;
	}

	public bool TryReadByNameHash( uint nameHash, out byte[] data )
	{
		if ( _entriesByNameHash.TryGetValue( nameHash, out var list ) && list.Count > 0 )
		{
			// Pick the largest entry (highest resolution mip chain) if dataHash wasn't specified
			Entry best = list[0];
			for ( int i = 1; i < list.Count; i++ )
				if ( list[i].Size > best.Size ) best = list[i];

			data = ReadEntry( best );
			return data is not null;
		}

		data = null;
		return false;
	}

	public byte[] ReadEntry( Entry entry )
	{
		byte[] raw;
		lock ( _lock )
		{
			_stream.Position = _dataOffset + entry.Offset;
			raw = new byte[entry.Size];
			ReadExact( _stream, raw );
		}

		using var output = new MemoryStream( (int)Math.Min( entry.Size * 2L, int.MaxValue / 2 ) );
		var decompressBuf = new byte[0x8000];

		int pos = 0;
		while ( pos < raw.Length )
		{
			pos = (pos + BlockHeaderSize - 1) & ~(BlockHeaderSize - 1);
			if ( pos + BlockHeaderSize > raw.Length ) break;

			uint countAndOffset = BinaryPrimitives.ReadUInt32LittleEndian( raw.AsSpan( pos, 4 ) );
			int commandCount = (int)(countAndOffset >> 24);
			if ( commandCount <= 0 || commandCount > 31 ) break;

			int cmdStart = pos + 4;
			pos += BlockHeaderSize;

			for ( int c = 0; c < commandCount; c++ )
			{
				uint cmd = BinaryPrimitives.ReadUInt32LittleEndian( raw.AsSpan( cmdStart + c * 4, 4 ) );
				int cmdSize = (int)(cmd & 0x00FFFFFF);
				int compressed = (int)(cmd >> 24);

				if ( pos + cmdSize > raw.Length )
					return output.ToArray();

				if ( compressed == 0 )
				{
					output.Write( raw, pos, cmdSize );
				}
				else if ( compressed == 1 )
				{
					int written = Lzo1x.Decompress( raw.AsSpan( pos, cmdSize ), decompressBuf );
					output.Write( decompressBuf, 0, written );
				}
				// else (0xCF = skip): advance pos without writing

				pos += cmdSize;
			}
		}

		return output.ToArray();
	}

	static void ReadExact( Stream stream, Span<byte> buffer )
	{
		int total = 0;
		while ( total < buffer.Length )
		{
			int r = stream.Read( buffer[total..] );
			if ( r <= 0 ) throw new EndOfStreamException( "Unexpected EOF reading IPAK." );
			total += r;
		}
	}

	public void Dispose() => _stream.Dispose();
}
