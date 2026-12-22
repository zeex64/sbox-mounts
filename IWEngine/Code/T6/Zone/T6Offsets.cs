// Auto-generated exact 32-bit T6 struct sizes & field offsets from OpenAssetTools T6_Assets.h
namespace IWEngine.T6;

internal static class T6Offsets
{
	public static class XModel
	{
		public const int Size = 248;
		public const int name = 0;
		public const int numBones = 4;
		public const int numRootBones = 5;
		public const int numsurfs = 6;
		public const int lodRampType = 7;
		public const int boneNames = 8;
		public const int parentList = 12;
		public const int quats = 16;
		public const int trans = 20;
		public const int partClassification = 24;
		public const int baseMat = 28;
		public const int surfs = 32;
		public const int materialHandles = 36;
		public const int lodInfo = 40;
		public const int collSurfs = 152;
		public const int numCollSurfs = 156;
		public const int contents = 160;
		public const int boneInfo = 164;
		public const int radius = 168;
		public const int mins = 172;
		public const int maxs = 184;
		public const int numLods = 196;
		public const int collLod = 198;
		public const int himipInvSqRadii = 200;
		public const int memUsage = 204;
		public const int flags = 208;
		public const int bad = 212;
		public const int physPreset = 216;
		public const int numCollmaps = 220;
		public const int collmaps = 224;
		public const int physConstraints = 228;
		public const int lightingOriginOffset = 232;
		public const int lightingOriginRange = 244;
	}

	public static class XModelLodInfo
	{
		public const int Size = 28;
		public const int dist = 0;
		public const int numsurfs = 4;
		public const int surfIndex = 6;
		public const int partBits = 8;
	}

	public static class XSurface
	{
		public const int Size = 80;
		public const int tileMode = 0;
		public const int vertListCount = 1;
		public const int flags = 2;
		public const int vertCount = 4;
		public const int triCount = 6;
		public const int baseVertIndex = 8;
		public const int triIndices = 12;
		public const int vertInfo = 16;
		public const int verts0 = 32;
		public const int vb0 = 36;
		public const int vertList = 40;
		public const int indexBuffer = 44;
		public const int partBits = 48;
	}

	public static class XSurfaceVertexInfo
	{
		public const int Size = 16;
		public const int vertCount = 0;
		public const int vertsBlend = 8;
		public const int tensionData = 12;
	}

	public static class XRigidVertList
	{
		public const int Size = 12;
		public const int boneOffset = 0;
		public const int vertCount = 2;
		public const int triOffset = 4;
		public const int triCount = 6;
		public const int collisionTree = 8;
	}

	public static class GfxPackedVertex
	{
		public const int Size = 32;
		public const int xyz = 0;
		public const int binormalSign = 12;
		public const int color = 16;
		public const int texCoord = 20;
		public const int normal = 24;
		public const int tangent = 28;
	}

	public static class XBoneInfo
	{
		public const int Size = 44;
		public const int bounds = 0;
		public const int offset = 24;
		public const int radiusSquared = 36;
		public const int collmap = 40;
	}

	public static class XAnimParts
	{
		public const int Size = 104;
		public const int name = 0;
		public const int dataByteCount = 4;
		public const int dataShortCount = 6;
		public const int dataIntCount = 8;
		public const int randomDataByteCount = 10;
		public const int randomDataIntCount = 12;
		public const int numframes = 14;
		public const int bLoop = 16;
		public const int bDelta = 17;
		public const int bDelta3D = 18;
		public const int bLeftHandGripIK = 19;
		public const int streamedFileSize = 20;
		public const int boneCount = 24;
		public const int notifyCount = 34;
		public const int assetType = 35;
		public const int isDefault = 36;
		public const int randomDataShortCount = 40;
		public const int indexCount = 44;
		public const int framerate = 48;
		public const int frequency = 52;
		public const int primedLength = 56;
		public const int loopEntryTime = 60;
		public const int names = 64;
		public const int dataByte = 68;
		public const int dataShort = 72;
		public const int dataInt = 76;
		public const int randomDataShort = 80;
		public const int randomDataByte = 84;
		public const int randomDataInt = 88;
		public const int indices = 92;
		public const int notify = 96;
		public const int deltaPart = 100;
	}

	public static class XAnimNotifyInfo
	{
		public const int Size = 8;
		public const int name = 0;
		public const int time = 4;
	}

	public static class XAnimDeltaPart
	{
		public const int Size = 12;
		public const int trans = 0;
		public const int quat2 = 4;
		public const int quat = 8;
	}

	public static class XAnimPartTrans
	{
		public const int Size = 36;
		public const int size = 0;
		public const int smallTrans = 2;
		public const int u = 4;
	}

	public static class XAnimDeltaPartQuat2
	{
		public const int Size = 12;
		public const int size = 0;
		public const int u = 4;
	}

	public static class XAnimDeltaPartQuat
	{
		public const int Size = 12;
		public const int size = 0;
		public const int u = 4;
	}

	public static class Material
	{
		public const int Size = 112;
		public const int info = 0;
		public const int stateBitsEntry = 48;
		public const int textureCount = 84;
		public const int constantCount = 85;
		public const int stateBitsCount = 86;
		public const int stateFlags = 87;
		public const int cameraRegion = 88;
		public const int probeMipBits = 89;
		public const int techniqueSet = 92;
		public const int textureTable = 96;
		public const int constantTable = 100;
		public const int stateBitsTable = 104;
		public const int thermalMaterial = 108;
	}

	public static class MaterialInfo
	{
		public const int Size = 48;
		public const int name = 0;
		public const int gameFlags = 4;
		public const int pad = 8;
		public const int sortKey = 9;
		public const int textureAtlasRowCount = 10;
		public const int textureAtlasColumnCount = 11;
		public const int drawSurf = 16;
		public const int surfaceTypeBits = 24;
		public const int layeredSurfaceTypes = 28;
		public const int hashIndex = 32;
		public const int surfaceFlags = 36;
		public const int contents = 40;
	}

	public static class MaterialTextureDef
	{
		public const int Size = 16;
		public const int nameHash = 0;
		public const int nameStart = 4;
		public const int nameEnd = 5;
		public const int samplerState = 6;
		public const int semantic = 7;
		public const int isMatureContent = 8;
		public const int pad = 9;
		public const int image = 12;
	}

	public static class MaterialConstantDef
	{
		public const int Size = 32;
		public const int nameHash = 0;
		public const int name = 4;
		public const int literal = 16;
	}

	public static class MaterialTechniqueSet
	{
		public const int Size = 152;
		public const int name = 0;
		public const int worldVertFormat = 4;
		public const int techniques = 8;
	}

	public static class MaterialTechnique
	{
		public const int Size = 32;
		public const int name = 0;
		public const int flags = 4;
		public const int passCount = 6;
		public const int passArray = 8;
	}

	public static class MaterialPass
	{
		public const int Size = 24;
		public const int vertexDecl = 0;
		public const int vertexShader = 4;
		public const int pixelShader = 8;
		public const int perPrimArgCount = 12;
		public const int perObjArgCount = 13;
		public const int stableArgCount = 14;
		public const int customSamplerFlags = 15;
		public const int precompiledIndex = 16;
		public const int materialType = 17;
		public const int args = 20;
	}

	public static class MaterialShaderArgument
	{
		public const int Size = 12;
		public const int type = 0;
		public const int location = 2;
		public const int size = 4;
		public const int buffer = 6;
		public const int u = 8;
	}

	public static class GfxImage
	{
		public const int Size = 80;
		public const int texture = 0;
		public const int mapType = 4;
		public const int semantic = 5;
		public const int category = 6;
		public const int delayLoadPixels = 7;
		public const int picmip = 8;
		public const int noPicmip = 10;
		public const int track = 11;
		public const int cardMemory = 12;
		public const int width = 20;
		public const int height = 22;
		public const int depth = 24;
		public const int levelCount = 26;
		public const int streaming = 27;
		public const int baseSize = 28;
		public const int pixels = 32;
		public const int streamedParts = 36;
		public const int streamedPartCount = 60;
		public const int loadedSize = 64;
		public const int skippedMipLevels = 68;
		public const int name = 72;
		public const int hash = 76;
	}

	public static class GfxImageLoadDef
	{
		public const int Size = 16;
		public const int levelCount = 0;
		public const int flags = 1;
		public const int format = 4;
		public const int resourceSize = 8;
		public const int data = 12;
	}

	public static class GfxStreamedPartInfo
	{
		public const int Size = 24;
		public const int levelCount = 0;
		public const int levelSize = 0;
		public const int hash = 4;
		public const int width = 8;
		public const int height = 10;
		public const int offset = 12;
		public const int size = 16;
		public const int ipakIndex = 16;
		public const int adjacentLeft = 20;
		public const int adjacentRight = 20;
		public const int compressed = 20;
		public const int valid = 20;
	}

