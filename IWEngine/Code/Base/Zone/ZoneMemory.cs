namespace IWEngine.Zone;

/// <summary>
/// Address inside a loaded IW/Treyarch FastFile zone's virtual block memory.
/// Blocks 0..7 are the FastFile's native XBlocks; Block 8 is persistent heap storage for snapshotted TEMP structs.
/// </summary>
internal readonly record struct ZonePtr( int Block, int Offset )
{
	public static readonly ZonePtr Null = new( -1, 0 );
	public bool IsNull => Block < 0;
	public ZonePtr Add( int bytes ) => new( Block, Offset + bytes );
}

/// <summary>
/// Manages the 8 T6 FastFile XBlocks, virtual pointer encoding/patching, TEMP block stack resets,
/// and persistent Heap snapshots for loaded assets.
/// </summary>
internal sealed class ZoneMemory
{
	public const int BlockTemp = 0;
	public const int BlockRuntimeVirtual = 1;
	public const int BlockRuntimePhysical = 2;
	public const int BlockDelayVirtual = 3;
	public const int BlockDelayPhysical = 4;
	public const int BlockVirtual = 5;
	public const int BlockPhysical = 6;
	public const int BlockStreamerReserve = 7;
	public const int BlockHeap = 8;

	public const uint PtrFollowing = 0xFFFFFFFFu;
	public const uint PtrInsert = 0xFFFFFFFEu;

	const int BlockShift = 29; // 32 - 3
	const uint OffsetMask = (1u << BlockShift) - 1u;

	readonly byte[] _raw;
	int _rawPos;

	readonly byte[][] _blocks = new byte[8][];
	readonly int[] _blockSizes = new int[8];
	readonly int[] _blockOffsets = new int[8];
	readonly bool[] _isRuntime = [false, true, true, false, false, false, false, false];
	readonly bool[] _isTemp = [true, false, false, false, false, false, false, false];

	readonly Stack<int> _blockStack = new();
	readonly Stack<int> _tempOffsetStack = new();

	// Persistent heap buffer for TEMP-resident asset headers & GfxImageLoadDef snapshots
	byte[] _heap = new byte[1024 * 1024];
	int _heapOffset;

	// Maps an inserted virtual-block pointer slot ((BlockVirtual << 29) | offset) to its persistent Heap/block ZonePtr
	readonly Dictionary<uint, ZonePtr> _insertAliases = [];

	// Maps a field's location (Block, Offset) to a persistent Heap ZonePtr when the target cannot fit in 3-bit block encoding
	readonly Dictionary<ulong, ZonePtr> _heapOverrides = [];

	// Script strings loaded from XAssetList.stringList
	public string[] ScriptStrings { get; internal set; } = [];

	// Loaded top-level assets from XAssetList
	public List<(int AssetType, ZonePtr Ptr)> Assets { get; } = [];

	// Loaded assets indexed by (AssetType, Name) for fast lookup
	readonly Dictionary<(int Type, string Name), ZonePtr> _assetsByName = [];

	public int RawPosition => _rawPos;
	public int RawLength => _raw.Length;

	public ZoneMemory( byte[] rawZoneBytes )
	{
		_raw = rawZoneBytes;
		if ( _raw.Length < 40 )
			throw new InvalidDataException( "Decompressed T6 zone is smaller than XFile header." );

		// XFile header: uint size, uint externalSize, uint blockSize[8]
		_rawPos = 8;
		for ( int i = 0; i < 8; i++ )
		{
			uint bsize = BinaryPrimitives.ReadUInt32LittleEndian( _raw.AsSpan( _rawPos, 4 ) );
			_rawPos += 4;
			_blockSizes[i] = (int)bsize;
			// Only allocate backing buffers for TEMP and NORMAL blocks; runtime/delay blocks only track offsets
			if ( !_isRuntime[i] && i != BlockDelayVirtual && i != BlockDelayPhysical )
				_blocks[i] = new byte[Math.Max( (int)bsize, 1 )];
			else
				_blocks[i] = Array.Empty<byte>();
		}
	}

	public int CurrentBlock => _blockStack.Count > 0 ? _blockStack.Peek() : -1;

	public void PushBlock( int block )
	{
		_blockStack.Push( block );
		if ( _isTemp[block] )
			_tempOffsetStack.Push( _blockOffsets[block] );
	}

