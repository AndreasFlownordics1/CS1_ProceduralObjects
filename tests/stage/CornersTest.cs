using System;
using System.Collections;
using System.Collections.Generic;
using ColossalFramework.UI;
using CS1ProceduralObjects;
using ICities;
using UnityEngine;
using Input = CS1ProceduralObjects.Input;
using What = CS1ProceduralObjects.Hold;

namespace Bench
{
    /// <summary>Pulls corners, edges and sides with the mouse in the city, and a cage around several things.</summary>
    public class CornersTest : HandTest
    {
        private const string Paint = "775511559.Hatched Marking 01 - part 2_Data", Grass = "1258125733.R69 Ploppable Grass Square16_Data", PotName = "1179245434.Planter (large)_Data";
        private static readonly Vector3 Middle = new Vector3(0f, 60f, 0f);
        private readonly Dictionary<string, byte[]> _stored = new Dictionary<string, byte[]>();
        private readonly Dictionary<string, Packages.Thing> _things = new Dictionary<string, Packages.Thing>();
        private GameCity _city;
        private StoredObject _box;

        private Shaper Shaper { get { return S.Shaper; } }
        private Solid Solid { get { return S.Shaper.Solid; } }
        private byte[] Now { get { return Record.WriteObjects(City.Record.Objects); } }

        protected override IEnumerator Play()
        {
            Longest = 330f;
            Ground.Height = delegate { return Middle.y; };
            _city = GameCity.Under(Screen);
            MakeGround(Middle);
            foreach (string from in new string[] { "Coop-Bird", "Haneda29" }) foreach (Packages.Thing t in new Packages(Land, Setup[3] + "/bin/bench/" + from + ".assets.bin").Things) _things[t.Name] = t;
            foreach (string name in new string[] { Grass, PotName }) _city.Prop(name, _things[name].Mesh, _things[name].Material, false, 1f, 1f);
            _city.Prop(Paint, _things[Paint].Mesh, _things[Paint].Material, true, 1f, 1f);
            Packages.Thing large = Largest;
            _city.Prop(large.Name, large.Mesh, large.Material, false, 1f, 1f);
            yield return Open(_stored, LoadMode.NewGame, "Small town");
            View();
            yield return PointAway();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            _box = Box(0f, 0f, 2f);

            yield return Page1();
            if (Wants("Pulled")) yield return Pulled();
            if (Wants("Alt")) yield return WithKeys();
            if (Wants("Chosen")) yield return Chosen();
            if (Wants("Rows")) yield return Rows();
            if (Wants("Escape")) yield return Escaping();
            if (Wants("Sticks")) yield return Sticks();
            if (Wants("Tidy")) yield return TidiedUp();
            if (Wants("Cage")) yield return Caged();
            if (Wants("Flat")) yield return OnTheGround();
            if (Wants("Surface")) yield return Surface();
            if (Wants("Pot")) yield return Pot();
            if (Wants("Saved")) yield return Saved();
            if (Wants("Off")) yield return TurnedOff();
            if (Wants("Quick")) yield return Quick(large.Name);
            yield return Leave();
        }

        private Packages.Thing Largest
        {
            get
            {
                Packages.Thing found = new Packages.Thing();
                foreach (Packages.Thing t in _things.Values) if (!t.Decal && t.Mesh.isReadable && t.Mesh.vertexCount < 30000 && (found.Mesh == null || t.Mesh.vertexCount > found.Mesh.vertexCount)) found = t;
                return found;
            }
        }

        private void View() { Look(Middle + new Vector3(-4f, 4.6f, -7f), Middle + new Vector3(0.3f, 0.9f, 0f)); }

        /// <summary>A box that stands on the ground and is not turned.</summary>
        private StoredObject Box(float x, float z, float size)
        {
            S.Make(Kind.Box);
            E.Do(Text.StepSize, delegate(StoredObject o)
            {
                Vector3 now = S.Drawing.BoxOf(o).size;
                Sizing.Stretch(o, S.Drawing.AssetOf(o), new Vector3(size / now.x, size / now.y, size / now.z), Vector3.zero);
                o.Position = new float[] { Middle.x + x, Middle.y, Middle.z + z };
                o.Rotation = new float[] { 0f, 0f, 0f, 1f };
            });
            E.End();
            S.PutOnGround();
            return E.Main;
        }

        private StoredObject Put(string name, float x, float z)
        {
            Asset asset = S.Drawing.Catalog.Find(name, false);
            Color own = asset.Material.HasProperty("_Color") ? asset.Material.color : Color.white;
            E.Put(Text.StepMake, new StoredObject[] { Standing.Make(Mod.Settings, asset, Middle + new Vector3(x, 0f, z), Quaternion.identity, 1f, asset.Bent ? Color.gray : own) }, null);
            return E.Main;
        }

        // Finding them by where they are

        private Vector3 PlaceOf(int corner) { return Shaper.InCity(Solid.Corners[corner]); }

        private int CornerAt(Vector3 place)
        {
            int best = 0;
            for (int i = 1; i < Solid.Corners.Length; i++) if (Vector3.Distance(PlaceOf(i), place) < Vector3.Distance(PlaceOf(best), place)) best = i;
            return best;
        }

        private Vector3 MiddleOf(What what, int number)
        {
            Vector3 sum = Vector3.zero;
            int[] all = Solid.Of(what, number);
            foreach (int c in all) sum += PlaceOf(c);
            return sum / all.Length;
        }

        private int EdgeAt(Vector3 place)
        {
            int best = 0;
            for (int i = 1; i < Solid.Edges.Length; i++) if (Vector3.Distance(MiddleOf(What.Edge, i), place) < Vector3.Distance(MiddleOf(What.Edge, best), place)) best = i;
            return best;
        }

        private int SideTo(Vector3 way)
        {
            int best = 0;
            for (int i = 1; i < Solid.Sides.Length; i++) if (Vector3.Dot(Shaper.Facing * Solid.Sides[i].Facing, way) > Vector3.Dot(Shaper.Facing * Solid.Sides[best].Facing, way)) best = i;
            return best;
        }

        private static Vector3 At(float x, float y, float z) { return Middle + new Vector3(x, y, z); }

        /// <summary>How many pixels a place in the city is from the mouse.</summary>
        private float FromMouse(Vector3 place) { return Vector2.Distance(Overlay.At(place), Overlay.Mouse(Input.mousePosition)); }

        private string Pointed { get { return Handles.PointedHold + " " + Handles.PointedNumber; } }

        private int Different(float[] a, float[] b)
        {
            int n = 0;
            for (int i = 0; i < a.Length; i += 3) if (a[i] != b[i] || a[i + 1] != b[i + 1] || a[i + 2] != b[i + 2]) n++;
            return n;
        }

        /// <summary>Drags from one place to another and holds the button.</summary>
        private IEnumerator PullAt(Vector3 from, Vector3 to)
        {
            yield return PointAt(from);
            yield return Press(true);
            Vector3 a = Land.Camera.WorldToScreenPoint(from), b = Land.Camera.WorldToScreenPoint(to);
            for (int i = 1; i <= 8; i++) { Input.mousePosition = Vector3.Lerp(a, b, i / 8f); yield return Frames(1); }
            yield return Frames(2);
        }

        private IEnumerator PullTo(Vector3 from, Vector3 to) { yield return PullAt(from, to); yield return Press(false); yield return Frames(2); }

        private IEnumerator Undo() { yield return Key(KeyCode.Z, EventModifiers.Control); yield return Frames(2); }