	public static class GfxWorld
	{
		public const int Size = 1028;
		public const int name = 0;
		public const int baseName = 4;
		public const int planeCount = 8;
		public const int nodeCount = 12;
		public const int surfaceCount = 16;
		public const int streamInfo = 20;
		public const int skyBoxModel = 36;
		public const int sunParse = 40;
		public const int sunLight = 256;
		public const int sunPrimaryLightIndex = 260;
		public const int primaryLightCount = 264;
		public const int coronaCount = 268;
		public const int coronas = 272;
		public const int shadowMapVolumeCount = 276;
		public const int shadowMapVolumes = 280;
		public const int shadowMapVolumePlaneCount = 284;
		public const int shadowMapVolumePlanes = 288;
		public const int exposureVolumeCount = 292;
		public const int exposureVolumes = 296;
		public const int exposureVolumePlaneCount = 300;
		public const int exposureVolumePlanes = 304;
		public const int worldFogVolumeCount = 308;
		public const int worldFogVolumes = 312;
		public const int worldFogVolumePlaneCount = 316;
		public const int worldFogVolumePlanes = 320;
		public const int worldFogModifierVolumeCount = 324;
		public const int worldFogModifierVolumes = 328;
		public const int worldFogModifierVolumePlaneCount = 332;
		public const int worldFogModifierVolumePlanes = 336;
		public const int lutVolumeCount = 340;
		public const int lutVolumes = 344;
		public const int lutVolumePlaneCount = 348;
		public const int lutVolumePlanes = 352;
		public const int skyDynIntensity = 356;
		public const int dpvsPlanes = 372;
		public const int cellBitsCount = 388;
		public const int cells = 392;
		public const int draw = 396;
		public const int lightGrid = 464;
		public const int modelCount = 536;
		public const int models = 540;
		public const int mins = 544;
		public const int maxs = 556;
		public const int checksum = 568;
		public const int materialMemoryCount = 572;
		public const int materialMemory = 576;
		public const int sun = 580;
		public const int outdoorLookupMatrix = 676;
		public const int outdoorImage = 740;
		public const int cellCasterBits = 744;
		public const int sceneDynModel = 748;
		public const int sceneDynBrush = 752;
		public const int primaryLightEntityShadowVis = 756;
		public const int primaryLightDynEntShadowVis = 760;
		public const int numSiegeSkinInsts = 768;
		public const int siegeSkinInsts = 772;
		public const int shadowGeom = 776;
		public const int lightRegion = 780;
		public const int dpvs = 784;
		public const int dpvsDyn = 900;
		public const int waterDirection = 952;
		public const int waterBuffers = 956;
		public const int waterMaterial = 972;
		public const int coronaMaterial = 976;
		public const int ropeMaterial = 980;
		public const int lutMaterial = 984;
		public const int numOccluders = 988;
		public const int occluders = 992;
		public const int numOutdoorBounds = 996;
		public const int outdoorBounds = 1000;
		public const int heroLightCount = 1004;
		public const int heroLightTreeCount = 1008;
		public const int heroLights = 1012;
		public const int heroLightTree = 1016;
		public const int lightingFlags = 1020;
		public const int lightingQuality = 1024;
	}

	public static class GfxWorldDraw
	{
		public const int Size = 68;
		public const int reflectionProbeCount = 0;
		public const int reflectionProbes = 4;
		public const int reflectionProbeTextures = 8;
		public const int lightmapCount = 12;
		public const int lightmaps = 16;
		public const int lightmapPrimaryTextures = 20;
		public const int lightmapSecondaryTextures = 24;
		public const int vertexCount = 28;
		public const int vertexDataSize0 = 32;
		public const int vd0 = 36;
		public const int vertexDataSize1 = 44;
		public const int vd1 = 48;
		public const int indexCount = 56;
		public const int indices = 60;
		public const int indexBuffer = 64;
	}

	public static class GfxWorldDpvsStatic
	{
		public const int Size = 116;
		public const int smodelCount = 0;
		public const int staticSurfaceCount = 4;
		public const int litSurfsBegin = 8;
		public const int litSurfsEnd = 12;
		public const int litTransSurfsBegin = 16;
		public const int litTransSurfsEnd = 20;
		public const int emissiveOpaqueSurfsBegin = 24;
		public const int emissiveOpaqueSurfsEnd = 28;
		public const int emissiveTransSurfsBegin = 32;
		public const int emissiveTransSurfsEnd = 36;
		public const int smodelVisDataCount = 40;
		public const int surfaceVisDataCount = 44;
		public const int smodelVisData = 48;
		public const int surfaceVisData = 60;
		public const int smodelVisDataCameraSaved = 72;
		public const int surfaceVisDataCameraSaved = 76;
		public const int sortedSurfIndex = 80;
		public const int smodelInsts = 84;
		public const int surfaces = 88;
		public const int smodelDrawInsts = 92;
		public const int surfaceMaterials = 96;
		public const int surfaceCastsSunShadow = 100;
		public const int surfaceCastsShadow = 104;
		public const int smodelCastsShadow = 108;
		public const int usageCount = 112;
	}

	public static class GfxSurface
	{
		public const int Size = 80;
		public const int tris = 0;
		public const int material = 48;
		public const int lightmapIndex = 52;
		public const int reflectionProbeIndex = 53;
		public const int primaryLightIndex = 54;
		public const int flags = 55;
		public const int bounds = 56;
	}

	public static class GfxStaticModelDrawInst
	{
		public const int Size = 152;
		public const int cullDist = 0;
		public const int placement = 4;
		public const int model = 56;
		public const int flags = 60;
		public const int invScaleSq = 64;
		public const int lightingHandle = 68;
		public const int colorsIndex = 70;
		public const int lightingSH = 72;
		public const int primaryLightIndex = 96;
		public const int visibility = 97;
		public const int reflectionProbeIndex = 98;
		public const int smid = 100;
		public const int lmapVertexInfo = 104;
	}

	public static class GfxWorldVertexData0
	{
		public const int Size = 8;
		public const int data = 0;
		public const int vb = 4;
	}

	public static class GfxWorldVertexData1
	{
		public const int Size = 8;
		public const int data = 0;
		public const int vb = 4;
	}

	public static class GfxLightmapArray
	{
		public const int Size = 8;
		public const int primary = 0;
		public const int secondary = 4;
	}

	public static class GfxLight
	{
		public const int Size = 352;
		public const int type = 0;
		public const int canUseShadowMap = 1;
		public const int shadowmapVolume = 2;
		public const int cullDist = 4;
		public const int color = 8;
		public const int dir = 20;
		public const int origin = 32;
		public const int radius = 44;
		public const int cosHalfFovOuter = 48;
		public const int cosHalfFovInner = 52;
		public const int exponent = 56;
		public const int spotShadowIndex = 60;
		public const int dAttenuation = 64;
		public const int roundness = 68;
		public const int angles = 72;
		public const int spotShadowHiDistance = 84;
		public const int diffuseColor = 88;
		public const int shadowColor = 104;
		public const int falloff = 120;
		public const int aAbB = 136;
		public const int cookieControl0 = 152;
		public const int cookieControl1 = 168;
		public const int cookieControl2 = 184;
		public const int viewMatrix = 208;
		public const int projMatrix = 272;
		public const int def = 336;
	}

	public static class GfxReflectionProbe
	{
		public const int Size = 76;
		public const int origin = 0;
		public const int lightingSH = 12;
		public const int reflectionImage = 60;
		public const int probeVolumes = 64;
		public const int probeVolumeCount = 68;
		public const int mipLodBias = 72;
	}

	public static class SunLightParseParams
	{
		public const int Size = 216;
		public const int name = 0;
		public const int initWorldSun = 64;
		public const int fogTransitionTime = 148;
		public const int initWorldFog = 152;
	}

	public static class GfxPackedPlacement
	{
		public const int Size = 52;
		public const int origin = 0;
		public const int axis = 12;
		public const int scale = 48;
	}

	public static class srfTriangles_t
	{
		public const int Size = 48;
		public const int mins = 0;
		public const int vertexDataOffset0 = 12;
		public const int maxs = 16;
		public const int vertexDataOffset1 = 28;
		public const int firstVertex = 32;
		public const int himipRadiusInvSq = 36;
		public const int vertexCount = 40;
		public const int triCount = 42;
		public const int baseIndex = 44;
	}

	public static class clipMap_t
	{
		public const int Size = 332;
		public const int name = 0;
		public const int isInUse = 4;
		public const int info = 8;
		public const int pInfo = 80;
		public const int numStaticModels = 84;
		public const int staticModelList = 88;
		public const int numNodes = 92;
		public const int nodes = 96;
		public const int numLeafs = 100;
		public const int leafs = 104;
		public const int vertCount = 108;
		public const int verts = 112;
		public const int triCount = 116;
		public const int triIndices = 120;
		public const int triEdgeIsWalkable = 124;
		public const int partitionCount = 128;
		public const int partitions = 132;
		public const int aabbTreeCount = 136;
		public const int aabbTrees = 140;
		public const int numSubModels = 144;
		public const int cmodels = 148;
		public const int numClusters = 152;
		public const int clusterBytes = 156;
		public const int visibility = 160;
		public const int vised = 164;
		public const int mapEnts = 168;
		public const int box_brush = 172;
		public const int box_model = 176;
		public const int originalDynEntCount = 252;
		public const int dynEntCount = 254;
		public const int dynEntDefList = 264;
		public const int dynEntPoseList = 272;
		public const int dynEntClientList = 280;
		public const int dynEntServerList = 288;
		public const int dynEntCollList = 296;
		public const int num_constraints = 312;
		public const int constraints = 316;
		public const int max_ropes = 320;
		public const int ropes = 324;
		public const int checksum = 328;
	}

