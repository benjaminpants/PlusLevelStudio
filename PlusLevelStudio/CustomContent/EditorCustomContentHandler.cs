using HarmonyLib;
using MTM101BaldAPI;
using MTM101BaldAPI.AssetTools;
using MTM101BaldAPI.UI;
using Newtonsoft.Json;
using PlusLevelStudio.Editor;
using PlusStudioLevelLoader;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;

namespace PlusLevelStudio.CustomContent
{
    public abstract class EditorCustomContentHandler
    {
        public bool inEditor = false;

        public string[] handledTypes = new string[0];

        public abstract bool AddElementOfType(EditorCustomContentEntry entry);

        public virtual List<EditorCustomContentEntry> GetHandledEntries(EditorCustomContentPackage package)
        {
            return package.GetAllOfTypes(handledTypes);
        }

        public abstract int EditorUsingElementCount(EditorController edCont, string id);

        public abstract int EditorRemoveAllUsing(EditorController edCont, EditorCustomContentPackage package, string id);

        public abstract void ClearEntriesNotInEditor(EditorController edCont, EditorCustomContentPackage package);

        public abstract void ClearAndCleanupEntriesNotInPackage(EditorCustomContentPackage package);

        public abstract void LoadFromPackage(EditorCustomContentPackage package);

        public abstract void CleanupContent();
    }

    public class CustomSkyboxContentHandler : EditorCustomContentHandler
    {
        public ExtensibleDictionaryExtension<Cubemap> extend = new ExtensibleDictionaryExtension<Cubemap>();
        public ExtensibleDictionaryExtension<Sprite> iconExtend = new ExtensibleDictionaryExtension<Sprite>();

        public CustomSkyboxContentHandler()
        {
            handledTypes = new string[] { "skybox" };
        }

        public override bool AddElementOfType(EditorCustomContentEntry entry)
        {
            if (extend.dictionary.ContainsKey(entry.id)) return false;
            LevelLoaderPlugin.Instance.skyboxAliases.AddExtensionIfNotPresent(extend);
            LevelStudioPlugin.Instance.skyboxSprites.AddExtensionIfNotPresent(iconExtend);
            extend.dictionary.Add(entry.id, CubemapFromPathOrData(entry, LevelStudioPlugin.customSkyboxPath, out Sprite selectIcon));
            iconExtend.dictionary.Add(entry.id, selectIcon);
            return true;
        }

        protected Texture2D LoadTextureFromPathOrData(EditorCustomContentEntry entry, string basePath)
        {
            Texture2D returnVal;
            if (entry.usingFilePath)
            {
                returnVal = AssetLoader.TextureFromFile(Path.Combine(basePath, entry.filePath));
            }
            else
            {
                returnVal = new Texture2D(128, 128, TextureFormat.ARGB32, false);
                returnVal.filterMode = FilterMode.Point;
                returnVal.LoadImage(entry.data);
                returnVal.name = entry.id;
            }
            return returnVal;
        }

        protected Cubemap CubemapFromPathOrData(EditorCustomContentEntry entry, string basePath, out Sprite selectIcon)
        {
            Texture2D tex = LoadTextureFromPathOrData(entry, basePath);
            int texSize = tex.width / 4;

            // generate the skybox icon
            Color[] graphicPixels = tex.GetPixels(texSize, 0, texSize, texSize);

            Texture2D selectTemp = new Texture2D(texSize, texSize, TextureFormat.ARGB32, false);
            selectTemp.filterMode = FilterMode.Point;
            selectTemp.SetPixels(graphicPixels); // dont apply as we will be destroying this graphic in a second

            Color[] selectColors = MaterialModifier.GetColorsForTileTexture(selectTemp, 64);
            UnityEngine.Object.Destroy(selectTemp);

            Texture2D selectTex = new Texture2D(64, 64, TextureFormat.ARGB32, false);
            selectTex.filterMode = FilterMode.Point;
            selectTex.SetPixels(selectColors);
            selectTex.Apply();
            selectIcon = AssetLoader.SpriteFromTexture2D(selectTex, 1f);

            // make the actual cubemap lol
            Cubemap cubeMap = AssetLoader.CubemapFromTexture(tex);
            cubeMap.filterMode = FilterMode.Point;
            UnityEngine.Object.Destroy(tex);
            return cubeMap;
        }

