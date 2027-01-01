using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using ColossalFramework.UI;
using CS1ProceduralObjects;
using ICities;
using UnityEngine;
using Input = CS1ProceduralObjects.Input;

namespace Bench
{
    /// <summary>
    /// All the ways to drag something, and what is done with many things at once, in a small new city. What is only shown must not be saved, and
    /// what is taken back has to be as before, down to the last bit.
    /// </summary>
    public class ManyTest : HandTest
    {
        private static readonly Vector3 Middle = new Vector3(0f, 60f, 0f);
        private static readonly KeyCode[] None = new KeyCode[0], Ctrl = { KeyCode.LeftControl }, Shift = { KeyCode.LeftShift }, Alt = { KeyCode.LeftAlt };
        private static readonly Func<Vector3, float> Flat = delegate { return Middle.y; };
        private readonly Dictionary<string, byte[]> _stored = new Dictionary<string, byte[]>();
        private GameCity _city;

        private List<StoredObject> Objects { get { return City.Record.Objects; } }
        private byte[] Now { get { return Record.WriteObjects(Objects); } }

        protected override IEnumerator Play()
        {
            Longest = 280f;
            Ground.Height = Flat;
            _city = GameCity.Under(Screen);
            MakeGround(Middle);
            Dictionary<string, Packages.Thing> things = new Dictionary<string, Packages.Thing>();
            foreach (string city in new string[] { "Coop-Bird", "Haneda29" }) foreach (Packages.Thing t in new Packages(Land, Setup[3] + "/bin/bench/" + city + ".assets.bin").Things) things[t.Name] = t;
            Packages.Thing pot = things["1179245434.Planter (large)_Data"], house = things["1616850071.Roundabout building 004_Data"];
            PropInfo planter = _city.Prop(pot.Name, pot.Mesh, pot.Material, false, 1f, 1f);
            BuildingInfo tower = _city.House(house.Name, house.Mesh, house.Material, 4, 4);
            yield return Open(_stored, LoadMode.NewGame, "Small town");
            View();
            yield return PointAway();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);

            yield return Dragged();
            yield return Landed(planter, tower);
            yield return OnceMore();
            yield return Rows();
            yield return InOrder(planter);
            yield return Groups();
            yield return Replaced();
            yield return Pressed();
            yield return Long();

            int steps = 0;
            while (E.CanUndo != null) { E.Undo(); steps++; }
            yield return Frames(3);
            Check(Objects.Count == 0, "all " + steps + " steps can be taken back: " + Objects.Count);
            byte[] empty = Now;
            int again = 0;
            while (E.CanRedo != null) { E.Redo(); again++; }
            while (E.CanUndo != null) E.Undo();
            yield return Frames(3);
            // What had been taken back before is done again too.
            Check(again >= steps && Same(empty, Now), "and done again, and taken back once more: " + again + " and " + steps);
            yield return Leave();
        }

        private void View() { Look(Middle + new Vector3(0f, 16f, -26f), Middle); }

        /// <summary>A new box that stands on the ground.</summary>
        private StoredObject Box(float x, float z, float degrees, float wide, float high, float deep)
        {
            S.Make(Kind.Box);
            E.Do(Text.StepSize, delegate(StoredObject o)
            {
                Vector3 now = S.Drawing.BoxOf(o).size;
                Sizing.Stretch(o, S.Drawing.AssetOf(o), new Vector3(wide / now.x, high / now.y, deep / now.z), Vector3.zero);
                Quaternion q = Quaternion.Euler(0f, degrees, 0f);
                o.Position = new float[] { Middle.x + x, Middle.y, Middle.z + z };
                o.Rotation = new float[] { q.x, q.y, q.z, q.w };
            });
            E.End();
            S.PutOnGround();
            S.Panel.Show(Page.Move);
            return E.Main;
        }

        private static float Off(Vector3 a, Vector3 b) { return Vector3.Distance(a, b); }

        // Dragging

