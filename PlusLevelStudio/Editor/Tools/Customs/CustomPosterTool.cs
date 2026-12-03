using MTM101BaldAPI;
using MTM101BaldAPI.AssetTools;
using PlusLevelStudio.CustomContent;
using PlusLevelStudio.UI;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PlusLevelStudio.Editor.Tools.Customs
{
    public class CustomPosterTool : CustomContentToolBase
    {
        public override string id => "custom_imageposter";

        protected override string fileExtension => "png";

        protected override string folderPath => LevelStudioPlugin.customPostersPath;

        protected override string contentIdPrefix => "cstm_simple_";

        protected override string toolIdPrefix => "poster_";

        public CustomPosterTool()
        {
            sprite = LevelStudioPlugin.Instance.uiAssetMan.Get<Sprite>("Tools/" + id);
        }

        public override EditorTool OnUncreatedCCSubmit(string path, string relativePath, string relativePathNoExtension, string currentId)
        {
            Texture2D texture = AssetLoader.TextureFromFile(path);
            if ((texture.width != 256) || (texture.height != 256))
            {
                UnityEngine.Object.Destroy(texture);
                EditorController.Instance.TriggerError("Ed_Error_MustBe256");
                return null;
            }
            UnityEngine.Object.Destroy(texture);
            lastUsedText = relativePathNoExtension;
            EditorCustomContentEntry entry = new EditorCustomContentEntry("imageposter", currentId, relativePath);
            if (EditorController.Instance.customContent.GetHandlerFor("imageposter").AddElementOfType(entry))
            {
                EditorController.Instance.customContentPackage.entries.Add(entry);
            }
            return EditorController.Instance.FindToolViaID(toolIdPrefix + currentId);
        }
    }

    public class CustomPosterToolLegacy : PlaceAndRotateTool
    {
        public override string id => "custom_imageposter";
        protected UIExchangeHandler currentPopup;
        protected bool posterSelected = false;
        protected bool onWaitFrame = false;
        protected string lastUsedFile = string.Empty;
        protected string currentId = string.Empty;

        public CustomPosterToolLegacy()
        {
            sprite = LevelStudioPlugin.Instance.uiAssetMan.Get<Sprite>("Tools/" + id);
        }

        public override void Begin()
        {
            currentPopup = EditorController.Instance.CreateUIFileBrowser(LevelStudioPlugin.customPostersPath, lastUsedFile, "png", false, OnSubmit);
        }

        public virtual bool OnSubmit(string path)
        {
            EditorCustomContentHelpers.GetRelativePathsAndID(LevelStudioPlugin.customPostersPath, path, out string relativePath, out string relativePathNoExtension, out string idSuff);
            currentId = "cstm_simple_" + idSuff;
            // check to make sure the entry doesn't already exist
            if (EditorController.Instance.customContentPackage.entries.Find(x => x.id == currentId) != null)
            {
                lastUsedFile = relativePathNoExtension;
                posterSelected = true;
                onWaitFrame = true;
                return true;
            }
            Texture2D texture = AssetLoader.TextureFromFile(path);
            if ((texture.width != 256) || (texture.height != 256))
            {
                UnityEngine.Object.Destroy(texture);
                EditorController.Instance.TriggerError("Ed_Error_MustBe256");
                return false;
            }
            UnityEngine.Object.Destroy(texture);
            lastUsedFile = relativePathNoExtension;
            posterSelected = true;
            onWaitFrame = true;
            EditorCustomContentEntry entry = new EditorCustomContentEntry("imageposter", currentId, relativePath);
            if (EditorController.Instance.customContent.GetHandlerFor("imageposter").AddElementOfType(entry))
            {
                EditorController.Instance.customContentPackage.entries.Add(entry);
            }
            return true;
        }

        public override void Exit()
        {
            posterSelected = false;
            currentId = string.Empty;
            currentPopup = null;
            base.Exit();
        }

        public override void Update()
        {
            if (onWaitFrame)
            {
                onWaitFrame = false;
                return;
            }
            if (!posterSelected)
            {
                EditorController.Instance.selector.DisableSelection();
                if (currentPopup == null)
                {
                    EditorController.Instance.SwitchToTool(null);
                }
                return;
            }
            base.Update();
        }

        protected override bool TryPlace(IntVector2 position, Direction dir)
        {
            if (EditorController.Instance.levelData.WallFree(position, dir, false))
            {
                EditorController.Instance.AddUndo();
                PosterPlacement poster = new PosterPlacement();
                poster.position = position;
                poster.direction = dir;
                poster.type = currentId;
                EditorController.Instance.levelData.posters.Add(poster);
                EditorController.Instance.AddVisual(poster);
                SoundPlayOneshot("Slap");
                return true;
            }
            return false;
        }

        public override bool MousePressed()
        {
            if (!posterSelected) return false;
            if (onWaitFrame) return false;
            return base.MousePressed();
        }

        public override bool ValidLocation(IntVector2 position)
        {
            if (!base.ValidLocation(position)) return false;
            for (int i = 0; i < 4; i++)
            {
                if (EditorController.Instance.levelData.WallFree(position, (Direction)i, false)) return true;
            }
            return false;
        }
    }
}
