using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using ColossalFramework.UI;
using CS1ProceduralObjects;
using UnityEngine;
using Input = CS1ProceduralObjects.Input;

namespace Bench
{
    /// <summary>
    /// Opens the panel over the largest old city, and makes and changes things in it with the mouse the way a player would. In the end every
    /// step is taken back, and the city has to be as it was, down to the last byte.
    /// </summary>
    public class PanelTest : HandTest
    {
        protected override IEnumerator Play()
        {
            Longest = 260f;
            Look(new Vector3(-300f, 330f, -900f), new Vector3(0f, 210f, 0f));
            yield return OpenOld("Haneda29", new Dictionary<string, byte[]>());
            yield return Key(KeyCode.Escape);
            GivePictures();
            Vector3 place = Place() + new Vector3(15f, 0f, -3f);
            Ground.Height = delegate { return place.y; };
            Look(place + new Vector3(5f, 5.5f, -13f), place + new Vector3(-1.5f, 1f, 0f));
            byte[] before = Record.WriteObjects(City.Record.Objects);
            int count = City.Record.Objects.Count;

            // Nothing is chosen.
            yield return PointAway();
            Stopwatch time = Stopwatch.StartNew();
            S.Open();
            Note("The panel was made in " + time.ElapsedMilliseconds + " ms.");
            yield return Wait(0.3f);
            Check(S.IsOpen && E.Main == null, "the panel opens with nothing chosen");
            yield return Look("1 start");

            // A wall, and longer by one of its sides.
            yield return Click(Labeled(Text.Kinds[0]));
            Check(City.Record.Objects.Count == count + 1 && E.Chosen.Count == 1 && S.Panel.Page == Page.Size, "one click makes a wall, and it is chosen");
            StoredObject wall = E.Main;
            yield return PointAway();
            yield return Look("2 size");
            Vector3 size = S.Drawing.BoxOf(wall).size, other = Handles.All.Side(0);
            Vector3 side = Handles.All.Side(1), along = Editor.Facing(wall) * Vector3.right;
            yield return Pull(side, side + along * 3f, false);
            Check(Near(S.Drawing.BoxOf(wall).size, size + new Vector3(3f, 0f, 0f), 0.15f) && Near(Handles.All.Side(0), other, 0.001f), "a side can be pulled, and the other one stays: " + S.Drawing.BoxOf(wall).size + " after " + size);
            Check(E.CanUndo == Text.StepSize, "that is one step to take back");
            Vector3 longer = S.Drawing.BoxOf(wall).size;
            E.Undo();
            yield return Frames(2);
            Check(Near(S.Drawing.BoxOf(wall).size, size, 0.001f), "and it can be taken back");
            E.Redo();
            yield return Frames(2);
            Check(Near(S.Drawing.BoxOf(wall).size, longer, 0.001f) && E.IsChosen(wall), "and done again");

            // A picture for it.
            yield return Click(Labeled(Text.Tools[(int)Page.Picture]));
            yield return Ready();
            yield return PointAway();
            yield return Look("3 pictures");
            UITextField search = Find<UITextField>(Root, delegate(UITextField f) { return f.isVisible; });
            Check(search != null, "there is a field to search in");
            if (search != null)
            {
                search.text = "brick";
                yield return Frames(3);
                yield return Ready();
                yield return PointAway();
                yield return Look("4 searched");
            }
            string had = wall.Picture;
            yield return Point(Root, 0.86f, 0.385f);
            yield return Frames(3);
            yield return Look("5 pointing at a picture");
            yield return Press(true);
            yield return Press(false);
            yield return Wait(0.5f);
            Check(wall.HasPicture && wall.Picture != had, "a click puts a picture on the wall: " + wall.Picture);
            yield return PointAway();
            yield return Look("6 with a picture");

            // Moved by an arrow, and along the ground.
            yield return Click(Labeled(Text.Tools[(int)Page.Move]));
            yield return PointAway();
            yield return Look("7 move");
            Vector3 was = Editor.At(wall);
            Vector3 tip = Tip(1);
            yield return Pull(tip, tip + Vector3.up * 2f, false);
            Check(Near(Editor.At(wall), was + Vector3.up * 2f, 0.1f), "an arrow moves it in one direction: " + (Editor.At(wall) - was));
            E.Undo();
            yield return Frames(2);
            Vector3 middle = Handles.All.Middle;
            yield return Pull(middle, middle + new Vector3(2f, 0f, 1f), false);
            Vector3 moved = Editor.At(wall) - was;
            Check(Mathf.Abs(moved.y) < 0.001f && moved.magnitude > 1f, "it can be dragged along the ground: " + moved);
            Check(E.CanUndo == Text.StepMove, "that is one step too");
            // The shape itself is dragged, and not only a box.
            yield return PointAt(Handles.All.Middle);
            yield return Frames(2);
            yield return Look("8 pointing at it");

            yield return Click(Labeled(Text.Tools[(int)Page.Turn]));
            yield return PointAway();
            yield return Look("9 turn");
            Quaternion faced = Editor.Facing(wall);
            yield return TurnBy(1, 40f);
            float turned = Quaternion.Angle(faced, Editor.Facing(wall));
            Check(Mathf.Abs(turned - 40f) < 3f, "a ring turns it: " + turned);

            foreach (Page page in new Page[] { Page.Color, Page.Text, Page.More })
            {
                yield return Click(Labeled(Text.Tools[(int)page]));
                yield return PointAway();
                yield return Look("10 " + page.ToString().ToLowerInvariant());
            }

            // A copy, a group, and many at once.
            S.Copy();
            yield return Frames(3);
            Check(City.Record.Objects.Count == count + 2 && E.Main != wall, "a copy is made and chosen");
            Check(!Overlap(wall, E.Main), "the copy stands beside it and not in it");
            StoredObject copy = E.Main;
            E.Choose(wall, copy);
            S.MakeGroup();
            yield return Frames(2);
            Check(wall.InGroup && copy.InGroup && copy.Group == StoredObject.Root && wall.Group == copy.Id && S.IsOneGroup, "they are a group");
            S.Panel.Show(Page.Size);
            yield return Frames(3);
            yield return Look("11 two of them");
            S.Panel.Show(Page.Move);
            E.Choose();
            yield return Frames(2);
            Handles.Box high = S.BoxOf(wall);
            yield return PointAt(high.Middle + Vector3.up * high.Half.y * 0.8f);
            yield return Frames(3);
            Check(Handles.Pointed.Count == 2, "both of the group are shown before the click");
            yield return Look("12 pointing at a group");
            yield return Press(true);
            yield return Press(false);
            Check(E.Chosen.Count == 2, "a click chooses the whole group");
            E.Choose(copy);
            S.Delete();
            yield return Frames(3);
            Check(!wall.InGroup && City.Record.Objects.Count == count + 1 && E.Main == null, "the one that is left alone is in no group any more");
            E.Undo();
            yield return Frames(3);
            Check(wall.InGroup && wall.Group == copy.Id && City.Record.Objects.Count == count + 2, "deleting is one step with that");
            yield return PointAway();

            // A frame around things in the city.
            E.Choose();
            Look(place + new Vector3(15f, 60f, -87f), place - new Vector3(15f, 0f, -3f));
            yield return Frames(3);
            float wide = Land.Camera.pixelWidth, tall = Land.Camera.pixelHeight;
            Input.mousePosition = new Vector3(wide * 0.45f, tall * 0.35f);
            yield return Frames(3);
            yield return Press(true);
            for (int i = 1; i <= 5; i++) { Input.mousePosition = new Vector3(wide * (0.45f + 0.05f * i), tall * (0.35f + 0.06f * i)); yield return Frames(1); }
            yield return Look("13 a frame");
            yield return Press(false);
            yield return Frames(3);
            Note(E.Chosen.Count + " objects are chosen.");
            int tallest = 0;
            foreach (StoredObject o in E.Chosen) if (S.Drawing.AssetOf(o).Bent && S.BoxOf(o).Half.y > 1f) tallest++;
            Check(tallest == 0, "the box of a surface is as flat as the surface: " + tallest);
            Check(E.Chosen.Count > 3, "a frame chooses what is in it");
            yield return PointAway();
            yield return Look("14 many");
            if (E.Chosen.Count > 0)
            {
                foreach (Page page in new Page[] { Page.Move, Page.Turn, Page.Size, Page.Picture, Page.Color, Page.More })
                {
                    S.Panel.Show(page);
                    yield return Frames(3);
                    Check(TooLong(Root) == "", "all texts have room on the page " + page + " with many chosen" + TooLong(Root));
                }
                S.Panel.Show(Page.Move);
                S.PutOnGround();
                S.Panel.Show(Page.Size);
                S.Grow(1.5f);
                E.End();
                yield return Frames(3);
                Check(Mathf.Abs(S.Grown - 1.5f) < 0.02f, "many grow together: " + S.Grown);
                S.Mirror();
                yield return Frames(3);
                S.Delete();
                yield return Frames(3);
            }
            yield return Speed(place);

            // Everything is taken back.
            int steps = 0;
            while (E.CanUndo != null && steps < 200) { E.Undo(); steps++; }
            yield return Frames(3);
            Note(steps + " steps were taken back.");
            Check(Same(before, Record.WriteObjects(City.Record.Objects)), "the city is as it was, down to the last byte");
            int again = 0;
            while (E.CanRedo != null && again < 200) { E.Redo(); again++; }
            while (E.CanUndo != null) E.Undo();
            yield return Frames(3);
            Check(again == steps, "all of it can be done again: " + again + " of " + steps);
            Check(Same(before, Record.WriteObjects(City.Record.Objects)), "and taken back once more, and the city is still as it was");

            yield return Key(KeyCode.Escape);
            yield return Frames(3);
            Check(!S.IsOpen, "Escape closes the panel");
            yield return Sleeping();
            yield return Leave();
            Check(GameObject.Find("CS1_ProceduralObjects_Overlay") == null && UIView.Find(Panel.RootName) == null, "nothing of the panel is left");
        }

