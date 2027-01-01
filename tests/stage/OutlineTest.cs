using System;
using System.Collections;
using System.Collections.Generic;
using ColossalFramework.UI;
using CS1ProceduralObjects;
using ICities;
using UnityEngine;
using Input = CS1ProceduralObjects.Input;

namespace Bench
{
    /// <summary>Draws the outline of surfaces and floors by clicking their corners in the city.</summary>
    public class OutlineTest : HandTest
    {
        private const string Round = "1258123334.R69 Ploppable Asphalt Circle16_Data", Square = "1258124059.R69 Ploppable Pavement Square16_Data", Slab = "1124685322.Factory Overpass 8x8m_Data", Net = "1368624040.(JP fence) White Net 16m_Data";
        private static readonly Vector3 Middle = new Vector3(0f, 60f, 0f);
        private readonly Dictionary<string, byte[]> _stored = new Dictionary<string, byte[]>();

        private GameObject _hills, _flat;

        /// <summary>The ground has hills, or it is flat.</summary>
        private void Lie(bool flat)
        {
            if (flat) Ground.Height = delegate { return Middle.y; }; else Ground.Height = delegate(Vector3 p) { return Hill(p.x, p.z); };
            _hills.SetActive(!flat);
            _flat.SetActive(flat);
        }

        private byte[] Now { get { return Record.WriteObjects(City.Record.Objects); } }

        private static float Hill(float x, float z) { return Middle.y + 2.2f * Mathf.Exp(-((x - 1f) * (x - 1f) + z * z) / 40f) + 0.6f * Mathf.Sin(x * 0.45f) * Mathf.Cos(z * 0.3f); }
        private static Vector3 On(float x, float z) { return new Vector3(x, Hill(x, z), z); }

        protected override IEnumerator Play()
        {
            Longest = 330f;
            GameCity city = GameCity.Under(Screen);
            _hills = MakeGround(Vector3.zero, Hill);
            _flat = MakeGround(Middle);
            Lie(false);
            Dictionary<string, Packages.Thing> things = new Dictionary<string, Packages.Thing>();
            foreach (string from in new string[] { "Coop-Bird", "Haneda29" }) foreach (Packages.Thing t in new Packages(Land, Setup[3] + "/bin/bench/" + from + ".assets.bin").Things) things[t.Name] = t;
            foreach (string name in new string[] { Round, Square, Slab, Net }) city.Prop(name, things[name].Mesh, things[name].Material, false, 1f, 1f);
            yield return Open(_stored, LoadMode.NewGame, "Hills");
            View();
            yield return PointAway();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            if (Wants("Hill")) yield return OnHill();
            if (Wants("Keys")) yield return WithKeys();
            if (Wants("Corners")) yield return AtCorners(city);
            if (Wants("Steps")) yield return InSteps();
            if (Wants("Trouble")) yield return InTrouble();
            if (Wants("Long")) yield return Longer();
            if (Wants("Slab")) yield return Slabs();
            if (Wants("Others")) yield return Others();
            if (Wants("Saved")) yield return Saved();
            if (Wants("Quick")) yield return Quick();
            yield return Leave();
        }

        private void View() { Look(Middle + new Vector3(-13f, 22f, -22f), Middle + new Vector3(-3.5f, 0f, 1f)); }

        private IEnumerator Undo() { yield return Key(KeyCode.Z, EventModifiers.Control); yield return Frames(2); }

        private IEnumerator Right()
        {
            Input.RightDown = true;
            yield return Frames(2);
            Input.RightDown = false;
            yield return Frames(3);
        }

        /// <summary>Puts something in the city, and begins to draw its outline. Unity has its own meaning for the word Start.</summary>
        private IEnumerator BeginWith(string name, float x, float z, float degrees)
        {
            Put(name, false, On(x, z) + Vector3.up * 0.3f, Quaternion.Euler(0f, degrees, 0f));
            S.Panel.Show(Page.Size);
            yield return Frames(3);
            yield return Click(Labeled(Text.DrawOutline));
            yield return Frames(3);
        }