	public static class ClipInfo
	{
		public const int Size = 72;
		public const int planeCount = 0;
		public const int planes = 4;
		public const int numMaterials = 8;
		public const int materials = 12;
		public const int numBrushSides = 16;
		public const int brushsides = 20;
		public const int leafbrushNodesCount = 24;
		public const int leafbrushNodes = 28;
		public const int numLeafBrushes = 32;
		public const int leafbrushes = 36;
		public const int numBrushVerts = 40;
		public const int brushVerts = 44;
		public const int nuinds = 48;
		public const int uinds = 52;
		public const int numBrushes = 56;
		public const int brushes = 60;
		public const int brushBounds = 64;
		public const int brushContents = 68;
	}

	public static class cplane_s
	{
		public const int Size = 20;
		public const int normal = 0;
		public const int dist = 12;
		public const int type = 16;
		public const int signbits = 17;
		public const int pad = 18;
	}

	public static class cbrush_t
	{
		public const int Size = 96;
		public const int mins = 0;
		public const int contents = 12;
		public const int maxs = 16;
		public const int numsides = 28;
		public const int sides = 32;
		public const int axial_cflags = 36;
		public const int axial_sflags = 60;
		public const int numverts = 84;
		public const int verts = 88;
	}

	public static class cbrushside_t
	{
		public const int Size = 12;
		public const int plane = 0;
		public const int cflags = 4;
		public const int sflags = 8;
	}

	public static class cmodel_t
	{
		public const int Size = 76;
		public const int mins = 0;
		public const int maxs = 12;
		public const int radius = 24;
		public const int info = 28;
		public const int leaf = 32;
	}

	public static class cLeafBrushNode_s
	{
		public const int Size = 20;
		public const int axis = 0;
		public const int leafBrushCount = 2;
		public const int contents = 4;
		public const int data = 8;
	}

	public static class cStaticModel_s
	{
		public const int Size = 84;
		public const int writable = 0;
		public const int xmodel = 4;
		public const int contents = 8;
		public const int origin = 12;
		public const int invScaledAxis = 24;
		public const int absmin = 60;
		public const int absmax = 72;
	}

	public static class CollisionAabbTree
	{
		public const int Size = 32;
		public const int origin = 0;
		public const int materialIndex = 12;
		public const int childCount = 14;
		public const int halfSize = 16;
		public const int u = 28;
	}

	public static class CollisionPartition
	{
		public const int Size = 16;
		public const int triCount = 0;
		public const int firstTri = 4;
		public const int nuinds = 8;
		public const int fuind = 12;
	}

	public static class MapEnts
	{
		public const int Size = 36;
		public const int name = 0;
		public const int entityString = 4;
		public const int numEntityChars = 8;
		public const int trigger = 12;
	}

	public static class ComWorld
	{
		public const int Size = 16;
		public const int name = 0;
		public const int isInUse = 4;
		public const int primaryLightCount = 8;
		public const int primaryLights = 12;
	}

	public static class ComPrimaryLight
	{
		public const int Size = 196;
		public const int type = 0;
		public const int canUseShadowMap = 1;
		public const int exponent = 2;
		public const int priority = 3;
		public const int cullDist = 4;
		public const int useCookie = 6;
		public const int shadowmapVolume = 7;
		public const int color = 8;
		public const int dir = 20;
		public const int origin = 32;
		public const int radius = 44;
		public const int cosHalfFovOuter = 48;
		public const int cosHalfFovInner = 52;
		public const int cosHalfFovExpanded = 56;
		public const int rotationLimit = 60;
		public const int translationLimit = 64;
		public const int mipDistance = 68;
		public const int dAttenuation = 72;
		public const int roundness = 76;
		public const int diffuseColor = 80;
		public const int falloff = 96;
		public const int angle = 112;
		public const int aAbB = 128;
		public const int cookieControl0 = 144;
		public const int cookieControl1 = 160;
		public const int cookieControl2 = 176;
		public const int defName = 192;
	}

	public static class WeaponVariantDef
	{
		public const int Size = 716;
		public const int szInternalName = 0;
		public const int iVariantCount = 4;
		public const int weapDef = 8;
		public const int szDisplayName = 12;
		public const int szAltWeaponName = 16;
		public const int szAttachmentUnique = 20;
		public const int attachments = 24;
		public const int attachmentUniques = 28;
		public const int szXAnims = 32;
		public const int hideTags = 36;
		public const int attachViewModel = 40;
		public const int attachWorldModel = 44;
		public const int attachViewModelTag = 48;
		public const int attachWorldModelTag = 52;
		public const int attachViewModelOffsets = 56;
		public const int attachWorldModelOffsets = 152;
		public const int attachViewModelRotations = 248;
		public const int attachWorldModelRotations = 344;
		public const int stowedModelOffsets = 440;
		public const int stowedModelRotations = 452;
		public const int altWeaponIndex = 464;
		public const int iAttachments = 468;
		public const int bIgnoreAttachments = 472;
		public const int iClipSize = 476;
		public const int iReloadTime = 480;
		public const int iReloadEmptyTime = 484;
		public const int iReloadQuickTime = 488;
		public const int iReloadQuickEmptyTime = 492;
		public const int iAdsTransInTime = 496;
		public const int iAdsTransOutTime = 500;
		public const int iAltRaiseTime = 504;
		public const int szAmmoDisplayName = 508;
		public const int szAmmoName = 512;
		public const int iAmmoIndex = 516;
		public const int szClipName = 520;
		public const int iClipIndex = 524;
		public const int fAimAssistRangeAds = 528;
		public const int fAdsSwayHorizScale = 532;
		public const int fAdsSwayVertScale = 536;
		public const int fAdsViewKickCenterSpeed = 540;
		public const int fHipViewKickCenterSpeed = 544;
		public const int fAdsZoomFov1 = 548;
		public const int fAdsZoomFov2 = 552;
		public const int fAdsZoomFov3 = 556;
		public const int fAdsZoomInFrac = 560;
		public const int fAdsZoomOutFrac = 564;
		public const int fOverlayAlphaScale = 568;
		public const int fOOPosAnimLength = 572;
		public const int bSilenced = 580;
		public const int bDualMag = 581;
		public const int bInfraRed = 582;
		public const int bTVGuided = 583;
		public const int perks = 584;
		public const int bAntiQuickScope = 592;
		public const int overlayMaterial = 596;
		public const int overlayMaterialLowRes = 600;
		public const int dpadIcon = 604;
		public const int dpadIconRatio = 608;
		public const int noAmmoOnDpadIcon = 612;
		public const int mmsWeapon = 613;
		public const int mmsInScope = 614;
		public const int mmsFOV = 616;
		public const int mmsAspect = 620;
		public const int mmsMaxDist = 624;
		public const int ikLeftHandIdlePos = 628;
		public const int ikLeftHandOffset = 640;
		public const int ikLeftHandRotation = 652;
		public const int bUsingLeftHandProneIK = 664;
		public const int ikLeftHandProneOffset = 668;
		public const int ikLeftHandProneRotation = 680;
		public const int ikLeftHandUiViewerOffset = 692;
		public const int ikLeftHandUiViewerRotation = 704;
	}

