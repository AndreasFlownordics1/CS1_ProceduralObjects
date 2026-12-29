using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>The pixels of a picture from the lowest row up.</summary>
    public sealed class Pixels
    {
        public int Width, Height;
        public Color32[] Colors;
    }

    /// <summary>
    /// A font that somebody made for the old mod: a .pofont file with settings, and a picture for each style with ten letters in a row. Each
    /// letter has a square of its own, with two empty pixels between them.
    /// </summary>
    public sealed partial class PictureFont : Lettering
    {
        /// <summary>The order of the letters in the pictures when the file does not say it.</summary>
        private const string Usual = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz\u00e0\u00e1\u00e4\u00e5\u00e2\u00e3\u00ec\u00ed\u00ef\u00ee\u00f2\u00f3\u00f6\u00f8\u00f4\u00f5\u0153\u00e8\u00e9\u00eb\u00ea\u00f9\u00fa\u00fc-\u00fb\u00f0&\u00ff'\u00f1\u00df\u00e7,!.?:0123456789+=%\u00b5#\u00a7\u20ac$\u00a3;<>\"\u00b0@(){}/\\_*[]\u00a4^\u00b2|~";
        private const int InRow = 10, Gap = 2;

        public readonly string Path;
        private readonly Pixels[] _pictures = new Pixels[3];
        private readonly string[] _files = new string[3];
        private readonly Dictionary<long, int>[] _closer = { new Dictionary<long, int>(), new Dictionary<long, int>(), new Dictionary<long, int>() };
        private readonly Dictionary<char, char[]> _joined = new Dictionary<char, char[]>();
        private readonly Dictionary<int, Cut>[] _cuts = { new Dictionary<int, Cut>(), new Dictionary<int, Cut>(), new Dictionary<int, Cut>() };
        private readonly Dictionary<int, int> _places = new Dictionary<int, int>();
        private bool _ownColors;

        /// <summary>Where a letter lies in its picture.</summary>
        private struct Cut { public int Left, Width; }

        /// <summary>Reads the settings. The pictures come with <see cref="Load"/>, when somebody writes with it.</summary>
        public PictureFont(string path, string[] lines)
        {
            Path = path;
            string order = Usual;
            foreach (string line in lines)
            {
                int equals = line.IndexOf('=');
                string key = (equals < 0 ? line : line.Substring(0, equals)).Trim(), value = equals < 0 ? "" : line.Substring(equals + 1).Trim();
                switch (key)
                {
                    case "name": Name = value; break;
                    case "normal": _files[Normal] = value; break;
                    case "italic": _files[Italic] = value; break;
                    case "bold": _files[Bold] = value; break;
                    case "spaceWidth": Space = Whole(value); break;
                    case "defaultSpacing": Spacing = Whole(value); break;
                    case "charSize": Height = Whole(value); break;
                    case "characters": order = Letters(value); break;
                    case "disableColorOverwriting": _ownColors = value.ToLowerInvariant() == "true"; break;
                    default:
                        if (key.StartsWith(PairKey, StringComparison.Ordinal)) Pair(key, value);
                        else if (key.StartsWith("ArabicCharacters", StringComparison.Ordinal)) Joined(key);
                        break;
                }
            }
            if (Name == null || _files[Normal] == null || Height <= 0) throw new InvalidDataException("The font has no name, no picture or no size.");
            // Without both of the others there is only the normal style.
            if (_files[Bold] == null || _files[Italic] == null) _files[Bold] = _files[Italic] = null;
            for (int i = order.Length - 1; i >= 0; i--) _places[order[i]] = i;
        }

        /// <summary>Only the name of the font in a file, or null.</summary>
        public static string NameIn(string file)
        {
            using (StreamReader r = new StreamReader(file))
                for (string line = r.ReadLine(); line != null; line = r.ReadLine())
                {
                    int equals = line.IndexOf('=');
                    if (equals > 0 && line.Substring(0, equals).Trim() == "name") return line.Substring(equals + 1).Trim();
                }
            return null;
        }

        /// <summary>The file of a font and its pictures, for somebody who wants to copy them.</summary>
        public static List<string> Files(string file)
        {
            List<string> all = new List<string> { file };
            new PictureFont(file, File.ReadAllLines(file)).Load(delegate(string p) { if (File.Exists(p)) all.Add(p); return null; });
            return all;
        }

        private static int Whole(string s) { return int.Parse(s, NumberStyles.Integer, CultureInfo.InvariantCulture); }

        private static string Letters(string numbers)
        {
            StringBuilder s = new StringBuilder();
            foreach (string n in numbers.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries)) s.Append(Letter(n));
            return s.ToString();
        }

        private static char Letter(string number) { return (char)int.Parse(number.Trim(), NumberStyles.HexNumber, CultureInfo.InvariantCulture); }

        private static string[] InBrackets(string key, char between)
        {
            int open = key.IndexOf('('), close = key.LastIndexOf(')');
            return open < 0 || close < open ? new string[0] : key.Substring(open + 1, close - open - 1).Split(new char[] { between }, StringSplitOptions.RemoveEmptyEntries);
        }

        /// <summary>For example krngNormalBold(0,2) = 3. The numbers are the places of the two letters.</summary>
        private void Pair(string key, string value)
        {
            string[] pair = InBrackets(key, ',');
            if (pair.Length != 2) return;
            long both = (long)Whole(pair[0].Trim()) << 32 | (uint)Whole(pair[1].Trim());
            string styles = key.Substring(PairKey.Length, key.IndexOf('(') - PairKey.Length);
            if (styles.Contains("Normal")) _closer[Normal][both] = Whole(value);
            if (styles.Contains("Bold")) _closer[Bold][both] = Whole(value);
            if (styles.Contains("Italic")) _closer[Italic][both] = Whole(value);
        }

        /// <summary>A letter by itself, then how it looks with one before it, with one after it, and with both.</summary>
        private void Joined(string key)
        {
            string[] forms = InBrackets(key, ';');
            if (forms.Length < 4) return;
            char alone = Letter(forms[0]);
            if (!_joined.ContainsKey(alone)) _joined[alone] = new char[] { alone, Letter(forms[1]), Letter(forms[2]), Letter(forms[3]) };
        }

        /// <summary>Gets the pictures.</summary>
        /// <param name="picture">Reads one, or gives null when it is not there.</param>
        /// <returns>False when there is no normal style.</returns>
        public bool Load(Func<string, Pixels> picture)
        {
            string folder = System.IO.Path.GetDirectoryName(Path);
            for (int s = 0; s < 3; s++) if (_files[s] != null && _pictures[s] == null) _pictures[s] = picture(System.IO.Path.Combine(folder, _files[s] + ".png"));
            return _pictures[Normal] != null;
        }

        public override bool HasStyle(int style) { return style == Normal || (style == Bold || style == Italic) && _pictures[Bold] != null && _pictures[Italic] != null; }

        private int Style(int style) { return HasStyle(style) ? style : Normal; }

        public override bool Has(int c, int style) { return _places.ContainsKey(c); }

        public override float Width(int c, int style) { return Find(c, Style(style)).Width; }

        public override float Closer(int left, int right, int style)
        {
            int a, b, closer;
            if (!_places.TryGetValue(left, out a) || !_places.TryGetValue(right, out b)) return 0;
            // A bold text that has no letters of its own still has its own distances.
            return _closer[style > 0 && style < 3 ? style : Normal].TryGetValue((long)a << 32 | (uint)b, out closer) ? closer : 0;
        }

        public override List<int> All(int style)
        {
            List<int> all = new List<int>(_places.Keys);
            all.Sort(delegate(int a, int b) { return _places[a].CompareTo(_places[b]); });
            return all;
        }

        public override int Shape(string text, int i)
        {
            char[] forms;
            if (!_joined.TryGetValue(text[i], out forms)) return text[i];
            bool before = i > 0 && text[i - 1] != ' ', after = i < text.Length - 2 && text[i + 1] != ' ';
            return forms[(before ? 1 : 0) + (after ? 2 : 0)];
        }

        /// <summary>A letter goes from the first column with something in it to the next empty one.</summary>
        private Cut Find(int c, int style)
        {
            Cut cut;
            if (_cuts[style].TryGetValue(c, out cut)) return cut;
            int first = -1, end = -1;
            for (int x = 0; x < Height && end < 0; x++)
            {
                bool any = false;
                for (int y = 0; y < Height && !any; y++) any = At(c, style, x, y).a > 0;
                if (first < 0) { if (any) first = x; }
                else if (!any) end = x;
            }
            // A letter that fills its square to the edge has no empty column. The old mod took the whole square then.
            cut = first < 0 || end < 0 ? new Cut { Left = 0, Width = Height } : new Cut { Left = first, Width = end - first };
            return _cuts[style][c] = cut;
        }

        private Color32 At(int c, int style, int x, int y)
        {
            int place;
            if (!_places.TryGetValue(c, out place)) return new Color32();
            Pixels p = _pictures[style];
            x += place % InRow * (Height + Gap);
            y += p.Height - Height - place / InRow * (Height + Gap);
            return x < p.Width && y >= 0 && y < p.Height ? p.Colors[y * p.Width + x] : new Color32();
        }

        protected override void Put(Stamp to, int c, int style, float left, float across, float up)
        {
            style = Style(style);
            Cut cut = Find(c, style);
            if (_ownColors && to.Colors == null) to.Colors = new Color32[to.Covered.Length];
            int from = Math.Max(0, (int)Math.Floor((left - 1f) * across)), end = Math.Min(to.Width, (int)Math.Ceiling((left + cut.Width + 1f) * across));
            for (int y = 0; y < to.Height; y++)
                for (int x = from; x < end; x++)
                {
                    float r = 0f, g = 0f, b = 0f, a = Sample(c, style, cut, x / across - left, y / up, 1f / across, 1f / up, ref r, ref g, ref b);
                    int at = y * to.Width + x;
                    if (a <= to.Covered[at]) continue;
                    to.Covered[at] = a;
                    if (_ownColors) to.Colors[at] = new Color32((byte)(r + 0.5f), (byte)(g + 0.5f), (byte)(b + 0.5f), 255);
                }
        }

        /// <summary>
        /// The letter in one pixel of the text. A text that is made larger is smooth between the pixels of the font, and one that is made smaller
        /// gets the average of all it covers. The old mod left most of them out then.
        /// </summary>
        private float Sample(int c, int style, Cut cut, float x, float y, float wide, float tall, ref float r, ref float g, ref float b)
        {
            int nx = Math.Max(1, (int)Math.Ceiling(wide)), ny = Math.Max(1, (int)Math.Ceiling(tall));
            float sum = 0f;
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    float px = x + (nx > 1 ? (i + 0.5f) * wide / nx - 0.5f : 0f), py = y + (ny > 1 ? (j + 0.5f) * tall / ny - 0.5f : 0f);
                    int x0 = (int)Math.Floor(px), y0 = (int)Math.Floor(py);
                    float fx = px - x0, fy = py - y0;
                    for (int k = 0; k < 4; k++)
                    {
                        int cx = x0 + (k & 1), cy = y0 + (k >> 1);
                        float share = ((k & 1) == 0 ? 1f - fx : fx) * (k < 2 ? 1f - fy : fy);
                        if (share <= 0f || cx < 0 || cx >= cut.Width || cy < 0 || cy >= Height) continue;
                        Color32 pixel = At(c, style, cut.Left + cx, cy);
                        float a = share * pixel.a / 255f;
                        sum += a;
                        r += a * pixel.r;
                        g += a * pixel.g;
                        b += a * pixel.b;
                    }
                }
            if (sum <= 0f) return 0f;
            r /= sum;
            g /= sum;
            b /= sum;
            return Math.Min(1f, sum / (nx * ny));
        }
    }
}