        private bool Has(Vector3[] points, Vector3 place, float off) { return Array.Exists(points, delegate(Vector3 p) { return Near(p, place, off); }); }

        /// <summary>Whether something has a point at each corner that was clicked, as high above it as the gap is.</summary>
        private bool HasAll(StoredObject o, IList<Vector3> corners, float gap)
        {
            Vector3[] points = Points(o);
            foreach (Vector3 c in corners) if (!Has(points, c + Vector3.up * gap, 0.01f)) return false;
            return true;
        }

        private IEnumerator OnHill()
        {
            StoredObject road = Put(Round, false, On(-9f, 6f) + Vector3.up * 0.3f, Quaternion.Euler(0f, 30f, 0f));
            S.Panel.Show(Page.Size);
            yield return PointAway();
            byte[] before = Now;
            Check(Labeled(Text.DrawOutline) != null && Says(string.Format(Text.MostOutline, 28)), "the outline of a round surface can be drawn, with up to 28 corners");
            Fits("with the line for that");
            yield return Look("1 a round surface");
            yield return Click(Labeled(Text.DrawOutline));
            yield return Frames(3);
            Check(S.Outline != null && Says(Text.Outline) && Says(string.Format(Text.OutlineOf, 0, 28)) && Labeled(Text.WidthName) == null && !Labeled(Text.FinishOutline).isEnabled, "the panel tells how many corners there are, and nothing else");
            yield return PointAt(On(-6f, -5f));
            Check(Same(before, Now), "with no corner nothing has changed yet");
            yield return Look("2 nothing drawn yet");

            Vector3[] to = { On(-6f, -5f), On(5f, -6f), On(7f, 3f), On(1f, 2.5f), On(0f, 9f), On(-6f, 7f) };
            float area = 0f;
            for (int i = 0; i < to.Length; i++)
            {
                yield return ClickAt(to[i]);
                yield return Frames(2);
                if (S.Outline.Clicked.Count != i + 1 || !Near(S.Outline.Clicked[i], to[i], 0.1f)) Check(false, "corner " + i + " is where the mouse is: " + S.Outline.Clicked[S.Outline.Clicked.Count - 1] + " and not " + to[i]);
                if (i == 1)
                {
                    yield return PointAt(to[2]);
                    Check(!Same(before, Now) && S.OutlineArea > 30f && Says(Units.Area(S.OutlineArea)), "with two corners and the mouse it has a shape already: " + Units.Area(S.OutlineArea));
                    yield return Look("3 two corners and the mouse");
                }
            }
            Check(S.Outline.Clicked.Count == 6 && S.Trouble == Studio.OutlineTrouble.None, "six clicks are six corners, also around a corner");
            Vector3 a = to[to.Length - 1];
            foreach (Vector3 b in to) { area += a.x * b.z - a.z * b.x; a = b; }
            Check(Mathf.Abs(S.OutlineArea - Mathf.Abs(area) / 2f) < 1f, "the area is right: " + Units.Area(S.OutlineArea) + " and " + Units.Area(Mathf.Abs(area) / 2f));
            yield return PointAway();
            yield return Look("4 six corners");
            List<Vector3> clicked = new List<Vector3>(S.Outline.Clicked);
            yield return PointAt(clicked[0]);
            Check(S.Outline.Closes, "at the first corner a click finishes it");
            yield return Look("5 at the first corner");
            yield return Press(true);
            yield return Press(false);
            yield return Frames(3);
            Check(S.Outline == null && Is(road) && E.CanUndo == Text.StepOutline && Labeled(Text.WidthName) != null, "it is finished, and the panel is as before");
            float off = Off(Points(road), delegate(Vector3 p) { return p.y - Hill(p.x, p.z) - 0.05f; });
            Check(HasAll(road, clicked, 0.05f) && off < 0.02f, "it has a corner at each place, and all of it lies five centimeters above the hill: " + Say(off));
            Vector3 flat = S.Drawing.BoxOf(road).size;
            Vector3 at = Editor.At(road);
            Check(at.y < Points(road)[0].y + 3f && Mathf.Abs(at.x) < 3f && Mathf.Abs(at.z - 1.5f) < 3f, "its own place is in the middle of it: " + at.ToString("0.0") + ", " + flat.ToString("0.0"));
            yield return PointAway();
            yield return Look("6 it is finished");
            byte[] after = Now;
            yield return Undo();
            Check(Same(before, Now), "all of it is one step");
            yield return Key(KeyCode.Y, EventModifiers.Control);
            yield return Frames(2);
            Check(Same(after, Now), "and it comes again");
            yield return Clear();
        }