        private IEnumerator Corners()
        {
            if (S.Panel.Page != Page.Size) S.Panel.Show(Page.Size);
            yield return Frames(3);
            if (!Shaper.IsOn || Shaper.IsCage) yield return Click(Labeled(Text.Grasps[1]));
            yield return Frames(2);
        }

        // What there is to pull

        private IEnumerator Page1()
        {
            S.Panel.Show(Page.Size);
            yield return PointAway();
            Check(Labeled(Text.Grasps[1]) != null && Labeled(Text.Grasps[2]) != null && !Shaper.IsOn && Says(Text.WidthName), "a box is whole at first, and can be taken by its corners or with a cage");
            yield return Look("1 whole");
            yield return Click(Labeled(Text.Grasps[1]));
            yield return PointAway();
            Check(Shaper.IsOn && Solid.Corners.Length == 8 && Solid.Edges.Length == 12 && Solid.Sides.Length == 6, "it has 8 corners, 12 edges and 6 sides");
            Check(Shaper.Count == 0 && Says(Text.NoneChosen) && !Says(Text.WidthName) && Handles.Boxes.Count == 0 && Says(Text.CornersHelp), "nothing of it is chosen, and the panel tells what to do");
            yield return Look("2 corners");
            Fits("with corners");

            yield return PointAt(At(-1f, 2f, -1f));
            Check(Handles.PointedHold == What.Corner && Handles.PointedNumber == CornerAt(At(-1f, 2f, -1f)) && Says(Text.PullHolds[0]) && Says(Text.AltCorner), "the mouse is at a corner: " + Pointed);
            yield return Look("3 at a corner");
            yield return PointAt(At(0f, 2f, -1f));
            Check(Handles.PointedHold == What.Edge && Handles.PointedNumber == EdgeAt(At(0f, 2f, -1f)) && Says(Text.PullHolds[1]), "now it is at an edge: " + Pointed);
            yield return Look("4 at an edge");
            yield return PointAt(At(0f, 1f, -1f));
            Check(Handles.PointedHold == What.Side && Handles.PointedNumber == SideTo(Vector3.back) && Says(Text.PullHolds[2]) && Says(Text.AltWall), "now it is at a side: " + Pointed);
            yield return Look("5 at a side");
            int behind = CornerAt(At(1f, 0f, 1f));
            yield return PointAt(PlaceOf(behind));
            Check(Handles.PointedHold == What.Side, "a corner behind the box cannot be taken through it: " + Pointed);
            yield return PointAt(At(3f, 0f, -1f));
            Check(Handles.PointedHold == What.Nothing, "beside the box there is nothing: " + Pointed);
        }

        // Pulling

        private IEnumerator Pulled()
        {
            yield return Corners();
            float[] was = _box.Points;
            byte[] before = Now;
            Vector3 from = At(-1f, 2f, -1f);
            Vector3 way = Shaper.Facing * Solid.WayOf(What.Corner, CornerAt(from), Shaper.Own(Overlay.Eye));
            Vector3 to = from + Vector3.ProjectOnPlane(new Vector3(-0.7f, 0.6f, 0.4f), way);
            yield return PullAt(from, to);
            Check(E.IsDoing(Text.StepCorners) && Handles.Held == Handles.Itself && S.Dragged != null, "a corner is pulled: " + S.Dragged);
            yield return Look("6 a corner is pulled");
            Vector3 now = Shaper.InCity(Shaper.Middle);
            Check(AlongOne(from, now), "it goes along one direction: " + now);
            yield return Press(false);
            yield return PointAway();
            now = PlaceOf(CornerAt(now));
            Check(AlongOne(from, now) && Different(was, _box.Points) == 3, "the corner went along one direction, and its three points and nothing else: " + now + ", " + Different(was, _box.Points));
            Check(E.CanUndo == Text.StepCorners && Shaper.Count == 1 && Says(Text.OneCorner) && Solid.Corners.Length == 8, "it is one step, and the corner is chosen now");
            // The sides are not flat any more, so there are more edges between flat pieces.
            Note("The box has " + Solid.Edges.Length + " edges and " + Solid.Sides.Length + " sides now.");
            yield return Look("7 a corner has been pulled");
            byte[] pulled = Now;
            yield return Undo();
            Check(Same(before, Now) && Solid.Edges.Length == 12 && Solid.Sides.Length == 6, "undo puts it back exactly");
            yield return Key(KeyCode.Y, EventModifiers.Control);
            yield return Frames(2);
            Check(Same(pulled, Now), "and redo pulls it again");
            yield return Undo();

            Input.Keys = new KeyCode[] { KeyCode.LeftControl };
            yield return PullTo(from, to);
            Input.Keys = new KeyCode[0];
            Check(Near(PlaceOf(CornerAt(to)), to, 0.02f) && Different(was, _box.Points) == 3, "with Ctrl the corner goes where the mouse is: " + PlaceOf(CornerAt(to)) + " and not " + to);
            yield return Undo();

            // It is chosen now, and one of its arrows lies over it.
            yield return PointAt(from);
            Check(Shaper.Count == 1 && Handles.Hovered != Handles.None && Handles.PointedHold == What.Nothing && Says(Text.PullArrow), "the mouse takes the arrow over a chosen corner: " + Handles.Hovered + ", " + Pointed);
            Input.Keys = new KeyCode[] { KeyCode.LeftControl };
            yield return Frames(2);
            Check(Handles.Hovered == Handles.None && Handles.PointedHold == What.Corner && Says(Text.PullHolds[0]), "Ctrl gives it the corner, also while it rests: " + Handles.Hovered + ", " + Pointed);
            Input.Keys = new KeyCode[0];
            yield return Frames(2);
            Check(Handles.Hovered != Handles.None && Handles.PointedHold == What.Nothing, "and without Ctrl it has the arrow again: " + Handles.Hovered + ", " + Pointed);
            yield return PullAt(from, to);
            now = Shaper.InCity(Shaper.Middle);
            Check(Handles.Held < Handles.Dot && AlongOne(from, now), "the arrow pulls the corner along one direction: " + now);
            Input.Keys = new KeyCode[] { KeyCode.LeftControl };
            yield return Frames(2);
            Check(Handles.Held == Handles.Itself && Near(Shaper.InCity(Shaper.Middle), to, 0.02f), "Ctrl lets it go freely in the middle of that: " + Shaper.InCity(Shaper.Middle) + " and not " + to);
            yield return Press(false);
            Input.Keys = new KeyCode[0];
            yield return Frames(2);
            Check(Near(PlaceOf(CornerAt(to)), to, 0.02f) && Different(was, _box.Points) == 3, "and there it stays: " + PlaceOf(CornerAt(to)));
            yield return Undo();
            Check(Same(before, Now), "one step puts it back");
            Input.Keys = new KeyCode[] { KeyCode.LeftControl };
            yield return ClickAt(from);
            Input.Keys = new KeyCode[0];
            Check(Shaper.Count == 0 && Same(before, Now), "a click with Ctrl lets go of a chosen corner below an arrow: " + Shaper.Count);

            from = At(0f, 2f, -1f);
            way = Shaper.Facing * Solid.WayOf(What.Edge, EdgeAt(from), Shaper.Own(Overlay.Eye));
            to = from + Vector3.ProjectOnPlane(new Vector3(0f, 0.8f, 0.8f), way);
            yield return PullTo(from, to);
            now = MiddleOf(What.Edge, EdgeAt(Shaper.InCity(Shaper.Middle)));
            Check(Different(was, _box.Points) == 6 && Shaper.What == What.Edge && Says(Text.OneEdge) && AlongOne(from, now), "an edge goes along with both of its ends, along one direction: " + Different(was, _box.Points) + " points, " + now);
            yield return Look("8 an edge has been pulled");
            yield return Undo();
            Input.Keys = new KeyCode[] { KeyCode.LeftControl };
            yield return PullTo(from, to);
            Input.Keys = new KeyCode[0];
            Check(Near(MiddleOf(What.Edge, EdgeAt(to)), to, 0.02f), "with Ctrl an edge goes where the mouse is: " + MiddleOf(What.Edge, EdgeAt(to)) + " and not " + to);
            yield return Undo();

            from = At(0f, 1f, -1f);
            to = At(0f, 1f, -2f);
            yield return PullTo(from, to);
            Bounds b = S.Drawing.BoxOf(_box);
            Check(Mathf.Abs(b.size.z - 3f) < 0.03f && Mathf.Abs(b.size.x - 2f) < 0.0001f && Mathf.Abs(b.size.y - 2f) < 0.0001f && Shaper.What == What.Side && Says(Text.OneSide), "a side goes the way it faces, and the box gets longer: " + b.size);
            Check(Solid.Sides.Length == 6 && Solid.Edges.Length == 12, "it is still a box");
            yield return Look("9 a side has been pulled");
            // Pushed the other way.
            yield return PullTo(At(0.4f, 1.2f, -2f), At(0.4f, 1.2f, -1.4f));
            b = S.Drawing.BoxOf(_box);
            Check(Mathf.Abs(b.size.z - 2.4f) < 0.03f, "and it can be pushed in: " + b.size);
            yield return Undo();
            yield return Undo();
            Check(Same(before, Now), "undo takes both back");
        }

