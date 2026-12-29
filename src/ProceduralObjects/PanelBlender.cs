using System;
using System.IO;
using ColossalFramework.UI;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>The line on the page More that takes shapes out to other 3D programs.</summary>
    public sealed partial class Panel
    {
        private const int BlenderFold = 17;

        private void BuildBlender(View v)
        {
            if (!S.Has(Function.Blender)) return;
            Func<bool> can = delegate { return _studio.CanTakeOut; }, open = delegate { return _open == BlenderFold && can(); }, there = delegate { return open() && File.Exists(_studio.ShapeFile); };
            AddFold(v, FoldGap, BlenderFold, Text.InBlender, Text.InBlenderHelp, Empty).Needed = can;
            UIButton back = AddButtons(v, FoldGap, open, new string[] { Text.SendShape, Text.GetShape }, new string[] { Text.SendShapeHelp, Text.GetShapeHelp }, _studio.TakeShapeOut, _studio.BringShapeBack)[1];
            UILabel name = AddWords(v, FoldGap, "file", there);
            name.textColor = UiKit.Light;
            AddWords(v, 0, Text.ShapeByItself, there);
            v.Refresh.Add(delegate
            {
                if (!open()) return;
                back.isEnabled = there();
                back.opacity = back.isEnabled ? 1f : 0.4f;
                if (back.isEnabled) name.text = _kit.Fit(Path.GetFileName(_studio.ShapeFile), 13, false, Inner);
            });
            AddButtons(v, FoldGap, open, new string[] { Text.ThingsFolder }, new string[] { Text.ShapesFolderHelp }, delegate { MissingList.OpenFolder(Library.Shapes); });
        }
    }
}
