using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>Getting a city ready for others: what they need, and a folder with the maker's own pictures.</summary>
    internal static class SharingTests
    {
        private static string _home;

        private static void Check(bool ok, string name) { Tests.Check(ok, name); }

        public static void Run()
        {
            _home = Path.Combine(Path.GetTempPath(), "CS1_ProceduralObjects sharing");
            Clear();
            try
            {
                Together();
                Names();
                Failing();
            }
            finally { Clear(); }
        }

        private static void Clear()
        {
            if (!Directory.Exists(_home)) return;
            foreach (string file in Directory.GetFiles(_home, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal);
            Directory.Delete(_home, true);
        }

        private static string In(params string[] parts)
        {
            string path = _home;
            foreach (string p in parts) path = Path.Combine(path, p);
            return path;
        }

        private static void Put(string text, params string[] parts)
        {
            string path = In(parts);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, text);
        }

        private static StoredObject Thing(string asset, string picture, params string[] fonts)
        {
            StoredObject o = new StoredObject { Asset = asset, Kind = StoredObject.Prop, HasPicture = picture != null, Picture = picture ?? "" };
            if (fonts.Length > 0) o.Fields = new List<StoredField>();
            foreach (string f in fonts) o.Fields.Add(new StoredField { Kind = StoredField.Letters, Text = "x", Font = f });
            return o;
        }

        private static PictureIndex Look() { return new PictureIndex(new string[] { In("Textures") }, In("Fonts"), new string[] { In("255710", "900"), In("255710", "901"), In("Packs") }); }

        private static string Font(string name) { return name == "Road" ? In("Fonts", "Road.pofont") : name == "Signs" ? In("255710", "901", "Signs.pofont") : null; }

        private static Sharing Share(string city, List<StoredObject> all) { return new Sharing(city, In("Packs"), all, Look(), Font, delegate(string asset) { return asset.StartsWith("Mine."); }); }

        private static string Text(List<Sharing.Need> needs) { return string.Join(", ", needs.ConvertAll<string>(delegate(Sharing.Need n) { return n.Number + " " + n.Name + " " + n.Objects; }).ToArray()); }

        /// <summary>Lets the city use what has been collected, as the panel does.</summary>
        private static void Use(List<StoredObject> all, Dictionary<string, string> now)
        {
            string name;
            foreach (StoredObject o in all) if (o.HasPicture && now.TryGetValue(o.Picture, out name)) o.Picture = name;
        }

        private static void Together()
        {
            Put("brick", "Textures", "brick.png");
            Put("roof", "Textures", "old houses", "roof.png");
            Put("not used", "Textures", "other.png");
            Put("name = Pack one\r\ntile\r\n", "255710", "900", "ProceduralObjectsTextures.cfg");
            Put("tile", "255710", "900", "tile.png");
            string font = "name = Road\r\nnormal = Road_normal\r\nbold = Road_bold\r\nitalic = Road_italic\r\ncharSize = 50\r\nspaceWidth = 17\r\ndefaultSpacing = 3\r\n";
            Put(font, "Fonts", "Road.pofont");
            foreach (string style in new string[] { "normal", "bold", "italic" }) Put(style, "Fonts", "Road_" + style + ".png");
            Put(font.Replace("Road", "Signs"), "255710", "901", "Signs.pofont");
            File.SetAttributes(In("Textures", "brick.png"), FileAttributes.ReadOnly);

            List<StoredObject> all = new List<StoredObject>
            {
                Thing("12.Lamp_Data", "LOCALFOLDER/brick"), Thing("12.Pole_Data", "LOCALFOLDER/brick"), Thing("12.Lamp_Data", "LOCALFOLDER/roof"), Thing("Tree", "Pack one/tile"),
                Thing("Mine.Gate_Data", null, "Road", "Impact", "Arial"), Thing(Shapes.Cube, "null", "Signs", "Signs"), Thing("Tree", "LOCALFOLDER/gone"), Thing("Tree", @"C:\Users\x\AppData\Local\Colossal Order\Cities_Skylines\ModConfig\ProceduralObjects\roof.png", "Verdana")
            };
            Sharing s = Share("Haneda", all);
            Check(Text(s.Needs) == "12 Lamp 3, 0 Gate 1, 900 Pack one 1, 901 Signs 1", "what others need from the Workshop, and what only the maker has: " + Text(s.Needs));
            Check(s.Pictures == 2 && s.Loose == 2 && s.OwnFonts.Count == 1 && s.HasOwn && string.Join(", ", s.Installed.ToArray()) == "Impact, Verdana", "two pictures and a font are the maker's own: " + s.Pictures + ", " + s.OwnFonts.Count + ", and " + string.Join(", ", s.Installed.ToArray()));
            Check(!Directory.Exists(In("Packs")), "nothing is written by looking");
            string links = s.Links(delegate(ulong n) { return n == 900 ? "Tiles of the world" : null; });
            Check(links.StartsWith("[url=https://steamcommunity.com/sharedfiles/filedetails/?id=12]Lamp[/url]\r\n") && links.Contains("?id=900]Tiles of the world[/url]") && !links.Contains("Gate"), "a list of links, without what only the maker has");

            Dictionary<string, string> now = s.Collect();
            Check(now.Count == 3 && now["LOCALFOLDER/brick"] == "Haneda textures/brick" && now["LOCALFOLDER/roof"] == "Haneda textures/roof" && !now.ContainsKey("Pack one/tile"), "the city gets new names for them");
            Check(File.ReadAllText(In("Packs", "Haneda", "ProceduralObjectsTextures.cfg")) == "name = Haneda textures\r\nbrick\r\nroof\r\n" && File.ReadAllText(In("Packs", "Haneda", "roof.png")) == "roof" && !File.Exists(In("Packs", "Haneda", "other.png")), "the folder has the pictures the city uses, and the list that the old mod reads");
            Check(File.Exists(In("Packs", "Haneda", "Fonts", "Road.pofont")) && File.ReadAllText(In("Packs", "Haneda", "Fonts", "Road_italic.png")) == "italic", "and the font with its pictures");
            Check((File.GetAttributes(In("Packs", "Haneda", "brick.png")) & FileAttributes.ReadOnly) == 0 && File.Exists(In("Textures", "brick.png")), "the copies can be deleted, and the pictures are still where they were");
            Use(all, now);

            // Somebody else gets the city from the Workshop with the folder beside it.
            PictureIndex others = new PictureIndex(new string[0], null, new string[] { In("Packs") });
            Check(others.Find(all[0].Picture) != null && others.Find(all[2].Picture) != null && others.Find(all[7].Picture) != null && others.Fonts.Count == 1 && others.Problems.Count == 0, "others find all of them in it");

            s = Share("Haneda", all);
            Check(s.Pictures == 2 && s.Loose == 0 && s.HasOwn, "all of them are in the folder now");
            string list = File.ReadAllText(In("Packs", "Haneda", "ProceduralObjectsTextures.cfg"));
            Check(s.Collect().Count == 0 && File.ReadAllText(In("Packs", "Haneda", "ProceduralObjectsTextures.cfg")) == list && Directory.GetFiles(In("Packs"), "*", SearchOption.AllDirectories).Length == 7, "doing it again changes nothing");

            // The maker works on.
            File.SetAttributes(In("Textures", "brick.png"), FileAttributes.Normal);
            Put("another brick", "Textures", "brick.png");
            all[1].Picture = "LOCALFOLDER/brick";
            all.Add(Thing("Tree", "LOCALFOLDER/other"));
            s = Share("Haneda", all);
            Check(s.Pictures == 4 && s.Loose == 2, "two more: " + s.Loose + " of " + s.Pictures);
            Use(all, s.Collect());
            Check(all[1].Picture == "Haneda textures/brick 2" && all[0].Picture == "Haneda textures/brick" && all[8].Picture == "Haneda textures/other", "a picture that was changed gets a name of its own: " + all[1].Picture);
            Check(File.ReadAllText(In("Packs", "Haneda", "brick.png")) == "brick" && File.ReadAllText(In("Packs", "Haneda", "brick 2.png")) == "another brick" && File.ReadAllLines(In("Packs", "Haneda", "ProceduralObjectsTextures.cfg")).Length == 5, "nothing in the folder is written over");
            all.RemoveRange(0, 2);
            Share("Haneda", all).Collect();
            Check(File.Exists(In("Packs", "Haneda", "brick 2.png")) && File.ReadAllLines(In("Packs", "Haneda", "ProceduralObjectsTextures.cfg")).Length == 5, "nothing is taken away either, because an earlier save may use it");
        }

        private static void Names()
        {
            // Both need the same name for their folder.
            List<StoredObject> one = new List<StoredObject> { Thing("Tree", "LOCALFOLDER/brick") }, two = new List<StoredObject> { Thing("Tree", "LOCALFOLDER/brick") };
            Sharing a = Share("Port: north", one);
            Use(one, a.Collect());
            Sharing b = Share("Port_ north", two);
            Use(two, b.Collect());
            Check(Path.GetFileName(a.Folder) == "Port_ north" && Path.GetFileName(b.Folder) == "Port_ north 2" && one[0].Picture == "Port: north textures/brick" && two[0].Picture == "Port_ north textures/brick", "two cities do not get the same folder: " + Path.GetFileName(a.Folder) + ", " + Path.GetFileName(b.Folder));
            Check(Look().Find(one[0].Picture).Path != Look().Find(two[0].Picture).Path && Share("Port: north", one).Folder == a.Folder && Share("Port_ north", two).Folder == b.Folder, "and each finds its own again");

            // The city has another name now.
            Sharing c = Share("New port", one);
            Check(c.Pictures == 1 && c.Loose == 1, "what is in the folder of another city still has to come along");
            Use(one, c.Collect());
            Check(one[0].Picture == "New port textures/brick" && Share("New port", one).Loose == 0, "a city with a new name gets a new folder");

            // One that the old mod has made.
            Put("name = Coop textures\r\nwall\r\n", "Packs", "Coop", "ProceduralObjectsTextures.cfg");
            Put("wall", "Packs", "Coop", "wall.png");
            List<StoredObject> old = new List<StoredObject> { Thing("Tree", "Coop textures/wall"), Thing("Tree", "LOCALFOLDER/roof") };
            Sharing d = Share("Coop", old);
            Check(d.Pictures == 2 && d.Loose == 1, "a folder from the old mod is used on");
            Use(old, d.Collect());
            Check(File.ReadAllText(In("Packs", "Coop", "ProceduralObjectsTextures.cfg")) == "name = Coop textures\r\nwall\r\nroof\r\n" && old[1].Picture == "Coop textures/roof", "and gets the rest");

            Sharing none = Share(null, new List<StoredObject> { Thing("Tree", null), Thing(Shapes.Square, "null") });
            Check(!none.HasOwn && none.Needs.Count == 0 && none.Installed.Count == 0 && none.Links(delegate(ulong n) { return null; }) == "", "a city that uses nothing of this has nothing to share");
        }

        private static void Failing()
        {
            List<StoredObject> all = new List<StoredObject> { Thing("Tree", "LOCALFOLDER/brick"), Thing("Tree", "LOCALFOLDER/roof") };
            Sharing s = Share("Locked", all);
            string locked = In("Textures", "old houses", "roof.png");
            using (new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                bool failed = false;
                try { s.Collect(); }
                catch (IOException) { failed = true; }
                Check(failed && !File.Exists(Sharing.ListIn(s.Folder)), "a picture that cannot be read stops it, and there is no list of pictures that are not there");
            }
            Check(s.Collect().Count == 2 && File.ReadAllText(Path.Combine(s.Folder, "brick.png")).Length > 0 && !File.Exists(Path.Combine(s.Folder, "brick 2.png")), "it goes on from there the next time");
        }
    }
}