        /// <summary>The game looks at every part of a window in every frame, also at the hidden ones. So what is not shown has to sleep.</summary>
        private IEnumerator Sleeping()
        {
            Check(PartsAwake == 0, "a closed panel has no part that is awake: " + PartsAwake);
            StoredObject one = City.Record.Objects.Find(delegate(StoredObject o) { return S.Drawing.AssetOf(o) != null; });
            foreach (Page page in new Page[] { Page.Text, Page.More })
            {
                S.Open();
                E.Choose(one);
                yield return Frames(3);
                S.Panel.Show(page);
                yield return Frames(3);
                Check(PagesAwake == 1 && PartsAwake < 700, "only the page that is shown is awake, " + page + ": " + PagesAwake + ", with " + PartsAwake + " parts");
                Mod.Toggle();
                yield return Frames(3);
                Check(!S.IsOpen && PartsAwake == 0, "and nothing is when it was closed there: " + PartsAwake);
            }
            S.Open();
            yield return PointAway();
            Check(PagesAwake == 1 && Labeled(Text.Kinds[0]) != null && Labeled(Text.Tools[0]) == null, "opened again it begins with the first page, and nothing else is there: " + PagesAwake);
            yield return Look("15 opened again");
            Mod.Toggle();
            yield return Frames(3);
        }

