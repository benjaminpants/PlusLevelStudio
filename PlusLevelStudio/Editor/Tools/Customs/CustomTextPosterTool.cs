using PlusLevelStudio.CustomContent;
using PlusLevelStudio.Editor.SettingsUI;
using PlusLevelStudio.UI;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PlusLevelStudio.Editor.Tools.Customs
{
    public abstract class CustomTextPosterTool : EditorTool
    {
        protected UIExchangeHandler currentPopup;
        public abstract string basePosterId { get; }
        public abstract string posterEntryType { get; }
        public override abstract string id { get; }
        protected string lastUsedText;
        protected int frameDelay = 0;
        protected EditorTool queuedTool = null;
        public abstract CustomPosterSettingsUI CreatePosterSettings();

        internal CustomTextPosterTool()
        {
            sprite = LevelStudioPlugin.Instance.uiAssetMan.Get<Sprite>("Tools/" + id);
        }

        public CustomTextPosterTool(Sprite sprite)
        {
            this.sprite = sprite;
        }

        public override void Begin()
        {
            CustomPosterSettingsUI posterSettings = CreatePosterSettings();
            posterSettings.onSubmit = OnSubmit;
            if (!string.IsNullOrEmpty(lastUsedText))
            {
                posterSettings.typableText.text = lastUsedText;
            }
            currentPopup = posterSettings;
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

        public bool OnSubmit(string text)
        {
            string currentId = basePosterId + text.Replace(" ", "_").Replace("<", "_").Replace(">", "_"); //not really the best way of calculating an id but honestly really the only one i have
            frameDelay = 2;
            lastUsedText = text;
            if (EditorController.Instance.customContentPackage.entries.Find(x => x.id == currentId) != null)
            {
                queuedTool = EditorController.Instance.FindToolViaID("poster_" + currentId);
                return true;
            }
            EditorCustomContentEntry entry = new EditorCustomContentEntry(posterEntryType, currentId, Encoding.Unicode.GetBytes(text));
            EditorController.Instance.customContent.GetHandlerFor(posterEntryType).AddElementOfType(entry);
            EditorController.Instance.customContentPackage.entries.Add(entry);
            queuedTool = EditorController.Instance.FindToolViaID("poster_" + currentId);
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

        public override bool Cancelled()
        {
            return true;
        }
    }
}
