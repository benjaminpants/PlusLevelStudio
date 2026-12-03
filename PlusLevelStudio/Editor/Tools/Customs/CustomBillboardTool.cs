using System;
using System.Collections.Generic;
using System.Text;

namespace PlusLevelStudio.Editor.Tools.Customs
{
    public class CustomBillboardTool : PlaceAndRotateTool
    {
        public override string id => "custom_billboard";

        public override void Begin()
        {
            //currentPopup = EditorController.Instance.CreateUIFileBrowser(LevelStudioPlugin.customBillboardPath, lastUsedFile, "png", false, OnSubmit);
        }

        protected override bool TryPlace(IntVector2 position, Direction dir)
        {
            throw new NotImplementedException();
        }
    }
}