	public static class WeaponDef
	{
		public const int Size = 2448;
		public const int szOverlayName = 0;
		public const int gunXModel = 4;
		public const int handXModel = 8;
		public const int szModeName = 12;
		public const int notetrackSoundMapKeys = 16;
		public const int notetrackSoundMapValues = 20;
		public const int playerAnimType = 24;
		public const int weapType = 28;
		public const int weapClass = 32;
		public const int penetrateTWeaponAttachmentype = 36;
		public const int impactType = 40;
		public const int inventoryType = 44;
		public const int fireType = 48;
		public const int clipType = 52;
		public const int barrelType = 56;
		public const int itemIndex = 60;
		public const int parentWeaponName = 64;
		public const int iJamFireTime = 68;
		public const int overheatWeapon = 72;
		public const int overheatRate = 76;
		public const int cooldownRate = 80;
		public const int overheatEndVal = 84;
		public const int coolWhileFiring = 88;
		public const int fuelTankWeapon = 89;
		public const int iTankLifeTime = 92;
		public const int offhandClass = 96;
		public const int offhandSlot = 100;
		public const int stance = 104;
		public const int viewFlashEffect = 108;
		public const int worldFlashEffect = 112;
		public const int barrelCooldownEffect = 116;
		public const int barrelCooldownMinCount = 120;
		public const int vViewFlashOffset = 124;
		public const int vWorldFlashOffset = 136;
		public const int pickupSound = 148;
		public const int pickupSoundPlayer = 152;
		public const int ammoPickupSound = 156;
		public const int ammoPickupSoundPlayer = 160;
		public const int projectileSound = 164;
		public const int pullbackSound = 168;
		public const int pullbackSoundPlayer = 172;
		public const int fireSound = 176;
		public const int fireSoundPlayer = 180;
		public const int fireLoopSound = 184;
		public const int fireLoopSoundPlayer = 188;
		public const int fireLoopEndSound = 192;
		public const int fireLoopEndSoundPlayer = 196;
		public const int fireStartSound = 200;
		public const int fireStopSound = 204;
		public const int fireKillcamSound = 208;
		public const int fireStartSoundPlayer = 212;
		public const int fireStopSoundPlayer = 216;
		public const int fireKillcamSoundPlayer = 220;
		public const int fireLastSound = 224;
		public const int fireLastSoundPlayer = 228;
		public const int emptyFireSound = 232;
		public const int emptyFireSoundPlayer = 236;
		public const int crackSound = 240;
		public const int whizbySound = 244;
		public const int meleeSwipeSound = 248;
		public const int meleeSwipeSoundPlayer = 252;
		public const int meleeHitSound = 256;
		public const int meleeMissSound = 260;
		public const int rechamberSound = 264;
		public const int rechamberSoundPlayer = 268;
		public const int reloadSound = 272;
		public const int reloadSoundPlayer = 276;
		public const int reloadEmptySound = 280;
		public const int reloadEmptySoundPlayer = 284;
		public const int reloadStartSound = 288;
		public const int reloadStartSoundPlayer = 292;
		public const int reloadEndSound = 296;
		public const int reloadEndSoundPlayer = 300;
		public const int rotateLoopSound = 304;
		public const int rotateLoopSoundPlayer = 308;
		public const int rotateStopSound = 312;
		public const int rotateStopSoundPlayer = 316;
		public const int deploySound = 320;
		public const int deploySoundPlayer = 324;
		public const int finishDeploySound = 328;
		public const int finishDeploySoundPlayer = 332;
		public const int breakdownSound = 336;
		public const int breakdownSoundPlayer = 340;
		public const int finishBreakdownSound = 344;
		public const int finishBreakdownSoundPlayer = 348;
		public const int detonateSound = 352;
		public const int detonateSoundPlayer = 356;
		public const int nightVisionWearSound = 360;
		public const int nightVisionWearSoundPlayer = 364;
		public const int nightVisionRemoveSound = 368;
		public const int nightVisionRemoveSoundPlayer = 372;
		public const int altSwitchSound = 376;
		public const int altSwitchSoundPlayer = 380;
		public const int raiseSound = 384;
		public const int raiseSoundPlayer = 388;
		public const int firstRaiseSound = 392;
		public const int firstRaiseSoundPlayer = 396;
		public const int adsRaiseSoundPlayer = 400;
		public const int adsLowerSoundPlayer = 404;
		public const int putawaySound = 408;
		public const int putawaySoundPlayer = 412;
		public const int overheatSound = 416;
		public const int overheatSoundPlayer = 420;
		public const int adsZoomSound = 424;
		public const int shellCasing = 428;
		public const int shellCasingPlayer = 432;
		public const int bounceSound = 436;
		public const int standMountedWeapdef = 440;
		public const int crouchMountedWeapdef = 444;
		public const int proneMountedWeapdef = 448;
		public const int standMountedIndex = 452;
		public const int crouchMountedIndex = 456;
		public const int proneMountedIndex = 460;
		public const int viewShellEjectEffect = 464;
		public const int worldShellEjectEffect = 468;
		public const int viewLastShotEjectEffect = 472;
		public const int worldLastShotEjectEffect = 476;
		public const int vViewShellEjectOffset = 480;
		public const int vWorldShellEjectOffset = 492;
		public const int vViewShellEjectRotation = 504;
		public const int vWorldShellEjectRotation = 516;
		public const int reticleCenter = 528;
		public const int reticleSide = 532;
		public const int iReticleCenterSize = 536;
		public const int iReticleSideSize = 540;
		public const int iReticleMinOfs = 544;
		public const int activeReticleType = 548;
		public const int vStandMove = 552;
		public const int vStandRot = 564;
		public const int vDuckedOfs = 576;
		public const int vDuckedMove = 588;
		public const int vDuckedSprintOfs = 600;
		public const int vDuckedSprintRot = 612;
		public const int vDuckedSprintBob = 624;
		public const int fDuckedSprintCycleScale = 632;
		public const int vSprintOfs = 636;
		public const int vSprintRot = 648;
		public const int vSprintBob = 660;
		public const int fSprintCycleScale = 668;
		public const int vLowReadyOfs = 672;
		public const int vLowReadyRot = 684;
		public const int vRideOfs = 696;
		public const int vRideRot = 708;
		public const int vDtpOfs = 720;
		public const int vDtpRot = 732;
		public const int vDtpBob = 744;
		public const int fDtpCycleScale = 752;
		public const int vMantleOfs = 756;
		public const int vMantleRot = 768;
		public const int vSlideOfs = 780;
		public const int vSlideRot = 792;
		public const int vDuckedRot = 804;
		public const int vProneOfs = 816;
		public const int vProneMove = 828;
		public const int vProneRot = 840;
		public const int vStrafeMove = 852;
		public const int vStrafeRot = 864;
		public const int fPosMoveRate = 876;
		public const int fPosProneMoveRate = 880;
		public const int fStandMoveMinSpeed = 884;
		public const int fDuckedMoveMinSpeed = 888;
		public const int fProneMoveMinSpeed = 892;
		public const int fPosRotRate = 896;
		public const int fPosProneRotRate = 900;
		public const int fStandRotMinSpeed = 904;
		public const int fDuckedRotMinSpeed = 908;
		public const int fProneRotMinSpeed = 912;
		public const int worldModel = 916;
		public const int worldClipModel = 920;
		public const int rocketModel = 924;
		public const int mountedModel = 928;
		public const int additionalMeleeModel = 932;
		public const int fireTypeIcon = 936;
		public const int hudIcon = 940;
		public const int hudIconRatio = 944;
		public const int indicatorIcon = 948;
		public const int indicatorIconRatio = 952;
		public const int ammoCounterIcon = 956;
		public const int ammoCounterIconRatio = 960;
		public const int ammoCounterClip = 964;
		public const int iStartAmmo = 968;
		public const int iMaxAmmo = 972;
		public const int shotCount = 976;
		public const int szSharedAmmoCapName = 980;
		public const int iSharedAmmoCapIndex = 984;
		public const int iSharedAmmoCap = 988;
		public const int unlimitedAmmo = 992;
		public const int ammoCountClipRelative = 993;
		public const int damage = 996;
		public const int damageRange = 1020;
		public const int minPlayerDamage = 1044;
		public const int damageDuration = 1048;
		public const int damageInterval = 1052;
		public const int playerDamage = 1056;
		public const int iMeleeDamage = 1060;
		public const int iDamageType = 1064;
		public const int explosionTag = 1068;
		public const int iFireDelay = 1072;
		public const int iMeleeDelay = 1076;
		public const int meleeChargeDelay = 1080;
		public const int iDetonateDelay = 1084;
		public const int iSpinUpTime = 1088;
		public const int iSpinDownTime = 1092;
		public const int spinRate = 1096;
		public const int spinLoopSound = 1100;
		public const int spinLoopSoundPlayer = 1104;
		public const int startSpinSound = 1108;
		public const int startSpinSoundPlayer = 1112;
		public const int stopSpinSound = 1116;
		public const int stopSpinSoundPlayer = 1120;
		public const int applySpinPitch = 1124;
		public const int iFireTime = 1128;
		public const int iLastFireTime = 1132;
		public const int iRechamberTime = 1136;
		public const int iRechamberBoltTime = 1140;
		public const int iHoldFireTime = 1144;
		public const int iDetonateTime = 1148;
		public const int iMeleeTime = 1152;
		public const int iBurstDelayTime = 1156;
		public const int meleeChargeTime = 1160;
		public const int iReloadTimeRight = 1164;
		public const int iReloadTimeLeft = 1168;
		public const int reloadShowRocketTime = 1172;
		public const int iReloadEmptyTimeLeft = 1176;
		public const int iReloadAddTime = 1180;
		public const int iReloadEmptyAddTime = 1184;
		public const int iReloadQuickAddTime = 1188;
		public const int iReloadQuickEmptyAddTime = 1192;
		public const int iReloadStartTime = 1196;
		public const int iReloadStartAddTime = 1200;
		public const int iReloadEndTime = 1204;
		public const int iDropTime = 1208;
		public const int iRaiseTime = 1212;
		public const int iAltDropTime = 1216;
		public const int quickDropTime = 1220;
		public const int quickRaiseTime = 1224;
		public const int iFirstRaiseTime = 1228;
		public const int iEmptyRaiseTime = 1232;
		public const int iEmptyDropTime = 1236;
		public const int sprintInTime = 1240;
		public const int sprintLoopTime = 1244;
		public const int sprintOutTime = 1248;
		public const int lowReadyInTime = 1252;
		public const int lowReadyLoopTime = 1256;
		public const int lowReadyOutTime = 1260;
		public const int contFireInTime = 1264;
		public const int contFireLoopTime = 1268;
		public const int contFireOutTime = 1272;
		public const int dtpInTime = 1276;
		public const int dtpLoopTime = 1280;
		public const int dtpOutTime = 1284;
		public const int crawlInTime = 1288;
		public const int crawlForwardTime = 1292;
		public const int crawlBackTime = 1296;
		public const int crawlRightTime = 1300;
		public const int crawlLeftTime = 1304;
		public const int crawlOutFireTime = 1308;
		public const int crawlOutTime = 1312;
		public const int slideInTime = 1316;
		public const int deployTime = 1320;
		public const int breakdownTime = 1324;
		public const int iFlourishTime = 1328;
		public const int nightVisionWearTime = 1332;
		public const int nightVisionWearTimeFadeOutEnd = 1336;
		public const int nightVisionWearTimePowerUp = 1340;
		public const int nightVisionRemoveTime = 1344;
		public const int nightVisionRemoveTimePowerDown = 1348;
		public const int nightVisionRemoveTimeFadeInStart = 1352;
		public const int fuseTime = 1356;
		public const int aiFuseTime = 1360;
		public const int lockOnRadius = 1364;
		public const int lockOnSpeed = 1368;
		public const int requireLockonToFire = 1372;
		public const int noAdsWhenMagEmpty = 1373;
		public const int avoidDropCleanup = 1374;
		public const int stackFire = 1376;
		public const int stackFireSpread = 1380;
		public const int stackFireAccuracyDecay = 1384;
		public const int stackSound = 1388;
		public const int autoAimRange = 1392;
		public const int aimAssistRange = 1396;
		public const int mountableWeapon = 1400;
		public const int aimPadding = 1404;
		public const int enemyCrosshairRange = 1408;
		public const int crosshairColorChange = 1412;
		public const int moveSpeedScale = 1416;
		public const int adsMoveSpeedScale = 1420;
		public const int sprintDurationScale = 1424;
		public const int overlayReticle = 1428;
		public const int overlayInterface = 1432;
		public const int overlayWidth = 1436;
		public const int overlayHeight = 1440;
		public const int fAdsBobFactor = 1444;
		public const int fAdsViewBobMult = 1448;
		public const int bHoldBreathToSteady = 1452;
		public const int fHipSpreadStandMin = 1456;
		public const int fHipSpreadDuckedMin = 1460;
		public const int fHipSpreadProneMin = 1464;
		public const int hipSpreadStandMax = 1468;
		public const int hipSpreadDuckedMax = 1472;
		public const int hipSpreadProneMax = 1476;
		public const int fHipSpreadDecayRate = 1480;
		public const int fHipSpreadFireAdd = 1484;
		public const int fHipSpreadTurnAdd = 1488;
		public const int fHipSpreadMoveAdd = 1492;
		public const int fHipSpreadDuckedDecay = 1496;
		public const int fHipSpreadProneDecay = 1500;
		public const int fHipReticleSidePos = 1504;
		public const int fAdsIdleAmount = 1508;
		public const int fHipIdleAmount = 1512;
		public const int adsIdleSpeed = 1516;
		public const int hipIdleSpeed = 1520;
		public const int fIdleCrouchFactor = 1524;
		public const int fIdleProneFactor = 1528;
		public const int fGunMaxPitch = 1532;
		public const int fGunMaxYaw = 1536;
		public const int swayMaxAngle = 1540;
		public const int swayLerpSpeed = 1544;
		public const int swayPitchScale = 1548;
		public const int swayYawScale = 1552;
		public const int swayHorizScale = 1556;
		public const int swayVertScale = 1560;
		public const int swayShellShockScale = 1564;
		public const int adsSwayMaxAngle = 1568;
		public const int adsSwayLerpSpeed = 1572;
		public const int adsSwayPitchScale = 1576;
		public const int adsSwayYawScale = 1580;
		public const int sharedAmmo = 1584;
		public const int bRifleBullet = 1585;
		public const int armorPiercing = 1586;
		public const int bAirburstWeapon = 1587;
		public const int bBoltAction = 1588;
		public const int bUseAltTagFlash = 1589;
		public const int bUseAntiLagRewind = 1590;
		public const int bIsCarriedKillstreakWeapon = 1591;
		public const int aimDownSight = 1592;
		public const int bRechamberWhileAds = 1593;
		public const int bReloadWhileAds = 1594;
		public const int adsViewErrorMin = 1596;
		public const int adsViewErrorMax = 1600;
		public const int bCookOffHold = 1604;
		public const int bClipOnly = 1605;
		public const int bCanUseInVehicle = 1606;
		public const int bNoDropsOrRaises = 1607;
		public const int adsFireOnly = 1608;
		public const int cancelAutoHolsterWhenEmpty = 1609;
		public const int suppressAmmoReserveDisplay = 1610;
		public const int laserSight = 1611;
		public const int laserSightDuringNightvision = 1612;
		public const int bHideThirdPerson = 1613;
		public const int bHasBayonet = 1614;
		public const int bDualWield = 1615;
		public const int bExplodeOnGround = 1616;
		public const int bThrowBack = 1617;
		public const int bRetrievable = 1618;
		public const int bDieOnRespawn = 1619;
		public const int bNoThirdPersonDropsOrRaises = 1620;
		public const int bContinuousFire = 1621;
		public const int bNoPing = 1622;
		public const int bForceBounce = 1623;
		public const int bUseDroppedModelAsStowed = 1624;
		public const int bNoQuickDropWhenEmpty = 1625;
		public const int bKeepCrosshairWhenADS = 1626;
		public const int bUseOnlyAltWeaoponHideTagsInAltMode = 1627;
		public const int bAltWeaponAdsOnly = 1628;
		public const int bAltWeaponDisableSwitching = 1629;
		public const int killIcon = 1632;
		public const int killIconRatio = 1636;
		public const int flipKillIcon = 1640;
		public const int bNoPartialReload = 1641;
		public const int bSegmentedReload = 1642;
		public const int bNoADSAutoReload = 1643;
		public const int iReloadAmmoAdd = 1644;
		public const int iReloadStartAdd = 1648;
		public const int szSpawnedGrenadeWeaponName = 1652;
		public const int szDualWieldWeaponName = 1656;
		public const int dualWieldWeaponIndex = 1660;
		public const int iDropAmmoMin = 1664;
		public const int iDropAmmoMax = 1668;
		public const int iDropClipAmmoMin = 1672;
		public const int iDropClipAmmoMax = 1676;
		public const int iShotsBeforeRechamber = 1680;
		public const int blocksProne = 1684;
		public const int bShowIndicator = 1685;
		public const int isRollingGrenade = 1688;
		public const int useBallisticPrediction = 1692;
		public const int isValuable = 1696;
		public const int isTacticalInsertion = 1700;
		public const int isReviveWeapon = 1704;
		public const int bUseRigidBodyOnVehicle = 1705;
		public const int iExplosionRadius = 1708;
		public const int iExplosionRadiusMin = 1712;
		public const int iIndicatorRadius = 1716;
		public const int iExplosionInnerDamage = 1720;
		public const int iExplosionOuterDamage = 1724;
		public const int damageConeAngle = 1728;
		public const int iProjectileSpeed = 1732;
		public const int iProjectileSpeedUp = 1736;
		public const int iProjectileSpeedRelativeUp = 1740;
		public const int iProjectileSpeedForward = 1744;
		public const int fProjectileTakeParentVelocity = 1748;
		public const int iProjectileActivateDist = 1752;
		public const int projLifetime = 1756;
		public const int timeToAccelerate = 1760;
		public const int projectileCurvature = 1764;
		public const int projectileModel = 1768;
		public const int projExplosion = 1772;
		public const int projExplosionEffect = 1776;
		public const int projExplosionEffectForceNormalUp = 1780;
		public const int projExplosionEffect2 = 1784;
		public const int projExplosionEffect2ForceNormalUp = 1788;
		public const int projExplosionEffect3 = 1792;
		public const int projExplosionEffect3ForceNormalUp = 1796;
		public const int projExplosionEffect4 = 1800;
		public const int projExplosionEffect4ForceNormalUp = 1804;
		public const int projExplosionEffect5 = 1808;
		public const int projExplosionEffect5ForceNormalUp = 1812;
		public const int projDudEffect = 1816;
		public const int projExplosionSound = 1820;
		public const int projDudSound = 1824;
		public const int mortarShellSound = 1828;
		public const int tankShellSound = 1832;
		public const int bProjImpactExplode = 1836;
		public const int bProjSentientImpactExplode = 1837;
		public const int bProjExplodeWhenStationary = 1838;
		public const int bBulletImpactExplode = 1839;
		public const int stickiness = 1840;
		public const int rotateType = 1844;
		public const int plantable = 1848;
		public const int hasDetonator = 1849;
		public const int timedDetonation = 1850;
		public const int bNoCrumpleMissile = 1851;
		public const int rotate = 1852;
		public const int bKeepRolling = 1853;
		public const int holdButtonToThrow = 1854;
		public const int offhandHoldIsCancelable = 1855;
		public const int freezeMovementWhenFiring = 1856;
		public const int lowAmmoWarningThreshold = 1860;
		public const int bDisallowAtMatchStart = 1864;
		public const int meleeChargeRange = 1868;
		public const int bUseAsMelee = 1872;
		public const int isCameraSensor = 1873;
		public const int isAcousticSensor = 1874;
		public const int isLaserSensor = 1875;
		public const int isHoldUseGrenade = 1876;
		public const int parallelBounce = 1880;
		public const int perpendicularBounce = 1884;
		public const int projTrailEffect = 1888;
		public const int vProjectileColor = 1892;
		public const int guidedMissileType = 1904;
		public const int maxSteeringAccel = 1908;
		public const int projIgnitionDelay = 1912;
		public const int projIgnitionEffect = 1916;
		public const int projIgnitionSound = 1920;
		public const int fAdsAimPitch = 1924;
		public const int fAdsCrosshairInFrac = 1928;
		public const int fAdsCrosshairOutFrac = 1932;
		public const int adsGunKickReducedKickBullets = 1936;
		public const int adsGunKickReducedKickPercent = 1940;
		public const int fAdsGunKickPitchMin = 1944;
		public const int fAdsGunKickPitchMax = 1948;
		public const int fAdsGunKickYawMin = 1952;
		public const int fAdsGunKickYawMax = 1956;
		public const int fAdsGunKickAccel = 1960;
		public const int fAdsGunKickSpeedMax = 1964;
		public const int fAdsGunKickSpeedDecay = 1968;
		public const int fAdsGunKickStaticDecay = 1972;
		public const int fAdsViewKickPitchMin = 1976;
		public const int fAdsViewKickPitchMax = 1980;
		public const int fAdsViewKickMinMagnitude = 1984;
		public const int fAdsViewKickYawMin = 1988;
		public const int fAdsViewKickYawMax = 1992;
		public const int fAdsRecoilReductionRate = 1996;
		public const int fAdsRecoilReductionLimit = 2000;
		public const int fAdsRecoilReturnRate = 2004;
		public const int fAdsViewScatterMin = 2008;
		public const int fAdsViewScatterMax = 2012;
		public const int fAdsSpread = 2016;
		public const int hipGunKickReducedKickBullets = 2020;
		public const int hipGunKickReducedKickPercent = 2024;
		public const int fHipGunKickPitchMin = 2028;
		public const int fHipGunKickPitchMax = 2032;
		public const int fHipGunKickYawMin = 2036;
		public const int fHipGunKickYawMax = 2040;
		public const int fHipGunKickAccel = 2044;
		public const int fHipGunKickSpeedMax = 2048;
		public const int fHipGunKickSpeedDecay = 2052;
		public const int fHipGunKickStaticDecay = 2056;
		public const int fHipViewKickPitchMin = 2060;
		public const int fHipViewKickPitchMax = 2064;
		public const int fHipViewKickMinMagnitude = 2068;
		public const int fHipViewKickYawMin = 2072;
		public const int fHipViewKickYawMax = 2076;
		public const int fHipViewScatterMin = 2080;
		public const int fHipViewScatterMax = 2084;
		public const int fAdsViewKickCenterDuckedScale = 2088;
		public const int fAdsViewKickCenterProneScale = 2092;
		public const int fAntiQuickScopeTime = 2096;
		public const int fAntiQuickScopeScale = 2100;
		public const int fAntiQuickScopeSpreadMultiplier = 2104;
		public const int fAntiQuickScopeSpreadMax = 2108;
		public const int fAntiQuickScopeSwayFactor = 2112;
		public const int fightDist = 2116;
		public const int maxDist = 2120;
		public const int aiVsAiAccuracyGraphName = 2124;
		public const int aiVsPlayerAccuracyGraphName = 2128;
		public const int aiVsAiAccuracyGraphKnots = 2132;
		public const int aiVsPlayerAccuracyGraphKnots = 2136;
		public const int originalAiVsAiAccuracyGraphKnots = 2140;
		public const int originalAiVsPlayerAccuracyGraphKnots = 2144;
		public const int aiVsAiAccuracyGraphKnotCount = 2148;
		public const int aiVsPlayerAccuracyGraphKnotCount = 2152;
		public const int originalAiVsAiAccuracyGraphKnotCount = 2156;
		public const int originalAiVsPlayerAccuracyGraphKnotCount = 2160;
		public const int iPositionReloadTransTime = 2164;
		public const int leftArc = 2168;
		public const int rightArc = 2172;
		public const int topArc = 2176;
		public const int bottomArc = 2180;
		public const int accuracy = 2184;
		public const int aiSpread = 2188;
		public const int playerSpread = 2192;
		public const int minTurnSpeed = 2196;
		public const int maxTurnSpeed = 2204;
		public const int pitchConvergenceTime = 2212;
		public const int yawConvergenceTime = 2216;
		public const int suppressTime = 2220;
		public const int maxRange = 2224;
		public const int fAnimHorRotateInc = 2228;
		public const int fPlayerPositionDist = 2232;
		public const int szUseHintString = 2236;
		public const int dropHintString = 2240;
		public const int iUseHintStringIndex = 2244;
		public const int dropHintStringIndex = 2248;
		public const int horizViewJitter = 2252;
		public const int vertViewJitter = 2256;
		public const int cameraShakeScale = 2260;
		public const int cameraShakeDuration = 2264;
		public const int cameraShakeRadius = 2268;
		public const int explosionCameraShakeScale = 2272;
		public const int explosionCameraShakeDuration = 2276;
		public const int explosionCameraShakeRadius = 2280;
		public const int szScript = 2284;
		public const int destabilizationRateTime = 2288;
		public const int destabilizationCurvatureMax = 2292;
		public const int destabilizeDistance = 2296;
		public const int locationDamageMultipliers = 2300;
		public const int fireRumble = 2304;
		public const int meleeImpactRumble = 2308;
		public const int reloadRumble = 2312;
		public const int explosionRumble = 2316;
		public const int tracerType = 2320;
		public const int enemyTracerType = 2324;
		public const int adsDofStart = 2328;
		public const int adsDofEnd = 2332;
		public const int hipDofStart = 2336;
		public const int hipDofEnd = 2340;
		public const int scanSpeed = 2344;
		public const int scanAccel = 2348;
		public const int scanPauseTime = 2352;
		public const int flameTableFirstPerson = 2356;
		public const int flameTableThirdPerson = 2360;
		public const int flameTableFirstPersonPtr = 2364;
		public const int flameTableThirdPersonPtr = 2368;
		public const int tagFx_preparationEffect = 2372;
		public const int tagFlash_preparationEffect = 2376;
		public const int doGibbing = 2380;
		public const int maxGibDistance = 2384;
		public const int altScopeADSTransInTime = 2388;
		public const int altScopeADSTransOutTime = 2392;
		public const int iIntroFireTime = 2396;
		public const int iIntroFireLength = 2400;
		public const int meleeSwipeEffect = 2404;
		public const int meleeImpactEffect = 2408;
		public const int meleeImpactNoBloodEffect = 2412;
		public const int throwBackType = 2416;
		public const int weaponCamo = 2420;
		public const int customFloat0 = 2424;
		public const int customFloat1 = 2428;
		public const int customFloat2 = 2432;
		public const int customBool0 = 2436;
		public const int customBool1 = 2440;
		public const int customBool2 = 2444;
	}

