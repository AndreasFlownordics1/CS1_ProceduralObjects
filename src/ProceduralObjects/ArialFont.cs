using System;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// Arial. The old mod had it as one small picture for each letter, and the signs in old cities were made to fit those. Here the letters come
    /// from the font in Windows, but each of them gets the room it always had.
    /// </summary>
    public sealed class ArialFont : OutlineFont
    {
        /// <summary>The size of the letters, in the small pixels of <see cref="Lettering"/>.</summary>
        private const float Size = 51f;
        /// <summary>The outline of a capital letter is a little lower than it was in the pictures.</summary>
        private const float Taller = Capital / 36.52f;
        /// <summary>A pixel is empty when no more than this of it is covered.</summary>
        private const float Empty = 0.02f;

        /// <summary>How wide each of these letters has been until now, in the three styles.</summary>
        private const string Measured = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789!\"#$%&'()*+,-./:;<=>?@[\\]^_{|}~\u00e0\u00e1\u00e4\u00e5\u00e2\u00e3\u00ec\u00ed\u00ef\u00ee\u00f2\u00f3\u00f6\u00f8\u00f4\u00f5\u0153\u00e8\u00e9\u00eb\u00ea\u00f9\u00fa\u00fc\u00fb\u00f0\u00ff\u00f1\u00df\u00e7\u00b5\u00a7\u20ac\u00a3\u00b0\u00a4\u00b2";
        private static readonly int[][] Widths =
        {
            new int[] { 35, 27, 31, 30, 27, 24, 34, 29, 5, 20, 30, 22, 35, 29, 34, 27, 34, 32, 28, 29, 29, 37, 44, 33, 33, 29, 24, 23, 24, 23, 24, 16, 23, 22, 5, 11, 22, 5, 37, 22, 24, 23, 23, 15, 22, 13, 22, 25, 39, 26, 26, 23, 24, 13, 23, 24, 25, 24, 24, 23, 24, 24, 5, 14, 27, 25, 39, 31, 5, 12, 12, 18, 24, 5, 14, 5, 15, 5, 5, 24, 24, 24, 24, 45, 10, 15, 10, 20, 29, 15, 4, 15, 26, 24, 24, 24, 24, 24, 24, 9, 9, 14, 16, 24, 24, 24, 25, 24, 24, 41, 24, 24, 24, 24, 22, 22, 22, 22, 24, 26, 22, 26, 24, 22, 24, 27, 26, 14, 25, 16 },
            new int[] { 35, 31, 32, 31, 27, 24, 35, 29, 7, 23, 33, 25, 35, 29, 36, 28, 37, 33, 30, 29, 29, 35, 47, 34, 35, 29, 24, 25, 24, 25, 24, 18, 25, 24, 7, 13, 24, 7, 39, 24, 27, 25, 25, 17, 25, 16, 24, 27, 39, 28, 27, 24, 24, 16, 24, 24, 26, 24, 24, 24, 24, 24, 7, 19, 28, 24, 38, 34, 7, 12, 12, 18, 24, 8, 14, 7, 14, 7, 8, 25, 26, 25, 26, 46, 13, 14, 13, 24, 29, 16, 5, 16, 27, 24, 24, 24, 24, 24, 24, 11, 11, 17, 15, 27, 27, 27, 27, 27, 27, 44, 24, 24, 24, 24, 24, 24, 24, 24, 27, 27, 24, 25, 24, 24, 25, 27, 27, 16, 26, 14 },
            new int[] { 32, 30, 32, 35, 33, 31, 35, 36, 12, 24, 36, 25, 41, 36, 34, 34, 34, 35, 30, 30, 33, 31, 45, 42, 31, 32, 24, 25, 25, 28, 25, 19, 27, 25, 12, 20, 27, 12, 39, 25, 25, 27, 25, 20, 24, 14, 25, 24, 36, 27, 29, 24, 25, 17, 25, 25, 26, 25, 24, 24, 25, 24, 11, 15, 27, 26, 38, 29, 7, 16, 16, 18, 24, 8, 14, 5, 24, 9, 12, 25, 24, 25, 21, 45, 20, 10, 21, 22, 30, 21, 4, 20, 25, 24, 24, 24, 24, 24, 25, 13, 15, 15, 16, 25, 25, 25, 26, 25, 25, 44, 25, 25, 25, 25, 25, 25, 25, 25, 25, 29, 25, 27, 25, 29, 26, 31, 28, 14, 25, 16 }
        };

        public ArialFont(string name, TrueType normal, TrueType bold, TrueType italic, Func<int, int, TrueType> other) : base(normal, bold, italic, other)
        {
            Name = name;
            Space = 17;
            Spacing = 3;
        }

        protected override void Fit(Letter l, int c, int style, float low, float high)
        {
            if (l.From != Own(c, style)) { base.Fit(l, c, style, low, high); return; }
            float scale = Size / l.From.Units;
            int known = c > char.MaxValue ? -1 : Measured.IndexOf((char)c);
            l.Up = scale * Taller;
            l.Width = known >= 0 ? Widths[style][known] : Math.Max(1, (int)((high - low) * scale + 0.7f));
            l.Across = l.Width / (high - low);
            l.Start = low;
        }

        // Distances

        /// <summary>
        /// Two letters move together until they are about to touch in one of the rows, and then a part of the way back. Round and slanting letters
        /// come closer than straight ones by themselves, so those get a little less room at their sides.
        /// </summary>
        public override float Closer(int left, int right, int style)
        {
            Letter a = Measure(left, style), b = Measure(right, style);
            int gap = (int)a.Width;
            for (int y = 0; y < Height; y++) gap = Math.Min(gap, a.Right[y] + b.Left[y]);
            return (float)Math.Floor(gap * 5f / 7f);
        }

        private Letter Measure(int c, int style)
        {
            Letter l = Get(c, style);
            if (l.Left != null) return l;
            // Only a letter in Arial's own list has a width that is a whole number.
            int wide = Math.Max(1, (int)l.Width);
            Ink ink = new Ink(wide, Height);
            ink.Draw(l.Outline, l.Across, l.Up, -l.Start * l.Across, l.Foot);
            float[] covered = ink.Take();
            l.Left = new int[Height];
            l.Right = new int[Height];
            int lowest = -1, highest = -1;
            for (int y = 0; y < Height; y++)
            {
                int first = -1, last = -1;
                for (int x = 0; x < wide; x++)
                {
                    if (covered[y * wide + x] <= Empty) continue;
                    if (first < 0) first = x;
                    last = x;
                }
                // A row with nothing in it is open to the middle from both sides.
                l.Left[y] = first < 0 ? wide / 2 : first;
                l.Right[y] = wide - (first < 0 ? wide / 2 : last);
                if (first < 0) continue;
                if (lowest < 0) lowest = y;
                highest = y;
            }
            Less(l.Left, highest - lowest >= 5);
            Less(l.Right, highest - lowest >= 6);
            return l;
        }

        private static void Less(int[] side, bool tall)
        {
            int low = int.MaxValue, high = 0;
            foreach (int gap in side) { low = Math.Min(low, gap); high = Math.Max(high, gap); }
            int less = high - low > 9 ? 0 : high - low > 5 ? 1 : tall ? 3 : 2;
            for (int i = 0; i < side.Length; i++) side[i] -= less;
        }
    }
}
