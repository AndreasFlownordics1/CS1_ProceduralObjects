using System;
using System.Collections.Generic;
using System.IO;
using ColossalFramework;
using ColossalFramework.Packaging;
using Mode = SimulationManager.UpdateMode;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>What the player has turned off in Content Manager is not loaded by the game. The list of what is missing says so, and turns it on.</summary>
    internal static class TurnedOff
    {
        private const string Slab = "111.Slab_Data", Other = "111.Other_Data", House = "222.House_Data", Gone = "222.Gone_Data", Nowhere = "333.Nowhere_Data", Mine = "My things.Lamp_Data", Game = "Delineator 02",
            FlatSlab = "111.Slab NTCP_Data", CarSlab = "111.Other Prop_Data";

        private static void Check(bool ok, string name) { GameTests.Check(ok, name); }

        /// <summary>A file with one asset, and what belongs to it. The game reads it from the disk.</summary>
        private static Package Make(Game G, string package, params string[] assets)
        {
            Package p = new Package(package);
            foreach (string a in assets)
            {
                p.AddAsset(a + "_Data", new System.Text.UTF8Encoding().GetBytes("the model of " + package + a), Package.AssetType.Object, false);
                p.AddAsset(a, new System.Text.UTF8Encoding().GetBytes("about " + package + a), UserAssetType.CustomAssetMetaData, false);
            }
            p.packageMainAsset = assets[0];
            string path = Path.Combine(G.Folder, assets[0] + ".crp");
            p.Save(path, false);
            PackageManager.Remove(p, false);
            p = new Package(null, path);
            foreach (string a in assets) p.Find(a).isEnabled = false;
            return p;
        }

        public static void Run(Game G)
        {
            PackageManager.assetStateSettingsFile = global::Settings.userGameState;
            // One item in the Workshop with two files, which are two packages with the same name for the game.
            Package slab = Make(G, "111", "Slab", "Slab variation"), other = Make(G, "111", "Other"), house = Make(G, "222", "House"), mine = Make(G, "My things", "Lamp");
            string[] all = { Slab, Other, House, Gone, Nowhere, Mine, Game, Slab, FlatSlab, CarSlab };
            Dictionary<string, Stock.State> now = Stock.Look(all);
            Check(now[FlatSlab] == Stock.State.TurnedOff && now[CarSlab] == Stock.State.TurnedOff, "so are the ones that other mods have made copies of");
            Check(now.Count == 9 && now[Slab] == Stock.State.TurnedOff && now[Other] == Stock.State.TurnedOff && now[House] == Stock.State.TurnedOff && now[Mine] == Stock.State.TurnedOff, "what is turned off is found, also in the second file of a package");
            Check(now[Gone] == Stock.State.TakenOut && now[Nowhere] == Stock.State.NotHere && now[Game] == Stock.State.NotHere, "what is not there is told apart from it");
            Check(!slab.Find("Slab").isEnabled && !house.Find("House").isEnabled, "looking changes nothing");
            now = Stock.TurnOn(new string[] { Slab, Gone });
            Check(now[Slab] == Stock.State.NextTime && now[Gone] == Stock.State.TakenOut && slab.Find("Slab").isEnabled && slab.Find("Slab variation").isEnabled, "it is turned on, with what belongs to it");
            Check(!other.Find("Other").isEnabled && !house.Find("House").isEnabled, "nothing else is");
            slab.Find("Slab").isEnabled = false;

            G.Prop("444.Thing_Data", 2f);
            G.Open(G.FileWith(Parts.Old(Parts.Thing(1, "444.Thing_Data"), Parts.Thing(2, Slab), Parts.Thing(3, Slab), Parts.Thing(4, Other), Parts.Thing(5, House), Parts.Thing(6, Gone), Parts.Thing(7, Nowhere), Parts.Thing(8, Mine), Parts.Thing(9, Game))), Mode.LoadGame, "Town");
            Message list = Window;
            Check(list != null && list.Rows == 5 && Controller.Current.Missing.Hidden == 8, "the player is told what is missing: " + (list == null ? "nothing" : list.Rows + " rows"));
            Message.Item first = Row(list, "Slab"), two = Row(list, "House"), nowhere = Row(list, "Nowhere"), lamp = Row(list, "Lamp"), game = Row(list, Game);
            Check(first.About.EndsWith(Text.TurnedOff) && first.Button == Text.TurnOn && two.Button == Text.TurnOn && lamp.Button == Text.TurnOn, "what is turned off has a button: " + first.About);
            Check(nowhere.About.EndsWith(Text.NotHere) && nowhere.Button == Text.Workshop && game.About.EndsWith(Text.FromGame) && game.Button == null, "and what is not here leads to the Workshop: " + nowhere.About);
            Check(list.Other == Text.TurnAllOn, "one button is for all of it");
            lamp.Click();
            Check(mine.Find("Lamp").isEnabled && Row(list, "Lamp").About.EndsWith(Text.NextTime) && Row(list, "Lamp").Button == null && !slab.Find("Slab").isEnabled, "the button of a row turns on that one");
            list.DoOther();
            Check(slab.Find("Slab").isEnabled && other.Find("Other").isEnabled && house.Find("House").isEnabled, "the button for all turns on the rest");
            Message after = Window;
            Check(after != null && !ReferenceEquals(after, list) && after.Other == null && Row(after, "Slab").About.EndsWith(Text.NextTime) && Row(after, "Slab").Button == Text.Workshop, "the list says when it comes");
            // The package has one thing that comes, and one that its author has taken out.
            Check(Row(after, "House").About.EndsWith(string.Format(Text.Changed, "Gone")), "and what never comes: " + Row(after, "House").About);
            Check(!City.Record.Changed, "the city itself is not changed");
            G.Menu();

            // The next time the game is started.
            GameSettings.SaveAll();
            string file = Path.Combine(ColossalFramework.IO.DataLocation.localApplicationData, global::Settings.userGameState + ".cgs");
            Check(File.Exists(file) && new SavedBool(slab.Find("Slab").checksum + ".enabled", PackageManager.assetStateSettingsFile, false).value, "the game keeps it with its own settings");
            Real();
        }

        private static Message Window { get { return (Message)Testing.Game.Get(Controller.Current, "_message"); } }

        private static Message.Item Row(Message list, string name)
        {
            for (int i = 0; i < list.Rows; i++) if (list.Row(i).Name.StartsWith(name)) return list.Row(i);
            throw new Exception(name + " is not on the list.");
        }

        /// <summary>The same with the packages of the player that the objects of an old city are made from. Their files are only read.</summary>
        private static void Real()
        {
            string from = Path.Combine(GameTests.Root, "old/cities/Haneda29.objects.bin");
            if (!File.Exists(from) || !Directory.Exists(GameTests.Workshop)) { Console.WriteLine("  The packages of an old city are not here, so they were not tried."); return; }
            List<string> names = Record.ReadObjects(File.ReadAllBytes(from), new List<string>()).ConvertAll<string>(delegate(StoredObject o) { return o.Asset; });
            // The cube and the square are made in code.
            names.RemoveAll(delegate(string n) { return Shapes.Known(n) != null; });
            Dictionary<ulong, bool> numbers = new Dictionary<ulong, bool>();
            foreach (string n in names) if (Missing.Number(n) != 0) numbers[Missing.Number(n)] = Directory.Exists(Path.Combine(GameTests.Workshop, Missing.Number(n).ToString()));
            int files = 0, here = 0;
            List<Package> packages = new List<Package>();
            foreach (KeyValuePair<ulong, bool> n in numbers)
            {
                if (!n.Value) continue;
                here++;
                foreach (string path in Directory.GetFiles(Path.Combine(GameTests.Workshop, n.Key.ToString()), "*.crp", SearchOption.AllDirectories)) { packages.Add(new Package(null, path)); files++; }
            }
            foreach (Package p in packages) foreach (Package.Asset a in p.FilterAssets(UserAssetType.CustomAssetMetaData)) a.isEnabled = false;
            Dictionary<string, Stock.State> off = Stock.Look(names), on = Stock.TurnOn(names);
            int[] count = new int[4], then = new int[4];
            foreach (string n in names) { count[(int)off[n]]++; then[(int)on[n]]++; }
            Console.WriteLine("  Haneda29: " + numbers.Count + " packages, " + here + " of them here in " + files + " files. Objects not here " + count[0] + ", taken out " + count[1] + ", turned off " + count[2] + ", on " + count[3] + ". Turned on: " + then[3]);
            Check(count[2] > 8000 && count[1] + count[3] == 0 && then[2] == 0 && then[3] == count[2] && then[0] == count[0] && then[1] == count[1], "the assets of real packages are found and turned on");
            int still = 0;
            foreach (Package p in packages) if (p.packageMainAsset != null && p.Find(p.packageMainAsset) != null && !p.Find(p.packageMainAsset).isEnabled) still++;
            Check(still > 0, "what no object is made from stays off: " + still + " files");
        }
    }
}