	public void PopBlock()
	{
		int popped = _blockStack.Pop();
		if ( _isTemp[popped] )
			_blockOffsets[popped] = _tempOffsetStack.Pop();
	}

	public ZonePtr Alloc( int align )
	{
		int block = _blockStack.Peek();
		if ( align > 1 )
		{
			int mask = align - 1;
			_blockOffsets[block] = (_blockOffsets[block] + mask) & ~mask;
		}

		int off = _blockOffsets[block];
		if ( off > _blockSizes[block] )
			throw new InvalidDataException( $"T6 Zone block {block} overflowed during Alloc({align}): offset {off} > size {_blockSizes[block]} (rawPos={_rawPos}/{_raw.Length})." );

		return new ZonePtr( block, off );
	}

	public void LoadRaw( Span<byte> dest )
	{
		if ( _rawPos + dest.Length > _raw.Length )
			throw new EndOfStreamException( $"T6 Zone stream EOF at rawPos={_rawPos}, requested={dest.Length}, len={_raw.Length}." );

		_raw.AsSpan( _rawPos, dest.Length ).CopyTo( dest );
		_rawPos += dest.Length;
	}

	public ZonePtr LoadInBlock( int size )
	{
		int block = _blockStack.Peek();
		int off = _blockOffsets[block];
		if ( off + size > _blockSizes[block] )
			throw new InvalidDataException( $"T6 Zone block {block} overflowed: {off} + {size} > {_blockSizes[block]} (rawPos={_rawPos}/{_raw.Length})." );

		if ( _isRuntime[block] )
		{
			// Runtime blocks do not consume bytes from the FastFile stream
			_blockOffsets[block] = off + size;
			return new ZonePtr( block, off );
		}

		if ( _rawPos + size > _raw.Length )
			throw new EndOfStreamException( $"T6 Zone stream EOF in block {block}: rawPos={_rawPos} + {size} > {_raw.Length}." );

		if ( size > 0 )
		{
			Buffer.BlockCopy( _raw, _rawPos, _blocks[block], off, size );
			_rawPos += size;
		}

		_blockOffsets[block] = off + size;
		return new ZonePtr( block, off );
	}

	public ZonePtr LoadNullTerminatedString()
	{
		int block = _blockStack.Peek();
		int startOff = _blockOffsets[block];
		int off = startOff;

		while ( true )
		{
			if ( _rawPos >= _raw.Length )
				throw new EndOfStreamException( $"T6 Zone EOF reading CString in block {block}." );
			if ( off >= _blockSizes[block] )
				throw new InvalidDataException( $"T6 Zone block {block} overflow reading CString." );

			byte b = _raw[_rawPos++];
			_blocks[block][off++] = b;
			if ( b == 0 ) break;
		}

		_blockOffsets[block] = off;
		return new ZonePtr( block, startOff );
	}

	public uint InsertPointerSlot()
	{
		// Allocate 4-byte aligned slot in XFILE_BLOCK_VIRTUAL
		int off = (_blockOffsets[BlockVirtual] + 3) & ~3;
		if ( off + 4 > _blockSizes[BlockVirtual] )
			throw new InvalidDataException( $"T6 Zone VIRTUAL block overflow on InsertPointer: {off} + 4 > {_blockSizes[BlockVirtual]}." );

		_blockOffsets[BlockVirtual] = off + 4;
		return ((uint)BlockVirtual << BlockShift) | (uint)off;
	}

	public void SetInsertAlias( uint slotKey, ZonePtr target )
	{
		_insertAliases[slotKey] = target;
	}

	public ZonePtr ResolveOffsetToPointer( uint rawPtr )
	{
		if ( rawPtr == 0 ) return ZonePtr.Null;
		uint v = rawPtr - 1u;
		int block = (int)(v >> BlockShift);
		int off = (int)(v & OffsetMask);
		return new ZonePtr( block, off );
	}