        public override void CleanupContent()
        {
            foreach (var item in extend.dictionary)
            {
                UnityEngine.Object.Destroy(item.Value);
            }
            foreach (var item in iconExtend.dictionary)
            {
                UnityEngine.Object.Destroy(item.Value.texture);
                UnityEngine.Object.Destroy(item.Value);
            }
            extend.dictionary.Clear();
            iconExtend.dictionary.Clear();
            LevelLoaderPlugin.Instance.skyboxAliases.extends.Remove(extend);
            LevelStudioPlugin.Instance.skyboxSprites.extends.Remove(iconExtend);
        }

        public override void ClearAndCleanupEntriesNotInPackage(EditorCustomContentPackage package)
        {
            List<EditorCustomContentEntry> textureEntries = package.GetAllOfType("skybox");
            List<string> skyboxesKeyedForRemoval = new List<string>();
            foreach (KeyValuePair<string, Cubemap> kvp in extend.dictionary)
            {
                if (textureEntries.Find(x => x.id == kvp.Key) == null)
                {
                    skyboxesKeyedForRemoval.Add(kvp.Key);
                }
            }
            for (int i = 0; i < skyboxesKeyedForRemoval.Count; i++)
            {
                RemoveEntry(skyboxesKeyedForRemoval[i]);
            }
        }

        protected void RemoveEntry(string id)
        {
            UnityEngine.Object.Destroy(extend.dictionary[id]);
            UnityEngine.Object.Destroy(extend.dictionary[id]);
            UnityEngine.Object.Destroy(iconExtend.dictionary[id].texture);
            UnityEngine.Object.Destroy(iconExtend.dictionary[id]);
            extend.dictionary.Remove(id);
            iconExtend.dictionary.Remove(id);
        }

        public override void ClearEntriesNotInEditor(EditorController edCont, EditorCustomContentPackage package)
        {
            List<EditorCustomContentEntry> toDelete = new List<EditorCustomContentEntry>();
            foreach (var item in package.GetAllOfType("skybox"))
            {
                if (edCont.levelData.skybox != item.id)
                {
                    toDelete.Add(item);
                }
            }
            toDelete.Do(x => package.entries.Remove(x));
        }

        public override int EditorRemoveAllUsing(EditorController edCont, EditorCustomContentPackage package, string id)
        {
            if (edCont.levelData.skybox == id)
            {
                package.entries.RemoveAll(x => x.id == id);
                edCont.levelData.skybox = "daystandard";
                edCont.UpdateSkybox();
                RemoveEntry(id);
                return 1;
            }
            return 0;
        }

        public override int EditorUsingElementCount(EditorController edCont, string id)
        {
            if (edCont.levelData.skybox == id) return 1;
            return 0;
        }

        public override void LoadFromPackage(EditorCustomContentPackage package)
        {
            LevelLoaderPlugin.Instance.skyboxAliases.AddExtensionIfNotPresent(extend);
            LevelStudioPlugin.Instance.skyboxSprites.AddExtensionIfNotPresent(iconExtend);
            List<EditorCustomContentEntry> textureEntries = package.GetAllOfType("skybox");
            foreach (EditorCustomContentEntry entry in textureEntries)
            {
                if (extend.dictionary.ContainsKey(entry.id)) continue; // the texture is already loaded
                extend.dictionary.Add(entry.id, CubemapFromPathOrData(entry, LevelStudioPlugin.customSkyboxPath, out Sprite selectIcon));
                iconExtend.dictionary.Add(entry.id, selectIcon);
            }
        }
    }

    public class CustomRoomTextureContentHandler : EditorCustomContentHandler
    {
        public ExtensibleDictionaryExtension<Texture2D> extend = new ExtensibleDictionaryExtension<Texture2D>();

        public CustomRoomTextureContentHandler()
        {
            handledTypes = new string[] { "texture" };
        }

        public override bool AddElementOfType(EditorCustomContentEntry entry)
        {
            if (extend.dictionary.ContainsKey(entry.id)) return false; // the texture is already loaded
            LevelLoaderPlugin.Instance.roomTextureAliases.AddExtensionIfNotPresent(extend);
            extend.dictionary.Add(entry.id, LoadTextureFromPathOrData(entry, LevelStudioPlugin.customTexturePath));
            return true;
        }

