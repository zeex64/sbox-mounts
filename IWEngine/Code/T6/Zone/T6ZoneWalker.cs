// Auto-generated from OpenAssetTools T6_Assets.h + T6_Commands.txt by generate_t6_walker.py
// Pure managed, 100% byte-exact Black Ops II (T6) FastFile zone loader.
using IWEngine.Zone;

namespace IWEngine.T6;

internal sealed class T6ZoneWalker
{
	readonly ZoneMemory _mem;

	ZonePtr _cur_FxElemDef;
	ZonePtr _cur_GfxImage;
	ZonePtr _cur_GfxWorld;
	ZonePtr _cur_GfxWorldDraw;
	ZonePtr _cur_MaterialShaderArgument;
	ZonePtr _cur_MemoryBlock;
	ZonePtr _cur_Operand;
	ZonePtr _cur_XAnimParts;
	ZonePtr _cur_cLeafBrushNode_s;
	ZonePtr _cur_expressionRpn;
	ZonePtr _cur_focusItemDef_s;
	ZonePtr _cur_itemDef_s;
	ZonePtr _cur_listBoxDef_s;
	ZonePtr _cur_pathnode_tree_t;
	ZonePtr _cur_textDef_s;

	public T6ZoneWalker( ZoneMemory mem ) => _mem = mem;

	public void LoadZone()
	{
		// XAssetList: 24 bytes (stringCount, stringsPtr, dependCount, dependsPtr, assetCount, assetsPtr)
		Span<byte> hdr = stackalloc byte[24];
		_mem.LoadRaw( hdr );
		int stringCount = BinaryPrimitives.ReadInt32LittleEndian( hdr[0..] );
		uint stringsPtr = BinaryPrimitives.ReadUInt32LittleEndian( hdr[4..] );
		int dependCount = BinaryPrimitives.ReadInt32LittleEndian( hdr[8..] );
		uint dependsPtr = BinaryPrimitives.ReadUInt32LittleEndian( hdr[12..] );
		int assetCount = BinaryPrimitives.ReadInt32LittleEndian( hdr[16..] );
		uint assetsPtr = BinaryPrimitives.ReadUInt32LittleEndian( hdr[20..] );

		_mem.PushBlock( ZoneMemory.BlockVirtual );

		if ( stringsPtr != 0 && stringCount > 0 )
		{
			var arr = _mem.Alloc( 4 );
			LoadXStringArray( arr, stringCount, true );
			var list = new string[stringCount];
			for ( int i = 0; i < stringCount; i++ )
				list[i] = _mem.ReadStringField( arr, i * 4 ) ?? string.Empty;
			_mem.ScriptStrings = list;
		}

		if ( dependsPtr != 0 && dependCount > 0 )
		{
			var arr = _mem.Alloc( 4 );
			LoadXStringArray( arr, dependCount, true );
		}

		if ( assetsPtr != 0 && assetCount > 0 )
		{
			var arr = _mem.Alloc( 4 );
			_mem.LoadInBlock( assetCount * 8 );
			for ( int i = 0; i < assetCount; i++ )
			{
				var entry = arr.Add( i * 8 );
				int assetType = _mem.ReadInt32( entry, 0 );
				var loaded = LoadTopLevelAsset( assetType, entry.Add( 4 ) );
				if ( !loaded.IsNull )
					_mem.Assets.Add( (assetType, loaded) );
			}
		}

		_mem.PopBlock();
	}