	public static class WeaponAttachment
	{
		public const int Size = 284;
		public const int szInternalName = 0;
		public const int szDisplayName = 4;
		public const int attachmentType = 8;
		public const int attachmentPoint = 12;
		public const int penetrateType = 16;
		public const int fireType = 20;
		public const int firstRaisePriority = 24;
		public const int fHipIdleAmount = 28;
		public const int bAltWeaponAdsOnly = 32;
		public const int bAltWeaponDisableSwitching = 33;
		public const int altScopeADSTransInTime = 36;
		public const int altScopeADSTransOutTime = 40;
		public const int bSilenced = 44;
		public const int bDualMag = 45;
		public const int laserSight = 46;
		public const int bInfraRed = 47;
		public const int bUseAsMelee = 48;
		public const int bDualWield = 49;
		public const int sharedAmmo = 50;
		public const int fDamageRangeScale = 52;
		public const int fAdsZoomFov1 = 56;
		public const int fAdsZoomFov2 = 60;
		public const int fAdsZoomFov3 = 64;
		public const int fAdsZoomInFrac = 68;
		public const int fAdsZoomOutFrac = 72;
		public const int fAdsTransInTimeScale = 76;
		public const int fAdsTransOutTimeScale = 80;
		public const int fAdsRecoilReductionRate = 84;
		public const int fAdsRecoilReductionLimit = 88;
		public const int fAdsViewKickCenterSpeedScale = 92;
		public const int fAdsIdleAmountScale = 96;
		public const int swayOverride = 100;
		public const int swayMaxAngle = 104;
		public const int swayLerpSpeed = 108;
		public const int swayPitchScale = 112;
		public const int swayYawScale = 116;
		public const int swayHorizScale = 120;
		public const int swayVertScale = 124;
		public const int adsSwayOverride = 128;
		public const int adsSwayMaxAngle = 132;
		public const int adsSwayLerpSpeed = 136;
		public const int adsSwayPitchScale = 140;
		public const int adsSwayYawScale = 144;
		public const int fAdsSwayHorizScale = 148;
		public const int fAdsSwayVertScale = 152;
		public const int adsMoveSpeedScale = 156;
		public const int fHipSpreadMinScale = 160;
		public const int fHipSpreadMaxScale = 164;
		public const int strafeRotR = 168;
		public const int standMoveF = 172;
		public const int vStandRot = 176;
		public const int fFireTimeScale = 188;
		public const int fReloadTimeScale = 192;
		public const int fReloadEmptyTimeScale = 196;
		public const int fReloadAddTimeScale = 200;
		public const int fReloadQuickTimeScale = 204;
		public const int fReloadQuickEmptyTimeScale = 208;
		public const int fReloadQuickAddTimeScale = 212;
		public const int mmsWeapon = 216;
		public const int mmsInScope = 217;
		public const int mmsFOV = 220;
		public const int mmsAspect = 224;
		public const int mmsMaxDist = 228;
		public const int clipSizeScale = 232;
		public const int iClipSize = 236;
		public const int stackFire = 240;
		public const int stackFireSpread = 244;
		public const int stackFireAccuracyDecay = 248;
		public const int perks = 252;
		public const int customFloat0 = 260;
		public const int customFloat1 = 264;
		public const int customFloat2 = 268;
		public const int customBool0 = 272;
		public const int customBool1 = 276;
		public const int customBool2 = 280;
	}