        private IEnumerator Dragged()
        {
            StoredObject one = Box(-3f, 0f, 0f, 1.5f, 1f, 1.5f);
            yield return Frames(3);
            Vector3 was = Editor.At(one), middle = S.Middle;
            byte[] before = Now;
            string last = E.CanUndo;
            yield return PointAt(middle + new Vector3(5f, 0f, 0f));
            Check(Labeled(Text.CtrlOther) != null, "beside it Ctrl chooses more");
            yield return PointAt(Tip(0));
            Check(Labeled(Text.CtrlChosen) != null && Labeled(Text.AltHandle) != null, "at an arrow Ctrl leaves a copy, and Alt is slow");
            yield return PointAt(middle);
            yield return Look("1 pointing at it");
            Check(Labeled(Text.CtrlChosen) != null && Labeled(Text.AltThing) != null, "the panel tells what the keys do with it");

            Input.Keys = Ctrl;
            yield return Pull(middle, middle + new Vector3(3f, 0f, 0f), false);
            Input.Keys = None;
            yield return Frames(3);
            Check(Objects.Count == 2 && E.Chosen.Count == 1 && E.Main != one && Editor.At(one) == was && Off(Editor.At(E.Main), was + new Vector3(3f, 0f, 0f)) < 0.1f, "Ctrl leaves the first one and drags a copy away: " + Objects.Count);
            Check(E.CanUndo == Text.StepCopy, "that is one step: " + E.CanUndo);
            E.Undo();
            yield return Frames(3);
            Check(Same(before, Now) && E.IsChosen(one) && E.CanUndo == last, "that takes the copy away again");
            E.Redo();
            yield return Frames(3);
            Check(Objects.Count == 2 && !E.IsChosen(one), "and it can come back");
            E.Undo();
            yield return Frames(3);

            // Let go in the same place.
            Input.Keys = Ctrl;
            yield return PointAt(middle);
            Vector3 start = Input.mousePosition;
            yield return Press(true);
            Input.mousePosition = start + new Vector3(80f, 0f);
            yield return Frames(3);
            Check(Objects.Count == 2 && Labeled(Text.RightDoes) != null, "the copy is there while it is dragged");
            yield return Look("2 dragging a copy");
            Input.mousePosition = start;
            yield return Frames(3);
            yield return Press(false);
            Input.Keys = None;
            Check(Same(before, Now) && E.IsChosen(one) && E.CanUndo == last, "a copy that is let go where it was made is gone again: " + Objects.Count);

            foreach (KeyCode[] keys in new KeyCode[][] { None, Ctrl })
            {
                string about = keys == None ? "" : ", and its copy goes";
                Input.Keys = keys;
                yield return PointAt(middle);
                yield return Press(true);
                Input.mousePosition += new Vector3(120f, 40f);
                yield return Frames(3);
                Check(!Same(before, Now), "it is dragged");
                yield return Key(KeyCode.Escape);
                Check(Same(before, Now) && S.IsOpen && E.IsChosen(one) && E.Chosen.Count == 1, "Esc puts it back" + about);
                Input.mousePosition += new Vector3(50f, 0f);
                yield return Frames(3);
                Check(Same(before, Now), "and nothing more happens until the button is let go");
                yield return Press(false);
                Input.Keys = None;
                yield return Frames(3);
                Check(Same(before, Now) && E.CanUndo == last && S.IsOpen, "there is nothing to take back");
            }

            Vector3 tip = Tip(0);
            Input.Keys = Alt;
            yield return Pull(tip, tip + Vector3.right * 4f, false);
            Input.Keys = None;
            Check(Off(Editor.At(one), was + Vector3.right * 0.4f) < 0.03f, "with Alt an arrow is ten times slower: " + (Editor.At(one) - was).x);
            E.Undo();
            yield return Frames(2);
            yield return PointAt(tip);
            yield return Press(true);
            yield return PointAt(tip + Vector3.right * 2f);
            Input.Keys = Alt;
            yield return Frames(2);
            float half = (Editor.At(one) - was).x;
            yield return PointAt(tip + Vector3.right * 3f);
            float slow = (Editor.At(one) - was).x;
            Input.Keys = None;
            yield return Frames(2);
            float same = (Editor.At(one) - was).x;
            yield return PointAt(tip + Vector3.right * 4f);
            float end = (Editor.At(one) - was).x;
            yield return Press(false);
            Check(Mathf.Abs(half - 2f) < 0.05f && Mathf.Abs(slow - half - 0.1f) < 0.02f && Mathf.Abs(same - slow) < 0.001f && Mathf.Abs(end - slow - 1f) < 0.05f, "Alt can be pressed and let go on the way, and nothing jumps: " + half + ", " + slow + ", " + same + ", " + end);
            E.Undo();
            yield return Frames(2);

            // Both buttons.
            yield return PointAt(middle);
            yield return Press(true);
            yield return PointAt(middle + new Vector3(2f, 0f, 1f));
            Vector3 there = Editor.At(one);
            Quaternion faced = Editor.Facing(one);
            Input.RightDown = true;
            yield return Frames(2);
            Input.mousePosition += new Vector3(100f * Overlay.Scale, 0f);
            yield return Frames(2);
            float turned = Quaternion.Angle(faced, Editor.Facing(one));
            yield return Look("3 turned on the way");
            Check(Off(Editor.At(one), there) < 0.001f && Mathf.Abs(turned - 40f) < 1f, "the right button turns it on the spot in the middle of a drag: " + turned);
            Input.RightDown = false;
            yield return Frames(2);
            Check(Off(Editor.At(one), there) < 0.01f, "it does not jump when that button is let go: " + Off(Editor.At(one), there));
            Input.mousePosition += new Vector3(-60f, 0f);
            yield return Frames(2);
            Check(Off(Editor.At(one), there) > 0.3f && Mathf.Abs(Quaternion.Angle(faced, Editor.Facing(one)) - turned) < 0.1f, "and can be dragged on");
            yield return Press(false);
            Check(E.CanUndo == Text.StepMove, "all of that is one step");
            E.Undo();
            yield return Frames(2);
            Check(Same(before, Now), "that brings it back");
        }

        /// <summary>Drags what is chosen until its foot is where a place in the city is seen.</summary>
        private IEnumerator PutOn(Vector3 place, string name)
        {
            yield return Frames(3);
            yield return PointAt(S.Middle);
            Vector3 from = Input.mousePosition, by = Land.Camera.WorldToScreenPoint(place) - Land.Camera.WorldToScreenPoint(S.Foot);
            by.z = 0f;
            yield return Press(true);
            for (int i = 1; i <= 10; i++) { Input.mousePosition = from + by * i / 10f; yield return Frames(1); }
            yield return Frames(2);
            if (name != null) yield return Shoot(name);
            yield return Press(false);
            yield return Frames(3);
        }

        /// <summary>The first place below this one that something can stand on.</summary>
        private Vector3 Below(Vector3 place)
        {
            Vector3 at;
            return S.Meets(new Ray(place, Vector3.down), new List<Standing>(), false, out at) ? at : Vector3.zero;
        }

