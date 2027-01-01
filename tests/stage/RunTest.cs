using System.Collections;
using System.Collections.Generic;
using System.IO;
using CS1ProceduralObjects;
using CS1ProceduralObjects.InGame;
using ColossalFramework;
using UnityEngine;
using Movement = CS1ProceduralObjects.Movement;

namespace Bench
{
    /// <summary>The test for the game (tests/ingame) goes through an old city here first, so it does not fail in front of the player.</summary>
    public class RunTest : GameRunTest
    {
        protected override IEnumerator Play()
        {
            Longest = 500f;
            Look(new Vector3(-300f, 330f, -900f), new Vector3(0f, 210f, 0f));
            GameCity city = GameCity.Under(Screen);
            GameShapes shapes = GameShapes.Running = new GameShapes(Setup[1] + "/Cities_Data", null, CS1ProceduralObjects.Log.Write);
            shapes.Wait(true);
            yield return OpenOld("Haneda29", new Dictionary<string, byte[]>());
            yield return Key(KeyCode.Escape);
            GivePictures();
            // Something of the game's own for the part that does what a player does.
            PropInfo truck = PrefabCollection<PropInfo>.FindLoaded("1113128156.Oil Truck JA-SS Prop_Data");
            BuildingInfo first = PrefabCollection<BuildingInfo>.FindLoaded(City.Record.Objects.Find(delegate(StoredObject o) { return o.Kind == StoredObject.Building && Mod.Drawing.AssetOf(o) != null; }).Asset);
            PropInfo mine = city.Prop("A truck", truck.m_mesh, truck.m_material, false, 1f, 1f);
            BuildingInfo house = city.House("A house", first.m_mesh, first.m_material, 4, 4);
            for (int i = 0; i < 3; i++) city.Put(mine, new Vector3(-250f + 6f * i, 205f, -700f), 30f * i);
            city.Put(house, new Vector3(-150f, 205f, -700f), 45f, 0);
            foreach (string mesh in Closed) ClosedProp(city, shapes, "The game's " + mesh, "sharedassets11.assets", mesh, "Custom/Props/Prop/Default");
            new GameObject("Clock").AddComponent<Clock>();
            byte[] all = Record.WriteObjects(City.Record.Objects);
            GameRun.Eye = Picture;
            GameRun.Height = delegate { return 205f; };
            Ground.Height = GameRun.Height;
            // The elevators are stored somewhere on their way.
            float farthest = 0f;
            foreach (StoredObject o in City.Record.Objects)
            {
                Movement m = Movement.Of(o);
                if (m != null && Mod.Drawing.Moves(o)) farthest = Mathf.Max(farthest, Mathf.Max(m.A.magnitude, m.B.magnitude));
            }
            CS1ProceduralObjects.InGame.Keys.Listen();
            PutSmallFile();
            // The game's interface keeps a few materials for each sheet of pictures it has shown, so the first window has to be seen before anything is counted.
            Mod.TellMissing();
            yield return Frames(5);
            yield return Key(KeyCode.Escape);
            yield return Frames(5);
            int renderers = FindObjectsOfType<MeshRenderer>().Length, meshes = Resources.FindObjectsOfTypeAll<Mesh>().Length, materials = Resources.FindObjectsOfTypeAll<Material>().Length, pictures = Resources.FindObjectsOfTypeAll<Texture2D>().Length;
            List<Material> before = null;
            for (int run = 1; run <= 2; run++)
            {
                yield return PressKeys();
                Check(GameRun.Report == null, "the keys start the test");
                while (GameRun.Report == null) yield return null;
                Note("Run " + run + "\n" + GameRun.Report);
                Check(GameRun.Problems == 0, "run " + run + " finds nothing wrong");
                Check(!GameRun.Report.Contains("OldMod") && !GameRun.Report.Contains("old mod"), "it does not take our own small file for the old mod");
                Check(run == 1 != GameRun.Report.Contains("the same places as last time"), "run " + run + " looks from " + (run == 1 ? "new places" : "the same places"));
                yield return Frames(5);
                Check(Tells("Now save this copy"), "the player is told what to do next");
                yield return Shoot("run " + run + " ended");
                yield return Key(KeyCode.Escape);
                Check(City.Record.Changed && City.Trouble == Trouble.None, "the next save is written by the mod");
                Check(GameRun.Report.Contains("Move by themselves: 29 objects") && GameRun.Report.Contains("29 of them have moved, at most " + farthest.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)), "the elevators have been seen moving as far as they go: " + farthest);
                Check(GameRun.Report.Contains("Everything was undone") && Same(all, Record.WriteObjects(City.Record.Objects)), "the objects are as they were");
                Check(GameRun.Report.Contains("Unity does not tell the shape of 12 of them. 12 of those are in the game's files") && GameRun.Report.Contains("  11 of them were made larger."), "the game's own shapes are read and can be made larger");
                Check(!S.IsOpen && city.PropCount == 3 && city.HouseCount == 1, "the panel is closed, and the props and buildings of the game are there");
                Check(Mod.Drawing.Far == 1f && Vector3.Distance(Land.Camera.transform.position, new Vector3(-300f, 330f, -900f)) < 0.01f, "the camera and the distance are as before");
                int m = Resources.FindObjectsOfTypeAll<Mesh>().Length, k = Resources.FindObjectsOfTypeAll<Material>().Length, t = Resources.FindObjectsOfTypeAll<Texture2D>().Length;
                Note("Meshes " + meshes + " and " + m + ", materials " + materials + " and " + k + ", pictures " + pictures + " and " + t);
                // The panel is there from the first time it was opened, so the second run is the one that must not leave more.
                bool fresh = before == null;
                Dictionary<string, int> kinds = new Dictionary<string, int>();
                if (!fresh) foreach (Material left in Resources.FindObjectsOfTypeAll<Material>()) if (!before.Contains(left)) { string what = left.name + " with " + left.shader.name + " and " + (left.HasProperty("_MainTex") && left.mainTexture != null ? left.mainTexture.name : "nothing"); int n; kinds.TryGetValue(what, out n); kinds[what] = n + 1; }
                foreach (KeyValuePair<string, int> n in kinds) Note("  left " + n.Value + " times: " + n.Key);
                Check(FindObjectsOfType<MeshRenderer>().Length == renderers && (fresh || m <= meshes + 2 && k <= materials + 3 && t <= pictures + 3), "nothing of the test is left");
                before = new List<Material>(Resources.FindObjectsOfTypeAll<Material>());
                meshes = m;
                materials = k;
                pictures = t;
            }
            // The same keys end it.
            yield return PressKeys();
            yield return Frames(100);
            Check(GameRun.Report == null, "the third test runs");
            yield return PressKeys();
            Check(GameRun.Report != null && GameRun.Report.Contains("The player stopped it"), "the same keys end the test");
            Check(GameObject.Find("CS1_ProceduralObjects") != null, "the objects are there again");
            yield return Key(KeyCode.Escape);
            // Also while there is something in the city that the test has made.
            yield return PressKeys();
            GameRun last = FindObjectOfType<GameRun>();
            Check(last != null && GameRun.Report == null, "the fourth test runs");
            while (GameRun.Report == null && City.Record.Objects.Count == StoredObjectsHaneda) yield return null;
            Check(GameRun.Report == null && S.IsOpen, "it has made something");
            yield return PressKeys();
            Check(GameRun.Report != null && GameRun.Report.Contains("The player stopped it") && GameRun.Report.Contains("Everything was undone"), "the keys end it there too");
            Check(Same(all, Record.WriteObjects(City.Record.Objects)) && !S.IsOpen, "and what it had made is gone");
            yield return Leave();
        }

        private const int StoredObjectsHaneda = 12861;
    }
}
