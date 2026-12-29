using System;
using System.Collections.Generic;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>For those who make fonts: works out how much closer than usual each two letters can stand, such as an A and a V.</summary>
    public sealed partial class PictureFont
    {
        /// <summary>How far in from the side of a letter the room beside it counts, as a part of the height of a line, and how much of it is used.</summary>
        private const float Deep = 0.3f, Used = 0.7f;
        /// <summary>The most is half of the narrower letter, so that the letters on both sides of a dot do not run into each other.</summary>
        private const float OfLetter = 0.5f;
        /// <summary>The fonts with more letters than this are Chinese or Japanese, where every letter has a square of its own.</summary>
        private const int MostLetters = 1000;
        /// <summary>From here on, a pixel is a part of the letter and not only its soft edge.</summary>
        private const byte Seen = 128;
        private const string PairKey = "krng";
        private const int Empty = -1;

        /// <summary>How many empty pixels there are on both sides of a letter in each row, or <see cref="Empty"/> for a row with nothing in it.</summary>
        private sealed class Sides { public int Wide; public int[] Left, Right; }

        private static bool IsPair(string line) { return line.TrimStart().StartsWith(PairKey, StringComparison.Ordinal); }

        /// <summary>How many distances between letters the file of a font has.</summary>
        public static int PairsIn(IEnumerable<string> lines)
        {
            int n = 0;
            foreach (string line in lines) if (IsPair(line)) n++;
            return n;
        }

        /// <summary>The lines of the file, with the distances between its letters worked out anew at the end. All other lines stay as they are.</summary>
        /// <param name="pairs">How many pairs of letters stand closer in the normal style.</param>
        public List<string> Fit(IEnumerable<string> lines, out int pairs)
        {
            List<string> all = new List<string>();
            foreach (string line in lines) if (!IsPair(line)) all.Add(line);
            while (all.Count > 0 && all[all.Count - 1].Trim().Length == 0) all.RemoveAt(all.Count - 1);
            all.Add("");

            List<int> letters = All(Normal);
            letters.RemoveAll(delegate(int c) { return _places[c] >= MostLetters; });
            Sides[][] sides = new Sides[3][];
            for (int s = 0; s < 3; s++) sides[s] = s == Normal || HasStyle(s) ? letters.ConvertAll<Sides>(delegate(int c) { return Look(c, s); }).ToArray() : sides[Normal];
            float deep = Deep * Height;
            pairs = 0;
            for (int i = 0; i < letters.Count; i++)
                for (int k = 0; k < letters.Count; k++)
                {
                    int normal = Fits(sides[Normal][i], sides[Normal][k], deep);
                    int bold = sides[Bold] == sides[Normal] ? normal : Fits(sides[Bold][i], sides[Bold][k], deep), italic = sides[Italic] == sides[Normal] ? normal : Fits(sides[Italic][i], sides[Italic][k], deep);
                    if (normal > 0) pairs++;
                    int a = _places[letters[i]], b = _places[letters[k]];
                    // The old mod knows these names and no others.
                    if (normal == bold && normal == italic) Add(all, "NormalItalicBold", a, b, normal);
                    else if (normal == italic) { Add(all, "NormalItalic", a, b, normal); Add(all, "Bold", a, b, bold); }
                    else if (normal == bold) { Add(all, "NormalBold", a, b, normal); Add(all, "Italic", a, b, italic); }
                    else { Add(all, "Normal", a, b, normal); Add(all, "Italic", a, b, italic); Add(all, "Bold", a, b, bold); }
                }
            return all;
        }

        private static void Add(List<string> lines, string styles, int a, int b, int closer) { if (closer != 0) lines.Add(PairKey + styles + "(" + a + "," + b + ") = " + closer); }

        /// <summary>How much closer two letters can stand. One pixel is not worth a line in the file.</summary>
        private static int Fits(Sides a, Sides b, float deep)
        {
            if (a == null || b == null) return 0;
            float least = float.MaxValue, room = 0f;
            int rows = 0;
            for (int y = 0; y < a.Right.Length; y++)
            {
                if (a.Right[y] == Empty || b.Left[y] == Empty) continue;
                float free = a.Right[y] + b.Left[y];
                least = Math.Min(least, free);
                room += Math.Min(free, deep);
                rows++;
            }
            // Two that are nowhere beside each other, such as a dot and a quotation mark, stay as they are.
            int closer = rows == 0 ? 0 : (int)Math.Min(Math.Min(least, room / rows * Used + 0.5f), Math.Min(a.Wide, b.Wide) * OfLetter);
            return closer > 1 ? closer : 0;
        }

        /// <summary>Null when there is nothing to see, and for letters that are joined to the ones beside them.</summary>
        private Sides Look(int c, int style)
        {
            foreach (char[] forms in _joined.Values) if (Array.IndexOf(forms, (char)c) >= 0) return null;
            Cut cut = Find(c, style);
            int[] left = new int[Height], right = new int[Height];
            bool any = false;
            for (int y = 0; y < Height; y++)
            {
                int first = 0, last = cut.Width - 1;
                while (first < cut.Width && At(c, style, cut.Left + first, y).a < Seen) first++;
                while (last > first && At(c, style, cut.Left + last, y).a < Seen) last--;
                bool there = first < cut.Width;
                left[y] = there ? first : Empty;
                right[y] = there ? cut.Width - 1 - last : Empty;
                any |= there;
            }
            return any ? new Sides { Wide = cut.Width, Left = Near(left), Right = Near(right) } : null;
        }

        /// <summary>The rows right above and below count too, so that letters do not touch at their corners.</summary>
        private static int[] Near(int[] rows)
        {
            int[] near = new int[rows.Length];
            for (int y = 0; y < rows.Length; y++)
            {
                near[y] = rows[y];
                for (int n = Math.Max(0, y - 1); n <= y + 1 && n < rows.Length; n++) if (rows[n] != Empty && (near[y] == Empty || rows[n] < near[y])) near[y] = rows[n];
            }
            return near;
        }
    }
}
