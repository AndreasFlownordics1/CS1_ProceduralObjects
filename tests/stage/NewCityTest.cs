using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using ColossalFramework;
using ColossalFramework.Packaging;
using ColossalFramework.UI;
using CS1ProceduralObjects;
using CS1ProceduralObjects.InGame;
using ICities;
using UnityEngine;

namespace Bench
{
    /// <summary>The test for the game (tests/ingame) begins in a new city here, and brings the objects of an old one into it.</summary>
    public class NewCityTest : GameRunTest
    {
        /// <summary>The one with the most objects, and one that is not on this computer.</summary>
        private const string Slab = "1414928831", Lost = "927884813";
        private const int Side = OldCity.Side, Middle = Side / 2;
        private readonly ushort[] _land = new ushort[Side * Side];

        /// <summary>Hills with water between them, and one large plain in the north east. It is 80 m high.</summary>
        private WaterSimulation.Cell[] MakeLand()
        {
            WaterSimulation.Cell[] water = new WaterSimulation.Cell[_land.Length];
            for (int z = 0; z < Side; z++)
                for (int x = 0; x < Side; x++)
                {
                    float high = x >= 500 && x <= 830 && z >= 560 && z <= 830 ? 80f : 60f + 25f * Mathf.Sin(x / 7f) * Mathf.Cos(z / 9f);
                    _land[z * Side + x] = (ushort)(high * 64f);
                    if (high < 45f) water[z * Side + x].m_height = (ushort)((45f - high) * 64f);
                }
            return water;
        }

        private float HeightAt(Vector3 at)
        {
            int x = Mathf.Clamp(Mathf.RoundToInt(at.x / 16f) + Middle, 0, Side - 1), z = Mathf.Clamp(Mathf.RoundToInt(at.z / 16f) + Middle, 0, Side - 1);
            return _land[z * Side + x] / 64f;
        }

        private static uint Plant(GameCity city, TreeInfo tree, Vector3 at)
        {
            uint id;
            city.Trees.CreateTree(out id, ref SimulationManager.instance.m_randomizer, tree, at, true);
            return id;
        }

