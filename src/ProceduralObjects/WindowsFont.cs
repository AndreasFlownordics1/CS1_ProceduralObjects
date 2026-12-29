using System;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// Any other font of the computer. Its letters stand as far from each other as the one who drew them wanted, and its capital letters are as
    /// high as those of Arial, so a sign keeps its size when it gets another font.
    /// </summary>
    public sealed class WindowsFont : OutlineFont
    {
        public WindowsFont(string name, TrueType normal, TrueType bold, TrueType italic, Func<int, int, TrueType> other) : base(normal, bold, italic, other)
        {
            Name = name;
            Spacing = 3;
            int step = normal.Step(' ');
            Space = step > 0 && normal.Capital > 0f ? Math.Max(4f, step * Capital / normal.Capital) : 13f;
        }

        public override float Closer(int left, int right, int style)
        {
            Letter a = Get(left, style), b = Get(right, style);
            return Spacing - a.After - b.Before - (a.From == b.From && a.From != null ? a.From.Apart(left, right) * a.Across : 0f);
        }
    }
}
