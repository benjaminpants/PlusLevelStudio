using PlusLevelStudio.CustomContent;
using PlusLevelStudio.UI;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PlusLevelStudio.Editor.Tools.Customs
{
    public abstract class CustomContentToolBase : TextPopupAndSwitchTool
    {
        protected abstract string fileExtension { get; }
        protected abstract string folderPath { get; }
        protected abstract string contentIdPrefix { get; }
        protected abstract string toolIdPrefix { get; }

        public override UIExchangeHandler CreatePopUp()
        {
            return EditorController.Instance.CreateUIFileBrowser(folderPath, lastUsedText, fileExtension, false, OnSubmit);
        }

        public override bool OnSubmit(string path)
        {
            EditorCustomContentHelpers.GetRelativePathsAndID(folderPath, path, out string relativePath, out string relativePathNoExtension, out string idSuff);
            string currentId = contentIdPrefix + idSuff;
            if (EditorController.Instance.customContentPackage.entries.Find(x => x.id == currentId) != null)
            {
                lastUsedText = relativePathNoExtension;
                EditorTool foundTool = EditorController.Instance.FindToolViaID(toolIdPrefix + currentId);
                if (foundTool == null)
                {
                    Debug.LogWarning("No tool with id " + toolIdPrefix + currentId + " found. What? Switching to null...");
                    EditorController.Instance.SwitchToTool(null);
                    return true;
                }
                SetTargetTool(foundTool);
                return true;
            }
            EditorTool toSwitchTo = OnUncreatedCCSubmit(path, relativePath, relativePathNoExtension, currentId);
            if (toSwitchTo == null) return false;
            SetTargetTool(toSwitchTo);
            return true;
        }

        public abstract EditorTool OnUncreatedCCSubmit(string path, string relativePath, string relativePathNoExtension, string id);
    }
}