	void LoadXString( ZonePtr ptrLoc, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 4 );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		if ( raw == 0 ) return;
		if ( raw == ZoneMemory.PtrFollowing )
		{
			_mem.Alloc( 1 );
			var strPtr = _mem.LoadNullTerminatedString();
			_mem.WritePtr( ptrLoc, strPtr );
		}
		else
		{
			_mem.WritePtr( ptrLoc, _mem.ResolveOffsetToPointer( raw ) );
		}
	}

	void LoadXStringArray( ZonePtr arrLoc, int count, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( count * 4 );
		for ( int i = 0; i < count; i++ )
			LoadXString( arrLoc.Add( i * 4 ), false );
	}

	ZonePtr LoadTopLevelAsset( int assetType, ZonePtr ptrLoc )
	{
		switch ( assetType )
		{
			case 1: return LoadPtr_PhysPreset( ptrLoc );
			case 2: return LoadPtr_PhysConstraints( ptrLoc );
			case 3: return LoadPtr_DestructibleDef( ptrLoc );
			case 4: return LoadPtr_XAnimParts( ptrLoc );
			case 5: return LoadPtr_XModel( ptrLoc );
			case 6: return LoadPtr_Material( ptrLoc );
			case 7: return LoadPtr_MaterialTechniqueSet( ptrLoc );
			case 8: return LoadPtr_GfxImage( ptrLoc );
			case 9: return LoadPtr_SndBank( ptrLoc );
			case 10: return LoadPtr_SndPatch( ptrLoc );
			case 11:
			case 12:
				return LoadPtr_clipMap_t( ptrLoc );
			case 13: return LoadPtr_ComWorld( ptrLoc );
			case 14: return LoadPtr_GameWorldSp( ptrLoc );
			case 15: return LoadPtr_GameWorldMp( ptrLoc );
			case 16: return LoadPtr_MapEnts( ptrLoc );
			case 17: return LoadPtr_GfxWorld( ptrLoc );
			case 18: return LoadPtr_GfxLightDef( ptrLoc );
			case 20: return LoadPtr_Font_s( ptrLoc );
			case 21: return LoadPtr_FontIcon( ptrLoc );
			case 22: return LoadPtr_MenuList( ptrLoc );
			case 23: return LoadPtr_menuDef_t( ptrLoc );
			case 24: return LoadPtr_LocalizeEntry( ptrLoc );
			case 25: return LoadPtr_WeaponVariantDef( ptrLoc );
			case 29: return LoadPtr_WeaponAttachment( ptrLoc );
			case 30: return LoadPtr_WeaponAttachmentUnique( ptrLoc );
			case 31: return LoadPtr_WeaponCamo( ptrLoc );
			case 32: return LoadPtr_SndDriverGlobals( ptrLoc );
			case 33: return LoadPtr_FxEffectDef( ptrLoc );
			case 34: return LoadPtr_FxImpactTable( ptrLoc );
			case 41: return LoadPtr_RawFile( ptrLoc );
			case 42: return LoadPtr_StringTable( ptrLoc );
			case 43: return LoadPtr_LeaderboardDef( ptrLoc );
			case 44: return LoadPtr_XGlobals( ptrLoc );
			case 45: return LoadPtr_ddlRoot_t( ptrLoc );
			case 46: return LoadPtr_Glasses( ptrLoc );
			case 47: return LoadPtr_EmblemSet( ptrLoc );
			case 48: return LoadPtr_ScriptParseTree( ptrLoc );
			case 49: return LoadPtr_KeyValuePairs( ptrLoc );
			case 50: return LoadPtr_VehicleDef( ptrLoc );
			case 51: return LoadPtr_MemoryBlock( ptrLoc );
			case 52: return LoadPtr_AddonMapEnts( ptrLoc );
			case 53: return LoadPtr_TracerDef( ptrLoc );
			case 54: return LoadPtr_SkinnedVertsDef( ptrLoc );
			case 55: return LoadPtr_Qdb( ptrLoc );
			case 56: return LoadPtr_Slug( ptrLoc );
			case 57: return LoadPtr_FootstepTableDef( ptrLoc );
			case 58: return LoadPtr_FootstepFXTableDef( ptrLoc );
			case 59: return LoadPtr_ZBarrierDef( ptrLoc );
			default: throw new InvalidDataException( $"Unsupported T6 XAssetType {assetType} at rawPos={_mem.RawPosition}." );
		}
	}

	ZonePtr LoadPtr_AddonMapEnts( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_AddonMapEnts( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 52 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 52, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_ComWorld( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_ComWorld( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 16 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 13, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_DestructibleDef( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_DestructibleDef( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 24 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 3, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_EmblemSet( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_EmblemSet( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 60 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_FontIcon( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_FontIcon( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 20 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 21, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_Font_s( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_Font_s( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 36 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 20, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_FootstepFXTableDef( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_FootstepFXTableDef( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 132 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 58, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_FootstepTableDef( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_FootstepTableDef( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 900 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 57, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_FxEffectDef( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_FxEffectDef( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 76 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 33, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_FxImpactTable( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_FxImpactTable( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 8 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_GameWorldMp( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_GameWorldMp( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 44 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 15, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_GameWorldSp( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_GameWorldSp( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 44 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 14, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_GfxImage( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_GfxImage( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 80 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 72 );
				_mem.RegisterAsset( 8, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_GfxLightDef( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_GfxLightDef( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 16 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 18, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_GfxWorld( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_GfxWorld( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 1028 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 17, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_Glasses( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_Glasses( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 56 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 46, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_KeyValuePairs( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_KeyValuePairs( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 12 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 49, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_LeaderboardDef( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_LeaderboardDef( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 36 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 43, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_LocalizeEntry( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_LocalizeEntry( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 8 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 4 );
				_mem.RegisterAsset( 24, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_MapEnts( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_MapEnts( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 36 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 16, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_Material( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_Material( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 112 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 6, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_MaterialTechniqueSet( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_MaterialTechniqueSet( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 152 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 7, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_MemoryBlock( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_MemoryBlock( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 20 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 51, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_MenuList( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_MenuList( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 12 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 22, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_PhysConstraints( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_PhysConstraints( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 2696 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 2, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_PhysPreset( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_PhysPreset( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 84 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 1, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_Qdb( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_Qdb( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 12 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 55, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_RawFile( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_RawFile( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 12 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 41, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_ScriptParseTree( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_ScriptParseTree( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 12 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 48, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_SkinnedVertsDef( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_SkinnedVertsDef( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 8 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 54, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_Slug( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_Slug( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 12 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 56, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_SndBank( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_SndBank( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 4756 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 9, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_SndDriverGlobals( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_SndDriverGlobals( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 68 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 32, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_SndPatch( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_SndPatch( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 12 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 10, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_StringTable( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_StringTable( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 20 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 42, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_TracerDef( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_TracerDef( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 128 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 53, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_VehicleDef( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_VehicleDef( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 2604 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 50, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_WeaponAttachment( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_WeaponAttachment( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 284 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 29, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_WeaponAttachmentUnique( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_WeaponAttachmentUnique( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 424 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 30, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_WeaponCamo( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_WeaponCamo( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 28 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 31, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_WeaponVariantDef( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_WeaponVariantDef( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 716 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 25, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_XAnimParts( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_XAnimParts( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 104 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 4, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_XGlobals( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_XGlobals( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 564 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 44, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_XModel( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_XModel( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 248 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 5, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_ZBarrierDef( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_ZBarrierDef( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 560 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 59, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_clipMap_t( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_clipMap_t( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 332 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 11, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_ddlRoot_t( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 4 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_ddlRoot_t( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 8 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 45, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	ZonePtr LoadPtr_menuDef_t( ZonePtr ptrLoc )
	{
		_mem.PushBlock( ZoneMemory.BlockTemp );
		uint raw = _mem.ReadUInt32( ptrLoc, 0 );
		ZonePtr result = ZonePtr.Null;
		if ( raw != 0 )
		{
			if ( raw == ZoneMemory.PtrFollowing || raw == ZoneMemory.PtrInsert )
			{
				var alloc = _mem.Alloc( 8 );
				uint insertSlot = raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
				Load_menuDef_t( alloc, true );
				result = _mem.SnapshotToHeap( alloc, 400 );
				if ( raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( insertSlot, result );
				var assetName = _mem.ReadStringField( result, 0 );
				_mem.RegisterAsset( 23, assetName, result );
				_mem.WritePtr( ptrLoc, result );
			}
			else
			{
				result = _mem.ResolveOffsetToAlias( raw );
				_mem.WritePtr( ptrLoc, result );
			}
		}
		_mem.PopBlock();
		return result;
	}

	void Load_AddonMapEnts( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 52 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 8 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
		Load_MapTriggers( p.Add( 12 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 36 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 36 ), _dst );
					Load_ClipInfo( _dst, true );
				}
				else _mem.WritePtr( p.Add( 36 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 44 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 44 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 40 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 76 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_cmodel_t2( _dst.Add( _k * 76 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 48 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 16 );
					_mem.WritePtr( p.Add( 48 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 40 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 64 );
					}
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_BrushWrapper( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 96 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 32 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 32 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 28 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 12 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_cbrushside_t( _dst.Add( _k * 12 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 88 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 88 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 84 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 12 );
					}
				}
				else _mem.WritePtr( p.Add( 88 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 92 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 92 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 28 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 20 );
					}
				}
				else _mem.WritePtr( p.Add( 92 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
	}

	void Load_ClipInfo( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 72 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 0 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 20 );
					}
				}
				else _mem.WritePtr( p.Add( 4 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 12 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 12 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 8 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 12 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_ClipMaterial( _dst.Add( _k * 12 ), false );
					}
				}
				else _mem.WritePtr( p.Add( 12 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 20 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 20 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 16 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 12 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_cbrushside_t( _dst.Add( _k * 12 ), false );
					}
				}
				else _mem.WritePtr( p.Add( 20 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 28 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 28 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 24 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 20 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_cLeafBrushNode_s( _dst.Add( _k * 20 ), false );
					}
				}
				else _mem.WritePtr( p.Add( 28 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 36 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 36 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 32 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
				else _mem.WritePtr( p.Add( 36 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 44 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 44 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 40 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 12 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 52 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 52 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 48 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 60 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 128 );
					_mem.WritePtr( p.Add( 60 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 56 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 96 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_cbrush_t( _dst.Add( _k * 96 ), false );
					}
				}
				else _mem.WritePtr( p.Add( 60 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 64 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 128 );
					_mem.WritePtr( p.Add( 64 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 56 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 24 );
					}
				}
				else _mem.WritePtr( p.Add( 64 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 68 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 68 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 56 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 4 );
					}
				}
				else _mem.WritePtr( p.Add( 68 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
	}

	void Load_ClipMaterial( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		LoadXString( p.Add( 0 ), false );
	}

	void Load_CodeConstantSource( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 20 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 0 ), _dst );
					_mem.LoadInBlock( 1 );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					Load_CodeConstantSource( _dst, true );
				}
			}
		}
	}

	void Load_Collmap( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 4 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 0 ), _dst );
					Load_PhysGeomList( _dst, true );
				}
			}
		}
	}

	void Load_ComPrimaryLight( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 196 );
		LoadXString( p.Add( 192 ), false );
	}

	void Load_ComWorld( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 16 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 12 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 12 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 8 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 196 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_ComPrimaryLight( _dst.Add( _k * 196 ), false );
					}
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_DestructibleDef( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 24 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		LoadPtr_XModel( p.Add( 4 ) );
		LoadPtr_XModel( p.Add( 8 ) );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 16 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 16 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 12 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 312 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_DestructiblePiece( _dst.Add( _k * 312 ), false );
					}
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_DestructiblePiece( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 312 );
		for ( int _i = 0; _i < 5; _i++ )
			Load_DestructibleStage( p.Add( 0 ).Add( _i * 48 ), false );
		LoadPtr_PhysConstraints( p.Add( 268 ) );
		LoadXString( p.Add( 276 ), false );
		LoadPtr_FxEffectDef( p.Add( 280 ) );
		LoadXString( p.Add( 284 ), false );
	}

	void Load_DestructibleStage( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 48 );
		LoadPtr_FxEffectDef( p.Add( 16 ) );
		LoadXString( p.Add( 20 ), false );
		LoadXString( p.Add( 24 ), false );
		LoadXString( p.Add( 28 ), false );
		for ( int _i = 0; _i < 3; _i++ )
		{
			LoadPtr_XModel( p.Add( 32 ).Add( _i * 4 ) );
		}
		LoadPtr_PhysPreset( p.Add( 44 ) );
	}

	void Load_DevGraph( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 32 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 0 ), _dst );
					_mem.LoadInBlock( 8 );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					_mem.LoadInBlock( 4 );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 16 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 16 ), _dst );
					_mem.LoadInBlock( 0 );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 20 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 20 ), _dst );
					_mem.LoadInBlock( 0 );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 24 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 24 ), _dst );
					_mem.LoadInBlock( 0 );
				}
			}
		}
	}

	void Load_DvarLimits( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 16 );
		Load___anon_12( p.Add( 0 ), false );
	}

	void Load_DvarValue( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 16 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 0 ), _dst );
					_mem.LoadInBlock( 1 );
				}
			}
		}
	}

	void Load_DynEntityDef( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 84 );
		LoadPtr_XModel( p.Add( 32 ) );
		LoadPtr_XModel( p.Add( 36 ) );
		LoadPtr_FxEffectDef( p.Add( 44 ) );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 52 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 52 ), _dst );
					Load_XModelPieces( _dst, true );
				}
				else _mem.WritePtr( p.Add( 52 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		LoadPtr_PhysPreset( p.Add( 56 ) );
	}

	void Load_EmblemBGCategory( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		LoadXString( p.Add( 0 ), false );
		LoadXString( p.Add( 4 ), false );
	}

	void Load_EmblemBackground( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 36 );
		LoadPtr_Material( p.Add( 0 ) );
		LoadXString( p.Add( 4 ), false );
	}

	void Load_EmblemCategory( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		LoadXString( p.Add( 0 ), false );
		LoadXString( p.Add( 4 ), false );
	}

	void Load_EmblemIcon( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 36 );
		LoadPtr_GfxImage( p.Add( 0 ) );
		LoadXString( p.Add( 4 ), false );
	}

	void Load_EmblemIconType( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		LoadXString( p.Add( 0 ), false );
		LoadXString( p.Add( 4 ), false );
	}

	void Load_EmblemSet( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 60 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 4 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 12 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 16 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 16 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 12 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 8 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_EmblemCategory( _dst.Add( _k * 8 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 24 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 24 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 20 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 8 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_EmblemIconType( _dst.Add( _k * 8 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 32 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 32 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 20 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 8 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_EmblemBGCategory( _dst.Add( _k * 8 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 40 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 40 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 20 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 36 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_EmblemIcon( _dst.Add( _k * 36 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 48 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 48 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 44 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 36 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_EmblemBackground( _dst.Add( _k * 36 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 56 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 56 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 52 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_ExpressionStatement( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 16 );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 12 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 12 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 8 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 12 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_expressionRpn( _dst.Add( _k * 12 ), false );
					}
				}
				else _mem.WritePtr( p.Add( 12 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
	}

	void Load_FlameTable( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 484 );
		LoadXString( p.Add( 432 ), false );
		LoadPtr_Material( p.Add( 436 ) );
		LoadPtr_Material( p.Add( 440 ) );
		LoadPtr_Material( p.Add( 444 ) );
		LoadPtr_Material( p.Add( 448 ) );
		LoadPtr_Material( p.Add( 452 ) );
		LoadPtr_Material( p.Add( 456 ) );
		LoadPtr_Material( p.Add( 460 ) );
		LoadPtr_Material( p.Add( 464 ) );
		LoadXString( p.Add( 468 ), false );
		LoadXString( p.Add( 472 ), false );
		LoadXString( p.Add( 476 ), false );
		LoadXString( p.Add( 480 ), false );
	}

	void Load_FontIcon( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 20 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 12 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 12 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 4 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 24 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_FontIconEntry( _dst.Add( _k * 24 ), false );
					}
				}
				else _mem.WritePtr( p.Add( 12 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 16 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 16 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 8 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 8 );
					}
				}
				else _mem.WritePtr( p.Add( 16 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		_mem.PopBlock();
	}

	void Load_FontIconEntry( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 24 );
		Load_FontIconName( p.Add( 0 ), false );
		LoadPtr_Material( p.Add( 8 ) );
	}

	void Load_FontIconName( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		LoadXString( p.Add( 0 ), false );
	}

	void Load_Font_s( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 36 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		LoadPtr_Material( p.Add( 20 ) );
		LoadPtr_Material( p.Add( 24 ) );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 28 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 28 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 12 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 24 );
					}
				}
				else _mem.WritePtr( p.Add( 28 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 32 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 32 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 16 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 8 );
					}
				}
				else _mem.WritePtr( p.Add( 32 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		_mem.PopBlock();
	}

	void Load_FootstepFXTableDef( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 132 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		for ( int _i = 0; _i < 32; _i++ )
		{
			LoadPtr_FxEffectDef( p.Add( 4 ).Add( _i * 4 ) );
		}
		_mem.PopBlock();
	}

	void Load_FootstepTableDef( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 900 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		_mem.PopBlock();
	}

	void Load_FxEffectDef( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 76 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 28 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 28 ), _dst );
					int _cnt = ((int)_mem.ReadInt16( p, 8 )) + ((int)_mem.ReadInt16( p, 10 )) + ((int)_mem.ReadInt16( p, 12 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 292 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_FxElemDef( _dst.Add( _k * 292 ), false );
					}
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_FxEffectDefRef( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 4 );
		LoadXString( p.Add( 0 ), false );
	}

	void Load_FxElemDef( ZonePtr p, bool atStreamStart )
	{
		var prev_FxElemDef = _cur_FxElemDef;
		_cur_FxElemDef = p;
		if ( atStreamStart ) _mem.LoadInBlock( 292 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 188 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 188 ), _dst );
					int _cnt = ((int)_mem.ReadSByte( p, 186 )) + 1;
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 96 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 192 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 192 ), _dst );
					int _cnt = ((int)_mem.ReadSByte( p, 187 )) + 1;
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 48 );
					}
				}
			}
		}
		Load_FxElemDefVisuals( p.Add( 196 ), false );
		Load_FxEffectDefRef( p.Add( 224 ), false );
		Load_FxEffectDefRef( p.Add( 228 ), false );
		Load_FxEffectDefRef( p.Add( 232 ), false );
		Load_FxEffectDefRef( p.Add( 252 ), false );
		Load_FxElemExtendedDefPtr( p.Add( 256 ), false );
		Load_FxElemSpawnSound( p.Add( 280 ), false );
		_cur_FxElemDef = prev_FxElemDef;
	}

	void Load_FxElemDefVisuals( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 4 );
		if ( ((int)_mem.ReadSByte( _cur_FxElemDef, 184 )) == 11 )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( 4 );
						_mem.WritePtr( p.Add( 0 ), _dst );
						int _cnt = ((int)_mem.ReadSByte( _cur_FxElemDef, 185 ));
						if ( _cnt > 0 )
						{
							_mem.LoadInBlock( _cnt * 8 );
							for ( int _k = 0; _k < _cnt; _k++ )
								Load_FxElemMarkVisuals( _dst.Add( _k * 8 ), false );
						}
					}
				}
			}
		}
		else if ( ((int)_mem.ReadSByte( _cur_FxElemDef, 185 )) > 1 )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( 4 );
						_mem.WritePtr( p.Add( 0 ), _dst );
						int _cnt = ((int)_mem.ReadSByte( _cur_FxElemDef, 185 ));
						if ( _cnt > 0 )
						{
							_mem.LoadInBlock( _cnt * 4 );
							for ( int _k = 0; _k < _cnt; _k++ )
								Load_FxElemVisuals( _dst.Add( _k * 4 ), false );
						}
					}
				}
			}
		}
		else
		{
			Load_FxElemVisuals( p.Add( 0 ), false );
		}
	}

	void Load_FxElemExtendedDefPtr( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 4 );
		if ( ((int)_mem.ReadSByte( _cur_FxElemDef, 184 )) == 5 )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( 4 );
						_mem.WritePtr( p.Add( 0 ), _dst );
						Load_FxTrailDef( _dst, true );
					}
				}
			}
		}
		else if ( ((int)_mem.ReadSByte( _cur_FxElemDef, 184 )) == 9 )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( 4 );
						_mem.WritePtr( p.Add( 0 ), _dst );
						_mem.LoadInBlock( 12 );
					}
				}
			}
		}
		else
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( 1 );
						_mem.WritePtr( p.Add( 0 ), _dst );
						_mem.LoadInBlock( 1 );
					}
				}
			}
		}
	}

	void Load_FxElemMarkVisuals( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		for ( int _i = 0; _i < 2; _i++ )
		{
			LoadPtr_Material( p.Add( 0 ).Add( _i * 4 ) );
		}
	}

	void Load_FxElemSpawnSound( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 4 );
		LoadXString( p.Add( 0 ), false );
	}

	void Load_FxElemVisuals( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 4 );
		if ( ((int)_mem.ReadSByte( _cur_FxElemDef, 184 )) == 0 || ((int)_mem.ReadSByte( _cur_FxElemDef, 184 )) == 1 || ((int)_mem.ReadSByte( _cur_FxElemDef, 184 )) == 2 || ((int)_mem.ReadSByte( _cur_FxElemDef, 184 )) == 3 || ((int)_mem.ReadSByte( _cur_FxElemDef, 184 )) == 4 || ((int)_mem.ReadSByte( _cur_FxElemDef, 184 )) == 5 || ((int)_mem.ReadSByte( _cur_FxElemDef, 184 )) == 6 )
		{
			LoadPtr_Material( p.Add( 0 ) );
		}
		else if ( ((int)_mem.ReadSByte( _cur_FxElemDef, 184 )) == 7 )
		{
			LoadPtr_XModel( p.Add( 0 ) );
		}
		else if ( ((int)_mem.ReadSByte( _cur_FxElemDef, 184 )) == 12 )
		{
			Load_FxEffectDefRef( p.Add( 0 ), false );
		}
		else if ( ((int)_mem.ReadSByte( _cur_FxElemDef, 184 )) == 10 )
		{
			LoadXString( p.Add( 0 ), false );
		}
		else if ( ((int)_mem.ReadSByte( _cur_FxElemDef, 184 )) == 9 )
		{
			LoadPtr_GfxLightDef( p.Add( 0 ) );
		}
	}

	void Load_FxImpactEntry( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 144 );
		for ( int _i = 0; _i < 32; _i++ )
		{
			LoadPtr_FxEffectDef( p.Add( 0 ).Add( _i * 4 ) );
		}
		for ( int _i = 0; _i < 4; _i++ )
		{
			LoadPtr_FxEffectDef( p.Add( 128 ).Add( _i * 4 ) );
		}
	}

	void Load_FxImpactTable( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					int _cnt = 21;
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 144 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_FxImpactEntry( _dst.Add( _k * 144 ), false );
					}
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_FxTrailDef( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 28 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 16 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 16 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 12 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 20 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 24 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 24 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 20 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
			}
		}
	}

	void Load_GameWorldMp( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 44 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		Load_PathData( p.Add( 4 ), false );
		_mem.PopBlock();
	}

	void Load_GameWorldSp( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 44 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		Load_PathData( p.Add( 4 ), false );
		_mem.PopBlock();
	}

	void Load_GenericEventHandler( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					Load_GenericEventScript( _dst, true );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					Load_GenericEventHandler( _dst, true );
				}
			}
		}
	}

	void Load_GenericEventScript( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 44 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 0 ), _dst );
					Load_ScriptCondition( _dst, true );
				}
			}
		}
		Load_ExpressionStatement( p.Add( 4 ), false );
		LoadXString( p.Add( 28 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 40 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 40 ), _dst );
					Load_GenericEventScript( _dst, true );
				}
			}
		}
	}

	void Load_GfxAabbTree( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 40 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 32 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 32 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 30 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
				else _mem.WritePtr( p.Add( 32 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
	}

	void Load_GfxCell( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 48 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 28 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 28 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 24 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 40 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_GfxAabbTree( _dst.Add( _k * 40 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 36 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 36 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 32 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 92 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_GfxPortal( _dst.Add( _k * 92 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 44 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 44 ), _dst );
					int _cnt = ((int)_mem.ReadSByte( p, 40 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
	}

	void Load_GfxImage( ZonePtr p, bool atStreamStart )
	{
		var prev_GfxImage = _cur_GfxImage;
		_cur_GfxImage = p;
		if ( atStreamStart ) _mem.LoadInBlock( 80 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 72 ), false );
		Load_GfxTexture( p.Add( 0 ), false );
		_mem.PopBlock();
		_cur_GfxImage = prev_GfxImage;
	}

	void Load_GfxImageLoadDef( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		int resSize = _mem.ReadInt32( p, 8 );
		if ( resSize > 0 ) _mem.LoadInBlock( resSize );
		// Action: LoadImageData -> snapshot into Heap and patch GfxImage.texture.loadDef
		var snap = _mem.SnapshotToHeap( p, 12 + Math.Max( resSize, 0 ) );
		_mem.WritePtr( _cur_GfxImage.Add( 0 ), snap );
	}

	void Load_GfxLight( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 352 );
		LoadPtr_GfxLightDef( p.Add( 336 ) );
	}

	void Load_GfxLightDef( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 16 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		Load_GfxLightImage( p.Add( 4 ), false );
		_mem.PopBlock();
	}

	void Load_GfxLightGrid( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 72 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 28 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 28 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 10 + (((int)_mem.ReadUInt32( p, 20 ))) * 2 )) - ((int)_mem.ReadUInt16( p, 4 + (((int)_mem.ReadUInt32( p, 20 ))) * 2 )) + 1;
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 36 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 36 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 32 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 44 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 44 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 40 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 4 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 52 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 52 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 48 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 168 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 60 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 60 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 56 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 54 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 68 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 68 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 64 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 40 );
					}
				}
			}
		}
	}

	void Load_GfxLightImage( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		LoadPtr_GfxImage( p.Add( 0 ) );
	}

	void Load_GfxLightRegion( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 0 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 80 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_GfxLightRegionHull( _dst.Add( _k * 80 ), false );
					}
				}
			}
		}
	}

	void Load_GfxLightRegionHull( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 80 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 76 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 76 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 72 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 20 );
					}
				}
			}
		}
	}

	void Load_GfxLightmapArray( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		LoadPtr_GfxImage( p.Add( 0 ) );
		LoadPtr_GfxImage( p.Add( 4 ) );
	}

	void Load_GfxPixelShaderLoadDef( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 0 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 4 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
	}

	void Load_GfxPortal( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 92 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 32 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 32 ), _dst );
					Load_GfxCell( _dst, true );
				}
				else _mem.WritePtr( p.Add( 32 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 36 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 36 ), _dst );
					int _cnt = ((int)_mem.ReadSByte( p, 40 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 12 );
					}
				}
			}
		}
	}

	void Load_GfxPortalWritable( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					_mem.LoadInBlock( 8 );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					Load_GfxPortal( _dst, true );
				}
			}
		}
	}

	void Load_GfxReflectionProbe( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 76 );
		LoadPtr_GfxImage( p.Add( 60 ) );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 64 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 64 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 68 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 96 );
					}
				}
			}
		}
	}

	void Load_GfxShadowGeometry( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 0 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 2 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
			}
		}
	}

	void Load_GfxStaticModelDrawInst( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 152 );
		LoadPtr_XModel( p.Add( 56 ) );
		for ( int _i = 0; _i < 4; _i++ )
			Load_GfxStaticModelLmapVertexInfo( p.Add( 104 ).Add( _i * 12 ), false );
	}

	void Load_GfxStaticModelLmapVertexInfo( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 0 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 8 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 4 );
					}
				}
			}
		}
	}

	void Load_GfxSurface( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 80 );
		LoadPtr_Material( p.Add( 48 ) );
	}

	void Load_GfxTexture( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 4 );
		_mem.PushBlock( ZoneMemory.BlockTemp );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing || _raw == ZoneMemory.PtrInsert )
				{
					var _dst = _mem.Alloc( 4 );
					uint _ins = _raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
					_mem.WritePtr( p.Add( 0 ), _dst );
					Load_GfxImageLoadDef( _dst, true );
					if ( _raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( _ins, _mem.ReadPtr( p.Add( 0 ), 0 ) );
				}
				else _mem.WritePtr( p.Add( 0 ), _mem.ResolveOffsetToAlias( _raw ) );
			}
		}
		_mem.PopBlock();
	}

	void Load_GfxVertexShaderLoadDef( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 0 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 4 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
	}

	void Load_GfxWaterBuffer( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 0 )) / 16;
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 16 );
					}
				}
			}
		}
	}

	void Load_GfxWorld( ZonePtr p, bool atStreamStart )
	{
		var prev_GfxWorld = _cur_GfxWorld;
		_cur_GfxWorld = p;
		if ( atStreamStart ) _mem.LoadInBlock( 1028 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		LoadXString( p.Add( 4 ), false );
		Load_GfxWorldStreamInfo( p.Add( 20 ), false );
		LoadXString( p.Add( 36 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 256 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 16 );
					_mem.WritePtr( p.Add( 256 ), _dst );
					Load_GfxLight( _dst, true );
				}
				else _mem.WritePtr( p.Add( 256 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 272 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 272 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 268 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 32 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 280 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 280 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 276 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 16 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 288 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 288 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 284 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 16 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 296 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 296 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 292 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 24 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 304 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 304 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 300 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 16 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 312 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 312 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 308 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 100 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 320 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 320 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 316 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 16 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 328 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 328 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 324 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 48 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 336 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 336 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 332 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 16 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 344 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 344 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 340 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 36 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 352 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 352 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 348 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 16 );
					}
				}
			}
		}
		Load_GfxWorldDpvsPlanes( p.Add( 372 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 392 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 392 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 372 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 48 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_GfxCell( _dst.Add( _k * 48 ), false );
					}
				}
			}
		}
		Load_GfxWorldDraw( p.Add( 396 ), false );
		Load_GfxLightGrid( p.Add( 464 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 540 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 16 );
					_mem.WritePtr( p.Add( 540 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 536 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 64 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 576 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 576 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 572 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 8 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_MaterialMemory( _dst.Add( _k * 8 ), false );
					}
				}
			}
		}
		Load_sunflare_t( p.Add( 580 ), false );
		LoadPtr_GfxImage( p.Add( 740 ) );
		_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 744 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 744 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 372 )) * ( ( ((int)_mem.ReadInt32( p, 372 )) + 31 ) / 32 );
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 4 );
				}
			}
		}
		_mem.PopBlock();
		_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 748 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 748 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 908 + (0) * 4 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 8 );
				}
			}
		}
		_mem.PopBlock();
		_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 752 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 752 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 908 + (1) * 4 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 4 );
				}
			}
		}
		_mem.PopBlock();
		_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 756 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 756 ), _dst );
					int _cnt = ( ((int)_mem.ReadUInt32( p, 264 )) - ((int)_mem.ReadUInt32( p, 260 )) - 1 ) * 0x2000;
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 4 );
				}
			}
		}
		_mem.PopBlock();
		_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 760 ).Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 760 ).Add( 0 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 908 + (0) * 4 )) * ( ((int)_mem.ReadUInt32( p, 264 )) - ((int)_mem.ReadUInt32( p, 260 )) - 1 );
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 4 );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 760 ).Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 760 ).Add( 4 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 908 + (1) * 4 )) * ( ((int)_mem.ReadUInt32( p, 264 )) - ((int)_mem.ReadUInt32( p, 260 )) - 1 );
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 4 );
				}
			}
		}
		_mem.PopBlock();
		{
			uint _raw = _mem.ReadUInt32( p.Add( 772 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 16 );
					_mem.WritePtr( p.Add( 772 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 768 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 96 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_SSkinInstance( _dst.Add( _k * 96 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 776 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 776 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 264 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 12 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_GfxShadowGeometry( _dst.Add( _k * 12 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 780 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 780 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 264 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 8 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_GfxLightRegion( _dst.Add( _k * 8 ), false );
					}
				}
			}
		}
		Load_GfxWorldDpvsStatic( p.Add( 784 ), false );
		Load_GfxWorldDpvsDynamic( p.Add( 900 ), false );
		for ( int _i = 0; _i < 2; _i++ )
			Load_GfxWaterBuffer( p.Add( 956 ).Add( _i * 8 ), false );
		LoadPtr_Material( p.Add( 972 ) );
		LoadPtr_Material( p.Add( 976 ) );
		LoadPtr_Material( p.Add( 980 ) );
		LoadPtr_Material( p.Add( 984 ) );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 992 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 992 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 988 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 68 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 1000 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 1000 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 996 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 24 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 1012 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 1012 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 1004 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 56 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 1016 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 1016 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 1008 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 32 );
					}
				}
			}
		}
		_mem.PopBlock();
		_cur_GfxWorld = prev_GfxWorld;
	}

	void Load_GfxWorldDpvsDynamic( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 52 );
		_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 16 ).Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 16 ).Add( 0 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 0 + (0) * 4 )) * ((int)_mem.ReadInt32( _cur_GfxWorld, 372 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 4 );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 16 ).Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 16 ).Add( 4 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 0 + (1) * 4 )) * ((int)_mem.ReadInt32( _cur_GfxWorld, 372 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 4 );
				}
			}
		}
		_mem.PopBlock();
		_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 24 ).Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 16 );
					_mem.WritePtr( p.Add( 24 ).Add( 0 ), _dst );
					int _cnt = 32 * ((int)_mem.ReadUInt32( p, 0 + (0) * 4 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 1 );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 24 ).Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 16 );
					_mem.WritePtr( p.Add( 24 ).Add( 4 ), _dst );
					int _cnt = 32 * ((int)_mem.ReadUInt32( p, 0 + (0) * 4 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 1 );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 24 ).Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 16 );
					_mem.WritePtr( p.Add( 24 ).Add( 8 ), _dst );
					int _cnt = 32 * ((int)_mem.ReadUInt32( p, 0 + (0) * 4 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 1 );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 24 ).Add( 12 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 16 );
					_mem.WritePtr( p.Add( 24 ).Add( 12 ), _dst );
					int _cnt = 32 * ((int)_mem.ReadUInt32( p, 0 + (1) * 4 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 1 );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 24 ).Add( 16 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 16 );
					_mem.WritePtr( p.Add( 24 ).Add( 16 ), _dst );
					int _cnt = 32 * ((int)_mem.ReadUInt32( p, 0 + (1) * 4 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 1 );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 24 ).Add( 20 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 16 );
					_mem.WritePtr( p.Add( 24 ).Add( 20 ), _dst );
					int _cnt = 32 * ((int)_mem.ReadUInt32( p, 0 + (1) * 4 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 1 );
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_GfxWorldDpvsPlanes( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 16 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( _cur_GfxWorld, 8 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 20 );
					}
				}
				else _mem.WritePtr( p.Add( 4 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( _cur_GfxWorld, 12 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
			}
		}
		_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 12 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 12 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 0 )) * 0x200;
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 4 );
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_GfxWorldDpvsStatic( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 116 );
		_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
		for ( int _i = 0; _i < 3; _i++ )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 48 ).Add( _i * 4 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( 128 );
						_mem.WritePtr( p.Add( 48 ).Add( _i * 4 ), _dst );
						_mem.LoadInBlock( 1 );
					}
				}
			}
		}
		_mem.PopBlock();
		_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
		for ( int _i = 0; _i < 3; _i++ )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 60 ).Add( _i * 4 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( 128 );
						_mem.WritePtr( p.Add( 60 ).Add( _i * 4 ), _dst );
						_mem.LoadInBlock( 1 );
					}
				}
			}
		}
		_mem.PopBlock();
		_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 72 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 128 );
					_mem.WritePtr( p.Add( 72 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 40 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 1 );
				}
			}
		}
		_mem.PopBlock();
		_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 76 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 128 );
					_mem.WritePtr( p.Add( 76 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 44 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 1 );
				}
			}
		}
		_mem.PopBlock();
		_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 100 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 128 );
					_mem.WritePtr( p.Add( 100 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 44 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 1 );
				}
			}
		}
		_mem.PopBlock();
		_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 104 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 128 );
					_mem.WritePtr( p.Add( 104 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 44 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 1 );
				}
			}
		}
		_mem.PopBlock();
		{
			uint _raw = _mem.ReadUInt32( p.Add( 108 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 128 );
					_mem.WritePtr( p.Add( 108 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 40 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 80 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 80 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 4 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 84 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 84 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 0 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 36 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 88 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 16 );
					_mem.WritePtr( p.Add( 88 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( _cur_GfxWorld, 16 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 80 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_GfxSurface( _dst.Add( _k * 80 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 92 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 92 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 0 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 152 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_GfxStaticModelDrawInst( _dst.Add( _k * 152 ), false );
					}
				}
			}
		}
		_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 96 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 96 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 4 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 8 );
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_GfxWorldDraw( ZonePtr p, bool atStreamStart )
	{
		var prev_GfxWorldDraw = _cur_GfxWorldDraw;
		_cur_GfxWorldDraw = p;
		if ( atStreamStart ) _mem.LoadInBlock( 68 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 0 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 76 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_GfxReflectionProbe( _dst.Add( _k * 76 ), false );
					}
				}
			}
		}
		_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 0 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 4 );
				}
			}
		}
		_mem.PopBlock();
		{
			uint _raw = _mem.ReadUInt32( p.Add( 16 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 16 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 12 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 8 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_GfxLightmapArray( _dst.Add( _k * 8 ), false );
					}
				}
			}
		}
		_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 20 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 20 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 12 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 4 );
				}
			}
		}
		_mem.PopBlock();
		_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 24 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 24 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 12 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 4 );
				}
			}
		}
		_mem.PopBlock();
		Load_GfxWorldVertexData0( p.Add( 36 ), false );
		Load_GfxWorldVertexData1( p.Add( 48 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 60 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 60 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 56 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
			}
		}
		_cur_GfxWorldDraw = prev_GfxWorldDraw;
	}

	void Load_GfxWorldStreamInfo( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 16 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 16 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 0 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 48 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 12 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 12 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 8 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 4 );
					}
				}
			}
		}
	}

	void Load_GfxWorldVertexData0( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 128 );
					_mem.WritePtr( p.Add( 0 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( _cur_GfxWorldDraw, 32 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
	}

	void Load_GfxWorldVertexData1( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 128 );
					_mem.WritePtr( p.Add( 0 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( _cur_GfxWorldDraw, 44 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
	}

	void Load_Glass( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 140 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 16 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 16 ), _dst );
					Load_GlassDef( _dst, true );
				}
				else _mem.WritePtr( p.Add( 16 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 80 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 80 ), _dst );
					int _cnt = ((int)_mem.ReadSByte( p, 77 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 8 );
					}
				}
			}
		}
	}

	void Load_GlassDef( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 60 );
		LoadXString( p.Add( 0 ), false );
		LoadPtr_Material( p.Add( 28 ) );
		LoadPtr_Material( p.Add( 32 ) );
		LoadPtr_Material( p.Add( 36 ) );
		LoadXString( p.Add( 40 ), false );
		LoadXString( p.Add( 44 ), false );
		LoadXString( p.Add( 48 ), false );
		LoadPtr_FxEffectDef( p.Add( 52 ) );
		LoadPtr_FxEffectDef( p.Add( 56 ) );
	}

	void Load_Glasses( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 56 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 4 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 140 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_Glass( _dst.Add( _k * 140 ), false );
					}
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_GraphFloat( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 360 );
		Load_DevGraph( p.Add( 328 ), false );
	}

	void Load_ItemKeyHandler( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					Load_GenericEventScript( _dst, true );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					Load_ItemKeyHandler( _dst, true );
				}
			}
		}
	}

	void Load_KeyValuePair( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		LoadXString( p.Add( 8 ), false );
	}

	void Load_KeyValuePairs( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 4 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 12 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_KeyValuePair( _dst.Add( _k * 12 ), false );
					}
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_LbColumnDef( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 44 );
		LoadXString( p.Add( 0 ), false );
		LoadXString( p.Add( 16 ), false );
		LoadXString( p.Add( 32 ), false );
	}

	void Load_LeaderboardDef( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 36 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 24 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 24 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 8 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 44 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_LbColumnDef( _dst.Add( _k * 44 ), false );
					}
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_LocalizeEntry( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		LoadXString( p.Add( 4 ), false );
		_mem.PopBlock();
	}

	void Load_MapEnts( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 36 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 8 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
		Load_MapTriggers( p.Add( 12 ), false );
		_mem.PopBlock();
	}

	void Load_MapTriggers( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 24 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 0 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 8 );
					}
				}
				else _mem.WritePtr( p.Add( 4 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 12 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 12 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 8 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 32 );
					}
				}
				else _mem.WritePtr( p.Add( 12 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 20 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 20 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 16 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 20 );
					}
				}
				else _mem.WritePtr( p.Add( 20 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
	}

	void Load_Material( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 112 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		Load_MaterialInfo( p.Add( 0 ), false );
		LoadPtr_MaterialTechniqueSet( p.Add( 92 ) );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 96 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 96 ), _dst );
					int _cnt = ((int)_mem.ReadByte( p, 84 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 16 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_MaterialTextureDef( _dst.Add( _k * 16 ), false );
					}
				}
				else _mem.WritePtr( p.Add( 96 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 100 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 16 );
					_mem.WritePtr( p.Add( 100 ), _dst );
					int _cnt = ((int)_mem.ReadByte( p, 85 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 32 );
					}
				}
				else _mem.WritePtr( p.Add( 100 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 104 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 8 );
					_mem.WritePtr( p.Add( 104 ), _dst );
					int _cnt = ((int)_mem.ReadByte( p, 86 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 20 );
					}
				}
				else _mem.WritePtr( p.Add( 104 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		LoadPtr_Material( p.Add( 108 ) );
		_mem.PopBlock();
	}

	void Load_MaterialArgumentDef( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 4 );
		if ( ((int)_mem.ReadUInt16( _cur_MaterialShaderArgument, 0 )) == 1 || ((int)_mem.ReadUInt16( _cur_MaterialShaderArgument, 0 )) == 7 )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
				if ( _raw != 0 )
				{
					if ( _raw == ZoneMemory.PtrFollowing )
					{
						var _dst = _mem.Alloc( 4 );
						_mem.WritePtr( p.Add( 0 ), _dst );
						_mem.LoadInBlock( 16 );
					}
					else _mem.WritePtr( p.Add( 0 ), _mem.ResolveOffsetToPointer( _raw ) );
				}
			}
		}
	}

	void Load_MaterialInfo( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 48 );
		LoadXString( p.Add( 0 ), false );
	}

	void Load_MaterialMemory( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		LoadPtr_Material( p.Add( 0 ) );
	}

	void Load_MaterialPass( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 24 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					Load_MaterialVertexShader( _dst, true );
				}
				else _mem.WritePtr( p.Add( 4 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 0 ), _dst );
					_mem.LoadInBlock( 116 );
				}
				else _mem.WritePtr( p.Add( 0 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					Load_MaterialPixelShader( _dst, true );
				}
				else _mem.WritePtr( p.Add( 8 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 20 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 20 ), _dst );
					int _cnt = ((int)_mem.ReadByte( p, 12 )) + ((int)_mem.ReadByte( p, 13 )) + ((int)_mem.ReadByte( p, 14 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 12 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_MaterialShaderArgument( _dst.Add( _k * 12 ), false );
					}
				}
			}
		}
	}

	void Load_MaterialPixelShader( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 16 );
		LoadXString( p.Add( 0 ), false );
		Load_MaterialPixelShaderProgram( p.Add( 4 ), false );
	}

	void Load_MaterialPixelShaderProgram( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		Load_GfxPixelShaderLoadDef( p.Add( 4 ), false );
	}

	void Load_MaterialShaderArgument( ZonePtr p, bool atStreamStart )
	{
		var prev_MaterialShaderArgument = _cur_MaterialShaderArgument;
		_cur_MaterialShaderArgument = p;
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		Load_MaterialArgumentDef( p.Add( 8 ), false );
		_cur_MaterialShaderArgument = prev_MaterialShaderArgument;
	}

	void Load_MaterialTechnique( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		int passCount = _mem.ReadUInt16( p, 6 );
		if ( passCount > 0 ) _mem.LoadInBlock( passCount * 24 );
		// reorder: passArray before name
		for ( int i = 0; i < passCount; i++ )
			Load_MaterialPass( p.Add( 8 + i * 24 ), false );
		LoadXString( p.Add( 0 ), false );
	}

	void Load_MaterialTechniqueSet( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 152 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		for ( int _i = 0; _i < 36; _i++ )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 8 ).Add( _i * 4 ), 0 );
				if ( _raw != 0 )
				{
					if ( _raw == ZoneMemory.PtrFollowing )
					{
						var _dst = _mem.Alloc( 4 );
						_mem.WritePtr( p.Add( 8 ).Add( _i * 4 ), _dst );
						Load_MaterialTechnique( _dst, true );
					}
					else _mem.WritePtr( p.Add( 8 ).Add( _i * 4 ), _mem.ResolveOffsetToPointer( _raw ) );
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_MaterialTextureDef( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 16 );
		LoadPtr_GfxImage( p.Add( 12 ) );
	}

	void Load_MaterialTypeInfo( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 0 ), _dst );
					_mem.LoadInBlock( 1 );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					_mem.LoadInBlock( 1 );
				}
			}
		}
	}

	void Load_MaterialVertexShader( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 16 );
		LoadXString( p.Add( 0 ), false );
		Load_MaterialVertexShaderProgram( p.Add( 4 ), false );
	}

	void Load_MaterialVertexShaderProgram( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		Load_GfxVertexShaderLoadDef( p.Add( 4 ), false );
	}

	void Load_MemoryBlock( ZonePtr p, bool atStreamStart )
	{
		var prev_MemoryBlock = _cur_MemoryBlock;
		_cur_MemoryBlock = p;
		if ( atStreamStart ) _mem.LoadInBlock( 20 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		Load_MemoryBlockData( p.Add( 16 ), false );
		_mem.PopBlock();
		_cur_MemoryBlock = prev_MemoryBlock;
	}

	void Load_MemoryBlockData( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 4 );
		if ( ((((int)_mem.ReadByte( _cur_MemoryBlock, 4 ))) != 0) )
		{
			_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
			{
				uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( ((int)_mem.ReadUInt32( _cur_MemoryBlock, 12 )) );
						_mem.WritePtr( p.Add( 0 ), _dst );
						int _cnt = ((int)_mem.ReadUInt32( _cur_MemoryBlock, 8 ));
						if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
			_mem.PopBlock();
		}
		else if ( ((((int)_mem.ReadByte( _cur_MemoryBlock, 5 ))) != 0) )
		{
			_mem.PushBlock( ZoneMemory.BlockRuntimePhysical );
			{
				uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( ((int)_mem.ReadUInt32( _cur_MemoryBlock, 12 )) );
						_mem.WritePtr( p.Add( 0 ), _dst );
						int _cnt = ((int)_mem.ReadUInt32( _cur_MemoryBlock, 8 ));
						if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
			_mem.PopBlock();
		}
		else if ( ((((int)_mem.ReadByte( _cur_MemoryBlock, 6 ))) != 0) )
		{
			_mem.PushBlock( ZoneMemory.BlockStreamerReserve );
			{
				uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( ((int)_mem.ReadUInt32( _cur_MemoryBlock, 12 )) );
						_mem.WritePtr( p.Add( 0 ), _dst );
						int _cnt = ((int)_mem.ReadUInt32( _cur_MemoryBlock, 8 ));
						if ( _cnt > 0 )
						{
							_mem.LoadInBlock( _cnt * 1 );
						}
					}
				}
			}
			_mem.PopBlock();
		}
	}

	void Load_MenuCell( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 4 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
	}

	void Load_MenuList( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					int _cnt = ((int)_mem.ReadInt32( p, 4 ));
					var _arr = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _arr );
					_mem.LoadInBlock( _cnt * 4 );
					for ( int _k = 0; _k < _cnt; _k++ )
					{
						LoadPtr_menuDef_t( _arr.Add( _k * 4 ) );
					}
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_MenuRow( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 24 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 0 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( _cur_listBoxDef_s, 28 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 12 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_MenuCell( _dst.Add( _k * 12 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					int _cnt = 32;
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					int _cnt = 32;
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
	}

	void Load_Operand( ZonePtr p, bool atStreamStart )
	{
		var prev_Operand = _cur_Operand;
		_cur_Operand = p;
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		Load_operandInternalDataUnion( p.Add( 4 ), false );
		_cur_Operand = prev_Operand;
	}

	void Load_PathData( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 40 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 0 )) + 128;
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 144 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_pathnode_t( _dst.Add( _k * 144 ), false );
					}
				}
			}
		}
		_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 12 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 16 );
					_mem.WritePtr( p.Add( 12 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 0 )) + 128;
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 16 );
				}
			}
		}
		_mem.PopBlock();
		{
			uint _raw = _mem.ReadUInt32( p.Add( 20 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 20 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 16 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 28 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 28 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 24 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 36 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 36 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 32 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 16 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_pathnode_tree_t( _dst.Add( _k * 16 ), false );
					}
				}
			}
		}
	}

	void Load_PhysConstraint( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 168 );
		LoadXString( p.Add( 20 ), false );
		LoadXString( p.Add( 36 ), false );
		LoadPtr_Material( p.Add( 140 ) );
	}

	void Load_PhysConstraints( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 2696 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		for ( int _i = 0; _i < 16; _i++ )
			Load_PhysConstraint( p.Add( 8 ).Add( _i * 168 ), false );
		_mem.PopBlock();
	}

	void Load_PhysGeomInfo( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 68 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 16 );
					_mem.WritePtr( p.Add( 0 ), _dst );
					Load_BrushWrapper( _dst, true );
				}
				else _mem.WritePtr( p.Add( 0 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
	}

	void Load_PhysGeomList( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 16 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 0 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 68 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_PhysGeomInfo( _dst.Add( _k * 68 ), false );
					}
				}
			}
		}
	}

	void Load_PhysPreset( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 84 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		LoadXString( p.Add( 28 ), false );
		_mem.PopBlock();
	}

	void Load_Qdb( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 32 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 4 )) + 1;
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_RawFile( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 16 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 4 )) + 1;
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_SSkinAnim( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 16 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 12 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 128 );
					_mem.WritePtr( p.Add( 12 ), _dst );
					int _cnt = 4 * ((int)_mem.ReadInt32( p, 4 )) * ((int)_mem.ReadInt32( p, 8 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 4 );
					}
				}
			}
		}
	}

	void Load_SSkinInstance( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 96 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 64 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 64 ), _dst );
					Load_SSkinShaders( _dst, true );
				}
				else _mem.WritePtr( p.Add( 64 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 68 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 68 ), _dst );
					Load_SSkinModel( _dst, true );
				}
				else _mem.WritePtr( p.Add( 68 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 72 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 72 ), _dst );
					Load_SSkinAnim( _dst, true );
				}
				else _mem.WritePtr( p.Add( 72 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 76 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 76 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 68 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 16 );
					}
				}
			}
		}
	}

	void Load_SSkinModel( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 16 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 0 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 16 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 12 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 12 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 4 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
			}
		}
	}

	void Load_SSkinShaders( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 20 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 128 );
					_mem.WritePtr( p.Add( 0 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 12 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 12 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 16 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
	}

	void Load_ScriptCondition( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 16 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 12 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 12 ), _dst );
					Load_ScriptCondition( _dst, true );
				}
			}
		}
	}

	void Load_ScriptParseTree( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 32 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 4 )) + 1;
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_SkinnedVertsDef( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		_mem.PopBlock();
	}

	void Load_Slug( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 32 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 4 )) + 1;
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_SndAlias( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 96 );
		LoadXString( p.Add( 0 ), false );
		LoadXString( p.Add( 8 ), false );
		LoadXString( p.Add( 12 ), false );
		LoadXString( p.Add( 20 ), false );
	}

	void Load_SndAliasList( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 20 );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 12 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 96 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_SndAlias( _dst.Add( _k * 96 ), false );
					}
				}
				else _mem.WritePtr( p.Add( 8 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
	}

	void Load_SndBank( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 4756 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 4 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 20 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_SndAliasList( _dst.Add( _k * 20 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 12 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 12 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 4 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 4 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 20 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 20 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 16 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 100 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 28 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 28 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 24 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 76 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_SndDuck( _dst.Add( _k * 76 ), false );
					}
				}
			}
		}
		Load_SndRuntimeAssetBank( p.Add( 32 ), false );
		Load_SndRuntimeAssetBank( p.Add( 2370 ), false );
		Load_SndLoadedAssets( p.Add( 4708 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4740 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 4740 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 4736 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 8 );
					}
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_SndDriverGlobals( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 68 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 4 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 80 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 16 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 16 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 12 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 100 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 24 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 24 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 20 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 60 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 32 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 32 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 28 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 36 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 40 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 40 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 36 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 36 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 48 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 48 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 44 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 240 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 56 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 56 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 52 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 60 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 64 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 64 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 60 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 100 );
					}
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_SndDuck( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 76 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 64 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 16 );
					_mem.WritePtr( p.Add( 64 ), _dst );
					int _cnt = 32;
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 4 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 68 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 16 );
					_mem.WritePtr( p.Add( 68 ), _dst );
					int _cnt = 32;
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 4 );
					}
				}
			}
		}
	}

	void Load_SndLoadedAssets( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 28 );
		LoadXString( p.Add( 0 ), false );
		LoadXString( p.Add( 4 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 16 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 16 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 12 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 20 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 24 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 2048 );
					_mem.WritePtr( p.Add( 24 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 20 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
	}

	void Load_SndPatch( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 4 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 4 );
					}
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_SndRuntimeAssetBank( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 2338 );
		LoadXString( p.Add( 0 ), false );
		LoadXString( p.Add( 4 ), false );
	}

	void Load_StringTable( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 20 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 12 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 12 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 4 )) * ((int)_mem.ReadInt32( p, 8 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 8 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_StringTableCell( _dst.Add( _k * 8 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 16 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 16 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 4 )) * ((int)_mem.ReadInt32( p, 8 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_StringTableCell( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		LoadXString( p.Add( 0 ), false );
	}

	void Load_TracerDef( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 128 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		LoadPtr_Material( p.Add( 8 ) );
		_mem.PopBlock();
	}

	void Load_UIAnimInfo( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 236 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					int _cnt = ((int)_mem.ReadInt32( p, 0 ));
					var _arr = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 4 ), _arr );
					_mem.LoadInBlock( _cnt * 4 );
					for ( int _k = 0; _k < _cnt; _k++ )
					{
						{
							uint _raw1 = _mem.ReadUInt32( _arr.Add( _k * 4 ), 0 );
							if ( _raw1 != 0 )
							{
								if ( true )
								{
									var _dst1 = _mem.Alloc( 4 );
									_mem.WritePtr( _arr.Add( _k * 4 ), _dst1 );
									Load_animParamsDef_t( _dst1, true );
								}
							}
						}
					}
				}
			}
		}
	}

	void Load_VehicleDef( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 2604 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		LoadXString( p.Add( 364 ), false );
		LoadXStringArray( p.Add( 412 ), 4, false );
		LoadXStringArray( p.Add( 664 ), 2, false );
		LoadXStringArray( p.Add( 680 ), 3, false );
		LoadXString( p.Add( 700 ), false );
		LoadXString( p.Add( 712 ), false );
		for ( int _i = 0; _i < 4; _i++ )
		{
			LoadPtr_XModel( p.Add( 748 ).Add( _i * 4 ) );
		}
		for ( int _i = 0; _i < 4; _i++ )
		{
			LoadPtr_XModel( p.Add( 772 ).Add( _i * 4 ) );
		}
		LoadPtr_XModel( p.Add( 804 ) );
		LoadPtr_XModel( p.Add( 808 ) );
		LoadPtr_XModel( p.Add( 812 ) );
		LoadPtr_XModel( p.Add( 816 ) );
		LoadPtr_FxEffectDef( p.Add( 824 ) );
		for ( int _i = 0; _i < 32; _i++ )
		{
			LoadPtr_FxEffectDef( p.Add( 832 ).Add( _i * 4 ) );
		}
		LoadPtr_FxEffectDef( p.Add( 960 ) );
		LoadXString( p.Add( 968 ), false );
		for ( int _i = 0; _i < 4; _i++ )
		{
			LoadPtr_FxEffectDef( p.Add( 972 ).Add( _i * 4 ) );
		}
		LoadPtr_FxEffectDef( p.Add( 996 ) );
		LoadPtr_FxEffectDef( p.Add( 1004 ) );
		LoadXString( p.Add( 1024 ), false );
		LoadXString( p.Add( 1028 ), false );
		LoadXString( p.Add( 1044 ), false );
		LoadXString( p.Add( 1104 ), false );
		LoadPtr_Material( p.Add( 1108 ) );
		LoadXString( p.Add( 1112 ), false );
		LoadXString( p.Add( 1120 ), false );
		LoadXString( p.Add( 1128 ), false );
		LoadXString( p.Add( 1136 ), false );
		LoadXString( p.Add( 1144 ), false );
		LoadXString( p.Add( 1152 ), false );
		LoadXString( p.Add( 1160 ), false );
		LoadXString( p.Add( 1168 ), false );
		LoadXString( p.Add( 1176 ), false );
		LoadXString( p.Add( 1184 ), false );
		LoadXString( p.Add( 1192 ), false );
		Load_VehicleParameter( p.Add( 1340 ), false );
		for ( int _i = 0; _i < 40; _i++ )
			Load_VehicleDriveBySound( p.Add( 1600 ).Add( _i * 12 ), false );
		Load_VehicleEngine( p.Add( 2088 ), false );
		LoadXString( p.Add( 2576 ), false );
		_mem.PopBlock();
	}

	void Load_VehicleDriveBySound( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		LoadXString( p.Add( 4 ), false );
	}

	void Load_VehicleEngine( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 456 );
		for ( int _i = 0; _i < 5; _i++ )
			Load_VehicleEngineSound( p.Add( 48 ).Add( _i * 28 ), false );
		for ( int _i = 0; _i < 5; _i++ )
			Load_VehicleEngineSound( p.Add( 188 ).Add( _i * 28 ), false );
	}

	void Load_VehicleEngineSound( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 28 );
		LoadXString( p.Add( 0 ), false );
	}

	void Load_VehicleParameter( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 252 );
		LoadXString( p.Add( 116 ), false );
	}

	void Load_WeaponAttachment( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 284 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		LoadXString( p.Add( 4 ), false );
		_mem.PopBlock();
	}

	void Load_WeaponAttachmentUnique( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 424 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		LoadXString( p.Add( 20 ), false );
		LoadXString( p.Add( 28 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 36 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 36 ), _dst );
					int _cnt = 32;
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
				else _mem.WritePtr( p.Add( 36 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		LoadPtr_XModel( p.Add( 40 ) );
		LoadPtr_XModel( p.Add( 44 ) );
		LoadPtr_XModel( p.Add( 48 ) );
		LoadPtr_XModel( p.Add( 52 ) );
		LoadPtr_XModel( p.Add( 56 ) );
		LoadXString( p.Add( 60 ), false );
		LoadXString( p.Add( 64 ), false );
		LoadPtr_WeaponCamo( p.Add( 164 ) );
		LoadPtr_Material( p.Add( 196 ) );
		LoadPtr_Material( p.Add( 200 ) );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 232 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					int _cnt = 88;
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 232 ), _dst );
					LoadXStringArray( _dst, _cnt, true );
				}
				else _mem.WritePtr( p.Add( 232 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 248 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 248 ), _dst );
					int _cnt = 21;
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 4 );
					}
				}
				else _mem.WritePtr( p.Add( 248 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		LoadXString( p.Add( 256 ), false );
		LoadXString( p.Add( 260 ), false );
		LoadXString( p.Add( 264 ), false );
		LoadXString( p.Add( 268 ), false );
		LoadXString( p.Add( 272 ), false );
		LoadXString( p.Add( 276 ), false );
		LoadXString( p.Add( 280 ), false );
		LoadXString( p.Add( 284 ), false );
		LoadXString( p.Add( 288 ), false );
		LoadXString( p.Add( 292 ), false );
		LoadXString( p.Add( 296 ), false );
		LoadXString( p.Add( 300 ), false );
		LoadXString( p.Add( 304 ), false );
		LoadXString( p.Add( 308 ), false );
		LoadPtr_FxEffectDef( p.Add( 316 ) );
		LoadPtr_FxEffectDef( p.Add( 320 ) );
		LoadPtr_TracerDef( p.Add( 324 ) );
		LoadPtr_TracerDef( p.Add( 328 ) );
		_mem.PopBlock();
	}

	void Load_WeaponAttachmentUniqueFull( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 924 );
		Load_WeaponAttachmentUnique( p.Add( 0 ), false );
		for ( int _i = 0; _i < 88; _i++ )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 424 ).Add( _i * 4 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( 1 );
						_mem.WritePtr( p.Add( 424 ).Add( _i * 4 ), _dst );
						_mem.LoadInBlock( 1 );
					}
				}
			}
		}
	}

	void Load_WeaponCamo( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 28 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		LoadPtr_GfxImage( p.Add( 4 ) );
		LoadPtr_GfxImage( p.Add( 8 ) );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 12 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 12 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 16 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 20 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_WeaponCamoSet( _dst.Add( _k * 20 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 20 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 20 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 24 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 8 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_WeaponCamoMaterialSet( _dst.Add( _k * 8 ), false );
					}
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_WeaponCamoMaterial( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 44 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					int _cnt = ((int)_mem.ReadUInt16( p, 2 ));
					var _arr = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 4 ), _arr );
					_mem.LoadInBlock( _cnt * 4 );
					for ( int _k = 0; _k < _cnt; _k++ )
					{
						LoadPtr_Material( _arr.Add( _k * 4 ) );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					int _cnt = ((int)_mem.ReadUInt16( p, 2 ));
					var _arr = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _arr );
					_mem.LoadInBlock( _cnt * 4 );
					for ( int _k = 0; _k < _cnt; _k++ )
					{
						LoadPtr_Material( _arr.Add( _k * 4 ) );
					}
				}
			}
		}
	}

	void Load_WeaponCamoMaterialSet( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 0 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 44 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_WeaponCamoMaterial( _dst.Add( _k * 44 ), false );
					}
				}
			}
		}
	}

	void Load_WeaponCamoSet( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 20 );
		LoadPtr_GfxImage( p.Add( 0 ) );
		LoadPtr_GfxImage( p.Add( 4 ) );
	}

	void Load_WeaponDef( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 2448 );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					int _cnt = 16;
					var _arr = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 4 ), _arr );
					_mem.LoadInBlock( _cnt * 4 );
					for ( int _k = 0; _k < _cnt; _k++ )
					{
						LoadPtr_XModel( _arr.Add( _k * 4 ) );
					}
				}
				else _mem.WritePtr( p.Add( 4 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		LoadPtr_XModel( p.Add( 8 ) );
		LoadXString( p.Add( 12 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 16 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 16 ), _dst );
					int _cnt = 20;
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
				else _mem.WritePtr( p.Add( 16 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 20 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 20 ), _dst );
					int _cnt = 20;
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
				else _mem.WritePtr( p.Add( 20 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		LoadXString( p.Add( 64 ), false );
		LoadPtr_FxEffectDef( p.Add( 108 ) );
		LoadPtr_FxEffectDef( p.Add( 112 ) );
		LoadPtr_FxEffectDef( p.Add( 116 ) );
		LoadXString( p.Add( 148 ), false );
		LoadXString( p.Add( 152 ), false );
		LoadXString( p.Add( 156 ), false );
		LoadXString( p.Add( 160 ), false );
		LoadXString( p.Add( 164 ), false );
		LoadXString( p.Add( 168 ), false );
		LoadXString( p.Add( 172 ), false );
		LoadXString( p.Add( 176 ), false );
		LoadXString( p.Add( 180 ), false );
		LoadXString( p.Add( 184 ), false );
		LoadXString( p.Add( 188 ), false );
		LoadXString( p.Add( 192 ), false );
		LoadXString( p.Add( 196 ), false );
		LoadXString( p.Add( 200 ), false );
		LoadXString( p.Add( 204 ), false );
		LoadXString( p.Add( 208 ), false );
		LoadXString( p.Add( 212 ), false );
		LoadXString( p.Add( 216 ), false );
		LoadXString( p.Add( 220 ), false );
		LoadXString( p.Add( 224 ), false );
		LoadXString( p.Add( 228 ), false );
		LoadXString( p.Add( 232 ), false );
		LoadXString( p.Add( 236 ), false );
		LoadXString( p.Add( 240 ), false );
		LoadXString( p.Add( 244 ), false );
		LoadXString( p.Add( 248 ), false );
		LoadXString( p.Add( 252 ), false );
		LoadXString( p.Add( 256 ), false );
		LoadXString( p.Add( 260 ), false );
		LoadXString( p.Add( 264 ), false );
		LoadXString( p.Add( 268 ), false );
		LoadXString( p.Add( 272 ), false );
		LoadXString( p.Add( 276 ), false );
		LoadXString( p.Add( 280 ), false );
		LoadXString( p.Add( 284 ), false );
		LoadXString( p.Add( 288 ), false );
		LoadXString( p.Add( 292 ), false );
		LoadXString( p.Add( 296 ), false );
		LoadXString( p.Add( 300 ), false );
		LoadXString( p.Add( 304 ), false );
		LoadXString( p.Add( 308 ), false );
		LoadXString( p.Add( 312 ), false );
		LoadXString( p.Add( 316 ), false );
		LoadXString( p.Add( 320 ), false );
		LoadXString( p.Add( 324 ), false );
		LoadXString( p.Add( 328 ), false );
		LoadXString( p.Add( 332 ), false );
		LoadXString( p.Add( 336 ), false );
		LoadXString( p.Add( 340 ), false );
		LoadXString( p.Add( 344 ), false );
		LoadXString( p.Add( 348 ), false );
		LoadXString( p.Add( 352 ), false );
		LoadXString( p.Add( 356 ), false );
		LoadXString( p.Add( 360 ), false );
		LoadXString( p.Add( 364 ), false );
		LoadXString( p.Add( 368 ), false );
		LoadXString( p.Add( 372 ), false );
		LoadXString( p.Add( 376 ), false );
		LoadXString( p.Add( 380 ), false );
		LoadXString( p.Add( 384 ), false );
		LoadXString( p.Add( 388 ), false );
		LoadXString( p.Add( 392 ), false );
		LoadXString( p.Add( 396 ), false );
		LoadXString( p.Add( 400 ), false );
		LoadXString( p.Add( 404 ), false );
		LoadXString( p.Add( 408 ), false );
		LoadXString( p.Add( 412 ), false );
		LoadXString( p.Add( 416 ), false );
		LoadXString( p.Add( 420 ), false );
		LoadXString( p.Add( 424 ), false );
		LoadXString( p.Add( 428 ), false );
		LoadXString( p.Add( 432 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 436 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					int _cnt = 32;
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 436 ), _dst );
					LoadXStringArray( _dst, _cnt, true );
				}
				else _mem.WritePtr( p.Add( 436 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		LoadXString( p.Add( 440 ), false );
		LoadXString( p.Add( 444 ), false );
		LoadXString( p.Add( 448 ), false );
		LoadPtr_FxEffectDef( p.Add( 464 ) );
		LoadPtr_FxEffectDef( p.Add( 468 ) );
		LoadPtr_FxEffectDef( p.Add( 472 ) );
		LoadPtr_FxEffectDef( p.Add( 476 ) );
		LoadPtr_Material( p.Add( 528 ) );
		LoadPtr_Material( p.Add( 532 ) );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 916 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					int _cnt = 16;
					var _arr = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 916 ), _arr );
					_mem.LoadInBlock( _cnt * 4 );
					for ( int _k = 0; _k < _cnt; _k++ )
					{
						LoadPtr_XModel( _arr.Add( _k * 4 ) );
					}
				}
				else _mem.WritePtr( p.Add( 916 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		LoadPtr_XModel( p.Add( 920 ) );
		LoadPtr_XModel( p.Add( 924 ) );
		LoadPtr_XModel( p.Add( 928 ) );
		LoadPtr_XModel( p.Add( 932 ) );
		LoadPtr_Material( p.Add( 936 ) );
		LoadPtr_Material( p.Add( 940 ) );
		LoadPtr_Material( p.Add( 956 ) );
		LoadXString( p.Add( 980 ), false );
		LoadXString( p.Add( 1100 ), false );
		LoadXString( p.Add( 1104 ), false );
		LoadXString( p.Add( 1108 ), false );
		LoadXString( p.Add( 1112 ), false );
		LoadXString( p.Add( 1116 ), false );
		LoadXString( p.Add( 1120 ), false );
		LoadXString( p.Add( 1388 ), false );
		LoadPtr_Material( p.Add( 1632 ) );
		LoadPtr_Material( p.Add( 948 ) );
		LoadXString( p.Add( 1652 ), false );
		LoadXString( p.Add( 1656 ), false );
		LoadPtr_XModel( p.Add( 1768 ) );
		LoadPtr_FxEffectDef( p.Add( 1776 ) );
		LoadPtr_FxEffectDef( p.Add( 1784 ) );
		LoadPtr_FxEffectDef( p.Add( 1792 ) );
		LoadPtr_FxEffectDef( p.Add( 1800 ) );
		LoadPtr_FxEffectDef( p.Add( 1808 ) );
		LoadPtr_FxEffectDef( p.Add( 1816 ) );
		LoadXString( p.Add( 1820 ), false );
		LoadXString( p.Add( 1824 ), false );
		LoadXString( p.Add( 1828 ), false );
		LoadXString( p.Add( 1832 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 1880 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 1880 ), _dst );
					int _cnt = 32;
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 4 );
					}
				}
				else _mem.WritePtr( p.Add( 1880 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 1884 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 1884 ), _dst );
					int _cnt = 32;
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 4 );
					}
				}
				else _mem.WritePtr( p.Add( 1884 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		LoadPtr_FxEffectDef( p.Add( 1888 ) );
		LoadPtr_FxEffectDef( p.Add( 1916 ) );
		LoadXString( p.Add( 1920 ), false );
		LoadXString( p.Add( 2124 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 2132 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 2132 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 2148 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 8 );
					}
				}
				else _mem.WritePtr( p.Add( 2132 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 2140 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 2140 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 2148 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 8 );
					}
				}
				else _mem.WritePtr( p.Add( 2140 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		LoadXString( p.Add( 2128 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 2136 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 2136 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 2152 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 8 );
					}
				}
				else _mem.WritePtr( p.Add( 2136 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 2144 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 2144 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 2152 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 8 );
					}
				}
				else _mem.WritePtr( p.Add( 2144 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		LoadXString( p.Add( 2236 ), false );
		LoadXString( p.Add( 2240 ), false );
		LoadXString( p.Add( 2284 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 2300 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 2300 ), _dst );
					int _cnt = 21;
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 4 );
					}
				}
				else _mem.WritePtr( p.Add( 2300 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		LoadXString( p.Add( 2304 ), false );
		LoadXString( p.Add( 2308 ), false );
		LoadXString( p.Add( 2312 ), false );
		LoadXString( p.Add( 2316 ), false );
		LoadPtr_TracerDef( p.Add( 2320 ) );
		LoadPtr_TracerDef( p.Add( 2324 ) );
		LoadXString( p.Add( 2356 ), false );
		LoadXString( p.Add( 2360 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 2364 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 2364 ), _dst );
					Load_FlameTable( _dst, true );
				}
				else _mem.WritePtr( p.Add( 2364 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 2368 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 2368 ), _dst );
					Load_FlameTable( _dst, true );
				}
				else _mem.WritePtr( p.Add( 2368 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		LoadPtr_FxEffectDef( p.Add( 2372 ) );
		LoadPtr_FxEffectDef( p.Add( 2376 ) );
		LoadPtr_FxEffectDef( p.Add( 2404 ) );
		LoadPtr_FxEffectDef( p.Add( 2408 ) );
		LoadPtr_FxEffectDef( p.Add( 2412 ) );
		LoadXString( p.Add( 2416 ), false );
		LoadPtr_WeaponCamo( p.Add( 2420 ) );
	}

	void Load_WeaponFullDef( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 4952 );
		Load_WeaponVariantDef( p.Add( 0 ), false );
		Load_WeaponDef( p.Add( 716 ), false );
		for ( int _i = 0; _i < 63; _i++ )
		{
			LoadPtr_WeaponAttachment( p.Add( 3164 ).Add( _i * 4 ) );
		}
		for ( int _i = 0; _i < 95; _i++ )
		{
			LoadPtr_WeaponAttachmentUnique( p.Add( 3416 ).Add( _i * 4 ) );
		}
		for ( int _i = 0; _i < 16; _i++ )
		{
			LoadPtr_XModel( p.Add( 3796 ).Add( _i * 4 ) );
		}
		for ( int _i = 0; _i < 88; _i++ )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 3860 ).Add( _i * 4 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( 1 );
						_mem.WritePtr( p.Add( 3860 ).Add( _i * 4 ), _dst );
						_mem.LoadInBlock( 1 );
					}
				}
			}
		}
		for ( int _i = 0; _i < 16; _i++ )
		{
			LoadPtr_XModel( p.Add( 4356 ).Add( _i * 4 ) );
		}
		for ( int _i = 0; _i < 8; _i++ )
		{
			LoadPtr_XModel( p.Add( 4420 ).Add( _i * 4 ) );
		}
		for ( int _i = 0; _i < 8; _i++ )
		{
			LoadPtr_XModel( p.Add( 4452 ).Add( _i * 4 ) );
		}
		for ( int _i = 0; _i < 8; _i++ )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 4484 ).Add( _i * 4 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( 1 );
						_mem.WritePtr( p.Add( 4484 ).Add( _i * 4 ), _dst );
						_mem.LoadInBlock( 1 );
					}
				}
			}
		}
		for ( int _i = 0; _i < 8; _i++ )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 4516 ).Add( _i * 4 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( 1 );
						_mem.WritePtr( p.Add( 4516 ).Add( _i * 4 ), _dst );
						_mem.LoadInBlock( 1 );
					}
				}
			}
		}
	}

	void Load_WeaponVariantDef( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 716 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					Load_WeaponDef( _dst, true );
				}
				else _mem.WritePtr( p.Add( 8 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		LoadXString( p.Add( 12 ), false );
		LoadXString( p.Add( 16 ), false );
		LoadXString( p.Add( 20 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 24 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					int _cnt = 63;
					var _arr = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 24 ), _arr );
					_mem.LoadInBlock( _cnt * 4 );
					for ( int _k = 0; _k < _cnt; _k++ )
					{
						LoadPtr_WeaponAttachment( _arr.Add( _k * 4 ) );
					}
				}
				else _mem.WritePtr( p.Add( 24 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 28 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					int _cnt = 95;
					var _arr = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 28 ), _arr );
					_mem.LoadInBlock( _cnt * 4 );
					for ( int _k = 0; _k < _cnt; _k++ )
					{
						LoadPtr_WeaponAttachmentUnique( _arr.Add( _k * 4 ) );
					}
				}
				else _mem.WritePtr( p.Add( 28 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 32 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					int _cnt = 88;
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 32 ), _dst );
					LoadXStringArray( _dst, _cnt, true );
				}
				else _mem.WritePtr( p.Add( 32 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 36 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 36 ), _dst );
					int _cnt = 32;
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
				else _mem.WritePtr( p.Add( 36 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 40 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					int _cnt = 8;
					var _arr = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 40 ), _arr );
					_mem.LoadInBlock( _cnt * 4 );
					for ( int _k = 0; _k < _cnt; _k++ )
					{
						LoadPtr_XModel( _arr.Add( _k * 4 ) );
					}
				}
				else _mem.WritePtr( p.Add( 40 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 44 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					int _cnt = 8;
					var _arr = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 44 ), _arr );
					_mem.LoadInBlock( _cnt * 4 );
					for ( int _k = 0; _k < _cnt; _k++ )
					{
						LoadPtr_XModel( _arr.Add( _k * 4 ) );
					}
				}
				else _mem.WritePtr( p.Add( 44 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 48 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					int _cnt = 8;
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 48 ), _dst );
					LoadXStringArray( _dst, _cnt, true );
				}
				else _mem.WritePtr( p.Add( 48 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 52 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					int _cnt = 8;
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 52 ), _dst );
					LoadXStringArray( _dst, _cnt, true );
				}
				else _mem.WritePtr( p.Add( 52 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		LoadXString( p.Add( 508 ), false );
		LoadXString( p.Add( 512 ), false );
		LoadXString( p.Add( 520 ), false );
		LoadPtr_Material( p.Add( 596 ) );
		LoadPtr_Material( p.Add( 600 ) );
		LoadPtr_Material( p.Add( 604 ) );
		_mem.PopBlock();
	}

	void Load_XAnimDeltaPart( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 0 ), _dst );
					Load_XAnimPartTrans( _dst, true );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					Load_XAnimDeltaPartQuat2( _dst, true );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					Load_XAnimDeltaPartQuat( _dst, true );
				}
			}
		}
	}

	void Load_XAnimDeltaPartQuat( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 4 );
		int size = _mem.ReadUInt16( p, 0 );
		if ( size > 0 )
		{
			_mem.LoadInBlock( 4 ); // frames ptr
			bool byteIdx = _mem.ReadUInt16( _cur_XAnimParts, 14 ) < 256;
			_mem.LoadInBlock( (size + 1) * (byteIdx ? 1 : 2) );
			var framesPtrLoc = p.Add( 4 );
			uint raw = _mem.ReadUInt32( framesPtrLoc, 0 );
			if ( raw != 0 )
			{
				if ( raw == ZoneMemory.PtrFollowing )
				{
					var dst = _mem.Alloc( 4 );
					_mem.LoadInBlock( (size + 1) * 8 );
					_mem.WritePtr( framesPtrLoc, dst );
				}
				else _mem.WritePtr( framesPtrLoc, _mem.ResolveOffsetToPointer( raw ) );
			}
		}
		else
		{
			_mem.LoadInBlock( 8 ); // XQuat frame0
		}
	}

	void Load_XAnimDeltaPartQuat2( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 4 );
		int size = _mem.ReadUInt16( p, 0 );
		if ( size > 0 )
		{
			_mem.LoadInBlock( 4 ); // frames ptr
			bool byteIdx = _mem.ReadUInt16( _cur_XAnimParts, 14 ) < 256;
			_mem.LoadInBlock( (size + 1) * (byteIdx ? 1 : 2) );
			var framesPtrLoc = p.Add( 4 );
			uint raw = _mem.ReadUInt32( framesPtrLoc, 0 );
			if ( raw != 0 )
			{
				if ( raw == ZoneMemory.PtrFollowing )
				{
					var dst = _mem.Alloc( 4 );
					_mem.LoadInBlock( (size + 1) * 4 );
					_mem.WritePtr( framesPtrLoc, dst );
				}
				else _mem.WritePtr( framesPtrLoc, _mem.ResolveOffsetToPointer( raw ) );
			}
		}
		else
		{
			_mem.LoadInBlock( 4 ); // XQuat2 frame0
		}
	}

	void Load_XAnimIndices( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 4 );
		if ( ((int)_mem.ReadUInt16( _cur_XAnimParts, 14 )) < 256 )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( 1 );
						_mem.WritePtr( p.Add( 0 ), _dst );
						int _cnt = ((int)_mem.ReadUInt32( _cur_XAnimParts, 44 ));
						if ( _cnt > 0 )
						{
							_mem.LoadInBlock( _cnt * 1 );
						}
					}
				}
			}
		}
		else
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( 2 );
						_mem.WritePtr( p.Add( 0 ), _dst );
						int _cnt = ((int)_mem.ReadUInt32( _cur_XAnimParts, 44 ));
						if ( _cnt > 0 )
						{
							_mem.LoadInBlock( _cnt * 2 );
						}
					}
				}
			}
		}
	}

	void Load_XAnimPartTrans( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 4 );
		int size = _mem.ReadUInt16( p, 0 );
		byte smallTrans = _mem.ReadByte( p, 2 );
		if ( size > 0 )
		{
			// XAnimPartTransFrames: mins(12) + size(12) + framesPtr(4) = 28 bytes, then indices[size+1]
			_mem.LoadInBlock( 28 );
			bool byteIdx = _mem.ReadUInt16( _cur_XAnimParts, 14 ) < 256;
			_mem.LoadInBlock( (size + 1) * (byteIdx ? 1 : 2) );
			var framesPtrLoc = p.Add( 4 + 24 );
			uint raw = _mem.ReadUInt32( framesPtrLoc, 0 );
			if ( raw != 0 )
			{
				if ( raw == ZoneMemory.PtrFollowing )
				{
					int elemSz = smallTrans != 0 ? 3 : 6;
					var dst = _mem.Alloc( smallTrans != 0 ? 1 : 4 );
					_mem.LoadInBlock( (size + 1) * elemSz );
					_mem.WritePtr( framesPtrLoc, dst );
				}
				else _mem.WritePtr( framesPtrLoc, _mem.ResolveOffsetToPointer( raw ) );
			}
		}
		else
		{
			// vec3_t frame0 (12 bytes)
			_mem.LoadInBlock( 12 );
		}
	}

	void Load_XAnimParts( ZonePtr p, bool atStreamStart )
	{
		var prev_XAnimParts = _cur_XAnimParts;
		_cur_XAnimParts = p;
		if ( atStreamStart ) _mem.LoadInBlock( 104 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 64 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 64 ), _dst );
					int _cnt = ((int)_mem.ReadByte( p, 24 + (9) * 1 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 96 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 96 ), _dst );
					int _cnt = ((int)_mem.ReadByte( p, 34 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 8 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 100 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 100 ), _dst );
					Load_XAnimDeltaPart( _dst, true );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 68 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 68 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 4 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 72 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 72 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 6 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 76 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 76 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 8 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 4 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 80 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 80 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 40 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 84 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 84 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 10 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 88 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 88 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 12 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 4 );
					}
				}
			}
		}
		Load_XAnimIndices( p.Add( 92 ), false );
		_mem.PopBlock();
		_cur_XAnimParts = prev_XAnimParts;
	}

	void Load_XGlobals( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 564 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		if ( ((int)_mem.ReadInt32( p, 40 )) >= 0 && ((int)_mem.ReadInt32( p, 40 )) <= 32 )
		{
			for ( int _i = 0; _i < ((int)_mem.ReadInt32( p, 40 )); _i++ )
				Load_gump_info_t( p.Add( 44 ).Add( _i * 8 ), false );
		}
		if ( ((int)_mem.ReadInt32( p, 304 )) >= 0 && ((int)_mem.ReadInt32( p, 304 )) <= 32 )
		{
			for ( int _i = 0; _i < ((int)_mem.ReadInt32( p, 304 )); _i++ )
				Load_overlay_info_t( p.Add( 308 ).Add( _i * 8 ), false );
		}
		_mem.PopBlock();
	}

	void Load_XModel( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 248 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					int _cnt = ((int)_mem.ReadByte( p, 4 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
				else _mem.WritePtr( p.Add( 8 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 12 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 12 ), _dst );
					int _cnt = ((int)_mem.ReadByte( p, 4 )) - ((int)_mem.ReadByte( p, 5 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
				else _mem.WritePtr( p.Add( 12 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 16 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 16 ), _dst );
					int _cnt = ((int)_mem.ReadByte( p, 4 )) - ((int)_mem.ReadByte( p, 5 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 8 );
					}
				}
				else _mem.WritePtr( p.Add( 16 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 20 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 20 ), _dst );
					int _cnt = ( ((int)_mem.ReadByte( p, 4 )) - ((int)_mem.ReadByte( p, 5 )) ) * 4;
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 4 );
					}
				}
				else _mem.WritePtr( p.Add( 20 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 24 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 24 ), _dst );
					int _cnt = ((int)_mem.ReadByte( p, 4 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
				else _mem.WritePtr( p.Add( 24 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 28 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 28 ), _dst );
					int _cnt = ((int)_mem.ReadByte( p, 4 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 32 );
					}
				}
				else _mem.WritePtr( p.Add( 28 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 32 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 16 );
					_mem.WritePtr( p.Add( 32 ), _dst );
					int _cnt = ((int)_mem.ReadByte( p, 6 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 80 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_XSurface( _dst.Add( _k * 80 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 36 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					int _cnt = ((int)_mem.ReadByte( p, 6 ));
					var _arr = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 36 ), _arr );
					_mem.LoadInBlock( _cnt * 4 );
					for ( int _k = 0; _k < _cnt; _k++ )
					{
						LoadPtr_Material( _arr.Add( _k * 4 ) );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 152 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 152 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 156 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 44 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_XModelCollSurf_s( _dst.Add( _k * 44 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 164 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 164 ), _dst );
					int _cnt = ((int)_mem.ReadByte( p, 4 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 44 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 200 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 200 ), _dst );
					int _cnt = ((int)_mem.ReadByte( p, 6 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 4 );
					}
				}
			}
		}
		LoadPtr_PhysPreset( p.Add( 216 ) );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 224 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 224 ), _dst );
					int _cnt = ((int)_mem.ReadByte( p, 220 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 4 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_Collmap( _dst.Add( _k * 4 ), false );
					}
				}
			}
		}
		LoadPtr_PhysConstraints( p.Add( 228 ) );
		_mem.PopBlock();
	}

	void Load_XModelCollSurf_s( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 44 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 0 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 4 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 48 );
					}
				}
			}
		}
	}

	void Load_XModelPiece( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 16 );
		LoadPtr_XModel( p.Add( 0 ) );
	}

	void Load_XModelPieces( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 4 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 16 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_XModelPiece( _dst.Add( _k * 16 ), false );
					}
				}
			}
		}
	}

	void Load_XRigidVertList( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					Load_XSurfaceCollisionTree( _dst, true );
				}
				else _mem.WritePtr( p.Add( 8 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
	}

	void Load_XSurface( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 80 );
		Load_XSurfaceVertexInfo( p.Add( 16 ), false );
		if ( ((((int)_mem.ReadUInt16( p, 2 )) & 1) == 0) )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 32 ), 0 );
				if ( _raw != 0 )
				{
					if ( _raw == ZoneMemory.PtrFollowing )
					{
						var _dst = _mem.Alloc( 16 );
						_mem.WritePtr( p.Add( 32 ), _dst );
						int _cnt = ((int)_mem.ReadUInt16( p, 4 ));
						if ( _cnt > 0 )
						{
							_mem.LoadInBlock( _cnt * 32 );
						}
					}
					else _mem.WritePtr( p.Add( 32 ), _mem.ResolveOffsetToPointer( _raw ) );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 40 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 40 ), _dst );
					int _cnt = ((int)_mem.ReadByte( p, 1 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 12 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_XRigidVertList( _dst.Add( _k * 12 ), false );
					}
				}
				else _mem.WritePtr( p.Add( 40 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 12 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 16 );
					_mem.WritePtr( p.Add( 12 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 6 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 6 );
					}
				}
				else _mem.WritePtr( p.Add( 12 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
	}

	void Load_XSurfaceCollisionTree( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 40 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 28 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 16 );
					_mem.WritePtr( p.Add( 28 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 24 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 16 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 36 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 36 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 32 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
			}
		}
	}

	void Load_XSurfaceVertexInfo( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 16 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					int _cnt = ((int)_mem.ReadInt16( p, 0 + (0) * 2 )) + 3 * ((int)_mem.ReadInt16( p, 0 + (1) * 2 )) + 5 * ((int)_mem.ReadInt16( p, 0 + (2) * 2 )) + 7 * ((int)_mem.ReadInt16( p, 0 + (3) * 2 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
				else _mem.WritePtr( p.Add( 8 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 12 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 12 ), _dst );
					int _cnt = ((int)_mem.ReadInt16( p, 0 + (0) * 2 )) + ((int)_mem.ReadInt16( p, 0 + (1) * 2 )) + ((int)_mem.ReadInt16( p, 0 + (2) * 2 )) + ((int)_mem.ReadInt16( p, 0 + (3) * 2 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 4 );
					}
				}
				else _mem.WritePtr( p.Add( 12 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
	}

	void Load_ZBarrierBoard( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 80 );
		LoadPtr_XModel( p.Add( 0 ) );
		LoadPtr_XModel( p.Add( 4 ) );
		LoadPtr_XModel( p.Add( 8 ) );
		LoadXString( p.Add( 12 ), false );
		LoadXString( p.Add( 16 ), false );
		LoadPtr_FxEffectDef( p.Add( 20 ) );
		LoadPtr_FxEffectDef( p.Add( 24 ) );
	}

	void Load_ZBarrierDef( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 560 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		for ( int _i = 0; _i < 6; _i++ )
			Load_ZBarrierBoard( p.Add( 80 ).Add( _i * 80 ), false );
		_mem.PopBlock();
	}

	void Load___anon_12( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					int _cnt = 1;
					var _arr = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 4 ), _arr );
					_mem.LoadInBlock( _cnt * 4 );
					for ( int _k = 0; _k < _cnt; _k++ )
					{
						{
							uint _raw1 = _mem.ReadUInt32( _arr.Add( _k * 4 ), 0 );
							if ( _raw1 != 0 )
							{
								if ( true )
								{
									var _dst1 = _mem.Alloc( 1 );
									_mem.WritePtr( _arr.Add( _k * 4 ), _dst1 );
									_mem.LoadInBlock( 1 );
								}
							}
						}
					}
				}
			}
		}
	}

	void Load_animParamsDef_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 108 );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 104 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 104 ), _dst );
					Load_GenericEventHandler( _dst, true );
				}
			}
		}
	}

	void Load_cLeafBrushNodeData_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		if ( ((int)_mem.ReadInt16( _cur_cLeafBrushNode_s, 2 )) > 0 )
		{
			Load_cLeafBrushNodeLeaf_t( p.Add( 0 ), false );
		}
	}

	void Load_cLeafBrushNodeLeaf_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 4 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 0 ), _dst );
					int _cnt = ((int)_mem.ReadInt16( _cur_cLeafBrushNode_s, 2 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
				else _mem.WritePtr( p.Add( 0 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
	}

	void Load_cLeafBrushNode_s( ZonePtr p, bool atStreamStart )
	{
		var prev_cLeafBrushNode_s = _cur_cLeafBrushNode_s;
		_cur_cLeafBrushNode_s = p;
		if ( atStreamStart ) _mem.LoadInBlock( 20 );
		Load_cLeafBrushNodeData_t( p.Add( 8 ), false );
		_cur_cLeafBrushNode_s = prev_cLeafBrushNode_s;
	}

	void Load_cNode_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 0 ), _dst );
					_mem.LoadInBlock( 20 );
				}
				else _mem.WritePtr( p.Add( 0 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
	}

	void Load_cStaticModel_s( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 84 );
		LoadPtr_XModel( p.Add( 4 ) );
	}

	void Load_cbrush_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 96 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 32 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 32 ), _dst );
					Load_cbrushside_t( _dst, true );
				}
				else _mem.WritePtr( p.Add( 32 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 88 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 88 ), _dst );
					_mem.LoadInBlock( 12 );
				}
				else _mem.WritePtr( p.Add( 88 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
	}

	void Load_cbrushside_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 0 ), _dst );
					_mem.LoadInBlock( 20 );
				}
				else _mem.WritePtr( p.Add( 0 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
	}

	void Load_clipMap_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 332 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		Load_ClipInfo( p.Add( 8 ), false );
		_mem.PushBlock( ZoneMemory.BlockTemp );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 80 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing || _raw == ZoneMemory.PtrInsert )
				{
					var _dst = _mem.Alloc( 4 );
					uint _ins = _raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
					_mem.WritePtr( p.Add( 80 ), _dst );
					Load_ClipInfo( _dst, true );
					if ( _raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( _ins, _mem.ReadPtr( p.Add( 80 ), 0 ) );
				}
				else _mem.WritePtr( p.Add( 80 ), _mem.ResolveOffsetToAlias( _raw ) );
			}
		}
		_mem.PopBlock();
		{
			uint _raw = _mem.ReadUInt32( p.Add( 88 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 88 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 84 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 84 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_cStaticModel_s( _dst.Add( _k * 84 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 96 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 96 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 92 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 8 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_cNode_t( _dst.Add( _k * 8 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 104 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 104 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 100 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 44 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 112 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 112 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 108 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 12 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 120 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 120 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 116 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 6 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 124 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 124 ), _dst );
					int _cnt = ( ( 3 * ((int)_mem.ReadInt32( p, 116 )) + 31 ) / 32 ) * 4;
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 132 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 132 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 128 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 16 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 140 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 16 );
					_mem.WritePtr( p.Add( 140 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 136 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 32 );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 148 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 148 ), _dst );
					int _cnt = ((int)_mem.ReadUInt32( p, 144 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 76 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_cmodel_t( _dst.Add( _k * 76 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 160 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 160 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 152 )) * ((int)_mem.ReadInt32( p, 156 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 1 );
					}
				}
			}
		}
		LoadPtr_MapEnts( p.Add( 168 ) );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 172 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 16 );
					_mem.WritePtr( p.Add( 172 ), _dst );
					Load_cbrush_t( _dst, true );
				}
				else _mem.WritePtr( p.Add( 172 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		Load_cmodel_t( p.Add( 176 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 264 ).Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 264 ).Add( 0 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 254 + (0) * 2 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 84 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_DynEntityDef( _dst.Add( _k * 84 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 264 ).Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 264 ).Add( 4 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 254 + (1) * 2 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 84 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_DynEntityDef( _dst.Add( _k * 84 ), false );
					}
				}
			}
		}
		_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 272 ).Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 272 ).Add( 0 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 254 + (0) * 2 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 32 );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 272 ).Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 272 ).Add( 4 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 254 + (1) * 2 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 32 );
				}
			}
		}
		_mem.PopBlock();
		_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 280 ).Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 280 ).Add( 0 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 254 + (0) * 2 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 20 );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 280 ).Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 280 ).Add( 4 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 254 + (1) * 2 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 20 );
				}
			}
		}
		_mem.PopBlock();
		_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 288 ).Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 288 ).Add( 0 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 254 + (2) * 2 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 8 );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 288 ).Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 288 ).Add( 4 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 254 + (3) * 2 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 8 );
				}
			}
		}
		_mem.PopBlock();
		_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 296 ).Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 296 ).Add( 0 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 254 + (0) * 2 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 32 );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 296 ).Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 296 ).Add( 4 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 254 + (1) * 2 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 32 );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 296 ).Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 296 ).Add( 8 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 254 + (2) * 2 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 32 );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 296 ).Add( 12 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 296 ).Add( 12 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 254 + (3) * 2 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 32 );
				}
			}
		}
		_mem.PopBlock();
		{
			uint _raw = _mem.ReadUInt32( p.Add( 316 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 316 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 312 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 168 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_PhysConstraint( _dst.Add( _k * 168 ), false );
					}
				}
			}
		}
		_mem.PushBlock( ZoneMemory.BlockRuntimeVirtual );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 324 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 324 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 320 ));
					if ( _cnt > 0 ) _mem.LoadInBlock( _cnt * 3188 );
				}
			}
		}
		_mem.PopBlock();
		_mem.PopBlock();
	}

	void Load_cmodel_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 76 );
		_mem.PushBlock( ZoneMemory.BlockTemp );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 28 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing || _raw == ZoneMemory.PtrInsert )
				{
					var _dst = _mem.Alloc( 4 );
					uint _ins = _raw == ZoneMemory.PtrInsert ? _mem.InsertPointerSlot() : 0u;
					_mem.WritePtr( p.Add( 28 ), _dst );
					Load_ClipInfo( _dst, true );
					if ( _raw == ZoneMemory.PtrInsert ) _mem.SetInsertAlias( _ins, _mem.ReadPtr( p.Add( 28 ), 0 ) );
				}
				else _mem.WritePtr( p.Add( 28 ), _mem.ResolveOffsetToAlias( _raw ) );
			}
		}
		_mem.PopBlock();
	}

	void Load_cmodel_t2( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 76 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 28 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 28 ), _dst );
					Load_ClipInfo( _dst, true );
				}
				else _mem.WritePtr( p.Add( 28 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
	}

	void Load_ddlDef_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 28 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 12 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 20 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_ddlStructDef_t( _dst.Add( _k * 20 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 16 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 16 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 20 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 16 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_ddlEnumDef_t( _dst.Add( _k * 16 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 24 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 24 ), _dst );
					Load_ddlDef_t( _dst, true );
				}
			}
		}
	}

	void Load_ddlEnumDef_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 16 );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( _raw == ZoneMemory.PtrFollowing )
				{
					int _cnt = ((int)_mem.ReadInt32( p, 4 ));
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					LoadXStringArray( _dst, _cnt, true );
				}
				else _mem.WritePtr( p.Add( 8 ), _mem.ResolveOffsetToPointer( _raw ) );
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 12 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 12 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 4 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 8 );
					}
				}
			}
		}
	}

	void Load_ddlMemberDef_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 44 );
		LoadXString( p.Add( 0 ), false );
	}

	void Load_ddlRoot_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					Load_ddlDef_t( _dst, true );
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_ddlStructDef_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 20 );
		LoadXString( p.Add( 0 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 12 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 12 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 8 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 44 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_ddlMemberDef_t( _dst.Add( _k * 44 ), false );
					}
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 16 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 16 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 8 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 8 );
					}
				}
			}
		}
	}

	void Load_dvar_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 96 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 0 ), _dst );
					_mem.LoadInBlock( 1 );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 1 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					_mem.LoadInBlock( 1 );
				}
			}
		}
		Load_DvarValue( p.Add( 24 ), false );
		Load_DvarValue( p.Add( 40 ), false );
		Load_DvarValue( p.Add( 56 ), false );
		Load_DvarLimits( p.Add( 72 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 88 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 8 );
					_mem.WritePtr( p.Add( 88 ), _dst );
					Load_dvar_t( _dst, true );
				}
			}
		}
	}

	void Load_enumDvarDef_s( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 4 );
		LoadXString( p.Add( 0 ), false );
	}

	void Load_expressionRpn( ZonePtr p, bool atStreamStart )
	{
		var prev_expressionRpn = _cur_expressionRpn;
		_cur_expressionRpn = p;
		if ( atStreamStart ) _mem.LoadInBlock( 12 );
		Load_expressionRpnDataUnion( p.Add( 4 ), false );
		_cur_expressionRpn = prev_expressionRpn;
	}

	void Load_expressionRpnDataUnion( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		if ( ((int)_mem.ReadInt32( _cur_expressionRpn, 0 )) == 0 )
		{
			Load_Operand( p.Add( 0 ), false );
		}
	}

	void Load_focusDefData_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 4 );
		if ( ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 4 )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( 4 );
						_mem.WritePtr( p.Add( 0 ), _dst );
						Load_listBoxDef_s( _dst, true );
					}
				}
			}
		}
		else if ( ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 10 )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( 4 );
						_mem.WritePtr( p.Add( 0 ), _dst );
						Load_multiDef_s( _dst, true );
					}
				}
			}
		}
		else if ( ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 22 )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( 4 );
						_mem.WritePtr( p.Add( 0 ), _dst );
						Load_profileMultiDef_s( _dst, true );
					}
				}
			}
		}
		else if ( ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 5 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 7 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 8 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 9 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 12 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 13 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 14 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 16 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 30 )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( 4 );
						_mem.WritePtr( p.Add( 0 ), _dst );
						_mem.LoadInBlock( 36 );
					}
				}
			}
		}
		else if ( ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 11 )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( 4 );
						_mem.WritePtr( p.Add( 0 ), _dst );
						Load_enumDvarDef_s( _dst, true );
					}
				}
			}
		}
	}

	void Load_focusItemDef_s( ZonePtr p, bool atStreamStart )
	{
		var prev_focusItemDef_s = _cur_focusItemDef_s;
		_cur_focusItemDef_s = p;
		if ( atStreamStart ) _mem.LoadInBlock( 24 );
		LoadXString( p.Add( 0 ), false );
		LoadXString( p.Add( 4 ), false );
		LoadXString( p.Add( 8 ), false );
		LoadXString( p.Add( 12 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 16 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 16 ), _dst );
					Load_ItemKeyHandler( _dst, true );
				}
			}
		}
		Load_focusDefData_t( p.Add( 20 ), false );
		_cur_focusItemDef_s = prev_focusItemDef_s;
	}

	void Load_gump_info_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		LoadXString( p.Add( 0 ), false );
	}

	void Load_imageDef_s( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 16 );
		Load_ExpressionStatement( p.Add( 0 ), false );
	}

	void Load_itemDefData_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 4 );
		if ( ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 1 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 3 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 4 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 5 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 7 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 8 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 9 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 10 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 11 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 12 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 13 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 14 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 15 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 16 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 18 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 20 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 22 )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( 4 );
						_mem.WritePtr( p.Add( 0 ), _dst );
						Load_textDef_s( _dst, true );
					}
				}
			}
		}
		else if ( ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 2 )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( 4 );
						_mem.WritePtr( p.Add( 0 ), _dst );
						Load_imageDef_s( _dst, true );
					}
				}
			}
		}
		else if ( ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 19 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 21 )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( 4 );
						_mem.WritePtr( p.Add( 0 ), _dst );
						Load_focusItemDef_s( _dst, true );
					}
				}
			}
		}
		else if ( ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 6 )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( 4 );
						_mem.WritePtr( p.Add( 0 ), _dst );
						Load_ownerDrawDef_s( _dst, true );
					}
				}
			}
		}
	}

	void Load_itemDef_s( ZonePtr p, bool atStreamStart )
	{
		var prev_itemDef_s = _cur_itemDef_s;
		_cur_itemDef_s = p;
		if ( atStreamStart ) _mem.LoadInBlock( 272 );
		Load_windowDef_t( p.Add( 0 ), false );
		LoadXString( p.Add( 176 ), false );
		LoadXString( p.Add( 180 ), false );
		LoadXString( p.Add( 184 ), false );
		LoadXString( p.Add( 188 ), false );
		Load_itemDefData_t( p.Add( 196 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 204 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 204 ), _dst );
					Load_rectData_s( _dst, true );
				}
			}
		}
		Load_ExpressionStatement( p.Add( 208 ), false );
		Load_ExpressionStatement( p.Add( 240 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 260 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 260 ), _dst );
					Load_GenericEventHandler( _dst, true );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 264 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 264 ), _dst );
					Load_UIAnimInfo( _dst, true );
				}
			}
		}
		_cur_itemDef_s = prev_itemDef_s;
	}

	void Load_listBoxDef_s( ZonePtr p, bool atStreamStart )
	{
		var prev_listBoxDef_s = _cur_listBoxDef_s;
		_cur_listBoxDef_s = p;
		if ( atStreamStart ) _mem.LoadInBlock( 668 );
		LoadPtr_Material( p.Add( 640 ) );
		LoadPtr_Material( p.Add( 644 ) );
		LoadPtr_Material( p.Add( 648 ) );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 656 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 656 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 660 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 24 );
						for ( int _k = 0; _k < _cnt; _k++ )
							Load_MenuRow( _dst.Add( _k * 24 ), false );
					}
				}
			}
		}
		_cur_listBoxDef_s = prev_listBoxDef_s;
	}

	void Load_menuDef_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 400 );
		_mem.PushBlock( ZoneMemory.BlockVirtual );
		Load_windowDef_t( p.Add( 0 ), false );
		LoadXString( p.Add( 164 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 268 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 268 ), _dst );
					Load_GenericEventHandler( _dst, true );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 272 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 272 ), _dst );
					Load_ItemKeyHandler( _dst, true );
				}
			}
		}
		Load_ExpressionStatement( p.Add( 276 ), false );
		LoadXString( p.Add( 312 ), false );
		LoadXString( p.Add( 316 ), false );
		Load_ExpressionStatement( p.Add( 360 ), false );
		Load_ExpressionStatement( p.Add( 376 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 392 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					int _cnt = ((int)_mem.ReadInt32( p, 176 ));
					var _arr = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 392 ), _arr );
					_mem.LoadInBlock( _cnt * 4 );
					for ( int _k = 0; _k < _cnt; _k++ )
					{
						{
							uint _raw1 = _mem.ReadUInt32( _arr.Add( _k * 4 ), 0 );
							if ( _raw1 != 0 )
							{
								if ( true )
								{
									var _dst1 = _mem.Alloc( 8 );
									_mem.WritePtr( _arr.Add( _k * 4 ), _dst1 );
									Load_itemDef_s( _dst1, true );
								}
							}
						}
					}
				}
			}
		}
		_mem.PopBlock();
	}

	void Load_multiDef_s( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 396 );
		LoadXStringArray( p.Add( 0 ), 32, false );
		LoadXStringArray( p.Add( 128 ), 32, false );
	}

	void Load_operandInternalDataUnion( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 4 );
		if ( ((int)_mem.ReadInt32( _cur_Operand, 0 )) == 2 )
		{
			LoadXString( p.Add( 0 ), false );
		}
	}

	void Load_overlay_info_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		LoadXString( p.Add( 0 ), false );
	}

	void Load_ownerDrawDef_s( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 16 );
		Load_ExpressionStatement( p.Add( 0 ), false );
	}

	void Load_pathnode_constant_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 68 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 64 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 64 ), _dst );
					int _cnt = ((int)_mem.ReadUInt16( p, 60 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 16 );
					}
				}
			}
		}
	}

	void Load_pathnode_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 144 );
		Load_pathnode_constant_t( p.Add( 0 ), false );
	}

	void Load_pathnode_transient_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 28 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					Load_pathnode_t( _dst, true );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 8 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 8 ), _dst );
					Load_pathnode_t( _dst, true );
				}
			}
		}
		{
			uint _raw = _mem.ReadUInt32( p.Add( 12 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 12 ), _dst );
					Load_pathnode_t( _dst, true );
				}
			}
		}
	}

	void Load_pathnode_tree_info_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		if ( ((int)_mem.ReadInt32( _cur_pathnode_tree_t, 0 )) < 0 )
		{
			Load_pathnode_tree_nodes_t( p.Add( 0 ), false );
		}
		else
		{
			for ( int _i = 0; _i < 2; _i++ )
			{
				{
					uint _raw = _mem.ReadUInt32( p.Add( 0 ).Add( _i * 4 ), 0 );
					if ( _raw != 0 )
					{
						if ( _raw == ZoneMemory.PtrFollowing )
						{
							var _dst = _mem.Alloc( 4 );
							_mem.WritePtr( p.Add( 0 ).Add( _i * 4 ), _dst );
							Load_pathnode_tree_t( _dst, true );
						}
						else _mem.WritePtr( p.Add( 0 ).Add( _i * 4 ), _mem.ResolveOffsetToPointer( _raw ) );
					}
				}
			}
		}
	}

	void Load_pathnode_tree_nodes_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 8 );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 4 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 2 );
					_mem.WritePtr( p.Add( 4 ), _dst );
					int _cnt = ((int)_mem.ReadInt32( p, 0 ));
					if ( _cnt > 0 )
					{
						_mem.LoadInBlock( _cnt * 2 );
					}
				}
			}
		}
	}

	void Load_pathnode_tree_t( ZonePtr p, bool atStreamStart )
	{
		var prev_pathnode_tree_t = _cur_pathnode_tree_t;
		_cur_pathnode_tree_t = p;
		if ( atStreamStart ) _mem.LoadInBlock( 16 );
		Load_pathnode_tree_info_t( p.Add( 8 ), false );
		_cur_pathnode_tree_t = prev_pathnode_tree_t;
	}

	void Load_profileMultiDef_s( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 396 );
		LoadXStringArray( p.Add( 0 ), 32, false );
		LoadXStringArray( p.Add( 128 ), 32, false );
	}

	void Load_rectData_s( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 64 );
		Load_ExpressionStatement( p.Add( 0 ), false );
		Load_ExpressionStatement( p.Add( 16 ), false );
		Load_ExpressionStatement( p.Add( 32 ), false );
		Load_ExpressionStatement( p.Add( 48 ), false );
	}

	void Load_rope_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 3188 );
		LoadPtr_Material( p.Add( 3144 ) );
	}

	void Load_sunflare_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 96 );
		LoadPtr_Material( p.Add( 4 ) );
		LoadPtr_Material( p.Add( 8 ) );
	}

	void Load_textDefData_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 4 );
		if ( ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 3 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 4 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 5 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 7 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 8 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 9 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 10 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 11 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 12 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 13 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 14 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 16 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 20 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 21 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 22 || ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 30 )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( 4 );
						_mem.WritePtr( p.Add( 0 ), _dst );
						Load_focusItemDef_s( _dst, true );
					}
				}
			}
		}
		else if ( ((int)_mem.ReadInt32( _cur_itemDef_s, 164 )) == 15 )
		{
			{
				uint _raw = _mem.ReadUInt32( p.Add( 0 ), 0 );
				if ( _raw != 0 )
				{
					if ( true )
					{
						var _dst = _mem.Alloc( 4 );
						_mem.WritePtr( p.Add( 0 ), _dst );
						_mem.LoadInBlock( 8 );
					}
				}
			}
		}
	}

	void Load_textDef_s( ZonePtr p, bool atStreamStart )
	{
		var prev_textDef_s = _cur_textDef_s;
		_cur_textDef_s = p;
		if ( atStreamStart ) _mem.LoadInBlock( 140 );
		LoadXString( p.Add( 128 ), false );
		{
			uint _raw = _mem.ReadUInt32( p.Add( 132 ), 0 );
			if ( _raw != 0 )
			{
				if ( true )
				{
					var _dst = _mem.Alloc( 4 );
					_mem.WritePtr( p.Add( 132 ), _dst );
					Load_textExp_s( _dst, true );
				}
			}
		}
		Load_textDefData_t( p.Add( 136 ), false );
		_cur_textDef_s = prev_textDef_s;
	}

	void Load_textExp_s( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 16 );
		Load_ExpressionStatement( p.Add( 0 ), false );
	}

	void Load_windowDef_t( ZonePtr p, bool atStreamStart )
	{
		if ( atStreamStart ) _mem.LoadInBlock( 164 );
		LoadXString( p.Add( 0 ), false );
		LoadXString( p.Add( 52 ), false );
		LoadPtr_Material( p.Add( 160 ) );
	}

}