        protected override IEnumerator Play()
        {
            Longest = 560f;
            Look(new Vector3(-300f, 330f, -900f), new Vector3(0f, 210f, 0f));
            GameCity city = GameCity.Under(Screen);
            GameShapes shapes = GameShapes.Running = new GameShapes(Setup[1] + "/Cities_Data", null, CS1ProceduralObjects.Log.Write);
            shapes.Wait(true);
            LoadAssets(OldCity.Name);
            foreach (string mesh in Closed) ClosedProp(city, shapes, "The game's " + mesh, "sharedassets11.assets", mesh, "Custom/Props/Prop/Default");
            string old = Setup[3] + "/old/cities/";
            List<StoredObject> before = Record.ReadObjects(File.ReadAllBytes(old + OldCity.Name + ".objects.bin"), new List<string>());

            // A map as the game has it, with a tree and a road where the airport will be, and one of each where it will not.
            WaterSimulation water = Screen.Shelf.gameObject.AddComponent<WaterSimulation>();
            WaterSimulation.Cell[] cells = MakeLand();
            GameCity.Land(_land);
            TerrainManager ground = TerrainManager.instance;
            ushort[] land = (ushort[])_land.Clone();
            GameScreen.Set(water, "m_waterBuffers", new WaterSimulation.Cell[][] { cells, cells });
            GameScreen.Set(water, "m_simulationBufferLock", new object());
            GameScreen.Set(ground, "m_waterSimulation", water);
            TreeInfo oak = city.Tree("An oak");
            Vector3 inside = new Vector3(1900f, 80f, 2300f), far = new Vector3(-3000f, 80f, -3000f);
            uint gone = Plant(city, oak, inside), stays = Plant(city, oak, far);
            ushort road = city.Bridge(inside + 100f * Vector3.left, inside + 100f * Vector3.right, 16f);
            Check(city.Trees.m_trees.ItemCount() == 3 && city.Roads.m_segments.ItemCount() == 2 && city.Roads.m_nodes.ItemCount() == 3, "there are two trees and a road");
            GameRun.Eye = Picture;
            Ground.Height = GameRun.Height = HeightAt;
            new GameObject("Clock").AddComponent<Clock>();

            // An asset from the Workshop that the player has turned off.
            PackageManager.assetStateSettingsFile = Settings.userGameState;
            string slab = before.Find(delegate(StoredObject o) { return o.Asset.StartsWith(Slab + "."); }).Asset;
            Package package = new Package(Slab);
            package.AddAsset(slab.Substring(Slab.Length + 1), new byte[] { 1 }, Package.AssetType.Object, false);
            package.AddAsset("Slab", new byte[] { 2 }, UserAssetType.CustomAssetMetaData, false).isEnabled = false;
            package.packageMainAsset = "Slab";
            int slabs = before.FindAll(delegate(StoredObject o) { return o.Asset == slab; }).Count;

            Dictionary<string, byte[]> stored = new Dictionary<string, byte[]>();
            SimulationMetaData about = SimulationManager.instance.m_metaData;
            about.m_updateMode = SimulationManager.UpdateMode.LoadGame;
            yield return Open(stored, LoadMode.NewGame, "New city");
            GivePictures();
            CS1ProceduralObjects.InGame.Keys.Listen();
            PutSmallFile();
            Check(Window == null && Mod.Drawing == null, "there is nothing in the new city");

            // What can be in the way
            yield return PressKeys();
            Check(Tells("There are no objects in this city") && TooLong(Window) == "", "without the files the player is told that there is nothing to look at");
            yield return Key(KeyCode.Escape);
            Directory.CreateDirectory(GameRun.Folder);
            foreach (string kind in new string[] { ".objects.bin", ".layers.bin", ".ground.bin" }) File.Copy(old + OldCity.Name + kind, Path.Combine(GameRun.Folder, OldCity.Name + kind), true);
            yield return PressKeys();
            yield return Wait(1f);
            Check(Tells("Start a new city on the map Diamond Coast") && TooLong(Window) == "", "an older city is left alone");
            yield return Shoot("1 not a new city");
            yield return Key(KeyCode.Escape);
            about.m_updateMode = SimulationManager.UpdateMode.NewGameFromMap;
            yield return PressKeys();
            yield return UntilAsked("Turn on");
            Check(Tells("1 of the packages they need is turned off") && Tells("Without it, " + slabs.ToString("#,0", CultureInfo.InvariantCulture) + " of the objects cannot be seen") && TooLong(Window) == "", "the player is told about the package that is turned off");
            yield return PointAway();
            yield return Shoot("2 a package is turned off");
            yield return Click(Button(Text.Cancel));
            yield return Frames(3);
            Check(Window == null && !package.Find("Slab").isEnabled && FindObjectOfType<GameRun>() == null, "Cancel leaves it off");
            yield return PressKeys();
            yield return UntilAsked("Turn on");
            yield return Click(Button("Turn on"));
            yield return Frames(3);
            Check(package.Find("Slab").isEnabled && Tells("start a new city on the map Diamond Coast again") && FindObjectOfType<GameRun>() == null && TooLong(Window) == "", "it is turned on, and the player knows what to do now");
            yield return PointAway();
            yield return Shoot("3 it is turned on");
            yield return Key(KeyCode.Escape);
            yield return PressKeys();
            yield return Wait(1f);
            Check(Tells("the game only loads them with the next city") && TooLong(Window) == "" && FindObjectOfType<GameRun>() == null, "in the same city it does not go on without the package");
            yield return Key(KeyCode.Escape);

            // The next city. The game makes these anew for each one.
            SimulationManager.instance.m_metaData = about = new SimulationMetaData { m_CityName = "New city", m_updateMode = SimulationManager.UpdateMode.NewGameFromMap };
            // It was opened from inside the last one, so a package that is turned on is not loaded.
            Package late = new Package(Lost);
            List<string> lost = new List<string>();
            foreach (StoredObject o in before) if (o.Asset.StartsWith(Lost + ".") && !lost.Contains(o.Asset)) lost.Add(o.Asset);
            for (int i = 0; i < lost.Count; i++) late.AddAsset(lost[i].Substring(Lost.Length + 1), new byte[] { 3, (byte)i }, Package.AssetType.Object, false);
            late.AddAsset("Main", new byte[] { 4 }, UserAssetType.CustomAssetMetaData, false);
            late.packageMainAsset = "Main";
            yield return PressKeys();
            yield return UntilAsked("Go on");
            Check(Tells("3,592 of the 12,861 objects of Haneda29 cannot be seen") && Tells("started from the main menu") && TooLong(Window) == "", "the player is told that a package is not loaded, and why");
            yield return PointAway();
            yield return Shoot("3 it is not loaded");
            yield return Click(Button(Text.Cancel));
            yield return Frames(3);
            Check(Window == null && City.Record.Objects.Count == 0 && Mod.Drawing == null && FindObjectOfType<GameRun>() == null, "Cancel ends it there");
            yield return PressKeys();
            yield return UntilAsked("Go on");
            yield return Click(Button("Go on"));
            yield return UntilAsked("Bring in");
            Check(Tells("12,861 objects of Haneda29"), "the player can go on all the same");
            yield return Click(Button(Text.Cancel));
            yield return Frames(3);
            PackageManager.Remove(late, false);

            // And one that was started from the main menu.
            yield return PressKeys();
            yield return UntilAsked("Bring in");
            Check(Tells("12,861 objects of Haneda29") && TooLong(Window) == "", "now it asks whether to bring them in");
            yield return PointAway();
            yield return Shoot("4 the question");
            yield return Click(Button(Text.Cancel));
            yield return Frames(3);
            Check(Window == null && City.Record.Objects.Count == 0 && !City.Record.Changed && Mod.Drawing == null, "Cancel changes nothing in the city");
            Check(city.Trees.m_trees.ItemCount() == 3 && HeightAt(inside) == 80f, "and nothing on its map");
            // The player has looked at the panel first, and made something.
            S.Open();
            yield return Frames(3);
            StoredObject own = Box(new Vector3(0f, 80f, 0f), 4f * Vector3.one);
            S.Toggle();
            yield return PressKeys();
            yield return Wait(1f);
            Check(Tells("There is 1 object in this city already") && TooLong(Window) == "" && City.Record.Objects.Count == 1 && City.Record.Objects[0] == own && FindObjectOfType<GameRun>() == null, "what the player has made is left alone");
            yield return Shoot("4 something of the player");
            yield return Key(KeyCode.Escape);
            yield return Clear();
            Check(City.Record.Objects.Count == 0 && Mod.Drawing != null, "now it is empty again");
            Check(Directory.GetDirectories(GameRun.Folder).Length == 0, "no report is written about any of that");
            yield return PressKeys();
            yield return UntilAsked("Bring in");
            yield return PressKeys();
            yield return Frames(3);
            Check(Tells("The player stopped it") && GameRun.Problems == 0 && City.Record.Objects.Count == 0 && Directory.GetFiles(GameRun.Folder, "report.txt", SearchOption.AllDirectories).Length == 1, "the same keys end it there too, and there is a report");
            yield return Key(KeyCode.Escape);
            yield return PressKeys();
            yield return UntilAsked("Bring in");
            yield return Click(Button("Bring in"));
            Check(GameRun.Report == null, "the test runs");
            for (int i = 0; City.Record.Objects.Count == 0 && i < 600; i++) yield return null;
            Check(City.Record.Objects.Count == 12861 && Mod.Drawing != null && Mod.Drawing.Shows > 9000, "the objects are there: " + (Mod.Drawing == null ? 0 : Mod.Drawing.Shows) + " are shown");
            Check(city.Trees.m_trees.ItemCount() == 2 && city.Trees.m_trees.m_buffer[gone].m_flags == 0 && city.Trees.m_trees.m_buffer[stays].m_flags != 0, "the tree that was in the way is gone, and the other one stands");
            Check(city.Roads.m_segments.m_buffer[road].m_flags == NetSegment.Flags.None && city.Roads.m_segments.ItemCount() == 1 && city.Roads.m_nodes.ItemCount() == 1, "so is the road with its two ends");
            int changed = 0, missed = 0;
            for (int i = 0; i < land.Length; i++) if (_land[i] != land[i]) { changed++; if (ground.FinalHeights[i] != _land[i]) missed++; }
            Check(changed > 1000 && missed == 0, "the game knows the new land everywhere: " + changed + " heights are changed, and it missed " + missed);
            yield return Frames(20);
            yield return Shoot("5 brought in");
            while (GameRun.Report == null) yield return null;
            Note(GameRun.Report);
            Check(GameRun.Problems == 0, "the test finds nothing wrong");
            Check(!GameRun.Report.Contains("OldMod") && !GameRun.Report.Contains("old mod"), "it does not take our own small file for the old mod");
            yield return Frames(5);
            Check(Tells("save the city under a new name") && TooLong(Window) == "", "the player is told what to do next");
            yield return Shoot("6 done");
            yield return Key(KeyCode.Escape);

            float[] from = before[0].Position, to = City.Record.Objects[0].Position;
            Vector3 move = new Vector3(Mathf.Round(to[0] - from[0]), Mathf.Round(to[1] - from[1]), Mathf.Round(to[2] - from[2]));
            Check(GameRun.Report.Contains("moved by " + move + " m. 1 trees and 1 pieces of road") && GameRun.Report.Contains("3 props of the game"), "the report tells what was done: " + move);
            yield return Save();
            yield return Leave();
            about.m_updateMode = SimulationManager.UpdateMode.LoadGame;
            yield return Open(stored, LoadMode.LoadGame, "New city");
            List<StoredObject> now = City.Record.Objects;
            int wrong = 0;
            for (int i = 0; i < now.Count && i < before.Count; i++)
            {
                // The ways of the elevators are places on the map, so they are moved too when this is written.
                StoredObject there = before[i].Copy();
                there.Position = new float[] { there.Position[0] + move.x, there.Position[1] + move.y, there.Position[2] + move.z };
                if (!Same(Record.WriteObjects(new StoredObject[] { now[i] }), Record.WriteObjects(new StoredObject[] { there }))) wrong++;
            }
            Check(now.Count == before.Count && wrong == 0, "saved and opened again, they are the same objects, moved by the same: " + wrong + " wrong of " + now.Count);
            yield return Leave();
        }

        private IEnumerator UntilAsked(string button)
        {
            for (int i = 0; i < 600 && (Window == null || Button(button) == null); i++) yield return null;
        }
    }
}