        public override void CleanupContent()
        {
            foreach (var item in extend.dictionary)
            {
                UnityEngine.Object.Destroy(item.Value);
            }
            extend.dictionary.Clear();
            LevelLoaderPlugin.Instance.roomTextureAliases.extends.Remove(extend);
        }

        public override void ClearAndCleanupEntriesNotInPackage(EditorCustomContentPackage package)
        {
            List<EditorCustomContentEntry> textureEntries = package.GetAllOfType("texture");
            List<string> texturesKeyedForRemoval = new List<string>();
            foreach (KeyValuePair<string, Texture2D> kvp in extend.dictionary)
            {
                if (textureEntries.Find(x => x.id == kvp.Key) == null)
                {
                    texturesKeyedForRemoval.Add(kvp.Key);
                }
            }
            for (int i = 0; i < texturesKeyedForRemoval.Count; i++)
            {
                UnityEngine.Object.Destroy(extend.dictionary[texturesKeyedForRemoval[i]]);
                extend.dictionary.Remove(texturesKeyedForRemoval[i]);
            }
        }

        protected Texture2D LoadTextureFromPathOrData(EditorCustomContentEntry entry, string basePath)
        {
            Texture2D returnVal;
            if (entry.usingFilePath)
            {
                returnVal = AssetLoader.TextureFromFile(Path.Combine(basePath, entry.filePath));
            }
            else
            {
                returnVal = new Texture2D(128, 128, TextureFormat.ARGB32, false);
                returnVal.filterMode = FilterMode.Point;
                returnVal.LoadImage(entry.data);
                returnVal.name = entry.id;
            }
            return returnVal;
        }

        public override void LoadFromPackage(EditorCustomContentPackage package)
        {
            LevelLoaderPlugin.Instance.roomTextureAliases.AddExtensionIfNotPresent(extend);
            List<EditorCustomContentEntry> textureEntries = package.GetAllOfType("texture");
            foreach (EditorCustomContentEntry entry in textureEntries)
            {
                if (extend.dictionary.ContainsKey(entry.id)) continue; // the texture is already loaded
                extend.dictionary.Add(entry.id, LoadTextureFromPathOrData(entry, LevelStudioPlugin.customTexturePath));
            }
        }

        public override void ClearEntriesNotInEditor(EditorController edCont, EditorCustomContentPackage package)
        {
            List<EditorCustomContentEntry> entriesQueuedForDeletion = new List<EditorCustomContentEntry>();
            List<EditorCustomContentEntry> textureEntries = package.GetAllOfType("texture");
            foreach (EditorCustomContentEntry entry in textureEntries)
            {
                if (edCont.levelData.rooms.Count(x => x.textureContainer.UsesTexture(entry.id)) == 0)
                {
                    entriesQueuedForDeletion.Add(entry);
                }
            }
            entriesQueuedForDeletion.Do(x => package.entries.Remove(x));
        }

        public override int EditorUsingElementCount(EditorController edCont, string id)
        {
            throw new NotImplementedException();
        }

        public override int EditorRemoveAllUsing(EditorController edCont, EditorCustomContentPackage package, string id)
        {
            throw new NotImplementedException();
        }
    }

    public class CustomNPCContentHandler : EditorCustomContentHandler
    {
        public ExtensibleDictionaryExtension<NPC> extend = new ExtensibleDictionaryExtension<NPC>();
        public List<GameObject> gameObjects = new List<GameObject>();

        public CustomNPCContentHandler()
        {
            handledTypes = new string[] { "npc" };
        }

        public override bool AddElementOfType(EditorCustomContentEntry entry)
        {
            throw new NotImplementedException();
        }

        public override void CleanupContent()
        {
            foreach (var item in gameObjects)
            {
                UnityEngine.Object.Destroy(item);
            }
            gameObjects.Clear();
            extend.dictionary.Clear();
            LevelLoaderPlugin.Instance.npcAliases.extends.Remove(extend);
        }

        public override void ClearEntriesNotInEditor(EditorController edCont, EditorCustomContentPackage package)
        {
            // nothing necessary
        }

        public override void ClearAndCleanupEntriesNotInPackage(EditorCustomContentPackage package)
        {
            // not necessary
        }

