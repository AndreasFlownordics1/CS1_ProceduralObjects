using System;
using System.Collections.Generic;
using System.Globalization;

namespace CS1ProceduralObjects
{
    /// <summary>One thing that objects in a city need and this computer does not have.</summary>
    public sealed class MissingThing
    {
        public enum Kinds
        {
            /// <summary>Something from the Workshop, with one asset or many.</summary>
            Package,
            /// <summary>A prop or building without a number: from the game itself, from a DLC or made by a player.</summary>
            Asset,
            Picture, Font
        }

        public Kinds Kind;
        /// <summary>The number of the package, or the name of the asset, the picture or the font.</summary>
        public string Name;
        /// <summary>The number in the Workshop, or 0.</summary>
        public ulong Number;
        /// <summary>The pack a picture came with, or null when it is one of the player's own.</summary>
        public string Pack;
        public int Objects;
        /// <summary>What is used from a package, by the names in the city.</summary>
        public readonly List<string> Assets = new List<string>();

        /// <summary>Without an asset an object cannot be shown at all.</summary>
        public bool Hides { get { return Kind == Kinds.Package || Kind == Kinds.Asset; } }
    }

    /// <summary>
    /// Everything that objects in a city need and that is not there. It never changes anything in the city, so all of it comes back as soon as
    /// the missing thing does.
    /// </summary>
    public sealed class Missing
    {
        /// <summary>What hides objects comes first, and then what most objects need.</summary>
        public readonly List<MissingThing> Things = new List<MissingThing>();
        /// <summary>How many objects cannot be shown, how many are shown without their picture or font, and how many there are.</summary>
        public int Hidden, Plain, All;

        /// <param name="hasAsset">Whether the prop or building of an object is there.</param>
        /// <param name="hasPicture">The same for a picture, by its name in the city.</param>
        /// <param name="hasFont">The same for a font.</param>
        public static Missing In(List<StoredObject> objects, Predicate<StoredObject> hasAsset, Predicate<string> hasPicture, Predicate<string> hasFont)
        {
            Missing m = new Missing { All = objects.Count };
            Dictionary<string, MissingThing> all = new Dictionary<string, MissingThing>();
            foreach (StoredObject o in objects)
            {
                if (!hasAsset(o))
                {
                    m.Hidden++;
                    MissingThing t = m.Of(all, Kind(o.Asset), o.Asset);
                    t.Objects++;
                    if (!t.Assets.Contains(o.Asset ?? "")) t.Assets.Add(o.Asset ?? "");
                    continue;
                }
                bool plain = false;
                if (o.HasPicture && PictureIndex.Names(o.Picture) && !hasPicture(o.Picture))
                {
                    m.Of(all, MissingThing.Kinds.Picture, o.Picture).Objects++;
                    plain = true;
                }
                if (o.Fields != null)
                {
                    // An object with the same font in many texts counts once.
                    List<string> seen = null;
                    foreach (StoredField f in o.Fields)
                    {
                        if (f.Kind != StoredField.Letters || string.IsNullOrEmpty(f.Text) || seen != null && seen.Contains(f.Font ?? "") || hasFont(f.Font)) continue;
                        (seen ?? (seen = new List<string>())).Add(f.Font ?? "");
                        m.Of(all, MissingThing.Kinds.Font, f.Font ?? "").Objects++;
                        plain = true;
                    }
                }
                if (plain) m.Plain++;
            }
            m.Things.Sort(delegate(MissingThing a, MissingThing b)
            {
                if (a.Hides != b.Hides) return a.Hides ? -1 : 1;
                return a.Objects != b.Objects ? b.Objects.CompareTo(a.Objects) : string.CompareOrdinal(a.Name, b.Name);
            });
            return m;
        }

        private static MissingThing.Kinds Kind(string asset) { return Number(asset) != 0 ? MissingThing.Kinds.Package : MissingThing.Kinds.Asset; }

        private MissingThing Of(Dictionary<string, MissingThing> all, MissingThing.Kinds kind, string name)
        {
            ulong number = kind == MissingThing.Kinds.Package ? Number(name) : 0;
            if (number != 0) name = number.ToString(CultureInfo.InvariantCulture);
            name = name ?? "";
            string key = kind + " " + name;
            MissingThing t;
            if (all.TryGetValue(key, out t)) return t;
            all[key] = t = new MissingThing { Kind = kind, Name = name, Number = number };
            if (kind == MissingThing.Kinds.Picture)
            {
                // "LOCALFOLDER/name", "name of the pack/name", or a whole path in the oldest cities.
                name = name.Replace('\\', '/');
                int slash = name.LastIndexOf('/');
                t.Name = name.Substring(slash + 1);
                if (slash > 0 && !name.StartsWith(PictureIndex.Own, StringComparison.OrdinalIgnoreCase) && name.IndexOf(':') < 0) t.Pack = name.Substring(0, slash);
            }
            Things.Add(t);
            return t;
        }

        /// <summary>The number of the package an asset is from. The game puts it first in the name. 0 when there is none.</summary>
        public static ulong Number(string asset)
        {
            int dot = asset == null ? -1 : asset.IndexOf('.');
            ulong number;
            return dot > 0 && ulong.TryParse(asset.Substring(0, dot), NumberStyles.None, CultureInfo.InvariantCulture, out number) ? number : 0;
        }

        /// <summary>The name of an asset as its maker wrote it.</summary>
        public static string Tidy(string asset)
        {
            string name = asset ?? "";
            int dot = name.IndexOf('.');
            if (dot > 0) name = name.Substring(dot + 1);
            if (name.EndsWith("_Data", StringComparison.Ordinal)) name = name.Substring(0, name.Length - 5);
            name = name.Trim();
            return name.Length == 0 ? asset ?? "" : name;
        }

        /// <summary>The same for the same things, whatever number of objects needs them. A player who has seen the list is only told again when it changes.</summary>
        public string Mark
        {
            get
            {
                List<string> names = Things.ConvertAll(delegate(MissingThing t) { return t.Kind + " " + t.Pack + "/" + t.Name; });
                names.Sort(StringComparer.Ordinal);
                ulong sum = 14695981039346656037UL;
                foreach (string name in names) foreach (char c in name + "\n") sum = (sum ^ c) * 1099511628211UL;
                return Things.Count + "-" + sum.ToString("x16", CultureInfo.InvariantCulture);
            }
        }
    }
}