        private IEnumerator WithKeys()
        {
            yield return BeginWith(Round, -9f, 6f, 0f);
            byte[] before = Now;
            StoredObject road = E.Main;
            Vector3[] to = { On(-6f, -5f), On(5f, -6f), On(7f, 3f), On(-5f, 5f) };
            foreach (Vector3 p in to) yield return ClickAt(p);
            yield return Right();
            Check(S.Outline.Clicked.Count == 3, "the right button takes the last corner back");
            yield return Undo();
            Check(S.Outline != null && S.Outline.Clicked.Count == 2, "and so does the key for undo");
            yield return Key(KeyCode.Backspace);
            yield return Frames(2);
            Check(S.Outline.Clicked.Count == 1, "and the one that deletes a letter");
            yield return PointAway();
            Check(Same(before, Now), "with one corner it is as it was");
            yield return Right();
            yield return Right();
            Check(S.Outline == null && Same(before, Now) && Is(road), "without any corner the drawing ends");

            yield return Click(Labeled(Text.DrawOutline));
            yield return Frames(3);
            foreach (Vector3 p in to) yield return ClickAt(p);
            yield return Key(KeyCode.Escape);
            yield return Frames(3);
            Check(S.Outline == null && Same(before, Now) && Is(road), "Escape puts it back");
            yield return Click(Labeled(Text.DrawOutline));
            yield return Frames(3);
            foreach (Vector3 p in to) yield return ClickAt(p);
            yield return PointAt(On(2f, 0f));
            yield return Key(KeyCode.Return);
            yield return Frames(3);
            Check(S.Outline == null && Has(Points(road), to[3] + Vector3.up * 0.05f, 0.1f) && !Has(Points(road), On(2f, 0f) + Vector3.up * 0.05f, 0.4f), "Enter finishes it, and the mouse is not a corner");
            byte[] first = Now;
            yield return Click(Labeled(Text.DrawOutline));
            yield return Frames(3);
            foreach (Vector3 p in new Vector3[] { to[0], to[1], On(0f, 6f) }) yield return ClickAt(p);
            Check(!Same(first, Now), "something that was drawn can be drawn anew");
            yield return Click(Labeled(Text.CancelOutline));
            yield return Frames(3);
            Check(S.Outline == null && Same(first, Now), "there is a button that puts it back");
            yield return Click(Labeled(Text.DrawOutline));
            yield return Frames(3);
            foreach (Vector3 p in new Vector3[] { to[0], to[1], On(0f, 6f) }) yield return ClickAt(p);
            Check(Labeled(Text.FinishOutline).isEnabled, "with three corners it can be finished");
            yield return Click(Labeled(Text.FinishOutline));
            yield return Frames(3);
            Check(S.Outline == null && !Same(first, Now) && E.CanUndo == Text.StepOutline, "and there is one that finishes it");
            yield return Undo();
            Check(Same(first, Now), "that is a step of its own");
            yield return Clear();
        }

        private Vector3 Closest(StoredObject o, Vector3 place)
        {
            Vector3 best = Vector3.zero;
            float close = float.MaxValue;
            foreach (Vector3 p in Points(o)) if (Vector3.Distance(p, place) < close) { close = Vector3.Distance(p, place); best = p; }
            return best;
        }

