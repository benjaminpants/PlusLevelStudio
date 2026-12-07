using HarmonyLib;
using PlusLevelStudio.CustomContent;
using PlusLevelStudio.Editor.Tools;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PlusLevelStudio.Editor.Pages
{
    /// <summary>
    /// CustomContentSubpage but with the type as EditorTool.
    /// </summary>
    public abstract class CustomContentGenericSubpage : CustomContentSubpage<EditorTool>
    {

    }

    /// <summary>
    /// Represents a Toolbox page for custom/dynamic tools created through the CustomContent system.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public abstract class CustomContentSubpage<T> : AbstractToolboxSubPage where T : EditorTool
    {
        public List<EditorTool> tools = new List<EditorTool>();
        public List<T> customTools = new List<T>();
        public abstract string[] handledTypes { get; }

        public override bool Add(EditorTool tool)
        {
            tools.Add(tool);
            return true;
        }

        public override bool AddToStart(EditorTool tool)
        {
            tools.Insert(0, tool);
            return true;
        }

        public override int GetCount(EditorController controller)
        {
            return tools.Count + customTools.Count;
        }

        public override string GetName()
        {
            return LocalizationManager.Instance.GetLocalizedText("Ed_SubCategory_Custom");
        }

        public override bool Remove(EditorTool tool)
        {
            if (tools.Remove(tool)) return true;
            if (customTools.Contains(tool))
            {
                CleanupCustomTool((T)tool);
                return true;
            }
            return false;
        }

        public override bool RemoveById(string toolId)
        {
            throw new NotImplementedException();
        }

        public override bool InsertRangeAfterId(string id, IEnumerable<EditorTool> tools)
        {
            throw new NotImplementedException();
        }

        public override void ResetState()
        {
            while (customTools.Count > 0)
            {
                CleanupCustomTool(customTools[0]);
            }
        }

        protected abstract string GetContentIdFromTool(T tool);

        protected void CheckForAndRefreshToolList(EditorController controller)
        {
            HashSet<string> foundKeys = new HashSet<string>();

            for (int i = 0; i < handledTypes.Length; i++)
            {
                EditorCustomContentHandler handler = controller.customContent.GetHandlerFor(handledTypes[i]);
                CheckForAndRefreshToolListSpecific(controller, handler, handledTypes[i], foundKeys);
            }

            List<T> toClean = new List<T>();
            foreach (T tool in customTools)
            {
                if (!foundKeys.Contains(GetContentIdFromTool(tool)))
                {
                    toClean.Add(tool);
                }
            }
            toClean.Do(x => CleanupCustomTool(x));
        }

        protected abstract void CheckForAndRefreshToolListSpecific(EditorController controller, EditorCustomContentHandler handler, string handlerName, HashSet<string> foundKeys);

        /// <summary>
        /// Cleans up a custom tools asset. By default destroys the sprite and associated texture.
        /// </summary>
        /// <param name="tool"></param>
        protected virtual void CleanupCustomToolAssets(T tool)
        {
            if (tool.sprite == null) return;
            GameObject.Destroy(tool.sprite.texture);
            GameObject.Destroy(tool.sprite);
        }

        /// <summary>
        /// Removes a custom tools assets and cleans it from the toolbar and customTools list.
        /// </summary>
        /// <param name="tool"></param>
        public virtual void CleanupCustomTool(T tool)
        {
            CleanupCustomToolAssets(tool);
            customTools.Remove(tool);
            EditorController.Instance?.PurgeFromToolbar(tool);
        }

        public override bool IncludeInAll()
        {
            return true;
        }

        public override EditorTool[] GetTools(EditorController controller)
        {
            List<EditorTool> combinedTools = new List<EditorTool>();
            CheckForAndRefreshToolList(controller);
            combinedTools.AddRange(customTools);
            combinedTools.Reverse();
            combinedTools.AddRange(tools);
            return combinedTools.ToArray();
        }
    }
}
