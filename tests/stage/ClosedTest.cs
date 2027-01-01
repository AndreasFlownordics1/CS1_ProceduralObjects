using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using ColossalFramework.UI;
using CS1ProceduralObjects;
using ICities;
using UnityEngine;
using Input = CS1ProceduralObjects.Input;
using What = CS1ProceduralObjects.Hold;

namespace Bench
{
    /// <summary>The game's own props whose shape Unity does not tell. Here are some real ones, and the game's own files to find their shapes in.</summary>
    public class ClosedTest : HandTest
    {
        private const string Stop = "Bus stop", Fountain = "Large fountain", Bench = "Park bench", Rider = "Rider statue", Gate = "Industrial gate";
        private static readonly Vector3 Middle = new Vector3(0f, 60f, 0f);
        private readonly Dictionary<string, byte[]> _stored = new Dictionary<string, byte[]>();
        private readonly Dictionary<string, ushort> _numbers = new Dictionary<string, ushort>();
        private GameCity _city;
        private GameShapes _shapes;

        private static List<StoredObject> Objects { get { return City.Record.Objects; } }
        private static byte[] Now { get { return Record.WriteObjects(Objects); } }

        protected override IEnumerator Play()
        {
            Longest = 200f;
            Ground.Height = delegate { return Middle.y; };
            _city = GameCity.Under(Screen);
            MakeGround(Middle);
            TellHeight(Middle.y);
            string list = Path.GetFullPath("Data/Shapes of the game.bin");
            File.Delete(list);
            _shapes = GameShapes.Running = new GameShapes(Setup[1] + "/Cities_Data", list, Log.Write);
            Check(_shapes.Wait(true) && _shapes.Count > 1000 && File.Exists(list), "the shapes of the game are found: " + _shapes.Count);
            Add(Stop, "sharedassets11.assets", "bus-stop", "Custom/Props/Prop/Default", new Vector3(-3.6f, 0f, 0f), 20f);
            Add(Fountain, "sharedassets11.assets", "large-fountain", "Custom/Props/Prop/Default", new Vector3(1.6f, 0f, 1.5f), 0f);
            Add(Bench, "sharedassets9.assets", "park_bench_01", "Custom/Props/Prop/Default", new Vector3(0.4f, 0f, -2.6f), 200f);
            Add(Rider, "sharedassets11.assets", "rider_statue", "Custom/Props/Prop/Default", new Vector3(7f, 0f, 9f), 150f);
            Add(Gate, "sharedassets11.assets", "gate_industrial", "Custom/Props/Prop/Fence", new Vector3(-6f, 0f, 9f), 0f);
            yield return Open(_stored, LoadMode.NewGame, "Town");
            View();
            yield return PointAway();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            yield return Alike();
            yield return Size();
            yield return Corners();
            yield return Back();
            yield return Saved();
            yield return Without();
            yield return Leave();
        }

        private void View() { Look(Middle + new Vector3(-3f, 5.5f, -11.5f), Middle + new Vector3(-0.8f, 1.4f, 0f)); }

        private void Add(string name, string file, string mesh, string shader, Vector3 at, float turn)
        {
            _numbers[name] = _city.Put(ClosedProp(_city, _shapes, name, file, mesh, shader), Middle + at, turn);
        }

        private IEnumerator Choose(string name)
        {
            E.Choose();
            Check(S.Invite(Standing.Prop(_numbers[name]), false), name + " can be chosen");
            yield return Frames(2);
        }

        private Color32[] Seen() { return Seen(960, 540); }

        /// <summary>An object made of such a prop looks as the prop did.</summary>
        private IEnumerator Alike()
        {
            yield return PointAway();
            yield return Look("1 as the game has them");
            Color32[] game = Seen();
            foreach (string name in new string[] { Stop, Fountain, Bench, Rider, Gate })
            {
                yield return Choose(name);
                Asset asset = S.Drawing.AssetOf(E.Main);
                Check(asset.IsClosed && asset.Form != null && Sizing.Can(E.Main, asset), name + " has a shape that Unity does not tell, and it is known");
                // Nothing is different, but now it is ours.
                E.Do("Test", delegate { });
                E.End();
                yield return Frames(3);
            }
            E.Choose();
            yield return Frames(3);
            yield return PointAway();
            Color32[] ours = Seen();
            yield return Look("2 made into objects");
            Check(Objects.Count == 5 && S.Drawing.Shows == 5 && _city.PropCount == 0, "all five are objects now: " + S.Drawing.Shows + ", " + _city.PropCount);
            Check(Different(game, ours) < 960 * 540 / 1000, "they look the same as before: " + Different(game, ours) + " of " + 960 * 540 + " pixels are different");
        }

        private IEnumerator Size()
        {
            StoredObject stop = Objects[0];
            E.Choose(stop);
            S.Panel.Show(Page.Size);
            yield return PointAway();
            Check(Says(Text.WidthName) && !Says(Text.ShapeIsLocked) && Labeled(Text.Grasps[1]) != null, "it has a size that can be changed");
            Vector3 was = S.Drawing.BoxOf(stop).size;
            Check(Mathf.Abs(was.x - 4.1f) < 0.1f && Mathf.Abs(was.y - 3.2f) < 0.1f, "it is as large as it is: " + was);
            yield return Look("3 its size");
            Mod.Settings.KeepShape = true;
            yield return TypeIn(Text.WidthName, "8.2");
            Vector3 now = S.Drawing.BoxOf(stop).size;
            Check(Mathf.Abs(now.x - 8.2f) < 0.01f && Mathf.Abs(now.y / was.y - 2f) < 0.02f && stop.Points != null && stop.Points.Length == 511 * 3, "it is twice as large: " + now);
            yield return PointAway();
            yield return Look("4 twice as large");
            Mod.Settings.KeepShape = false;
            Vector3 top = Handles.All.Side(3);
            yield return Pull(top, top + Vector3.up * 0.9f, false);
            yield return Frames(3);
            Vector3 high = S.Drawing.BoxOf(stop).size;
            Check(high.y > now.y + 0.7f && Mathf.Abs(high.x - now.x) < 0.01f, "it can be pulled up: " + high);
            yield return PointAway();
            yield return Look("5 pulled up");
            Undo(2);
            yield return Frames(3);
            Check(Near(S.Drawing.BoxOf(stop).size, was, 0.001f), "and it is small again: " + S.Drawing.BoxOf(stop).size);
        }