        /// <summary>Along a house, and with the corners of what lies there already.</summary>
        private IEnumerator AtCorners(GameCity city)
        {
            Lie(true);
            Box(Middle + new Vector3(1f, 0f, 3f), new Vector3(6f, 3f, 4f));
            yield return BeginWith(Round, -9f, 6f, 0f);
            // The corner of the house in front.
            Vector3 house = Middle + new Vector3(-2f, 0f, 1f), other = Middle + new Vector3(4f, 0f, 1f);
            yield return PointAt(house + new Vector3(-0.1f, 0f, -0.1f));
            Check(S.Outline.IsCorner && Near(S.Outline.Mouse.Value, house, 0.001f), "the mouse is drawn to the foot of a house: " + S.Outline.Mouse);
            yield return Look("7 at the corner of a house");
            Input.Keys = new KeyCode[] { KeyCode.LeftAlt };
            yield return PointAt(house + new Vector3(-0.15f, 0f, -0.15f));
            Check(!S.Outline.IsCorner && Near(S.Outline.Mouse.Value, house + new Vector3(-0.15f, 0f, -0.15f), 0.03f), "but not with Alt");
            Input.Keys = new KeyCode[0];
            yield return ClickAt(house + new Vector3(-0.1f, 0f, -0.1f));
            yield return ClickAt(other + new Vector3(0.1f, 0f, -0.1f));
            // Behind the wall of the house there is nothing to see, so it is just before it.
            yield return PointAt(Middle + new Vector3(1f, 1.2f, 1f));
            Check(Near(S.Outline.Mouse.Value, Middle + new Vector3(1f, 0f, 1f), 0.05f), "over a wall it is at the foot of it: " + S.Outline.Mouse);
            yield return ClickAt(Middle + new Vector3(5f, 0f, -5f));
            yield return ClickAt(Middle + new Vector3(-4f, 0f, -5f));
            yield return Key(KeyCode.Return);
            yield return Frames(3);
            StoredObject road = E.Main;
            Check(HasAll(road, new Vector3[] { house, other }, 0.05f), "it goes exactly along the house");
            yield return PointAway();
            yield return Look("8 along a house");

            // The next one begins where that one ends.
            yield return BeginWith(Square, -9f, 6f, 0f);
            Vector3 end = Closest(road, Middle + new Vector3(-4f, 0f, -5f));
            yield return ClickAt(end);
            Check(S.Outline.Clicked.Count == 1 && Near(S.Outline.Clicked[0], end, 0.002f), "the mouse is drawn to the corners of another surface");
            yield return ClickAt(Closest(road, house));
            yield return ClickAt(Middle + new Vector3(-6f, 0f, 3f));
            Check(S.Outline != null && Says(string.Format(Text.OutlineOf, 3, 4)), "a square has room for one more corner");
            yield return ClickAt(Middle + new Vector3(-8f, 0f, -4f));
            yield return Frames(3);
            Check(S.Outline == null && E.CanUndo == Text.StepOutline, "after the fourth it is finished by itself");
            StoredObject beside = E.Main;
            Check(Has(Points(beside), end, 0.001f) && Has(Points(beside), Closest(road, house), 0.001f) && Has(Points(beside), Middle + new Vector3(-6f, 0.05f, 3f), 0.1f), "there is no step between the two, and it lies as high above the ground elsewhere");
            yield return PointAway();
            yield return Look("9 one beside the other");

            // On top of both, with the same corner, it lies above them.
            yield return BeginWith(Square, -9f, 6f, 0f);
            yield return ClickAt(end);
            yield return ClickAt(Middle + new Vector3(-2.5f, 0f, -4f));
            yield return ClickAt(Middle + new Vector3(-3f, 0f, -1f));
            yield return Key(KeyCode.Return);
            yield return Frames(3);
            Check(Has(Points(E.Main), end + Vector3.up * 0.05f, 0.002f), "what lies on top of it lies five centimeters higher, also at its corner");
            yield return Clear();

            // The walls of a house go on far below the ground. A corner of them is where they come out of it.
            Vector3 deep = Middle + new Vector3(1f, -3f, 3f);
            Box(deep, new Vector3(6f, 8f, 4f));
            yield return BeginWith(Round, -9f, 6f, 0f);
            yield return PointAt(house + new Vector3(-0.1f, 0f, -0.1f));
            Check(S.Outline.IsCorner && Near(S.Outline.Mouse.Value, house, 0.001f), "also the walls of a house that goes on below the ground: " + S.Outline.Mouse);
            yield return PointAt(Middle + new Vector3(-2f, 5f, 1f));
            Check(!S.Outline.IsCorner, "but not the corner of its roof while the mouse is on the ground behind it: " + S.Outline.Mouse);
            yield return Key(KeyCode.Escape);
            yield return Frames(2);

            // One slab beside the other. Both are fifteen centimeters thick.
            yield return Clear();
            Put(Slab, false, Middle, Quaternion.identity);
            StoredObject first = E.Main;
            Vector3 left = Closest(first, Middle + new Vector3(-9f, 1f, -9f));
            yield return BeginWith(Slab, -9f, 6f, 0f);
            yield return ClickAt(left);
            yield return ClickAt(Closest(first, Middle + new Vector3(9f, 1f, -9f)));
            yield return ClickAt(Middle + new Vector3(4f, 0f, -7f));
            yield return ClickAt(Middle + new Vector3(-4f, 0f, -7f));
            yield return Frames(3);
            Check(S.Outline == null && Has(Points(E.Main), left, 0.002f) && Off(Points(E.Main), delegate(Vector3 p) { return p.z > -4.5f && p.y > Middle.y + 0.05f ? p.y - left.y : 0f; }) < 0.005f, "a slab beside another one is as high as that one: " + left.y.ToString("0.000"));
            yield return PointAway();
            yield return Look("9 one slab beside the other");
            yield return Clear();
            Lie(false);
        }