        private IEnumerator Landed(PropInfo planter, BuildingInfo tower)
        {
            StoredObject one = E.Main, table = Box(5f, 3f, 20f, 4f, 2f, 3f);
            Vector3 pot = Middle + new Vector3(-7f, 0f, 3f), yard = Middle + new Vector3(10f, 0f, 40f), over = Middle + new Vector3(0f, 10f, -110f);
            ushort prop = _city.Put(planter, pot, 0f), house = _city.Put(tower, yard, 0f, 0);
            _city.Bridge(over - Vector3.right * 40f, over + Vector3.right * 40f, 16f);
            E.Choose(one);
            yield return Frames(3);
            byte[] before = Now;
            float ground = Editor.At(one).y;
            yield return Click(Labeled(Text.FollowNames[CS1ProceduralObjects.Settings.Anything]));
            Check(S.Settings.Follow == CS1ProceduralObjects.Settings.Anything, "a click in the panel lets it land on anything");

            Vector3 top = S.BoxOf(table).Middle + Vector3.up;
            yield return PutOn(top, "4 on another object");
            Check(Off(S.Foot, top) < 0.02f, "it stands on an object: " + (S.Foot - top));
            E.Undo();
            yield return PutOn(pot + Vector3.up * 0.3f, "5 on a prop");
            Check(S.Foot.y > Middle.y + 0.1f && Mathf.Abs(S.Foot.y - Below(S.Foot + Vector3.up * 0.3f).y) < 0.05f, "it stands on a prop of the game: " + S.Foot.y);
            E.Undo();
            Look(Middle + new Vector3(0f, 50f, -45f), Middle + new Vector3(0f, 0f, 15f));
            // The lot is 32 m wide, and the building many times that.
            foreach (float across in new float[] { 0f, 60f })
            {
                top = Vector3.zero;
                for (float z = -45f; z < 45f && top == Vector3.zero; z += 2f)
                {
                    Vector3 roof = Below(yard + new Vector3(across, 80f, z)), seen;
                    // The front of the building may hide it.
                    if (roof.y > Middle.y + 3f && S.Meets(new Ray(Land.Camera.transform.position, roof - Land.Camera.transform.position), new List<Standing>(), false, out seen) && Off(seen, roof) < 0.02f) top = roof;
                }
                yield return PutOn(top, "6 on a roof " + across);
                Check(top.y > Middle.y + 3f && Off(S.Foot, top) < 0.05f, "it stands on a roof: " + S.Foot + " for " + top);
                E.Undo();
            }
            Look(Middle + new Vector3(0f, 55f, -180f), Middle + new Vector3(0f, 0f, -90f));
            yield return PutOn(Middle + new Vector3(3f, 0f, -80f), null);
            foreach (float side in new float[] { 0f, 6.5f })
            {
                // The road is a little lower than the pavement.
                top = over + new Vector3(-10f, side == 0f ? -0.3f : 0f, -side);
                yield return PutOn(top, "7 on a bridge " + side);
                Check(Off(S.Foot, top) < 0.05f, "it stands on a bridge: " + S.Foot + " for " + top);
            }
            yield return PutOn(Middle + new Vector3(10f, 0f, -80f), null);
            Check(Mathf.Abs(S.Foot.y - Middle.y) < 0.001f, "and comes down to the ground again: " + S.Foot.y);
            while (E.CanUndo == Text.StepMove && !Same(before, Now)) E.Undo();
            View();
            yield return Frames(3);
            Check(Same(before, Now), "all of that can be taken back");

            // The simulation takes a moment before the prop is gone, and nothing may stand on it in the meantime.
            int objects = Objects.Count;
            _city.Runs = false;
            yield return PointAt(pot + Vector3.up * 0.4f);
            yield return Press(true);
            float highest = 0f;
            for (int i = 0; i < 20; i++)
            {
                if (i == 10) _city.Runs = true;
                Input.mousePosition += new Vector3(-5f, -4f);
                yield return Frames(1);
                if (Objects.Count > objects) highest = Mathf.Max(highest, Editor.At(E.Main).y - Middle.y);
            }
            yield return Press(false);
            Check(Objects.Count == objects + 1 && !_city.Has(prop) && highest < 0.02f, "a prop does not land on itself: " + highest);
            E.Undo();
            yield return Frames(3);
            Check(_city.Has(prop) && Same(before, Now), "and it comes back");

            // A building stays, and a copy of it can be dragged away.
            Look(yard + new Vector3(0f, 45f, -70f), yard);
            Vector3 wall = yard + Vector3.up * 3f;
            yield return PointAt(wall);
            yield return Frames(3);
            Check(Labeled(Text.CtrlHouse) != null, "the panel tells how to get a copy of a building");
            yield return Pull(wall, wall + new Vector3(20f, 0f, 0f), false);
            Check(S.Message == Text.BuildingStays && Same(before, Now), "without a key it stays, and the player is told why");
            Input.Keys = Ctrl;
            yield return Pull(wall, wall + new Vector3(30f, 0f, -10f), false);
            Input.Keys = None;
            yield return Frames(3);
            Check(_city.HasHouse(house) && Objects.Count == objects + 1 && !E.IsFixed && E.CanUndo == Text.StepCopy && Off(S.Foot, yard) > 20f, "Ctrl drags a copy away, and the building stays: " + Objects.Count);
            Check(S.Drawing.BoxOf(E.Main).min.y < -0.9f && Mathf.Abs(Editor.At(E.Main).y - Middle.y) < 0.02f, "its foundation stays in the ground: " + (Editor.At(E.Main).y - Middle.y));
            yield return PointAway();
            yield return Look("8 a copy of a building");
            E.Undo();
            yield return Frames(3);
            Check(_city.HasHouse(house) && Same(before, Now), "that is one step too");
            View();

            // What a copy is taken from does not count until the mouse has been beside it. Then the copy can be put on top of it.
            foreach (bool ours in new bool[] { true, false })
            {
                string about = ours ? "a copy" : "a copy of a prop";
                if (ours) E.Choose(one); else E.Choose();
                yield return Frames(3);
                Vector3 from = ours ? S.BoxOf(one).Middle : pot + Vector3.up * 0.4f;
                yield return PointAt(from);
                Input.Keys = Ctrl;
                yield return Press(true);
                Vector3 at = Input.mousePosition, on = Land.Camera.WorldToScreenPoint(ours ? S.BoxOf(one).Middle + Vector3.up * 0.5f : pot + Vector3.up * 0.4f) - Land.Camera.WorldToScreenPoint(ours ? S.Foot : pot);
                on.z = 0f;
                highest = 0f;
                for (int i = 1; i <= 12; i++)
                {
                    Input.mousePosition = at + on * i / 12f;
                    yield return Frames(1);
                    if (Objects.Count > objects) highest = Mathf.Max(highest, S.Foot.y - Middle.y);
                }
                Check(Objects.Count == objects + 1 && highest < 0.02f, about + " does not jump up on what it is taken from: " + highest);
                Input.mousePosition = at + new Vector3(0f, -200f * Overlay.Scale);
                yield return Frames(2);
                Check(S.Foot.y - Middle.y < 0.02f, "beside it " + about + " stands on the ground: " + S.Foot.y);
                Input.mousePosition = at + on;
                yield return Frames(2);
                yield return Shoot("8 " + about + " on top");
                Check(S.Foot.y > Middle.y + (ours ? 0.9f : 0.1f), "and when it comes back it is put on top: " + (S.Foot.y - Middle.y));
                yield return Press(false);
                Input.Keys = None;
                E.Undo();
                yield return Frames(3);
                Check(_city.Has(prop) && Same(before, Now), "that is one step: " + about);
            }

            // Up on the table it hangs over the ground, and stays as high.
            E.Choose(one);
            yield return PutOn(S.BoxOf(table).Middle + Vector3.up, null);
            yield return Click(Labeled(Text.FollowNames[CS1ProceduralObjects.Settings.Nothing]));
            yield return PutOn(Middle + new Vector3(0f, 2f, -4f), "9 as high as before");
            Check(Mathf.Abs(S.Foot.y - Middle.y - 2f) < 0.02f, "it keeps its height when it follows nothing: " + S.Foot.y);
            Ground.Height = delegate(Vector3 p) { return Middle.y + 0.1f * p.x; };
            S.PutOnGround();
            float stood = S.Foot.y;
            yield return PutOn(S.Foot + new Vector3(4f, 0f, 0f), null);
            Check(Mathf.Abs(S.Foot.y - stood) < 0.001f, "also when it stands on a slope: " + (S.Foot.y - stood));
            yield return Click(Labeled(Text.FollowNames[CS1ProceduralObjects.Settings.Ground]));
            S.PutOnGround();
            yield return PutOn(S.Foot + new Vector3(-4f, 0f, 0f), null);
            Check(Mathf.Abs(S.Foot.y - Ground.Height(Editor.At(one))) < 0.02f, "and it follows the slope when it follows the ground: " + (S.Foot.y - Ground.Height(Editor.At(one))));
            Ground.Height = Flat;
            while (!Same(before, Now) && E.CanUndo != null) E.Undo();
            yield return Frames(3);
            Check(Editor.At(one).y == ground, "it is back");
        }

