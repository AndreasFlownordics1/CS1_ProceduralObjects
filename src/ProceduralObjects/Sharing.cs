using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// What other players need to see a city as it is: packages from the Workshop, and the maker's own pictures and fonts. Those can be collected in
    /// a folder that goes along with the city. It has the list that the old mod needs to find them, too.
    /// </summary>
    public sealed class Sharing
    {
        /// <summary>A package from the Workshop, or an asset that is only on this computer.</summary>
        public sealed class Need
        {
            /// <summary>The number of the package, or 0 when nobody else can get it.</summary>
            public ulong Number;
            /// <summary>Something that is used from it. The package itself can be called something else.</summary>
            public string Name;
            public int Objects;
            internal StoredObject Last;
        }

        private const string Fonts = "Fonts", Png = ".png";

        /// <summary>Where the pictures are collected, and what their names begin with in the city.</summary>
        public readonly string Folder, Name;
        /// <summary>What most objects need comes first.</summary>
        public readonly List<Need> Needs = new List<Need>();
        /// <summary>How many of the player's own pictures the city uses, and how many of them are not in the folder yet.</summary>
        public int Pictures, Loose;
        /// <summary>The files with fonts that the player or somebody else has made. The ones from the Workshop are not here.</summary>
        public readonly List<string> OwnFonts = new List<string>();
        /// <summary>The names of fonts that are installed on this computer. They cannot come along.</summary>
        public readonly List<string> Installed = new List<string>();

        /// <summary>The player's own pictures by the names they have in the city.</summary>
        private readonly Dictionary<string, PictureFile> _own = new Dictionary<string, PictureFile>(StringComparer.Ordinal);

        /// <param name="folders">Where there is a folder for each city.</param>
        /// <param name="font">The file of a font, or null when it is installed on the computer.</param>
        /// <param name="isOwn">Whether an asset without a number was made by the player. Otherwise it belongs to the game.</param>
        public Sharing(string city, string folders, IEnumerable<StoredObject> objects, PictureIndex index, Converter<string, string> font, Predicate<string> isOwn)
        {
            Name = (string.IsNullOrEmpty(city) ? "City" : city.Trim()) + " textures";
            Folder = Free(folders, Backup.Clean(city, "City"));
            Dictionary<string, Need> needs = new Dictionary<string, Need>(StringComparer.Ordinal);
            Dictionary<string, Need> assets = new Dictionary<string, Need>(StringComparer.Ordinal), pictures = new Dictionary<string, Need>(StringComparer.Ordinal), fonts = new Dictionary<string, Need>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, bool> files = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            foreach (StoredObject o in objects)
            {
                Need n;
                if (o.Asset != null)
                {
                    if (!assets.TryGetValue(o.Asset, out n))
                    {
                        ulong number = Missing.Number(o.Asset);
                        // The cube and the square have the number of the old mod in their names, but this one makes them itself.
                        assets[o.Asset] = n = Shapes.Known(o.Asset) == null && (number != 0 || isOwn(o.Asset)) ? Of(needs, number, Missing.Tidy(o.Asset)) : null;
                    }
                    Count(n, o);
                }
                if (o.HasPicture && PictureIndex.Names(o.Picture))
                {
                    if (!pictures.TryGetValue(o.Picture, out n))
                    {
                        PictureFile p = index.Find(o.Picture);
                        ulong number = p == null ? 0 : Kept.NumberOf(p.Path);
                        pictures[o.Picture] = n = number != 0 ? Of(needs, number, p.Pack) : null;
                        if (p != null && number == 0)
                        {
                            _own[o.Picture] = p;
                            files[p.Path] = IsInside(p.Path);
                        }
                    }
                    Count(n, o);
                }
                if (o.Fields == null) continue;
                foreach (StoredField f in o.Fields)
                {
                    if (f.Kind != StoredField.Letters || string.IsNullOrEmpty(f.Font) || string.Equals(f.Font, CS1ProceduralObjects.Fonts.Usual, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!fonts.TryGetValue(f.Font, out n))
                    {
                        string file = font(f.Font);
                        ulong number = file == null ? 0 : Kept.NumberOf(file);
                        fonts[f.Font] = n = number != 0 ? Of(needs, number, f.Font) : null;
                        if (file == null) Installed.Add(f.Font); else if (number == 0) OwnFonts.Add(file);
                    }
                    Count(n, o);
                }
            }
            Pictures = files.Count;
            foreach (KeyValuePair<string, bool> f in files) if (!f.Value) Loose++;
            Needs.Sort(delegate(Need a, Need b) { return a.Objects != b.Objects ? b.Objects.CompareTo(a.Objects) : string.CompareOrdinal(a.Name, b.Name); });
        }

        /// <summary>Whether there is something of the player's own that others do not have.</summary>
        public bool HasOwn { get { return Pictures > 0 || OwnFonts.Count > 0; } }

        private Need Of(Dictionary<string, Need> needs, ulong number, string name)
        {
            string key = number != 0 ? number.ToString() : name;
            Need n;
            if (needs.TryGetValue(key, out n)) return n;
            needs[key] = n = new Need { Number = number, Name = name };
            Needs.Add(n);
            return n;
        }

        private static void Count(Need n, StoredObject o)
        {
            if (n == null || n.Last == o) return;
            n.Last = o;
            n.Objects++;
        }

        // The folder

        private string List { get { return ListIn(Folder); } }

        /// <summary>The file with the names of the pictures. It is there after <see cref="Collect"/>.</summary>
        public static string ListIn(string folder) { return Path.Combine(folder, PictureIndex.List); }

        /// <summary>The folder with a name, or with a number after it when another city has that one.</summary>
        private string Free(string folders, string name)
        {
            string folder = Path.Combine(folders, name);
            for (int i = 2; Directory.Exists(folder); i++)
            {
                string there = null;
                foreach (string line in Lines(ListIn(folder))) if (line.StartsWith(PictureIndex.PackName, StringComparison.Ordinal)) { there = line.Substring(PictureIndex.PackName.Length); break; }
                if (there == null || there == Name) break;
                folder = Path.Combine(folders, name + " " + i);
            }
            return folder;
        }

        private static string[] Lines(string list)
        {
            try { return File.Exists(list) ? File.ReadAllLines(list) : new string[0]; }
            catch (IOException) { return new string[0]; }
            catch (UnauthorizedAccessException) { return new string[0]; }
        }

        private bool IsInside(string file) { return string.Equals(Path.GetDirectoryName(Path.GetFullPath(file)), Path.GetFullPath(Folder), StringComparison.OrdinalIgnoreCase); }

        /// <summary>
        /// Copies what is not in the folder yet, and writes the list. Nothing that is there already is written over or taken away, because an earlier
        /// save of the city may use it.
        /// </summary>
        /// <returns>What the pictures are called in the city from now on, by the names they have now.</returns>
        public Dictionary<string, string> Collect()
        {
            Directory.CreateDirectory(Folder);
            List<string> all = new List<string>();
            foreach (string line in Lines(List)) if (line.Trim().Length > 0 && !line.Contains(PictureIndex.PackName) && !all.Contains(line)) all.Add(line);
            Dictionary<string, string> now = new Dictionary<string, string>(StringComparer.Ordinal), names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, PictureFile> p in _own)
            {
                if (IsInside(p.Value.Path)) continue;
                string name;
                if (!names.TryGetValue(p.Value.Path, out name)) names[p.Value.Path] = name = Copy(p.Value.Path, Folder, Path.GetFileNameWithoutExtension(p.Value.Path), Png);
                if (!all.Contains(name)) all.Add(name);
                now[p.Key] = Name + "/" + name;
            }
            foreach (string font in OwnFonts)
            {
                string to = Path.Combine(Folder, Fonts);
                Directory.CreateDirectory(to);
                // Its settings have the names of its pictures in them, so they have to keep those.
                foreach (string file in PictureFont.Files(font)) if (!string.Equals(Path.GetFullPath(file), Path.GetFullPath(Path.Combine(to, Path.GetFileName(file))), StringComparison.OrdinalIgnoreCase)) Put(file, Path.Combine(to, Path.GetFileName(file)), true);
            }
            StringBuilder s = new StringBuilder();
            s.Append(PictureIndex.PackName).Append(Name).Append("\r\n");
            foreach (string name in all) s.Append(name).Append("\r\n");
            Kept.Put(List, s.ToString());
            return now;
        }

        /// <summary>Copies a picture and gives back what it is called there. When there is another one with its name, it gets a number.</summary>
        private static string Copy(string file, string folder, string wanted, string end)
        {
            string name = wanted;
            for (int i = 2; ; i++)
            {
                string to = Path.Combine(folder, name + end);
                if (!File.Exists(to)) Put(file, to, false); else if (!AreSame(file, to)) { name = wanted + " " + i; continue; }
                return name;
            }
        }

        private static void Put(string file, string to, bool over)
        {
            if (over && File.Exists(to)) File.SetAttributes(to, FileAttributes.Normal);
            File.Copy(file, to, over);
            // Otherwise a picture that cannot be changed gives a copy that cannot be deleted.
            File.SetAttributes(to, FileAttributes.Normal);
        }

        private static bool AreSame(string a, string b)
        {
            if (new FileInfo(a).Length != new FileInfo(b).Length) return false;
            byte[] one = File.ReadAllBytes(a), other = File.ReadAllBytes(b);
            for (int i = 0; i < one.Length; i++) if (one[i] != other[i]) return false;
            return true;
        }

        /// <summary>The packages as links for the description in the Workshop, one on each line.</summary>
        /// <param name="title">What a package is called there, or null when that is not known.</param>
        public string Links(Converter<ulong, string> title)
        {
            StringBuilder s = new StringBuilder();
            foreach (Need n in Needs) if (n.Number != 0) s.Append("[url=https://steamcommunity.com/sharedfiles/filedetails/?id=").Append(n.Number).Append(']').Append(title(n.Number) ?? n.Name).Append("[/url]\r\n");
            return s.ToString();
        }
    }
}