        private IEnumerator InSteps()
        {
            Lie(true);
            yield return BeginWith(Round, -9f, 6f, 0f);
            yield return ClickAt(Middle + new Vector3(-5f, 0f, -4f));
            Vector3 from = S.Outline.Clicked[0];
            Input.Keys = new KeyCode[] { KeyCode.LeftShift };
            yield return PointAt(Middle + new Vector3(3.1f, 0f, -3.6f));
            Vector3 along = S.Outline.Mouse.Value - from;
            Check(Mathf.Abs(along.z) < 0.001f && Mathf.Abs(along.x * 2f - Mathf.Round(along.x * 2f)) < 0.002f, "with Shift the line is straight and has a round length: " + along.ToString("0.000"));
            yield return Press(true);
            yield return Press(false);
            yield return PointAt(Middle + new Vector3(2.6f, 0f, 3.3f));
            Vector3 up = S.Outline.Mouse.Value - S.Outline.Clicked[1];
            Check(Mathf.Abs(up.x) < 0.001f && up.z > 6f, "and the next one is at a right angle to it: " + up.ToString("0.000"));
            yield return Look("10 in steps");
            yield return Press(true);
            yield return Press(false);
            Input.Keys = new KeyCode[0];
            yield return Key(KeyCode.Escape);
            yield return Frames(2);
            yield return Clear();
            Lie(false);
        }

        /// <summary>Outlines that it cannot have.</summary>
        private IEnumerator InTrouble()
        {
            Lie(true);
            yield return BeginWith(Round, -11f, 6f, 0f);
            foreach (Vector3 p in new Vector3[] { new Vector3(-6f, 0f, -5f), new Vector3(5f, 0f, -5f), new Vector3(-6f, 0f, 4f) }) yield return ClickAt(Middle + p);
            yield return PointAt(Middle + new Vector3(5f, 0f, 4f));
            Check(Says(Text.OutlineCrosses) && S.Trouble == Studio.OutlineTrouble.Crosses && Says(Text.NotMeasured), "the panel tells that lines cross, and no area");
            yield return Look("11 lines that cross");
            yield return Right();
            yield return Right();
            foreach (Vector3 p in new Vector3[] { new Vector3(5f, 0f, -5f), new Vector3(5f, 0f, 5f), new Vector3(3f, 0f, 5f), new Vector3(3f, 0f, -3f), new Vector3(-4f, 0f, -3f), new Vector3(-4f, 0f, 5f) }) yield return ClickAt(Middle + p);
            yield return ClickAt(Middle + new Vector3(-6f, 0f, 5f));
            Check(Says(Text.OutlineSpills) && !Says(Text.OutlineCrosses) && S.Trouble == Studio.OutlineTrouble.Spills, "and that it cannot go around three sides of something");
            Fits("with a message");
            yield return Look("12 around three sides");
            yield return Key(KeyCode.Escape);
            yield return Frames(2);
            yield return Clear();
            Lie(false);
        }