        // The same once more

        private IEnumerator OnceMore()
        {
            StoredObject one = Box(-4f, -3f, 0f, 1f, 1f, 1f);
            yield return Frames(3);
            Vector3 was = Editor.At(one), tip = Tip(0);
            yield return Pull(tip, tip + Vector3.right * 1.5f, false);
            Vector3 step = Editor.At(one) - was;
            yield return Key(KeyCode.R, EventModifiers.Control);
            yield return Click(Labeled(Text.OnceMore));
            Check(step.x > 1f && Off(Editor.At(one), was + step * 3f) < 0.001f, "Ctrl + R and the button move it as far again: " + (Editor.At(one) - was));
            E.Undo();
            Check(Off(Editor.At(one), was + step * 2f) < 0.001f, "each time is a step of its own");

            yield return Frames(3);
            int objects = Objects.Count;
            Input.Keys = Ctrl;
            yield return Pull(S.Middle, S.Middle + new Vector3(0f, 0f, 1.5f), false);
            Input.Keys = None;
            Vector3 apart = Editor.At(E.Main) - Editor.At(one);
            for (int i = 0; i < 3; i++) yield return Key(KeyCode.R, EventModifiers.Control);
            Check(Objects.Count == objects + 4 && Off(Editor.At(E.Main), Editor.At(one) + apart * 4f) < 0.001f, "with a copy it leaves one each time: " + (Objects.Count - objects));
            yield return PointAway();
            yield return Look("10 once more");

            E.Choose(one);
            yield return Frames(3);
            objects = Objects.Count;
            S.Lift();
            E.Carry(Text.StepMove, new Vector3(1.5f, 0f, 0f), Quaternion.AngleAxis(30f, Vector3.up), S.Middle);
            E.End();
            yield return Frames(2);
            for (int i = 0; i < 11; i++) { S.OnceMore(); yield return Frames(2); }
            Check(Objects.Count == objects + 12 && Off(Editor.At(E.Main), Editor.At(one)) < 0.01f && Quaternion.Angle(Editor.Facing(E.Main), Editor.Facing(one)) < 0.2f, "moved and turned, it goes around in a circle: " + Off(Editor.At(E.Main), Editor.At(one)));
            for (int i = 0; i < 12; i++) E.Undo();
            Check(Objects.Count == objects && E.IsChosen(one), "and all of them can be taken back");
        }

        // Rows

