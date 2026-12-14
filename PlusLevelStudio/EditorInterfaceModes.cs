using HarmonyLib;
using MTM101BaldAPI;
using MTM101BaldAPI.Reflection;
using PlusLevelStudio.Editor;
using PlusLevelStudio.Editor.Pages;
using PlusLevelStudio.Editor.Tools;
using PlusStudioLevelLoader;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace PlusLevelStudio
{
    public static class EditorInterfaceModes
    {

        internal static List<Action<EditorMode, bool>> toCallAfterEditorMode = new List<Action<EditorMode, bool>>();

        public static void AddModeCallback(Action<EditorMode, bool> callback)
        {
            if (LevelStudioPlugin.editorModesDefined)
            {
                foreach (EditorMode mode in LevelStudioPlugin.Instance.modes.Values)
                {
                    callback(mode, mode.vanillaComplaint);
                }
            }
            toCallAfterEditorMode.Add(callback);
        }

        /// <summary>
        /// Adds the vanilla tools (the ones in the tools category) to the specified EditorMode
        /// </summary>
        /// <param name="includeNonVanillaCompliant"></param>
        /// <param name="modeToModify"></param>
        public static void AddVanillaToolTools(EditorMode modeToModify, bool includeNonVanillaCompliant)
        {
            if (modeToModify.caresAboutSpawn)
            {
                AddToolsToCategory(modeToModify, "tools", new EditorTool[]
                {
                    new ElevatorTool("elevator", true),
                    new ElevatorTool("elevator", false),
                    new ElevatorTool("elevator_plantless", true),
                    new ElevatorTool("elevator_plantless", false),
                }, true);
            }
            AddToolsToCategory(modeToModify, "tools", new EditorTool[]
            {
                new CellMarkerTool("entityunsafe"),
                new CellMarkerTool("eventunsafe"),
                new CellMarkerTool("hidden"),
                new CellMarkerTool("excluderoomgroup"),
                new WallTool("wallplacer", WallState.AddWall),
                new WallTool("wallremover", WallState.RemoveWall),
                new WallTool("walloneway", WallState.Oneway),
            }, true);
            if (modeToModify.caresAboutSpawn)
            {
                AddToolToCategory(modeToModify, "tools", new SpawnpointTool());
            }
            AddToolsToCategory(modeToModify, "tools", new EditorTool[]
            {
                new MergeTool(),
                new DeleteTool(),
                new BrushTool(),
                new EraserTool(),
            });
            if (!includeNonVanillaCompliant) return;
            AddToolsToCategory(modeToModify, "tools", new EditorTool[]
            {
                new RegionTool(1),
                new RegionTool(2),
                new RegionTool(3),
                new RegionTool(4),
            });
        }

        /// <summary>
        /// Add the vanilla doors to the specified EditorMode
        /// </summary>
        /// <param name="modeToModify"></param>
        public static void AddVanillaDoors(EditorMode modeToModify)
        {
            AddToolsToCategory(modeToModify, "doors", new EditorTool[]
            {
                new DoorTool("standard"),
                new DoorTool("swinging"),
                new DoorTool("oneway"),
                new DoorTool("coinswinging"),
                new DoorTool("swinging_silent"),
                new DoorTool("autodoor"),
                new DoorTool("flaps"),
                new DoorTool("eventspawner"),
                new WindowTool("standard"),
                new WindowTool("green"),
                new WindowTool("caution"),
            }, true);
        }

        /// <summary>
        /// Create the specified page for the category. This method will properly handle adding any extra subpages.
        /// </summary>
        /// <param name="categoryName"></param>
        public static BaseToolboxPage CreatePageCategory(string categoryName)
        {
            BaseToolboxPage page = new BaseToolboxPage(categoryName);
            switch (categoryName)
            {
                case "doors":
                    page.AddSubpage(new TagToolboxSubPage("door"));
                    page.AddSubpage(new TagToolboxSubPage("window"));
                    break;
                /*case "items":
                    page.AddSubpage(new ItemTagSubPage("shape_key"));
                    page.AddSubpage(new ItemTagSubPage("lost_item"));
                    break;*/
                case "structures":
                    page.AddSubpage(new TagToolboxSubPage("lvlt_maintenance"));
                    page.AddSubpage(new TagToolboxSubPage("lvlt_factory"));
                    page.AddSubpage(new TagToolboxSubPage("lvlt_lab"));
                    break;
                case "rooms":
                    page.AddSubpage(new TagToolboxSubPage("room_notpre"));
                    page.AddSubpage(new TagToolboxSubPage("room_pre"));
                    break;
                case "posters":
                    page.AddSubpage(new PosterObjectNameSubpage("Chk_", "chalkposter"));
                    page.AddSubpage(new PosterObjectNameSubpage("BLT_", "bulletinposter"));
                    page.AddSubpage(new PosterObjectNameSubpage("CLS_BaldiSays", "baldisaysposter"));
                    page.AddSubpage(new PosterTextureNameSubpage("pri_", "officeposter", false));
                    break;
            }
            return page;
        }

        /// <summary>
        /// Add the vanilla lights to the specified EditorMode.
        /// </summary>
        /// <param name="modeToModify"></param>
        public static void AddVanillaLights(EditorMode modeToModify)
        {
            AddToolsToCategory(modeToModify, "lights", new EditorTool[]
            {
                new LightTool("fluorescent"),
                new LightTool("caged"),
                new LightTool("cordedhanging"),
                new LightTool("standardhanging"),
                new LightTool("lightbulbroom_light"),
                new LightTool("null")
            }, true);
        }

        /// <summary>
        /// Add the vanilla activities to the specified EditorMode.
        /// </summary>
        /// <param name="modeToModify"></param>
        /// <param name="includeNonVanillaCompliant"></param>
        public static void AddVanillaActivities(EditorMode modeToModify, bool includeNonVanillaCompliant)
        {
            AddToolsToCategory(modeToModify, "activities", new EditorTool[]
            {
                new ActivityTool("notebook", 5f),
                new ActivityTool("mathmachine", 0f),
                new ActivityTool("mathmachine_corner", 0f),
                new ActivityTool("balloonbuster", 0f),
                new ActivityTool("matchmachine", 0f)
            }, true);
            if (includeNonVanillaCompliant)
            {
                AddToolToCategory(modeToModify, "activities", new MatchBalloonTool());
            }
        }

        /// <summary>
        /// Add the vanilla posters to the specified EditorMode.
        /// </summary>
        /// <param name="modeToModify"></param>
        public static void AddVanillaPosters(EditorMode modeToModify)
        {
            List<PosterObject> allPosters = LevelLoaderPlugin.Instance.posterAliases.Values.Where(x => x.GetInstanceID() >= 0).ToList();
            allPosters.Remove(allPosters.Find(x => x.name == "TestTextPoster"));
            allPosters.Sort((a, b) =>
            {
                int texNameCompare = a.baseTexture.name.CompareTo(b.baseTexture.name);
                if (texNameCompare != 0)
                {
                    return texNameCompare;
                }
                return a.name.CompareTo(b.name);
            });
            AddToolsToCategory(modeToModify, "posters", allPosters.Select(z => new PosterTool(LevelLoaderPlugin.Instance.posterAliases.First(x => x.Value == z).Key)), true);
        }

        /// <summary>
        /// Add the vanilla NPCs to the specified EditorMode.
        /// </summary>
        /// <param name="modeToModify"></param>
        public static void AddVanillaNPCs(EditorMode modeToModify)
        {
            AddToolsToCategory(modeToModify, "npcs", new EditorTool[]
            {
                new NPCTool("baldi"),
                new NPCTool("principal"),
                new NPCTool("sweep"),
                new NPCTool("playtime"),
                new NPCTool("bully"),
                new NPCTool("crafters"),
                new NPCTool("prize"),
                new NPCTool("cloudy"),
                new NPCTool("chalkface"),
                new NPCTool("beans"),
                new NPCTool("pomp"),
                new NPCTool("test"),
                new NPCTool("reflex"),
            }, true);
        }

        /// <summary>
        /// Add the vanilla random events to the specified EditorMode.
        /// </summary>
        /// <param name="modeToModify"></param>
        /// <param name="includeNonVanillaComplaint"></param>
        public static void AddVanillaEvents(EditorMode modeToModify, bool includeNonVanillaComplaint)
        {
            modeToModify.availableRandomEvents.AddRange(new string[]
            {
                "fog",
                "flood",
                "brokenruler",
                "party",
                "mysteryroom",
                "testprocedure",
                "gravitychaos",
                "studentshuffle",
                "balderdash",
            });
        }

        /// <summary>
        /// Add the vanilla structures to the specified editor mode.
        /// </summary>
        /// <param name="modeToModify"></param>
        /// <param name="includeNonVanillaComplaintTools">If true, includes tools that require editor specific versions of the structures to work</param>
        public static void AddVanillaStructures(EditorMode modeToModify, bool includeNonVanillaComplaintTools)
        {
            EditorTool facultyOnlyDoorTool = new HallDoorStructureTool("facultyonlydoor");
            facultyOnlyDoorTool.tags.Add("lvlt_lab");
            AddToolToCategory(modeToModify, "structures", facultyOnlyDoorTool, true);
            EditorTool[] factoryTools = new EditorTool[]
            {
                new HallDoorWithButtonsTool("lockdowndoor"),
                new HallDoorWithButtonsTool("lockdowndoor_button", "lockdowndoor_shut_stayopen"),
                new ConveyorBeltTool("conveyorbelt", true),
                new ConveyorBeltTool("conveyorbelt", false)
            };
            factoryTools.Do(x => x.tags.Add("lvlt_factory"));
            AddToolsToCategory(modeToModify, "structures", factoryTools, true);
            AddToolToCategory(modeToModify, "structures", new VentTool("vent"), true);
            if (!includeNonVanillaComplaintTools) return;

            EditorTool blackHoleTool = new ObjectToolNoRotation("wormhole", 5f);
            blackHoleTool.tags.Add("lvlt_lab");
            EditorTool[] regionDoors = new EditorTool[4]
            {
                new HallDoorStructureTool("regionlockdowndoors", "regionlockdowndoor_1"),
                new HallDoorStructureTool("regionlockdowndoors", "regionlockdowndoor_2"),
                new HallDoorStructureTool("regionlockdowndoors", "regionlockdowndoor_3"),
                new HallDoorStructureTool("regionlockdowndoors", "regionlockdowndoor_4"),
            };
            regionDoors.Do(x => x.tags.Add("lvlt_lab"));

            AddToolsToCategory(modeToModify, "structures", new EditorTool[]
            {
                new HallDoorStructureTool("preplaced_lockdown_door"),
                new RotohallTool(),
                new ShapeLockTool("shapelock_circle"),
                new ShapeLockTool("shapelock_triangle"),
                new ShapeLockTool("shapelock_square"),
                new ShapeLockTool("shapelock_star"),
                new ShapeLockTool("shapelock_heart"),
                new ShapeLockTool("shapelock_weird"),
                new PowerLeverAlarmTool(),
                new PowerLeverLeverTool(CableColor.red),
                new PowerLeverLeverTool(CableColor.yellow),
                new PowerLeverLeverTool(CableColor.green),
                new PowerLeverLeverTool(CableColor.cyan),
                new PowerLeverLeverTool(CableColor.blue),
                new PowerLeverLeverTool(CableColor.magenta),
                new PowerLeverLeverTool(CableColor.white),
                new PowerLeverLeverTool(CableColor.gray),
                new PowerLeverLeverTool(CableColor.black),
                new PowerLeverBreakerTool(),
                new PowerLeverResetButtonTool(),
                new SteamValveTool(),
                blackHoleTool, // not even a structure but i think its better categorized here
                regionDoors[0],
                regionDoors[1],
                regionDoors[2],
                regionDoors[3],
                new TeleporterTool()
            }, true);
        }

        /// <summary>
        /// Add the vanilla items to the specified editor mode.
        /// </summary>
        /// <param name="modeToModify"></param>
        public static void AddVanillaItems(EditorMode modeToModify)
        {
            AddToolsToCategory(modeToModify, "items", new EditorTool[]
            {
                new ItemTool("quarter"),
                new ItemTool("dietbsoda"),
                new ItemTool("bsoda"),
                new ItemTool("zesty"),
                new ItemTool("banana"),
                new ItemTool("scissors"),
                new ItemTool("boots"),
                new ItemTool("nosquee"),
                new ItemTool("keys"),
                new ItemTool("tape"),
                new ItemTool("clock"),
                new ItemTool("swinglock"),
                new ItemTool("whistle"),
                new ItemTool("dirtychalk"),
                new ItemTool("nametag"),
                new ItemTool("inviselixer"),
                new ItemTool("reachextend"),
                new ItemTool("teleporter"),
                new ItemTool("portalposter"),
                new ItemTool("grapple"),
                new ItemTool("apple"),
                new ItemTool("buspass"),
                new ItemTool("stickerpack", false),
                new ItemTool("stickerpack_large", false),
                new ItemTool("stickerpack_twin", false),
                new ItemTool("stickerpack_bonus", false),
                new ItemTool("stickerpack_fresh", false),
                new ItemTool("gluestick", true),
                new ItemTool("shapekey_circle"),
                new ItemTool("shapekey_triangle"),
                new ItemTool("shapekey_square"),
                new ItemTool("shapekey_star"),
                new ItemTool("shapekey_heart"),
                new ItemTool("shapekey_weird"),
                new ItemTool("points25", LevelStudioPlugin.Instance.uiAssetMan.Get<Sprite>("Tools/items_points25"), false),
                new ItemTool("points50", LevelStudioPlugin.Instance.uiAssetMan.Get<Sprite>("Tools/items_points50"), false),
                new ItemTool("points100", LevelStudioPlugin.Instance.uiAssetMan.Get<Sprite>("Tools/items_points100"), false),
                new ItemTool("points250", LevelStudioPlugin.Instance.uiAssetMan.Get<Sprite>("Tools/items_points250"), false),
                new ItemTool("lost_item0"),
                new ItemTool("lost_item1"),
                new ItemTool("lost_item2"),
                new ItemTool("lost_item3"),
                new ItemTool("lost_item4"),
                new ItemTool("lost_item5"),
                new ItemTool("lost_item6"),
                new ItemTool("lost_item7"),
                new ItemTool("lost_item8"),
                new ItemTool("lost_item9"),
            }, true);
        }

        /// <summary>
        /// Adds the vanilla rooms to the specified editor mode.
        /// </summary>
        /// <param name="modeToModify"></param>
        /// <param name="includeNonVanillaComplaintTools">If true, includes tools that require editor exclusive rooms</param>
        public static void AddVanillaRooms(EditorMode modeToModify, bool includeNonVanillaComplaintTools)
        {
            AddToolsToCategory(modeToModify, "rooms", new EditorTool[]
            {
                    new OnlyOneRoomTool("hall"),
                    new SecondaryRoomTool("hall"),
                    new RoomTool("class"),
                    new RoomTool("faculty"),
                    new RoomTool("office"),
                    new RoomTool("closet"),
                    new RoomTool("reflex"),
                    new OnlyOneRoomTool("mystery"),
                    new RoomTool("cafeteria"),
                    new RoomTool("outside"),
                    new RoomTool("library"),
                    new RoomTool("lightbulbtesting"),
                    new RoomTool("crane"),
                    new RoomTool("saferoom"),
                    new RoomTool("eventspawner"),
            }, true);
            if (!includeNonVanillaComplaintTools) return;
            AddToolsToCategory(modeToModify, "rooms", new EditorTool[]
            {
                new RoomTool("wormhole_room"),
                new OnlyOneRoomTool("teleportroom_1"),
                new OnlyOneRoomTool("teleportroom_2"),
                new OnlyOneRoomTool("teleportroom_3"),
                new OnlyOneRoomTool("teleportroom_4")
            });
        }

        public static void AddVanillaPremadeRooms(EditorMode modeToModify, bool includeNonVanillaComplaintTools)
        {
            AddToolsToCategory(modeToModify, "rooms", new EditorTool[]
            {
                new PremadeRoomTool("johnny_store")
            }, true);
        }

        /// <summary>
        /// Adds the vanilla objects to the specified editor mode.
        /// </summary>
        /// <param name="modeToModify"></param>
        /// /// <param name="includeNonVanillaComplaintTools">If true, includes tools that require editor exclusive rooms</param>
        public static void AddVanillaObjects(EditorMode modeToModify, bool includeNonVanillaComplaintTools)
        {
            AddToolsToCategory(modeToModify, "objects", new EditorTool[]
            {
                new ObjectTool("bigdesk"),
                new ObjectTool("desk"),
                new ObjectTool("chair"),
                new BulkObjectTool("chairdesk", new BulkObjectData[]
                {
                    new BulkObjectData("chair", new Vector3(0f,0f,-2f)),
                    new BulkObjectData("desk", new Vector3(0f,0f,0f)),
                }),
                new ObjectTool("chairsanddesk"),
                new ObjectTool("roundtable"),
                new BulkObjectTool("roundtable1", new BulkObjectData[]
                {
                    new BulkObjectData("roundtable", new Vector3(0f,0f,0f)),
                    new BulkObjectData("chair", new Vector3(0f,0f,-5f)),
                    new BulkObjectData("chair", new Vector3(-5f,0f,0f), new Vector3(0f, 90f, 0f)),
                    new BulkObjectData("chair", new Vector3(0f,0f,5f), new Vector3(0f, 180f, 0f)),
                    new BulkObjectData("chair", new Vector3(5f,0f,0f), new Vector3(0f, 270f, 0f))
                }),
                new BulkObjectTool("roundtable2", new BulkObjectData[]
                {
                    new BulkObjectData("roundtable", new Vector3(0f,0f,0f)),
                    new BulkObjectData("chair", new Vector3(3.5355f,0f,-3.535f), new Vector3(0f, 315f, 0f)),
                    new BulkObjectData("chair", new Vector3(-3.5355f,0f,-3.535f), new Vector3(0f, 45f, 0f)),
                    new BulkObjectData("chair", new Vector3(-3.5355f,0f,3.535f), new Vector3(0f, 135f, 0f)),
                    new BulkObjectData("chair", new Vector3(3.5355f,0f,3.535f), new Vector3(0f, 225f, 0f))
                }),
                new ObjectTool("roundtablechairs1"),
                new ObjectTool("roundtablechairs2"),
                new ObjectTool("cabinet"),
                new ObjectTool("cafeteriatable"),
                new ObjectTool("waterfountain"),
                new ObjectTool("dietbsodamachine"),
                new ObjectTool("bsodamachine"),
                new ObjectTool("zestymachine"),
                new ObjectTool("crazymachine_bsoda"),
                new ObjectTool("crazymachine_zesty"),
                new ObjectToolNoRotation("payphone"),
                new ObjectToolNoRotation("tapeplayer", 5f),
                new ObjectTool("locker"),
                new ObjectTool("bluelocker"),
                new ObjectTool("greenlocker"),
                new BulkObjectTool("multilockers", new BulkObjectData[]
                {
                    new BulkObjectData("locker", new Vector3(-4f,0f,4f)),
                    new BulkObjectData("locker", new Vector3(-2f,0f,4f)),
                    new BulkObjectData("locker", new Vector3(0f,0f,4f)),
                    new BulkObjectData("locker", new Vector3(2f,0f,4f)),
                    new BulkObjectData("locker", new Vector3(4f,0f,4f))
                }),
                new BulkObjectRandomizedTool("lockerrandomblue", new BulkObjectData[]
                {
                    new BulkObjectData("locker", new Vector3(-4f,0f,4f)),
                    new BulkObjectData("locker", new Vector3(-2f,0f,4f)),
                    new BulkObjectData("locker", new Vector3(0f,0f,4f)),
                    new BulkObjectData("locker", new Vector3(2f,0f,4f)),
                    new BulkObjectData("locker", new Vector3(4f,0f,4f))
                }, new List<KeyValuePair<string, string>>() { new KeyValuePair<string, string>("locker", "bluelocker") }),
                new ObjectToolSubtileNoRotation("plant", 0f, true, 3.8f-(10f/3f)),
                new ObjectToolNoRotation("decor_banana", 3.75f),
                new ObjectToolNoRotation("decor_globe", 3.75f),
                new ObjectToolNoRotation("decor_lunch", 3.75f),
                new ObjectToolNoRotation("decor_notebooks", 3.75f),
                new ObjectToolNoRotation("decor_papers", 3.75f),
                new ObjectToolNoRotation("decor_pencilnotes", 3.75f),
                new ObjectToolNoRotation("ceilingfan"),
                new ObjectTool("computer", 3.75f),
                new ObjectTool("computer_off", 3.75f),
                new ObjectTool("rounddesk"),
                new ObjectTool("bookshelf"),
                new ObjectTool("bookshelf_hole"),
                new ObjectToolSubtile("packetomatic"),
                new ObjectTool("counter"),
                new ObjectTool("examinationtable"),
                new ObjectToolSubtileNoRotation("pedestal", 0f, true, -0.25f),
                new ObjectToolNoRotPreRotated("rug", Quaternion.Euler(90f,0f,0f)),
                new ObjectToolNoRotation("pinetree"),
                new ObjectToolNoRotation("tree"),
                new ObjectToolNoRotation("appletree"),
                new ObjectToolNoRotation("bananatree"),
                new ScatteredObjectsTool("trees", -5, 1, new Bounds(new Vector3(0f,0f,0f), new Vector3(6f,0f,6f)), new WeightedSelection<string>[]
                {
                    new WeightedSelection<string>()
                    {
                        selection="tree",
                        weight=3000
                    },
                    new WeightedSelection<string>()
                    {
                        selection="appletree",
                        weight=50
                    },
                    new WeightedSelection<string>()
                    {
                        selection="bananatree",
                        weight=100
                    }
                }, true),
                new ObjectTool("merrygoround"),
                new ObjectTool("hopscotch"),
                new ObjectTool("hoop"),
                new ObjectTool("dirtcircle"),
                new ObjectTool("picnictable"),
                new ObjectToolNoRotation("picnicbasket"),
                new ObjectToolSubtileNoRotation("rock"),
                new ObjectTool("tent"),
                new ObjectToolSubtileNoRotation("decor_zoneflag"),
                new ObjectToolNoRotation("campfire"),
                new ObjectTool("factoryshelf"),
                new ObjectTool("arrow", 5f),
                new ObjectToolNoRotation("exitsign", 10f),
                new ObjectToolNoRotation("johnnysign", 10f),
                new ObjectTool("mysterymarks"),
            }, true);
            if (!includeNonVanillaComplaintTools) return;
            List<EditorTool> qMarkTools = new List<EditorTool>();
            qMarkTools.Add(new ScatteredObjectsTool("qmarks", 1, 2, new Bounds(new Vector3(0f,5f,0f), new Vector3(9f,7f,9f)), new string[] { "qmark0", "qmark1", "qmark2", "qmark3", "qmark4", "qmark5", "qmark6", "qmark7"}, false));
            for (int i = 0; i <= 7; i++)
            {
                qMarkTools.Add(new ObjectToolNoRotation("qmark" + i, LevelLoaderPlugin.Instance.basicObjects["qmark" + i].GetComponent<SpriteRenderer>().sprite, 5f));
            }
            InsertToolsInCategory(modeToModify, "objects", "object_mysterymarks", qMarkTools);
        }

        /// <summary>
        /// Insert tools after the specified tool in the category.
        /// </summary>
        /// <param name="modeToModify"></param>
        /// <param name="category"></param>
        /// <param name="idToInsertAt"></param>
        /// <param name="tools"></param>
        /// <returns></returns>
        public static bool InsertToolsInCategory(EditorMode modeToModify, string category, string idToInsertAt, IEnumerable<EditorTool> tools)
        {
            if (!modeToModify.availableTools.ContainsKey(category)) return false;
            return modeToModify.availableTools[category].InsertRangeAfterId(idToInsertAt, tools);
        }

        /// <summary>
        /// Insert a tool after the specified tool in the category.
        /// </summary>
        /// <param name="modeToModify"></param>
        /// <param name="category"></param>
        /// <param name="idToInsertAt"></param>
        /// <param name="tool"></param>
        /// <returns></returns>
        public static bool InsertToolInCategory(EditorMode modeToModify, string category, string idToInsertAt, EditorTool tool)
        {
            return InsertToolsInCategory(modeToModify, category, idToInsertAt, new EditorTool[1] { tool });
        }

        /// <summary>
        /// Add the tools into the specified category of the EditorMode if it exists.
        /// </summary>
        /// <param name="modeToModify"></param>
        /// <param name="category"></param>
        /// <param name="tools"></param>
        /// <param name="addCategoryIfDoesntExist"></param>
        /// <returns></returns>
        public static bool AddToolsToCategory(EditorMode modeToModify, string category, IEnumerable<EditorTool> tools, bool addCategoryIfDoesntExist = false)
        {
            if (!modeToModify.availableTools.ContainsKey(category))
            {
                if (!addCategoryIfDoesntExist) return false;
                modeToModify.availableTools.Add(category, CreatePageCategory(category));
                if (!modeToModify.defaultTools.Contains(category))
                {
                    modeToModify.defaultTools = modeToModify.defaultTools.AddToArray(category);
                }
            }
            modeToModify.availableTools[category].AddRange(tools);
            return true;
        }

        /// <summary>
        /// Add a tool into the specified category of the EditorMode if it exists
        /// </summary>
        /// <param name="modeToModify"></param>
        /// <param name="category"></param>
        /// <param name="tool"></param>
        /// <param name="addCategoryIfDoesntExist"></param>
        /// <returns></returns>
        public static bool AddToolToCategory(EditorMode modeToModify, string category, EditorTool tool, bool addCategoryIfDoesntExist = false)
        {
            return AddToolsToCategory(modeToModify, category, new EditorTool[1] { tool }, addCategoryIfDoesntExist);
        }
    }
}
