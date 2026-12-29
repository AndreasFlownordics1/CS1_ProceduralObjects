using System;
using System.Collections.Generic;
using System.IO;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// Reads the outlines of letters from a font file of the computer. Unity can also draw letters, but only on the graphics card and a little
    /// different on each computer. Here a sign looks the same everywhere, and sharp in every size.
    /// </summary>
    public sealed class TrueType
    {
        /// <summary>One line or curve of an outline, in units of the font. The y axis goes up from the line the letters stand on.</summary>
        public struct Stroke
        {
            public float X0, Y0, X1, Y1, X2, Y2;
            /// <summary>It bends towards the point in the middle.</summary>
            public bool Curved;

            /// <summary>Makes a range of x so wide that this lies in it.</summary>
            public void Reach(ref float low, ref float high)
            {
                low = Math.Min(low, Math.Min(X0, X2));
                high = Math.Max(high, Math.Max(X0, X2));
                float bend = X0 - 2f * X1 + X2, t = bend == 0f ? 0f : (X0 - X1) / bend;
                if (!Curved || t <= 0f || t >= 1f) return;
                float x = (1f - t) * (1f - t) * X0 + 2f * t * (1f - t) * X1 + t * t * X2;
                low = Math.Min(low, x);
                high = Math.Max(high, x);
            }

            /// <summary>The same from the bottom to the top.</summary>
            public void ReachUp(ref float low, ref float high) { new Stroke { X0 = Y0, X1 = Y1, X2 = Y2, Curved = Curved }.Reach(ref low, ref high); }
        }

        private const int DeepestPart = 6;
        /// <summary>A font with signs in place of letters, such as Wingdings, has them this much further on.</summary>
        private const int Signs = 0xF000;

        private readonly string _path;
        /// <summary>
        /// Which picture belongs to which letter, the same for letters with larger numbers, where the pictures begin, how wide they are, and
        /// which pairs of them stand closer.
        /// </summary>
        private readonly byte[] _map, _far, _places, _steps, _pairs;
        private readonly int _glyphs, _wide, _pairsAt, _pairCount;
        private readonly long _outlines;
        private readonly bool _longPlaces, _signs;
        private readonly Dictionary<int, Stroke[]> _letters = new Dictionary<int, Stroke[]>();
        private FileStream _file;

        /// <summary>How many units are as high as the size of the font.</summary>
        public readonly int Units;
        /// <summary>How high a capital letter is, in units. 0 when the font has pictures in place of letters.</summary>
        public readonly float Capital;
        /// <summary>How far its letters reach above and below the line that they stand on, in units.</summary>
        public readonly float Above, Below;

        /// <param name="number">Which one, when there are several fonts in the file.</param>
        public TrueType(string path, int number)
        {
            _path = path;
            using (FontFile f = new FontFile(path))
            {
                f.Choose(number);
                foreach (string need in new string[] { "head", "maxp", "cmap", "loca", "glyf", "hhea", "hmtx" }) if (!f.Has(need)) throw new InvalidDataException("The font has no table " + need + ".");
                byte[] head = f.All("head");
                Units = FontFile.U16(head, 18);
                _longPlaces = FontFile.U16(head, 50) != 0;
                _glyphs = FontFile.U16(f.All("maxp"), 4);
                byte[] lines = f.All("hhea");
                _wide = FontFile.U16(lines, 34);
                Above = Math.Max(Units / 4f, FontFile.S16(lines, 4));
                Below = Math.Max(0f, -FontFile.S16(lines, 6));
                _outlines = f.Start("glyf");
                _places = f.All("loca");
                _steps = f.All("hmtx");
                byte[] map = f.All("cmap");
                _map = Map(map, out _signs);
                _far = Far(map);
                _pairs = Pairs(f.All("kern"), out _pairsAt, out _pairCount);
            }
            if (_signs || !Has('H') || !Has('n')) return;
            foreach (Stroke s in Letter('H')) Capital = Math.Max(Capital, Math.Max(s.Y0, s.Y2));
            if (Capital < Units / 4f || Capital > Units * 2f) Capital = 0f;
        }

        public bool Has(int c) { return Number(c) != 0; }

        /// <summary>From where one letter begins to where the next one does.</summary>
        public int Step(int c) { return FontFile.U16(_steps, Math.Min(Number(c), _wide - 1) * 4); }

        /// <summary>The outline of a letter. The line between the inside and the outside always has the inside on the same hand.</summary>
        public Stroke[] Letter(int c)
        {
            Stroke[] strokes;
            if (_letters.TryGetValue(c, out strokes)) return strokes;
            List<Stroke> found = new List<Stroke>();
            using (_file = FontFile.Open(_path)) Glyph(Number(c), 1f, 0f, 0f, 1f, 0f, 0f, found, 0);
            return _letters[c] = found.ToArray();
        }

        // Which letters it has

        /// <summary>The table with the letters that take 16 bits, which is nearly all of them.</summary>
        private static byte[] Map(byte[] all, out bool signs)
        {
            int best = 0, good = 0;
            for (int i = 0, n = FontFile.U16(all, 2); i < n; i++)
            {
                int system = FontFile.U16(all, 4 + i * 8), kind = FontFile.U16(all, 6 + i * 8), at = (int)FontFile.U32(all, 8 + i * 8);
                int now = system == 3 && kind == 1 ? 3 : system == 0 ? 2 : system == 3 && kind == 0 ? 1 : 0;
                if (now <= good || at + 16 > all.Length || FontFile.U16(all, at) != 4) continue;
                best = at;
                good = now;
            }
            signs = good == 1;
            // Some fonts give a wrong length for it, so it goes on to the end.
            byte[] map = new byte[good == 0 ? 0 : all.Length - best];
            Buffer.BlockCopy(all, best, map, 0, map.Length);
            return map;
        }

        /// <summary>The table with all letters, when there is one. It says which of them lie in a row, and where the row of their pictures begins.</summary>
        private static byte[] Far(byte[] all)
        {
            for (int i = 0, n = FontFile.U16(all, 2); i < n; i++)
            {
                int system = FontFile.U16(all, 4 + i * 8), at = (int)FontFile.U32(all, 8 + i * 8);
                if (system != 3 && system != 0 || at + 16 > all.Length || FontFile.U16(all, at) != 12) continue;
                byte[] far = new byte[Math.Min((long)FontFile.U32(all, at + 12) * 12, all.Length - at - 16)];
                Buffer.BlockCopy(all, at + 16, far, 0, far.Length);
                return far;
            }
            return new byte[0];
        }

        /// <summary>The number of the picture of a letter. 0 is the box that is drawn for letters the font does not have.</summary>
        private int Number(int c)
        {
            if (c <= char.MaxValue)
            {
                int number = Find(c);
                return number == 0 && _signs && c < 0x100 ? Find(c + Signs) : number;
            }
            for (int low = 0, high = _far.Length / 12 - 1; low <= high;)
            {
                int middle = (low + high) / 2, first = (int)FontFile.U32(_far, middle * 12), last = (int)FontFile.U32(_far, middle * 12 + 4);
                if (c > last) low = middle + 1;
                else if (c < first) high = middle - 1;
                else
                {
                    int number = (int)FontFile.U32(_far, middle * 12 + 8) + c - first;
                    return number < _glyphs ? number : 0;
                }
            }
            return 0;
        }

        private int Find(int c)
        {
            if (_map.Length == 0) return 0;
            int twice = FontFile.U16(_map, 6), low = 0, high = twice / 2 - 1;
            // The first part that ends at the letter or after it.
            while (low < high)
            {
                int middle = (low + high) / 2;
                if (FontFile.U16(_map, 14 + middle * 2) < c) low = middle + 1; else high = middle;
            }
            int number = low * 2 < twice && c <= FontFile.U16(_map, 14 + low * 2) ? At(low * 2, twice, c) : 0;
            return number < _glyphs ? number : 0;
        }

        private int At(int part, int twice, int c)
        {
            int start = FontFile.U16(_map, 16 + twice + part);
            if (c < start) return 0;
            int add = FontFile.U16(_map, 16 + twice * 2 + part), offsetAt = 16 + twice * 3 + part, offset = FontFile.U16(_map, offsetAt);
            if (offset == 0) return c + add & 0xffff;
            int at = offsetAt + offset + (c - start) * 2, number = at + 2 <= _map.Length ? FontFile.U16(_map, at) : 0;
            return number == 0 ? 0 : number + add & 0xffff;
        }

        /// <summary>Every letter and sign that it has, in the order of their numbers.</summary>
        public List<int> All()
        {
            List<int> all = new List<int>();
            int twice = _map.Length == 0 ? 0 : FontFile.U16(_map, 6);
            for (int i = 0; i < twice; i += 2)
                for (int c = FontFile.U16(_map, 16 + twice + i), last = FontFile.U16(_map, 14 + i); c <= last && c < 0xffff; c++)
                {
                    char letter = (char)(_signs && c >= Signs ? c - Signs : c);
                    if (letter > ' ' && letter != '\u00a0' && !char.IsControl(letter) && !char.IsSurrogate(letter) && At(i, twice, c) != 0) all.Add(letter);
                }
            for (int i = 0; i < _far.Length; i += 12)
                for (int c = Math.Max(char.MaxValue + 1, (int)FontFile.U32(_far, i)), last = Math.Min(0x10ffff, (int)FontFile.U32(_far, i + 4)); c <= last; c++) all.Add(c);
            return all;
        }

        // Pairs of letters

        /// <summary>The pairs in the old kind of table. They lie in order.</summary>
        private static byte[] Pairs(byte[] all, out int at, out int count)
        {
            at = count = 0;
            if (all == null || all.Length < 18 || FontFile.U16(all, 0) != 0 || FontFile.U16(all, 2) < 1) return null;
            // Only the first part, for letters beside each other.
            int kind = FontFile.U16(all, 8);
            if ((kind & 0xff07) != 1) return null;
            count = Math.Min(FontFile.U16(all, 10), (all.Length - 18) / 6);
            at = 18;
            return all;
        }

        /// <summary>How much further apart than usual two letters stand, in units. It is below zero for an A and a V.</summary>
        public int Apart(int left, int right)
        {
            if (_pairs == null) return 0;
            uint both = (uint)Number(left) << 16 | (uint)Number(right);
            for (int low = 0, high = _pairCount - 1; low <= high;)
            {
                int middle = (low + high) / 2;
                uint now = FontFile.U32(_pairs, _pairsAt + middle * 6);
                if (now == both) return FontFile.S16(_pairs, _pairsAt + middle * 6 + 4);
                if (now < both) low = middle + 1; else high = middle - 1;
            }
            return 0;
        }

        // The pictures

        private void Glyph(int number, float a, float b, float c, float d, float dx, float dy, List<Stroke> to, int depth)
        {
            if (number >= _glyphs || depth > DeepestPart) return;
            long at = Place(number), next = Place(number + 1);
            if (next <= at) return;
            byte[] picture = FontFile.Part(_file, _outlines + at, (int)(next - at));
            int outlines = FontFile.S16(picture, 0);
            if (outlines < 0) Parts(picture, a, b, c, d, dx, dy, to, depth);
            else Outlines(picture, outlines, a, b, c, d, dx, dy, to);
        }

        private long Place(int number) { return _longPlaces ? (long)FontFile.U32(_places, number * 4) : FontFile.U16(_places, number * 2) * 2; }

        /// <summary>A letter made of others, such as an e with its accent.</summary>
        private void Parts(byte[] p, float a, float b, float c, float d, float dx, float dy, List<Stroke> to, int depth)
        {
            int flags, at = 10;
            do
            {
                flags = FontFile.U16(p, at);
                int number = FontFile.U16(p, at + 2);
                float x, y, pa = 1f, pb = 0f, pc = 0f, pd = 1f;
                at += 4;
                if ((flags & 1) != 0) { x = FontFile.S16(p, at); y = FontFile.S16(p, at + 2); at += 4; }
                else { x = (sbyte)p[at]; y = (sbyte)p[at + 1]; at += 2; }
                if ((flags & 2) == 0) x = y = 0f;
                if ((flags & 8) != 0) { pa = pd = FontFile.S16(p, at) / 16384f; at += 2; }
                else if ((flags & 0x40) != 0) { pa = FontFile.S16(p, at) / 16384f; pd = FontFile.S16(p, at + 2) / 16384f; at += 4; }
                else if ((flags & 0x80) != 0) { pa = FontFile.S16(p, at) / 16384f; pb = FontFile.S16(p, at + 2) / 16384f; pc = FontFile.S16(p, at + 4) / 16384f; pd = FontFile.S16(p, at + 6) / 16384f; at += 8; }
                Glyph(number, a * pa + c * pb, b * pa + d * pb, a * pc + c * pd, b * pc + d * pd, a * x + c * y + dx, b * x + d * y + dy, to, depth + 1);
            }
            while ((flags & 0x20) != 0);
        }

        private static void Outlines(byte[] p, int outlines, float a, float b, float c, float d, float dx, float dy, List<Stroke> to)
        {
            int at = 10;
            int[] ends = new int[outlines];
            for (int i = 0; i < outlines; i++, at += 2) ends[i] = FontFile.U16(p, at);
            int count = outlines == 0 ? 0 : ends[outlines - 1] + 1;
            if (count == 0) return;
            at += 2 + FontFile.U16(p, at);
            byte[] flags = new byte[count];
            for (int i = 0; i < count; i++)
            {
                flags[i] = p[at++];
                if ((flags[i] & 8) == 0) continue;
                for (int again = p[at++]; again > 0 && i + 1 < count; again--, i++) flags[i + 1] = flags[i];
            }
            float[] xs = Numbers(p, ref at, flags, 2, 16), ys = Numbers(p, ref at, flags, 4, 32);
            for (int i = 0; i < count; i++)
            {
                float x = xs[i], y = ys[i];
                xs[i] = a * x + c * y + dx;
                ys[i] = b * x + d * y + dy;
            }
            for (int o = 0, first = 0; o < outlines; first = ends[o++] + 1) Around(xs, ys, flags, first, ends[o] - first + 1, to);
        }

        private static float[] Numbers(byte[] p, ref int at, byte[] flags, int small, int same)
        {
            float[] all = new float[flags.Length];
            int now = 0;
            for (int i = 0; i < flags.Length; i++)
            {
                if ((flags[i] & small) != 0) now += (flags[i] & same) != 0 ? p[at++] : -p[at++];
                else if ((flags[i] & same) == 0) { now += FontFile.S16(p, at); at += 2; }
                all[i] = now;
            }
            return all;
        }

        /// <summary>One closed line. A point that is not on it pulls the curve towards itself, and between two such there is one on the line.</summary>
        private static void Around(float[] xs, float[] ys, byte[] flags, int first, int count, List<Stroke> to)
        {
            if (count < 2) return;
            int start = 0;
            while (start < count && (flags[first + start] & 1) == 0) start++;
            float x, y;
            if (start < count) { x = xs[first + start]; y = ys[first + start]; }
            else { start = 0; x = (xs[first] + xs[first + count - 1]) / 2f; y = (ys[first] + ys[first + count - 1]) / 2f; start = -1; }
            float beginX = x, beginY = y, pullX = 0f, pullY = 0f;
            bool pull = false;
            for (int k = 1; k <= count; k++)
            {
                bool last = k == count && start >= 0;
                int i = first + (start + k) % count;
                float nx = last ? beginX : xs[i], ny = last ? beginY : ys[i];
                bool on = last || (flags[i] & 1) != 0;
                if (on)
                {
                    to.Add(new Stroke { X0 = x, Y0 = y, X1 = pullX, Y1 = pullY, X2 = nx, Y2 = ny, Curved = pull });
                    x = nx;
                    y = ny;
                    pull = false;
                    continue;
                }
                if (pull)
                {
                    float mx = (pullX + nx) / 2f, my = (pullY + ny) / 2f;
                    to.Add(new Stroke { X0 = x, Y0 = y, X1 = pullX, Y1 = pullY, X2 = mx, Y2 = my, Curved = true });
                    x = mx;
                    y = my;
                }
                pullX = nx;
                pullY = ny;
                pull = true;
            }
            if (pull || x != beginX || y != beginY) to.Add(new Stroke { X0 = x, Y0 = y, X1 = pullX, Y1 = pullY, X2 = beginX, Y2 = beginY, Curved = pull });
        }
    }

    /// <summary>Fills outlines, with soft edges.</summary>
    public sealed class Ink
    {
        public readonly int Width, Height;
        /// <summary>By how much the covered part changes from one pixel to the next. A line at the right edge writes past the row, so it has two more.</summary>
        private readonly float[] _sums;

        public Ink(int width, int height)
        {
            Width = width;
            Height = height;
            _sums = new float[(width + 2) * height];
        }

        /// <summary>Draws an outline: a point (x, y) of the font lands on (x * across + left, y * up + line).</summary>
        public void Draw(TrueType.Stroke[] outline, float across, float up, float left, float line)
        {
            foreach (TrueType.Stroke s in outline)
            {
                float x0 = s.X0 * across + left, y0 = s.Y0 * up + line, x2 = s.X2 * across + left, y2 = s.Y2 * up + line;
                if (!s.Curved) { Line(x0, y0, x2, y2); continue; }
                float x1 = s.X1 * across + left, y1 = s.Y1 * up + line, bend = Math.Abs(x0 - 2f * x1 + x2) + Math.Abs(y0 - 2f * y1 + y2);
                int parts = Math.Min(32, 1 + (int)Math.Ceiling(Math.Sqrt(bend * 2f)));
                float x = x0, y = y0;
                for (int i = 1; i <= parts; i++)
                {
                    float t = (float)i / parts, r = 1f - t, nx = r * r * x0 + 2f * r * t * x1 + t * t * x2, ny = r * r * y0 + 2f * r * t * y1 + t * t * y2;
                    Line(x, y, nx, ny);
                    x = nx;
                    y = ny;
                }
            }
        }

        /// <summary>
        /// Every line changes how much is covered from where it is to the right end of its rows. Only that change is written down, and the sum
        /// from the left gives the covered part of each pixel exactly.
        /// </summary>
        private void Line(float x0, float y0, float x1, float y1)
        {
            if (y0 == y1) return;
            float way = 1f;
            if (y0 > y1)
            {
                float swap = x0; x0 = x1; x1 = swap;
                swap = y0; y0 = y1; y1 = swap;
                way = -1f;
            }
            if (y1 <= 0f || y0 >= Height) return;
            float slope = (x1 - x0) / (y1 - y0), x = y0 < 0f ? x0 - y0 * slope : x0;
            for (int row = Math.Max(0, (int)y0), last = Math.Min(Height, (int)Math.Ceiling(y1)); row < last; row++)
            {
                float tall = Math.Min(row + 1, y1) - Math.Max(row, y0), next = x + slope * tall;
                Row(row * (Width + 2), Inside(Math.Min(x, next)), Inside(Math.Max(x, next)), way * tall);
                x = next;
            }
        }

        private float Inside(float x) { return Math.Max(0f, Math.Min(Width, x)); }

        private void Row(int row, float from, float to, float tall)
        {
            float before = 0f;
            for (int i = (int)from, last = (int)Math.Ceiling(to); i <= last; i++)
            {
                float covered = tall * (Right(i + 1, from, to) - Right(i, from, to));
                _sums[row + i] += covered - before;
                before = covered;
            }
        }

        /// <summary>How much lies between a line that goes evenly from one x to another and a place to the right of it, on average.</summary>
        private static float Right(float place, float from, float to)
        {
            if (place <= from) return 0f;
            return place >= to ? place - (from + to) / 2f : (place - from) * (place - from) / (2f * (to - from));
        }

        /// <summary>How much of each pixel is covered, from 0 to 1, row by row from the lowest one.</summary>
        public float[] Take()
        {
            float[] covered = new float[Width * Height];
            for (int y = 0; y < Height; y++)
            {
                float sum = 0f;
                for (int x = 0; x < Width; x++)
                {
                    sum += _sums[y * (Width + 2) + x];
                    covered[y * Width + x] = Math.Min(1f, Math.Abs(sum));
                }
            }
            return covered;
        }
    }
}