        private IEnumerator Rows()
        {
            StoredObject one = Box(-6f, 0f, 0f, 1.2f, 0.8f, 0.6f);
            yield return Frames(3);
            byte[] before = Now;
            string last = E.CanUndo;
            int objects = Objects.Count;
            yield return Click(Labeled(Text.InRow));
            yield return PointAway();
            yield return Look("11 many in a row");
            yield return TypeIn(Text.Copies, "5");
            Check(Objects.Count == objects + 5 && E.Chosen.Count == 1 && E.IsChosen(one), "five copies are there: " + (Objects.Count - objects));
            Check(Row(one, objects, 1.2f), "side by side");
            yield return TypeIn(Text.Copies, "8");
            Check(Objects.Count == objects + 8 && E.CanUndo == Text.StepRow, "their number can be changed: " + (Objects.Count - objects));
            yield return TypeIn(Text.Apart, "1.5");
            Check(Row(one, objects, 1.5f), "so can their distance");
            yield return PointAway();
            yield return Look("12 a row");
            E.Undo();
            yield return Frames(3);
            Check(Same(before, Now) && E.CanUndo == last, "all of it is one step");
            E.Redo();
            yield return Frames(3);
            yield return TypeIn(Text.Copies, "3");
            Check(Objects.Count == objects + 3 && Row(one, objects, 1.5f), "after it has been done again it can still be changed: " + (Objects.Count - objects));
            Ground.Height = delegate(Vector3 p) { return Middle.y + 0.2f * (p.x + 6f); };
            yield return TypeIn(Text.Copies, "6");
            bool stands = true;
            for (int i = objects; i < Objects.Count; i++) stands &= Mathf.Abs(S.FootOf(Objects[i]).y - Ground.Height(Editor.At(Objects[i]))) < 0.001f;
            Check(stands, "they stand on the slope");
            yield return TypeIn(Text.EachUp, "0.4");
            Check(Mathf.Abs(Editor.At(Objects[objects + 5]).y - Editor.At(one).y - 2.4f) < 0.001f, "or each of them is higher than the one before");
            Ground.Height = Flat;
            yield return TypeIn(Text.EachUp, "0");
            yield return TypeIn(Text.Copies, "11");
            yield return Click(Labeled(Text.Circle));
            yield return PointAway();
            yield return Look("13 a circle");
            List<Vector3> places = new List<Vector3> { Editor.At(one) };
            for (int i = objects; i < Objects.Count; i++) places.Add(Editor.At(Objects[i]));
            float near = float.MaxValue, far = 0f;
            for (int i = 0; i < places.Count; i++) { float d = Off(places[i], places[(i + 1) % places.Count]); near = Mathf.Min(near, d); far = Mathf.Max(far, d); }
            Check(places.Count == 12 && far - near < 0.002f && near > 1f, "the circle closes: " + near + " to " + far);
            yield return Click(Labeled(Text.ChooseRow));
            Check(E.Chosen.Count == 12 && E.IsChosen(one), "all of them can be chosen: " + E.Chosen.Count);

            // A row of groups.
            S.MakeGroup();
            yield return Frames(3);
            S.ChangeRow(delegate(Studio.Row r) { r.Copies = 2; });
            yield return Frames(3);
            bool apart = Objects.Count == objects + 11 + 24;
            for (int i = objects; i < Objects.Count; i++) apart &= S.WithGroups(new StoredObject[] { Objects[i] }).Count == 12;
            Check(apart, "each copy of a group is a group of its own: " + (Objects.Count - objects - 11));
            yield return PointAway();
            yield return Look("14 a row of groups");
            while (!Same(before, Now) && E.CanUndo != null) E.Undo();
            yield return Frames(3);
            Check(Same(before, Now) && E.IsChosen(one), "it can all be taken back");
            S.Stretch(0, 2f, null);
            E.End();
            yield return Frames(3);
            Check(Mathf.Abs(S.RowNow.Apart - 2f) < 0.002f, "the distance follows the size: " + S.RowNow.Apart);
            E.Undo();
            yield return Click(Labeled(Text.InRow));
        }

        /// <summary>Whether the copies stand to the right of the first one, each as far from the one before.</summary>
        private bool Row(StoredObject one, int from, float apart)
        {
            for (int i = from; i < Objects.Count; i++) if (Off(Editor.At(Objects[i]), Editor.At(one) + Vector3.right * apart * (i - from + 1)) > 0.002f) return false;
            return true;
        }

        // In order

        private struct Place { public Vector3 At; public List<StoredObject> Objects; public StoredObject First; }

        /// <summary>The things that are chosen, a group as one, as the studio sees them.</summary>
        private List<Place> Places()
        {
            List<Place> all = new List<Place>();
            foreach (object u in (IEnumerable)typeof(Studio).GetMethod("Units", Hidden, null, Type.EmptyTypes, null).Invoke(S, null))
                all.Add(new Place { At = (Vector3)Field(u, "At"), Objects = (List<StoredObject>)Field(u, "Objects"), First = (StoredObject)Field(u, "First") });
            return all;
        }

        private static object Field(object of, string name) { return of.GetType().GetField(name).GetValue(of); }

