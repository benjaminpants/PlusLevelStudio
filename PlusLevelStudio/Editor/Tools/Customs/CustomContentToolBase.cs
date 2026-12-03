using PlusLevelStudio.CustomContent;
using PlusLevelStudio.UI;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PlusLevelStudio.Editor.Tools.Customs
{
    public abstract class CustomContentToolBase : EditorTool
    {
        protected UIExchangeHandler currentPopup;
        protected string lastUsedFile;
        protected abstract string fileExtension { get; }
        protected abstract string folderPath { get; }
        protected abstract string contentIdPrefix { get; }
        protected abstract string toolIdPrefix { get; }
        protected int frameDelay = 0;
        protected EditorTool queuedTool = null;
        public override void Begin()
        {
            currentPopup = EditorController.Instance.CreateUIFileBrowser(folderPath, lastUsedFile, fileExtension, false, OnSubmitRaw);
        }

        public override void Update()
        {
            if (frameDelay > 0)
            {
                if (frameDelay == 1)
                {
                    EditorController.Instance.SwitchToTool(queuedTool);
                    queuedTool = null;
                }
                frameDelay--;
                return;
            }
            if (currentPopup == null)
            {
                EditorController.Instance.SwitchToTool(null);
            }
        }

        public override bool Cancelled()
        {
            return true;
        }

        public override void Exit()
        {
            queuedTool = null;
            frameDelay = 0;
            currentPopup = null;
        }

        public override bool MousePressed()
        {
            return false;
        }

        public override bool MouseReleased()
        {
            return false;
        }

        protected bool OnSubmitRaw(string path)
        {
            EditorCustomContentHelpers.GetRelativePathsAndID(folderPath, path, out string relativePath, out string relativePathNoExtension, out string idSuff);
            string currentId = contentIdPrefix + idSuff;
            if (EditorController.Instance.customContentPackage.entries.Find(x => x.id == currentId) != null)
            {
                lastUsedFile = relativePathNoExtension;
                EditorTool foundTool = EditorController.Instance.FindToolViaID(toolIdPrefix + currentId);
                if (foundTool == null)
                {
                    Debug.LogWarning("No tool with id " + toolIdPrefix + currentId + " found. What? Switching to null...");
                    EditorController.Instance.SwitchToTool(null);
                    return true;
                }
                frameDelay = 2;
                queuedTool = foundTool;
                return true;
            }
            EditorTool toSwitchTo = OnSubmit(path, relativePath, relativePathNoExtension, currentId);
            if (toSwitchTo == null) return false;
            frameDelay = 2;
            queuedTool = toSwitchTo;
            return true;
        }

        public abstract EditorTool OnSubmit(string path, string relativePath, string relativePathNoExtension, string id);
    }
}
