using System;
using System.Collections.Generic;
using System.Text;

namespace PlusLevelStudio.Editor.Tools
{
    /// <summary>
    /// If this interface is implemented onto an EditorTool, a button will appear, and RequestDelete will be called.
    /// </summary>
    internal interface IDeletableTool
    {
        void RequestDelete(bool shouldConfirm);
    }
}