        public override void LoadFromPackage(EditorCustomContentPackage package)
        {
            // in the editor this will do nothing, as editor doesnt have custom npc content but we do it anyway.
            LevelLoaderPlugin.Instance.npcAliases.AddExtensionIfNotPresent(extend);
            List<EditorCustomContentEntry> npcEntries = GetHandledEntries(package);
            foreach (EditorCustomContentEntry entry in npcEntries)
            {
                MemoryStream stream = new MemoryStream(entry.GetData());
                BinaryReader reader = new BinaryReader(stream);
                byte version = reader.ReadByte(); // just incase
                string characterBase = reader.ReadString();
                NPCProperties properties = LevelStudioPlugin.Instance.ConstructNPCPropertiesOfType(characterBase);
                properties.ReadInto(reader);
                GameObject[] createdObjects = properties.GeneratePrefabs(LevelLoaderPlugin.Instance.npcAliases[characterBase]);
                gameObjects.AddRange(createdObjects);
                extend.dictionary.Add(entry.id, createdObjects[0].GetComponent<NPC>());
                reader.Close();
            }
        }

        public override int EditorUsingElementCount(EditorController edCont, string id)
        {
            throw new NotImplementedException();
        }

        public override int EditorRemoveAllUsing(EditorController edCont, EditorCustomContentPackage package, string id)
        {
            throw new NotImplementedException();
        }
    }

    public class CustomImagePosterContentHandler : EditorCustomContentHandler
    {
        public ExtensibleDictionaryExtension<PosterObject> extend = new ExtensibleDictionaryExtension<PosterObject>();

        public CustomImagePosterContentHandler()
        {
            handledTypes = new string[] { "imageposter" };
        }

        public override void CleanupContent()
        {
            foreach (KeyValuePair<string, PosterObject> kvp in extend.dictionary)
            {
                UnityEngine.Object.Destroy(kvp.Value);
                UnityEngine.Object.Destroy(kvp.Value.baseTexture);
            }
            extend.dictionary.Clear();
            LevelLoaderPlugin.Instance.posterAliases.extends.Remove(extend);
        }

        public override void ClearAndCleanupEntriesNotInPackage(EditorCustomContentPackage package)
        {
            List<EditorCustomContentEntry> posterEntries = GetHandledEntries(package);
            List<string> posterEntriesKeyedForRemoval = new List<string>();
            foreach (KeyValuePair<string, PosterObject> kvp in extend.dictionary)
            {
                if (posterEntries.Find(x => x.id == kvp.Key) == null)
                {
                    posterEntriesKeyedForRemoval.Add(kvp.Key);
                }
            }
            for (int i = 0; i < posterEntriesKeyedForRemoval.Count; i++)
            {
                UnityEngine.Object.Destroy(extend.dictionary[posterEntriesKeyedForRemoval[i]]);
                UnityEngine.Object.Destroy(extend.dictionary[posterEntriesKeyedForRemoval[i]].baseTexture);
                extend.dictionary.Remove(posterEntriesKeyedForRemoval[i]);
            }
        }

        protected Texture2D LoadTextureFromPathOrData(EditorCustomContentEntry entry, string basePath)
        {
            Texture2D returnVal;
            if (entry.usingFilePath)
            {
                returnVal = AssetLoader.TextureFromFile(Path.Combine(basePath, entry.filePath));
            }
            else
            {
                returnVal = new Texture2D(128, 128, TextureFormat.ARGB32, false);
                returnVal.filterMode = FilterMode.Point;
                returnVal.LoadImage(entry.data);
                returnVal.name = entry.id;
            }
            return returnVal;
        }

        public override void LoadFromPackage(EditorCustomContentPackage package)
        {
            LevelLoaderPlugin.Instance.posterAliases.AddExtensionIfNotPresent(extend);
            List<EditorCustomContentEntry> imagePosterEntries = GetHandledEntries(package);
            foreach (EditorCustomContentEntry entry in imagePosterEntries)
            {
                if (extend.dictionary.ContainsKey(entry.id)) continue; // the poster is already made
                PosterObject posterObj = ObjectCreators.CreatePosterObject(LoadTextureFromPathOrData(entry, LevelStudioPlugin.customPostersPath), new PosterTextData[0]);
                posterObj.name = entry.id;
                extend.dictionary.Add(entry.id, posterObj);
            }
        }