	public ZonePtr ResolveOffsetToAlias( uint rawPtr )
	{
		if ( rawPtr == 0 ) return ZonePtr.Null;
		uint key = rawPtr - 1u;
		if ( _insertAliases.TryGetValue( key, out var aliased ) )
			return aliased;

		// Fallback: read the stored 32-bit pointer at the virtual block slot
		int block = (int)(key >> BlockShift);
		int off = (int)(key & OffsetMask);
		if ( block < 0 || block >= 8 || off + 4 > _blocks[block].Length )
			throw new InvalidDataException( $"Invalid alias ptr 0x{rawPtr:X8} (block={block}, off={off}, blockLen={(block >= 0 && block < 8 ? _blocks[block].Length : -1)})." );
		return ReadPtr( new ZonePtr( block, off ), 0 );
	}

	public ZonePtr AllocHeap( int size )
	{
		int aligned = (_heapOffset + 7) & ~7;
		if ( aligned + size > _heap.Length )
		{
			int newLen = _heap.Length;
			while ( newLen < aligned + size ) newLen *= 2;
			Array.Resize( ref _heap, newLen );
		}

		int off = aligned;
		_heapOffset = aligned + size;
		return new ZonePtr( BlockHeap, off );
	}

	public ZonePtr SnapshotToHeap( ZonePtr src, int size )
	{
		var dst = AllocHeap( size );
		if ( size > 0 && !src.IsNull )
		{
			var srcSpan = GetSpan( src, size );
			srcSpan.CopyTo( _heap.AsSpan( dst.Offset, size ) );

			// Also carry over any heap pointer overrides that were recorded on fields inside src
			if ( src.Block == BlockTemp )
			{
				for ( int i = 0; i < size; i += 4 )
				{
					ulong oldKey = MakeFieldKey( src.Block, src.Offset + i );
					if ( _heapOverrides.Remove( oldKey, out var target ) )
						_heapOverrides[MakeFieldKey( dst.Block, dst.Offset + i )] = target;
				}
			}
		}

		return dst;
	}

	public void WritePtr( ZonePtr fieldLoc, ZonePtr target )
	{
		if ( fieldLoc.IsNull || _isRuntime[fieldLoc.Block] ) return;

		if ( target.IsNull )
		{
			WriteUInt32( fieldLoc, 0, 0 );
			_heapOverrides.Remove( MakeFieldKey( fieldLoc.Block, fieldLoc.Offset ) );
			return;
		}

		if ( target.Block == BlockHeap )
		{
			// Store sentinel non-zero in raw buffer and exact Heap ZonePtr in overrides table
			WriteUInt32( fieldLoc, 0, 1 );
			_heapOverrides[MakeFieldKey( fieldLoc.Block, fieldLoc.Offset )] = target;
		}
		else
		{
			uint encoded = ((uint)target.Block << BlockShift) | (uint)(target.Offset + 1);
			WriteUInt32( fieldLoc, 0, encoded );
			_heapOverrides.Remove( MakeFieldKey( fieldLoc.Block, fieldLoc.Offset ) );
		}
	}

	public ZonePtr ReadPtr( ZonePtr basePtr, int fieldOffset )
	{
		if ( basePtr.IsNull ) return ZonePtr.Null;
		int off = basePtr.Offset + fieldOffset;
		if ( _heapOverrides.TryGetValue( MakeFieldKey( basePtr.Block, off ), out var heapPtr ) )
			return heapPtr;

		uint raw = ReadUInt32( basePtr, fieldOffset );
		if ( raw == 0 ) return ZonePtr.Null;
		return ResolveOffsetToPointer( raw );
	}

	public void RegisterAsset( int assetType, string name, ZonePtr ptr )
	{
		if ( !string.IsNullOrEmpty( name ) )
			_assetsByName[(assetType, name)] = ptr;
	}

	public bool TryGetAsset( int assetType, string name, out ZonePtr ptr ) =>
		_assetsByName.TryGetValue( (assetType, name), out ptr );

	public IEnumerable<(string Name, ZonePtr Ptr)> GetAssetsOfType( int assetType )
	{
		foreach ( var kv in _assetsByName )
			if ( kv.Key.Type == assetType )
				yield return (kv.Key.Name, kv.Value);
	}

	public ReadOnlySpan<byte> GetSpan( ZonePtr ptr, int length )
	{
		if ( ptr.IsNull || length <= 0 ) return ReadOnlySpan<byte>.Empty;
		if ( ptr.Block == BlockHeap ) return _heap.AsSpan( ptr.Offset, length );
		if ( _isRuntime[ptr.Block] ) return ReadOnlySpan<byte>.Empty;
		return _blocks[ptr.Block].AsSpan( ptr.Offset, length );
	}

