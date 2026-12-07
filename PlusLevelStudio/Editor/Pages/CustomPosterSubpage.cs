using HarmonyLib;
using PlusLevelStudio.CustomContent;
using PlusLevelStudio.Editor.Tools;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PlusLevelStudio.Editor.Pages
{
    public class PremadeCustomImagePosterTool : PosterTool, IDeletableTool
    {
        public string fileName;
        public string assetType;
        public override string titleKey => fileName;
        public override string descKey => "Ed_Tool_GenericCustomDesc";

        public PremadeCustomImagePosterTool(string fileName, string assetType, string type, Sprite sprite) : base(type, sprite)
        {
            this.assetType = assetType;
            this.fileName = fileName;
            frameOverride = LevelStudioPlugin.Instance.uiAssetMan.Get<Sprite>("SlotIndividualCustom");
        }

        public void RequestDelete(bool shouldConfirm)
        {
            EditorCustomContentHandler handler = EditorController.Instance.customContent.GetHandlerFor(assetType);
            if (!shouldConfirm)
            {
                handler.EditorRemoveAllUsing(EditorController.Instance, EditorController.Instance.customContentPackage, type);
                EditorController.Instance.ForceToolsRefresh();
                return;
            }
            int usingCount = handler.EditorUsingElementCount(EditorController.Instance, type);
            if (usingCount == 0) { RequestDelete(false); return; }
            EditorController.Instance.CreateUIPopup(String.Format(LocalizationManager.Instance.GetLocalizedText("Ed_Menu_CustomAssetDeleteWarning"), usingCount), () => { RequestDelete(false); }, null);
        }
    }

    public class PremadeCustomPosterTool : PosterTool, IDeletableTool
    {
        public string title;
        public string text;
        public string assetType;
        public override string titleKey => title;
        public override string descKey => text;

        public PremadeCustomPosterTool(string title, string text, string assetType, string type, Sprite sprite) : base(type, sprite)
        {
            this.assetType = assetType;
            this.title = title;
            this.text = text;
            frameOverride = LevelStudioPlugin.Instance.uiAssetMan.Get<Sprite>("SlotIndividualCustom");
        }

        public void RequestDelete(bool shouldConfirm)
        {
            EditorCustomContentHandler handler = EditorController.Instance.customContent.GetHandlerFor(assetType);
            if (!shouldConfirm)
            {
                handler.EditorRemoveAllUsing(EditorController.Instance, EditorController.Instance.customContentPackage, type);
                EditorController.Instance.ForceToolsRefresh();
                return;
            }
            int usingCount = handler.EditorUsingElementCount(EditorController.Instance, type);
            if (usingCount == 0) { RequestDelete(false); return; }
            EditorController.Instance.CreateUIPopup(String.Format(LocalizationManager.Instance.GetLocalizedText("Ed_Menu_CustomAssetDeleteWarning"), usingCount), () => { RequestDelete(false); }, null);
        }
    }

    public class CustomPosterSubpage : CustomContentSubpage<PosterTool>
    {
        protected string[] _handledTypes = new string[] { "imageposter", "baldisaysposter", "chalkboardposter", "bulletinposter", "bulletinsmallposter" };
        public override string[] handledTypes => _handledTypes;

        public override AbstractToolboxSubPage MakeCopy()
        {
            return new CustomPosterSubpage()
            {
                tools = new List<EditorTool>(tools)
            };
        }

        protected override void CheckForAndRefreshToolListSpecific(EditorController controller, EditorCustomContentHandler handler, string handlerName, HashSet<string> foundKeys)
        {
            if (handlerName == "imageposter") { HandleImagePoster(controller, (CustomImagePosterContentHandler)handler, foundKeys); return; }
            if (!(handler is CustomTextPosterContentHandler)) throw new NotImplementedException("Unknown handled custom poster type: " + handler.GetType().Name);
            RefreshForTextPosterHandler(controller, (CustomTextPosterContentHandler)handler, handlerName, foundKeys);
        }

        protected void HandleImagePoster(EditorController controller, CustomImagePosterContentHandler imageHandler, HashSet<string> foundKeys)
        {
            foreach (var kvp in imageHandler.extend.dictionary)
            {
                foundKeys.Add(kvp.Key);
                if (customTools.Find(x => kvp.Key == x.type) == null)
                {
                    EditorCustomContentEntry entry = controller.customContentPackage.entries.Find(x => x.id == kvp.Key);
                    string filePath = kvp.Key;
                    if (entry.usingFilePath)
                    {
                        filePath = entry.filePath;
                    }
                    customTools.Add(new PremadeCustomImagePosterTool(filePath, "imageposter", kvp.Key, LevelStudioPlugin.Instance.GenerateOrGetSmallPosterSprite(kvp.Value, false))
                    {
                        frameOverride = LevelStudioPlugin.Instance.uiAssetMan.Get<Sprite>("SlotIndividualCustom")
                    });
                }
            }
        }

        protected void RefreshForTextPosterHandler(EditorController controller, CustomTextPosterContentHandler handler, string handlerName, HashSet<string> foundKeys)
        {
            string namePre = handlerName;
            switch (handlerName)
            {
                case "baldisaysposter":
                    namePre = "Baldi Says #";
                    break;
                case "chalkboardposter":
                    namePre = "Chalkboard #";
                    break;
                case "bulletinposter":
                    namePre = "Bulletin #";
                    break;
                case "bulletinsmallposter":
                    namePre = "Bulletin Small #";
                    break;
            }
            foreach (var kvp in handler.extend.dictionary)
            {
                foundKeys.Add(kvp.Key);
                if (customTools.Find(x => kvp.Key == x.type) == null)
                {
                    customTools.Add(new PremadeCustomPosterTool(namePre + kvp.Key.GetHashCode(), kvp.Value.textData[0].textKey, handlerName, kvp.Key, LevelStudioPlugin.Instance.GenerateOrGetSmallPosterSprite(kvp.Value, false))
                    {
                        frameOverride = LevelStudioPlugin.Instance.uiAssetMan.Get<Sprite>("SlotIndividualCustom")
                    });
                }
            }
        }

        protected override string GetContentIdFromTool(PosterTool tool)
        {
            return tool.type;
        }
    }
}