        private int PartsAwake { get { int n = 0; foreach (UIComponent c in Root.GetComponentsInChildren<UIComponent>()) if (c.isActiveAndEnabled) n++; return n; } }

        private int PagesAwake
        {
            get
            {
                List<object> pages = new List<object>();
                foreach (string name in new string[] { "_start", "_measure", "_building", "_outline" }) pages.Add(typeof(Panel).GetField(name, Hidden).GetValue(S.Panel));
                foreach (object page in (Array)typeof(Panel).GetField("_pages", Hidden).GetValue(S.Panel)) pages.Add(page);
                int awake = 0;
                foreach (object page in pages)
                {
                    UIPanel p = (UIPanel)page.GetType().GetField("Panel").GetValue(page);
                    if (p.gameObject.activeSelf || p.isVisibleSelf) awake++;
                }
                return awake;
            }
        }

        /// <summary>Waits until all small pictures that can be seen have been made.</summary>
        private IEnumerator Ready()
        {
            FieldInfo thread = typeof(SmallPictures).GetField("_thread", Hidden);
            float from = Time.realtimeSinceStartup;
            while (thread.GetValue(S.Small) != null && Time.realtimeSinceStartup < from + 30f) yield return null;
            Note("The small pictures were ready after " + (Time.realtimeSinceStartup - from).ToString("0.0") + " s.");
            yield return Frames(3);
        }