        public override bool AddElementOfType(EditorCustomContentEntry entry)
        {
            if (extend.dictionary.ContainsKey(entry.id)) return false; // the poster is already made
            LevelLoaderPlugin.Instance.posterAliases.AddExtensionIfNotPresent(extend);
            PosterObject posterObj = ObjectCreators.CreatePosterObject(LoadTextureFromPathOrData(entry, LevelStudioPlugin.customPostersPath), new PosterTextData[0]);
            posterObj.name = entry.id;
            extend.dictionary.Add(entry.id, posterObj);
            return true;
        }

        public override void ClearEntriesNotInEditor(EditorController edCont, EditorCustomContentPackage package)
        {
            List<EditorCustomContentEntry> entriesQueuedForDeletion = new List<EditorCustomContentEntry>();
            List<EditorCustomContentEntry> posterEntries = GetHandledEntries(package);
            foreach (EditorCustomContentEntry entry in posterEntries)
            {
                if (edCont.levelData.posters.Count(x => x.type == entry.id) == 0)
                {
                    entriesQueuedForDeletion.Add(entry);
                }
            }
            entriesQueuedForDeletion.Do(x => package.entries.Remove(x));
        }

        public override int EditorUsingElementCount(EditorController edCont, string id)
        {
            return edCont.levelData.posters.Count(x => x.type == id);
        }

        public override int EditorRemoveAllUsing(EditorController edCont, EditorCustomContentPackage package, string id)
        {
            edCont.AddUndo();
            int deleted = 0;
            foreach (var item in edCont.levelData.posters.Where(x => x.type == id).ToList())
            {
                if (item.OnDelete(edCont.levelData))
                {
                    deleted++;
                }
            }
            package.entries.RemoveAll(x => x.id == id);
            UnityEngine.Object.Destroy(extend.dictionary[id]);
            UnityEngine.Object.Destroy(extend.dictionary[id].baseTexture);
            extend.dictionary.Remove(id);
            return deleted;
        }
    }

    public abstract class CustomTextPosterContentHandler : EditorCustomContentHandler
    {
        public ExtensibleDictionaryExtension<PosterObject> extend = new ExtensibleDictionaryExtension<PosterObject>();

        public override void CleanupContent()
        {
            foreach (KeyValuePair<string, PosterObject> kvp in extend.dictionary)
            {
                UnityEngine.Object.Destroy(kvp.Value);
            }
            extend.dictionary.Clear();
            LevelLoaderPlugin.Instance.posterAliases.extends.Remove(extend);
        }

        public override void ClearAndCleanupEntriesNotInPackage(EditorCustomContentPackage package)
        {
            List<EditorCustomContentEntry> posterEntries = package.GetAllOfTypes(handledTypes);
            List<string> posterEntriesKeyedForRemoval = new List<string>();
            foreach (KeyValuePair<string, PosterObject> kvp in extend.dictionary)
            {
                if (posterEntries.Find(x => x.id == kvp.Key) == null)
                {
                    posterEntriesKeyedForRemoval.Add(kvp.Key);
                }
            }
            for (int i = 0; i < posterEntriesKeyedForRemoval.Count; i++)
            {
                UnityEngine.Object.Destroy(extend.dictionary[posterEntriesKeyedForRemoval[i]]);
                extend.dictionary.Remove(posterEntriesKeyedForRemoval[i]);
            }
        }

        public abstract PosterObject GeneratePosterObject(string id, string text);

        public override void LoadFromPackage(EditorCustomContentPackage package)
        {
            LevelLoaderPlugin.Instance.posterAliases.AddExtensionIfNotPresent(extend);
            List<EditorCustomContentEntry> posterEntries = package.GetAllOfTypes(handledTypes);
            foreach (EditorCustomContentEntry entry in posterEntries)
            {
                if (extend.dictionary.ContainsKey(entry.id)) continue; // the texture is already loaded
                PosterObject posterObj = GeneratePosterObject(entry.id, Encoding.Unicode.GetString(entry.GetData()));
                extend.dictionary.Add(entry.id, posterObj);
            }
        }

