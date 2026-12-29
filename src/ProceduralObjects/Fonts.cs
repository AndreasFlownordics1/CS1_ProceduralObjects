using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>Finds a font by the name a city has stored. None of them is read before somebody writes with it.</summary>
    public sealed class Fonts
    {
        /// <summary>The one that is always there. It is also used for a font that is not.</summary>
        public const string Usual = "Arial";

        private readonly Func<List<string>> _files;
        private readonly Func<string, Pixels> _open;
        private readonly Dictionary<string, Lettering> _all = new Dictionary<string, Lettering>(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, string> _names;
        private Lettering _usual;
        private bool _looked;

        /// <summary>What went wrong, for the log.</summary>
        public readonly List<string> Problems = new List<string>();

        /// <param name="files">All .pofont files. It is only asked when a city has something written in another font than the usual one.</param>
        /// <param name="open">Reads a picture, or gives null.</param>
        public Fonts(Func<List<string>> files, Func<string, Pixels> open)
        {
            _files = files;
            _open = open;
        }

        public bool Has(string name) { return Own(name) != null || Same(name, Usual) && Arial() != null; }

        /// <summary>Whether <see cref="Names"/> has all of them. The first time it takes a moment until the fonts of the computer have been found.</summary>
        public bool IsReady { get { return Installed.IsReady; } }

        /// <summary>The font, or the usual one when it is not on this computer.</summary>
        public Lettering Find(string name) { return Own(name) ?? Arial(); }

        /// <summary>The file of a font that somebody made for the old mod, or null for one that is installed on the computer.</summary>
        public string FileOf(string name)
        {
            string file;
            return !string.IsNullOrEmpty(name) && !Same(name, Usual) && List().TryGetValue(name, out file) ? file : null;
        }

        /// <summary>Works out how close the letters of a font that somebody has made can stand, and writes it in its file.</summary>
        /// <returns>How many pairs of letters stand closer now. They are used when the font is read again.</returns>
        public int Fit(string name)
        {
            string file = FileOf(name);
            PictureFont font = file == null ? null : Own(name) as PictureFont;
            if (font == null) return 0;
            // One letter for each byte, whatever its other lines are written in. So they come back as they were.
            Encoding bytes = Encoding.GetEncoding(28591);
            string text = bytes.GetString(File.ReadAllBytes(file)), end = text.Contains("\r\n") ? "\r\n" : "\n";
            int pairs;
            Kept.Put(file, bytes.GetBytes(string.Join(end, font.Fit(text.Split(new string[] { end }, StringSplitOptions.None), out pairs).ToArray()) + end));
            return pairs;
        }

        /// <summary>The names of all fonts there are: those that somebody made for the old mod, and those of this computer.</summary>
        public List<string> Names()
        {
            Dictionary<string, bool> names = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            if (Arial() != null) names[Usual] = true;
            foreach (string n in List().Keys) names[n] = true;
            Installed.Soon();
            if (Installed.IsReady) foreach (string n in Installed.All.Keys) names[n] = true;
            return new List<string>(names.Keys);
        }

        private static bool Same(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }

        /// <summary>
        /// Are asked in this order for a letter that a font does not have, so that every sign can be written with every font: small pictures, then
        /// Japanese and Chinese, then Korean, and last the pictures on the buttons of Windows. Some of them are for a Mac or for Linux.
        /// </summary>
        private static readonly string[] Helpers = { "Segoe UI Symbol", "Apple Symbols", "DejaVu Sans", "Yu Gothic", "MS Gothic", "Hiragino Sans", "Microsoft YaHei", "Malgun Gothic", "Segoe MDL2 Assets" };

        /// <summary>The font with the most small pictures, for a list of them. Null when there is none.</summary>
        public Lettering Signs
        {
            get
            {
                for (int i = 0; i < 3; i++) if (Own(Helpers[i]) != null) return Own(Helpers[i]);
                return null;
            }
        }

        /// <summary>Finds a letter that a font does not have in another one.</summary>
        private TrueType Lend(int c, int style)
        {
            OutlineFont font = Arial() as OutlineFont;
            TrueType found = font == null ? null : font.Own(c, style);
            // Half a letter, or nothing that can be seen.
            if (found != null || c < 0xa0 || c >= 0xd800 && c < 0xe000) return found;
            foreach (string name in Helpers)
            {
                font = Own(name) as OutlineFont;
                if (font != null && (found = font.Own(c, style) ?? font.Own(c, Lettering.Normal)) != null) return found;
            }
            return null;
        }

        private Lettering Own(string name)
        {
            // The old mod has a font called Arial in its own folder. Ours is used whether or not that is still there.
            if (string.IsNullOrEmpty(name) || Same(name, Usual)) return null;
            Lettering font;
            if (_all.TryGetValue(name, out font)) return font;
            string file;
            if (List().TryGetValue(name, out file))
                try
                {
                    PictureFont f = new PictureFont(file, File.ReadAllLines(file));
                    if (f.Load(_open)) font = f; else Problems.Add(file + " has no picture.");
                }
                catch (Exception e) { Problems.Add(file + ": " + e.Message); }
            Installed.Family there;
            if (font == null && Installed.All.TryGetValue(name, out there))
                try { font = new WindowsFont(there.Name, Read(there.Files[0], there.Numbers[0]), Read(there.Files[1], there.Numbers[1]), Read(there.Files[2], there.Numbers[2]), Lend); }
                catch (Exception e) { Problems.Add(there.Files[0] + ": " + e.Message); }
            return _all[name] = font;
        }

        private Dictionary<string, string> List()
        {
            if (_names != null) return _names;
            _names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string file in _files())
                try
                {
                    string name = PictureFont.NameIn(file);
                    if (name != null && !Same(name, Usual) && !_names.ContainsKey(name)) _names[name] = file;
                }
                catch (Exception e) { Problems.Add(file + ": " + e.Message); }
            return _names;
        }

        private Lettering Arial()
        {
            if (_looked) return _usual;
            _looked = true;
            // Windows, then a Mac, then Linux.
            string windows = Environment.GetEnvironmentVariable("WINDIR") ?? @"C:\Windows";
            string[][] places =
            {
                new string[] { windows + "/Fonts/arial.ttf", windows + "/Fonts/arialbd.ttf", windows + "/Fonts/ariali.ttf" },
                new string[] { "/Library/Fonts/Arial.ttf", "/Library/Fonts/Arial Bold.ttf", "/Library/Fonts/Arial Italic.ttf" },
                new string[] { "/System/Library/Fonts/Supplemental/Arial.ttf", "/System/Library/Fonts/Supplemental/Arial Bold.ttf", "/System/Library/Fonts/Supplemental/Arial Italic.ttf" },
                new string[] { "/usr/share/fonts/truetype/msttcorefonts/Arial.ttf", "/usr/share/fonts/truetype/msttcorefonts/Arial_Bold.ttf", "/usr/share/fonts/truetype/msttcorefonts/Arial_Italic.ttf" },
                new string[] { "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf", "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf", "/usr/share/fonts/truetype/liberation/LiberationSans-Italic.ttf" }
            };
            foreach (string[] files in places)
            {
                if (!File.Exists(files[0])) continue;
                try { return _usual = new ArialFont(Usual, new TrueType(files[0], 0), Read(files[1], 0), Read(files[2], 0), Lend); }
                catch (Exception e) { Problems.Add(files[0] + ": " + e.Message); }
            }
            Problems.Add("Arial is not on this computer, so texts in it cannot be shown.");
            return null;
        }

        private static TrueType Read(string file, int number) { return file != null && File.Exists(file) ? new TrueType(file, number) : null; }

        /// <summary>Lets go of everything that has been read. It comes back when it is needed.</summary>
        public void Forget()
        {
            _all.Clear();
            _usual = null;
            _looked = false;
        }
    }
}