        private void Undo(int steps) { for (int i = 0; i < steps; i++) S.Undo(); }

        private IEnumerator Corners()
        {
            StoredObject bench = Objects[2];
            E.Choose(bench);
            S.Panel.Show(Page.Size);
            Look(Middle + new Vector3(-1.4f, 1.9f, -5.2f), Middle + new Vector3(-0.1f, 0.8f, -2.6f));
            yield return Frames(3);
            yield return Click(Labeled(Text.Grasps[1]));
            yield return PointAway();
            Shaper shaper = S.Shaper;
            Check(shaper.IsOn && shaper.Solid.Corners.Length > 50, "it can be taken by its corners: " + (shaper.Solid == null ? 0 : shaper.Solid.Corners.Length));
            int top = 0;
            for (int i = 1; i < shaper.Solid.Corners.Length; i++) if (shaper.InCity(shaper.Solid.Corners[i]).y > shaper.InCity(shaper.Solid.Corners[top]).y) top = i;
            Vector3 at = shaper.InCity(shaper.Solid.Corners[top]);
            Vector3 way = shaper.Facing * shaper.Solid.WayOf(What.Corner, top, shaper.Own(Overlay.Eye)), to = at + Vector3.ProjectOnPlane(Vector3.up * 0.5f, way);
            Input.Keys = new KeyCode[] { KeyCode.LeftControl };
            yield return Pull(at, to, false);
            Input.Keys = new KeyCode[0];
            yield return Frames(3);
            float near = float.MaxValue;
            foreach (Vector3 c in shaper.Solid.Corners) near = Mathf.Min(near, Vector3.Distance(shaper.InCity(c), to));
            Check(near < 0.02f && S.Drawing.BoxOf(bench).size.y > 1.1f && bench.Points != null, "with Ctrl a corner of it can be pulled freely: " + S.Drawing.BoxOf(bench).size + ", " + near + " m from where it should be");
            yield return PointAway();
            yield return Look("6 a corner of the bench");
            View();
            S.Shaper.Take(Grasp.Whole);
            yield return Frames(3);
        }

        /// <summary>The first steps were made with five different ones chosen, one after the other.</summary>
        private IEnumerator Back()
        {
            byte[] now = Now;
            int props = _city.PropCount, steps = 0;
            for (; E.CanUndo != null && steps < 100; steps++) E.Undo();
            yield return Frames(3);
            Check(Objects.Count == 0 && _city.PropCount == 5, "all of them can be put back as props: " + _city.PropCount + " after " + steps + " steps");
            for (; steps > 0; steps--) E.Redo();
            yield return Frames(3);
            Check(Same(now, Now) && _city.PropCount == props && S.Drawing.Shows == 5, "and be made into objects again");
        }

        private IEnumerator Saved()
        {
            E.Choose(Objects[1]);
            S.Panel.Show(Page.Size);
            Mod.Settings.KeepShape = true;
            yield return TypeIn(Text.WidthName, "6");
            E.Choose();
            yield return PointAway();
            yield return Frames(3);
            Color32[] before = Seen();
            byte[] now = Now;
            yield return Save();
            yield return Leave();
            // As when the game is started again: it is only remembered where the shapes are.
            GameShapes.Running = new GameShapes(Setup[1] + "/Cities_Data", Path.GetFullPath("Data/Shapes of the game.bin"), Log.Write);
            yield return Open(_stored, LoadMode.LoadGame, "Town");
            View();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            yield return PointAway();
            yield return Frames(3);
            Check(S.Drawing.Shows == 5 && S.Drawing.Problems.Count == 0 && Same(now, Now), "they are the same when the city is opened again: " + S.Drawing.Shows);
            Check(Different(before, Seen()) < 960 * 540 / 1000, "and look the same: " + Different(before, Seen()));
            yield return Look("7 opened again");
        }

        /// <summary>The game's files can be somewhere else, or be made in another way one day.</summary>
        private IEnumerator Without()
        {
            byte[] now = Now;
            yield return Leave();
            GameShapes.Running = new GameShapes(Path.GetFullPath("Data"), null, Log.Write);
            yield return Open(_stored, LoadMode.LoadGame, "Town");
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            yield return PointAway();
            Check(S.Drawing.Shows == 3 && S.Drawing.Problems.Count == 2, "without the game's files, those with a shape of their own cannot be shown: " + S.Drawing.Shows + " and " + S.Drawing.Problems.Count);
            Check(Same(now, Now), "but the city keeps them");
            E.Choose(Objects[0]);
            S.Panel.Show(Page.Size);
            yield return Frames(3);
            Check(Says(Text.ShapeIsLocked) && !Says(Text.WidthName) && !Says(Text.SizeHelp), "and the player is told that the size of the others stays");
            yield return Look("8 without the files");
            GameShapes.Running = _shapes;
        }
    }
}