        private IEnumerator InOrder(PropInfo planter)
        {
            List<StoredObject> some = new List<StoredObject>();
            float[,] numbers = { { -8f, -3f, 10f, 1f, 1f, 1f }, { -5f, 2f, 50f, 1.4f, 0.7f, 0.8f }, { -1f, -2f, 80f, 0.8f, 1.8f, 0.8f }, { 0.3f, -2f, 95f, 0.6f, 0.6f, 0.6f }, { 3f, 2.5f, 20f, 2f, 1f, 0.7f }, { 7f, -1f, 0f, 1f, 1.5f, 1f } };
            for (int i = 0; i < 6; i++)
            {
                some.Add(Box(numbers[i, 0], numbers[i, 1], numbers[i, 2], numbers[i, 3], numbers[i, 4], numbers[i, 5]));
                float up = i % 3 * 0.7f, lean = i * 4f;
                E.Do(Text.StepMove, delegate(StoredObject o)
                {
                    Quaternion q = Editor.Facing(o) * Quaternion.Euler(lean, 0f, lean / 2f);
                    o.Position = new float[] { o.Position[0], o.Position[1] + up, o.Position[2] };
                    o.Rotation = new float[] { q.x, q.y, q.z, q.w };
                });
                E.End();
            }
            StoredObject a = some[2], b = some[3];
            E.Choose(a, b);
            S.MakeGroup();
            E.Choose(some);
            yield return Frames(3);
            byte[] before = Now;
            string last = E.CanUndo;
            Quaternion turned = Quaternion.Inverse(Editor.Facing(a)) * Editor.Facing(b);
            Vector3 beside = Quaternion.Inverse(Editor.Facing(a)) * (Editor.At(b) - Editor.At(a));
            Check(S.IsSeveral && Places().Count == 5, "a group counts as one thing: " + Places().Count);
            yield return Click(Labeled(Text.LineUp));
            yield return PointAway();
            yield return Look("15 before lining up");
            foreach (Order order in Enum.GetValues(typeof(Order)))
            {
                string name = Text.LineUps[(int)order];
                List<Place> had = Places();
                yield return Point(Labeled(name));
                yield return Frames(3);
                Check(!Same(before, Now) && E.CanUndo == last, name + " is shown while the mouse is over the button, and is no step");
                yield return Save();
                Check(Same(before, _stored[CityRecord.ObjectsName]), "what is only shown is not saved with " + name);
                yield return PointAway();
                yield return Frames(3);
                Check(Same(before, Now), name + " is put back when the mouse goes away");
                yield return Click(Labeled(name));
                yield return PointAway();
                yield return Look("16 " + name);
                Check(E.CanUndo == Text.StepLineUp && !Same(before, Now), name + " is a step after a click");
                Check(Quaternion.Angle(Quaternion.Inverse(Editor.Facing(a)) * Editor.Facing(b), turned) < 0.1f && Off(Quaternion.Inverse(Editor.Facing(a)) * (Editor.At(b) - Editor.At(a)), beside) < 0.001f, "the group stays together with " + name);
                string wrong = Wrong(order, had, Places());
                Check(wrong == null, name + ": " + wrong);
                E.Undo();
                yield return Frames(3);
                Check(Same(before, Now), name + " can be taken back");
            }
            E.Choose(some[0], some[1]);
            yield return Frames(3);
            yield return Click(Labeled(Text.LineUps[(int)Order.Line]));
            Check(S.Message == Text.TooFew && Same(before, Now), "two things are always in a line, and the player is told so");
            yield return PointAway();

            // Something of the game would have to leave the city only to be shown.
            ushort prop = _city.Put(planter, Middle + new Vector3(4f, 0f, -5f), 0f);
            yield return Frames(3);
            Input.Keys = Ctrl;
            yield return ClickAt(Middle + new Vector3(4f, 0.4f, -5f));
            Input.Keys = None;
            Check(E.Chosen.Count == 3, "a prop is chosen too");
            yield return Point(Labeled(Text.LineUps[(int)Order.Height]));
            yield return Frames(3);
            Check(_city.Has(prop) && Same(before, Now), "with a prop nothing is shown before the click");
            yield return PointAway();
            yield return Click(Labeled(Text.LineUp));

            // The dice.
            E.Choose(some);
            yield return Frames(3);
            last = E.CanUndo;
            yield return Click(Labeled(Text.Differ));
            yield return TypeIn(Text.DifferTurn, "90");
            float least = 999f, most = 0f;
            List<Place> then = Places();
            foreach (Place p in then) { float t = p.Objects.Count > 1 ? 0f : Quaternion.Angle(Editor.Facing(p.First), Editor.Facing(E.AtFirst(p.First))); least = Mathf.Min(least, t); most = Mathf.Max(most, t); }
            Check(E.CanUndo == Text.StepDiffer && most > 10f && most <= 90.1f && most - least > 5f, "each of them is turned in its own way: " + least + " to " + most);
            Check(Quaternion.Angle(Quaternion.Inverse(Editor.Facing(a)) * Editor.Facing(b), turned) < 0.1f && Off(Quaternion.Inverse(Editor.Facing(a)) * (Editor.At(b) - Editor.At(a)), beside) < 0.001f, "the group turns as one");
            yield return TypeIn(Text.DifferSize, "30");
            yield return TypeIn(Text.DifferLean, "10");
            yield return PointAway();
            yield return Look("17 they differ");
            byte[] first = Now;
            yield return Click(Labeled(Text.Shuffle));
            Check(!Same(first, Now) && !Same(before, Now), "other dice give something else");
            E.Undo();
            yield return Frames(3);
            Check(Same(before, Now) && E.CanUndo == last, "all of it is one step");
            E.Redo();
            yield return Frames(3);
            foreach (string name in new string[] { Text.DifferTurn, Text.DifferSize, Text.DifferLean }) yield return TypeIn(name, "0");
            Check(Same(before, Now) && E.CanUndo == last, "at 0 they are as they were, and there is nothing to take back: " + E.CanUndo);
            yield return Click(Labeled(Text.Differ));
        }

