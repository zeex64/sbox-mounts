namespace Frostbite.Skate;

public sealed class Mount : GameMount
{
	public override string Ident => "skate";
	public override string Title => "skate.";
	public override long? SteamAppId => 3354750;

	static readonly (string Name, string ClipEbx, bool Loop)[] SkaterClips =
	[
		("idle", "animation/dingo/c_ofbnb_idle_lfoot", true),
		("grind_5050", "animation/dingo/c_skatepedia_grind_5050_skater", true),
		("grind_boardslide", "animation/dingo/c_skatepedia_grind_fs_boardslide_skater", true),
		("grind_noseslide", "animation/dingo/c_skatepedia_grind_bs_noseslide_skater", true),
		("grab_frigidair", "animation/dingo/c_skatepedia_grab_frigidair_skater", false),
	];

	static readonly (string Name, string ClipEbx, bool Loop)[] SkateboardClips =
	[
		("grind_5050", "animation/dingo/c_skatepedia_grind_5050_skateboard", true),
		("grind_crooked", "animation/dingo/c_skatepedia_grind_bs_crooked_skateboard", true),
		("grind_noseslide", "animation/dingo/c_skatepedia_grind_bs_noseslide_skateboard", true),
		("grab_frigidair", "animation/dingo/c_skatepedia_grab_frigidair_skateboard", false),
	];

	internal override string DefaultSkeletonOwnerForMesh( string meshName )
	{
		if ( meshName.StartsWith( "characters/maincharacters/", StringComparison.OrdinalIgnoreCase ) ||
			meshName.StartsWith( "characters/pedestrians/", StringComparison.OrdinalIgnoreCase ) )
			return "characters/maincharacters/common/animbase/animbase_default_renderskeleton";
		if ( meshName.StartsWith( "characters/skateboard/", StringComparison.OrdinalIgnoreCase ) )
			return "characters/_prototype/skateboardv2/skateboardv2_default_skeleton";
		return null;
	}

	internal override void AttachAnimations( ModelBuilder builder, string meshName, SkeletonResource skeleton, Dictionary<ushort, byte> boneRemap, int finalBoneCount )
	{
		(string Name, string ClipEbx, bool Loop)[] clips = null;
		if ( meshName.StartsWith( "characters/skateboard/", StringComparison.OrdinalIgnoreCase ) )
			clips = SkateboardClips;
		else if ( meshName.StartsWith( "characters/maincharacters/", StringComparison.OrdinalIgnoreCase ) ||
			meshName.StartsWith( "characters/pedestrians/", StringComparison.OrdinalIgnoreCase ) )
			clips = SkaterClips;

		if ( clips is null ) return;

		foreach ( var (name, clipEbx, loop) in clips )
		{
			try
			{
				var baked = Animations.LoadClipForSkeleton( clipEbx, name, skeleton, boneRemap, finalBoneCount, loop );
				if ( baked is null || baked.FrameCount < 2 ) continue;

				var anim = builder.AddAnimation( baked.Name, baked.Fps ).WithLooping( baked.Looping );
				var span = baked.FrameTransforms.AsSpan();
				for ( int f = 0; f < baked.FrameCount; f++ )
				{
					anim.AddFrame( span.Slice( f * baked.BoneCount, baked.BoneCount ) );
				}
			}
			catch { }
		}
	}

	internal override void OnMountExtras( MountContext context, HashSet<string> usedPaths )
	{
		RegisterMap( context, usedPaths, "ftue_island", "levels/game/dingolevel_ftue_island", "Tutorial Island (FTUE)" );
		RegisterMap( context, usedPaths, "isle_of_grom", "levels/game/dingolevel_isle_of_grom", "Isle of Grom" );
		RegisterMap( context, usedPaths, "mpr", "levels/game/dingolevel_mpr", "Skate Park (MPR)" );
		RegisterMap( context, usedPaths, "sdm", "levels/game/dingolevel_sdm", "X Games Arena (SDM)" );
		RegisterMap( context, usedPaths, "san_vansterdam", "levels/game/bam_levelroot", "San Vansterdam" );
	}

	static void RegisterMap( MountContext context, HashSet<string> usedPaths, string ident, string levelPrefix, string title, Func<string, bool> filter = null )
	{
		var path = MakeUniquePath( usedPaths, "maps", ident );
		context.Add( ResourceType.Scene, path, new MapLoader( levelPrefix, title, filter ) );
	}
}