        public override bool AddElementOfType(EditorCustomContentEntry entry)
        {
            if (extend.dictionary.ContainsKey(entry.id)) return false;
            LevelLoaderPlugin.Instance.posterAliases.AddExtensionIfNotPresent(extend);
            PosterObject posterObj = GeneratePosterObject(entry.id, Encoding.Unicode.GetString(entry.GetData()));
            extend.dictionary.Add(entry.id, posterObj);
            return true;
        }

        public override void ClearEntriesNotInEditor(EditorController edCont, EditorCustomContentPackage package)
        {
            List<EditorCustomContentEntry> entriesQueuedForDeletion = new List<EditorCustomContentEntry>();
            List<EditorCustomContentEntry> posterEntries = GetHandledEntries(package);
            foreach (EditorCustomContentEntry entry in posterEntries)
            {
                if (edCont.levelData.posters.Count(x => x.type == entry.id) == 0)
                {
                    entriesQueuedForDeletion.Add(entry);
                }
            }
            entriesQueuedForDeletion.Do(x => package.entries.Remove(x));
        }

        public override int EditorUsingElementCount(EditorController edCont, string id)
        {
            return edCont.levelData.posters.Count(x => x.type == id);
        }

        public override int EditorRemoveAllUsing(EditorController edCont, EditorCustomContentPackage package, string id)
        {
            edCont.AddUndo();
            int deleted = 0;
            foreach (var item in edCont.levelData.posters.Where(x => x.type == id).ToList())
            {
                if (item.OnDelete(edCont.levelData))
                {
                    deleted++;
                }
            }
            package.entries.RemoveAll(x => x.id == id);
            UnityEngine.Object.Destroy(extend.dictionary[id]);
            extend.dictionary.Remove(id);
            return deleted;
        }
    }

    public class CustomBaldiSaysPosterContentHandler : CustomTextPosterContentHandler
    {
        public CustomBaldiSaysPosterContentHandler()
        {
            handledTypes = new string[] { "baldisaysposter" };
        }

        public override PosterObject GeneratePosterObject(string id, string text)
        {
            return LevelStudioPlugin.Instance.GenerateBaldiSaysPoster(id, text);
        }
    }

    public class CustomChalkboardPosterContentHandler : CustomTextPosterContentHandler
    {
        public CustomChalkboardPosterContentHandler()
        {
            handledTypes = new string[] { "chalkboardposter" };
        }

        public override PosterObject GeneratePosterObject(string id, string text)
        {
            return LevelStudioPlugin.Instance.GenerateChalkPoster(id, text);
        }
    }

    public class BulletInPosterContentHandler : CustomTextPosterContentHandler
    {
        protected BaldiFonts font;
        public BulletInPosterContentHandler(string[] handledTypes, BaldiFonts fnt)
        {
            this.handledTypes = handledTypes;
            font = fnt;
        }

        public BulletInPosterContentHandler(string handledType, BaldiFonts fnt) : this(new string[] { handledType }, fnt)
        {
        }

        public override PosterObject GeneratePosterObject(string id, string text)
        {
            return LevelStudioPlugin.Instance.GenerateBulletInPoster(id, text, font);
        }
    }

    public class BillboardContentHandler : EditorCustomContentHandler
    {
        public ExtensibleDictionaryExtension<GameObject> objectExtension = new ExtensibleDictionaryExtension<GameObject>();
        public ExtensibleDictionaryExtension<EditorBasicObject> editorVisualExtension = new ExtensibleDictionaryExtension<EditorBasicObject>();
        public Dictionary<string, UnityEngine.Object[]> toCleanUp = new Dictionary<string, UnityEngine.Object[]>();

        public BillboardContentHandler()
        {
            handledTypes = new string[] { "billboard" };
        }

        public virtual void InitializeExtensions()
        {
            LevelLoaderPlugin.Instance.basicObjects.AddExtensionIfNotPresent(objectExtension);
            LevelStudioPlugin.Instance.basicObjectDisplays.AddExtensionIfNotPresent(editorVisualExtension);
        }

        public override bool AddElementOfType(EditorCustomContentEntry entry)
        {
            if (objectExtension.dictionary.ContainsKey(entry.id)) return false;
            InitializeExtensions();
            BillboardData data;
            if (entry.usingFilePath)
            {
                data = JsonConvert.DeserializeObject<BillboardData>(File.ReadAllText(Path.Combine(LevelStudioPlugin.customBillboardPath, entry.filePath)));
                data.FillInTexturesFromFolder(Path.GetDirectoryName(Path.Combine(LevelStudioPlugin.customBillboardPath, entry.filePath)));
            }
            else
            {
                BinaryReader reader = new BinaryReader(new MemoryStream(entry.GetData()));
                data = BillboardData.ReadFrom(reader);
            }
            HandleAndAddBillboard(entry.id, data);
            return true;
        }

