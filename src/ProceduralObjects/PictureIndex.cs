using System;
using System.Collections.Generic;
using System.IO;

namespace CS1ProceduralObjects
{
    /// <summary>A picture on the computer, and what the cities call it.</summary>
    public sealed class PictureFile
    {
        public string Name, Path;
        /// <summary>The name of the pack it came with, or null for the player's own.</summary>
        public string Pack;
    }

    /// <summary>
    /// Knows where every picture is, without opening any of them. The player's own are in one folder with subfolders. The ones from the Workshop
    /// come in packs, and each pack has a list of its pictures.
    /// </summary>
    public sealed class PictureIndex
    {
        /// <summary>What the names of the player's own pictures begin with in a city.</summary>
        public const string Own = "LOCALFOLDER/";
        /// <summary>The file with the names of the pictures in a pack, and how its line with the name of the pack begins.</summary>
        internal const string List = "ProceduralObjectsTextures.cfg", PackName = "name = ";
        private const string FontFile = ".pofont";
        /// <summary>The first versions of the old mod stored whole paths. Only the name of the file means something on another computer.</summary>
        private const string OldFolder = "Cities_Skylines/ModConfig/ProceduralObjects";

        public readonly List<PictureFile> Pictures = new List<PictureFile>();
        /// <summary>The files with fonts in the same folders.</summary>
        public readonly List<string> Fonts = new List<string>();
        /// <summary>The files with objects in them that came with a pack.</summary>
        public readonly List<string> Parcels = new List<string>();
        /// <summary>What went wrong on the way, for the log.</summary>
        public readonly List<string> Problems = new List<string>();
        private readonly Dictionary<string, PictureFile> _exact = new Dictionary<string, PictureFile>(StringComparer.Ordinal), _loose = new Dictionary<string, PictureFile>(StringComparer.OrdinalIgnoreCase);

        /// <param name="pictures">The folders with the player's own pictures. A picture in the first counts for more than one with the same name in the next.</param>
        /// <param name="fonts">The folder with the player's own fonts.</param>
        /// <param name="packs">All folders from the Workshop, or wherever else mods and assets are.</param>
        public PictureIndex(IEnumerable<string> pictures, string fonts, IEnumerable<string> packs)
        {
            foreach (string folder in pictures) foreach (string file in Files(folder, ".png")) Take(new PictureFile { Name = Own + System.IO.Path.GetFileNameWithoutExtension(file), Path = file });
            Fonts.AddRange(Files(fonts, FontFile));
            foreach (string folder in packs)
                foreach (string file in Files(folder, List, FontFile, Parcel.End))
                    if (file.EndsWith(FontFile, StringComparison.OrdinalIgnoreCase)) Fonts.Add(file);
                    else if (file.EndsWith(Parcel.End, StringComparison.OrdinalIgnoreCase)) Parcels.Add(file);
                    else Pack(file);
        }

        /// <summary>One where nothing has been found.</summary>
        public static PictureIndex None { get { return new PictureIndex(new string[0], null, new string[0]); } }

        /// <summary>All files in a folder and below with one of these ends. Asking once for everything is quicker than asking for each end.</summary>
        private List<string> Files(string folder, params string[] ends)
        {
            List<string> found = new List<string>();
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return found;
            try
            {
                foreach (string file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
                    foreach (string end in ends) if (file.EndsWith(end, StringComparison.OrdinalIgnoreCase)) { found.Add(file); break; }
            }
            catch (Exception e) { Problems.Add(folder + ": " + e.Message); }
            return found;
        }

        /// <summary>Takes in the pictures of a pack that has just been made, or that has got more.</summary>
        public void Learn(string list) { Pack(list); }

        private void Pack(string list)
        {
            string[] lines;
            try { lines = File.ReadAllLines(list); }
            catch (Exception e) { Problems.Add(list + ": " + e.Message); return; }
            string folder = System.IO.Path.GetDirectoryName(list), pack = null;
            foreach (string line in lines)
            {
                if (line.Contains(PackName)) { pack = line.Replace(PackName, ""); continue; }
                if (line.Trim().Length == 0) continue;
                string path;
                try { path = System.IO.Path.Combine(folder, line + ".png"); }
                catch (ArgumentException) { continue; }
                if (File.Exists(path)) Take(new PictureFile { Name = pack + "/" + line, Path = path, Pack = pack ?? "" });
                else Problems.Add(path + " is in a list, but not there.");
            }
        }

        private void Take(PictureFile p)
        {
            PictureFile there;
            if (_exact.TryGetValue(p.Name, out there) && there.Path == p.Path) return;
            Pictures.Add(p);
            // The first one with a name is the one that counts.
            if (!_exact.ContainsKey(p.Name)) _exact[p.Name] = p;
            if (!_loose.ContainsKey(p.Name)) _loose[p.Name] = p;
        }

        /// <summary>Whether a stored name stands for a picture at all.</summary>
        public static bool Names(string stored) { return !string.IsNullOrEmpty(stored) && stored.Trim().ToLowerInvariant() != "null"; }

        /// <summary>The picture an object asks for, or null when it is not on this computer.</summary>
        public PictureFile Find(string stored)
        {
            if (!Names(stored)) return null;
            PictureFile p;
            if (_exact.TryGetValue(stored, out p) || _loose.TryGetValue(stored, out p)) return p;
            string path = stored.Replace('\\', '/');
            if (path.IndexOf(OldFolder, StringComparison.OrdinalIgnoreCase) < 0) return null;
            string name = path.Substring(path.LastIndexOf('/') + 1);
            if (name.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) name = name.Substring(0, name.Length - 4);
            if (name.Length == 0) return null;
            if (_loose.TryGetValue(Own + name, out p)) return p;
            foreach (PictureFile f in Pictures) if (f.Name.EndsWith("/" + name, StringComparison.OrdinalIgnoreCase)) return f;
            return null;
        }
    }
}
