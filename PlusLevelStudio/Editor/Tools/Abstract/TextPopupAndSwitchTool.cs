using PlusLevelStudio.CustomContent;
using PlusLevelStudio.Editor.SettingsUI;
using PlusLevelStudio.UI;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PlusLevelStudio.Editor.Tools
{
    /// <summary>
    /// A tool that pops up UI and returns text. Typically used for custom tools to pull up a customization box, create the tool/custom asset, and then switch to that tool.
    /// </summary>
    public abstract class TextPopupAndSwitchTool : EditorTool
    {
        protected UIExchangeHandler currentPopup;
        protected string lastUsedText;
        private bool canSwitchTool = true;
        private bool toolReady = false;
        private EditorTool queuedTool = null;
        public abstract UIExchangeHandler CreatePopUp();

        public override void Begin()
        {
            toolReady = false;
            canSwitchTool = true;
            currentPopup = CreatePopUp();
        }

        public void SetTargetTool(EditorTool tool)
        {
            queuedTool = tool;
            toolReady = true;
        }

        public override void Update()
        {
            if (canSwitchTool && toolReady)
            {
                EditorController.Instance.SwitchToTool(queuedTool);
                queuedTool = null;
                return;
            }
            if (currentPopup == null && !toolReady)
            {
                EditorController.Instance.SwitchToTool(null);
            }
        }

        public abstract bool OnSubmit(string text);

        public override void Exit()
        {
            queuedTool = null;
            canSwitchTool = true;
            toolReady = false;
            currentPopup = null;
        }

        // due to some weirdness with how clicks are handled, if we switch tools while a mouse button is down, it will treat it as another click, potentially causing the tool to instantly switch to place mode.
        public override bool MousePressed()
        {
            canSwitchTool = false;
            return false;
        }

        public override bool MouseReleased()
        {
            canSwitchTool = true;
            return false;
        }

        public override bool Cancelled()
        {
            return false;
        }
    }
}