        /// <summary>A ploppable surface can only be 52 meters long in one direction.</summary>
        private IEnumerator Longer()
        {
            Lie(true);
            Look(Middle + new Vector3(-24f, 105f, -62f), Middle + new Vector3(-16f, 0f, -4f));
            yield return BeginWith(Round, -20f, 0f, 0f);
            Vector3[] road = { new Vector3(-3f, 0f, -36f), new Vector3(3f, 0f, -36f), new Vector3(4f, 0f, 36f), new Vector3(-2f, 0f, 36f) };
            foreach (Vector3 p in road) yield return ClickAt(Middle + p);
            List<Vector3> clicked = new List<Vector3>(S.Outline.Clicked);
            Check(clicked.Count == 4 && S.Trouble == Studio.OutlineTrouble.None, "a road can be longer than such a surface can be");
            yield return Look("13 a long road");
            yield return Key(KeyCode.Return);
            yield return Frames(3);
            Check(HasAll(E.Main, clicked, 0.05f), "because it is turned to fit, and all corners are where they were clicked");
            yield return BeginWith(Square, -20f, 0f, 0f);
            foreach (Vector3 p in new Vector3[] { new Vector3(-30f, 0f, -30f), new Vector3(30f, 0f, -30f), new Vector3(30f, 0f, 30f) }) yield return ClickAt(Middle + p);
            yield return PointAt(Middle + new Vector3(-30f, 0f, 30f));
            Check(S.Trouble == Studio.OutlineTrouble.TooWide && Says(string.Format(Text.OutlineTooWide, Units.Length(51.96f))), "one that is too wide in both directions is told");
            yield return Look("14 too wide");
            yield return Key(KeyCode.Escape);
            yield return Frames(2);
            yield return Clear();
            View();
            Lie(false);
        }

        /// <summary>A slab of concrete, and a floor of our own.</summary>
        private IEnumerator Slabs()
        {
            yield return BeginWith(Slab, -9f, 6f, 0f);
            StoredObject slab = E.Main;
            float thick = S.Drawing.BoxOf(slab).size.y;
            foreach (Vector3 p in new Vector3[] { On(-5f, -5f), On(4f, -6f), On(6f, 2f), On(-2f, 4f) }) yield return ClickAt(p);
            yield return Frames(3);
            Vector3[] points = Points(slab);
            float low = 0f, high = 0f;
            foreach (Vector3 p in points)
            {
                float over = p.y - Hill(p.x, p.z);
                if (over < thick / 2f) low = Mathf.Max(low, Mathf.Abs(over)); else high = Mathf.Max(high, Mathf.Abs(over - thick));
            }
            Check(S.Outline == null && low < 0.02f && high < 0.02f, "a slab lies on the hill and is as thick as before: " + Say(thick) + ", " + Say(low) + ", " + Say(high));
            yield return PointAway();
            yield return Look("15 a slab");

            S.Make(Kind.Floor);
            yield return Frames(3);
            S.Panel.Show(Page.Size);
            yield return Frames(3);
            Check(Says(string.Format(Text.MostOutline, 4)), "our own floor can be drawn too");
            yield return Click(Labeled(Text.DrawOutline));
            yield return Frames(3);
            foreach (Vector3 p in new Vector3[] { On(-9f, -1f), On(-7f, 6f), On(1f, 8f), On(-1.5f, 4.5f) }) yield return ClickAt(p);
            yield return Frames(3);
            Check(S.Outline == null && E.CanUndo == Text.StepOutline, "with four corners it is finished");
            yield return PointAway();
            yield return Look("16 a floor");
            yield return Clear();
        }