        /// <summary>Alt, Shift and Escape while something is pulled.</summary>
        private IEnumerator WithKeys()
        {
            yield return Corners();
            byte[] before = Now;
            Vector3 from = At(0f, 1f, -1f);
            yield return PointAt(from);
            Input.Keys = new KeyCode[] { KeyCode.LeftAlt };
            yield return PullTo(from, At(0.5f, 1.4f, -1f));
            Input.Keys = new KeyCode[0];
            Vector3 middle = MiddleOf(What.Side, SideTo(Vector3.back));
            Check(Near(MiddleOf(What.Side, NearestSide(At(0.5f, 1.4f, -1f))), At(0.5f, 1.4f, -1f), 0.02f), "with Alt a side slides beside itself: " + middle.ToString("0.000"));
            yield return Look("10 a side was pulled sideways");
            yield return Undo();

            Input.Keys = new KeyCode[] { KeyCode.LeftShift };
            yield return PullTo(from, At(0f, 1f, -1.83f));
            Input.Keys = new KeyCode[0];
            float deep = S.Drawing.BoxOf(_box).size.z;
            Check(Mathf.Abs(deep * 2f - Mathf.Round(deep * 2f)) < 0.001f && deep > 2.4f, "with Shift it goes in steps of half a meter: " + deep);
            yield return Undo();
            Check(Same(before, Now), "undo takes it back");

            yield return PullAt(from, At(0f, 1f, -2f));
            Check(E.IsBusy, "a side is being pulled");
            yield return Key(KeyCode.Escape);
            yield return Frames(2);
            Check(!E.IsBusy && Same(before, Now) && Solid.Sides.Length == 6, "Escape puts it back while the button is still held");
            yield return Drag(5f, 5f);
            Check(Same(before, Now), "and nothing happens until it is let go");
            yield return Press(false);
            Check(Same(before, Now) && Shaper.IsOn && E.Main == _box, "then it goes on as before");
        }

        private int NearestSide(Vector3 place)
        {
            int best = 0;
            for (int i = 1; i < Solid.Sides.Length; i++) if (Vector3.Distance(MiddleOf(What.Side, i), place) < Vector3.Distance(MiddleOf(What.Side, best), place)) best = i;
            return best;
        }

        /// <summary>Whether it has gone along one of the three directions of the thing, and not beside them.</summary>
        private bool AlongOne(Vector3 from, Vector3 now)
        {
            Vector3 own = Quaternion.Inverse(Shaper.Facing) * (now - from);
            int n = 0;
            if (Mathf.Abs(own.x) > 0.05f) n++;
            if (Mathf.Abs(own.y) > 0.05f) n++;
            if (Mathf.Abs(own.z) > 0.05f) n++;
            return n == 1 && (now - from).magnitude > 0.15f;
        }

        // Choosing first

        private IEnumerator Chosen()
        {
            yield return Corners();
            byte[] before = Now;
            Shaper.LetGo();
            yield return ClickAt(At(-1f, 2f, -1f));
            yield return PointAway();
            Check(Shaper.Count == 1 && Shaper.Has(What.Corner, CornerAt(At(-1f, 2f, -1f))) && E.CanUndo != Text.StepCorners, "a click chooses a corner, and changes nothing");
            Check(Near(Handles.Pivot, At(-1f, 2f, -1f), 0.001f) && Handles.Page == Page.Move && Labeled(Text.CornerToolsHelp[1]) == null, "the arrows are at the corner");
            yield return Look("11 a corner is chosen");
            Vector3 tip = Handles.Pivot + Vector3.up * Handles.RingSize(Overlay) * 0.9f;
            yield return PullTo(tip, tip + Vector3.up * 0.5f);
            int top = CornerAt(At(-1f, 2.5f, -1f));
            Check(Near(PlaceOf(top), At(-1f, 2.5f, -1f), 0.03f) && PlaceOf(top).x == -1f && PlaceOf(top).z == -1f, "an arrow pulls it straight up: " + PlaceOf(top));
            yield return Undo();

            yield return PointAt(At(1f, 2f, -1f));
            Input.Keys = new KeyCode[] { KeyCode.LeftControl };
            yield return ClickAt(At(1f, 2f, -1f));
            Input.Keys = new KeyCode[0];
            yield return PointAway();
            Check(Shaper.Count == 2 && Shaper.What == What.Edge, "with Ctrl another corner is chosen too, and together they are an edge: " + Shaper.Count + " " + Shaper.What);
            yield return ClickAt(At(3.5f, 0f, -2f));
            Check(Shaper.Count == 0 && E.Main == _box, "a click beside it lets go of the corners, and not of the box");

            // A frame around the upper half.
            Vector3 a = Land.Camera.WorldToScreenPoint(At(-1f, 2f, -1f)), b = Land.Camera.WorldToScreenPoint(At(1f, 2f, 1f)), c = Land.Camera.WorldToScreenPoint(At(-1f, 2f, 1f)), d = Land.Camera.WorldToScreenPoint(At(1f, 2f, -1f));
            float left = Mathf.Min(a.x, b.x, c.x, d.x) - 25f, right = Mathf.Max(a.x, b.x, c.x, d.x) + 25f, high = Mathf.Max(a.y, b.y, c.y, d.y) + 25f, low = Mathf.Min(a.y, b.y, c.y, d.y) - 8f;
            Input.mousePosition = new Vector3(left, high);
            yield return Frames(3);
            yield return Press(true);
            for (int i = 1; i <= 6; i++) { Input.mousePosition = new Vector3(Mathf.Lerp(left, right, i / 6f), Mathf.Lerp(high, low, i / 6f)); yield return Frames(1); }
            yield return Look("12 a frame around corners");
            yield return Press(false);
            yield return PointAway();
            Check(Shaper.Count == 4 && Shaper.What == What.Side && Mathf.Abs(Shaper.Box.size.y) < 0.0001f, "a frame chooses the four corners at the top: " + Shaper.Count);

            yield return Click(Labeled(Text.Tools[1]) is UILabel ? Tool(1) : Labeled(Text.Tools[1]));
            yield return PointAway();
            Check(Shaper.Tool == Page.Turn && Handles.Page == Page.Turn && Says(Text.LeanForward), "rings can turn them");
            yield return Look("13 corners can be turned");
            Handles h = Handles;
            Vector3 onRing = h.Pivot + (Vector3.back * Mathf.Cos(0.6f) + Vector3.left * Mathf.Sin(0.6f)) * h.RingSize(Overlay), after = h.Pivot + (Vector3.back * Mathf.Cos(0.1f) + Vector3.left * Mathf.Sin(0.1f)) * h.RingSize(Overlay);
            yield return PullTo(onRing, after);
            Vector3 one = PlaceOf(CornerAt(At(-1f, 2f, -1f)));
            Check(E.CanUndo == Text.StepTurnCorners && Mathf.Abs(one.y - 62f) < 0.001f && Near(new Vector3(one.x, 0f, one.z), Quaternion.AngleAxis(-0.5f * Mathf.Rad2Deg, Vector3.up) * new Vector3(-1f, 0f, -1f), 0.06f), "the top is twisted, and the bottom is not: " + one);
            yield return Look("14 the top is twisted");
            yield return Undo();

            yield return Click(Tool(2));
            yield return PointAway();
            Check(Shaper.Tool == Page.Size && Handles.Page == Page.Size && Says(Text.WidthName) && !Says(Text.HeightName) && Says(Text.DepthName), "squares can make them larger, but not in the direction where they are flat");
            yield return PullTo(Handles.All.Side(1), Handles.All.Side(1) + Vector3.left * 0.6f);
            Check(E.CanUndo == Text.StepSizeCorners && Mathf.Abs(Shaper.Box.size.x - 1.4f) < 0.03f && Mathf.Abs(S.Drawing.BoxOf(_box).size.x - 2f) < 0.0001f, "the top gets narrower on that side: " + Shaper.Box.size);
            yield return Look("15 the top is narrower");
            yield return Undo();
            Check(Same(before, Now), "undo takes all of that back");
            yield return Click(Tool(0));
            Shaper.LetGo();
        }