        private IEnumerator TurnBy(int axis, float degrees)
        {
            Handles h = Handles;
            Vector3 way = h.Axes * Handles.Way(axis), beside = Vector3.Cross(way, Land.Camera.transform.forward).normalized;
            float ring = h.RingSize(Overlay);
            Vector3 middle = h.All.Middle;
            // Where the ring comes closest to the camera.
            Vector3 toward = Vector3.Cross(way, beside).normalized;
            if (Vector3.Dot(toward, Land.Camera.transform.position - middle) < 0f) toward = -toward;
            // The other rings cross this one there.
            toward = Quaternion.AngleAxis(-25f, way) * toward;
            yield return PointAt(middle + toward * ring);
            Check(h.Hovered == axis, "the ring is found under the mouse: " + h.Hovered);
            yield return Press(true);
            for (int i = 1; i <= 10; i++) { Input.mousePosition = Land.Camera.WorldToScreenPoint(middle + Quaternion.AngleAxis(degrees * i / 10f, way) * toward * ring); yield return Frames(1); }
            yield return Frames(2);
            yield return Shoot("drag a ring");
            yield return Press(false);
        }

        private bool Overlap(StoredObject a, StoredObject b)
        {
            Handles.Box x = S.BoxOf(a), y = S.BoxOf(b);
            Vector3 between = Quaternion.Inverse(x.Turn) * (y.Middle - x.Middle);
            for (int i = 0; i < 3; i++) if (Mathf.Abs(between[i]) > x.Half[i] + y.Half[i] - 0.001f) return false;
            return true;
        }

        // Pictures and places

        /// <summary>The picture packs from the Workshop. They are only read where they are.</summary>
        /// <summary>A flat place on the apron with something around it.</summary>
        private static Vector3 Place()
        {
            Dictionary<string, List<Vector3>> squares = new Dictionary<string, List<Vector3>>();
            foreach (StoredObject o in City.Record.Objects)
            {
                Vector3 p = Editor.At(o);
                string key = Mathf.Floor(p.x / 60f) + " " + Mathf.Floor(p.z / 60f);
                if (!squares.ContainsKey(key)) squares[key] = new List<Vector3>();
                squares[key].Add(p);
            }
            List<List<Vector3>> busy = new List<List<Vector3>>(squares.Values);
            busy.Sort(delegate(List<Vector3> a, List<Vector3> b) { return b.Count.CompareTo(a.Count); });
            List<Vector3> one = busy[12];
            Vector3 middle = Vector3.zero;
            foreach (Vector3 p in one) middle += p / one.Count;
            // Half of what stands there is no lower than this.
            one.Sort(delegate(Vector3 a, Vector3 b) { return a.y.CompareTo(b.y); });
            middle.y = one[one.Count / 2].y;
            return middle;
        }

        /// <summary>How long the mod needs in a frame while the panel is open.</summary>
        private IEnumerator Speed(Vector3 place)
        {
            E.Choose();
            yield return PointAway();
            yield return Frames(3);
            Stopwatch time = Stopwatch.StartNew();
            long bytes = GC.GetTotalMemory(false);
            for (int i = 0; i < 300; i++) S.Tick();
            Note("The open panel takes " + (time.Elapsed.TotalMilliseconds / 300).ToString("0.000") + " ms in a frame and " + (GC.GetTotalMemory(false) - bytes) / 300 + " bytes.");
            float wide = Land.Camera.pixelWidth, tall = Land.Camera.pixelHeight;
            double longest = 0;
            time = Stopwatch.StartNew();
            for (int i = 0; i < 100; i++)
            {
                Input.mousePosition = new Vector3(wide * (0.35f + 0.005f * i), tall * (0.3f + 0.004f * i));
                double from = time.Elapsed.TotalMilliseconds;
                S.Tick();
                longest = Math.Max(longest, time.Elapsed.TotalMilliseconds - from);
            }
            Note("While the mouse moves over the city it takes " + (time.Elapsed.TotalMilliseconds / 100).ToString("0.00") + " ms in a frame, and " + longest.ToString("0.0") + " ms at most.");
        }
    }
}