        /// <summary>What is not in order, or null.</summary>
        private string Wrong(Order order, List<Place> had, List<Place> now)
        {
            if (order == Order.Height) { foreach (Place p in now) if (Mathf.Abs(p.At.y - had[had.Count - 1].At.y) > 0.001f) return "one is at " + p.At.y + " and not " + had[had.Count - 1].At.y; return null; }
            if (order == Order.Way) { foreach (Place p in now) if (Quaternion.Angle(Editor.Facing(p.First), Editor.Facing(E.Main)) > 0.1f) return "one faces another way"; return null; }
            if (order == Order.Upright) { foreach (Place p in now) if ((Editor.Facing(p.First) * Vector3.up).y < 0.99999f) return "one leans"; return null; }
            // The two that are farthest apart, found by looking at every two of them.
            int x = 0, y = 1;
            for (int i = 0; i < had.Count; i++) for (int k = 0; k < i; k++) if (Level(had[i].At - had[k].At).magnitude > Level(had[x].At - had[y].At).magnitude) { x = i; y = k; }
            Vector3 way = Level(had[y].At - had[x].At);
            float far = way.magnitude;
            way /= far;
            // One that leans stands on another corner afterwards.
            float still = order == Order.Lean ? 0.3f : 0.001f;
            if (Off(now[x].At, had[x].At) > still || Off(now[y].At, had[y].At) > still) return "the ends have moved: " + Off(now[x].At, had[x].At) + " and " + Off(now[y].At, had[y].At);
            if (order == Order.Line) { foreach (Place p in now) { Vector3 to = Level(p.At - now[x].At); if (Off(to, way * Vector3.Dot(to, way)) > 0.001f) return "one is beside the line"; } return null; }
            if (order == Order.Gaps)
            {
                List<Vector2> rooms = now.ConvertAll<Vector2>(delegate(Place p)
                {
                    float low = float.MaxValue, high = -float.MaxValue;
                    foreach (StoredObject o in p.Objects) for (int i = 0; i < 8; i++) { float at = Vector3.Dot(S.BoxOf(o).Corner(i), way); low = Mathf.Min(low, at); high = Mathf.Max(high, at); }
                    return new Vector2(low, high);
                });
                rooms.Sort(delegate(Vector2 p, Vector2 q) { return p.x.CompareTo(q.x); });
                float gap = rooms[1].x - rooms[0].y;
                for (int i = 1; i < rooms.Count; i++) if (Mathf.Abs(rooms[i].x - rooms[i - 1].y - gap) > 0.002f) return "one gap is " + (rooms[i].x - rooms[i - 1].y) + " and another " + gap;
                return null;
            }
            float rise = (had[y].At.y - had[x].At.y) / far;
            for (int i = 0; i < now.Count; i++)
            {
                float wanted = had[x].At.y + rise * Vector3.Dot(Level(had[i].At - had[x].At), way);
                if (order == Order.Slope && Mathf.Abs(now[i].At.y - wanted) > 0.001f) return "one is at " + now[i].At.y + " and not " + wanted;
            }
            return null;
        }

        private static Vector3 Level(Vector3 v) { return new Vector3(v.x, 0f, v.z); }

        // Groups

        private IEnumerator Groups()
        {
            StoredObject a = Box(-3f, 5f, 0f, 1f, 1f, 1f), b = Box(0f, 5f, 40f, 1f, 1f, 1f), c = Box(3f, 5f, 0f, 1f, 1f, 1f);
            E.Choose(a, b, c);
            S.MakeGroup();
            yield return Frames(3);
            byte[] before = Now;
            Vector3 top = S.BoxOf(b).Middle;
            yield return ClickAt(top);
            yield return ClickAt(top);
            Check(E.Chosen.Count == 1 && E.Main == b, "two clicks choose one in the group: " + E.Chosen.Count);
            S.Panel.Show(Page.More);
            yield return Click(Labeled(Text.Group));
            yield return PointAway();
            yield return Look("18 one in a group");
            Check(Labeled(Text.TakeOut) != null && Labeled(Text.TakeApart) == null && Labeled(Text.Lead) != null, "it can be taken out, or lead the others");
            yield return Click(Labeled(Text.Lead));
            yield return Frames(2);
            Check(b.Group == StoredObject.Root && a.Group == b.Id && c.Group == b.Id && S.WithGroups(new StoredObject[] { a }).Count == 3, "the others follow it");
            Check(Labeled(Text.Lead) == null, "and then there is no button for that");
            yield return Click(Labeled(Text.TakeOut));
            Check(!b.InGroup && a.InGroup && c.InGroup && S.WithGroups(new StoredObject[] { a }).Count == 2, "it leaves the group, and the others stay together");
            E.Undo();
            E.Undo();
            Check(Same(before, Now), "both can be taken back");
            yield return Click(Labeled(Text.Group));
        }

        // Others in their place

