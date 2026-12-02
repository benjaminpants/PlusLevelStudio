using BepInEx;
using HarmonyLib;
using MoonSharp.Interpreter;
using MTM101BaldAPI;
using MTM101BaldAPI.AssetTools;
using MTM101BaldAPI.ObjectCreation;
using MTM101BaldAPI.Reflection;
using MTM101BaldAPI.Registers;
using MTM101BaldAPI.UI;
using PlusLevelStudio.Campaigns;
using PlusLevelStudio.Editor;
using PlusLevelStudio.Editor.GlobalSettingsMenus;
using PlusLevelStudio.Editor.GlobalSettingsMenus.Structures;
using PlusLevelStudio.Editor.ModeSettings;
using PlusLevelStudio.Editor.Pages;
using PlusLevelStudio.Editor.Tools;
using PlusLevelStudio.Editor.Tools.Customs;
using PlusLevelStudio.Ingame;
using PlusLevelStudio.Lua;
using PlusLevelStudio.UI;
using PlusStudioLevelFormat;
using PlusStudioLevelLoader;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PlusLevelStudio
{
    [BepInPlugin("mtm101.rulerp.baldiplus.levelstudio", "Plus Level Studio", "1.8.5.2")]
    [BepInDependency("mtm101.rulerp.bbplus.baldidevapi")]
    [BepInDependency("mtm101.rulerp.baldiplus.levelstudioloader")]
    public class LevelStudioPlugin : BaseUnityPlugin
    {
        public static LevelStudioPlugin Instance;
        public AssetManager assetMan = new AssetManager();
        // a rare sight, seeing two asset mans. Usually, I'd combine these into one asset manager.
        // however, I want the code for creating UI to be as simple as possible to write
        // and having to prepend some prefix like "UI/" would be really annoying
        public AssetManager uiAssetMan = new AssetManager();
        public List<string> editorTracks = new List<string>();
        public Dictionary<string, Texture2D> lightmaps = new Dictionary<string, Texture2D>();
        public const int editorInteractableLayer = 13; // CollidableEntities
        public const int editorInteractableLayerMask = 1 << editorInteractableLayer;

        private Version expectedLoaderVersion = new Version("1.12.3.1");

        public const int editorHandleLayer = 12; // ClickableEntities
        public const int editorHandleLayerMask = 1 << editorHandleLayer;

        public Dictionary<string, SoundObject> sounds = new Dictionary<string, SoundObject>();

        public ExtensibleDictionary<DoorDisplay> doorDisplays = new ExtensibleDictionary<DoorDisplay>();
        public ExtensibleDictionary<DoorIngameStatus> doorIngameStatus = new ExtensibleDictionary<DoorIngameStatus>();
        public ExtensibleDictionary<DoorDisplay> windowDisplays = new ExtensibleDictionary<DoorDisplay>();
        public ExtensibleDictionary<GameObject> exitDisplays = new ExtensibleDictionary<GameObject>();
        public ExtensibleDictionary<EditorBasicObject> basicObjectDisplays = new ExtensibleDictionary<EditorBasicObject>();
        public ExtensibleDictionary<GameObject> activityDisplays = new ExtensibleDictionary<GameObject>();
        public ExtensibleDictionary<Type> structureTypes = new ExtensibleDictionary<Type>();
        public ExtensibleDictionary<Type> markerTypes = new ExtensibleDictionary<Type>();
        public ExtensibleDictionary<GameObject> genericStructureDisplays = new ExtensibleDictionary<GameObject>();
        public ExtensibleDictionary<GameObject> genericMarkerDisplays = new ExtensibleDictionary<GameObject>();
        public ExtensibleDictionary<GameObject> npcDisplays = new ExtensibleDictionary<GameObject>();
        public ExtensibleDictionary<GameObject> tileBasedObjectDisplays = new ExtensibleDictionary<GameObject>();
        public ExtensibleDictionary<string> premadeRoomDoors = new ExtensibleDictionary<string>();

        public List<string> selectableTextures = new List<string>();
        public List<string> selectableSkyboxes = new List<string>();
        public List<string> selectableStickers = new List<string>();
        public List<string> selectableShopItems = new List<string>();
        public List<string> selectableGeneratorItems = new List<string>();
        public Dictionary<string, Sprite> eventSprites = new Dictionary<string, Sprite>();
        public ExtensibleDictionary<Sprite> skyboxSprites = new ExtensibleDictionary<Sprite>();
        public ExtensibleDictionary<Sprite> stickerSprites = new ExtensibleDictionary<Sprite>();
        public Dictionary<string, EditorRoomVisualManager> roomVisuals = new Dictionary<string, EditorRoomVisualManager>();
        public Dictionary<string, EditorGameMode> gameModeAliases = new Dictionary<string, EditorGameMode>();
        public ExtensibleDictionary<TextureContainer> defaultRoomTextures = new ExtensibleDictionary<TextureContainer>();
        public Dictionary<string, NPCPropertyPage> npcPropertyTypes = new Dictionary<string, NPCPropertyPage>();
        public GameObject pickupVisual;
        public GameObject posterVisual;
        public GameObject wallVisual;
        public GameObject oneWayWallVisual;
        public GameObject wallRemoveVisual;

        public ExtensibleDictionary<FieldTripObject> fieldTrips = new ExtensibleDictionary<FieldTripObject>();
        public List<string> selectableFieldTrips = new List<string>();

        public Dictionary<string, LifeModeData> lifeModes = new Dictionary<string, LifeModeData>();
        public List<string> selectableLifeModes = new List<string>();

        // listen to the fucking variable name modders and DO NOT ADD TO THIS! This system is PLACEHOLDER and if you add things then it wont work as its stored as an index and not as a name or anything that could be properly handled!
        internal List<Baldi> animCurvesBaldiPrefabsDoNotAddToThis = new List<Baldi>();

        public Dictionary<string, EditorMode> modes = new Dictionary<string, EditorMode>();

        public static string playableLevelPath => Path.Combine(basePath, "Playables");
        public static string basePath => Path.Combine(Application.persistentDataPath, "Level Studio");
        public static string levelFilePath => Path.Combine(basePath, "Editor Levels");
        public static string campaignFilePath => Path.Combine(basePath, "Editor Campaigns");
        public static string oldLevelFilePath => Path.Combine(Application.persistentDataPath, "Custom Levels");
        public static string levelExportPath => Path.Combine(basePath, "Exports");
        public static string luaPath => Path.Combine(basePath, "LuaScripts");

        public static string customContentPath => Path.Combine(basePath, "User Content");
        public static string customTexturePath => Path.Combine(customContentPath, "Textures");
        public static string customSkyboxPath => Path.Combine(customContentPath, "Skyboxes");
        public static string customBillboardPath => Path.Combine(customContentPath, "Billboards");
        public static string customPostersPath => Path.Combine(customContentPath, "Posters");
        public static string customThumbnailsPath => Path.Combine(customContentPath, "Thumbnails");

        private Dictionary<Texture2D, Sprite> smallIconsFromTextures = new Dictionary<Texture2D, Sprite>();

        public List<Action<EditorMode, EditorLevelData>> editorLevelPreLoadCallbacks = new List<Action<EditorMode, EditorLevelData>>();

        private Texture2D baldiSaysTexture;
        private Texture2D chalkTexture;
        private Texture2D bulletinTexture;
        // TODO: move to API?
        internal PosterObject GenerateBaldiSaysPoster(string name, string text)
        {
            PosterObject newPoster = ScriptableObject.CreateInstance<PosterObject>();
            newPoster.name = name;
            newPoster.baseTexture = baldiSaysTexture;
            newPoster.textData = new PosterTextData[]
            {
                new PosterTextData()
                {
                    alignment = TextAlignmentOptions.Center,
                    color = Color.black,
                    font = BaldiFonts.ComicSans18.FontAsset(),
                    fontSize = (int)BaldiFonts.ComicSans18.FontSize(),
                    position = new IntVector2(110,57),
                    size = new IntVector2(128,192),
                    style = FontStyles.Normal,
                    textKey = text
                }
            };
            return newPoster;
        }

        internal PosterObject GenerateChalkPoster(string name, string text)
        {
            PosterObject newPoster = ScriptableObject.CreateInstance<PosterObject>();
            newPoster.name = name;
            newPoster.baseTexture = chalkTexture;
            newPoster.textData = new PosterTextData[]
            {
                new PosterTextData()
                {
                    alignment = TextAlignmentOptions.Center,
                    color = Color.white,
                    font = BaldiFonts.SmoothComicSans24.FontAsset(),
                    fontSize = (int)BaldiFonts.SmoothComicSans24.FontSize(),
                    position = new IntVector2(24,88),
                    size = new IntVector2(208,128),
                    style = FontStyles.Normal,
                    textKey = text
                }
            };
            return newPoster;
        }

        internal PosterObject GenerateBulletInPoster(string name, string text, BaldiFonts font)
        {
            PosterObject newPoster = ScriptableObject.CreateInstance<PosterObject>();
            newPoster.name = name;
            newPoster.baseTexture = bulletinTexture;
            newPoster.textData = new PosterTextData[]
            {
                new PosterTextData()
                {
                    alignment = TextAlignmentOptions.Center,
                    color = Color.black,
                    font = font.FontAsset(),
                    fontSize = (int)font.FontSize(),
                    position = new IntVector2(68,58),
                    size = new IntVector2(120,144),
                    style = FontStyles.Normal,
                    textKey = text
                }
            };
            return newPoster;
        }

        public Sprite GenerateOrGetSmallPosterSprite(PosterObject obj, bool cache = true)
        {
            if (smallIconsFromTextures.ContainsKey(obj.baseTexture) && cache)
            {
                return smallIconsFromTextures[obj.baseTexture];
            }
            Texture2D smallTex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            smallTex.filterMode = FilterMode.Point;
            smallTex.name = obj.baseTexture.name + "_Tiny";
            Texture2D texToCopy = obj.baseTexture;
            if (!obj.baseTexture.isReadable)
            {
                texToCopy = obj.baseTexture.MakeReadableCopy(false);
            }
            Color[] colors = MaterialModifier.GetColorsForTileTexture(texToCopy, 32);
            smallTex.SetPixels(colors);
            smallTex.Apply();
            Sprite generatedSprite = AssetLoader.SpriteFromTexture2D(smallTex, 1f);
            if (cache)
            {
                smallIconsFromTextures.Add(obj.baseTexture, generatedSprite);
            }
            return generatedSprite;
        }

        void Awake()
        {
            Instance = this;
            Harmony harmony = new Harmony("mtm101.rulerp.baldiplus.levelstudio");
            LoadingEvents.RegisterOnAssetsLoaded(Info, LoadAssets(), LoadingEventOrder.Start);
            LoadingEvents.RegisterOnAssetsLoaded(Info, FindObjectsAndSetupEditor(), LoadingEventOrder.Pre);
            LoadingEvents.RegisterOnAssetsLoaded(Info, SetupModes(), LoadingEventOrder.Post);
            harmony.PatchAllConditionals();
            UserData.RegisterAssembly();
            if (Directory.Exists(oldLevelFilePath))
            {
                string[] levels = Directory.GetFiles(oldLevelFilePath, "*.ebpl");
                Directory.CreateDirectory(Path.Combine(oldLevelFilePath, "Editor Levels"));
                for (int i = 0; i < levels.Length; i++)
                {
                    File.Move(levels[i], Path.Combine(Path.Combine(oldLevelFilePath, "Editor Levels"), Path.GetFileName(levels[i])));
                }
                Directory.Move(oldLevelFilePath, basePath);
            }

            Directory.CreateDirectory(levelFilePath); // this will also create the base path
            Directory.CreateDirectory(levelExportPath);
            Directory.CreateDirectory(playableLevelPath);
            Directory.CreateDirectory(luaPath);
            Directory.CreateDirectory(customTexturePath); // this will also create the custom content path
            Directory.CreateDirectory(customPostersPath);
            Directory.CreateDirectory(customThumbnailsPath);
            Directory.CreateDirectory(campaignFilePath);
            Directory.CreateDirectory(customSkyboxPath);
            Directory.CreateDirectory(customBillboardPath);

            EditorController.maxUndos = Config.Bind("General",
                "Max Undos",
                15,
                "Determines the maximum amount of undos. 2 is the minimum, 0 or below will allow for infinite undos.\nNote that the higher this number is, the more memory the game will consume.").Value;
            if (EditorController.maxUndos <= 0)
            {
                EditorController.maxUndos = int.MaxValue;
            }
            EditorController.maxUndos = Mathf.Max(EditorController.maxUndos, 2);
        }

        void AddSolidColorLightmap(string name, Color color)
        {
            Texture2D tex = new Texture2D(256, 256, TextureFormat.RGBA32, false);
            Color[] colors = new Color[256 * 256];
            for (int i = 0; i < colors.Length; i++)
            {
                colors[i] = color;
            }
            tex.SetPixels(0, 0, 256, 256, colors);
            tex.Apply();
            lightmaps.Add(name, tex);
        }

        public StructureLocation ConstructStructureOfType(string type)
        {
            StructureLocation structure = (StructureLocation)LevelStudioPlugin.Instance.structureTypes[type].GetConstructor(new Type[0]).Invoke(new object[0]);
            structure.type = type;
            return structure;
        }

        public MarkerLocation ConstructMarkerOfType(string type)
        {
            MarkerLocation marker = (MarkerLocation)LevelStudioPlugin.Instance.markerTypes[type].GetConstructor(new Type[0]).Invoke(new object[0]);
            marker.type = type;
            return marker;
        }

        public NPCProperties ConstructNPCPropertiesOfType(string type, EditorController controller = null)
        {
            if (!LevelStudioPlugin.Instance.npcPropertyTypes.ContainsKey(type)) return null;
            NPCProperties properties = (NPCProperties)LevelStudioPlugin.Instance.npcPropertyTypes[type].npcPropertiesType.GetConstructor(new Type[0]).Invoke(new object[0]);
            if (controller != null)
            {
                gameModeAliases[controller.levelData.meta.gameMode].ApplyDefaultNPCProperties(type, properties);
            }
            return properties;
        }

        public IEnumerator LoadEditorScene(string modeToLoad, string pathToLoad = null, string loadedLevel = null)
        {
            while (Singleton<AdditiveSceneManager>.Instance.Busy)
            {
                yield return null;
            }
            Singleton<AdditiveSceneManager>.Instance.LoadScene("Game");
            while (Singleton<AdditiveSceneManager>.Instance.Busy)
            {
                yield return null;
            }
            GameObject.Destroy(GameObject.FindObjectOfType<GameInitializer>());
            Shader.SetGlobalTexture("_Skybox", Resources.FindObjectsOfTypeAll<Cubemap>().First(x => x.name == "Cubemap_DayStandard"));
            Shader.SetGlobalColor("_SkyboxColor", Color.white);
            Shader.SetGlobalColor("_FogColor", Color.white);
            Shader.SetGlobalFloat("_FogStartDistance", 5f);
            Shader.SetGlobalFloat("_FogMaxDistance", 100f);
            Shader.SetGlobalFloat("_FogStrength", 0f);

            EditorMode targetMode = modes[modeToLoad];

            EditorController editorController = Instantiate<EditorController>(targetMode.prefab);

            editorController.currentMode = targetMode;

            editorController.EditorModeAssigned();

            if (pathToLoad != null)
            {
                editorController.LoadEditorLevelFromFile(pathToLoad);
            }
            if (loadedLevel != null)
            {
                EditorController.lastPlayedLevel = loadedLevel;
                editorController.currentFileName = loadedLevel;
            }

        }

        public void GoToEditor(string mode)
        {
            StartCoroutine(LoadEditorScene(mode));
        }

        public static bool editorModesDefined = false;

        IEnumerator SetupModes()
        {
            yield return 3;
            yield return "Setting up editor gamemode definitions and managers...";

            string settingsPagePath = Path.Combine(AssetLoader.GetModPath(this), "Data", "UI", "ModeSettings");

            gameModeAliases.Add("standard", new MainGameMode()
            {
                prefab = assetMan.Get<BaseGameManager>("EditorMainGameManager"),
                hasSettingsPage = true,
                settingsPagePath = Path.Combine(settingsPagePath, "MainSettings.json"),
                settingsPageType = typeof(MainModeSettingsPageUIExchangeHandler),
                nameKey = "Ed_GameMode_Standard",
                descKey = "Ed_GameMode_Standard_Desc",
                supportsCampaigns = true
            });

            EditorGrappleChallengeManager editorGrappleChallenge = GameObject.Instantiate<GrappleChallengeManager>(Resources.FindObjectsOfTypeAll<GrappleChallengeManager>().First(x => x.GetInstanceID() >= 0), MTM101BaldiDevAPI.prefabTransform).gameObject.SwapComponent<GrappleChallengeManager, EditorGrappleChallengeManager>();
            editorGrappleChallenge.name = "EditorGrappleChallengeManager";

            EditorStealthyChallengeManager editorStealthyChallenge = GameObject.Instantiate<StealthyChallengeManager>(Resources.FindObjectsOfTypeAll<StealthyChallengeManager>().First(x => x.GetInstanceID() >= 0), MTM101BaldiDevAPI.prefabTransform).gameObject.SwapComponent<StealthyChallengeManager, EditorStealthyChallengeManager>();
            editorStealthyChallenge.name = "EditorStealthyChallengeManager";

            EditorSpeedyChallengeManager editorSpeedyChallenge = GameObject.Instantiate<SpeedyChallengeManager>(Resources.FindObjectsOfTypeAll<SpeedyChallengeManager>().First(x => x.GetInstanceID() >= 0), MTM101BaldiDevAPI.prefabTransform).gameObject.SwapComponent<SpeedyChallengeManager, EditorSpeedyChallengeManager>();
            editorSpeedyChallenge.name = "EditorSpeedyChallengeManager";

            gameModeAliases.Add("grapple", new EditorGameMode()
            {
                prefab = editorGrappleChallenge,
                nameKey = "Ed_GameMode_Grapple",
                descKey = "Ed_GameMode_Grapple_Desc",
                supportsCampaigns = true
            });


            gameModeAliases.Add("stealthy", new StealthyGameMode()
            {
                prefab = editorStealthyChallenge,
                nameKey = "Ed_GameMode_Stealthy",
                descKey = "Ed_GameMode_Stealthy_Desc",
                hasSettingsPage = true,
                settingsPagePath = Path.Combine(settingsPagePath, "StealthySettings.json"),
                settingsPageType = typeof(StealthyChallengeSettingsPageUIExchangeHandler),
                supportsCampaigns = true
            });

            gameModeAliases.Add("speedy", new SpeedyChallengeGameMode()
            {
                prefab = editorSpeedyChallenge,
                nameKey = "Ed_GameMode_Speedy",
                descKey = "Ed_GameMode_Speedy_Desc",
                supportsCampaigns = true
            });

            gameModeAliases.Add("endless", new EditorEndlessGameMode()
            {
                prefab = assetMan.Get<BaseGameManager>("EditorEndlessGameManager"),
                nameKey = "Ed_GameMode_Endless",
                descKey = "Ed_GameMode_Endless_Desc",
                hasSettingsPage = true,
                settingsPageType = typeof(EndlessSettingsPageUIExchangeHandler),
                settingsPagePath = Path.Combine(settingsPagePath, "EndlessSettings.json"),
            });

            yield return "Setting up CustomChallengeManager...";
            CustomChallengeManager luaManager = new BaseGameManagerBuilder<CustomChallengeManager>()
                .SetLevelNumber(0)
                .SetNPCSpawnMode(GameManagerNPCAutomaticSpawn.Never)
                .SetObjectName("CustomChallengeManager")
                .Build();

            gameModeAliases.Add("custom", new CustomChallengeGameMode()
            {
                prefab = luaManager,
                nameKey = "Ed_GameMode_Custom",
                descKey = "Ed_GameMode_Custom_Desc",
                hasSettingsPage = true,
                settingsPagePath = Path.Combine(settingsPagePath, "CustomChallengeSettings.json"),
                settingsPageType = typeof(CustomChallengeSettingsPageUIExchangeHandler),
            });


            yield return "Setting up editor modes...";
            // setup modes

            GlobalStructurePage factoryBoxStructurePage = new GlobalStructurePage()
            {
                nameKey = "Ed_GlobalStructure_FactoryBox_Title",
                descKey = "Ed_GlobalStructure_FactoryBox_Desc",
                structureToSpawn = "factorybox"
            };

            GlobalStructurePage randomLockersStructurePage = new GlobalStructurePage()
            {
                nameKey = "Ed_RandomStructure_Lockers_Title",
                descKey = "Ed_RandomStructure_Lockers_Desc",
                structureToSpawn = "lockers",
                settingsPageType = typeof(RandomLockersUIHandler),
                settingsPagePath = Path.Combine(AssetLoader.GetModPath(this), "Data", "UI", "GlobalStructures", "Lockers.json")
            };

            GlobalStructurePage studentSpawnerStructurePage = new GlobalStructurePage()
            {
                nameKey = "Ed_RandomStructure_StudentSpawner_Title",
                descKey = "Ed_RandomStructure_StudentSpawner_Desc",
                structureToSpawn = "studentspawner",
                settingsPageType = typeof(StudentSpawnerUIHandler),
                settingsPagePath = Path.Combine(AssetLoader.GetModPath(this), "Data", "UI", "GlobalStructures", "StudentSpawner.json")
            };

            string editorModePath = Path.Combine(AssetLoader.GetModPath(this), "Data", "UI", "GlobalPages");

            // full mode
            EditorMode fullMode = new EditorMode()
            {
                id = "full",
                availableTools = new Dictionary<string, BaseToolboxPage>(),
                categoryOrder = new string[] {
                    "rooms",
                    "doors",
                    "npcs",
                    "items",
                    "activities",
                    "objects",
                    "structures",
                    "lights",
                    "posters",
                    "tools"
                },
                defaultTools = new string[] { "room_hall", "room_class", "room_faculty", "room_office", "light_fluorescent", "door_swinging", "door_standard", "merge", "delete" },
                prefab = assetMan.Get<EditorController>("MainEditorController"),
                vanillaComplaint = false,
                pages = new List<EditorGlobalPage>()
                {
                    new EditorGlobalPage()
                    {
                        filePath = Path.Combine(editorModePath, "MetaSettings.json"),
                        managerType = typeof(MetaSettingsExchangeHandler),
                        pageName = "MetaSettings",
                        pageKey = "Ed_GlobalPage_MetaSettings"
                    },
                    new EditorGlobalPage()
                    {
                        filePath = Path.Combine(editorModePath, "LevelSettings.json"),
                        managerType = typeof(LevelSettingsExchangeHandler),
                        pageName = "LevelSettings",
                        pageKey = "Ed_GlobalPage_LevelSettings"
                    },
                    new EditorGlobalPage()
                    {
                        filePath = Path.Combine(editorModePath, "VisualAndLights.json"),
                        managerType = typeof(VisualsAndLightsUIExchangeHandler),
                        pageName = "VisualAndLightSettings",
                        pageKey = "Ed_GlobalPage_VisualSettings"
                    },
                    new EditorGlobalPage()
                    {
                        filePath = Path.Combine(editorModePath, "GlobalStructures.json"),
                        managerType = typeof(GlobalStructuresExchangeHandler),
                        pageName = "GlobalStructures",
                        pageKey = "Ed_GlobalPage_GlobalStructures"
                    },
                    new EditorGlobalPage()
                    {
                        filePath = Path.Combine(editorModePath, "RandomStructures.json"),
                        managerType = typeof(GlobalRandomStructuresExchangeHandler),
                        pageName = "RandomStructures",
                        pageKey = "Ed_GlobalPage_RandomStructures"
                    },
                    new EditorGlobalPage()
                    {
                        filePath = Path.Combine(editorModePath, "StickerList.json"),
                        managerType = typeof(StickerListExchangeHandler),
                        pageName = "StickerConfig",
                        pageKey = "Ed_GlobalPage_StickerConfiguration"
                    },
                    new EditorGlobalPage()
                    {
                        filePath = Path.Combine(editorModePath, "StoreList.json"),
                        managerType = typeof(StoreItemListExchangeHandler),
                        pageName = "StoreConfig",
                        pageKey = "Ed_GlobalPage_StoreConfiguration"
                    },
                    new EditorGlobalPage()
                    {
                        filePath = Path.Combine(editorModePath, "ModeSettings.json"),
                        managerType = typeof(ModeSettingsUIExchangeHandler),
                        pageName = "ModeSettings",
                        pageKey = "Ed_GlobalPage_ModeSettings"
                    },
                },
                globalStructures = new List<GlobalStructurePage>()
                {
                    factoryBoxStructurePage
                },
                globalRandomStructures = new List<GlobalStructurePage>()
                {
                    randomLockersStructurePage,
                    studentSpawnerStructurePage,
                    new GlobalStructurePage()
                    {
                        nameKey = "Ed_RandomStructure_LockdownEventDoors_Title",
                        descKey = "Ed_RandomStructure_LockdownEventDoors_Desc",
                        structureToSpawn = "random_lockdown_event_doors"
                    }
                },
                availableGameModes = new List<string>()
                {
                    "standard",
                    "endless",
                    "speedy",
                    "stealthy",
                    "grapple",
                    "custom"
                }
            };

            EditorInterfaceModes.AddVanillaRooms(fullMode, true);
            EditorInterfaceModes.AddVanillaPremadeRooms(fullMode, true);
            EditorInterfaceModes.AddVanillaDoors(fullMode);
            EditorInterfaceModes.AddVanillaNPCs(fullMode);
            EditorInterfaceModes.AddToolToCategory(fullMode, "items", new WeightlessItemSpawnTool(), true);
            EditorInterfaceModes.AddVanillaItems(fullMode);
            EditorInterfaceModes.AddVanillaActivities(fullMode, true);
            EditorInterfaceModes.AddVanillaObjects(fullMode, true);
            EditorInterfaceModes.AddVanillaStructures(fullMode, true);
            EditorInterfaceModes.AddVanillaLights(fullMode);
            EditorInterfaceModes.AddVanillaPosters(fullMode);
            CustomPosterSubpage posterSubpage = new CustomPosterSubpage();
            posterSubpage.AddRange(new EditorTool[]
            {
                new CustomPosterTool(),
                new BaldiSaysPosterTool(),
                new ChalkboardPosterTool(),
                new BulletinBoardPosterTool(),
                new BulletinBoardSmallPosterTool()
            });
            fullMode.availableTools["posters"].AddSubpage(posterSubpage);
            /*EditorInterfaceModes.AddToolsToCategory(fullMode, "posters", new EditorTool[]
            {
                new CustomPosterTool(),
                new BaldiSaysPosterTool(),
                new ChalkboardPosterTool(),
                new BulletinBoardPosterTool(),
                new BulletinBoardSmallPosterTool()
            });*/
            EditorInterfaceModes.AddVanillaToolTools(fullMode, true);
            EditorInterfaceModes.AddVanillaEvents(fullMode, true);

            modes.Add("full", fullMode);

            CompliantEditorController compliantEditorController = GameObject.Instantiate<EditorController>(assetMan.Get<EditorController>("MainEditorController"), MTM101BaldiDevAPI.prefabTransform).gameObject.SwapComponent<EditorController, CompliantEditorController>();
            compliantEditorController.name = "CompliantEditorController";

            EditorMode complaintMode = new EditorMode()
            {
                id = "compliant",
                availableTools = new Dictionary<string, BaseToolboxPage>(),
                categoryOrder = new string[] {
                    "rooms",
                    "doors",
                    "npcs",
                    "items",
                    "activities",
                    "objects",
                    "structures",
                    "lights",
                    "posters",
                    "tools"
                },
                pages = new List<EditorGlobalPage>()
                {
                    new EditorGlobalPage()
                    {
                        filePath = Path.Combine(editorModePath, "LevelSettings.json"),
                        managerType = typeof(LevelSettingsExchangeHandler),
                        pageName = "LevelSettings",
                        pageKey = "Ed_GlobalPage_LevelSettings"
                    },
                    new EditorGlobalPage()
                    {
                        filePath = Path.Combine(editorModePath, "VisualAndLights.json"),
                        managerType = typeof(VisualsAndLightsUIExchangeHandler),
                        pageName = "VisualAndLightSettings",
                        pageKey = "Ed_GlobalPage_VisualSettings"
                    },
                    new EditorGlobalPage()
                    {
                        filePath = Path.Combine(editorModePath, "GlobalStructures.json"),
                        managerType = typeof(GlobalStructuresExchangeHandler),
                        pageName = "GlobalStructures",
                        pageKey = "Ed_GlobalPage_GlobalStructures"
                    },
                    new EditorGlobalPage()
                    {
                        filePath = Path.Combine(editorModePath, "RandomStructures.json"),
                        managerType = typeof(GlobalRandomStructuresExchangeHandler),
                        pageName = "RandomStructures",
                        pageKey = "Ed_GlobalPage_RandomStructures"
                    },
                    new EditorGlobalPage()
                    {
                        filePath = Path.Combine(editorModePath, "StickerList.json"),
                        managerType = typeof(StickerListExchangeHandler),
                        pageName = "StickerConfig",
                        pageKey = "Ed_GlobalPage_StickerConfiguration"
                    },
                    new EditorGlobalPage()
                    {
                        filePath = Path.Combine(editorModePath, "StoreList.json"),
                        managerType = typeof(StoreItemListExchangeHandler),
                        pageName = "StoreConfig",
                        pageKey = "Ed_GlobalPage_StoreConfiguration"
                    },
                },
                globalStructures = new List<GlobalStructurePage>()
                {

                },
                globalRandomStructures = new List<GlobalStructurePage>()
                {
                    randomLockersStructurePage,
                    studentSpawnerStructurePage
                },
                defaultTools = new string[] { "room_hall", "room_class", "room_faculty", "room_office", "light_fluorescent", "door_swinging", "door_standard", "merge", "delete" },
                vanillaComplaint = true,
                prefab = compliantEditorController,
                availableGameModes = new List<string>()
                {
                    "standard",
                }
            };

            EditorInterfaceModes.AddVanillaRooms(complaintMode, false);
            EditorInterfaceModes.AddVanillaPremadeRooms(complaintMode, false);
            EditorInterfaceModes.AddVanillaDoors(complaintMode);
            EditorInterfaceModes.AddVanillaNPCs(complaintMode);
            EditorInterfaceModes.AddToolToCategory(complaintMode, "items", new WeightlessItemSpawnTool(), true);
            EditorInterfaceModes.AddVanillaItems(complaintMode);
            EditorInterfaceModes.AddVanillaActivities(complaintMode, false);
            EditorInterfaceModes.AddVanillaObjects(complaintMode, false);
            EditorInterfaceModes.AddVanillaStructures(complaintMode, false);
            EditorInterfaceModes.AddVanillaLights(complaintMode);
            EditorInterfaceModes.AddVanillaPosters(complaintMode);
            EditorInterfaceModes.AddVanillaToolTools(complaintMode, false);
            EditorInterfaceModes.AddVanillaEvents(complaintMode, false);
            EditorInterfaceModes.InsertToolsInCategory(complaintMode, "npcs", "npc_baldi", new EditorTool[]
            {
                new NPCExtraTool("baldi_main1", "baldi"),
                new NPCExtraTool("baldi_main2", "baldi"),
                new NPCExtraTool("baldi_main3", "baldi"),
                new NPCExtraTool("baldi_main4", "baldi"),
                new NPCExtraTool("baldi_main5", "baldi"),
                new NPCExtraTool("baldi_fast", "baldi"),
                new NPCExtraTool("baldi_tutor", "baldi")
            });
            //complaintMode.availableRandomEvents.Remove("testprocedure");

            modes.Add("compliant", complaintMode);

            RoomEditorController rce = GameObject.Instantiate<EditorController>(assetMan.Get<EditorController>("MainEditorController"), MTM101BaldiDevAPI.prefabTransform).gameObject.SwapComponent<EditorController, RoomEditorController>();
            rce.name = "RoomEditorController";

            EditorMode roomsMode = new EditorMode()
            {
                id = "rooms",
                availableTools = new Dictionary<string, BaseToolboxPage>(),
                categoryOrder = new string[] {
                    "rooms",
                    "lights",
                    "activities",
                    "objects",
                    "posters",
                    "items",
                    "tools"
                },
                defaultTools = new string[] { "room_class", "room_faculty", "room_office", "technical_potentialdoor", "technical_lightspot", "marker_eventunsafe", "itemspawn_100", "merge", "delete" },
                vanillaComplaint = true,
                allowOutOfRoomObjects = false,
                caresAboutSpawn = false,
                prefab = rce,
                pages = new List<EditorGlobalPage>()
                {
                    new EditorGlobalPage()
                    {
                        filePath = Path.Combine(editorModePath, "VisualAndLights.json"),
                        managerType = typeof(VisualsAndLightsUIExchangeHandler),
                        pageName = "VisualAndLightSettings",
                        pageKey = "Ed_GlobalPage_LightPreview"
                    },
                },
                availableGameModes = new List<string>()
                {
                    "standard",
                }
            };

            EditorInterfaceModes.AddVanillaRooms(roomsMode, false);
            roomsMode.availableTools["rooms"].RemoveById("room_hall");
            roomsMode.availableTools["rooms"].RemoveById("room_hall_secondary");
            roomsMode.availableTools["rooms"].AddToStart(new RoomTool("hall"));
            roomsMode.availableTools["rooms"].InsertRangeAfterId("room_class", new EditorTool[]
            {
                new RoomTool("class_mathmachine", uiAssetMan.Get<Sprite>("Tools/room_class")),
                new RoomTool("class_matchactivity", uiAssetMan.Get<Sprite>("Tools/room_class")),
                new RoomTool("class_balloonbuster", uiAssetMan.Get<Sprite>("Tools/room_class"))
            });
            int oldMysteryIndex = ((BaseToolboxPage)roomsMode.availableTools["rooms"]).tools.FindIndex(x => x.id == "room_mystery");
            ((BaseToolboxPage)roomsMode.availableTools["rooms"]).tools.RemoveAt(oldMysteryIndex);
            ((BaseToolboxPage)roomsMode.availableTools["rooms"]).tools.Insert(oldMysteryIndex, new RoomTool("mystery"));
            EditorInterfaceModes.AddVanillaObjects(roomsMode, false);
            EditorInterfaceModes.AddVanillaActivities(roomsMode, false);
            EditorInterfaceModes.AddToolsToCategory(roomsMode, "items", new EditorTool[]
            {
                new ItemSpawnTool(100),
                new ItemSpawnTool(50),
                new ItemSpawnTool(25)
            }, true);
            EditorInterfaceModes.AddVanillaItems(roomsMode);
            EditorInterfaceModes.AddVanillaPosters(roomsMode);
            EditorInterfaceModes.AddToolToCategory(roomsMode, "lights", new PointTechnicalMarkerTool("lightspot"), true);
            EditorInterfaceModes.AddVanillaLights(roomsMode);

            EditorInterfaceModes.AddToolsToCategory(roomsMode, "tools", new EditorTool[]
            {
                new PointTechnicalMarkerTool("potentialdoor"),
                new PointTechnicalMarkerTool("forceddoor"),
            }, true);
            EditorInterfaceModes.AddVanillaToolTools(roomsMode, false);

            modes.Add("rooms", roomsMode);

            // tutorial mode
            TutorialEditorController tutorialEditorController = GameObject.Instantiate<EditorController>(assetMan.Get<EditorController>("MainEditorController"), MTM101BaldiDevAPI.prefabTransform).gameObject.SwapComponent<EditorController, TutorialEditorController>();
            tutorialEditorController.name = "TutorialEditorController";
            tutorialEditorController.uiObjects = new GameObject[4];

            EditorMode tutorialMode = fullMode.MakeCopy();
            tutorialMode.id = "tutorial";
            tutorialMode.prefab = tutorialEditorController;
            tutorialMode.defaultTools = new string[] { "", "", "", "", "", "", "", "", "" };
            modes.Add("tutorial", tutorialMode);


            for (int i = 0; i < EditorInterfaceModes.toCallAfterEditorMode.Count; i++)
            {
                foreach (EditorMode mode in modes.Values)
                {
                    EditorInterfaceModes.toCallAfterEditorMode[i](mode, mode.vanillaComplaint);
                }
            }

            editorModesDefined = true;
        }

        IEnumerator FindObjectsAndSetupEditor()
        {
            List<Direction> directions = Directions.All();
            yield return 15;
            yield return "Grabbing necessary resources...";
            assetMan.Add<Mesh>("Quad", Resources.FindObjectsOfTypeAll<Mesh>().First(x => x.GetInstanceID() >= 0 && x.name == "Quad"));
            Material[] materials = Resources.FindObjectsOfTypeAll<Material>().Where(x => x.GetInstanceID() >= 0).ToArray();
            assetMan.Add<Material>("tileAlpha", materials.First(x => x.name == "TileBase_Alpha"));
            assetMan.Add<Material>("spriteBillboard", materials.First(x => x.name == "SpriteStandard_Billboard"));
            assetMan.Add<Material>("doorMask", materials.First(x => x.name == "DoorMask"));
            assetMan.Add<Material>("swingingDoorMask", materials.First(x => x.name == "SwingDoorMask"));
            assetMan.Add<Material>("SwingingDoorMat", materials.First(x => x.name == "SwingDoorTexture_Closed"));
            assetMan.Add<Material>("CoinDoorMat", materials.First(x => x.name == "CoinDoor"));
            assetMan.Add<Material>("AutoDoorMask", materials.First(x => x.name == "AutoDoorMask"));
            assetMan.Add<Material>("AutoDoorMat", materials.First(x => x.name == "AutoDoor_Closed"));
            assetMan.Add<Material>("FlapDoorMask", materials.First(x => x.name == "FlapDoorMask"));
            assetMan.Add<Material>("FlapDoorMat", materials.First(x => x.name == "FlapDoorTexture_Closed"));

            assetMan.Add<Material>("OneWayRight", materials.First(x => x.name == "SwingDoorRightWay_Closed"));
            assetMan.Add<Material>("OneWayWrong", materials.First(x => x.name == "SwingDoorTextureOneWay_Closed"));
            Texture2D[] allTextures = Resources.FindObjectsOfTypeAll<Texture2D>().Where(x => x.GetInstanceID() >= 0).ToArray();
            Sprite[] allVanillaSprites = Resources.FindObjectsOfTypeAll<Sprite>().Where(x => x.GetInstanceID() >= 0).ToArray();
            baldiSaysTexture = allTextures.First(x => x.name == "BaldiSpeaksPoster");
            chalkTexture = allTextures.First(x => x.name == "chk_blank");
            bulletinTexture = allTextures.First(x => x.name == "BulletinBoard_Blank");

            Resources.FindObjectsOfTypeAll<SoundObject>().Where(x => x.GetInstanceID() >= 0).Do(x => sounds.Add(x.name, x));
            sounds.Add("GrappleLoop", ObjectCreators.CreateSoundObject(Resources.FindObjectsOfTypeAll<AudioClip>().First(x => x.name == "GrappleLoop" && x.GetInstanceID() >= 0), "GrappleLoop", SoundType.Effect, Color.white));

            // get baldis
            animCurvesBaldiPrefabsDoNotAddToThis.Add((Baldi)NPCMetaStorage.Instance.Get(Character.Baldi).prefabs["Baldi"]);
            animCurvesBaldiPrefabsDoNotAddToThis.Add((Baldi)NPCMetaStorage.Instance.Get(Character.Baldi).prefabs["FastBaldi"]);
            animCurvesBaldiPrefabsDoNotAddToThis.Add((Baldi)NPCMetaStorage.Instance.Get(Character.Baldi).prefabs["Baldi_Main1"]);
            animCurvesBaldiPrefabsDoNotAddToThis.Add((Baldi)NPCMetaStorage.Instance.Get(Character.Baldi).prefabs["Baldi_Main2"]);
            animCurvesBaldiPrefabsDoNotAddToThis.Add((Baldi)NPCMetaStorage.Instance.Get(Character.Baldi).prefabs["Baldi_Main3"]);
            animCurvesBaldiPrefabsDoNotAddToThis.Add((Baldi)NPCMetaStorage.Instance.Get(Character.Baldi).prefabs["Baldi_Main4"]);
            animCurvesBaldiPrefabsDoNotAddToThis.Add((Baldi)NPCMetaStorage.Instance.Get(Character.Baldi).prefabs["Baldi_Main5"]);

            string[] cableNames = Enum.GetNames(typeof(CableColor));
            for (int i = 0; i < cableNames.Length; i++)
            {
                PowerLeverLocation.cableTex.Add((CableColor)Enum.Parse(typeof(CableColor), cableNames[i]), AssetLoader.TextureFromMod(this, "Editor", "CableTextures", cableNames[i] + ".png"));
            }

            yield return "Setting up default textures...";
            defaultRoomTextures.Add("hall", new TextureContainer("HallFloor", "Wall", "Ceiling"));
            defaultRoomTextures.Add("class", new TextureContainer("BlueCarpet", "WallWithMolding", "Ceiling"));
            defaultRoomTextures.Add("faculty", new TextureContainer("BlueCarpet", "SaloonWall", "Ceiling"));
            defaultRoomTextures.Add("office", new TextureContainer("BlueCarpet", "WallWithMolding", "Ceiling"));
            defaultRoomTextures.Add("closet", new TextureContainer("TileFloor", "Wall", "Ceiling"));
            defaultRoomTextures.Add("reflex", new TextureContainer("HallFloor", "WallWithMolding", "ElevatorCeiling"));
            defaultRoomTextures.Add("library", new TextureContainer("BlueCarpet", "WallWithMolding", "Ceiling"));
            defaultRoomTextures.Add("cafeteria", new TextureContainer("HallFloor", "Wall", "None"));
            defaultRoomTextures.Add("outside", new TextureContainer("Grass", "Fence", "None"));
            defaultRoomTextures.Add("shop", new TextureContainer("HallFloor", "JohnnyWall", "Ceiling"));
            defaultRoomTextures.Add("lightbulbtesting", new TextureContainer("MaintenanceFloor", "RedBrickWall", "ElevatorCeiling"));
            defaultRoomTextures.Add("mystery", new TextureContainer("Black", "Black", "Black"));
            defaultRoomTextures.Add("wormhole_room", new TextureContainer("Vent", "Vent", "Vent"));
            defaultRoomTextures.Add("teleportroom_1", new TextureContainer("LabFloor", "LabWall", "LabCeiling"));
            defaultRoomTextures.Add("teleportroom_2", new TextureContainer("LabFloor", "LabWall", "LabCeiling"));
            defaultRoomTextures.Add("teleportroom_3", new TextureContainer("LabFloor", "LabWall", "LabCeiling"));
            defaultRoomTextures.Add("teleportroom_4", new TextureContainer("LabFloor", "LabWall", "LabCeiling"));
            defaultRoomTextures.Add("saferoom", new TextureContainer("HallFloor", "ElevatorBack", "ElevatorCeiling"));
            defaultRoomTextures.Add("crane", new TextureContainer("DiamondPlateFloor", "Wall", "None"));
            defaultRoomTextures.Add("eventspawner", new TextureContainer("Black", "Black", "Black"));

            defaultRoomTextures.Add("class_mathmachine", new TextureContainer("BlueCarpet", "WallWithMolding", "Ceiling"));
            defaultRoomTextures.Add("class_matchactivity", new TextureContainer("BlueCarpet", "WallWithMolding", "Ceiling"));
            defaultRoomTextures.Add("class_balloonbuster", new TextureContainer("BlueCarpet", "WallWithMolding", "Ceiling"));


            yield return "Finding GameCamera...";
            assetMan.Add<GameCamera>("gameCam", Resources.FindObjectsOfTypeAll<GameCamera>().First());
            yield return "Setting up materials...";
            Material gridMat = new Material(assetMan.Get<Material>("tileAlpha"));
            gridMat.name = "EditorGridMaterial";
            gridMat.SetMainTexture(AssetLoader.TextureFromMod(this, "Editor", "FloorGrid.png"));
            gridMat.SetTexture("_LightMap", lightmaps["white"]);

            Material gridOverlayMat = new Material(assetMan.Get<Material>("tileAlpha"));
            gridOverlayMat.name = "EditorGridOverlayMaterial";
            gridOverlayMat.SetMainTexture(AssetLoader.TextureFromMod(this, "Editor", "TransparentMarker.png"));
            gridOverlayMat.SetTexture("_LightMap", lightmaps["red"]);

            Material selectMat = new Material(gridMat);
            selectMat.SetMainTexture(AssetLoader.TextureFromMod(this, "Editor", "FloorSelect.png"));
            selectMat.name = "EditorSelectMaterial";

            Material selectSmallMat = new Material(gridMat);
            selectSmallMat.SetMainTexture(AssetLoader.TextureFromMod(this, "Editor", "FloorSelect_3x3.png"));
            selectSmallMat.name = "EditorSelectSmallMaterial";

            Material arrowMat = new Material(gridMat);
            arrowMat.SetMainTexture(AssetLoader.TextureFromMod(this, "Editor", "FloorArrow.png"));
            arrowMat.name = "EditorArrowMaterial";

            Material handleArrowMat = new Material(gridMat);
            handleArrowMat.SetMainTexture(AssetLoader.TextureFromMod(this, "Editor", "3DArrow.png"));
            handleArrowMat.name = "Editor3DArrowMaterial";

            Material selectorLatticeMat = new Material(gridMat);
            selectorLatticeMat.SetMainTexture(AssetLoader.TextureFromMod(this, "Editor", "SelectorLattice.png"));
            selectorLatticeMat.name = "EditorSelectorLatticeMaterial";

            Material silentDoorMat = new Material(assetMan.Get<Material>("SwingingDoorMat"));
            silentDoorMat.SetMainTexture(AssetLoader.TextureFromMod(this, "Editor", "SwingDoorSilent.png"));
            silentDoorMat.name = "SilentSwingDoorDisplayMat";
            silentDoorMat.MarkAsNeverUnload();

            Material curtainRightMat = new Material(assetMan.Get<Material>("SwingingDoorMat"));
            curtainRightMat.SetMainTexture(AssetLoader.TextureFromMod(this, "Editor", "Curtain_ClosedRight.png"));
            curtainRightMat.name = "Curtain_ClosedRight";
            curtainRightMat.MarkAsNeverUnload();

            Material curtainWrongMat = new Material(assetMan.Get<Material>("SwingingDoorMat"));
            curtainWrongMat.SetMainTexture(AssetLoader.TextureFromMod(this, "Editor", "Curtain_ClosedWrong.png"));
            curtainWrongMat.name = "Curtain_ClosedWrong";
            curtainWrongMat.MarkAsNeverUnload();

            Material gridArrowMat = new Material(gridMat);
            gridArrowMat.SetMainTexture(AssetLoader.TextureFromMod(this, "Editor", "GridArrow.png"));
            gridArrowMat.name = "GridArrowMaterial";

            Material wallAddMat = new Material(gridMat);
            wallAddMat.SetMainTexture(AssetLoader.TextureFromMod(this, "Editor", "WallAdd.png"));
            wallAddMat.name = "WallAddMaterial";

            Material wallRemoveMat = new Material(wallAddMat);
            wallRemoveMat.SetMainTexture(AssetLoader.TextureFromMod(this, "Editor", "WallRemove.png"));
            wallRemoveMat.name = "WallRemoveMaterial";

            Material spawnpointMat = new Material(assetMan.Get<Material>("tileAlpha"));
            spawnpointMat.name = "SpawnpointMat";
            spawnpointMat.SetMainTexture(AssetLoader.TextureFromMod(this, "Editor", "SpawnpointSprite.png"));
            spawnpointMat.SetTexture("_LightMap", lightmaps["white"]);

            Material forcedDoorMat = new Material(assetMan.Get<Material>("tileAlpha"));
            forcedDoorMat.name = "ForcedDoorMat";
            forcedDoorMat.SetMainTexture(AssetLoader.TextureFromMod(this, "Editor", "ForcedDoor.png"));
            forcedDoorMat.SetTexture("_LightMap", lightmaps["white"]);

            Material potentialDoorMat = new Material(assetMan.Get<Material>("tileAlpha"));
            potentialDoorMat.name = "PotentialDoorMat";
            potentialDoorMat.SetMainTexture(AssetLoader.TextureFromMod(this, "Editor", "PotentialDoor.png"));
            potentialDoorMat.SetTexture("_LightMap", lightmaps["white"]);

            Material forcedEntityUnsafeMat = new Material(assetMan.Get<Material>("tileAlpha"));
            forcedEntityUnsafeMat.name = "ForcedEntityUnsafeMat";
            forcedEntityUnsafeMat.SetMainTexture(AssetLoader.TextureFromMod(this, "Editor", "ForcedEntityUnsafeCell.png"));
            forcedEntityUnsafeMat.SetTexture("_LightMap", lightmaps["white"]);

            Material forcedEventUnsafeMat = new Material(assetMan.Get<Material>("tileAlpha"));
            forcedEventUnsafeMat.name = "ForcedEventUnsafeMat";
            forcedEventUnsafeMat.SetMainTexture(AssetLoader.TextureFromMod(this, "Editor", "ForcedEventUnsafeCell.png"));
            forcedEventUnsafeMat.SetTexture("_LightMap", lightmaps["white"]);

            Material hiddenCellMat = new Material(assetMan.Get<Material>("tileAlpha"));
            hiddenCellMat.name = "HiddenCellMat";
            hiddenCellMat.SetMainTexture(AssetLoader.TextureFromMod(this, "Editor", "HiddenCell.png"));
            hiddenCellMat.SetTexture("_LightMap", lightmaps["white"]);

            Material excludedCellMat = new Material(assetMan.Get<Material>("tileAlpha"));
            excludedCellMat.name = "ExcludedCellMat";
            excludedCellMat.SetMainTexture(AssetLoader.TextureFromMod(this, "Editor", "ExcludeFromRoomGroup.png"));
            excludedCellMat.SetTexture("_LightMap", lightmaps["white"]);

            Material floorRadMat = new Material(assetMan.Get<Material>("tileAlpha"));
            floorRadMat.name = "FloorRadiusMap";
            floorRadMat.SetMainTexture(AssetLoader.TextureFromMod(this, "Editor", "FloorRadius.png"));
            floorRadMat.SetTexture("_LightMap", lightmaps["white"]);

            yield return "Setting up GridManager...";
            GameObject gridManagerObject = new GameObject("GridManager");
            gridManagerObject.ConvertToPrefab(true);
            GridManager gridManager = gridManagerObject.AddComponent<GridManager>();

            gridManager.gridCellTemplate = CreateQuad("GridCell", gridMat, Vector3.zero, new Vector3(90f, 0f, 0f));
            gridManager.gridCellTemplate.ConvertToPrefab(true);
            GameObject gridOverlay = CreateQuad("GridOverlay", gridOverlayMat, Vector3.zero, new Vector3(90f, 0f, 0f));
            gridOverlay.transform.SetParent(gridManager.gridCellTemplate.transform);
            gridOverlay.transform.position += Vector3.up * 0.012f;
            gridOverlay.gameObject.SetActive(false);

            for (int i = 0; i < directions.Count; i++)
            {
                GameObject dirQuad = CreateQuad("GridSelect_" + directions[i].ToString(), gridArrowMat, directions[i].ToVector3() * 10f, new Vector3(90f, directions[i].ToDegrees(), 0f));
                dirQuad.transform.localScale *= 2f;
                dirQuad.transform.SetParent(gridManager.transform, true);
                dirQuad.layer = editorInteractableLayer;
                dirQuad.AddComponent<MeshCollider>();
                GridArrow arrow = dirQuad.AddComponent<GridArrow>();
                arrow.direction = directions[i];
                arrow.grid = gridManager;
                gridManager.arrowObjects[i] = dirQuad;
            }

            yield return "Setting up selector...";
            GameObject selectorObject = new GameObject("Selector");
            selectorObject.ConvertToPrefab(true);
            GameObject tileQuad = CreateQuad("TileSelection", selectMat, Vector3.zero, new Vector3(90f, 0f, 0f));
            tileQuad.transform.SetParent(selectorObject.transform, false);
            tileQuad.gameObject.SetActive(false);

            GameObject subTileQuad = CreateQuad("SubTileSelection", selectSmallMat, Vector3.zero, new Vector3(90f, 0f, 0f));
            subTileQuad.transform.SetParent(selectorObject.transform, false);
            subTileQuad.gameObject.SetActive(false);
            subTileQuad.transform.localScale /= 3f;

            Selector selector = selectorObject.AddComponent<Selector>();
            selector.tileSelector = tileQuad;
            selector.subTileSelector = subTileQuad;

            for (int i = 0; i < directions.Count; i++)
            {
                GameObject dirQuad = CreateQuad("DirSelect_" + directions[i].ToString(), arrowMat, directions[i].ToVector3() * 10f, new Vector3(90f, directions[i].ToDegrees(), 0f));
                dirQuad.transform.SetParent(selectorObject.transform, true);
                dirQuad.gameObject.SetActive(false);
                dirQuad.layer = editorInteractableLayer;
                dirQuad.AddComponent<MeshCollider>();
                SelectorArrow arrow = dirQuad.AddComponent<SelectorArrow>();
                arrow.direction = directions[i];
                arrow.selector = selector;
                arrow.renderer = dirQuad.GetComponent<MeshRenderer>();
                selector.tileArrows[i] = arrow;
            }

            GameObject settingsObject = new GameObject("SettingsGear");
            settingsObject.transform.SetParent(selectorObject.transform, true);

            GameObject settingsSpriteObject = new GameObject("Sprite");
            settingsSpriteObject.transform.SetParent(settingsObject.transform);
            settingsSpriteObject.layer = LayerMask.NameToLayer("Billboard");
            settingsSpriteObject.transform.localPosition = Vector3.zero;
            SpriteRenderer settingsSpriteRenderer = settingsSpriteObject.AddComponent<SpriteRenderer>();
            settingsSpriteRenderer.material = assetMan.Get<Material>("spriteBillboard");
            settingsSpriteRenderer.sprite = AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 32f, "Editor", "SettingsGear.png");
            settingsSpriteRenderer.material.SetTexture("_LightMap", lightmaps["white"]);
            BoxCollider settingsCollider = settingsObject.AddComponent<BoxCollider>();
            settingsCollider.gameObject.layer = editorInteractableLayer;
            settingsCollider.size = Vector3.one * 2f;
            selector.gearButton = settingsObject.AddComponent<SettingsWorldButton>();

            // create handles

            GameObject moveHandleBase = new GameObject("MoveHandleBase");
            moveHandleBase.transform.SetParent(selectorObject.transform);
            MoveHandles handles = moveHandleBase.AddComponent<MoveHandles>();

            GameObject handleModelBase = AssetLoader.ModelFromModManualMaterials(this, new Dictionary<string, Material>
            {
                { "base", handleArrowMat }
            }, "Models", "arrow.obj");
            handleModelBase.SetActive(false);
            handleModelBase.transform.localScale = Vector3.one * 2f;
            handleModelBase.GetComponentsInChildren<MeshRenderer>().Do(x =>
            {
                x.gameObject.layer = LayerMask.NameToLayer("Overlay");
                x.transform.localScale = new Vector3(1f, 1f, -1f); // fix the arrow facing the wrong way because i modeled it wrong
            });
            handleModelBase.layer = editorHandleLayer;
            handleModelBase.AddComponent<HandleArrow>().myHandles = handles;
            handleModelBase.AddComponent<BoxCollider>().size = new Vector3(0.3f, 0.3f, 1.1f);

            GameObject handleZ = GameObject.Instantiate(handleModelBase);
            handleZ.transform.SetParent(moveHandleBase.transform);
            handleZ.SetActive(true);
            handleZ.name = "HandleZ";
            handleZ.transform.forward = Vector3.forward;
            handleZ.transform.position += handleZ.transform.forward;
            handleZ.GetComponentsInChildren<MeshRenderer>().Do(x =>
            {
                x.material.SetTexture("_LightMap", lightmaps["blue"]);
            });
            handles.arrows[0] = handleZ.GetComponent<HandleArrow>();

            GameObject handleY = GameObject.Instantiate(handleModelBase);
            handleY.transform.SetParent(moveHandleBase.transform);
            handleY.SetActive(true);
            handleY.name = "HandleY";
            handleY.transform.forward = Vector3.up;
            handleY.transform.position += handleY.transform.forward;
            handleY.GetComponentsInChildren<MeshRenderer>().Do(x =>
            {
                x.material.SetTexture("_LightMap", lightmaps["green"]);
            });
            handles.arrows[1] = handleY.GetComponent<HandleArrow>();

            GameObject handleX = GameObject.Instantiate(handleModelBase);
            handleX.transform.SetParent(moveHandleBase.transform);
            handleX.SetActive(true);
            handleX.name = "HandleX";
            handleX.transform.forward = Vector3.right;
            handleX.transform.position += handleX.transform.forward;
            handleX.GetComponentsInChildren<MeshRenderer>().Do(x =>
            {
                x.material.SetTexture("_LightMap", lightmaps["red"]);
            });
            handles.arrows[2] = handleX.GetComponent<HandleArrow>();

            selector.moveHandles = handles;
            handles.mySelector = selector;

            // create the lattices

            GameObject baseLattice = new GameObject("BaseLattice");
            GameObject topQuad = CreateQuad("TopQuad", selectorLatticeMat, Vector3.zero, Vector3.zero);
            GameObject bottomQuad = CreateQuad("BottomQuad", selectorLatticeMat, Vector3.zero, Vector3.zero);
            topQuad.transform.SetParent(baseLattice.transform, true);
            bottomQuad.transform.SetParent(baseLattice.transform, true);
            topQuad.transform.localScale = Vector3.one;
            bottomQuad.transform.localScale = -Vector3.one;
            baseLattice.layer = editorHandleLayer;
            baseLattice.AddComponent<BoxCollider>().size = new Vector3(1f, 1f, 0.025f);
            baseLattice.GetComponentsInChildren<MeshRenderer>().Do(x => x.gameObject.layer = LayerMask.NameToLayer("Overlay"));
            baseLattice.AddComponent<HandleLattice>();


            GameObject xzLattice = GameObject.Instantiate(baseLattice);
            xzLattice.transform.SetParent(handles.transform, true);
            xzLattice.transform.forward = Vector3.up;
            xzLattice.transform.position = (Vector3.forward + Vector3.right) * 0.75f;
            xzLattice.GetComponentsInChildren<MeshRenderer>().Do(x => x.material.SetTexture("_LightMap", lightmaps["green"]));
            xzLattice.GetComponent<HandleLattice>().myHandles = handles;
            handles.lattices[0] = xzLattice.GetComponent<HandleLattice>();
            xzLattice.name = "XZLattice";

            GameObject xyLattice = GameObject.Instantiate(baseLattice);
            xyLattice.transform.SetParent(handles.transform, true);
            xyLattice.transform.forward = Vector3.forward;
            xyLattice.transform.position = (Vector3.right + Vector3.up) * 0.75f;
            xyLattice.GetComponentsInChildren<MeshRenderer>().Do(x => x.material.SetTexture("_LightMap", lightmaps["blue"]));
            xyLattice.GetComponent<HandleLattice>().myHandles = handles;
            handles.lattices[1] = xyLattice.GetComponent<HandleLattice>();
            xyLattice.name = "XYLattice";

            GameObject zyLattice = GameObject.Instantiate(baseLattice);
            zyLattice.transform.SetParent(handles.transform, true);
            zyLattice.transform.forward = Vector3.right;
            zyLattice.transform.position = (Vector3.forward + Vector3.up) * 0.75f;
            zyLattice.GetComponentsInChildren<MeshRenderer>().Do(x => x.material.SetTexture("_LightMap", lightmaps["red"]));
            zyLattice.GetComponent<HandleLattice>().myHandles = handles;
            handles.lattices[2] = zyLattice.GetComponent<HandleLattice>();
            zyLattice.name = "ZYLattice";

            // create the rings
            GameObject ringModelBase = AssetLoader.ModelFromModManualMaterials(this, new Dictionary<string, Material>
            {
                { "base", handleArrowMat }
            }, "Models", "ring.obj");
            ringModelBase.SetActive(false);
            ringModelBase.transform.localScale = Vector3.one * 3f;
            ringModelBase.GetComponentsInChildren<MeshRenderer>().Do(x =>
            {
                x.gameObject.layer = LayerMask.NameToLayer("Overlay");
                x.transform.localScale = new Vector3(1f, 1f, 1f); // fix the arrow facing the wrong way because i modeled it wrong
            });
            ringModelBase.layer = editorHandleLayer;
            ringModelBase.AddComponent<HandleRing>().myHandles = handles;
            ringModelBase.AddComponent<MeshCollider>().sharedMesh = ringModelBase.transform.Find("ring").GetComponent<MeshFilter>().mesh;

            GameObject yawRing = GameObject.Instantiate(ringModelBase);
            yawRing.transform.SetParent(handles.transform, true);
            yawRing.GetComponentsInChildren<MeshRenderer>().Do(x => x.material.SetTexture("_LightMap", lightmaps["green"]));
            yawRing.name = "YawRing";
            yawRing.GetComponent<HandleRing>().axisVector = Vector3.up;
            yawRing.SetActive(true);
            handles.rings[0] = yawRing.GetComponent<HandleRing>();

            GameObject rollRing = GameObject.Instantiate(ringModelBase);
            rollRing.transform.SetParent(handles.transform, true);
            rollRing.GetComponentsInChildren<MeshRenderer>().Do(x => x.material.SetTexture("_LightMap", lightmaps["red"]));
            rollRing.name = "RollRing";
            rollRing.GetComponent<HandleRing>().axisVector = Vector3.right;
            rollRing.transform.up = Vector3.right;
            rollRing.SetActive(true);
            handles.rings[1] = rollRing.GetComponent<HandleRing>();

            GameObject pitchRing = GameObject.Instantiate(ringModelBase);
            pitchRing.transform.SetParent(handles.transform, true);
            pitchRing.GetComponentsInChildren<MeshRenderer>().Do(x => x.material.SetTexture("_LightMap", lightmaps["blue"]));
            pitchRing.name = "PitchRing";
            pitchRing.GetComponent<HandleRing>().axisVector = Vector3.forward;
            pitchRing.transform.up = Vector3.forward;
            pitchRing.SetActive(true);
            handles.rings[2] = pitchRing.GetComponent<HandleRing>();

            DestroyImmediate(baseLattice);
            DestroyImmediate(ringModelBase);
            DestroyImmediate(handleModelBase);

            GameObject dummyTransform = new GameObject("DummyTransform");
            dummyTransform.transform.SetParent(handles.transform, true);
            handles.dummyTransform = dummyTransform.transform;

            yield return "Creating Worker CoreGameManager...";
            CoreGameManager cgm = Resources.FindObjectsOfTypeAll<CoreGameManager>().First(x => x.name == "CoreGameManager" && x.GetInstanceID() >= 0);
            CoreGameManager workerCgm = GameObject.Instantiate<CoreGameManager>(cgm, MTM101BaldiDevAPI.prefabTransform);
            workerCgm.ReflectionSetVariable("destroyOnLoad", true);
            workerCgm.gameObject.SetActive(false);
            workerCgm.name = "WorkerCoreGameManager";
            GameObject workerPlayer = new GameObject("WorkerDummyPlayer");
            workerPlayer.gameObject.SetActive(false);
            workerPlayer.AddComponent<PlayerManager>().pc = workerPlayer.AddComponent<DummyPlayerClick>();
            workerPlayer.transform.SetParent(workerCgm.transform);

            yield return "Setting up EditorPlayModeManager...";

            GameObject playModeGameObject = new GameObject("EditorPlayModeManager");
            playModeGameObject.ConvertToPrefab(true);
            EditorPlayModeManager playModeManager = playModeGameObject.AddComponent<EditorPlayModeManager>();
            playModeManager.pitstopScene = Resources.FindObjectsOfTypeAll<SceneObject>().First(x => x.name == "Pitstop" && x.GetInstanceID() >= 0);

            ChallengeWin winCopy = GameObject.Instantiate<ChallengeWin>(Resources.FindObjectsOfTypeAll<ChallengeWin>().First(x => x.GetInstanceID() >= 0 && x.transform.parent.name == "GrappleChallengeManager"), playModeGameObject.transform);
            winCopy.name = "GameWin";
            winCopy.transform.Find("Canvas").Find("Text (TMP)").GetComponent<TextMeshProUGUI>().text = "Congratulation! You won!";
            playModeManager.winScreen = winCopy;
            playModeManager.winText = winCopy.transform.Find("Canvas").Find("Text (TMP)").GetComponent<TextMeshProUGUI>();

            yield return "Creating editor ingame objects...";
            GameLock[] foundLocks = Resources.FindObjectsOfTypeAll<GameLock>().Where(x => x.GetInstanceID() >= 0).ToArray();
            Structure_LockedRoom lockedRoomBuilder = new GameObject("LockedRoomBuilder").AddComponent<Structure_LockedRoom>();
            lockedRoomBuilder.gameObject.ConvertToPrefab(true);
            LevelLoaderPlugin.Instance.structureAliases.Add("shapelock", new LoaderStructureData(lockedRoomBuilder, new Dictionary<string, GameObject>()
            {
                { "shapelock_circle", foundLocks.First(x => x.name == "GameLock_0").gameObject },
                { "shapelock_triangle", foundLocks.First(x => x.name == "GameLock_1").gameObject },
                { "shapelock_square", foundLocks.First(x => x.name == "GameLock_2").gameObject },
                { "shapelock_star", foundLocks.First(x => x.name == "GameLock_3").gameObject },
                { "shapelock_heart", foundLocks.First(x => x.name == "GameLock_4").gameObject },
                { "shapelock_weird", foundLocks.First(x => x.name == "GameLock_5").gameObject },
            }));

            Structure_PowerLeverEditor editorPowerLeverBuilder = GameObject.Instantiate<Structure_PowerLever>(Resources.FindObjectsOfTypeAll<Structure_PowerLever>().First(x => x.name == "PowerLeverConstructor" && x.GetInstanceID() >= 0), MTM101BaldiDevAPI.prefabTransform).gameObject.SwapComponent<Structure_PowerLever, Structure_PowerLeverEditor>();
            editorPowerLeverBuilder.name = "EditorPowerLeverConstructor";
            LevelLoaderPlugin.Instance.structureAliases.Add("powerlever", new LoaderStructureData(editorPowerLeverBuilder));

            Structure_LevelBoxEditor editorFactoryBoxBuilder = GameObject.Instantiate<Structure_LevelBox>(Resources.FindObjectsOfTypeAll<Structure_LevelBox>().First(x => x.name == "FactoryBoxConstructor" && x.GetInstanceID() >= 0), MTM101BaldiDevAPI.prefabTransform).gameObject.SwapComponent<Structure_LevelBox, Structure_LevelBoxEditor>();
            editorFactoryBoxBuilder.name = "EditorFactoryBoxConstructor";
            LevelLoaderPlugin.Instance.structureAliases.Add("factorybox", new LoaderStructureData(editorFactoryBoxBuilder));

            // wormhole needs some special stuff
            EditorWormholeController editorWormhole = GameObject.Instantiate<WormholeController>(Resources.FindObjectsOfTypeAll<WormholeController>().First(x => x.GetInstanceID() >= 0), MTM101BaldiDevAPI.prefabTransform).gameObject.SwapComponent<WormholeController, EditorWormholeController>(false);
            editorWormhole.name = "Wormhole_Editor";
            editorWormhole.mixerGroup = Resources.FindObjectsOfTypeAll<UnityEngine.Audio.AudioMixerGroup>().First(x => x.name == "Effects");
            editorWormhole.ambienceClip = Resources.FindObjectsOfTypeAll<AudioClip>().First(x => x.GetInstanceID() >= 0 && x.name == "WormholeAmbience");
            // fix some broken references
            editorWormhole.GetComponentInChildren<EntityPull>().ReflectionSetVariable("environmentObject", editorWormhole);
            editorWormhole.GetComponentInChildren<EntitySpinner>().ReflectionSetVariable("environmentObject", editorWormhole);
            editorWormhole.GetComponentInChildren<EntitySpinner>().ReflectionSetVariable("environmentObject", editorWormhole);

            // setup wormhole room
            GameObject editorWormholeFunctionObject = new GameObject("EditorWormholeRoomFunction");
            editorWormholeFunctionObject.ConvertToPrefab(true);
            RoomFunctionContainer editorWormholeFunctionContainer = editorWormholeFunctionObject.AddComponent<RoomFunctionContainer>();
            editorWormholeFunctionContainer.ReflectionSetVariable("functions", new List<RoomFunction>());
            EditorCoverRoomFunction editorWormholeCoverFunction = editorWormholeFunctionObject.AddComponent<EditorCoverRoomFunction>();
            editorWormholeCoverFunction.coverage = (CellCoverage)(-1);
            editorWormholeCoverFunction.hardCover = true;
            editorWormholeFunctionContainer.AddFunction(editorWormholeCoverFunction);

            StandardDoorMats baldiLabDoor = Resources.FindObjectsOfTypeAll<StandardDoorMats>().First(x => x.name == "BaldiLabDoorSet");

            RoomSettings wormholeRoomSettings = new RoomSettings(RoomCategory.Special, RoomType.Room, new Color(1f, 1f, 1f, 1f), baldiLabDoor);
            wormholeRoomSettings.container = editorWormholeFunctionContainer;
            LevelLoaderPlugin.Instance.roomSettings.Add("wormhole_room", wormholeRoomSettings);

            // region builder settings
            GameObject regionBuilderObject = new GameObject("RegionBuilder");
            regionBuilderObject.gameObject.ConvertToPrefab(true);

            LevelLoaderPlugin.Instance.structureAliases.Add("region", new LoaderStructureData(regionBuilderObject.AddComponent<Structure_EditorRegions>()));

            // region/zone doors
            LockdownDoor regionDoorBase = Resources.FindObjectsOfTypeAll<LockdownDoor>().First(x => x.name == "LockdownDoor_Shut_StaysOpen" && x.GetInstanceID() >= 0);
            Structure_RegionBasedDoor regionDoorBuilder = new GameObject("regionDoorBuilder").AddComponent<Structure_RegionBasedDoor>();
            regionDoorBuilder.gameObject.ConvertToPrefab(true);
            regionDoorBuilder.ReflectionSetVariable("defaultIfTrapped", false);
            LevelLoaderPlugin.Instance.structureAliases.Add("regionlockdowndoors", new LoaderStructureData(regionDoorBuilder));
            structureTypes.Add("regionlockdowndoors", typeof(HallDoorStructureLocation));
            for (int i = 1; i <= 4; i++)
            {
                RegionBasedLockdownDoor regionDoor = GameObject.Instantiate<LockdownDoor>(regionDoorBase, MTM101BaldiDevAPI.prefabTransform).gameObject.SwapComponent<LockdownDoor, RegionBasedLockdownDoor>();
                regionDoor.name = "RegionLockdownDoor_" + i;
                regionDoor.regionToCheck = i;
                LevelLoaderPlugin.Instance.structureAliases["regionlockdowndoors"].prefabAliases.Add("regionlockdowndoor_" + i, regionDoor.gameObject);
            }

            // setup editor versions of the teleporter rooms
            TeleporterRoomFunction teleporterRoom = Resources.FindObjectsOfTypeAll<TeleporterRoomFunction>().First(x => x.GetInstanceID() >= 0);
            EditorTeleporterRoomFunction editorTeleporterRoomFunction = GameObject.Instantiate<TeleporterRoomFunction>(teleporterRoom, MTM101BaldiDevAPI.prefabTransform).gameObject.SwapComponent<TeleporterRoomFunction, EditorTeleporterRoomFunction>();
            editorTeleporterRoomFunction.name = "EditorTeleporterRoomFunctionBase";
            DestroyImmediate(editorTeleporterRoomFunction.GetComponent<CoverRoomFunction>());
            ((List<RoomFunction>)editorTeleporterRoomFunction.gameObject.GetComponent<RoomFunctionContainer>().ReflectionGetVariable("functions")).RemoveAll(x => x == null);
            EditorCoverRoomFunction editorTeleporterRoomCoverFunction = editorTeleporterRoomFunction.gameObject.AddComponent<EditorCoverRoomFunction>();
            editorTeleporterRoomCoverFunction.coverage = (CellCoverage)(-1);
            editorTeleporterRoomCoverFunction.hardCover = true;
            editorTeleporterRoomFunction.gameObject.GetComponent<RoomFunctionContainer>().AddFunction(editorTeleporterRoomCoverFunction);
            editorTeleporterRoomFunction.gameObject.GetComponent<RoomFunctionContainer>().AddFunction(editorTeleporterRoomFunction);
            DestroyImmediate(editorTeleporterRoomFunction.transform.Find("TeleporterRoomFunctionObjectBase").gameObject);
            new GameObject("DummyTransform").transform.SetParent(editorTeleporterRoomFunction.transform);
            editorTeleporterRoomFunction.ReflectionSetVariable("teleporterObjects", editorTeleporterRoomFunction.transform.Find("DummyTransform"));

            // setup the rooms themselves
            for (int i = 1; i <= 4; i++)
            {
                EditorTeleporterRoomFunction teleportRF = GameObject.Instantiate<EditorTeleporterRoomFunction>(editorTeleporterRoomFunction, MTM101BaldiDevAPI.prefabTransform);
                teleportRF.name = "EditorTeleporterRoom_" + i;
                EditorRegionMarkFunction teleporterRegionMarker = teleportRF.gameObject.AddComponent<EditorRegionMarkFunction>();
                teleporterRegionMarker.region = i;
                teleportRF.GetComponent<RoomFunctionContainer>().AddFunction(teleporterRegionMarker);
                LevelLoaderPlugin.Instance.roomSettings.Add("teleportroom_" + i, new RoomSettings(RoomCategory.Null, RoomType.Null, new Color(0f, 1f, 1f, 1f), baldiLabDoor, materials.First(x => x.name == "MapBG_" + i))
                {
                    container = teleportRF.GetComponent<RoomFunctionContainer>()
                });
            }

            Destroy(editorTeleporterRoomFunction.gameObject); // we dont need the base one anymore

            // split the teleporter into two objects
            Transform teleporterRoomFunctionBaseCone = GameObject.Instantiate<Transform>(teleporterRoom.transform.Find("TeleporterRoomFunctionObjectBase"), MTM101BaldiDevAPI.prefabTransform);
            TeleporterController teleporterMachine = GameObject.Instantiate<TeleporterController>(teleporterRoomFunctionBaseCone.Find("TeleporterMachine").GetComponent<TeleporterController>(), MTM101BaldiDevAPI.prefabTransform);
            teleporterMachine.name = "EditorTeleporterMachine";

            // handle the button panel
            Transform buttonPanelTransform = teleporterRoomFunctionBaseCone.Find("ButtonPanel");
            // i thought i could assign these directly but apparently not
            Transform editorButtonPanel = new GameObject("EditorButtonPanel").transform;
            // so the positions are still properly relative
            editorButtonPanel.transform.position = buttonPanelTransform.position;
            editorButtonPanel.transform.rotation = buttonPanelTransform.rotation;
            editorButtonPanel.gameObject.ConvertToPrefab(true);
            teleporterRoomFunctionBaseCone.Find("GameButton_0").SetParent(editorButtonPanel, true);
            teleporterRoomFunctionBaseCone.Find("GameButton_1").SetParent(editorButtonPanel, true);
            teleporterRoomFunctionBaseCone.Find("GameButton_2").SetParent(editorButtonPanel, true);
            teleporterRoomFunctionBaseCone.Find("RoomLabels_0").SetParent(editorButtonPanel, true);
            teleporterRoomFunctionBaseCone.Find("RoomLabels_1").SetParent(editorButtonPanel, true);
            teleporterRoomFunctionBaseCone.Find("RoomLabels_2").SetParent(editorButtonPanel, true);
            teleporterRoomFunctionBaseCone.Find("RoomLabels_3").SetParent(editorButtonPanel, true);
            buttonPanelTransform.SetParent(editorButtonPanel, true);
            editorButtonPanel.transform.position = Vector3.zero;
            editorButtonPanel.transform.rotation = Quaternion.identity;
            DestroyImmediate(teleporterRoomFunctionBaseCone.gameObject);

            // setup builder

            Structure_Teleporters teleporterBuilder = new GameObject("EditorTeleporterBuilder").AddComponent<Structure_Teleporters>();
            teleporterBuilder.gameObject.ConvertToPrefab(true);
            teleporterBuilder.buttonPanelPre = editorButtonPanel;
            teleporterBuilder.controllerPre = teleporterMachine;
            GameObject dummyTeleporterObject = new GameObject("DummyTeleporter");
            dummyTeleporterObject.ConvertToPrefab(true);
            teleporterBuilder.dummyTeleporter = dummyTeleporterObject.AddComponent<DummyTeleporterRoomFunction>();
            teleporterBuilder.dummyTeleporter.ReflectionSetVariable("teleporterController", dummyTeleporterObject.AddComponent<DummyTeleporterController>());
            dummyTeleporterObject.GetComponent<DummyTeleporterController>().enabled = false; // disable
            LevelLoaderPlugin.Instance.structureAliases.Add("teleporters", new LoaderStructureData(teleporterBuilder));

            // qmarks
            SpriteRenderer qmarkTemplate = LevelLoaderPlugin.Instance.basicObjects["mysterymarks"].transform.Find("Qmark").GetComponent<SpriteRenderer>();
            for (int i = 0; i <= 7; i++)
            {
                SpriteRenderer qMark = GameObject.Instantiate<SpriteRenderer>(qmarkTemplate, MTM101BaldiDevAPI.prefabTransform);
                qMark.sprite = allVanillaSprites.First(x => x.name == "QMarkSheet_" + i);
                qMark.name = "SplitQmark_" + i;
                LevelLoaderPlugin.Instance.basicObjects.Add("qmark" + i, qMark.gameObject);
            }

            // roto halls
            Structure_Rotohalls rotohallsBuilder = Resources.FindObjectsOfTypeAll<Structure_Rotohalls>().First(x => x.GetInstanceID() >= 0 && x.name == "Rotohall_Structure");
            Structure_RotohallEditor rotohallEditorPre = new GameObject("Structure_RotohallEditor").AddComponent<Structure_RotohallEditor>();
            rotohallEditorPre.gameObject.ConvertToPrefab(true);
            rotohallEditorPre.cylinderShapes.Add("StraightCylinder_Model", CylinderShape.Straight);
            rotohallEditorPre.cylinderShapes.Add("CornerCylinder_Model", CylinderShape.Corner);
            rotohallEditorPre.rotohallSprites.Add("StraightCylinder_Model", (Sprite)rotohallsBuilder.ReflectionGetVariable("straightCylinderSprite"));
            rotohallEditorPre.rotohallSprites.Add("CornerCylinder_Model", (Sprite)rotohallsBuilder.ReflectionGetVariable("cornerCylinderSprite"));
            rotohallEditorPre.buttonPre = (GameButton)rotohallsBuilder.ReflectionGetVariable("buttonPre");
            rotohallEditorPre.rotoHallPre = (RotoHall)rotohallsBuilder.ReflectionGetVariable("rotoHallPre");

            LevelLoaderPlugin.Instance.structureAliases.Add("rotohall", new LoaderStructureData(rotohallEditorPre, new Dictionary<string, GameObject>()
            {
                { "rotohall_straight", ((MeshRenderer)rotohallsBuilder.ReflectionGetVariable("straightCylinderPre")).gameObject },
                { "rotohall_corner", ((MeshRenderer)rotohallsBuilder.ReflectionGetVariable("cornerCylinderPre")).gameObject }
            }));


            // lockdown event doors
            Structure_LockdownEventDoors lockDoors = new GameObject("EditorLockdownEventDoorBuilder").AddComponent<Structure_LockdownEventDoors>();
            lockDoors.gameObject.ConvertToPrefab(true);
            LevelLoaderPlugin.Instance.structureAliases.Add("random_lockdown_event_doors", new LoaderStructureData(lockDoors));

            // preplaced lockdown event doors
            PlacedLockdownEventDoor placedEventDoorPre = GameObject.Instantiate<LockdownDoor>(Resources.FindObjectsOfTypeAll<LockdownDoor>().First(x => x.GetInstanceID() >= 0 && x.name == "LockdownDoor"), MTM101BaldiDevAPI.prefabTransform).gameObject.SwapComponent<LockdownDoor, PlacedLockdownEventDoor>();
            placedEventDoorPre.name = "EditorPreplacedLockdownEventDoor";
            LevelLoaderPlugin.Instance.structureAliases.Add("preplaced_lockdown_door", new LoaderStructureData(LevelLoaderPlugin.Instance.structureAliases["lockdowndoor"].structure, new Dictionary<string, GameObject>() { { "preplaced_lockdown_door", placedEventDoorPre.gameObject } }));

            yield return "Creating editor prefab visuals...";

            // create light display
            GameObject lightDisplayObject = new GameObject("LightVisual");
            lightDisplayObject.transform.SetParent(MTM101BaldiDevAPI.prefabTransform);
            GameObject lightSpriteObject = new GameObject("Sprite");
            lightSpriteObject.transform.SetParent(lightDisplayObject.transform);
            lightSpriteObject.layer = LayerMask.NameToLayer("Billboard");
            lightSpriteObject.transform.localPosition = Vector3.up * 2f;
            SpriteRenderer lightSpriteRenderer = lightSpriteObject.AddComponent<SpriteRenderer>();
            lightSpriteRenderer.material = assetMan.Get<Material>("spriteBillboard");
            lightSpriteRenderer.sprite = AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 32f, "Editor", "Lightbulb.png");
            lightSpriteRenderer.material.SetTexture("_LightMap", lightmaps["white"]);
            assetMan.Add<GameObject>("LightDisplay", lightDisplayObject);
            BoxCollider boxC = lightDisplayObject.AddComponent<BoxCollider>();
            boxC.size = new Vector3(1f, 2f, 1f);
            boxC.center += Vector3.up * 2f;
            boxC.gameObject.layer = editorInteractableLayer;
            EditorDeletableObject lightEdo = boxC.gameObject.AddComponent<EditorDeletableObject>();
            boxC.gameObject.AddComponent<SettingsComponent>();
            boxC.gameObject.AddComponent<EditorRendererContainer>().AddRenderer(lightSpriteRenderer, "white");
            lightEdo.renderContainer = boxC.gameObject.GetComponent<EditorRendererContainer>();

            // create door visuals
            EditorInterface.AddDoor<StandardDoorDisplay>("standard", DoorIngameStatus.AlwaysDoor, assetMan.Get<Material>("doorMask"), null);
            EditorInterface.AddDoor<DoorDisplay>("swinging", DoorIngameStatus.Smart, assetMan.Get<Material>("swingingDoorMask"), new Material[] { assetMan.Get<Material>("SwingingDoorMat"), assetMan.Get<Material>("SwingingDoorMat") });
            EditorInterface.AddDoor<DoorDisplay>("oneway", DoorIngameStatus.AlwaysObject, assetMan.Get<Material>("swingingDoorMask"), new Material[] { assetMan.Get<Material>("OneWayRight"), assetMan.Get<Material>("OneWayWrong") });
            EditorInterface.AddDoor<DoorDisplay>("swinging_silent", DoorIngameStatus.Smart, assetMan.Get<Material>("swingingDoorMask"), new Material[] { silentDoorMat, silentDoorMat });
            EditorInterface.AddDoor<DoorDisplay>("coinswinging", DoorIngameStatus.AlwaysObject, assetMan.Get<Material>("swingingDoorMask"), new Material[] { assetMan.Get<Material>("CoinDoorMat"), assetMan.Get<Material>("CoinDoorMat") });
            EditorInterface.AddDoor<DoorDisplay>("autodoor", DoorIngameStatus.AlwaysDoor, assetMan.Get<Material>("AutoDoorMask"), new Material[] { assetMan.Get<Material>("AutoDoorMat"), assetMan.Get<Material>("AutoDoorMat") });
            EditorInterface.AddDoor<DoorDisplay>("flaps", DoorIngameStatus.AlwaysObject, assetMan.Get<Material>("FlapDoorMask"), new Material[] { assetMan.Get<Material>("FlapDoorMat"), assetMan.Get<Material>("FlapDoorMat") });
            EditorInterface.AddDoor<DoorDisplay>("eventspawner", DoorIngameStatus.AlwaysDoorNoSmart, assetMan.Get<Material>("AutoDoorMask"), new Material[] { curtainRightMat, curtainWrongMat });

            WindowObject[] windowObjects = Resources.FindObjectsOfTypeAll<WindowObject>();

            WindowObject standardWindowObject = windowObjects.First(x => x.name == "WoodWindow" && x.GetInstanceID() >= 0);
            EditorInterface.AddWindow<DoorDisplay>("standard", standardWindowObject.mask, standardWindowObject.overlay);
            WindowObject greenWindowObject = windowObjects.First(x => x.name == "GreenWindow" && x.GetInstanceID() >= 0);
            EditorInterface.AddWindow<DoorDisplay>("green", greenWindowObject.mask, greenWindowObject.overlay);
            WindowObject cautionWindowObject = windowObjects.First(x => x.name == "CautionWindow" && x.GetInstanceID() >= 0);
            EditorInterface.AddWindow<DoorDisplay>("caution", cautionWindowObject.mask, cautionWindowObject.overlay);

            // elevators
            EditorInterface.AddExit("elevator", LevelLoaderPlugin.Instance.exitDatas["elevator"].prefab);
            EditorInterface.AddExit("elevator_plantless", LevelLoaderPlugin.Instance.exitDatas["elevator_plantless"].prefab);

            // pickup visual
            pickupVisual = EditorInterface.CloneToPrefabStripMonoBehaviors(Resources.FindObjectsOfTypeAll<Pickup>().First(x => x.transform.parent == null && x.GetInstanceID() >= 0 && x.name == "Pickup").gameObject);
            pickupVisual.AddComponent<EditorRendererContainer>().AddRenderer(pickupVisual.transform.Find("ItemSprite").GetComponent<SpriteRenderer>(), "none");
            pickupVisual.AddComponent<EditorDeletableObject>().renderContainer = pickupVisual.GetComponent<EditorRendererContainer>();
            pickupVisual.name = "PickupVisual";
            pickupVisual.AddComponent<MovableObjectInteraction>().allowedAxis = MoveAxis.Horizontal;
            pickupVisual.layer = editorInteractableLayer;

            // poster visual
            GameObject posterVisualBase = new GameObject("PosterVisual");
            posterVisualBase.ConvertToPrefab(true);
            GameObject posterQuad = CreateQuad("PosterWall", new Material(assetMan.Get<Material>("tileAlpha")), new Vector3(0f, 5f, 4.999f), Vector3.zero);
            posterQuad.transform.SetParent(posterVisualBase.transform, true);
            BoxCollider posterCollider = posterVisualBase.AddComponent<BoxCollider>();
            posterCollider.size = new Vector3(10f, 10f, 0.02f);
            posterCollider.center = posterQuad.transform.localPosition;
            posterVisualBase.layer = editorInteractableLayer;
            posterCollider.gameObject.AddComponent<EditorRendererContainer>().AddRenderer(posterQuad.GetComponent<MeshRenderer>(), "none");
            posterCollider.gameObject.AddComponent<EditorDeletableObject>().renderContainer = posterCollider.gameObject.GetComponent<EditorRendererContainer>();
            posterVisual = posterVisualBase;

            // wall add visual
            GameObject wallVisualBase = new GameObject("WallAddVisual");
            wallVisualBase.ConvertToPrefab(true);
            GameObject wallQuad = CreateQuad("WallVisualA", wallAddMat, new Vector3(0f, 5f, 4.999f), Vector3.zero);
            wallQuad.transform.SetParent(wallVisualBase.transform, true);
            GameObject wallQuadB = CreateQuad("WallVisualB", wallAddMat, new Vector3(0f, 5f, 5.001f), new Vector3(0f, 180f, 0f));
            wallQuadB.transform.SetParent(wallVisualBase.transform, true);
            BoxCollider wallCollider = wallVisualBase.AddComponent<BoxCollider>();
            wallCollider.size = new Vector3(10f, 10f, 0.015f);
            wallCollider.center = wallQuad.transform.localPosition;
            wallVisualBase.layer = editorInteractableLayer;
            wallCollider.gameObject.AddComponent<EditorRendererContainer>().AddRendererRange(wallCollider.GetComponentsInChildren<MeshRenderer>(), "white");
            wallCollider.gameObject.AddComponent<EditorDeletableObject>().renderContainer = wallCollider.gameObject.GetComponent<EditorRendererContainer>();
            wallVisual = wallVisualBase;

            GameObject wallRemoveBase = GameObject.Instantiate(wallVisualBase, MTM101BaldiDevAPI.prefabTransform);
            wallRemoveBase.name = "WallRemoveVisual";
            wallRemoveBase.GetComponent<EditorDeletableObject>();
            wallRemoveBase.GetComponent<EditorRendererContainer>().myRenderers.ForEach(x => x.material = wallRemoveMat);
            wallRemoveVisual = wallRemoveBase;

            GameObject oneWayWallBase = GameObject.Instantiate(wallVisualBase, MTM101BaldiDevAPI.prefabTransform);
            oneWayWallBase.name = "WallOnewayVisual";
            oneWayWallBase.GetComponent<EditorDeletableObject>();
            oneWayWallBase.GetComponent<EditorRendererContainer>().myRenderers.First(x => x.name == "WallVisualA").material = wallRemoveMat;
            oneWayWallVisual = oneWayWallBase;


            // object visuals
            EditorInterface.AddObjectVisualWithMeshCollider("desk", LevelLoaderPlugin.Instance.basicObjects["desk"], true);
            EditorInterface.AddObjectVisualWithMeshCollider("chair", LevelLoaderPlugin.Instance.basicObjects["chair"], true);
            EditorInterface.AddObjectVisualWithMeshCollider("bigdesk", LevelLoaderPlugin.Instance.basicObjects["bigdesk"], true);
            EditorInterface.AddObjectVisualWithCustomBoxCollider("chairsanddesk", LevelLoaderPlugin.Instance.basicObjects["chairsanddesk"], new Vector3(2.5f, 2.5f, 5f), new Vector3(0f, 1.25f, 0f));
            EditorInterface.AddObjectVisual("waterfountain", LevelLoaderPlugin.Instance.basicObjects["waterfountain"], true);
            EditorInterface.AddObjectVisual("rounddesk", LevelLoaderPlugin.Instance.basicObjects["rounddesk"], true);
            EditorInterface.AddObjectVisualWithMeshCollider("roundtable", LevelLoaderPlugin.Instance.basicObjects["roundtable"], true);
            EditorBasicObject roundtablechairs1 = EditorInterface.AddObjectVisual("roundtablechairs1", LevelLoaderPlugin.Instance.basicObjects["roundtablechairs1"], false);
            EditorBasicObject roundtablechairs2 = EditorInterface.AddObjectVisual("roundtablechairs2", LevelLoaderPlugin.Instance.basicObjects["roundtablechairs2"], false);
            MeshCollider roundtablechairs1_m = roundtablechairs1.gameObject.AddComponent<MeshCollider>();
            roundtablechairs1_m.sharedMesh = roundtablechairs1.transform.Find("RoundTable").GetComponent<MeshFilter>().sharedMesh;
            roundtablechairs1_m.convex = true;
            roundtablechairs1.editorCollider = roundtablechairs1_m;

            MeshCollider roundtablechairs2_m = roundtablechairs2.gameObject.AddComponent<MeshCollider>();
            roundtablechairs2_m.sharedMesh = roundtablechairs2.transform.Find("RoundTable").GetComponent<MeshFilter>().sharedMesh;
            roundtablechairs2_m.convex = true;
            roundtablechairs2.editorCollider = roundtablechairs2_m;

            EditorInterface.AddObjectVisual("computer", LevelLoaderPlugin.Instance.basicObjects["computer"], true);
            EditorInterface.AddObjectVisual("computer_off", LevelLoaderPlugin.Instance.basicObjects["computer_off"], true);
            EditorInterface.AddObjectVisual("locker", LevelLoaderPlugin.Instance.basicObjects["locker"], true);
            EditorInterface.AddObjectVisual("bluelocker", LevelLoaderPlugin.Instance.basicObjects["bluelocker"], true);
            EditorInterface.AddObjectVisual("greenlocker", LevelLoaderPlugin.Instance.basicObjects["greenlocker"], true);

            EditorInterface.AddObjectVisual("bookshelf", LevelLoaderPlugin.Instance.basicObjects["bookshelf"], true);
            EditorInterface.AddObjectVisual("bookshelf_hole", LevelLoaderPlugin.Instance.basicObjects["bookshelf_hole"], true);
            EditorInterface.AddObjectVisual("factoryshelf", LevelLoaderPlugin.Instance.basicObjects["factoryshelf"], true);

            EditorInterface.AddObjectVisual("cabinet", LevelLoaderPlugin.Instance.basicObjects["cabinet"], true);
            EditorBasicObject pedestalVisual = EditorInterface.AddObjectVisual("pedestal", LevelLoaderPlugin.Instance.basicObjects["pedestal"], true);
            pedestalVisual.GetComponent<CapsuleCollider>().height = 3f;
            pedestalVisual.GetComponent<CapsuleCollider>().center = new Vector3(0f, 2f, 0f);

            EditorInterface.AddObjectVisualWithMeshCollider("cafeteriatable", LevelLoaderPlugin.Instance.basicObjects["cafeteriatable"], true);
            EditorInterface.AddObjectVisual("hoop", LevelLoaderPlugin.Instance.basicObjects["hoop"], true);
            EditorInterface.AddObjectVisualWithCustomBoxCollider("hopscotch", LevelLoaderPlugin.Instance.basicObjects["hopscotch"], new Vector3(30f, 0.01f, 30f), Vector3.zero);
            EditorInterface.AddObjectVisualWithCustomBoxCollider("dirtcircle", LevelLoaderPlugin.Instance.basicObjects["dirtcircle"], new Vector3(20f, 0.01f, 20f), Vector3.zero);
            EditorInterface.AddObjectVisualWithCustomBoxCollider("rug", LevelLoaderPlugin.Instance.basicObjects["rug"], new Vector3(1f, 1f, 0.01f), Vector3.zero);
            EditorInterface.AddObjectVisual("tree", LevelLoaderPlugin.Instance.basicObjects["tree"], true);
            EditorInterface.AddObjectVisual("pinetree", LevelLoaderPlugin.Instance.basicObjects["pinetree"], true);
            EditorInterface.AddObjectVisual("picnictable", LevelLoaderPlugin.Instance.basicObjects["picnictable"], true);
            // gotta fix this up
            EditorBasicObject appleTreeVisual = EditorInterface.AddObjectVisual("appletree", LevelLoaderPlugin.Instance.basicObjects["appletree"], true);
            appleTreeVisual.transform.Find("Sprite").Find("Pickup").Find("ItemSprite").GetComponent<SpriteRenderer>().sprite = ItemMetaStorage.Instance.FindByEnum(Items.Apple).value.itemSpriteLarge;
            EditorInterface.AddObjectVisual("bananatree", LevelLoaderPlugin.Instance.basicObjects["bananatree"], true);
            EditorInterface.AddObjectVisual("campfire", LevelLoaderPlugin.Instance.basicObjects["campfire"], true);

            EditorInterface.AddObjectVisual("counter", LevelLoaderPlugin.Instance.basicObjects["counter"], true);
            EditorInterface.AddObjectVisual("examinationtable", LevelLoaderPlugin.Instance.basicObjects["examinationtable"], true);
            EditorInterface.AddObjectVisual("merrygoround", LevelLoaderPlugin.Instance.basicObjects["merrygoround"], true);
            EditorInterface.AddObjectVisual("tent", LevelLoaderPlugin.Instance.basicObjects["tent"], true);
            EditorInterface.AddObjectVisual("packetomatic", LevelLoaderPlugin.Instance.basicObjects["packetomatic"], true);

            // the ones with no hitboxes
            EditorInterface.AddObjectVisualWithCustomSphereCollider("picnicbasket", LevelLoaderPlugin.Instance.basicObjects["picnicbasket"], 2f, Vector3.up);
            EditorInterface.AddObjectVisualWithCustomSphereCollider("rock", LevelLoaderPlugin.Instance.basicObjects["rock"], 1f, Vector3.up);
            EditorInterface.AddObjectVisualWithCustomSphereCollider("decor_banana", LevelLoaderPlugin.Instance.basicObjects["decor_banana"], 1f, Vector3.up);
            EditorInterface.AddObjectVisualWithCustomSphereCollider("decor_globe", LevelLoaderPlugin.Instance.basicObjects["decor_globe"], 1f, Vector3.up);
            EditorInterface.AddObjectVisualWithCustomSphereCollider("decor_lunch", LevelLoaderPlugin.Instance.basicObjects["decor_lunch"], 1f, Vector3.up);
            EditorInterface.AddObjectVisualWithCustomSphereCollider("decor_notebooks", LevelLoaderPlugin.Instance.basicObjects["decor_notebooks"], 1f, Vector3.up);
            EditorInterface.AddObjectVisualWithCustomSphereCollider("decor_papers", LevelLoaderPlugin.Instance.basicObjects["decor_papers"], 1f, Vector3.up);
            EditorInterface.AddObjectVisualWithCustomSphereCollider("decor_pencilnotes", LevelLoaderPlugin.Instance.basicObjects["decor_pencilnotes"], 1f, Vector3.up);
            EditorInterface.AddObjectVisualWithCustomSphereCollider("decor_zoneflag", LevelLoaderPlugin.Instance.basicObjects["decor_zoneflag"], 1f, Vector3.up);
            EditorInterface.AddObjectVisualWithCustomCapsuleCollider("plant", LevelLoaderPlugin.Instance.basicObjects["plant"], 1f, 7f, 1, Vector3.up * 3.5f);
            EditorInterface.AddObjectVisualWithCustomBoxCollider("ceilingfan", LevelLoaderPlugin.Instance.basicObjects["ceilingfan"], new Vector3(10f, 2f, 10f), Vector3.up * 9f);
            EditorInterface.AddObjectVisualWithCustomSphereCollider("exitsign", LevelLoaderPlugin.Instance.basicObjects["exitsign"], 1f, Vector3.down);
            EditorInterface.AddObjectVisualWithCustomSphereCollider("johnnysign", LevelLoaderPlugin.Instance.basicObjects["johnnysign"], 2f, Vector3.down * 2);

            EditorInterface.AddObjectVisual("wormhole", editorWormhole.gameObject, true);
            LevelLoaderPlugin.Instance.basicObjects.Add("wormhole", editorWormhole.gameObject);

            EditorBasicObject arrowObjectVisual = EditorInterface.AddObjectVisualWithCustomSphereCollider("arrow", LevelLoaderPlugin.Instance.basicObjects["arrow"], 1f, Vector3.zero);
            arrowObjectVisual.gameObject.ReplaceAnimatedRotators(); // Replace animators

            EditorInterface.AddObjectVisualWithCustomBoxCollider("mysterymarks", LevelLoaderPlugin.Instance.basicObjects["mysterymarks"], new Vector3(50f, 10f, 40f), new Vector3(25f, 0f, 20f));
            for (int i = 0; i <= 7; i++)
            {
                EditorInterface.AddObjectVisualWithCustomSphereCollider("qmark" + i, LevelLoaderPlugin.Instance.basicObjects["qmark" + i], 0.75f, Vector3.zero);
            }

            // machines
            EditorInterface.AddObjectVisual("dietbsodamachine", LevelLoaderPlugin.Instance.basicObjects["dietbsodamachine"], true);
            EditorInterface.AddObjectVisualWithMeshCollider("bsodamachine", LevelLoaderPlugin.Instance.basicObjects["bsodamachine"], true);
            EditorInterface.AddObjectVisualWithMeshCollider("zestymachine", LevelLoaderPlugin.Instance.basicObjects["zestymachine"], true);
            EditorInterface.AddObjectVisualWithMeshCollider("crazymachine_bsoda", LevelLoaderPlugin.Instance.basicObjects["crazymachine_bsoda"], true);
            EditorInterface.AddObjectVisualWithMeshCollider("crazymachine_zesty", LevelLoaderPlugin.Instance.basicObjects["crazymachine_zesty"], true);
            EditorInterface.AddObjectVisual("payphone", LevelLoaderPlugin.Instance.basicObjects["payphone"], true);
            EditorInterface.AddObjectVisual("tapeplayer", LevelLoaderPlugin.Instance.basicObjects["tapeplayer"], true);

            // activities
            GameObject notebookVisual = EditorInterface.AddActivityVisual("notebook", Resources.FindObjectsOfTypeAll<Notebook>().First(x => x.GetInstanceID() >= 0).gameObject);
            notebookVisual.GetComponent<MovableObjectInteraction>().allowedAxis = MoveAxis.Horizontal; // notebooks are just activities that instantly spawn their book so the Y value does nothing.
            GameObject mathMachineVisual = EditorInterface.CloneToPrefabStripMonoBehaviors(LevelLoaderPlugin.Instance.activityAliases["mathmachine"].gameObject, new Type[] { typeof(TMP_Text) });
            mathMachineVisual.name = mathMachineVisual.name.Replace("_Stripped", "_Visual");
            DestroyImmediate(mathMachineVisual.transform.Find("Buffer").gameObject);
            BoxCollider mathMachineCollider = mathMachineVisual.transform.Find("Model").GetComponent<BoxCollider>();
            MovableObjectInteraction mathMachineMovableObjectInteract = mathMachineCollider.gameObject.AddComponent<MovableObjectInteraction>();
            mathMachineMovableObjectInteract.allowedRotations = RotateAxis.Flat;
            mathMachineMovableObjectInteract.allowedAxis = MoveAxis.All;
            mathMachineCollider.gameObject.AddComponent<EditorRendererContainer>().AddRendererRange(mathMachineVisual.GetComponentsInChildren<Renderer>(), "none");
            mathMachineCollider.gameObject.AddComponent<EditorDeletableObject>().renderContainer = mathMachineCollider.gameObject.GetComponent<EditorRendererContainer>();
            mathMachineVisual.gameObject.layer = LevelStudioPlugin.editorInteractableLayer;
            mathMachineCollider.gameObject.layer = LevelStudioPlugin.editorInteractableLayer;
            EditorInterface.AddActivityVisual("balloonbuster", LevelLoaderPlugin.Instance.activityAliases["balloonbuster"].gameObject);
            GameObject.Destroy(EditorInterface.AddActivityVisual("matchmachine", LevelLoaderPlugin.Instance.activityAliases["matchmachine"].gameObject).transform.Find("Buffer").gameObject); // destroy the buffer

            GameObject mathMachineCornerVisual = EditorInterface.CloneToPrefabStripMonoBehaviors(LevelLoaderPlugin.Instance.activityAliases["mathmachine_corner"].gameObject, new Type[] { typeof(TMP_Text) });
            mathMachineCornerVisual.name = mathMachineCornerVisual.name.Replace("_Stripped", "_Visual");
            DestroyImmediate(mathMachineCornerVisual.transform.Find("Buffer").gameObject);
            BoxCollider mathMachineCornerCollider = mathMachineCornerVisual.transform.Find("Model").GetComponent<BoxCollider>();
            MovableObjectInteraction mathMachineCornermovableObjectInteract = mathMachineCornerCollider.gameObject.AddComponent<MovableObjectInteraction>();
            mathMachineCornermovableObjectInteract.allowedRotations = RotateAxis.Flat;
            mathMachineCornermovableObjectInteract.allowedAxis = MoveAxis.All;
            mathMachineCornerCollider.gameObject.AddComponent<EditorRendererContainer>().AddRendererRange(mathMachineCornerVisual.GetComponentsInChildren<Renderer>(), "none");
            mathMachineCornerCollider.gameObject.AddComponent<EditorDeletableObject>().renderContainer = mathMachineCornerCollider.gameObject.GetComponent<EditorRendererContainer>();
            mathMachineCornerVisual.gameObject.layer = LevelStudioPlugin.editorInteractableLayer;
            mathMachineCornerCollider.gameObject.layer = LevelStudioPlugin.editorInteractableLayer;

            LevelStudioPlugin.Instance.activityDisplays.Add("mathmachine", mathMachineVisual);
            LevelStudioPlugin.Instance.activityDisplays.Add("mathmachine_corner", mathMachineCornerVisual);

            // structures
            GameObject facultyOnlyDoorVisual = EditorInterface.AddStructureGenericVisual("facultyonlydoor", Resources.FindObjectsOfTypeAll<FacultyOnlyDoor>().First(x => x.GetInstanceID() >= 0 && x.name == "FacultyOnlyDoor").gameObject);
            DestroyImmediate(facultyOnlyDoorVisual.GetComponent<SphereCollider>());
            BoxCollider facultyOnlyCollider = facultyOnlyDoorVisual.AddComponent<BoxCollider>();
            BoxCollider facultyOnlyOGCollider = facultyOnlyDoorVisual.transform.Find("ShutCollider").GetComponent<BoxCollider>();
            facultyOnlyCollider.size = facultyOnlyOGCollider.size;
            facultyOnlyCollider.center = facultyOnlyOGCollider.center + (Vector3.up * 10f);
            structureTypes.Add("facultyonlydoor", typeof(HallDoorStructureLocation));
            EditorInterface.AddStructureGenericVisual("button", Resources.FindObjectsOfTypeAll<GameButton>().First(x => x.GetInstanceID() >= 0 && x.name == "GameButton" && x.transform.parent == null).gameObject);
            EditorInterface.AddStructureGenericVisual("button_backface", Resources.FindObjectsOfTypeAll<GameButton>().First(x => x.GetInstanceID() >= 0 && x.name == "GameButton_wBackFace" && x.transform.parent == null).gameObject);

            GameLever lever = Resources.FindObjectsOfTypeAll<GameLever>().First(x => x.GetInstanceID() >= 0 && x.name == "GameLever" && x.transform.parent == null);

            GameObject leverVisual = EditorInterface.AddStructureGenericVisual("lever", lever.gameObject);
            LeverVisual leverVisualComp = leverVisual.AddComponent<LeverVisual>();
            leverVisualComp.target = leverVisual.GetComponentInChildren<MeshRenderer>();
            leverVisualComp.leverDownMaterial = (Material)lever.ReflectionGetVariable("offMat");
            leverVisualComp.leverUpMaterial = (Material)lever.ReflectionGetVariable("onMat");

            GameObject lockdownDoorVisual = EditorInterface.AddStructureGenericVisual("lockdowndoor", Resources.FindObjectsOfTypeAll<LockdownDoor>().First(x => x.GetInstanceID() >= 0 && x.name == "LockdownDoor").gameObject);
            lockdownDoorVisual.GetComponent<BoxCollider>().center += Vector3.up * 10f; // fix the collision
            lockdownDoorVisual.AddComponent<SettingsComponent>().offset = new Vector3(0f, 25f, 0f);
            structureTypes.Add("lockdowndoor", typeof(LockdownDoorStructureLocation));

            GameObject shutLockdownDoorVisual = EditorInterface.AddStructureGenericVisual("lockdowndoor_shut", Resources.FindObjectsOfTypeAll<LockdownDoor>().First(x => x.GetInstanceID() >= 0 && x.name == "LockdownDoor").gameObject);
            shutLockdownDoorVisual.transform.Find("LockdownDoor_Model").transform.position += Vector3.down * 10f;
            shutLockdownDoorVisual.AddComponent<SettingsComponent>().offset = new Vector3(0f, 20f, 5f);

            GameObject shutStayOpenVisual = EditorInterface.AddStructureGenericVisual("lockdowndoor_shut_stayopen", Resources.FindObjectsOfTypeAll<LockdownDoor>().First(x => x.GetInstanceID() >= 0 && x.name == "LockdownDoor").gameObject);
            shutStayOpenVisual.transform.Find("LockdownDoor_Model").transform.position += Vector3.down * 10f;
            structureTypes.Add("lockdowndoor_button", typeof(LockdownDoorWithButtonsStructureLocation));

            // shape locks

            LoaderStructureData shapeLockData = LevelLoaderPlugin.Instance.structureAliases["shapelock"];

            foreach (KeyValuePair<string, GameObject> kvp in shapeLockData.prefabAliases)
            {
                if (kvp.Value.GetInstanceID() < 0) continue;
                GameObject lockObj = EditorInterface.AddStructureGenericVisual(kvp.Key, kvp.Value);
                lockObj.GetComponentInChildren<Collider>().isTrigger = true;
            }

            structureTypes.Add("shapelock", typeof(ShapeLockStructureLocation));

            // conveyor belts

            GameObject beltVisualObject = new GameObject("EditorBeltVisualManager");
            beltVisualObject.ConvertToPrefab(true);
            EditorBeltVisualManager beltVisualManager = beltVisualObject.AddComponent<EditorBeltVisualManager>();
            beltVisualManager.beltRenderPre = Resources.FindObjectsOfTypeAll<MeshRenderer>().First(x => x.name == "ConveyorBelt" && x.GetInstanceID() >= 0 && x.transform.parent == null);
            //beltVisualManager.slider = beltVisualObject.AddComponent<TextureSlider>();
            beltVisualManager.collider = beltVisualObject.AddComponent<BoxCollider>();
            beltVisualManager.collider.isTrigger = true;
            beltVisualManager.gameObject.layer = editorInteractableLayer;
            beltVisualManager.renderContainer = beltVisualObject.AddComponent<EditorRendererContainer>();
            beltVisualObject.AddComponent<EditorDeletableObject>().renderContainer = beltVisualManager.renderContainer;
            genericStructureDisplays.Add("conveyorbelt", beltVisualObject);
            structureTypes.Add("conveyorbelt", typeof(ConveyorBeltStructureLocation));

            // vent
            GameObject ventVisualObject = EditorInterface.CloneToPrefabStripMonoBehaviors(Resources.FindObjectsOfTypeAll<VentController>().First(x => x.GetInstanceID() >= 0).gameObject);
            VentVisualManager ventVisualManager = ventVisualObject.AddComponent<VentVisualManager>();
            ventVisualObject.layer = editorInteractableLayer;
            ventVisualManager.ventPieceBendPrefab = Resources.FindObjectsOfTypeAll<MeshRenderer>().First(x => x.GetInstanceID() >= 0 && x.name == "Vent_Bend").transform;
            ventVisualManager.ventPieceStraightPrefab = Resources.FindObjectsOfTypeAll<MeshRenderer>().First(x => x.GetInstanceID() >= 0 && x.name == "Vent_Straight").transform;
            ventVisualManager.ventPieceVerticalBendPrefab = Resources.FindObjectsOfTypeAll<MeshRenderer>().First(x => x.GetInstanceID() >= 0 && x.name == "Vent_VerticalBend").transform;
            ventVisualManager.exitGrateTransform = ventVisualObject.transform.Find("Vent_Grate_Exit");
            ventVisualManager.entryGrate = ventVisualObject.transform.Find("Vent_Grate");
            ventVisualManager.container = ventVisualObject.AddComponent<EditorRendererContainer>();
            ventVisualManager.container.AddRendererRange(ventVisualObject.GetComponentsInChildren<Renderer>(), "none");
            ventVisualObject.AddComponent<EditorDeletableObject>().renderContainer = ventVisualManager.container;
            genericStructureDisplays.Add("vent", ventVisualObject);
            structureTypes.Add("vent", typeof(VentStructureLocation));

            // power levers
            GameObject alarmLightVisualObject = EditorInterface.AddStructureGenericVisual("powerlever_alarm", Resources.FindObjectsOfTypeAll<GameObject>().First(x => x.GetInstanceID() >= 0 && x.name == "AlarmLight"));
            alarmLightVisualObject.layer = editorInteractableLayer;
            SphereCollider alarmVisualCollider = alarmLightVisualObject.AddComponent<SphereCollider>();
            alarmVisualCollider.radius = 1f;
            alarmVisualCollider.center = Vector3.up * 9f;
            alarmLightVisualObject.AddComponent<EditorDeletableObject>().renderContainer = alarmLightVisualObject.GetComponent<EditorRendererContainer>();

            GameObject powerLeverVisual = EditorInterface.AddStructureGenericVisual("powerlever_lever", lever.gameObject);
            powerLeverVisual.name = "PowerLever_Visual";
            powerLeverVisual.AddComponent<SettingsComponent>().offset = Vector3.up * 15f;
            GameObject powerLeverGaugeVisual = EditorInterface.CloneToPrefabStripMonoBehaviors(Resources.FindObjectsOfTypeAll<PowerLeverGauge>().First(x => x.name == "PowerLeverGauge" && x.GetInstanceID() >= 0).gameObject);
            powerLeverGaugeVisual.transform.Find("Box").gameObject.SetActive(true);
            powerLeverGaugeVisual.transform.Find("Indicator").gameObject.SetActive(true);
            powerLeverGaugeVisual.transform.SetParent(powerLeverVisual.transform);
            powerLeverGaugeVisual.name = "PowerLeverGauge";
            powerLeverVisual.GetComponent<EditorRendererContainer>().AddRendererRange(powerLeverGaugeVisual.GetComponentsInChildren<Renderer>(), "none");
            GameObject powerLeverLineRenderObject = new GameObject("LineRenderer");
            powerLeverLineRenderObject.transform.SetParent(powerLeverVisual.transform);
            LineRenderer powerLeverLineRenderer = powerLeverLineRenderObject.gameObject.AddComponent<LineRenderer>();
            powerLeverLineRenderer.useWorldSpace = true;
            powerLeverLineRenderer.material = new Material(Resources.FindObjectsOfTypeAll<Shader>().First(x => x.name == "Shader Graphs/Standard"));
            powerLeverLineRenderer.material.name = "Power Lever Line Renderer";
            powerLeverLineRenderer.widthMultiplier = 0.5f;

            // power reset button
            GameObject powerResetButtonVisual = EditorInterface.AddStructureGenericVisual("power_reset_button", Resources.FindObjectsOfTypeAll<GameButton>().First(x => x.GetInstanceID() >= 0 && x.name == "GameButton" && x.transform.parent == null).gameObject);
            GameObject powerButtonGaugeVisual = EditorInterface.CloneToPrefabStripMonoBehaviors(Resources.FindObjectsOfTypeAll<PowerLeverGauge>().First(x => x.name == "PowerLeverGauge" && x.GetInstanceID() >= 0).gameObject);
            powerButtonGaugeVisual.transform.Find("Box").gameObject.SetActive(true);
            powerButtonGaugeVisual.transform.Find("Indicator").gameObject.SetActive(true);
            powerButtonGaugeVisual.transform.SetParent(powerResetButtonVisual.transform);
            powerButtonGaugeVisual.name = "PowerButtonGauge";
            powerResetButtonVisual.GetComponent<EditorRendererContainer>().AddRendererRange(powerButtonGaugeVisual.GetComponentsInChildren<Renderer>(), "none");


            // power lever breaker visual stuff
            GameObject breakerVisual = EditorInterface.AddStructureGenericVisual("powerlever_breaker", Resources.FindObjectsOfTypeAll<BreakerController>().First(x => x.name == "PowerBreaker" && x.GetInstanceID() >= 0).gameObject);
            breakerVisual.AddComponent<SettingsComponent>().offset = Vector3.up * 15f;
            breakerVisual.GetComponent<EditorRendererContainer>().myRenderers.Clear();
            breakerVisual.GetComponent<EditorRendererContainer>().defaultHighlights.Clear();
            breakerVisual.GetComponent<EditorRendererContainer>().AddRendererRange(breakerVisual.GetComponentsInChildren<Renderer>(), "none");

            structureTypes.Add("powerlever", typeof(PowerLeverStructureLocation));

            // factory boxes
            structureTypes.Add("factorybox", typeof(FactoryBoxStructureLocation));

            // steam valves
            GameValve valve = Resources.FindObjectsOfTypeAll<GameValve>().First(x => x.GetInstanceID() >= 0 && x.name == "GameValve" && x.transform.parent == null);
            EditorInterface.AddStructureGenericVisual("valve", valve.gameObject);

            GameObject steamVisualObject = new GameObject("SteamVisual");
            steamVisualObject.transform.SetParent(MTM101BaldiDevAPI.prefabTransform);
            GameObject steamSpriteObject = new GameObject("Sprite");
            steamSpriteObject.transform.SetParent(steamVisualObject.transform);
            steamSpriteObject.layer = LayerMask.NameToLayer("Billboard");
            steamSpriteObject.transform.localPosition = Vector3.up * 2f;
            SpriteRenderer steamSpriteRenderer = steamSpriteObject.AddComponent<SpriteRenderer>();
            steamSpriteRenderer.material = assetMan.Get<Material>("spriteBillboard");
            steamSpriteRenderer.sprite = AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 32f, "Editor", "SteamIndicator.png");
            steamSpriteRenderer.material.SetTexture("_LightMap", lightmaps["white"]);
            BoxCollider steamBoxC = steamVisualObject.AddComponent<BoxCollider>();
            steamBoxC.size = new Vector3(1f, 2f, 1f);
            steamBoxC.center += Vector3.up * 2f;
            steamBoxC.gameObject.layer = editorInteractableLayer;
            GameObject radVis = CreateQuad("RadiusVisual", floorRadMat, Vector3.zero, new Vector3(90f, 0f, 0f));
            radVis.transform.SetParent(steamVisualObject.transform, true);
            EditorDeletableObject steamEdo = steamBoxC.gameObject.AddComponent<EditorDeletableObject>();
            steamEdo.gameObject.AddComponent<SettingsComponent>();
            steamEdo.gameObject.AddComponent<EditorRendererContainer>().AddRendererRange(steamVisualObject.GetComponentsInChildren<Renderer>(), "white");
            steamEdo.renderContainer = steamBoxC.gameObject.GetComponent<EditorRendererContainer>();
            genericStructureDisplays.Add("steamvalve", steamVisualObject);
            structureTypes.Add("steamvalves", typeof(SteamValveStructureLocation));

            Structure_SteamValvesEditor steamValveStructure = GameObject.Instantiate<Structure_SteamValves>(Resources.FindObjectsOfTypeAll<Structure_SteamValves>().First(x => x.GetInstanceID() >= 0), MTM101BaldiDevAPI.prefabTransform).gameObject.SwapComponent<Structure_SteamValves, Structure_SteamValvesEditor>();
            steamValveStructure.name = "SteamValvesEditor";
            LevelLoaderPlugin.Instance.structureAliases.Add("steamvalves", new LoaderStructureData(steamValveStructure));

            // lockers
            structureTypes.Add("lockers", typeof(RandomLockerLocation));

            // student spawner
            structureTypes.Add("studentspawner", typeof(StudentSpawnerStructureLocation));

            // rotohalls
            GameObject rotoHallStraightVisualObject = EditorInterface.AddStructureGenericVisual("rotohall_straight", ((RotoHall)(rotohallsBuilder.ReflectionGetVariable("rotoHallPre"))).gameObject);
            RotohallVisual rotoHallStraightVisual = rotoHallStraightVisualObject.AddComponent<RotohallVisual>();
            rotoHallStraightVisual.cylinder = GameObject.Instantiate<MeshRenderer>((MeshRenderer)rotohallsBuilder.ReflectionGetVariable("straightCylinderPre"), rotoHallStraightVisualObject.transform);
            rotoHallStraightVisualObject.GetComponent<EditorRendererContainer>().AddRenderer(rotoHallStraightVisual.cylinder, "none");

            GameObject rotoHallCornerVisualObject = EditorInterface.AddStructureGenericVisual("rotohall_corner", ((RotoHall)(rotohallsBuilder.ReflectionGetVariable("rotoHallPre"))).gameObject);
            RotohallVisual rotoHallCornerVisual = rotoHallCornerVisualObject.AddComponent<RotohallVisual>();
            rotoHallCornerVisual.cylinder = GameObject.Instantiate<MeshRenderer>((MeshRenderer)rotohallsBuilder.ReflectionGetVariable("cornerCylinderPre"), rotoHallCornerVisualObject.transform);
            rotoHallCornerVisualObject.GetComponent<EditorRendererContainer>().AddRenderer(rotoHallCornerVisual.cylinder, "none");

            structureTypes.Add("rotohall", typeof(RotohallStructureLocation));
            
            // lockdown event doors
            structureTypes.Add("random_lockdown_event_doors", typeof(DummyRandomStructureLocation));
            structureTypes.Add("preplaced_lockdown_door", typeof(HallDoorStructureLocation));

            GameObject lockdownEventDoorVisual = EditorInterface.AddStructureGenericVisual("preplaced_lockdown_door", Resources.FindObjectsOfTypeAll<LockdownDoor>().First(x => x.GetInstanceID() >= 0 && x.name == "LockdownDoor").gameObject);
            lockdownEventDoorVisual.GetComponent<BoxCollider>().center += Vector3.up * 10f; // fix the collision
            Material[] lockdownEventDoorVisualMats = lockdownEventDoorVisual.GetComponentInChildren<MeshRenderer>().materials;
            lockdownEventDoorVisualMats[2].SetMainTexture(AssetLoader.TextureFromMod(this, "Editor", "EventLockdownTexture.png")); // do this here as we only want to change the in-editor appearence

            // npcs

            EditorInterface.AddNPCVisual("baldi", LevelLoaderPlugin.Instance.npcAliases["baldi"]);
            EditorInterface.AddNPCVisual("principal", LevelLoaderPlugin.Instance.npcAliases["principal"]);
            EditorInterface.AddNPCVisual("sweep", LevelLoaderPlugin.Instance.npcAliases["sweep"]);
            EditorInterface.AddNPCVisual("playtime", LevelLoaderPlugin.Instance.npcAliases["playtime"]);
            GameObject chalklesVisual = EditorInterface.AddNPCVisual("chalkface", LevelLoaderPlugin.Instance.npcAliases["chalkface"]);
            chalklesVisual.transform.Find("SpriteBase").Find("Sprite").gameObject.SetActive(true);
            chalklesVisual.GetComponent<EditorRendererContainer>().AddRenderer(chalklesVisual.GetComponentInChildren<Renderer>(), "none");
            EditorInterface.AddNPCVisual("bully", LevelLoaderPlugin.Instance.npcAliases["bully"]);
            EditorInterface.AddNPCVisual("beans", LevelLoaderPlugin.Instance.npcAliases["beans"]);
            EditorInterface.AddNPCVisual("prize", LevelLoaderPlugin.Instance.npcAliases["prize"]);
            EditorInterface.AddNPCVisual("crafters", LevelLoaderPlugin.Instance.npcAliases["crafters"]);
            EditorInterface.AddNPCVisual("pomp", LevelLoaderPlugin.Instance.npcAliases["pomp"]);
            EditorInterface.AddNPCVisual("test", LevelLoaderPlugin.Instance.npcAliases["test"]);
            EditorInterface.AddNPCVisual("cloudy", LevelLoaderPlugin.Instance.npcAliases["cloudy"]);
            EditorInterface.AddNPCVisual("reflex", LevelLoaderPlugin.Instance.npcAliases["reflex"]);

            EditorInterface.AddNPCExtraVisual("baldi_tutor", "baldi");
            EditorInterface.AddNPCExtraVisual("baldi_main1", "baldi");
            EditorInterface.AddNPCExtraVisual("baldi_main2", "baldi");
            EditorInterface.AddNPCExtraVisual("baldi_main3", "baldi");
            EditorInterface.AddNPCExtraVisual("baldi_main4", "baldi");
            EditorInterface.AddNPCExtraVisual("baldi_main5", "baldi");
            EditorInterface.AddNPCExtraVisual("baldi_fast", "baldi");
            // regions stuff

            // frankly i need to move this to its own thing and store it in asset manager or something as a template
            GameObject genericPlaneVisual = new GameObject("genericPlaneVisual");
            GameObject genericPlaneVisualVisual = CreateQuad("Visual", null, Vector3.zero, Vector3.zero);
            genericPlaneVisualVisual.transform.forward = Vector3.down;
            genericPlaneVisualVisual.transform.SetParent(genericPlaneVisual.transform, true);
            genericPlaneVisual.AddComponent<BoxCollider>().size = new Vector3(10f, 0.025f, 10f);
            genericPlaneVisual.layer = editorInteractableLayer;
            EditorRendererContainer genericPlaneRenderContainer = genericPlaneVisual.AddComponent<EditorRendererContainer>();
            genericPlaneRenderContainer.AddRenderer(genericPlaneVisualVisual.GetComponent<MeshRenderer>(), "white");
            genericPlaneVisual.AddComponent<EditorDeletableObject>().renderContainer = genericPlaneRenderContainer;

            GameObject regionVisualBase = GameObject.Instantiate(genericPlaneVisual, MTM101BaldiDevAPI.prefabTransform);
            regionVisualBase.name = "RegionVisual";
            Material regionMat = new Material(potentialDoorMat);
            regionMat.name = "RegionMat";
            regionVisualBase.GetComponentInChildren<MeshRenderer>().material = regionMat;
            RegionLocation.regionTextures.Add(1, AssetLoader.TextureFromMod(this, "Editor", "Region1.png"));
            RegionLocation.regionTextures.Add(2, AssetLoader.TextureFromMod(this, "Editor", "Region2.png"));
            RegionLocation.regionTextures.Add(3, AssetLoader.TextureFromMod(this, "Editor", "Region3.png"));
            RegionLocation.regionTextures.Add(4, AssetLoader.TextureFromMod(this, "Editor", "Region4.png"));
            genericStructureDisplays.Add("region", regionVisualBase);
            structureTypes.Add("region", typeof(RegionStructureLocation));

            // region doors

            for (int i = 1; i <= 4; i++)
            {
                GameObject regionLockdownVisual = EditorInterface.AddStructureGenericVisual("regionlockdowndoor_" + i, LevelLoaderPlugin.Instance.structureAliases["regionlockdowndoors"].prefabAliases["regionlockdowndoor_" + i].gameObject);
                regionLockdownVisual.transform.Find("LockdownDoor_Model").transform.position += Vector3.down * 10f;
                MeshRenderer regionLockdownRenderer = regionLockdownVisual.GetComponentInChildren<MeshRenderer>();
                Material[] regionMats = regionLockdownRenderer.materials;
                regionMats[2].SetMainTexture(AssetLoader.TextureFromMod(this, "Editor", "RegionLockdownTexture" + i + ".png")); // do this here as we only want to change the in-editor appearence
            }

            // teleporters
            GameObject teleporterButtonEditorVisual = EditorInterface.CloneToPrefabStripMonoBehaviors(editorButtonPanel.gameObject);
            teleporterButtonEditorVisual.name = teleporterButtonEditorVisual.name.Replace("_Stripped", "_GenericStructureVisual");
            teleporterButtonEditorVisual.layer = editorInteractableLayer;
            Collider[] teleporterButtonEditorColliders = teleporterButtonEditorVisual.GetComponentsInChildren<Collider>();
            for (int i = (teleporterButtonEditorColliders.Length - 1); i >= 0; i--)
            {
                Destroy(teleporterButtonEditorColliders[i]);
            }
            BoxCollider teleporterButtonEditorCollider = teleporterButtonEditorVisual.AddComponent<BoxCollider>();
            teleporterButtonEditorCollider.size = new Vector3(11f, 9f, 7f);
            teleporterButtonEditorCollider.center = new Vector3(0f, 4.5f, 1.5f);
            teleporterButtonEditorVisual.AddComponent<EditorRendererContainer>().AddRendererRange(teleporterButtonEditorVisual.GetComponentsInChildren<Renderer>(), "white");
            teleporterButtonEditorCollider.gameObject.AddComponent<EditorDeletableObject>().renderContainer = teleporterButtonEditorVisual.GetComponent<EditorRendererContainer>();
            MovableObjectInteraction editorTeleporterButtonMove = teleporterButtonEditorCollider.gameObject.AddComponent<MovableObjectInteraction>();
            editorTeleporterButtonMove.allowedAxis = MoveAxis.Horizontal;
            editorTeleporterButtonMove.allowedRotations = RotateAxis.Flat;
            genericStructureDisplays.Add("teleporter_buttons", teleporterButtonEditorVisual);
            GameObject teleporterMachineEditorVisual = EditorInterface.AddStructureGenericVisual("teleporter_machine", teleporterMachine.gameObject);
            MovableObjectInteraction editorTeleporterMove = teleporterMachineEditorVisual.gameObject.AddComponent<MovableObjectInteraction>();
            editorTeleporterMove.allowedAxis = MoveAxis.Horizontal;
            editorTeleporterMove.allowedRotations = RotateAxis.Flat;
            Destroy(teleporterMachineEditorVisual.transform.Find("DoorCollider").gameObject);
            CapsuleCollider teleporterMachineEditorCollider = teleporterMachineEditorVisual.GetComponent<CapsuleCollider>();
            teleporterMachineEditorCollider.isTrigger = false;
            teleporterMachineEditorCollider.center = Vector3.up * 5f;
            teleporterMachineEditorCollider.height = 10f;
            teleporterMachineEditorCollider.radius = 5f;

            structureTypes.Add("teleporters", typeof(TeleporterStructureLocation));

            // rooms
            EditorInterface.AddRoomVisualManager<OutsideRoomVisualManager>("outside");

            yield return "Configuring Misc...";

            selectableTextures.Add("HallFloor");
            selectableTextures.Add("Wall");
            selectableTextures.Add("Ceiling");
            selectableTextures.Add("BlueCarpet");
            selectableTextures.Add("WallWithMolding");
            selectableTextures.Add("TileFloor");
            selectableTextures.Add("ElevatorFloor");
            selectableTextures.Add("ElevatorBack");
            selectableTextures.Add("ElevatorCeiling");
            selectableTextures.Add("PlasticTable");
            selectableTextures.Add("Grass");
            selectableTextures.Add("Fence");
            selectableTextures.Add("None");
            selectableTextures.Add("BasicFloor");
            selectableTextures.Add("JohnnyWall");
            selectableTextures.Add("PlaceholderFloor");
            selectableTextures.Add("PlaceholderWall");
            selectableTextures.Add("PlaceholderCeiling");
            selectableTextures.Add("SaloonWall");
            selectableTextures.Add("MaintenanceFloor");
            selectableTextures.Add("RedBrickWall");
            selectableTextures.Add("FactoryCeiling");
            selectableTextures.Add("LabFloor");
            selectableTextures.Add("LabWall");
            selectableTextures.Add("LabCeiling");
            selectableTextures.Add("Ground2");
            selectableTextures.Add("DiamondPlateFloor");
            selectableTextures.Add("Vent");
            selectableTextures.Add("Corn");
            selectableTextures.Add("Black");

            selectableStickers.Add("lingering_hiding");
            selectableStickers.Add("baldi_praise");
            selectableStickers.Add("stamina");
            selectableStickers.Add("elevator");
            selectableStickers.Add("time_extension");
            selectableStickers.Add("stealth");
            selectableStickers.Add("inventory_slot");
            selectableStickers.Add("silence");
            selectableStickers.Add("reach");
            selectableStickers.Add("map_range");
            selectableStickers.Add("door_stop");
            selectableStickers.Add("ytp_multiplier");
            selectableStickers.Add("baldi_countdown");
            selectableStickers.Add("distance_bonus");
            selectableStickers.Add("sticker_bonus");
            selectableStickers.Add("time_bonus");
            selectableStickers.Add("exploration_bonus");

            selectableShopItems.Add("quarter");
            selectableShopItems.Add("keys");
            selectableShopItems.Add("zesty");
            selectableShopItems.Add("whistle");
            selectableShopItems.Add("teleporter");
            selectableShopItems.Add("dietbsoda");
            selectableShopItems.Add("bsoda");
            selectableShopItems.Add("boots");
            selectableShopItems.Add("clock");
            selectableShopItems.Add("dirtychalk");
            selectableShopItems.Add("grapple");
            selectableShopItems.Add("nosquee");
            selectableShopItems.Add("nametag");
            selectableShopItems.Add("tape");
            selectableShopItems.Add("scissors");
            selectableShopItems.Add("apple");
            selectableShopItems.Add("swinglock");
            selectableShopItems.Add("portalposter");
            selectableShopItems.Add("banana");
            selectableShopItems.Add("inviselixer");
            selectableShopItems.Add("reachextend");

            selectableGeneratorItems.AddRange(selectableShopItems);
            selectableGeneratorItems.Add("points25");
            selectableGeneratorItems.Add("points50");
            selectableGeneratorItems.Add("points100");
            selectableGeneratorItems.Add("points250");
            selectableGeneratorItems.Add("buspass");

            premadeRoomDoors.Add("johnny_store", "autodoor");

            npcPropertyTypes.Add("playtime", new NPCPropertyPage()
            {
                pageType = typeof(PlaytimePropExchangeHandler),
                npcPropertiesType = typeof(PlaytimeProperties),
                pagePath = Path.Combine(AssetLoader.GetModPath(LevelStudioPlugin.Instance), "Data", "UI", "NPCSettings", "Playtime.json")
            });
            npcPropertyTypes.Add("pomp", new NPCPropertyPage()
            {
                pageType = typeof(PompPropExchangeHandler),
                npcPropertiesType = typeof(PompProperties),
                pagePath = Path.Combine(AssetLoader.GetModPath(LevelStudioPlugin.Instance), "Data", "UI", "NPCSettings", "Pomp.json")
            });
            npcPropertyTypes.Add("sweep", new NPCPropertyPage()
            {
                pageType = typeof(GottaSweepPropExchangeHandler),
                npcPropertiesType = typeof(GottaSweepProperties),
                pagePath = Path.Combine(AssetLoader.GetModPath(LevelStudioPlugin.Instance), "Data", "UI", "NPCSettings", "GottaSweep.json")
            });
            npcPropertyTypes.Add("bully", new NPCPropertyPage()
            {
                pageType = typeof(BullyPropExchangeHandler),
                npcPropertiesType = typeof(BullyProperties),
                pagePath = Path.Combine(AssetLoader.GetModPath(LevelStudioPlugin.Instance), "Data", "UI", "NPCSettings", "Bully.json")
            });
            npcPropertyTypes.Add("principal", new NPCPropertyPage()
            {
                pageType = typeof(PrincipalPropExchangeHandler),
                npcPropertiesType = typeof(PrincipalProperties),
                pagePath = Path.Combine(AssetLoader.GetModPath(LevelStudioPlugin.Instance), "Data", "UI", "NPCSettings", "Principal.json")
            });
            npcPropertyTypes.Add("chalkface", new NPCPropertyPage()
            {
                pageType = typeof(ChalklesPropExchangeHandler),
                npcPropertiesType = typeof(ChalklesProperties),
                pagePath = Path.Combine(AssetLoader.GetModPath(LevelStudioPlugin.Instance), "Data", "UI", "NPCSettings", "Chalkles.json")
            });

            PrincipalProperties.timeSounds.Add(15, sounds["PRI_15"]);
            PrincipalProperties.timeSounds.Add(20, sounds["PRI_20"]);
            PrincipalProperties.timeSounds.Add(25, sounds["PRI_25"]);
            PrincipalProperties.timeSounds.Add(30, sounds["PRI_30"]);
            PrincipalProperties.timeSounds.Add(35, sounds["PRI_35"]);
            PrincipalProperties.timeSounds.Add(40, sounds["PRI_40"]);
            PrincipalProperties.timeSounds.Add(45, sounds["PRI_45"]);
            PrincipalProperties.timeSounds.Add(50, sounds["PRI_50"]);
            PrincipalProperties.timeSounds.Add(55, sounds["PRI_55"]);
            PrincipalProperties.timeSounds.Add(60, sounds["PRI_60"]);
            PrincipalProperties.timeSounds.Add(99, sounds["PRI_99"]);

            npcPropertyTypes.Add("baldi", new NPCPropertyPage()
            {
                pageType = typeof(BaldiPropExchangeHandler),
                npcPropertiesType = typeof(BaldiProperties),
                pagePath = Path.Combine(AssetLoader.GetModPath(LevelStudioPlugin.Instance), "Data", "UI", "NPCSettings", "Baldi.json")
            });

            FieldTripObject[] vanillaTrips = Resources.FindObjectsOfTypeAll<FieldTripObject>().Where(x => x.GetInstanceID() >= 0).ToArray();
            fieldTrips.Add("none", null);
            fieldTrips.Add("camping", vanillaTrips.First(x => x.name == "CampTrip"));

            selectableFieldTrips.Add("none");
            selectableFieldTrips.Add("camping");

            lifeModes.Add("normal", new LifeModeData(LifeMode.Normal));
            lifeModes.Add("arcade", new LifeModeData(LifeMode.Arcade));
            lifeModes.Add("strict", new LifeModeData(LifeMode.Intense, null, 0));
            selectableLifeModes.Add("normal");
            selectableLifeModes.Add("arcade");
            selectableLifeModes.Add("strict");

            yield return "Setting up GameManagers...";

            SoundObject balAllBooks = ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(this, "Sounds", "Ingame", "BAL_AllNotebooks_Generic.wav"), "Vfx_BAL_Tutorial_AllNotebooks_0", SoundType.Voice, Color.green);
            balAllBooks.additionalKeys = new SubtitleTimedKey[]
            {
                new SubtitleTimedKey()
                {
                    time=5.5f,
                    key="Vfx_BAL_AllNotebooks_3"
                },
                new SubtitleTimedKey()
                {
                    time=9f,
                    key="Vfx_BAL_AllNotebooks_4"
                },
                new SubtitleTimedKey()
                {
                    time=15.5f,
                    key="Vfx_BAL_AllNotebooks_5"
                }
            };

            EditorMainGameManager emg = new MainGameManagerBuilder<EditorMainGameManager>()
                .SetAllNotebooksSound(balAllBooks)
                .SetHappyBaldi(Resources.FindObjectsOfTypeAll<HappyBaldi>().First(x => x.name == "HappyBaldi" && x.GetInstanceID() >= 0 && (x.transform.parent == null)))
                .SetObjectName("EditorMainGameManager")
                .SetLevelNumber(99)
                .Build();

            assetMan.Add<BaseGameManager>("EditorMainGameManager", emg);

            EndlessGameManager endlessTemplate = Resources.FindObjectsOfTypeAll<EndlessGameManager>().First(x => x.GetInstanceID() >= 0 && x.name == "EndlessGameManager");

            EditorEndlessGameManager eemg = GameObject.Instantiate<EndlessGameManager>(endlessTemplate, MTM101BaldiDevAPI.prefabTransform).gameObject.SwapComponent<EndlessGameManager, EditorEndlessGameManager>();
            eemg.name = "EditorEndlessGameManager";
            eemg.continueButton = eemg.transform.Find("Score").Find("ContinueButton").GetComponent<StandardMenuButton>();
            assetMan.Add<EditorEndlessGameManager>("EditorEndlessGameManager", eemg);
            // TODO: give EditorEndlessGameManager a reference to the continue button so it can manually override OnPress.

            yield return "Setting up Editor Controller...";
            GameObject editorControllerObject = new GameObject("StandardEditorController");
            editorControllerObject.ConvertToPrefab(true);
            Canvas editorCanvas = UIHelpers.CreateBlankUIScreen("EditorCanvas", true, false);
            editorCanvas.transform.SetParent(editorControllerObject.transform, false);
            editorCanvas.gameObject.SetActive(true);
            editorCanvas.referencePixelsPerUnit = 100f;
            editorCanvas.gameObject.AddComponent<PlaneDistance>();
            editorCanvas.renderMode = RenderMode.ScreenSpaceCamera;

            GameObject spawnPointVisual = new GameObject("SpawnpointVisual");
            GameObject spawnPointVisualVisual = CreateQuad("Visual", spawnpointMat, Vector3.zero, Vector3.zero);
            spawnPointVisualVisual.transform.forward = Vector3.down;
            spawnPointVisualVisual.transform.SetParent(spawnPointVisual.transform, true);
            spawnPointVisual.ConvertToPrefab(true);
            spawnPointVisual.AddComponent<BoxCollider>().size = new Vector3(10f, 0.025f, 10f);
            spawnPointVisual.layer = editorInteractableLayer;
            SpawnpointMoverAndVisualizerScript sm = spawnPointVisual.AddComponent<SpawnpointMoverAndVisualizerScript>();

            sm.actualTransform = new GameObject("SpawnDummy").transform;
            sm.actualTransform.SetParent(sm.transform);

            // set up tooltips
            RectTransform tooltipBase = workerCgm.pauseScreen.transform.Find("Options").Find("TooltipBase").GetComponent<RectTransform>();
            RectTransform editorTooltip = GameObject.Instantiate<RectTransform>(tooltipBase, editorCanvas.transform);
            editorTooltip.name = "TooltipBase";
            editorTooltip.anchoredPosition = Vector2.zero;
            TooltipController toolTipController = editorCanvas.gameObject.AddComponent<TooltipController>();
            toolTipController.ReflectionSetVariable("tooltipBgRect", editorTooltip.transform.Find("Tooltip").Find("BG").GetComponent<RectTransform>());
            toolTipController.ReflectionSetVariable("tooltipTmp", editorTooltip.transform.Find("Tooltip").Find("Tmp").GetComponent<TextMeshProUGUI>());
            toolTipController.ReflectionSetVariable("tooltipRect", editorTooltip.transform.Find("Tooltip").GetComponent<RectTransform>());

            EnvironmentController ecPrefab = GameObject.Instantiate<EnvironmentController>(Resources.FindObjectsOfTypeAll<EnvironmentController>().First(x => x.GetInstanceID() >= 0), MTM101BaldiDevAPI.prefabTransform);
            ecPrefab.name = "WorkerEnvironmentController";
            Tile newTilePrefab = GameObject.Instantiate<Tile>(Resources.FindObjectsOfTypeAll<Tile>().First(x => x.GetInstanceID() >= 0), MTM101BaldiDevAPI.prefabTransform);
            newTilePrefab.name = "EditorTile";
            newTilePrefab.MeshRenderer.material = assetMan.Get<Material>("tileAlpha");
            ecPrefab.ReflectionSetVariable("tilePre", newTilePrefab);

            EditorCursorController ourCursorController = GameObject.Instantiate<CursorController>(((AssetManager)MTM101BaldiDevAPI.Instance.ReflectionGetVariable("AssetMan")).Get<CursorController>("cursorController"), MTM101BaldiDevAPI.prefabTransform).gameObject.SwapComponent<CursorController, EditorCursorController>();
            ourCursorController.name = "EditorCursorOrigin";
            Image imageClone = GameObject.Instantiate<Image>(ourCursorController.transform.Find("Cursor").Find("Image").GetComponent<Image>(), ourCursorController.transform.Find("Cursor"));
            imageClone.name = "Icon";
            imageClone.rectTransform.anchoredPosition = new Vector2(0f, 0f);
            imageClone.transform.SetAsFirstSibling();
            imageClone.enabled = false;
            imageClone.rectTransform.sizeDelta = new Vector2(32f, 32f);
            ourCursorController.toolIcon = imageClone;

            UIHelpers.AddCursorInitiatorToCanvas(editorCanvas, new Vector2(480f, 360f), ourCursorController).useRawPosition = true;
            EditorController standardEditorController = editorControllerObject.AddComponent<EditorController>();
            standardEditorController.ReflectionSetVariable("destroyOnLoad", true);
            standardEditorController.cameraPrefab = assetMan.Get<GameCamera>("gameCam");
            standardEditorController.canvas = editorCanvas;
            standardEditorController.selectorPrefab = selector;
            standardEditorController.gridManagerPrefab = gridManager;
            standardEditorController.ecPrefab = ecPrefab;
            standardEditorController.cgmPrefab = workerCgm;
            standardEditorController.tooltipController = toolTipController;
            standardEditorController.tooltipBase = editorTooltip;
            standardEditorController.baseGameManagerPrefab = emg;
            // TODO: for tutorial, add another audMan with captions enabled so we can do Baldi dialogue as captions already work!
            standardEditorController.audMan = standardEditorController.gameObject.AddComponent<AudioManager>();
            standardEditorController.audMan.positional = false;
            standardEditorController.audMan.ReflectionSetVariable("disableSubtitles", true);
            standardEditorController.audMan.audioDevice = standardEditorController.gameObject.AddComponent<AudioSource>();

            standardEditorController.loopingAudMan = standardEditorController.gameObject.AddComponent<AudioManager>();
            standardEditorController.loopingAudMan.positional = false;
            standardEditorController.loopingAudMan.ReflectionSetVariable("disableSubtitles", true);
            standardEditorController.loopingAudMan.audioDevice = standardEditorController.gameObject.AddComponent<AudioSource>();
            standardEditorController.loopingAudMan.maintainLoop = true;
            standardEditorController.loopingAudMan.loop = true;
            // quick pause to create the gameloader prefab
            GameObject gameLoaderPreObject = new GameObject("EditorGameLoader");
            gameLoaderPreObject.ConvertToPrefab(true);
            GameLoader gameLoaderPre = gameLoaderPreObject.AddComponent<GameLoader>();
            gameLoaderPre.cgmPre = Resources.FindObjectsOfTypeAll<CoreGameManager>().First(x => x.name == "CoreGameManager" && x.GetInstanceID() >= 0);
            assetMan.Add<GameLoader>("gameLoaderPrefab", gameLoaderPre);
            assetMan.Add<ElevatorScreen>("elevatorScreenPrefab", Resources.FindObjectsOfTypeAll<ElevatorScreen>().First(x => x.GetInstanceID() >= 0 && x.transform.parent == null));
            assetMan.Add<EditorPlayModeManager>("playModeManager", playModeManager);
            standardEditorController.gameObject.AddComponent<BillboardManager>();

            standardEditorController.spawnpointVisualPrefab = sm;

            assetMan.Add<EditorController>("MainEditorController", standardEditorController);

            yield return "Setting up misc editor stuff...";

            GameObject potentialDoorVisual = GameObject.Instantiate(genericPlaneVisual, MTM101BaldiDevAPI.prefabTransform);
            potentialDoorVisual.name = "PotentialDoorPrefab";
            potentialDoorVisual.GetComponentInChildren<MeshRenderer>().material = potentialDoorMat;
            genericMarkerDisplays.Add("potentialdoor", potentialDoorVisual);

            GameObject forcedDoorVisual = GameObject.Instantiate(genericPlaneVisual, MTM101BaldiDevAPI.prefabTransform);
            forcedDoorVisual.name = "ForcedDoorPrefab";
            forcedDoorVisual.GetComponentInChildren<MeshRenderer>().material = forcedDoorMat;
            genericMarkerDisplays.Add("forceddoor", forcedDoorVisual);

            GameObject entityUnsafePrefab = GameObject.Instantiate(genericPlaneVisual, MTM101BaldiDevAPI.prefabTransform);
            entityUnsafePrefab.name = "UnsafeEntityCellPrefab";
            entityUnsafePrefab.GetComponentInChildren<MeshRenderer>().material = forcedEntityUnsafeMat;
            genericMarkerDisplays.Add("entityunsafe", entityUnsafePrefab);

            GameObject eventUnsafePrefab = GameObject.Instantiate(genericPlaneVisual, MTM101BaldiDevAPI.prefabTransform);
            eventUnsafePrefab.name = "UnsafeEventCellPrefab";
            eventUnsafePrefab.GetComponentInChildren<MeshRenderer>().material = forcedEventUnsafeMat;
            genericMarkerDisplays.Add("eventunsafe", eventUnsafePrefab);

            GameObject hiddenCellPrefab = GameObject.Instantiate(genericPlaneVisual, MTM101BaldiDevAPI.prefabTransform);
            hiddenCellPrefab.name = "HiddenCellPrefab";
            hiddenCellPrefab.GetComponentInChildren<MeshRenderer>().material = hiddenCellMat;
            genericMarkerDisplays.Add("hidden", hiddenCellPrefab);

            GameObject excludedCellPrefab = GameObject.Instantiate(genericPlaneVisual, MTM101BaldiDevAPI.prefabTransform);
            excludedCellPrefab.name = "ExcludedCellPrefab";
            excludedCellPrefab.GetComponentInChildren<MeshRenderer>().material = excludedCellMat;
            genericMarkerDisplays.Add("excluderoomgroup", excludedCellPrefab);

            markerTypes.Add("potentialdoor", typeof(PotentialDoorLocation));
            markerTypes.Add("forceddoor", typeof(ForcedDoorLocation));
            markerTypes.Add("lightspot", typeof(RoomLightLocation));
            markerTypes.Add("entityunsafe", typeof(EntityUnsafeCellLocation));
            markerTypes.Add("eventunsafe", typeof(EventUnsafeCellLocation));
            markerTypes.Add("hidden", typeof(HiddenCellMarker));
            markerTypes.Add("excluderoomgroup", typeof(ExcludedCellMarker));

            structureTypes.Add("technical_potentialdoor", typeof(LegacyRoomTechnicalStructure));
            structureTypes.Add("technical_forceddoor", typeof(LegacyRoomTechnicalStructure));
            structureTypes.Add("technical_nosafe", typeof(LegacyRoomTechnicalStructure));
            structureTypes.Add("technical_lightspot", typeof(LegacyRoomTechnicalStructure));

            GameObject technicalLightVisual = GameObject.Instantiate(lightDisplayObject, MTM101BaldiDevAPI.prefabTransform);
            technicalLightVisual.name = "TechnicalLightVisual";
            DestroyImmediate(technicalLightVisual.GetComponentInChildren<SettingsComponent>());
            technicalLightVisual.GetComponentInChildren<SpriteRenderer>().sprite = AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 32f, "Editor", "LightbulbRoom.png");
            genericMarkerDisplays.Add("lightspot", technicalLightVisual);

            // okay we're done with this
            Destroy(genericPlaneVisual);

            // markers
            GameObject matchBalloonVisual = EditorInterface.AddMarkerGenericVisual("matchballoon", Resources.FindObjectsOfTypeAll<MatchActivityBalloon>().First(x => x.name == "MatchBalloon_0" && x.GetInstanceID() >= 0).gameObject);
            MovableObjectInteraction matchBalloonMove = matchBalloonVisual.AddComponent<MovableObjectInteraction>();
            matchBalloonMove.allowedRotations = RotateAxis.None;
            matchBalloonMove.allowedAxis = MoveAxis.Horizontal;
            GameObject matchBalloonIngame = new GameObject("EditorMatchBalloonMarker");
            matchBalloonIngame.ConvertToPrefab(true);
            LevelLoaderPlugin.Instance.basicObjects.Add("matchballoon", matchBalloonIngame);
            markerTypes.Add("matchballoon", typeof(MatchBalloonMarker));

            yield return "Setting up UI assets...";

            uiAssetMan.Add<Sprite>("BackArrow_0", allVanillaSprites.First(x => x.name == "BackArrow_0"));
            uiAssetMan.Add<Sprite>("BackArrow_1", allVanillaSprites.First(x => x.name == "BackArrow_1"));
            uiAssetMan.Add<Sprite>("ItemSlot_0", allVanillaSprites.First(x => x.name == "ItemSlot_Dynamic_0"));
            uiAssetMan.Add<Sprite>("ItemSlot_1", allVanillaSprites.First(x => x.name == "ItemSlot_Dynamic_1"));
            uiAssetMan.Add<Sprite>("ItemSlot_2", allVanillaSprites.First(x => x.name == "ItemSlot_Dynamic_2"));
            uiAssetMan.Add<Sprite>("QuestionMark0", allVanillaSprites.First(x => x.name == "QMark_Sheet_0"));
            uiAssetMan.Add<Sprite>("QuestionMark1", allVanillaSprites.First(x => x.name == "QMark_Sheet_1"));
            uiAssetMan.Add<Sprite>("ChalkBoardStandard", allVanillaSprites.First(x => x.name == "ChalkBoardStandard"));
            uiAssetMan.Add<Sprite>("BackArrow_0", allVanillaSprites.First(x => x.name == "BackArrow_0"));
            uiAssetMan.Add<Sprite>("MenuArrowLeft", allVanillaSprites.First(x => x.name == "MenuArrowSheet_2"));
            uiAssetMan.Add<Sprite>("MenuArrowLeftHigh", allVanillaSprites.First(x => x.name == "MenuArrowSheet_0"));
            uiAssetMan.Add<Sprite>("MenuArrowRight", allVanillaSprites.Where(x => x.name == "MenuArrowSheet_3").First());
            uiAssetMan.Add<Sprite>("MenuArrowRightHigh", allVanillaSprites.First(x => x.name == "MenuArrowSheet_1"));
            uiAssetMan.Add<Sprite>("OptionsClipboard", allVanillaSprites.First(x => x.name == "OptionsClipboard"));
            uiAssetMan.Add<Sprite>("Check", allVanillaSprites.First(x => x.name == "YCTP_IndicatorsSheet_0"));
            uiAssetMan.Add<Sprite>("CheckBox", allVanillaSprites.First(x => x.name == "CheckBox"));

            uiAssetMan.Add<Sprite>("Segment0", allVanillaSprites.First(x => x.name == "Segment_Sheet_0"));
            uiAssetMan.Add<Sprite>("Segment1", allVanillaSprites.First(x => x.name == "Segment_Sheet_1"));
            uiAssetMan.Add<Sprite>("Segment2", allVanillaSprites.First(x => x.name == "Segment_Sheet_2"));
            uiAssetMan.Add<Sprite>("Segment3", allVanillaSprites.First(x => x.name == "Segment_Sheet_3"));
            uiAssetMan.Add<Sprite>("Segment4", allVanillaSprites.First(x => x.name == "Segment_Sheet_4"));
            uiAssetMan.Add<Sprite>("Segment5", allVanillaSprites.First(x => x.name == "Segment_Sheet_5"));
            uiAssetMan.Add<Sprite>("Segment6", allVanillaSprites.First(x => x.name == "Segment_Sheet_6"));
            uiAssetMan.Add<Sprite>("Segment7", allVanillaSprites.First(x => x.name == "Segment_Sheet_7"));
            uiAssetMan.Add<Sprite>("Segment8", allVanillaSprites.First(x => x.name == "Segment_Sheet_8"));
            uiAssetMan.Add<Sprite>("Segment9", allVanillaSprites.First(x => x.name == "Segment_Sheet_9"));
            uiAssetMan.Add<Sprite>("SegmentD", allVanillaSprites.First(x => x.name == "Segment_Sheet_10"));
            uiAssetMan.Add<Sprite>("Baldi_Talk_Standing_Sheet_0", allVanillaSprites.First(x => x.name == "Baldi_Talk_Standing_Sheet_0"));
            uiAssetMan.Add<Sprite>("BaldiSpeaksPoster", AssetLoader.SpriteFromTexture2D(baldiSaysTexture, 1f));
            uiAssetMan.Add<Sprite>("chk_blank", AssetLoader.SpriteFromTexture2D(chalkTexture, 1f));
            uiAssetMan.Add<Sprite>("BulletinBoard_Blank", AssetLoader.SpriteFromTexture2D(bulletinTexture, 1f));
            uiAssetMan.Add<Sprite>("OpenFolderIcon", assetMan.Get<Sprite>("OpenFolderIcon"));
            uiAssetMan.Add<Sprite>("OpenFolderIconHover", assetMan.Get<Sprite>("OpenFolderIconHover"));

            UIBuilder.elementBuilders.Add("image", new ImageBuilder());
            UIBuilder.elementBuilders.Add("imageButton", new ButtonBuilder());
            UIBuilder.elementBuilders.Add("playlevelbutton", new EditorPlayLevelButtonBuilder());
            UIBuilder.elementBuilders.Add("hotslot", new HotSlotBuilder());
            UIBuilder.elementBuilders.Add("hotslottoolbox", new HotSlotToolboxBuilder());
            UIBuilder.elementBuilders.Add("blocker", new BlockerBuilder());
            UIBuilder.elementBuilders.Add("text", new TextBuilder());
            UIBuilder.elementBuilders.Add("dragdetect", new DragDetectorBuilder());
            UIBuilder.elementBuilders.Add("textbox", new TextBoxBuilder());
            UIBuilder.elementBuilders.Add("textbutton", new TextButtonBuilder());
            UIBuilder.elementBuilders.Add("rawimage", new RawImageBuilder());
            UIBuilder.elementBuilders.Add("rawimagebutton", new RawImageButtonBuilder());
            UIBuilder.elementBuilders.Add("segment", new DigitalNumberBuilder());
            UIBuilder.elementBuilders.Add("checkbox", new CheckboxBuilder());
            UIBuilder.elementBuilders.Add("colorpicker", new ColorPickerBuilder());
            SpritesFromPath(Path.Combine(AssetLoader.GetModPath(this), "UI", "Editor"), "");
            assetMan.Add("SaveButton", uiAssetMan.Get<Sprite>("SaveButton"));
            assetMan.Add("SaveButtonHover", uiAssetMan.Get<Sprite>("SaveButtonHover"));
            assetMan.Add("LoadButton", uiAssetMan.Get<Sprite>("LoadButton"));
            assetMan.Add("LoadButtonHover", uiAssetMan.Get<Sprite>("LoadButtonHover"));
            assetMan.Add("ExportButton", uiAssetMan.Get<Sprite>("ExportButton"));
            assetMan.Add("ExportButtonHover", uiAssetMan.Get<Sprite>("ExportButtonHover"));

            string[] eventSpritesToPrepare = new string[]
            {
                "fog",
                "flood",
                "brokenruler",
                "party",
                "mysteryroom",
                "testprocedure",
                "gravitychaos",
                "studentshuffle",
                "balderdash"
            };

            for (int i = 0; i < eventSpritesToPrepare.Length; i++)
            {
                eventSprites.Add(eventSpritesToPrepare[i], uiAssetMan.Get<Sprite>("RandomEvents/" + eventSpritesToPrepare[i]));
            }

            string[] stickerSpritesToPrepare = new string[]
            {
                "lingering_hiding",
                "baldi_praise",
                "stamina",
                "elevator",
                "time_extension",
                "stealth",
                "inventory_slot",
                "silence",
                "reach",
                "map_range",
                "door_stop",
                "ytp_multiplier",
                "baldi_countdown",
                "distance_bonus",
                "sticker_bonus",
                "exploration_bonus",
                "time_bonus"
            };

            for (int i = 0; i < stickerSpritesToPrepare.Length; i++)
            {
                stickerSprites.Add(stickerSpritesToPrepare[i], uiAssetMan.Get<Sprite>("Stickers/" + stickerSpritesToPrepare[i]));
            }

            skyboxSprites.Add("default", uiAssetMan.Get<Sprite>("Skyboxes/default"));
            skyboxSprites.Add("daystandard", uiAssetMan.Get<Sprite>("Skyboxes/daystandard"));
            skyboxSprites.Add("twilight", uiAssetMan.Get<Sprite>("Skyboxes/twilight"));
            skyboxSprites.Add("void", uiAssetMan.Get<Sprite>("Skyboxes/void"));
            skyboxSprites.Add("import_custom", uiAssetMan.Get<Sprite>("Skyboxes/import_custom"));

            selectableSkyboxes.Add("daystandard");
            selectableSkyboxes.Add("twilight");
            selectableSkyboxes.Add("void");
            selectableSkyboxes.Add("default");
        }

        void SpritesFromPath(string path, string prefix)
        {
            string[] paths = Directory.GetFiles(path, "*.png");
            for (int i = 0; i < paths.Length; i++)
            {
                Texture2D texture = AssetLoader.TextureFromFile(paths[i]);
                uiAssetMan.Add<Sprite>(prefix + texture.name, AssetLoader.SpriteFromTexture2D(texture, 1f));
            }
            string[] subDirectories = Directory.GetDirectories(path);
            for (int i = 0; i < subDirectories.Length; i++)
            {
                SpritesFromPath(subDirectories[i], prefix + new DirectoryInfo(subDirectories[i]).Name + "/");
            }
        }

        public static GameObject CreateQuad(string name, Material mat, Vector3 position, Vector3 rotation)
        {
            GameObject newQuad = new GameObject(name);
            newQuad.gameObject.AddComponent<MeshFilter>().mesh = Instance.assetMan.Get<Mesh>("Quad");
            newQuad.AddComponent<MeshRenderer>().material = mat;
            newQuad.transform.position = position;
            newQuad.transform.eulerAngles = rotation;
            newQuad.transform.localScale *= 10f;
            return newQuad;
        }

        IEnumerator LoadAssets()
        {
            yield return 4;
            yield return "Creating solid color lightmaps...";
            if (LevelLoaderPlugin.Instance.Info.Metadata.Version < expectedLoaderVersion)
            {
                Exception e = new Exception("Loader is out of date! Expected: " + expectedLoaderVersion.ToString() + "!");
                MTM101BaldiDevAPI.CauseCrash(Info, e);
                throw e;
            }
            lightmaps.Add("none", Resources.FindObjectsOfTypeAll<Texture2D>().First(x => x.GetInstanceID() >= 0 && x.name == "LightMap"));
            AddSolidColorLightmap("white", Color.white);
            AddSolidColorLightmap("gray", Color.white / 3f);
            AddSolidColorLightmap("yellow", Color.yellow);
            AddSolidColorLightmap("red", Color.red);
            AddSolidColorLightmap("green", Color.green);
            AddSolidColorLightmap("light_green", Color.Lerp(Color.green,Color.white,0.65f));
            AddSolidColorLightmap("light_yellow", Color.Lerp(Color.yellow, Color.white, 0.65f));
            AddSolidColorLightmap("blue", Color.blue);
            yield return "Loading title assets...";
            assetMan.Add<Sprite>("EditorButton", AssetLoader.SpriteFromTexture2D(AssetLoader.TextureFromMod(this, "UI", "TitleScreen", "EditorButton.png"), 1f));
            assetMan.Add<Sprite>("EditorButtonGlow", AssetLoader.SpriteFromTexture2D(AssetLoader.TextureFromMod(this, "UI", "TitleScreen", "EditorButtonGlow.png"), 1f));
            assetMan.Add<Sprite>("ChalkBackground", AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "UI", "TitleScreen", "ChalkWMath480_256c.png"));
            assetMan.Add<Sprite>("MPlayButton", AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "UI", "TitleScreen", "MPlayButton.png"));
            assetMan.Add<Sprite>("MPlayButtonHover", AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "UI", "TitleScreen", "MPlayButtonHover.png"));
            assetMan.Add<Sprite>("MDiscardButton", AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "UI", "TitleScreen", "MDiscardButton.png"));
            assetMan.Add<Sprite>("MDiscardButtonHover", AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "UI", "TitleScreen", "MDiscardButtonHover.png"));
            assetMan.Add<Sprite>("SettingsButton", AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "UI", "TitleScreen", "SettingsButton.png"));
            assetMan.Add<Sprite>("SettingsButtonHover", AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "UI", "TitleScreen", "SettingsButtonHover.png"));
            assetMan.Add<Sprite>("PlayLevelBorder", AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "UI", "TitleScreen", "PlayLevelBorder.png"));
            assetMan.Add<Sprite>("CampaignLevelBorder", AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "UI", "TitleScreen", "CampaignLevelBorder.png"));
            assetMan.Add<Sprite>("OpenFolderIcon", AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "UI", "TitleScreen", "OpenFolderIcon.png"));
            assetMan.Add<Sprite>("OpenFolderIconHover", AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "UI", "TitleScreen", "OpenFolderIconHover.png"));
            assetMan.Add<Sprite>("DownSquished", AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "UI", "TitleScreen", "DownSquished.png"));
            assetMan.Add<Sprite>("DownSquishedHigh", AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "UI", "TitleScreen", "DownSquishedHigh.png"));
            assetMan.Add<Sprite>("UpSquished", AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "UI", "TitleScreen", "UpSquished.png"));
            assetMan.Add<Sprite>("UpSquishedHigh", AssetLoader.SpriteFromMod(this, Vector2.one / 2f, 1f, "UI", "TitleScreen", "UpSquishedHigh.png"));
            assetMan.Add<Texture2D>("IconMissing", AssetLoader.TextureFromMod(this, "UI", "TitleScreen", "IconMissing.png"));
            assetMan.Add<Texture2D>("Premade_Wall", AssetLoader.TextureFromMod(this, "Editor", "Premade_Wall.png"));
            Sprite[] baseSprites = Resources.FindObjectsOfTypeAll<Sprite>().Where(x => x.GetInstanceID() >= 0).ToArray();

            assetMan.Add<Sprite>("BackArrow", baseSprites.First(x => x.name == "BackArrow_0"));
            assetMan.Add<Sprite>("BackArrowHighlight", baseSprites.First(x => x.name == "BackArrow_1"));
            assetMan.Add<Sprite>("MenuArrowLeft", baseSprites.First(x => x.name == "MenuArrowSheet_2"));
            assetMan.Add<Sprite>("MenuArrowLeftHigh", baseSprites.First(x => x.name == "MenuArrowSheet_0"));
            assetMan.Add<Sprite>("MenuArrowRight", baseSprites.Where(x => x.name == "MenuArrowSheet_3").First());
            assetMan.Add<Sprite>("MenuArrowRightHigh", baseSprites.First(x => x.name == "MenuArrowSheet_1"));
            yield return "Loading MIDIs...";
            string[] midiPaths = Directory.GetFiles(Path.Combine(AssetLoader.GetModPath(this), "MIDIs"), "*.mid");
            for (int i = 0; i < midiPaths.Length; i++)
            {
                editorTracks.Add(AssetLoader.MidiFromFile(midiPaths[i], "editorTrack_" + Path.GetFileNameWithoutExtension(midiPaths[i])));
            }
            yield return "Loading Localization...";
            AssetLoader.LocalizationFromMod(this);
        }
    }
}
