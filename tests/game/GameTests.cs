using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using ColossalFramework.Plugins;
using UnityEngine;
using Mode = SimulationManager.UpdateMode;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>
    /// Lets the finished mod work in the game's own code. research/findings.md has the ways in which the old mod loses things, and there is a
    /// test here for each of them. Every part runs in a game of its own.
    /// </summary>
    internal static class GameTests
    {
        private static int _passed, _failed;
        internal static string Root, Workshop;

        internal static void Check(bool ok, string name)
        {
            if (ok) _passed++; else { _failed++; Console.WriteLine("FAILED: " + name); }
        }

        private static int Main(string[] a)
        {
            string part = a[0];
            Root = a[1];
            Workshop = a[2];
            Game g = null;
            try
            {
                g = new Game(Path.Combine(Root, "bin/game/" + part));
                string mod = Path.Combine(Root, "bin/CS1_ProceduralObjects/");
                List<string> files = new List<string> { mod + "CS1_ProceduralObjects.dll", mod + "ProceduralObjects.dll" };
                if (part == "TestFile") files.Add(Path.Combine(Root, "bin/CS1_ProceduralObjects_Test/CS1_ProceduralObjects_Test.dll"));
                PluginManager.PluginInfo old = null, moveIt = null, findIt = null, ours = part == "MoveItFromWorkshop" ? g.Install(null, 3333333333, true, files.ToArray()) : g.Install("CS1_ProceduralObjects", 0, true, files.ToArray());
                PluginManager.PluginInfo other = part == "BesideWorkshop" ? g.Install(null, 3863072916, false, Directory.GetFiles(Path.Combine(Workshop, "3863072916"), "*.dll")) : g.Install("AnotherMod", 0, false, Path.Combine(Root, "bin/game/AnotherMod.dll"));
                if (part.EndsWith("OldMod")) old = g.Install(null, 1094334744, false, Path.Combine(Root, "old/mod/ProceduralObjects.dll"));
                if (part.Contains("MoveIt")) moveIt = g.Install(null, 1619685021, true, Directory.GetFiles(a[3], "*.dll"));
                if (part == "SelectInstead") moveIt = g.Install("CS1_Select", 0, true, Path.Combine(Root, "bin/game/names/MoveIt.dll"));
                if (part == "MoveIt" && Directory.Exists(Path.Combine(Workshop, "2133885971"))) findIt = g.Install(null, 2133885971, true, Path.Combine(Workshop, "2133885971/FindIt.dll"), Path.Combine(Workshop, "2133885971/CitiesHarmony.API.dll"));
                // From here on the names in our files are known, and not before.
                g.Start();
                Parts.Run(part, g, ours, other, old, moveIt, findIt);
                foreach (string error in g.Unity.Errors) Check(false, "an error in the log: " + error);
                Check(g.ErrorWindows == 0, g.ErrorWindows + " windows with errors");
            }
            catch (Exception e) { Check(false, e.ToString()); }
            if (_failed > 0 && g != null) File.WriteAllLines(Path.Combine(Root, "bin/game/" + part + ".log"), g.Unity.Log.ToArray());
            Console.WriteLine(part + ": " + _passed + " checks passed, " + _failed + " failed");
            Console.Out.Flush();
            // The game's own code has threads that never come to an end.
            Environment.Exit(_failed == 0 ? 0 : 1);
            return 0;
        }
    }

    internal static class Parts
    {
        private static Game G;

        public static void Run(string part, Game g, PluginManager.PluginInfo ours, PluginManager.PluginInfo other, PluginManager.PluginInfo old, PluginManager.PluginInfo moveIt, PluginManager.PluginInfo findIt)
        {
            G = g;
            Check(ours.isEnabled && ours.userModInstance is Mod, "the game loads the mod and starts it");
            OldNames.Look();
            Check(OldNames.Whose == (old == null ? OldNames.Owner.Us : OldNames.Owner.TheOldMod), "the small file is ours when the old mod is not there");
            switch (part)
            {
                case "Lost": Asset(); Picture(); Font(); Module(); Unreadable(); PartlyRead(); SecondCity(); Numbers(); break;
                case "Modes": Modes(); break;
                case "Switches": Switches(ours, other); break;
                case "Backup": Copies(); NoCopy(); break;
                case "TestFile": TestFile(ours); break;
                case "OldMod": OldMod(ours, old); break;
                case "FilesOfOldMod": WithOldMod.Run(G, old.GetAssemblies()[0]); break;
                case "OtherMods": case "OtherModsBesideOldMod": OtherMods(); break;
                case "MoveIt": case "ManyInMoveIt": case "MoveItFromWorkshop": RealMoveIt(part, moveIt, findIt); break;
                case "MoveItBesideOldMod": MoveIt(moveIt); break;
                case "SelectInstead": SelectInstead(moveIt); break;
                case "TurnedOff": TurnedOff.Run(G); break;
                case "NewCity": NewCity.Run(G); break;
                case "BesideWorkshop": BesideWorkshop(ours, other); break;
                default: OldCity(part); break;
            }
        }

        /// <summary>By itself, because Move It has to be there when it begins.</summary>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void RealMoveIt(string part, PluginManager.PluginInfo moveIt, PluginManager.PluginInfo findIt)
        {
#if MOVEIT
            WithMoveIt.Run(G, part, moveIt, findIt);
#endif
        }

        private static void Check(bool ok, string name) { GameTests.Check(ok, name); }

        // What other mods call

        /// <summary>The names that stay the same. Whoever has to change a line here breaks the mods and scripts of others; a new line does no harm.</summary>
        private static readonly string[] Promised =
        {
            "System.Int32 Nothing", "System.Int32 Version", "System.Boolean IsReady", "System.Int32 Changes", "System.Int32[] All", "System.Int32[] Chosen", "System.String[] Pictures",
            "Boolean Exists(Int32)", "System.Int32[] GetGroup(Int32)", "System.String GetAsset(Int32)", "Boolean IsBuilding(Int32)",
            "Vector3 GetPosition(Int32)", "Void SetPosition(Int32, Vector3)", "Quaternion GetRotation(Int32)", "Void SetRotation(Int32, Quaternion)",
            "Vector3 GetSize(Int32)", "Boolean SetSize(Int32, Vector3)", "Nullable`1 GetColor(Int32)", "Void SetColor(Int32, Nullable`1)",
            "System.String GetPicture(Int32)", "Void SetPicture(Int32, System.String)", "System.String[] GetTexts(Int32)", "Void SetText(Int32, Int32, System.String)",
            "Int32 Make(System.String, Boolean, Vector3, Quaternion)", "System.Int32[] Copy(System.Int32[], Vector3)", "Void Delete(System.Int32[])",
            // Since version 2
            "Int32 Find(Ray, Single ByRef)", "Void Place(System.Int32[], UnityEngine.Vector3[], UnityEngine.Quaternion[])", "System.Object Keep(System.Int32[])", "System.Int32[] Restore(System.Object)"
        };

        /// <summary>Another mod that only knows the names, and was not built with our file.</summary>
        private static void OtherMods()
        {
            Type api = Type.GetType("CS1ProceduralObjects.Api, CS1_ProceduralObjects");
            Check(api != null, "the class is found by its name");
            List<string> names = new List<string>();
            foreach (MemberInfo m in api.GetMembers(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)) if (!(m is MethodInfo) || !((MethodInfo)m).IsSpecialName) names.Add(m.ToString());
            foreach (string name in Promised) Check(names.Contains(name), "others can count on this name: " + name);
            foreach (string name in names) if (Array.IndexOf(Promised, name) < 0) Check(false, "a new name is not in the list of the test: " + name);

            const string thing = "111.Thing_Data";
            G.Prop(thing, 2f);
            Check(!(bool)api.GetProperty("IsReady").GetValue(null, null), "it is not ready before a city is open");
            G.Open(G.FileWith(Old(Thing(3, thing), Thing(8, thing), Thing(5, "222.Gone_Data"))), Mode.LoadGame, "Town");
            G.Frames(3);
            Check((bool)api.GetProperty("IsReady").GetValue(null, null), "and then it is");
            Check(string.Join(",", Array.ConvertAll<int, string>((int[])api.GetProperty("All").GetValue(null, null), delegate(int i) { return i.ToString(); })) == "3,8", "the objects that can be seen are there");
            Vector3 there = new Vector3(100f, 70f, -50f);
            api.GetMethod("SetPosition").Invoke(null, new object[] { 8, there });
            Check((Vector3)api.GetMethod("GetPosition").Invoke(null, new object[] { 8 }) == there, "one of them stands somewhere else");
            // The same as in the README
            object number = api.GetMethod("Make").Invoke(null, new object[] { thing, false, there, Quaternion.identity });
            api.GetMethod("SetColor").Invoke(null, new object[] { number, (Color?)Color.red });
            int made = (int)number;
            api.GetMethod("Delete").Invoke(null, new object[] { new int[] { 3 } });
            G.Frames(3);
            List<StoredObject> now = In(G.Save());
            Check(now.Count == 3 && now[0].Id == 8 && now[0].Position[0] == 100f && now[1].Asset == "222.Gone_Data" && now[2].Id == made && made > 8, "that is what the city stores, and what is missing stays: " + now.Count);
            Check(now[2].Color[0] == 1f && now[2].Color[1] == 0f && now[2].Color[2] == 0f, "the new one is red");
            G.Frames(200);

            // A tool that moves things, with an undo of its own
            Editor ours = Controller.Current.Studio.Editor;
            int[] both = { 8, made };
            object kept = api.GetMethod("Keep").Invoke(null, new object[] { both });
            G.Unity.Holds = true;
            for (int i = 1; i <= 5; i++)
            {
                api.GetMethod("Place").Invoke(null, new object[] { both, new Vector3[] { there + i * Vector3.up, there + i * Vector3.right }, null });
                G.Frames(20);
            }
            Outside bridge = Controller.Current.Outside;
            Check(bridge == null || bridge.IsBusy, "it is one step as long as the button of the mouse is held");
            G.Unity.Holds = false;
            G.Frames(200);
            now = In(G.Save());
            Check(ours.CanUndo == Text.StepMod && ours.Chosen.Count == 0 && (bridge == null || !bridge.IsBusy) && now[0].Position[1] == 75f && now[2].Position[0] == 105f, "both have been dragged: " + now[0].Position[1] + ", " + now[2].Position[0]);
            api.GetMethod("Delete").Invoke(null, new object[] { both });
            int[] again = (int[])api.GetMethod("Restore").Invoke(null, new object[] { kept });
            now = In(G.Save());
            StoredObject one = null, two = null;
            foreach (StoredObject o in now) { if (o.Id == 8) one = o; if (o.Id == made) two = o; }
            Check(again.Length == 2 && again[0] == 8 && again[1] == made && now.Count == 3 && one.Position[1] == 70f && two.Position[0] == 100f && two.Color[1] == 0f, "deleted and put back, they are as they were before they were dragged");
            G.Menu();
            Check(!(bool)api.GetProperty("IsReady").GetValue(null, null), "after the city it is not ready any more");
        }

        // What the tests work with

        internal static StoredObject Thing(int id, string asset)
        {
            return new StoredObject
            {
                Id = id, Asset = asset, Kind = StoredObject.Prop, Picture = "", Form = StoredObject.AssetForm, Scale = 1f, Tiling = 8, RenderDistance = 1400f, Smoothing = 1,
                Position = new float[] { id * 10f, 60f, -id }, Rotation = new float[] { 0f, 0f, 0f, 1f }, Color = new float[] { 1f, 1f, 1f, 1f }, Modules = new List<StoredModule>()
            };
        }

        private static StoredField Words(string text, string font)
        {
            return new StoredField { Kind = StoredField.Letters, Text = text, Font = font, Size = 40, Width = 200, Height = 90, ScaleX = 1f, ScaleY = 1f, X = 10f, Y = 10f, Color = new float[] { 0f, 0f, 0f, 1f }, BorderColor = new float[] { 0f, 0f, 0f, 1f } };
        }

        /// <summary>What the old mod would have stored in a city.</summary>
        internal static Dictionary<string, byte[]> Old(params StoredObject[] objects)
        {
            Dictionary<string, byte[]> stored = new Dictionary<string, byte[]>();
            stored[CityRecord.ObjectsName] = Record.WriteObjects(objects);
            stored[CityRecord.LayersName] = Record.WriteLayers(new StoredLayer[] { new StoredLayer { Id = 0, Name = "First" }, new StoredLayer { Id = 7, Name = "Hidden", Hidden = true } });
            stored["AnotherMod"] = new byte[] { 1, 2, 3 };
            return stored;
        }

        internal static List<StoredObject> In(byte[] file)
        {
            byte[] objects = Whole(G.Stored(file));
            if (objects.Length == 0) return new List<StoredObject>();
            List<string> unknown = new List<string>();
            List<StoredObject> all = Record.ReadObjects(objects, unknown);
            Check(unknown.Count == 0, "nothing unknown is in the city");
            return all;
        }

        internal static bool Same(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return a == b;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        internal static bool Same(StoredObject a, StoredObject b) { return Same(Record.WriteObjects(new StoredObject[] { a }), Record.WriteObjects(new StoredObject[] { b })); }

        private static bool Same(Dictionary<string, byte[]> a, Dictionary<string, byte[]> b)
        {
            if (a.Count != b.Count) return false;
            foreach (string key in a.Keys) if (!b.ContainsKey(key) || !Same(a[key], b[key])) return false;
            return true;
        }

        /// <summary>What a player does who moves something. All later functions change the city in this way.</summary>
        private static void Move(StoredObject o)
        {
            lock (City.Record)
            {
                o.Position = new float[] { o.Position[0] + 5f, o.Position[1], o.Position[2] };
                City.Record.Touch();
            }
        }

        /// <summary>Opens a city, moves its first object and saves. All other objects must be the same afterwards.</summary>
        /// <returns>The new file.</returns>
        private static byte[] ChangeAndSave(string about, params StoredObject[] objects)
        {
            G.Open(G.FileWith(Old(objects)), Mode.LoadGame, "Test");
            Check(City.Trouble == Trouble.None && City.Record.Objects.Count == objects.Length, about + ": the city is read");
            Move(City.Record.Objects[0]);
            byte[] file = G.Save();
            List<StoredObject> now = In(file);
            Check(now.Count == objects.Length, about + ": all objects are saved");
            for (int i = 0; i < now.Count; i++) Check(Same(now[i], objects[i]) == (i > 0), about + ": object " + i + (i > 0 ? " is saved as it was" : " is saved in its new place"));
            return file;
        }

        private const int MostInOne = 16711679;

        /// <summary>Puts together what is stored in pieces.</summary>
        private static byte[] Whole(Dictionary<string, byte[]> stored)
        {
            MemoryStream all = new MemoryStream();
            byte[] part;
            for (int i = 0; stored.TryGetValue(CityRecord.ObjectsName + (i == 0 ? "" : i.ToString()), out part); i++) all.Write(part, 0, part.Length);
            return all.ToArray();
        }

        /// <summary>What the last window said, also when it could not be opened. There is no interface here.</summary>
        private static string Told
        {
            get
            {
                object message = Game.Get(Controller.Current, "_message");
                return message == null ? null : (string)Game.Get(message, "Words");
            }
        }

        private static MissingThing Lacks(MissingThing.Kinds kind, string name)
        {
            Missing m = Controller.Current.Missing;
            return m == null ? null : m.Things.Find(delegate(MissingThing t) { return t.Kind == kind && t.Name == name; });
        }

        private static int Shown { get { return Controller.Current.Drawing == null ? 0 : Controller.Current.Drawing.Shows; } }

        /// <summary>What the old mod has stored in one of the player's own cities.</summary>
        internal static Dictionary<string, byte[]> StoredIn(string city, out byte[] objects)
        {
            string from = Path.Combine(GameTests.Root, "old/cities/" + city);
            objects = File.ReadAllBytes(from + ".objects.bin");
            Dictionary<string, byte[]> stored = new Dictionary<string, byte[]>();
            stored["AnotherMod"] = new byte[] { 1, 2, 3 };
            // The game cannot store more than 16 MB under one name, so the old mod has cut it in pieces.
            for (int i = 0; i * MostInOne < objects.Length; i++)
            {
                byte[] part = new byte[Math.Min(MostInOne, objects.Length - i * MostInOne)];
                Array.Copy(objects, i * MostInOne, part, 0, part.Length);
                stored[CityRecord.ObjectsName + (i == 0 ? "" : i.ToString())] = part;
            }
            if (File.Exists(from + ".layers.bin")) stored[CityRecord.LayersName] = File.ReadAllBytes(from + ".layers.bin");
            return stored;
        }

        /// <summary>Opens one of the player's own cities from the time of the old mod, changes it and saves it.</summary>
        private static void OldCity(string name)
        {
            string good = Path.Combine(GameTests.Root, "bin/cities/" + name), to = Path.Combine(GameTests.Root, "bin/game/cities/");
            Directory.CreateDirectory(to);
            byte[] all;
            Dictionary<string, byte[]> stored = StoredIn(name, out all);
            byte[] file = G.FileWith(stored);

            System.Diagnostics.Stopwatch time = System.Diagnostics.Stopwatch.StartNew();
            G.Open(file, Mode.LoadGame, name);
            long opened = time.ElapsedMilliseconds;
            List<StoredObject> before = Record.ReadObjects(all, new List<string>());
            Check(City.Trouble == Trouble.None && City.Record != null && City.Record.Objects.Count == before.Count, name + ": it is read, and has its own objects");
            Check(Same(G.Stored(G.Save()), stored), name + ": a city that is only opened and saved stays the same to the last byte");

            // Something is moved, and moved back. Then the mod has to write everything itself.
            Move(City.Record.Objects[0]);
            City.Record.Objects[0].Position = before[0].Position;
            before = null;
            time = System.Diagnostics.Stopwatch.StartNew();
            file = G.Save();
            Console.WriteLine("  " + name + ": " + City.Record.Objects.Count + " objects, opened in " + opened + " ms, " + Shown + " shown without any packages, changed and saved in " + time.ElapsedMilliseconds + " ms");
            // How much of it was our own work.
            foreach (string line in G.Unity.Log) if (line.Contains("Read ") || line.Contains("Wrote ") || line.Contains("Shows ")) Console.WriteLine("    " + line);
            Dictionary<string, byte[]> now = G.Stored(file);
            byte[] written = Whole(now);
            Check(File.Exists(good + ".objects.bin") && Same(written, File.ReadAllBytes(good + ".objects.bin")), name + ": our save holds what the old mod's own file has checked");
            Check(Same(now["AnotherMod"], stored["AnotherMod"]), name + ": what other mods have stored stays");
            File.WriteAllBytes(to + name + ".objects.bin", written);
            if (now.ContainsKey(CityRecord.LayersName)) File.WriteAllBytes(to + name + ".layers.bin", now[CityRecord.LayersName]);
            string[] copies = Directory.GetFiles(City.Copies, name + " *.objects.bin");
            Check(copies.Length == 1 && Same(File.ReadAllBytes(copies[0]), all), name + ": there is a copy of what the old mod had stored");

            int count = City.Record.Objects.Count;
            stored = now = null;
            all = written = null;
            G.Open(file, Mode.LoadGame, name);
            Check(City.Trouble == Trouble.None && City.Record.Objects.Count == count, name + ": all objects are there when our save is opened");
            Move(City.Record.Objects[0]);
            G.Save();
            Check(Directory.GetFiles(City.Copies, name + " *.objects.bin").Length == 1, name + ": there is no copy of what we have stored ourselves");
            G.Menu();
        }

        // The seven ways to lose things

        /// <summary>1. The asset is missing.</summary>
        private static void Asset()
        {
            PropInfo bench = G.Prop("1111.Bench_Data", 2f);
            Assets assets = new Assets();
            Check(assets.Find("1111.Bench_Data", false).Mesh == bench.m_mesh && assets.Find("NativeSquare_Procedural.Square_Data", false).Known == Shapes.Square && assets.Find("2222.Lamp_Data", false) == null, "a prop is known by its own shape, the square by ours, and what is not there by nothing");
            assets.Close();
            StoredObject lamp = Thing(2, "2222.Lamp_Data"), house = Thing(3, "3333.House_Data"), own = Thing(4, "Lamp from the game");
            lamp.Form = StoredObject.OwnForm;
            lamp.Points = new float[] { 0f, 0f, 0f, 1f, 0f, 0f, 1f, 1f, 0f, 0f, 1f, 3f };
            lamp.Color = new float[] { 0.5f, 0.2f, 0.1f, 1f };
            lamp.InGroup = house.InGroup = true;
            lamp.Group = StoredObject.Root;
            house.Group = 2;
            house.Kind = StoredObject.Building;
            house.Flipped = true;
            byte[] file = ChangeAndSave("an asset is missing", Thing(1, "1111.Bench_Data"), lamp, house, own);
            Check(Shown == 1 && Controller.Current.Missing.Hidden == 3, "an asset is missing: the other object is shown, and three are not");
            Check(Lacks(MissingThing.Kinds.Package, "2222") != null && Lacks(MissingThing.Kinds.Package, "3333") != null && Lacks(MissingThing.Kinds.Asset, "Lamp from the game") != null, "an asset is missing: the player can see what");
            G.Prop("2222.Lamp_Data", 1f);
            G.Building("3333.House_Data", 8f);
            G.Open(file, Mode.LoadGame, "Test");
            Check(Shown == 3 && Controller.Current.Missing.Hidden == 1, "an asset is back: its objects are shown again");
            G.Menu();
        }

        /// <summary>2. The picture is missing, also from an object with a text on it.</summary>
        private static void Picture()
        {
            StoredObject sign = Thing(2, "1111.Bench_Data"), cube = Thing(3, "NativeCube_Procedural.Cube_Data"), pack = Thing(4, "1111.Bench_Data");
            sign.HasPicture = cube.HasPicture = pack.HasPicture = true;
            sign.Picture = "LOCALFOLDER/concrete2";
            sign.Fields = new List<StoredField>(new StoredField[] { Words("Gate 71", "Arial") });
            cube.Picture = "LOCALFOLDER/Tile3";
            pack.Picture = "Some pack/Roof";
            byte[] file = ChangeAndSave("a picture is missing", Thing(1, "1111.Bench_Data"), sign, cube, pack);
            Check(Shown == 4 && Controller.Current.Missing.Hidden == 0 && Controller.Current.Missing.Plain == 3, "a picture is missing: the objects are shown without it");
            Check(Lacks(MissingThing.Kinds.Picture, "concrete2") != null && Lacks(MissingThing.Kinds.Picture, "Tile3") != null && Lacks(MissingThing.Kinds.Picture, "Roof") != null, "a picture is missing: the player can see which");
            Directory.CreateDirectory(Library.Textures);
            File.WriteAllBytes(Path.Combine(Library.Textures, "concrete2.png"), new byte[10]);
            G.Open(file, Mode.LoadGame, "Test");
            Check(Lacks(MissingThing.Kinds.Picture, "concrete2") == null && Controller.Current.Missing.Plain == 2, "a picture is back: it is found again");
            G.Menu();
        }

        /// <summary>3. The font is missing.</summary>
        private static void Font()
        {
            StoredObject sign = Thing(2, "1111.Bench_Data");
            sign.Fields = new List<StoredField>(new StoredField[] { Words("Gate 71", "Airport Taxiway"), Words("Exit", "Arial") });
            ChangeAndSave("a font is missing", Thing(1, "1111.Bench_Data"), sign);
            Check(Shown == 2 && Lacks(MissingThing.Kinds.Font, "Airport Taxiway") != null && Controller.Current.Missing.Things.Count == 1, "a font is missing: the text is shown with another, and the player can see which one is gone");
            G.Menu();
        }

        /// <summary>4. The mod is missing that has added something to an object.</summary>
        private static void Module()
        {
            StoredObject o = Thing(2, "1111.Bench_Data");
            o.Modules.Add(new StoredModule { Names = new string[] { "TypeName", "speed", "empty" }, Values = new string[] { "Someone.TheirModule", "12.5", null } });
            o.Modules.Add(new StoredModule { Names = new string[0], Values = new string[0] });
            ChangeAndSave("the mod behind a module is missing", Thing(1, "1111.Bench_Data"), o);
            Check(Shown == 2, "the mod behind a module is missing: the object is shown");
            G.Menu();
        }

        /// <summary>5. What is stored cannot be read.</summary>
        private static void Unreadable()
        {
            Dictionary<string, byte[]> good = Old(Thing(1, "1111.Bench_Data"), Thing(2, "1111.Bench_Data"));
            byte[] cut = new byte[good[CityRecord.ObjectsName].Length / 2];
            Array.Copy(good[CityRecord.ObjectsName], cut, cut.Length);
            Dictionary<string, byte[]> half = new Dictionary<string, byte[]>(good), noise = new Dictionary<string, byte[]>(good), part = new Dictionary<string, byte[]>(good), newer = new Dictionary<string, byte[]>(good), layers = new Dictionary<string, byte[]>(good);
            half[CityRecord.ObjectsName] = cut;
            noise[CityRecord.ObjectsName] = new byte[] { 0, 1, 0, 0, 0, 255, 255, 255, 255, 7, 7, 7 };
            part[CityRecord.ObjectsName + "2"] = cut;
            newer[CityRecord.OwnName] = new byte[] { 200, 0, 0, 0, 1, 2, 3, 4, 5, 6, 7, 8, 1, 2, 3, 4, 5, 6, 7, 8 };
            layers[CityRecord.LayersName] = new byte[] { 9, 9, 9 };
            foreach (KeyValuePair<string, Dictionary<string, byte[]>> c in new KeyValuePair<string, Dictionary<string, byte[]>>[] {
                new KeyValuePair<string, Dictionary<string, byte[]>>("half of it is gone", half), new KeyValuePair<string, Dictionary<string, byte[]>>("it is only noise", noise), new KeyValuePair<string, Dictionary<string, byte[]>>("a part is missing", part),
                new KeyValuePair<string, Dictionary<string, byte[]>>("a newer version wrote it", newer), new KeyValuePair<string, Dictionary<string, byte[]>>("its layers cannot be read", layers) })
            {
                G.Open(G.FileWith(c.Value), Mode.LoadGame, "Broken");
                Check(City.Trouble == Trouble.Unreadable && Told == Text.Unreadable, c.Key + ": the player is told");
                Check(Shown == 0, c.Key + ": nothing is shown");
                bool refused = false;
                try { City.Record.Touch(); } catch (InvalidOperationException) { refused = true; }
                Check(refused, c.Key + ": nothing can be changed");
                Check(Same(G.Stored(G.Save()), c.Value), c.Key + ": everything stays in the city as it was");
            }
            G.Open(G.FileWith(good), Mode.LoadGame, "Good");
            Check(City.Trouble == Trouble.None && Shown == 2 && Told == null, "the next city is fine");
            G.Menu();
        }

        /// <summary>There is something in the city that this version does not know. It must not get lost either.</summary>
        private static void PartlyRead()
        {
            Dictionary<string, byte[]> stored = Old(Thing(1, "1111.Bench_Data"));
            byte[] objects = (byte[])stored[CityRecord.ObjectsName].Clone(), name = System.Text.Encoding.UTF8.GetBytes("renderDistance");
            for (int i = 0; i + name.Length < objects.Length; i++)
            {
                int n = 0;
                while (n < name.Length && objects[i + n] == name[n]) n++;
                // Only the first one, which is the distance itself and not whether it is locked.
                if (n == name.Length) { objects[i + n - 1] = (byte)'x'; break; }
            }
            stored[CityRecord.ObjectsName] = objects;
            G.Open(G.FileWith(stored), Mode.LoadGame, "Newer");
            Check(City.Trouble == Trouble.PartlyRead && Told == Text.PartlyRead, "something new in the city: the player is told");
            Check(City.Record.Objects.Count == 1, "something new in the city: the objects are there");
            Check(Same(G.Stored(G.Save()), stored), "something new in the city: everything stays as it was");
            G.Menu();
        }

        /// <summary>6. More than one city in the same game.</summary>
        private static void SecondCity()
        {
            byte[] a = G.FileWith(Old(Thing(1, "1111.Bench_Data"), Thing(2, "1111.Bench_Data"), Thing(3, "1111.Bench_Data"))), b = G.FileWith(Old(Thing(9, "2222.Lamp_Data"))), none = G.FileWith(new Dictionary<string, byte[]>());
            string start = G.Unity.Count();
            foreach (bool menu in new bool[] { false, true })
            {
                string about = menu ? " through the main menu" : " right after each other";
                G.Open(a, Mode.LoadGame, "A");
                Check(City.Record.Objects.Count == 3 && Shown == 3, "the first city" + about);
                if (menu) G.Menu();
                G.Open(b, Mode.LoadGame, "B");
                Check(City.Record.Objects.Count == 1 && City.Record.Objects[0].Id == 9 && Shown == 1, "another city has only its own objects" + about);
                Move(City.Record.Objects[0]);
                Check(In(G.Save()).Count == 1, "another city is saved with only its own objects" + about);
                if (menu) G.Menu();
                G.Open(a, Mode.LoadGame, "A");
                Check(City.Record.Objects.Count == 3 && Shown == 3, "the first city again is not twice as large" + about);
                if (menu) G.Menu();
                foreach (Mode mode in new Mode[] { Mode.LoadGame, Mode.NewGameFromMap, Mode.NewGameFromScenario })
                {
                    G.Open(none, mode, "Empty");
                    Check(City.Trouble == Trouble.None && City.Record.Objects.Count == 0 && Shown == 0, "a city without objects stays without, " + mode + about);
                    Check(G.Stored(G.Save()).Count == 0, "nothing is stored in a city without objects, " + mode + about);
                    if (menu) G.Menu();
                }
            }
            Check(Controller.Current == null && City.Record == null && !City.IsRead, "nothing is open in the main menu");
            Check(G.Unity.Count() == start, "nothing is left of the cities. There was " + start + ", and now there is " + G.Unity.Count());
        }

        /// <summary>7. A new object must not get the number of one that cannot be shown. Groups point to each other by number.</summary>
        private static void Numbers()
        {
            StoredObject lead = Thing(900, "Gone_Data"), follower = Thing(901, "1111.Bench_Data"), stray = Thing(4, "1111.Bench_Data");
            lead.InGroup = follower.InGroup = stray.InGroup = true;
            lead.Group = StoredObject.Root;
            follower.Group = 900;
            stray.Group = 5000;
            G.Open(G.FileWith(Old(lead, follower, stray)), Mode.LoadGame, "Numbers");
            Check(Shown == 2, "two of three are shown");
            StoredObject fresh = Thing(City.Record.NewId(), "1111.Bench_Data");
            lock (City.Record)
            {
                City.Record.Objects.Add(fresh);
                City.Record.Touch();
            }
            Controller.Current.Drawing.Add(fresh);
            List<StoredObject> now = In(G.Save());
            Check(fresh.Id > 5000 && now.Count == 4 && now[3].Id == fresh.Id, "a new object gets a number that nothing uses or points to");
            Check(Same(now[0], lead) && Same(now[1], follower) && Same(now[2], stray), "the group is saved as it was");
            G.Frames(2);
            Check(Shown == 3, "the new object is shown");
            G.Menu();
        }

        // Everything else that can happen

        /// <summary>The old mod does not start in a scenario. Ours starts in everything that has a map, and in nothing else.</summary>
        private static void Modes()
        {
            G.Prop("1111.Bench_Data", 2f);
            byte[] file = G.FileWith(Old(Thing(1, "1111.Bench_Data")));
            foreach (Mode mode in new Mode[] { Mode.LoadGame, Mode.NewGameFromMap, Mode.NewGameFromScenario, Mode.NewMap, Mode.LoadMap, Mode.LoadScenario, Mode.NewScenarioFromGame, Mode.NewScenarioFromMap, Mode.UpdateScenarioFromGame, Mode.UpdateScenarioFromMap })
            {
                G.Open(file, mode, "Test");
                Check(Controller.Current != null && Shown == 1 && Maker.Current == null, "the object is shown, " + mode);
                Move(City.Record.Objects[0]);
                Check(In(G.Save()).Count == 1, "the object is saved, " + mode);
            }
            foreach (Mode mode in new Mode[] { Mode.NewAsset, Mode.LoadAsset, Mode.NewTheme, Mode.LoadTheme })
            {
                G.Open(file, mode, "Test");
                Check(Controller.Current == null && City.Record == null, "the mod stays away, " + mode);
                Check(Maker.Current != null == (mode == Mode.NewAsset || mode == Mode.LoadAsset), "only the window for makers of assets is there, " + mode);
                Check(Same(G.Stored(G.Save()), G.Stored(file)), "nothing is changed, " + mode);
            }
            G.Open(file, Mode.NewAsset, "Test");
            G.Open(file, Mode.LoadGame, "Test");
            Check(Maker.Current == null && Controller.Current != null, "a city after the asset editor: the window for makers of assets is gone");
            G.Quit();
            Check(Controller.Current == null && City.Record == null, "everything is closed when the player leaves the game");
        }

        /// <summary>Mods are turned on and off while a city is open.</summary>
        private static void Switches(PluginManager.PluginInfo ours, PluginManager.PluginInfo other)
        {
            G.Prop("1111.Bench_Data", 2f);
            // With a picture, so the mod also has to look for the pictures when it is turned on.
            StoredObject bench = Thing(1, "1111.Bench_Data");
            bench.HasPicture = true;
            bench.Picture = "LOCALFOLDER/wall";
            byte[] file = G.FileWith(Old(bench, Thing(2, "Gone_Data")));

            G.Open(file, Mode.LoadGame, "Test");
            Move(City.Record.Objects[0]);
            StoredObject moved = City.Record.Objects[0];
            G.Turn(other, true);
            Check(other.isEnabled && Shown == 1 && City.Record.Objects[0] == moved, "another mod is turned on: ours goes on");
            Check(Same(In(G.Save())[0], moved), "another mod is turned on: the change is saved");
            Move(moved);
            G.Turn(other, false);
            Move(moved);
            Check(Same(In(G.Save())[0], moved), "another mod is turned off: a change after that is saved too");

            Move(moved);
            G.Turn(ours, false);
            Check(Controller.Current == null && City.Record == null, "ours is turned off: nothing of it is left");
            byte[] saved = G.Save();
            Check(In(saved).Count == 2 && Same(In(saved)[0], moved), "ours is turned off: the last change is saved");
            G.Turn(ours, true);
            Check(Controller.Current != null && Shown == 1 && City.Record.Objects.Count == 2 && Same(City.Record.Objects[0], moved), "ours is turned on again: everything is back");
            Move(City.Record.Objects[0]);
            Check(!Same(In(G.Save())[0], moved), "ours is turned on again: changes are saved");

            G.Open(file, Mode.NewAsset, "Test");
            G.Turn(ours, false);
            Check(Maker.Current == null, "ours is turned off in the asset editor: nothing of it is left");
            G.Turn(ours, true);
            Check(Maker.Current != null && Controller.Current == null, "ours is turned on in the asset editor: the window for makers of assets is there");

            G.Turn(ours, false);
            G.Open(file, Mode.LoadGame, "Test");
            Check(Controller.Current == null && Same(G.Stored(G.Save()), G.Stored(file)), "a city is opened and saved without ours: it stays the same");
            G.Turn(ours, true);
            Check(Shown == 1 && City.Record.Objects.Count == 2 && !City.Record.Changed, "ours is turned on in an open city it has not read: the objects are there");
            Check(Same(G.Stored(G.Save()), G.Stored(file)), "ours is turned on in an open city it has not read: nothing is changed");

            Move(City.Record.Objects[0]);
            moved = City.Record.Objects[0];
            ours = G.Replace(ours);
            G.Frames(3);
            Check(ours.isEnabled && Controller.Current != null && City.Record != null && City.Record.Objects.Count == 2, "a new version arrives while a city is open: it goes on from there");
            Check(Same(In(G.Save())[0], moved), "a new version arrives while a city is open: the last change is saved");
            G.Menu();
            G.Turn(ours, false);
            G.Turn(ours, true);
            Check(Controller.Current == null, "ours is turned on in the main menu: nothing happens");
        }

        /// <summary>The file for tests in the game (tests/ingame) lies beside the mod for a while. It has to wait for its keys and do nothing else.</summary>
        private static void TestFile(PluginManager.PluginInfo ours)
        {
            G.Prop("1111.Bench_Data", 2f);
            byte[] file = G.FileWith(Old(Thing(1, "1111.Bench_Data")));
            G.Open(file, Mode.LoadGame, "Test");
            G.Frames(5);
            Check(Listeners() == 1 && Shown == 1, "the file for the test waits in an open city");
            Check(Same(G.Stored(G.Save()), G.Stored(file)), "the file for the test changes nothing");
            G.Turn(ours, false);
            G.Turn(ours, true);
            G.Frames(5);
            Check(Listeners() == 1 && Shown == 1, "the mod is turned off and on: the file for the test waits once");
            G.Open(file, Mode.LoadGame, "Test");
            G.Frames(5);
            Check(Listeners() == 1, "a second city: the file for the test waits once");
            G.Menu();
            G.Frames(2);
            Check(Listeners() == 0, "the main menu: nothing waits");
        }

        private static int Listeners() { return G.Unity.All<MonoBehaviour>().FindAll(delegate(MonoBehaviour b) { return b.GetType().FullName == "CS1ProceduralObjects.InGame.Keys"; }).Count; }

        /// <summary>The old mod's data is copied before it is written over for the first time.</summary>
        private static void Copies()
        {
            G.Prop("1111.Bench_Data", 2f);
            Dictionary<string, byte[]> stored = Old(Thing(1, "1111.Bench_Data"));
            G.Open(G.FileWith(stored), Mode.LoadGame, "By: \"the/sea\"?");
            G.Save();
            Check(!Directory.Exists(City.Copies), "there is no copy when nothing is written");
            Move(City.Record.Objects[0]);
            byte[] ours = G.Save();
            string[] objects = Directory.GetFiles(City.Copies, "*.objects.bin"), layers = Directory.GetFiles(City.Copies, "*.layers.bin");
            Check(objects.Length == 1 && layers.Length == 1 && Same(File.ReadAllBytes(objects[0]), stored[CityRecord.ObjectsName]) && Same(File.ReadAllBytes(layers[0]), stored[CityRecord.LayersName]), "there is a copy of what the old mod had stored, whatever the city is called");
            Move(City.Record.Objects[0]);
            G.Save();
            Check(Directory.GetFiles(City.Copies).Length == 2, "the next save makes no copy");

            // The old mod opens the city that ours has saved, and changes it.
            Dictionary<string, byte[]> again = G.Stored(ours);
            again[CityRecord.ObjectsName] = Record.WriteObjects(new StoredObject[] { Thing(1, "1111.Bench_Data"), Thing(2, "1111.Bench_Data") });
            G.Open(G.FileWith(again), Mode.LoadGame, "Again");
            Check(City.Trouble == Trouble.None && City.Record.Objects.Count == 2, "the old mod has changed the city since: it is read");
            Move(City.Record.Objects[0]);
            G.Save();
            Check(Directory.GetFiles(City.Copies, "Again *.objects.bin").Length == 1, "the old mod has changed the city since: there is a copy of that too");
            G.Menu();
        }

        /// <summary>The copy cannot be made. Then the old data stays, and the player hears about it.</summary>
        private static void NoCopy()
        {
            Directory.Delete(City.Copies, true);
            File.WriteAllText(City.Copies, "A file where the folder should be.");
            Dictionary<string, byte[]> stored = Old(Thing(1, "1111.Bench_Data"));
            G.Open(G.FileWith(stored), Mode.LoadGame, "Full");
            Move(City.Record.Objects[0]);
            StoredObject moved = City.Record.Objects[0];
            Check(Same(G.Stored(G.Save()), stored), "the copy fails: the city keeps what the old mod has stored");
            Check(City.Trouble == Trouble.NotSaved && Told != null && Told.StartsWith(Text.NotSaved.Substring(0, 20)), "the copy fails: the player is told");
            Check(Shown == 1 && City.Record.Changed && City.Record.Problem == null, "the copy fails: the change is still there to be saved");
            File.Delete(City.Copies);
            Check(Same(In(G.Save())[0], moved) && City.Trouble == Trouble.None, "the next save works, and has the change");
            G.Menu();
        }

        /// <summary>The old mod's real file is on the computer.</summary>
        private static void OldMod(PluginManager.PluginInfo ours, PluginManager.PluginInfo old)
        {
            G.Prop("1111.Bench_Data", 2f);
            Check(!old.isEnabled && old.GetAssemblies().Count == 1, "the old mod is there, and turned off");
            Dictionary<string, byte[]> stored = Old(Thing(1, "1111.Bench_Data"));
            byte[] file = G.FileWith(stored);
            G.Open(file, Mode.LoadGame, "Test");
            Check(OldNames.Whose == OldNames.Owner.TheOldMod, "the old mod's file is there and not our small one");
            Check(City.Trouble == Trouble.None && Shown == 1, "the old mod is off: ours works");
            Move(City.Record.Objects[0]);
            StoredObject moved = City.Record.Objects[0];
            Check(Same(In(G.Save())[0], moved), "the old mod is off: ours saves");

            // The old mod runs in the rest of this test, as well as it can here. What goes wrong in it is its own business.
            int before = G.Unity.Errors.Count;
            G.Turn(old, true);
            Move(moved);
            Check(Same(In(G.Save())[0], moved), "the old mod is turned on in an open city: ours goes on until the city is closed");
            G.Open(file, Mode.LoadGame, "Test");
            Check(City.Trouble == Trouble.OldMod && City.Record == null && Controller.Current.Drawing == null, "the old mod is on: ours leaves the city alone");
            Check(InGame.TheOldMod.Running != null && InGame.TheOldMod.Running.GetType().Assembly == old.GetAssemblies()[0], "the old mod is on: the test for the game finds it");
            Check(Told == Text.OldModOn, "the old mod is on: the player is told what to do");
            byte[] own;
            Check(!G.Stored(G.Save()).TryGetValue(CityRecord.OwnName, out own), "the old mod is on: ours stores nothing");
            G.Turn(old, false);
            Check(City.Record == null, "the old mod is turned off in the same city: ours waits for the next one");
            G.Open(file, Mode.LoadGame, "Test");
            Check(City.Trouble == Trouble.OldMod && City.Record == null && Told == Text.OldModRuns, "the old mod is off, but nobody has told it to stop: ours leaves the next city alone too, and the player is told what to do");
            Check(!G.Stored(G.Save()).TryGetValue(CityRecord.OwnName, out own), "the old mod is off, but nobody has told it to stop: ours stores nothing");
            // The main menu is another scene, so Unity takes away everything that was in the city.
            G.Menu();
            G.Unity.NewScene();
            G.Open(file, Mode.LoadGame, "Test");
            Check(City.Trouble == Trouble.None && Shown == 1, "a city that is opened from the main menu is ours again");
            G.Menu();
            OnlyOurs(before);
        }

        /// <summary>Who makes the mod has it twice: the copy that was built here, which is on, and the one from the Workshop, which is off.</summary>
        private static void BesideWorkshop(PluginManager.PluginInfo ours, PluginManager.PluginInfo shared)
        {
            Check(!shared.isEnabled && shared.GetAssemblies().Count == 2 && ours.GetAssemblies().Count == 2, "each copy has its two files: " + ours.GetAssemblies().Count + " and " + shared.GetAssemblies().Count);
            G.Prop("1111.Bench_Data", 2f);
            G.Open(G.FileWith(Old(Thing(1, "1111.Bench_Data"))), Mode.LoadGame, "Test");
            G.Frames(3);
            Check(City.Trouble == Trouble.None && Shown == 1 && Controller.Current.Outside != null, "ours works beside the one from the Workshop");
            GameObject names = GameObject.Find("Logic_ProceduralObjects");
            Check(names != null && Array.TrueForAll(names.GetComponents<MonoBehaviour>(), delegate(MonoBehaviour b) { return ours.GetAssemblies().Contains(b.GetType().Assembly); }), "the small file that is started is the one beside ours");
            Move(City.Record.Objects[0]);
            StoredObject moved = City.Record.Objects[0];
            Check(Same(In(G.Save())[0], moved), "ours saves beside the one from the Workshop");
            G.Menu();
        }

        /// <summary>Move It believes that our mod is the old one. It must not look for things that are not there.</summary>
        private static void MoveIt(PluginManager.PluginInfo moveIt)
        {
            Type tool = null;
            foreach (Assembly a in moveIt.GetAssemblies()) if (a.GetName().Name == "MoveIt") tool = a.GetType("MoveIt.MoveItTool");
            FieldInfo field = tool.GetField("PO", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            G.Prop("1111.Bench_Data", 2f);
            byte[] file = G.FileWith(Old(Thing(1, "1111.Bench_Data")));
            for (int i = 0; i < 2; i++)
            {
                G.Open(file, Mode.LoadGame, "Test");
                IsQuiet(field, "Move It is on, city " + (i + 1));
                // Move It forgets its part when a city is closed.
                G.Menu();
                field.SetValue(null, null);
            }
            G.Turn(moveIt, false);
            G.Open(file, Mode.LoadGame, "Test");
            Check(field.GetValue(null) == null, "Move It is off: nothing is done to it");
            G.Turn(moveIt, true);
            IsQuiet(field, "Move It is turned on in an open city");
            G.Menu();
            // It has been faster than ours, and has turned its part on.
            object part = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(field.FieldType);
            Game.Set(part, "Enabled", true);
            field.SetValue(null, part);
            G.Open(file, Mode.LoadGame, "Test");
            IsQuiet(field, "Move It has turned its part on by itself");
            G.Menu();
            OnlyOurs(0);
        }

        /// <summary>Our own mod Select has the place of Move It. Other mods find the names of Move It there, but nothing behind them asks for our objects.</summary>
        private static void SelectInstead(PluginManager.PluginInfo select)
        {
            const string bench = "1111.Bench_Data";
            Type tool = null, prop = null;
            foreach (Assembly a in select.GetAssemblies()) { tool = tool ?? a.GetType("MoveIt.MoveItTool"); prop = prop ?? a.GetType("MoveIt.MoveableProp"); }
            object chosen = tool.Assembly.GetType("MoveIt.Action").GetField("selection").GetValue(null);
            G.Map();
            G.Prop(bench, 2f);
            StoredObject cabin = Thing(2, bench);
            cabin.Modules.Add(new StoredModule
            {
                Names = new string[] { "TypeID", "enabled", "pointA", "pointB", "speedCurve", "groupFollows", "timer", "animDurationAB", "animDurationBA", "restingTimePointA", "restingTimePointB" },
                Values = new string[] { "BackAndForthModule", "True", "(0, 0, 0)", "(0, 6, 0)", "1", "False", "0", "3", "3", "3", "3" },
                Position = new float[] { 0f, 0f, 0f }, Rotation = new float[] { 0f, 0f, 0f, 1f }
            });
            byte[] file = G.FileWith(Old(Thing(1, bench), cabin));
            G.Open(file, Mode.LoadGame, "Test");
            G.Frames(3);
            Controller c = Controller.Current;
            Check(Shown == 2 && c.Outside != null, "ours works beside it");
            Check(GameObject.Find("MIT_POLogic") == null && !G.Unity.Log.Exists(delegate(string line) { return line.Contains("[CS1_ProceduralObjects]") && line.Contains("Move It"); }), "nobody looks for the part of Move It that is not there");
            G.Tool = (ToolBase)G.Part(tool);
            G.Frames(3);
            Check(!c.Outside.IsInUse, "its tool does not ask for our objects, so what moves by itself does not have to stand still");

            ushort number = G.Put(bench, new Vector3(0f, 60f, 0f), 0f);
            MethodInfo add = chosen.GetType().GetMethod("Add");
            add.Invoke(chosen, new object[] { Activator.CreateInstance(prop, new InstanceID { Prop = number }) });
            List<int> ours = new List<int>();
            List<InstanceID> others = new List<InstanceID>();
            Studio.ChosenInMoveIt(ours, others);
            Check(ours.Count == 0 && others.Count == 1 && others[0].Prop == number, "our panel knows which props are chosen there when it is opened from there");
            c.Outside.LetGo();
            Check((int)chosen.GetType().GetProperty("Count").GetValue(chosen, null) == 1, "and leaves them chosen");
            G.Tool = null;
            Check(Same(G.Stored(G.Save()), G.Stored(file)), "looking changes nothing");
            G.Menu();
            Check(GameObject.Find("Logic_ProceduralObjects") == null && Controller.Current == null, "nothing is left when the city is closed");
        }

        private static void IsQuiet(FieldInfo field, string about)
        {
            object part = field.GetValue(null);
            Check(part != null && !(bool)Game.Get(part, "Enabled"), about + ": its part for these objects is turned off");
            Check(part != null && !(bool)part.GetType().GetProperty("Active", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(part, null), about + ": its button for these objects is off");
        }

        /// <summary>Another mod runs as well as it can here. What goes wrong in it is its own business, but ours may have no part in it.</summary>
        internal static void OnlyOurs(int from)
        {
            foreach (string error in G.Unity.Errors.GetRange(from, G.Unity.Errors.Count - from))
                foreach (string line in error.Split('\n')) if (line.Contains("  at CS1ProceduralObjects.") && !line.Contains(".Testing.")) Check(false, "ours has a part in this error: " + error);
            G.Unity.Errors.RemoveRange(from, G.Unity.Errors.Count - from);
            G.ForgetErrorWindows();
        }
    }
}