        /// <summary>One of the three words over the rows. The tools of the panel have the same names.</summary>
        private UIButton Tool(int number) { return Find<UIButton>(Root, delegate(UIButton b) { return b.text == Text.Tools[number]; }); }

        // Numbers and keys

        private IEnumerator Rows()
        {
            yield return Corners();
            byte[] before = Now;
            yield return ClickAt(At(0f, 2f, 0.2f));
            Check(Shaper.Count == 4 && Shaper.What == What.Side, "the top is chosen");
            Shaper.Tool = Page.Move;
            yield return Frames(2);
            yield return TypeIn(Text.Up, "0.75");
            Check(Mathf.Abs(S.Drawing.BoxOf(_box).size.y - 2.75f) < 0.0001f && E.CanUndo == Text.StepCorners, "a number moves it: " + S.Drawing.BoxOf(_box).size.y);
            Check(Mathf.Abs(Shaper.Moved.y - 0.75f) < 0.0001f && Mathf.Abs(Shaper.AboveGround - 2.75f) < 0.001f, "the rows tell how far, and how high it is: " + Shaper.Moved + ", " + Shaper.AboveGround);
            yield return Look("16 numbers");
            yield return TypeIn(Text.AboveGround, "3");
            Check(Mathf.Abs(S.Drawing.BoxOf(_box).size.y - 3f) < 0.0001f, "and the height over the ground can be given: " + S.Drawing.BoxOf(_box).size.y);
            yield return TypeIn(Text.Up, "0");
            Check(Mathf.Abs(S.Drawing.BoxOf(_box).size.y - 2f) < 0.0001f, "0 is where it was when it was chosen: " + S.Drawing.BoxOf(_box).size.y);
            Shaper.Tool = Page.Turn;
            yield return Frames(3);
            yield return TypeIn(Text.Around, "45");
            Vector3 one = PlaceOf(CornerAt(At(0f, 2f, -1.4f)));
            Check(Near(one, At(0f, 2f, -Mathf.Sqrt(2f)), 0.001f) && Mathf.Abs(Shaper.Turned.y - 45f) < 0.001f, "it is turned by a number: " + one);
            yield return TypeIn(Text.Around, "0");
            Check(Near(PlaceOf(CornerAt(At(-1f, 2f, -1f))), At(-1f, 2f, -1f), 0.0001f), "and back again: " + PlaceOf(CornerAt(At(-1f, 2f, -1f))));
            Shaper.Tool = Page.Size;
            yield return Frames(3);
            yield return TypeIn(Text.WidthName, "1");
            Check(Mathf.Abs(Shaper.Box.size.x - 1f) < 0.0001f && Mathf.Abs(Shaper.Box.center.x) < 0.0001f, "and made narrower around its middle: " + Shaper.Box);
            while (!Same(before, Now) && E.CanUndo != null) yield return Undo();
            Check(Same(before, Now) && Shaper.IsOn, "undo takes all of it back");

            yield return ClickAt(At(0f, 2f, 0.2f));
            Shaper.Tool = Page.Move;
            yield return Frames(2);
            yield return Key(KeyCode.PageUp);
            yield return Key(KeyCode.PageUp);
            Check(Mathf.Abs(S.Drawing.BoxOf(_box).size.y - 2.2f) < 0.0001f, "a key moves it a little each time: " + S.Drawing.BoxOf(_box).size.y);
            yield return Wait(0.9f);
            yield return Undo();
            Check(Same(before, Now), "and two presses are one step");
            yield return ClickAt(At(0f, 2f, 0.2f));
            yield return Key(KeyCode.Delete);
            yield return Frames(3);
            Check(City.Record.Objects.Contains(_box) && E.CanUndo == Text.StepHole && Solid.Sides.Length == 5, "Delete takes the side away, and not the box: " + E.CanUndo + ", " + Solid.Sides.Length);
            yield return Look("17 without its top");
            yield return Undo();
            Check(Same(before, Now), "undo puts the side back");
            yield return Key(KeyCode.A, EventModifiers.Control);
            yield return Frames(2);
            Check(Shaper.IsAll && Says(Text.AllCorners), "Ctrl + A chooses all corners");
            yield return Click(Labeled(Text.NoCorners));
            Check(Shaper.Count == 0, "and a word lets go of them");
        }

        private IEnumerator Escaping()
        {
            yield return Corners();
            yield return ClickAt(At(0f, 1f, -1f));
            Check(Shaper.Count == 4, "a side is chosen");
            yield return Key(KeyCode.Escape);
            yield return Frames(3);
            Check(Shaper.IsOn && Shaper.Count == 0 && E.Main == _box, "Escape lets go of the side first");
            yield return Key(KeyCode.Escape);
            yield return Frames(3);
            Check(!Shaper.IsOn && E.Main == _box && Says(Text.WidthName), "then the box is whole again");
            yield return Key(KeyCode.Escape);
            yield return Frames(3);
            Check(E.Main == null && S.IsOpen, "then nothing is chosen");
            E.Choose(_box);
            yield return Corners();
            S.Panel.Show(Page.Move);
            yield return Frames(3);
            Check(!Shaper.IsOn && Shaper.Grasp == Grasp.Whole && Handles.Boxes.Count == 1, "another page takes it whole");
            S.Panel.Show(Page.Size);
            yield return Frames(3);
            Check(!Shaper.IsOn, "and it still is when the page comes back");
            yield return Corners();
            StoredObject other = Box(5f, 3f, 1.5f);
            S.Panel.Show(Page.Size);
            E.Choose(_box);
            yield return Corners();
            yield return ClickAt(Editor.At(other) + new Vector3(-0.3f, 1.5f, 0f));
            yield return Frames(3);
            Check(E.Main == other && Shaper.IsOn && Shaper.Count == 0, "a click on another thing takes that by its corners");
            E.Undo();
            E.Undo();
            yield return Frames(2);
            while (City.Record.Objects.Count > 1) { E.Undo(); yield return Frames(2); }
            E.Choose(_box);
            yield return Frames(2);
        }

