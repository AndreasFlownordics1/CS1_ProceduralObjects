using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// The fonts of this computer. There can be several hundred files, so they are looked through on a thread of their own, and not before
    /// somebody asks for another font than Arial.
    /// </summary>
    public static class Installed
    {
        /// <summary>A font with its three styles. A style that it does not have has no file.</summary>
        public sealed class Family
        {
            public string Name;
            public readonly string[] Files = new string[3];
            /// <summary>Which font of those in the file it is.</summary>
            public readonly int[] Numbers = new int[3];
        }

        private static readonly object Lock = new object();
        private static Dictionary<string, Family> _all;
        private static Thread _thread;

        /// <summary>How long it took, in milliseconds, and how many files there are.</summary>
        public static long Took { get; private set; }
        public static int Files { get; private set; }

        /// <summary>Whether all of them have been found.</summary>
        public static bool IsReady { get { return _all != null; } }

        /// <summary>Begins to look, if nobody has.</summary>
        public static void Soon()
        {
            lock (Lock)
            {
                if (_all != null || _thread != null) return;
                _thread = new Thread(Look) { IsBackground = true, Name = "CS1_ProceduralObjects fonts" };
                _thread.Start();
            }
        }

        /// <summary>All of them by their names. It waits until they have been found.</summary>
        public static Dictionary<string, Family> All
        {
            get
            {
                Soon();
                Thread thread = _thread;
                if (_all == null && thread != null) thread.Join();
                return _all;
            }
        }

        private static void Look()
        {
            System.Diagnostics.Stopwatch time = System.Diagnostics.Stopwatch.StartNew();
            Dictionary<string, Family> all = new Dictionary<string, Family>(StringComparer.OrdinalIgnoreCase);
            int files = 0;
            foreach (string folder in Folders())
                foreach (string file in In(folder))
                {
                    files++;
                    // One file that nobody can read must not hide the others.
                    try { Read(file, all); } catch (Exception) { }
                }
            // A font that is only there in bold is what it is.
            foreach (Family f in all.Values)
                for (int i = 1; f.Files[0] == null && i < 3; i++) { f.Files[0] = f.Files[i]; f.Numbers[0] = f.Numbers[i]; f.Files[i] = null; }
            Files = files;
            Took = time.ElapsedMilliseconds;
            _all = all;
        }

        private static List<string> Folders()
        {
            string windows = Environment.GetEnvironmentVariable("WINDIR"), local = Environment.GetEnvironmentVariable("LOCALAPPDATA"), home = Environment.GetEnvironmentVariable("HOME");
            List<string> all = new List<string>();
            if (!string.IsNullOrEmpty(windows)) all.Add(windows + "/Fonts");
            if (!string.IsNullOrEmpty(local)) all.Add(local + "/Microsoft/Windows/Fonts");
            // A Mac and Linux.
            all.AddRange(new string[] { "/System/Library/Fonts", "/Library/Fonts", "/usr/share/fonts", "/usr/local/share/fonts" });
            if (!string.IsNullOrEmpty(home)) all.AddRange(new string[] { home + "/Library/Fonts", home + "/.local/share/fonts", home + "/.fonts" });
            return all;
        }

        private static List<string> In(string folder)
        {
            List<string> all = new List<string>();
            try
            {
                if (Directory.Exists(folder))
                    foreach (string file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
                        if (file.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".ttc", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".otf", StringComparison.OrdinalIgnoreCase)) all.Add(file);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return all;
        }

        private static void Read(string file, Dictionary<string, Family> all)
        {
            using (FontFile f = new FontFile(file))
                for (int i = 0; i < f.Count; i++)
                {
                    f.Choose(i);
                    // The other kind of outline cannot be read here.
                    string name = f.Has("glyf") && f.Has("loca") && f.Has("cmap") ? f.Family() : null;
                    if (name == null || name[0] == '.' || name[0] == '@') continue;
                    bool bold, italic;
                    f.Style(out bold, out italic);
                    if (bold && italic) continue;
                    Family family;
                    if (!all.TryGetValue(name, out family)) all[name] = family = new Family { Name = name };
                    int style = bold ? Lettering.Bold : italic ? Lettering.Italic : Lettering.Normal;
                    if (family.Files[style] != null) continue;
                    family.Files[style] = file;
                    family.Numbers[style] = i;
                }
        }
    }
}