	public static class WeaponAttachmentUnique
	{
		public const int Size = 424;
		public const int szInternalName = 0;
		public const int attachmentType = 4;
		public const int siblingLink = 8;
		public const int childLink = 12;
		public const int combinedAttachmentTypeMask = 16;
		public const int szAltWeaponName = 20;
		public const int altWeaponIndex = 24;
		public const int szDualWieldWeaponName = 28;
		public const int dualWieldWeaponIndex = 32;
		public const int hideTags = 36;
		public const int viewModel = 40;
		public const int viewModelAdditional = 44;
		public const int viewModelADS = 48;
		public const int worldModel = 52;
		public const int worldModelAdditional = 56;
		public const int viewModelTag = 60;
		public const int worldModelTag = 64;
		public const int viewModelOffsets = 68;
		public const int worldModelOffsets = 80;
		public const int viewModelRotations = 92;
		public const int worldModelRotations = 104;
		public const int viewModelAddOffsets = 116;
		public const int worldModelAddOffsets = 128;
		public const int viewModelAddRotations = 140;
		public const int worldModelAddRotations = 152;
		public const int weaponCamo = 164;
		public const int disableBaseWeaponAttachment = 168;
		public const int disableBaseWeaponClip = 169;
		public const int overrideBaseWeaponAttachmentOffsets = 170;
		public const int viewModelOffsetBaseAttachment = 172;
		public const int worldModelOffsetBaseAttachment = 184;
		public const int overlayMaterial = 196;
		public const int overlayMaterialLowRes = 200;
		public const int overlayReticle = 204;
		public const int iFirstRaiseTime = 208;
		public const int iAltRaiseTime = 212;
		public const int iAltDropTime = 216;
		public const int iReloadAmmoAdd = 220;
		public const int iReloadStartAdd = 224;
		public const int bSegmentedReload = 228;
		public const int szXAnims = 232;
		public const int animationOverrides = 236;
		public const int locationDamageMultipliers = 248;
		public const int soundOverrides = 252;
		public const int fireSound = 256;
		public const int fireSoundPlayer = 260;
		public const int fireLoopSound = 264;
		public const int fireLoopSoundPlayer = 268;
		public const int fireLoopEndSound = 272;
		public const int fireLoopEndSoundPlayer = 276;
		public const int fireStartSound = 280;
		public const int fireStopSound = 284;
		public const int fireStartSoundPlayer = 288;
		public const int fireStopSoundPlayer = 292;
		public const int fireLastSound = 296;
		public const int fireLastSoundPlayer = 300;
		public const int fireKillcamSound = 304;
		public const int fireKillcamSoundPlayer = 308;
		public const int effectOverrides = 312;
		public const int viewFlashEffect = 316;
		public const int worldFlashEffect = 320;
		public const int tracerType = 324;
		public const int enemyTracerType = 328;
		public const int adsDofStart = 332;
		public const int adsDofEnd = 336;
		public const int iAmmoIndex = 340;
		public const int iClipIndex = 344;
		public const int bOverrideLeftHandIK = 348;
		public const int bOverrideLeftHandProneIK = 349;
		public const int ikLeftHandOffset = 352;
		public const int ikLeftHandRotation = 364;
		public const int ikLeftHandProneOffset = 376;
		public const int ikLeftHandProneRotation = 388;
		public const int customFloat0 = 400;
		public const int customFloat1 = 404;
		public const int customFloat2 = 408;
		public const int customBool0 = 412;
		public const int customBool1 = 416;
		public const int customBool2 = 420;
	}