        // Sticking to other corners

        private IEnumerator Sticks()
        {
            StoredObject other = Box(3.4f, 0.6f, 1.2f);
            E.Do(Text.StepTurn, delegate(StoredObject o) { Quaternion q = Quaternion.Euler(0f, 30f, 0f); o.Rotation = new float[] { q.x, q.y, q.z, q.w }; });
            E.End();
            E.Choose(_box);
            yield return Corners();
            byte[] before = Now;
            Handles.Box b = S.BoxOf(other);
            // The corner of the other box that is closest to the player, at its top.
            Vector3 to = b.Corner(2);
            for (int i = 2; i < 8; i++) if ((i & 2) != 0 && Vector3.Distance(b.Corner(i), Land.Camera.transform.position) < Vector3.Distance(to, Land.Camera.transform.position)) to = b.Corner(i);
            Vector3 beside = to + Land.Camera.transform.right * 0.03f;
            yield return PullAt(At(1f, 2f, -1f), beside);
            Check(Handles.Stuck != null && Near(Handles.Stuck.Value, to, 0.001f), "a corner that is pulled close to the corner of another box sticks to it: " + (Handles.Stuck == null ? "-" : Handles.Stuck.Value.ToString()));
            yield return Look("18 it sticks");
            yield return Press(false);
            yield return PointAway();
            Check(Near(PlaceOf(CornerAt(to)), to, 0.0005f), "and it is exactly there: " + Vector3.Distance(PlaceOf(CornerAt(to)), to));
            yield return Undo();
            yield return PullAt(At(1f, 1f, 0f), At(2.6f, 1f, 0f));
            yield return Press(false);
            yield return Undo();
            Check(Same(before, Now), "undo takes it back");
            // The right side reaches as far as that corner.
            Look(Middle + new Vector3(6f, 5f, -7f), Middle + new Vector3(1.6f, 0.9f, 0f));
            yield return PointAway();
            to = b.Corner(2);
            for (int i = 2; i < 8; i++) if ((i & 2) != 0 && b.Corner(i).x < to.x) to = b.Corner(i);
            yield return PullAt(At(1f, 1f, 0f), to + Land.Camera.transform.right * 0.03f);
            bool stuck = Handles.Stuck != null;
            yield return Look("19 a side sticks");
            yield return Press(false);
            yield return PointAway();
            Bounds now = S.Drawing.BoxOf(_box);
            Check(stuck && Mathf.Abs(now.max.x - to.x) < 0.001f && Mathf.Abs(now.size.y - 2f) < 0.0001f && Mathf.Abs(now.size.z - 2f) < 0.0001f, "a side goes straight out until it is level with that corner: " + now.max.x + " and not " + to.x);
            yield return Undo();
            Input.Keys = new KeyCode[] { KeyCode.LeftShift };
            yield return PullAt(At(1f, 1f, 0f), to);
            Check(Handles.Stuck == null, "with Shift it goes in steps and sticks to nothing");
            yield return Press(false);
            Input.Keys = new KeyCode[0];
            yield return Undo();
            View();
            while (City.Record.Objects.Count > 1) { E.Undo(); yield return Frames(2); }
            E.Choose(_box);
            yield return Frames(2);
        }

        // Tidying up

        private IEnumerator TidiedUp()
        {
            yield return Corners();
            byte[] before = Now;
            Shaper.LetGo();
            yield return Click(Labeled(Text.TidyUp));
            yield return PointAway();
            Check(Labeled(Text.Tidies[0]) != null && Labeled(Text.TakeSide) != null && Labeled(Text.Landings[2]) != null, "the line folds out");
            yield return Look("20 tidying up");
            Fits("with the line folded out");
            yield return Click(Labeled(Text.Tidies[0]));
            yield return Frames(2);
            Check(S.Message == Text.TooFewCorners && Same(before, Now), "without two corners it tells what is missing");

            yield return ClickAt(At(0f, 2f, 0.2f));
            yield return Frames(2);
            Fits("with a side chosen and the line folded out");
            yield return Look("21 tidying up a side");
            yield return Click(Labeled(Text.Tidies[0]));
            yield return PointAway();
            Check(Solid.Corners.Length == 5 && Near(PlaceOf(CornerAt(At(0f, 2f, 0f))), At(0f, 2f, 0f), 0.0001f) && E.CanUndo == Text.StepMerge, "merging the top makes a pyramid: " + Solid.Corners.Length + " corners");
            yield return Look("22 a pyramid");
            yield return Undo();
            Check(Same(before, Now) && Solid.Corners.Length == 8, "undo makes it a box again");

            // Each side for itself.
            Shaper.LetGo();
            yield return ClickAt(At(0f, 2f, 0.2f));
            yield return Click(Labeled(Text.Loosen));
            yield return Frames(3);
            Check(Solid.Corners.Length == 12 && S.Message == Text.Loosened && Shaper.Count == 4 && Same(before, Now), "loosened, the top has four corners of its own: " + Solid.Corners.Length + ", " + Shaper.Count);
            // Beside the arrows, which stand in the middle of it.
            yield return PullTo(At(0.7f, 2f, -0.6f), At(0.7f, 3f, -0.6f));
            Check(Mathf.Abs(S.Drawing.BoxOf(_box).size.y - 3f) < 0.05f, "it can be lifted off like a lid");
            yield return PointAway();
            yield return Look("23 a lid");
            int apart = 0;
            for (int i = 0; i < _box.Points.Length; i += 3) if (_box.Points[i + 1] > 2.5f) apart++;
            Check(apart == 4, "and only its own four points went along: " + apart);
            yield return Undo();
            Check(Same(before, Now) && Solid.Corners.Length == 8, "undo puts the lid back, and it is a part of the box again: " + Solid.Corners.Length);
            yield return Click(Labeled(Text.TidyUp));

            // Level at the height of the middle.
            Shaper.LetGo();
            yield return PullTo(At(-1f, 2f, -1f), At(-1f, 2.6f, -1f));
            yield return ClickAt(At(0.5f, 2f, 0.5f));
            Shaper.ChooseWithin(delegate(Vector3 p) { return p.y > Middle.y + 1.5f; }, false);
            S.FlattenCorners();
            yield return Frames(2);
            Check(Shaper.Count == 4 && Mathf.Abs(Shaper.Box.size.y) < 0.0001f && Solid.Sides.Length == 6, "flattened, the top is level again: " + Shaper.Box.size.y);
            while (!Same(before, Now)) yield return Undo();

            // On ground that is not level.
            Ground.Height = delegate(Vector3 p) { return Middle.y + p.x * 0.25f; };
            Shaper.ChooseWithin(delegate(Vector3 p) { return p.y < Middle.y + 0.5f; }, false);
            S.PutCorners(1);
            yield return Frames(2);
            Vector3 left = PlaceOf(CornerAt(At(-1f, -0.25f, -1f))), right = PlaceOf(CornerAt(At(1f, 0.25f, -1f)));
            Check(Mathf.Abs(left.y - Middle.y + 0.25f) < 0.0001f && Mathf.Abs(right.y - Middle.y - 0.25f) < 0.0001f && E.CanUndo == Text.StepGroundCorners, "the lower corners stand on the slope one by one: " + left.y + " and " + right.y);
            yield return Undo();
            Shaper.LetGo();
            S.PutCorners(2);
            yield return Frames(2);
            Check(Near(PlaceOf(CornerAt(At(-1f, 1.75f, -1f))), At(-1f, 1.75f, -1f), 0.0001f) && Near(PlaceOf(CornerAt(At(1f, 2.25f, 1f))), At(1f, 2.25f, 1f), 0.0001f) && Shaper.Count == 0, "and without any chosen, all of it follows the slope");
            yield return Undo();
            Shaper.ChooseWithin(delegate(Vector3 p) { return p.y > Middle.y + 1.5f; }, false);
            S.PutCorners(0);
            yield return Frames(2);
            Check(Mathf.Abs(PlaceOf(CornerAt(At(1f, 0.25f, 1f))).y - Middle.y - 0.25f) < 0.0001f, "together they go down until the first one meets the ground");
            yield return Undo();
            Ground.Height = delegate { return Middle.y; };
            Check(Same(before, Now), "undo takes all of it back");

            // Its own place.
            Shaper.Take(Grasp.Whole);
            S.Stretch(0, 6f, S.Drawing.BoxOf(_box).min);
            E.End();
            Vector3[] seen = Array.ConvertAll<Vector3, Vector3>(Shaping.Points(_box), delegate(Vector3 p) { return Editor.At(_box) + Editor.Facing(_box) * p; });
            Vector3 stood = Editor.At(_box);
            S.Center();
            yield return Frames(2);
            float most = 0f;
            Vector3[] then = Array.ConvertAll<Vector3, Vector3>(Shaping.Points(_box), delegate(Vector3 p) { return Editor.At(_box) + Editor.Facing(_box) * p; });
            for (int i = 0; i < seen.Length; i++) most = Mathf.Max(most, Vector3.Distance(seen[i], then[i]));
            Check(Near(Editor.At(_box), stood + Vector3.right * 2f, 0.001f) && most < 0.0001f, "its own place goes back to its middle, and nothing of it can be seen to move: " + (Editor.At(_box) - stood) + ", " + most);
            S.Center();
            Check(S.Message == Text.IsCentered, "a second time there is nothing to do");
            while (!Same(before, Now)) yield return Undo();
            yield return Corners();
        }

