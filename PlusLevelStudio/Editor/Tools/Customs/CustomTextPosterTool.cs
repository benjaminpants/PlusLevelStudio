using PlusLevelStudio.CustomContent;
using PlusLevelStudio.Editor.SettingsUI;
using PlusLevelStudio.UI;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PlusLevelStudio.Editor.Tools.Customs
{
    public abstract class CustomTextPosterTool : TextPopupAndSwitchTool
    {
        public abstract string basePosterId { get; }
        public abstract string posterEntryType { get; }
        public override abstract string id { get; }
        public abstract CustomPosterSettingsUI CreatePosterSettings();

        public override UIExchangeHandler CreatePopUp()
        {
            CustomPosterSettingsUI posterSettings = CreatePosterSettings();
            posterSettings.onSubmit = OnSubmit;
            if (!string.IsNullOrEmpty(lastUsedText))
            {
                posterSettings.typableText.text = lastUsedText;
            }
            return posterSettings;
        }

        internal CustomTextPosterTool()
        {
            sprite = LevelStudioPlugin.Instance.uiAssetMan.Get<Sprite>("Tools/" + id);
        }

        public CustomTextPosterTool(Sprite sprite)
        {
            this.sprite = sprite;
        }

        public override bool OnSubmit(string text)
        {
            string currentId = basePosterId + text.Replace(" ", "_").Replace("<", "_").Replace(">", "_"); //not really the best way of calculating an id but honestly really the only one i have
            lastUsedText = text;
            if (EditorController.Instance.customContentPackage.entries.Find(x => x.id == currentId) != null)
            {
                SetTargetTool(EditorController.Instance.FindToolViaID("poster_" + currentId));
                return true;
            }
            EditorCustomContentEntry entry = new EditorCustomContentEntry(posterEntryType, currentId, Encoding.Unicode.GetBytes(text));
            EditorController.Instance.customContent.GetHandlerFor(posterEntryType).AddElementOfType(entry);
            EditorController.Instance.customContentPackage.entries.Add(entry);
            SetTargetTool(EditorController.Instance.FindToolViaID("poster_" + currentId));
            return true;
        }
    }
}