	public static class SndBank
	{
		public const int Size = 4756;
		public const int name = 0;
		public const int aliasCount = 4;
		public const int alias = 8;
		public const int aliasIndex = 12;
		public const int radverbCount = 16;
		public const int radverbs = 20;
		public const int duckCount = 24;
		public const int ducks = 28;
		public const int streamAssetBank = 32;
		public const int loadAssetBank = 2370;
		public const int loadedAssets = 4708;
		public const int scriptIdLookupCount = 4736;
		public const int scriptIdLookups = 4740;
		public const int state = 4744;
		public const int streamRequestId = 4748;
		public const int pendingIo = 4752;
		public const int ioError = 4753;
		public const int runtimeAssetLoad = 4754;
	}

	public static class SndAliasList
	{
		public const int Size = 20;
		public const int name = 0;
		public const int id = 4;
		public const int head = 8;
		public const int count = 12;
		public const int sequence = 16;
	}

	public static class SndAlias
	{
		public const int Size = 96;
		public const int name = 0;
		public const int id = 4;
		public const int subtitle = 8;
		public const int secondaryName = 12;
		public const int assetId = 16;
		public const int assetFileName = 20;
		public const int flags = 24;
		public const int duck = 32;
		public const int contextType = 36;
		public const int contextValue = 40;
		public const int stopOnPlay = 44;
		public const int futzPatch = 48;
		public const int fluxTime = 52;
		public const int startDelay = 54;
		public const int reverbSend = 56;
		public const int centerSend = 58;
		public const int volMin = 60;
		public const int volMax = 62;
		public const int pitchMin = 64;
		public const int pitchMax = 66;
		public const int distMin = 68;
		public const int distMax = 70;
		public const int distReverbMax = 72;
		public const int envelopMin = 74;
		public const int envelopMax = 76;
		public const int envelopPercentage = 78;
		public const int fadeIn = 80;
		public const int fadeOut = 82;
		public const int dopplerScale = 84;
		public const int minPriorityThreshold = 86;
		public const int maxPriorityThreshold = 87;
		public const int probability = 88;
		public const int occlusionLevel = 89;
		public const int minPriority = 90;
		public const int maxPriority = 91;
		public const int pan = 92;
		public const int limitCount = 93;
		public const int entityLimitCount = 94;
		public const int duckGroup = 95;
	}

	public static class SndRuntimeAssetBank
	{
		public const int Size = 2338;
		public const int zone = 0;
		public const int language = 4;
		public const int fileHandle = 8;
		public const int header = 12;
		public const int entryOffset = 2060;
		public const int linkTimeChecksum = 2064;
		public const int filename = 2080;
		public const int indicesLoaded = 2336;
		public const int indicesAllocated = 2337;
	}

	public static class SndLoadedAssets
	{
		public const int Size = 28;
		public const int zone = 0;
		public const int language = 4;
		public const int loadedCount = 8;
		public const int entryCount = 12;
		public const int entries = 16;
		public const int dataSize = 20;
		public const int data = 24;
	}