        // A cage

        private IEnumerator Caged()
        {
            StoredObject other = Box(2.8f, 0.8f, 1.2f);
            E.Do(Text.StepTurn, delegate(StoredObject o) { Quaternion q = Quaternion.Euler(0f, 25f, 0f); o.Rotation = new float[] { q.x, q.y, q.z, q.w }; });
            E.End();
            E.Choose(other, _box);
            S.Panel.Show(Page.Size);
            Look(Middle + new Vector3(-3.4f, 5.4f, -8.5f), Middle + new Vector3(1f, 0.9f, 0f));
            yield return PointAway();
            Check(Labeled(Text.Grasps[1]) == null && Labeled(Text.Grasps[2]) != null, "two things have no corners together, but they can have a cage");
            byte[] before = Now;
            yield return Click(Labeled(Text.Grasps[2]));
            yield return PointAway();
            Check(Shaper.IsCage && Solid.Corners.Length == 8 && Solid.Edges.Length == 12 && Solid.Sides.Length == 6 && Same(before, Now), "a cage has 8 corners, 12 edges and 6 sides, and nothing has been changed yet");
            yield return Look("24 a cage");
            Fits("with a cage");
            Bounds all = Shaper.Whole;
            // The upper edge to the right goes up.
            Vector3 edge = MiddleOf(What.Edge, EdgeAt(Shaper.InCity(new Vector3(all.max.x, all.max.y, all.center.z))));
            Vector3 way = Shaper.Facing * Solid.WayOf(What.Edge, EdgeAt(edge), Shaper.Own(Overlay.Eye)), up = Mathf.Abs(way.y) > 0.9f ? Vector3.right * 0.8f : Vector3.up * 1.2f;
            yield return PullTo(edge, edge + up);
            yield return PointAway();
            Check(!Same(before, Now) && E.CanUndo == Text.StepCorners && Shaper.IsCage && Shaper.Count == 2, "an edge of the cage is pulled: " + up);
            yield return Look("25 the cage has been pulled");
            Vector3 pulled = MiddleOf(What.Edge, EdgeAt(edge + up));
            Check(Near(pulled, edge + up, 0.05f), "the cage stays the way it was pulled: " + pulled + " and not " + (edge + up));
            Check(_box.Points != null && other.Points != null, "both boxes have another shape now");
            byte[] after = Now;
            yield return Undo();
            Check(Same(before, Now) && Shaper.IsCage && Near(MiddleOf(What.Edge, EdgeAt(edge)), edge, 0.0001f), "undo puts everything back, and the cage too");
            yield return Key(KeyCode.Y, EventModifiers.Control);
            yield return Frames(3);
            Check(Same(after, Now) && Shaper.IsCage && Near(MiddleOf(What.Edge, EdgeAt(edge + up)), pulled, 0.0001f), "redo pulls both again");
            // Once more from where it is.
            yield return PullTo(MiddleOf(What.Edge, EdgeAt(edge + up)), edge + up * 1.5f);
            Check(Near(MiddleOf(What.Edge, EdgeAt(edge + up * 1.5f)), edge + up * 1.5f, 0.05f), "it can be pulled once more from there");
            // One of the arrows lies along the edge that is chosen.
            byte[] twice = Now;
            Vector3 middle = Handles.Pivot, at = middle + Handles.Axes * Vector3.forward * Handles.RingSize(Overlay) * 0.5f;
            Vector3 back = Vector3.ProjectOnPlane(up * -0.4f, Shaper.Facing * Solid.WayOf(What.Edge, EdgeAt(middle), Shaper.Own(Overlay.Eye)));
            yield return PullAt(at, at + back);
            Check(Handles.Held == 2 && Shaper.Count == 2, "the mouse takes the arrow over a chosen edge of the cage: " + Handles.Held);
            Input.Keys = new KeyCode[] { KeyCode.LeftControl };
            yield return Frames(2);
            Check(Handles.Held == Handles.Itself && back.magnitude > 0.1f && Near(Shaper.InCity(Shaper.Middle), middle + back, 0.05f), "Ctrl lets it go freely in the middle of that: " + Shaper.InCity(Shaper.Middle) + " and not " + (middle + back));
            yield return Press(false);
            Input.Keys = new KeyCode[0];
            yield return Undo();
            Check(Same(twice, Now) && Shaper.IsCage && Shaper.Count == 2, "one step puts the cage back");
            yield return PointAway();
            yield return Click(Labeled(Text.NewCage));
            yield return PointAway();
            Bounds fresh = Shaper.Whole;
            Check(Shaper.IsCage && Solid.Sides.Length == 6 && fresh.size.magnitude > all.size.magnitude * 1.01f, "a new cage fits around what is there now: " + fresh.size + " after " + all.size);
            yield return Look("26 a new cage");
            yield return TypeIn(Text.CageRoom, "20");
            Check(Near(Shaper.Whole.size, fresh.size * 1.2f, 0.001f), "it can have some room inside: " + Shaper.Whole.size);
            yield return TypeIn(Text.CageRoom, "0");
            while (!Same(before, Now)) yield return Undo();
            // The whole cage by its dot.
            yield return Key(KeyCode.A, EventModifiers.Control);
            yield return Frames(3);
            Check(Shaper.IsAll && Handles.Page == Page.Move, "all corners of the cage are chosen");
            Vector3 dot = Handles.Pivot, from = Editor.At(_box), beside = Editor.At(other);
            yield return PullTo(dot, dot + new Vector3(0.9f, 0f, 0f));
            Vector3 went = Editor.At(_box) - from;
            Check(went.magnitude > 0.5f && Near(Editor.At(other) - beside, went, 0.0001f) && went.y == 0f && Shaper.IsCage && Shaper.IsAll, "the dot moves everything along the ground: " + went);
            Check(Near(Shaper.InCity(Shaper.Middle) - dot, went, 0.001f), "and the cage goes along: " + (Shaper.InCity(Shaper.Middle) - dot));
            yield return Undo();
            Check(Same(before, Now), "undo takes it back");
            yield return Key(KeyCode.Escape);
            yield return Key(KeyCode.Escape);
            yield return Frames(3);
            Check(!Shaper.IsOn && E.Chosen.Count == 2, "Escape takes the cage away, and both are still chosen");
            while (City.Record.Objects.Count > 1) { E.Undo(); yield return Frames(2); }
            E.Choose(_box);
            View();
            yield return Frames(2);
        }

