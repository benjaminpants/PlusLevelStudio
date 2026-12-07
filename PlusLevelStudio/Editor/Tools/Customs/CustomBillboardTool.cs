using PlusLevelStudio.CustomContent;
using System;
using System.Collections.Generic;
using System.Text;

namespace PlusLevelStudio.Editor.Tools.Customs
{
    public class CustomBillboardTool : CustomContentToolBase
    {
        public override string id => "custom_billboard";

        protected override string fileExtension => "json";

        protected override string folderPath => LevelStudioPlugin.customBillboardPath;

        protected override string contentIdPrefix => "cstm_bb_ob_";

        protected override string toolIdPrefix => "object_";

        public override EditorTool OnUncreatedCCSubmit(string path, string relativePath, string relativePathNoExtension, string id)
        {
            EditorCustomContentEntry entry = new EditorCustomContentEntry("billboard", id, relativePath);
            if (EditorController.Instance.customContent.GetHandlerFor("billboard").AddElementOfType(entry))
            {
                EditorController.Instance.customContentPackage.entries.Add(entry);
            }
            return EditorController.Instance.FindToolViaID(toolIdPrefix + id);
        }
    }
}