	public static class VehicleDef
	{
		public const int Size = 2604;
		public const int name = 0;
		public const int type = 4;
		public const int remoteControl = 8;
		public const int bulletDamage = 12;
		public const int armorPiercingDamage = 16;
		public const int grenadeDamage = 20;
		public const int projectileDamage = 24;
		public const int projectileSplashDamage = 28;
		public const int heavyExplosiveDamage = 32;
		public const int cameraMode = 36;
		public const int autoRecenterOnAccel = 40;
		public const int thirdPersonDriver = 44;
		public const int thirdPersonUseVehicleRoll = 48;
		public const int thirdPersonCameraPitchVehicleRelative = 52;
		public const int thirdPersonCameraHeightWorldRelative = 56;
		public const int thirdPersonCameraRange = 60;
		public const int thirdPersonCameraMinPitchClamp = 64;
		public const int thirdPersonCameraMaxPitchClamp = 68;
		public const int thirdPersonCameraHeight = 72;
		public const int thirdPersonCameraPitch = 80;
		public const int cameraAlwaysAutoCenter = 88;
		public const int cameraAutoCenterLerpRate = 92;
		public const int cameraAutoCenterMaxLerpRate = 96;
		public const int thirdPersonCameraSpringDistance = 100;
		public const int thirdPersonCameraSpringTime = 104;
		public const int thirdPersonCameraHandbrakeTurnRateInc = 108;
		public const int cameraFOV = 112;
		public const int cameraRollFraction = 116;
		public const int tagPlayerOffset = 120;
		public const int killcamCollision = 132;
		public const int killcamDist = 136;
		public const int killcamZDist = 140;
		public const int killcamMinDist = 144;
		public const int killcamZTargetOffset = 148;
		public const int killcamFOV = 152;
		public const int killcamNearBlur = 156;
		public const int killcamNearBlurStart = 160;
		public const int killcamNearBlurEnd = 164;
		public const int killcamFarBlur = 168;
		public const int killcamFarBlurStart = 172;
		public const int killcamFarBlurEnd = 176;
		public const int isDrivable = 180;
		public const int numberOfSeats = 184;
		public const int numberOfGunners = 188;
		public const int seatSwitchOrder = 192;
		public const int driverControlledGunPos = 236;
		public const int entryPointRadius = 240;
		public const int texScrollScale = 260;
		public const int wheelRotRate = 264;
		public const int extraWheelRotScale = 268;
		public const int wheelChildTakesSteerYaw = 272;
		public const int maxSpeed = 276;
		public const int maxSpeedVertical = 280;
		public const int accel = 284;
		public const int accelVertical = 288;
		public const int rotRate = 292;
		public const int rotAccel = 296;
		public const int maxBodyPitch = 300;
		public const int maxBodyRoll = 304;
		public const int collisionDamage = 308;
		public const int collisionSpeed = 312;
		public const int suspensionTravel = 316;
		public const int heliCollisionScalar = 320;
		public const int viewPitchOffset = 324;
		public const int viewInfluence = 328;
		public const int tiltFromAcceleration = 332;
		public const int tiltFromDeceleration = 340;
		public const int tiltFromVelocity = 348;
		public const int tiltSpeed = 356;
		public const int turretWeapon = 364;
		public const int turretViewLimits = 368;
		public const int turretRotRate = 400;
		public const int turretClampPlayerView = 404;
		public const int turretLockTurretToPlayerView = 408;
		public const int gunnerWeapon = 412;
		public const int gunnerWeaponIndex = 428;
		public const int gunnerRotRate = 436;
		public const int gunnerRestAngles = 440;
		public const int passengerViewLimits = 472;
		public const int sndNames = 664;
		public const int sndIndices = 672;
		public const int sndMaterialNames = 680;
		public const int skidSpeedMin = 692;
		public const int skidSpeedMax = 696;
		public const int futzName = 700;
		public const int futzBlend = 704;
		public const int animType = 708;
		public const int animSet = 712;
		public const int scriptedAnimationEntry = 716;
		public const int mantleAngles = 720;
		public const int extraWheelTags = 736;
		public const int driverHideTag = 744;
		public const int attachmentModels = 748;
		public const int attachmentTags = 764;
		public const int deathAttachmentModels = 772;
		public const int deathAttachmentTags = 788;
		public const int tracerOffset = 796;
		public const int model = 804;
		public const int viewModel = 808;
		public const int deathModel = 812;
		public const int enemyModel = 816;
		public const int modelSwapDelay = 820;
		public const int exhaustFx = 824;
		public const int oneExhaust = 828;
		public const int treadFx = 832;
		public const int deathFx = 960;
		public const int deathFxTag = 964;
		public const int deathFxSound = 968;
		public const int lightFx = 972;
		public const int lightFxTag = 988;
		public const int friendlyLightFx = 996;
		public const int friendlyLightFxTag = 1000;
		public const int enemyLightFx = 1004;
		public const int enemyLightFxTag = 1008;
		public const int radiusDamageMin = 1012;
		public const int radiusDamageMax = 1016;
		public const int radiusDamageRadius = 1020;
		public const int shootShock = 1024;
		public const int shootRumble = 1028;
		public const int deathQuakeScale = 1032;
		public const int deathQuakeDuration = 1036;
		public const int deathQuakeRadius = 1040;
		public const int rumbleType = 1044;
		public const int rumbleScale = 1048;
		public const int rumbleDuration = 1052;
		public const int rumbleRadius = 1056;
		public const int rumbleBaseTime = 1060;
		public const int rumbleAdditionalTime = 1064;
		public const int healthDefault = 1068;
		public const int healthMin = 1072;
		public const int healthMax = 1076;
		public const int eTeam = 1080;
		public const int boostAccelMultiplier = 1084;
		public const int boostDuration = 1088;
		public const int boostSpeedIncrease = 1092;
		public const int addToCompass = 1096;
		public const int addToCompassEnemy = 1100;
		public const int compassIcon = 1104;
		public const int compassIconMaterial = 1108;
		public const int gasButtonName = 1112;
		public const int gasButton = 1116;
		public const int reverseBrakeButtonName = 1120;
		public const int reverseBrakeButton = 1124;
		public const int handBrakeButtonName = 1128;
		public const int handBrakeButton = 1132;
		public const int attackButtonName = 1136;
		public const int attackButton = 1140;
		public const int attackSecondaryButtonName = 1144;
		public const int attackSecondaryButton = 1148;
		public const int boostButtonName = 1152;
		public const int boostButton = 1156;
		public const int moveUpButtonName = 1160;
		public const int moveUpButton = 1164;
		public const int moveDownButtonName = 1168;
		public const int moveDownButton = 1172;
		public const int switchSeatButtonName = 1176;
		public const int switchSeatButton = 1180;
		public const int steerGraphName = 1184;
		public const int steerGraph = 1188;
		public const int accelGraphName = 1192;
		public const int accelGraph = 1196;
		public const int isNitrous = 1200;
		public const int isFourWheelSteering = 1204;
		public const int useCollmap = 1208;
		public const int radius = 1212;
		public const int minHeight = 1216;
		public const int maxHeight = 1220;
		public const int max_fric_tilt_angle = 1224;
		public const int max_fric_tilt = 1228;
		public const int noDirectionalDamage = 1232;
		public const int fakeBodyStabilizer = 1236;
		public const int vehHelicopterBoundsRadius = 1240;
		public const int vehHelicopterDecelerationFwd = 1244;
		public const int vehHelicopterDecelerationSide = 1248;
		public const int vehHelicopterDecelerationUp = 1252;
		public const int vehHelicopterTiltFromControllerAxes = 1256;
		public const int vehHelicopterTiltFromFwdAndYaw = 1260;
		public const int vehHelicopterTiltFromFwdAndYaw_VelAtMaxTilt = 1264;
		public const int vehHelicopterTiltMomentum = 1268;
		public const int vehHelicopterQuadRotor = 1272;
		public const int vehHelicopterAccelTwardsView = 1276;
		public const int maxRotorArmMovementAngle = 1280;
		public const int maxRotorArmRotationAngle = 1284;
		public const int vehHelicopterMaintainHeight = 1288;
		public const int vehHelicopterMaintainMaxHeight = 1292;
		public const int vehHelicopterMaintainHeightLimit = 1296;
		public const int vehHelicopterMaintainHeightAccel = 1300;
		public const int vehHelicopterMaintainHeightMinimum = 1304;
		public const int vehHelicopterMaintainHeightMaximum = 1308;
		public const int vehHelicopterMaintainCeilingMinimum = 1312;
		public const int joltVehicle = 1316;
		public const int joltVehicleDriver = 1320;
		public const int joltMaxTime = 1324;
		public const int joltTime = 1328;
		public const int joltWaves = 1332;
		public const int joltIntensity = 1336;
		public const int nitrousVehParams = 1340;
		public const int driveBySoundRadius = 1592;
		public const int driveBySounds = 1600;
		public const int doFootSteps = 2080;
		public const int isSentient = 2084;
		public const int engine = 2088;
		public const int antenna = 2544;
		public const int csvInclude = 2576;
		public const int customFloat0 = 2580;
		public const int customFloat1 = 2584;
		public const int customFloat2 = 2588;
		public const int customBool0 = 2592;
		public const int customBool1 = 2596;
		public const int customBool2 = 2600;
	}

	public static class LocalizeEntry
	{
		public const int Size = 8;
		public const int value = 0;
		public const int name = 4;
	}

	public static class RawFile
	{
		public const int Size = 12;
		public const int name = 0;
		public const int len = 4;
		public const int buffer = 8;
	}

	public static class StringTable
	{
		public const int Size = 20;
		public const int name = 0;
		public const int columnCount = 4;
		public const int rowCount = 8;
		public const int values = 12;
		public const int cellIndex = 16;
	}

}