        // Things that lie flat

        private IEnumerator OnTheGround()
        {
            StoredObject paint = Put(Paint, 14f, 0f);
            S.Panel.Show(Page.Size);
            Look(Middle + new Vector3(14f, 17f, -16f), Middle + new Vector3(14f, 0f, 0f));
            yield return PointAway();
            Check(Labeled(Text.Grasps[1]) != null && Labeled(Text.Grasps[2]) == null, "a decal has corners, and no cage");
            byte[] before = Now;
            yield return Corners();
            Check(Shaper.IsFlat && Solid.Corners.Length == 4 && Solid.Edges.Length == 4, "it has the four corners that can be seen: " + Solid.Corners.Length + ", " + Solid.Edges.Length + " edges, " + Solid.Sides.Length + " sides");
            Bounds b = S.Drawing.BoxOf(paint);
            Vector3 corner = Editor.At(paint) + new Vector3(b.min.x, 0f, b.min.z), to = corner + new Vector3(b.size.x * 0.35f, 0f, b.size.z * 0.3f);
            yield return PointAt(corner);
            Check(Handles.PointedHold == What.Corner && Says(Text.PullFlat), "one of them is at the mouse: " + Pointed);
            yield return Look("27 a decal");
            yield return PullTo(corner, to);
            yield return PointAway();
            Vector3 now = PlaceOf(CornerAt(Shaper.InCity(Shaper.Middle)));
            Check(AlongOne(corner, now) && Mathf.Abs(now.y - corner.y) < 0.02f && E.CanUndo == Text.StepCorners, "it is pulled in along one direction on the ground: " + now);
            yield return Undo();
            Input.Keys = new KeyCode[] { KeyCode.LeftControl };
            yield return PullTo(corner, to);
            Input.Keys = new KeyCode[0];
            yield return PointAway();
            now = PlaceOf(CornerAt(to));
            Check(Near(now, to, 0.05f) && E.CanUndo == Text.StepCorners, "with Ctrl it goes where the mouse is: " + now + " and not " + to);
            yield return Look("28 a decal with a corner pulled in");
            float far = 1000f;
            Ray through = new Ray(corner + new Vector3(b.size.x * 0.1f, 20f, b.size.z * 0.1f), Vector3.down);
            Check(S.Drawing.Under(through, ref far, null) == null, "where the corner was there is nothing to point at any more");
            // Outside its picture there is nothing to show.
            yield return Undo();
            yield return PullTo(corner, corner + new Vector3(-3f, 0f, -3f));
            Check(Same(before, Now) || Near(PlaceOf(CornerAt(corner)), corner, 0.01f), "it cannot be pulled out of its picture: " + PlaceOf(CornerAt(corner)));
            while (!Same(before, Now)) yield return Undo();
            yield return ClickAt(Editor.At(paint) + Vector3.right * 1.5f);
            yield return PointAway();
            Check(Shaper.IsAll && Handles.Hovered == Handles.None, "a click on it chooses all of it");
            yield return Look("29 all of a decal");
            while (City.Record.Objects.Count > 1) { E.Undo(); yield return Frames(2); }
        }

        /// <summary>A surface that the game's road shader bends. What the player sees is not where its points are stored.</summary>
        private IEnumerator Surface()
        {
            StoredObject grass = Put(Grass, 14f, 0f);
            S.Panel.Show(Page.Size);
            Look(Middle + new Vector3(14f, 20f, -19f), Middle + new Vector3(14f, 0f, 0f));
            yield return Corners();
            byte[] before = Now;
            Bounds b = S.Drawing.BoxOf(grass);
            Note("A surface of " + b.size + " has " + Solid.Corners.Length + " corners, " + Solid.Edges.Length + " edges and " + Solid.Sides.Length + " sides.");
            Check(Solid.Corners.Length >= 4 && Solid.IsFront(Solid.SideOf[0] == Solid.None ? 0 : Solid.SideOf[0], Shaper.Own(Overlay.Eye)), "its front is seen from above");
            Vector3 corner = PlaceOf(CornerAt(Editor.At(grass) + new Vector3(b.min.x, b.max.y, b.min.z)));
            yield return PointAt(corner);
            Check(Handles.PointedHold == What.Corner, "the mouse is at one of its corners: " + Pointed);
            yield return Look("30 a surface");
            Vector3 to = corner + new Vector3(3f, 0f, 2f);
            yield return PullTo(corner, to);
            yield return PointAway();
            Vector3 now = PlaceOf(CornerAt(Shaper.InCity(Shaper.Middle)));
            Check(AlongOne(corner, now), "it goes along one direction, though it is stored in another place: " + now);
            yield return Undo();
            Input.Keys = new KeyCode[] { KeyCode.LeftControl };
            yield return PullTo(corner, to);
            Input.Keys = new KeyCode[0];
            yield return PointAway();
            Check(Near(PlaceOf(CornerAt(to)), to, 0.08f), "with Ctrl it goes where the mouse goes: " + PlaceOf(CornerAt(to)) + " and not " + to);
            yield return Look("31 a surface with a corner pulled in");
            yield return Undo();
            Check(Same(before, Now), "undo puts it back exactly");
            while (City.Record.Objects.Count > 1) { E.Undo(); yield return Frames(2); }
        }