        private IEnumerator Replaced()
        {
            StoredObject other = Box(8f, 6f, 35f, 0.5f, 3f, 0.4f);
            yield return Frames(3);
            yield return Key(KeyCode.C, EventModifiers.Control);
            List<StoredObject> all = Objects.GetRange(Objects.Count - 10, 9);
            E.Choose(S.WithGroups(all));
            yield return Frames(3);
            byte[] before = Now;
            int objects = Objects.Count, chosen = E.Chosen.Count;
            List<Place> places = Places();
            S.Panel.Show(Page.More);
            yield return PointAway();
            yield return Look("19 replace");
            yield return Click(Labeled(Text.Replace));
            yield return PointAway();
            yield return Look("20 replaced");
            Check(E.CanUndo == Text.StepSwap && Objects.Count == objects - chosen + places.Count && E.Chosen.Count == places.Count, "each thing and each group has given its place to one other: " + chosen + " to " + E.Chosen.Count);
            bool fits = true;
            for (int i = 0; i < places.Count; i++)
            {
                StoredObject o = E.Chosen[i];
                fits &= Quaternion.Angle(Editor.Facing(o), Editor.Facing(places[i].First)) < 0.1f && Off(Level(S.BoxOf(o).Middle), Level(places[i].At)) < 1.6f && o.Asset == other.Asset && o.Points.Length == other.Points.Length;
            }
            Check(fits, "they stand where the others stood, and face the same way");
            E.Undo();
            yield return Frames(3);
            Check(Same(before, Now) && E.Chosen.Count == chosen, "one step brings the others back");
            // A group in the place of one.
            StoredObject a = Objects.Find(delegate(StoredObject o) { return o.InGroup; });
            E.Choose(S.WithGroups(new StoredObject[] { a }));
            yield return Frames(3);
            int size = E.Chosen.Count;
            yield return Key(KeyCode.C, EventModifiers.Control);
            E.Choose(other);
            yield return Frames(3);
            S.PutInPlace();
            yield return Frames(3);
            Check(size > 1 && E.Chosen.Count == size && S.IsOneGroup && !Objects.Contains(other) && Off(Level(S.Middle), Level(Editor.At(other))) < 0.6f, "a group can take the place of one thing: " + E.Chosen.Count);
            E.Undo();
            yield return Frames(3);
            Check(Same(before, Now), "that can be taken back too");
        }

        // Keys

        private IEnumerator Pressed()
        {
            StoredObject one = Box(-5f, -5f, 0f, 1f, 1f, 1f);
            yield return Frames(3);
            byte[] before = Now;
            string last = E.CanUndo;
            Vector3 was = Editor.At(one);
            for (int i = 0; i < 3; i++) yield return Key(KeyCode.UpArrow);
            Check(Off(Editor.At(one), was + new Vector3(0f, 0f, 0.3f)) < 0.001f, "the arrow up moves it away from the player: " + (Editor.At(one) - was));
            yield return Key(KeyCode.RightArrow, EventModifiers.Shift);
            yield return Key(KeyCode.LeftArrow, EventModifiers.Alt);
            yield return Key(KeyCode.PageUp);
            Check(Off(Editor.At(one), was + new Vector3(0.99f, 0.1f, 0.3f)) < 0.001f, "Shift takes a long step, Alt a short one, and Page Up lifts it: " + (Editor.At(one) - was));
            yield return Wait(1f);
            Check(!E.IsBusy && E.CanUndo == Text.StepMove, "then the step is over");
            E.Undo();
            yield return Frames(3);
            Check(Same(before, Now) && E.CanUndo == last, "and all of it was one");
            // Seen from the side the same key goes another way.
            Look(Middle + new Vector3(-30f, 14f, -5f), Middle + new Vector3(-5f, 0f, -5f));
            yield return Frames(2);
            yield return Key(KeyCode.UpArrow);
            Check(Off(Editor.At(one), was + new Vector3(0.1f, 0f, 0f)) < 0.001f, "it follows what the player sees: " + (Editor.At(one) - was));
            yield return Wait(1f);
            E.Undo();
            View();
            S.Panel.Show(Page.Turn);
            yield return Key(KeyCode.RightArrow);
            yield return Key(KeyCode.RightArrow, EventModifiers.Shift);
            Check(Mathf.Abs(Mathf.DeltaAngle(Editor.Facing(one).eulerAngles.y, 16f)) < 0.1f, "on the page Turn they turn it: " + Editor.Facing(one).eulerAngles.y);
            yield return Wait(1f);
            E.Undo();
            S.Panel.Show(Page.Size);
            yield return Frames(3);
            yield return Key(KeyCode.UpArrow, EventModifiers.Shift);
            Check(Mathf.Abs(S.Grown - 1.1f) < 0.002f && Mathf.Abs(S.FootOf(one).y - Middle.y) < 0.001f, "on the page Size they make it larger, and it stays on the ground: " + S.Grown);
            yield return Wait(1f);
            E.Undo();
            S.Panel.Show(Page.Move);
            yield return Frames(3);
            Check(Same(before, Now), "that is taken back as well");
        }

        // As many as there can be

        private IEnumerator Long()
        {
            yield return Click(Labeled(Text.InRow));
            int objects = Objects.Count;
            Stopwatch time = Stopwatch.StartNew();
            S.ChangeRow(delegate(Studio.Row r) { r.Copies = 5000; r.Turn = 0.2f; });
            double made = time.Elapsed.TotalMilliseconds;
            yield return Frames(3);
            Look(Middle + new Vector3(-100f, 150f, -200f), Middle);
            yield return PointAway();
            yield return Look("21 a very long row");
            time = Stopwatch.StartNew();
            S.ChangeRow(delegate(Studio.Row r) { r.Turn = 0.3f; });
            double changed = time.Elapsed.TotalMilliseconds;
            yield return Frames(3);
            int most = Objects.Count - objects;
            time = Stopwatch.StartNew();
            E.Undo();
            double back = time.Elapsed.TotalMilliseconds;
            yield return Frames(3);
            Note("A row of " + most + " was made in " + made.ToString("0") + " ms, changed in " + changed.ToString("0") + " and taken back in " + back.ToString("0") + ".");
            Check(most == 3000 && Objects.Count == objects, "there is a limit to a row: " + most);
            S.ChangeRow(delegate(Studio.Row r) { r.Copies = 50; });
            yield return Frames(3);
            time = Stopwatch.StartNew();
            for (int i = 0; i < 20; i++) S.ChangeRow(delegate(Studio.Row r) { r.Turn += 0.5f; });
            Note("A row of 50 is changed in " + (time.Elapsed.TotalMilliseconds / 20).ToString("0.0") + " ms.");
            yield return Frames(3);
            E.Undo();
            View();
            yield return Click(Labeled(Text.InRow));
        }
    }
}
