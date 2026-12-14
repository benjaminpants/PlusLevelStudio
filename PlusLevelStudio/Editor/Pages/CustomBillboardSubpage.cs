using PlusLevelStudio.CustomContent;
using PlusLevelStudio.Editor.Tools;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PlusLevelStudio.Editor.Pages
{
    public class CustomBillboardObjectTool : ObjectTool, IDeletableTool
    {
        public CustomBillboardObjectTool(string type, Sprite sprite, float offset) : base(type, sprite, offset)
        {
        }

        public void RequestDelete(bool shouldConfirm)
        {
            throw new NotImplementedException();
        }
    }
    public class CustomBillboardSubpage : CustomContentGenericSubpage
    {
        protected string[] _handledTypes = new string[] { "billboard" };
        public override string[] handledTypes => _handledTypes;

        public override AbstractToolboxSubPage MakeCopy()
        {
            return new CustomBillboardSubpage()
            {
                tools = new List<EditorTool>(tools)
            };
        }

        protected override void CheckForAndRefreshToolListSpecific(EditorController controller, EditorCustomContentHandler handler, string handlerName, HashSet<string> foundKeys)
        {
            if (handlerName != "billboard") throw new NotImplementedException("Unknown handler: " + handlerName);
            BillboardContentHandler billHandler = (BillboardContentHandler)handler;
        }

        protected override string GetContentIdFromTool(EditorTool tool)
        {
            if (tool is ObjectTool obTool)
            {
                return obTool.type;
            }
            throw new NotImplementedException(tool.GetType() + " CustomBillboardSubpage not implemented!");
        }
    }
}
