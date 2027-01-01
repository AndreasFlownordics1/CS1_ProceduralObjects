using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>The list of what a city needs and this computer does not have, and what the player has chosen.</summary>
    internal static class ListTests
    {
        private static void Check(bool ok, string name) { Tests.Check(ok, name); }

        public static void Run(string cities)
        {
            Lists();
            OldCity(cities);
            Choices();
        }

        private static StoredObject Object(string asset, string picture, params string[] fonts)
        {
            StoredObject o = new StoredObject { Asset = asset, Kind = StoredObject.Prop, HasPicture = picture != null, Picture = picture ?? "", Fields = new List<StoredField>() };
            foreach (string f in fonts) o.Fields.Add(new StoredField { Kind = StoredField.Letters, Text = "A", Font = f });
            return o;
        }

        private static string Say(MissingThing t) { return t.Kind + " " + t.Name + " " + t.Number + " " + t.Pack + " " + t.Objects + " " + string.Join("+", t.Assets.ToArray()); }

        private static void Lists()
        {
            List<StoredObject> city = new List<StoredObject>();
            city.Add(Object("12.Here_Data", null));
            city.Add(Object("12.Here_Data", "LOCALFOLDER/wall.png", "Arial"));
            city.Add(Object("34.One_Data", "LOCALFOLDER/wall.png", "Nobody"));
            city.Add(Object("34.Two_Data", null));
            city.Add(Object("34.Two_Data", null));
            city.Add(Object("Bench 01", null));
            city.Add(Object("12.Here_Data", "Big pack/sign.png", "Nobody", "Nobody", "Other"));
            city.Add(Object("12.Here_Data", @"C:\Users\somebody\Textures\old.png"));
            city.Add(Object("12.Here_Data", "LOCALFOLDER/here.png"));
            Missing m = Missing.In(city, delegate(StoredObject o) { return o.Asset.StartsWith("12."); }, delegate(string p) { return p.EndsWith("here.png"); }, delegate(string f) { return f == "Arial"; });
            List<string> said = m.Things.ConvertAll<string>(Say);
            Check(m.All == 9 && m.Hidden == 4 && m.Plain == 3, "how many are not shown, and how many are shown without their picture or font: " + m.Hidden + ", " + m.Plain);
            string all = string.Join("; ", said.ToArray());
            Check(all == "Package 34 34  3 34.One_Data+34.Two_Data; Asset Bench 01 0  1 Bench 01; Font Nobody 0  1 ; Font Other 0  1 ; Picture old.png 0  1 ; Picture sign.png 0 Big pack 1 ; Picture wall.png 0  1 ", "everything that is missing, each thing once: " + all);

            string mark = m.Mark;
            city.Add(Object("34.Two_Data", null));
            Missing more = Missing.In(city, delegate(StoredObject o) { return o.Asset.StartsWith("12."); }, delegate(string p) { return p.EndsWith("here.png"); }, delegate(string f) { return f == "Arial"; });
            Check(more.Mark == mark, "the list is the same when only more objects need the same");
            city.Add(Object("56.Three_Data", null));
            Check(Missing.In(city, delegate(StoredObject o) { return o.Asset.StartsWith("12."); }, delegate(string p) { return p.EndsWith("here.png"); }, delegate(string f) { return f == "Arial"; }).Mark != mark, "and another one when something else is missing");
            Missing nothing = Missing.In(city, delegate { return true; }, delegate { return true; }, delegate { return true; });
            Check(nothing.Things.Count == 0 && nothing.Hidden == 0 && nothing.Plain == 0, "nothing is missing");

            Check(Missing.Number("927884813.Airport line_Data") == 927884813 && Missing.Number("Bench 01") == 0 && Missing.Number("a.b_Data") == 0 && Missing.Number(null) == 0 && Missing.Number(".x") == 0, "the number of a package");
            Check(Missing.Tidy("927884813.Airport line_Data") == "Airport line" && Missing.Tidy("Bench 01") == "Bench 01" && Missing.Tidy("1._Data") == "1._Data" && Missing.Tidy(null) == "", "the name of an asset");
        }

        /// <summary>What Haneda29 is missing when nothing at all is there, against what was counted in it another way.</summary>
        private static void OldCity(string folder)
        {
            string file = Path.Combine(folder, "Haneda29.objects.bin");
            if (!File.Exists(file)) return;
            List<StoredObject> objects = Record.ReadObjects(File.ReadAllBytes(file), new List<string>());
            Stopwatch time = Stopwatch.StartNew();
            Missing m = Missing.In(objects, delegate { return true; }, delegate { return false; }, delegate { return true; });
            double took = time.Elapsed.TotalMilliseconds;
            List<string> said = m.Things.ConvertAll<string>(delegate(MissingThing t) { return t.Name + " " + t.Objects; });
            Check(string.Join(", ", said.ToArray()) == "concrete2 954, concrete5 290, concrete4 20, japan-airlines-logo-vector-01 12, Roof3 9, Tile3 9, Slab 5, Slab02 1", "the pictures Haneda29 needs: " + string.Join(", ", said.ToArray()));
            Check(took < 200, "it takes no time: " + took + " ms");
        }

        private static void Choices()
        {
            string folder = Path.Combine(Path.GetTempPath(), "CS1_ProceduralObjects choices " + Process.GetCurrentProcess().Id), path = Path.Combine(folder, "settings.xml");
            List<string> log = new List<string>();
            Directory.CreateDirectory(folder);
            try
            {
                Settings s = Settings.Load(path, log.Add);
                Check(s.Far == 1f && s.LargestPicture == 2048 && s.TellMissing && log.Count == 0, "how everything is in the beginning");
                s.Far = 2.5f;
                s.LargestPicture = 4096;
                s.TellMissing = false;
                Check(!s.See("Haneda", "a") && s.See("Haneda", "a") && !s.See("Haneda", "b") && !s.See("Osaka", "b") && s.See("Haneda", "b"), "a list is new until the player has seen it for that city");
                s.Save(path);
                s.Save(path);
                Settings again = Settings.Load(path, log.Add);
                Check(again.Far == 2.5f && again.LargestPicture == 4096 && !again.TellMissing && again.See("Haneda", "b") && log.Count == 0, "the choices are there the next time");
                Check(Directory.GetFiles(folder).Length == 1, "only one file is left");

                File.Move(path, path + ".new");
                Check(Settings.Load(path, log.Add).Far == 2.5f, "a crash between the two steps of saving loses nothing");
                File.WriteAllText(path, "<Settings><Far>");
                again = Settings.Load(path, log.Add);
                Check(again.Far == 1f && log.Count == 1 && File.Exists(path + ".bad"), "a damaged file is kept, and everything is as in the beginning");
                File.WriteAllText(path, "<Settings><Far>900</Far><LargestPicture>3000</LargestPicture><SeenMissing><Seen City=\"A\" /><Seen City=\"B\" List=\"c\" /></SeenMissing><FromLater>1</FromLater></Settings>");
                again = Settings.Load(path, log.Add);
                Check(again.Far == Settings.FurthestFar && again.LargestPicture == 2048 && again.SeenMissing.Length == 1 && log.Count == 1, "choices out of range are put right, and what is not known does no harm");
                for (int i = 0; i < 80; i++) again.See("City " + i, "x");
                Check(again.SeenMissing.Length == 50 && again.See("City 79", "x") && !again.See("City 5", "x"), "only the latest cities are remembered");
            }
            finally { Directory.Delete(folder, true); }
        }
    }
}