	byte[] BackingArray( int block ) => block == BlockHeap ? _heap : _blocks[block];

	bool CanRead( ZonePtr ptr, int offset, int size, out byte[] buf )
	{
		buf = null;
		if ( ptr.IsNull || ptr.Block < 0 || ptr.Block > BlockHeap ) return false;
		if ( ptr.Block < 8 && _isRuntime[ptr.Block] ) return false;
		buf = BackingArray( ptr.Block );
		int pos = ptr.Offset + offset;
		return pos >= 0 && pos + size <= buf.Length;
	}

	public byte ReadByte( ZonePtr ptr, int offset = 0 ) =>
		CanRead( ptr, offset, 1, out var buf ) ? buf[ptr.Offset + offset] : (byte)0;

	public sbyte ReadSByte( ZonePtr ptr, int offset = 0 ) => (sbyte)ReadByte( ptr, offset );

	public short ReadInt16( ZonePtr ptr, int offset = 0 ) =>
		CanRead( ptr, offset, 2, out var buf ) ? BinaryPrimitives.ReadInt16LittleEndian( buf.AsSpan( ptr.Offset + offset, 2 ) ) : (short)0;

	public ushort ReadUInt16( ZonePtr ptr, int offset = 0 ) =>
		CanRead( ptr, offset, 2, out var buf ) ? BinaryPrimitives.ReadUInt16LittleEndian( buf.AsSpan( ptr.Offset + offset, 2 ) ) : (ushort)0;

	public int ReadInt32( ZonePtr ptr, int offset = 0 ) =>
		CanRead( ptr, offset, 4, out var buf ) ? BinaryPrimitives.ReadInt32LittleEndian( buf.AsSpan( ptr.Offset + offset, 4 ) ) : 0;

	public uint ReadUInt32( ZonePtr ptr, int offset = 0 ) =>
		CanRead( ptr, offset, 4, out var buf ) ? BinaryPrimitives.ReadUInt32LittleEndian( buf.AsSpan( ptr.Offset + offset, 4 ) ) : 0u;

	public long ReadInt64( ZonePtr ptr, int offset = 0 ) =>
		CanRead( ptr, offset, 8, out var buf ) ? BinaryPrimitives.ReadInt64LittleEndian( buf.AsSpan( ptr.Offset + offset, 8 ) ) : 0L;

	public ulong ReadUInt64( ZonePtr ptr, int offset = 0 ) =>
		CanRead( ptr, offset, 8, out var buf ) ? BinaryPrimitives.ReadUInt64LittleEndian( buf.AsSpan( ptr.Offset + offset, 8 ) ) : 0UL;

	public float ReadSingle( ZonePtr ptr, int offset = 0 ) =>
		CanRead( ptr, offset, 4, out var buf ) ? BinaryPrimitives.ReadSingleLittleEndian( buf.AsSpan( ptr.Offset + offset, 4 ) ) : 0f;

	public void WriteUInt32( ZonePtr ptr, int offset, uint value )
	{
		if ( ptr.IsNull || (ptr.Block < 8 && _isRuntime[ptr.Block]) ) return;
		BinaryPrimitives.WriteUInt32LittleEndian( BackingArray( ptr.Block ).AsSpan( ptr.Offset + offset, 4 ), value );
	}

	public string ReadCString( ZonePtr strPtr )
	{
		if ( strPtr.IsNull || strPtr.Block > BlockHeap || (strPtr.Block < 8 && _isRuntime[strPtr.Block]) ) return null;
		var buf = BackingArray( strPtr.Block );
		int start = strPtr.Offset;
		if ( start < 0 || start >= buf.Length ) return null;
		int end = start;
		while ( end < buf.Length && buf[end] != 0 ) end++;
		return Encoding.UTF8.GetString( buf, start, end - start );
	}

	public string ReadStringField( ZonePtr basePtr, int fieldOffset ) => ReadCString( ReadPtr( basePtr, fieldOffset ) );

	public string GetScriptString( ushort index ) =>
		index < ScriptStrings.Length ? ScriptStrings[index] : string.Empty;

	static ulong MakeFieldKey( int block, int offset ) => ((ulong)(uint)block << 32) | (uint)offset;
}