        public virtual void HandleAndAddBillboard(string key, BillboardData data)
        {
            (GameObject, UnityEngine.Object[]) tuple = data.GenerateGameObject(false);
            GameObject obj = tuple.Item1;
            objectExtension.dictionary.Add(key, obj);
            toCleanUp.Add(key, tuple.Item2);
            EditorBasicObject generatedBasicObject = EditorInterface.AddObjectVisual(null, obj, true);
            SphereCollider tempCollider = generatedBasicObject.gameObject.AddComponent<SphereCollider>();
            tempCollider.radius = 1f;
            generatedBasicObject.editorCollider = tempCollider;
            editorVisualExtension.dictionary.Add(key, generatedBasicObject);
        }

        public override void CleanupContent()
        {
            string[] keys = toCleanUp.Keys.ToArray();
            foreach (var key in keys)
            {
                CleanupEntry(key);
            }
        }

        public virtual void CleanupEntry(string key)
        {
            if (!toCleanUp.ContainsKey(key)) throw new Exception("Attempted to cleanup entry not present in cleanup dictionary!");
            UnityEngine.Object.Destroy(objectExtension.dictionary[key]);
            UnityEngine.Object.Destroy(editorVisualExtension.dictionary[key]);
            toCleanUp[key].Do(val => UnityEngine.Object.Destroy(val));
            toCleanUp.Remove(key);
            objectExtension.dictionary.Remove(key);
            editorVisualExtension.dictionary.Remove(key);
        }

        public override void ClearAndCleanupEntriesNotInPackage(EditorCustomContentPackage package)
        {
            List<EditorCustomContentEntry> objectEntries = package.GetAllOfTypes(handledTypes);
            List<string> objectEntriesKeyedForRemoval = new List<string>();
            foreach (KeyValuePair<string, UnityEngine.Object[]> kvp in toCleanUp)
            {
                if (objectEntries.Find(x => x.id == kvp.Key) == null)
                {
                    objectEntriesKeyedForRemoval.Add(kvp.Key);
                }
            }
            for (int i = 0; i < objectEntriesKeyedForRemoval.Count; i++)
            {
                CleanupEntry(objectEntriesKeyedForRemoval[i]);
            }
        }

        public override void ClearEntriesNotInEditor(EditorController edCont, EditorCustomContentPackage package)
        {
            List<EditorCustomContentEntry> entriesQueuedForDeletion = new List<EditorCustomContentEntry>();
            List<EditorCustomContentEntry> objectEntries = GetHandledEntries(package);
            foreach (EditorCustomContentEntry entry in objectEntries)
            {
                if (edCont.levelData.objects.Count(x => x.prefab == entry.id) == 0)
                {
                    entriesQueuedForDeletion.Add(entry);
                }
            }
            entriesQueuedForDeletion.Do(x => package.entries.Remove(x));
        }

        public override int EditorRemoveAllUsing(EditorController edCont, EditorCustomContentPackage package, string id)
        {
            edCont.AddUndo();
            int deleted = 0;
            foreach (var item in edCont.levelData.objects.Where(x => x.prefab == id).ToList())
            {
                if (item.OnDelete(edCont.levelData))
                {
                    deleted++;
                }
            }
            package.entries.RemoveAll(x => x.id == id);
            CleanupEntry(id);
            return deleted;
        }

        public override int EditorUsingElementCount(EditorController edCont, string id)
        {
            int count = 0;
            foreach (var item in edCont.levelData.objects.Where(x => x.prefab == id).ToList())
            {
                if (item.OnDelete(edCont.levelData))
                {
                    count++;
                }
            }
            return count;
        }

        public override void LoadFromPackage(EditorCustomContentPackage package)
        {
            InitializeExtensions();
            List<EditorCustomContentEntry> entries = package.GetAllOfTypes(handledTypes);
            foreach (EditorCustomContentEntry entry in entries)
            {
                AddElementOfType(entry);
            }
        }
    }
}