        private IEnumerator Others()
        {
            Put(Net, false, On(0f, 0f), Quaternion.identity);
            S.Panel.Show(Page.Size);
            yield return Frames(3);
            Check(Labeled(Text.DrawOutline) == null && Labeled(Text.Lay) != null, "a fence has no outline");
            Box(On(0f, 0f), new Vector3(2f, 2f, 2f));
            yield return Frames(3);
            Check(Labeled(Text.DrawOutline) == null, "and neither has a box");
            Box(On(0f, 0f), new Vector3(6f, 0.3f, 4f));
            yield return Frames(3);
            Check(Labeled(Text.DrawOutline) != null, "unless it is as low as a floor");
            Mod.Change(delegate(CS1ProceduralObjects.Settings s) { s.Turn(Function.Shape, false); });
            yield return Frames(5);
            Check(Labeled(Text.DrawOutline) == null, "it can be turned off in the settings");
            Mod.Change(delegate(CS1ProceduralObjects.Settings s) { s.Turn(Function.Shape, true); });
            yield return Frames(5);

            // A key for something else finishes it first.
            yield return Click(Labeled(Text.DrawOutline));
            yield return Frames(3);
            foreach (Vector3 p in new Vector3[] { On(-5f, -5f), On(4f, -6f), On(6f, 2f) }) yield return ClickAt(p);
            StoredObject floor = E.Main;
            yield return Hold(KeyCode.LeftControl, KeyCode.C);
            Check(S.Outline == null && Is(floor) && S.HasClip && E.CanUndo == Text.StepOutline, "the key that copies finishes the drawing first");
            // Shutting the panel puts it back.
            byte[] before = Now;
            yield return Click(Labeled(Text.DrawOutline));
            yield return Frames(3);
            foreach (Vector3 p in new Vector3[] { On(-3f, -5f), On(4f, -4f), On(6f, 2f) }) yield return ClickAt(p);
            Check(!Same(before, Now), "it is drawn once more");
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            yield return Frames(3);
            Check(S.Outline == null && Same(before, Now), "shutting the panel puts it back");
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            yield return Frames(3);
            yield return Clear();
        }

        private IEnumerator Saved()
        {
            yield return BeginWith(Round, -9f, 6f, 30f);
            foreach (Vector3 p in new Vector3[] { On(-6f, -5f), On(5f, -6f), On(7f, 3f), On(1f, 2.5f), On(0f, 9f), On(-6f, 7f) }) yield return ClickAt(p);
            yield return Key(KeyCode.Return);
            yield return Frames(3);
            byte[] now = Now;
            yield return Save();
            List<StoredObject> read = Record.ReadObjects(_stored[CityRecord.ObjectsName], new List<string>());
            Check(read.Count == 1 && Same(Record.WriteObjects(read), now) && read[0].Points.Length == 96, "it is saved with the city, and read again as it was");
            yield return Clear();
        }

        private IEnumerator Quick()
        {
            yield return BeginWith(Round, -9f, 6f, 0f);
            for (int i = 0; i < 26; i++)
            {
                float a = i * Mathf.PI * 2f / 26f;
                yield return ClickAt(On(7f * Mathf.Sin(a) + 1f, 6f * Mathf.Cos(a)));
            }
            Check(S.Outline != null && S.Outline.Clicked.Count == 26, "26 corners are clicked: " + (S.Outline == null ? 0 : S.Outline.Clicked.Count));
            yield return PointAt(On(-6f, 7f));
            yield return Look("17 many corners");
            System.Reflection.MethodInfo show = typeof(Studio).GetMethod("ShowOutline", Hidden);
            object[] still = { false };
            System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 50; i++) show.Invoke(S, still);
            float took = (float)w.Elapsed.TotalMilliseconds / 50f;
            Check(took < 6f, "each move of the mouse takes " + took.ToString("0.0") + " ms");
            yield return Frames(3);
            yield return Quiet();
            float costs = Costs(delegate { S.Tick(); });
            Check(costs == 0, "it makes no new memory while the mouse is still: " + costs + " bytes for each frame");
            yield return Key(KeyCode.Escape);
            yield return Frames(2);
        }
    }
}