        /// <summary>An asset that somebody else has made.</summary>
        private IEnumerator Pot()
        {
            StoredObject pot = Put(PotName, 14f, 0f);
            S.Panel.Show(Page.Size);
            Look(Middle + new Vector3(12f, 3f, -4.5f), Middle + new Vector3(14f, 0.6f, 0f));
            yield return Corners();
            byte[] before = Now;
            Note("The planter has " + Solid.Corners.Length + " corners, " + Solid.Edges.Length + " edges and " + Solid.Sides.Length + " sides, and the light of its edges is " + S.Drawing.AssetOf(pot).Edges + ".");
            yield return PointAway();
            yield return Look("32 a planter");
            int top = SideTo(Vector3.left);
            yield return PointAt(Shaper.InCity(Solid.Sides[top].Middle));
            Check(Handles.PointedHold != What.Nothing, "something of it is at the mouse: " + Pointed);
            yield return Look("33 at a side of a planter");
            Shaper.ChooseWithin(delegate(Vector3 p) { return p.y > S.BoxOf(pot).Middle.y; }, false);
            int upper = Shaper.Count;
            Shaper.MoveOn(new Vector3(-0.6f, 0.5f, 0f));
            Shaper.Settle();
            yield return PointAway();
            Check(upper > 0 && upper < Solid.Corners.Length && S.EdgesNow == 0, "its upper half is pulled away, and its light is still the one it was made with: " + upper + ", " + pot.Smoothing);
            yield return Look("34 a planter that leans");
            S.OwnShape();
            yield return Frames(3);
            Check(pot.Form == StoredObject.AssetForm && Shaper.IsOn && pot.Smoothing == Shaping.AsAsset, "one click gives it its own shape again");
            while (!Same(before, Now)) yield return Undo();
            while (City.Record.Objects.Count > 1) { E.Undo(); yield return Frames(2); }
            View();
            yield return Frames(2);
        }

        // The city, the settings, and the time it takes

        private IEnumerator Saved()
        {
            E.Choose(_box);
            yield return Corners();
            byte[] before = Now;
            yield return PullTo(At(-1f, 2f, -1f), At(-1.5f, 2.5f, -1f));
            byte[] after = Now;
            yield return Save();
            List<StoredObject> read = Record.ReadObjects(_stored[CityRecord.ObjectsName], new List<string>());
            Check(read.Count == 1 && Same(Record.WriteObjects(read), after) && Same(_stored[CityRecord.ObjectsName], after), "the shape is saved with the city, and read again as it was");
            yield return Undo();
            Check(Same(before, Now), "undo works after that too");
        }

        private IEnumerator TurnedOff()
        {
            E.Choose(_box);
            yield return Corners();
            Mod.Change(delegate(CS1ProceduralObjects.Settings s) { s.Turn(Function.Shape, false); });
            yield return Frames(5);
            Check(!Shaper.IsOn && Labeled(Text.Grasps[1]) == null && Labeled(Text.Grasps[2]) == null && Says(Text.WidthName), "it can be turned off in the settings, and then a box is only whole");
            Mod.Change(delegate(CS1ProceduralObjects.Settings s) { s.Turn(Function.Shape, true); });
            yield return Frames(5);
            Check(Labeled(Text.Grasps[1]) != null, "and on again");
        }

        /// <summary>How long it takes to draw everything over the city, in milliseconds.</summary>
        private float Drawn()
        {
            Action draw = (Action)Delegate.CreateDelegate(typeof(Action), Overlay, typeof(Overlay).GetMethod("OnPostRender", Hidden));
            System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew();
            draw();
            return (float)w.Elapsed.TotalMilliseconds;
        }

        /// <summary>How many corners of a shape with very many got a mark in the last picture.</summary>
        private int Marks
        {
            get
            {
                ushort[] marked = (ushort[])typeof(Handles).GetField("_marked", Hidden).GetValue(Handles);
                ushort picture = (ushort)typeof(Handles).GetField("_picture", Hidden).GetValue(Handles);
                return Array.FindAll(marked, delegate(ushort m) { return m == picture; }).Length;
            }
        }

        private IEnumerator Quick(string largest)
        {
            StoredObject large = Put(largest, 40f, 0f);
            Bounds b = S.Drawing.BoxOf(large);
            float away = b.size.magnitude;
            Look(Editor.At(large) + new Vector3(-0.5f, 0.6f, -0.9f) * away, Editor.At(large) + b.center);
            S.Panel.Show(Page.Size);
            yield return Frames(5);
            Shaper.Take(Grasp.Whole);
            System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew();
            Shaper.Take(Grasp.Corners);
            float took = (float)w.Elapsed.TotalMilliseconds;
            yield return Frames(5);
            Note("The largest thing has " + S.Drawing.AssetOf(large).Mesh.vertexCount + " points, " + Solid.Triangles.Length / 3 + " triangles, " + Solid.Corners.Length + " corners, " + Solid.Edges.Length + " edges and " + Solid.Sides.Length + " sides. Finding them took " + took.ToString("0.0") + " ms.");
            Check(took < 400f, "the corners of the largest thing are found at once: " + took.ToString("0") + " ms");
            // At the corner that is closest to the middle of the screen
            Vector2 middle = 0.5f * new Vector2(Land.Camera.pixelWidth, Land.Camera.pixelHeight);
            Vector3 eye = Shaper.Own(Land.Camera.transform.position), corner = Vector3.zero;
            for (int i = 0; i < Solid.Corners.Length; i++)
            {
                Vector3 at = Land.Camera.WorldToScreenPoint(Shaper.InCity(Solid.Corners[i]));
                if (Solid.IsCornerFront(i, eye) && (corner == Vector3.zero || Vector2.Distance(at, middle) < Vector2.Distance(corner, middle))) corner = at;
            }
            Input.mousePosition = corner;
            yield return Look("35 the largest thing");
            Check(Marks > 0, "the corners near the mouse have marks: " + Marks);
            yield return PointAway();
            yield return Frames(2);
            Check(Marks == 0, "and there are none when the mouse is somewhere else: " + Marks);
            Shaper.ChooseWithin(delegate(Vector3 p) { return p.y > S.BoxOf(large).Middle.y; }, false);
            Shaper.Move(Vector3.up * 0.1f);
            w = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 1; i <= 10; i++) { Shaper.Move(Vector3.up * (0.1f + 0.01f * i)); Mod.Studio.Tick(); }
            took = (float)w.Elapsed.TotalMilliseconds / 10f;
            Note("Pulling half of it takes " + took.ToString("0.0") + " ms for each step.");
            E.Cancel();
            yield return Frames(3);
            float all = 0f, shown = 0f, whole = 0f;
            Shaper.ChooseAll();
            yield return Frames(3);
            for (int i = 0; i < 20; i++) { yield return null; all += Drawn(); }
            yield return Look("36 all of the largest thing");
            Shaper.LetGo();
            yield return Frames(3);
            for (int i = 0; i < 20; i++) { yield return null; shown += Drawn(); }
            Shaper.Take(Grasp.Whole);
            yield return Frames(3);
            for (int i = 0; i < 20; i++) { yield return null; whole += Drawn(); }
            all /= 20f; shown /= 20f; whole /= 20f;
            Check(shown < 6f && all < 9f, "drawing its corners takes " + shown.ToString("0.0") + " ms, " + all.ToString("0.0") + " ms when all are chosen, and " + whole.ToString("0.0") + " ms for the whole thing");
            E.Undo();
            yield return Frames(2);

            E.Choose(_box);
            View();
            yield return Corners();
            yield return ClickAt(At(0f, 1f, -1f));
            yield return PointAt(At(-1f, 2f, -1f));
            yield return Quiet();
            Action frame = (Action)Delegate.CreateDelegate(typeof(Action), Mod, typeof(Controller).GetMethod("LateUpdate", Hidden));
            float bytes = Costs(frame);
            Check(bytes == 0f, "a frame with corners makes no new memory while the mouse is still: " + bytes + " bytes");
            if (bytes != 0f) Note("The shaper " + Costs(Shaper.Look) + ", the panel " + Costs(S.Panel.Tick) + ", the studio " + Costs(S.Tick) + ".");
        }
    }
}
