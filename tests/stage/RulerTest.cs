using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using ColossalFramework.UI;
using CS1ProceduralObjects;
using ICities;
using UnityEngine;
using Input = CS1ProceduralObjects.Input;

namespace Bench
{
    /// <summary>Measures in a small new city, and counts what is in it.</summary>
    public class RulerTest : HandTest
    {
        private static readonly Vector3 Middle = new Vector3(0f, 60f, 0f);
        private static readonly KeyCode[] None = new KeyCode[0], Ctrl = { KeyCode.LeftControl }, Alt = { KeyCode.LeftAlt };
        private readonly Dictionary<string, byte[]> _stored = new Dictionary<string, byte[]>();
        private GameCity _city;

        protected override IEnumerator Play()
        {
            Longest = 200f;
            Ground.Height = delegate { return Middle.y; };
            _city = GameCity.Under(Screen);
            MakeGround(Middle);
            Dictionary<string, Packages.Thing> things = new Dictionary<string, Packages.Thing>();
            foreach (string city in new string[] { "Coop-Bird", "Haneda29" }) foreach (Packages.Thing t in new Packages(Land, Setup[3] + "/bin/bench/" + city + ".assets.bin").Things) things[t.Name] = t;
            Packages.Thing pot = things["1179245434.Planter (large)_Data"], shed = things["1107052193.R69 Airport Hangar_Data"], slab = things["1258125733.R69 Ploppable Grass Square16_Data"], paint = things["775511559.Hatched Marking 01 - part 2_Data"];
            PropInfo planter = _city.Prop(pot.Name, pot.Mesh, pot.Material, false, 1f, 1f);
            BuildingInfo hangar = _city.House(shed.Name, shed.Mesh, shed.Material, 4, 4);
            _city.Prop(slab.Name, slab.Mesh, slab.Material, false, 1f, 1f);
            _city.Prop(paint.Name, paint.Mesh, paint.Material, true, 1f, 1f);
            yield return Open(_stored, LoadMode.NewGame, "Small town");
            View();
            yield return PointAway();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);

            yield return Lines();
            yield return Corners(planter, hangar);
            yield return Between();
            yield return Numbers(slab.Name, paint.Name);
            yield return Leave();
        }

        private void View() { Look(Middle + new Vector3(0f, 16f, -26f), Middle); }

        /// <summary>What stands at the right end of a line on the panel.</summary>
        private string Value(string name)
        {
            UIButton line = Find<UIButton>(Root, delegate(UIButton b) { return b.text == UiKit.Airy(name); });
            return line == null ? null : Find<UILabel>(line, delegate { return true; }).text;
        }

        /// <summary>The numbers over the city, but not the one beside the mouse.</summary>
        private List<string> Tags()
        {
            List<string> all = new List<string>();
            foreach (UIPanel p in UnityEngine.Object.FindObjectsOfType<UIPanel>()) if (p.name == Panel.RootName + "Tag" && p.isVisible) all.Add(p.GetComponentInChildren<UILabel>().text);
            all.Sort(StringComparer.Ordinal);
            return all;
        }

        private string Beside { get { UIComponent c = UIView.Find(Panel.RootName + "Beside"); return c == null || !c.isVisible ? null : c.GetComponentInChildren<UILabel>().text; } }

        private UIButton Measure { get { return Find<UIButton>(Root, delegate(UIButton b) { return b.text == Text.Measure; }); } }

        private IEnumerator Lines()
        {
            yield return Look("1 the start page");
            yield return Click(Measure);
            yield return PointAway();
            Check(S.Ruler != null && Says(Text.Measuring) && Value(Text.Distance) == Text.NotMeasured && Measure == null, "a click on the start page begins to measure");
            yield return Look("2 nothing measured yet");
            yield return ClickAt(Middle + new Vector3(-4f, 0f, 0f));
            Check(S.Ruler.Places.Count == 1 && Beside == null, "the first click is where the line begins");
            yield return PointAt(Middle + new Vector3(2f, 0f, 0f));
            Check(Beside == "6.00 m" && Value(Text.Distance) == "6.00 m" && Value(Text.OnMap) == "6.00 m" && Value(Text.HigherUp) == "0.00 m" && Value(Text.AngleBetween) == Text.NotMeasured, "the line follows the mouse, and its length is beside it: " + Beside);
            yield return Look("3 a line on the way");
            yield return ClickAt(Middle + new Vector3(2f, 0f, 0f));
            yield return PointAt(Middle + new Vector3(2f, 0f, 5f));
            Check(Beside == null && S.Ruler.Places.Count == 2 && Value(Text.Distance) == "6.00 m" && string.Join(" ", Tags().ToArray()) == "6.00 m", "a second click ends it, and its length stays there: " + string.Join(" ", Tags().ToArray()));
            // With Ctrl it goes on from there.
            Input.Keys = Ctrl;
            yield return PointAt(Middle + new Vector3(2f, 0f, 4.5f));
            Check(Beside == "4.50 m" && Value(Text.AngleBetween) == "90.0\u00B0" && Value(Text.AllLines) == "10.50 m", "with Ctrl it goes on, and there is an angle: " + Value(Text.AngleBetween) + " " + Value(Text.AllLines));
            yield return ClickAt(Middle + new Vector3(2f, 0f, 4.5f));
            Input.Keys = None;
            yield return PointAway();
            yield return Look("4 two lines and an angle");
            Check(string.Join(" ", Tags().ToArray()) == "4.50 m 6.00 m 90.0\u00B0" && Value(Text.AngleBetween) == "90.0\u00B0", "all numbers stand in the city: " + string.Join(" ", Tags().ToArray()));
            // The right button takes one place back at a time.
            yield return PointAt(Middle + new Vector3(6f, 0f, -5f));
            yield return RightClick();
            Check(S.Ruler.Places.Count == 2 && Value(Text.AngleBetween) == Text.NotMeasured, "the right button takes the last place back");
            yield return ClickAt(Middle + new Vector3(6f, 0f, -5f));
            Check(S.Ruler.Places.Count == 1 && Tags().Count == 0, "without Ctrl a click begins a new line");
            yield return RightClick();
            Check(S.Ruler != null && S.Ruler.Places.Count == 0, "that is taken back too");
            yield return RightClick();
            yield return Frames(2);
            Check(S.Ruler == null && Measure != null, "and once more ends it");
            // Escape ends it at once, and Clear leaves nothing.
            yield return Click(Measure);
            yield return ClickAt(Middle + new Vector3(-4f, 0f, 0f));
            yield return ClickAt(Middle + new Vector3(4f, 0f, 0f));
            Check(Tags().Count == 1, "there is a line again");
            yield return Click(Find<UIButton>(Root, delegate(UIButton b) { return b.text == Text.Clear; }));
            yield return Frames(2);
            Check(S.Ruler.Places.Count == 0 && Tags().Count == 0, "Clear takes the lines away");
            yield return Key(KeyCode.Escape);
            yield return Frames(2);
            Check(S.IsOpen && S.Ruler == null, "Escape stops measuring, and the panel stays open");
            // Other units, and a key for it.
            Mod.Change(delegate(CS1ProceduralObjects.Settings s) { s.Lengths = CS1ProceduralObjects.Units.Feet; s.Radians = true; Keys.Set(s, Command.Measure, new Press(KeyCode.U, false, false, false)); });
            yield return Frames(3);
            yield return Key(KeyCode.U);
            yield return Frames(2);
            Check(S.Ruler != null, "a key begins to measure");
            yield return ClickAt(Middle + new Vector3(-3.048f, 0f, 0f));
            yield return PointAt(Middle + new Vector3(3.048f, 0f, 0f));
            Check(Beside == "20.00 ft", "it measures in feet: " + Beside);
            Check(Value(Text.Steep) == "0.000 rad", "and in radians: " + Value(Text.Steep));
            yield return Key(KeyCode.U);
            yield return Frames(2);
            Check(S.Ruler == null && Beside == null, "the key ends it too");
            Mod.Change(delegate(CS1ProceduralObjects.Settings s) { s.Lengths = CS1ProceduralObjects.Units.Meters; s.Radians = false; s.Turn(Function.Measure, false); });
            yield return Frames(3);
            Check(Measure == null, "it can be turned off");
            yield return Key(KeyCode.U);
            Check(S.Ruler == null, "then the key does nothing");
            Mod.Change(delegate(CS1ProceduralObjects.Settings s) { s.Turn(Function.Measure, true); });
            yield return Frames(3);
        }

        private IEnumerator RightClick()
        {
            yield return Quiet();
            float costs = Costs(delegate { S.Tick(); });
            Check(costs == 0f, "it makes no new memory while the mouse is still: " + costs + " bytes for each frame");
            Input.RightDown = true;
            yield return Frames(2);
            Input.RightDown = false;
            yield return Frames(2);
        }

        // Corners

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
            return E.Main;
        }

        /// <summary>A place a few pixels beside where another one is seen.</summary>
        private IEnumerator PointBeside(Vector3 place, float right, float up)
        {
            float scale = Overlay.Scale;
            Input.mousePosition = Land.Camera.WorldToScreenPoint(place) + new Vector3(right * scale, up * scale, 0f);
            return Frames(3);
        }

        private IEnumerator Corners(PropInfo planter, BuildingInfo hangar)
        {
            StoredObject box = Box(-4f, 0f, 20f, 3f, 2f, 3f);
            yield return Frames(3);
            Handles.Box b = S.BoxOf(box);
            // The highest corner nearest to the player, and the one that is hidden behind the box.
            Vector3 front = b.Corner(2), hidden = b.Corner(4);
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = b.Corner(i);
                if (c.y > b.Middle.y && c.z < front.z) front = c;
                if (c.y < b.Middle.y && c.z > hidden.z) hidden = c;
            }
            S.StartMeasuring();
            yield return PointBeside(front, 4f, -4f);
            Check(S.Ruler.IsCorner && Near(S.Ruler.Mouse.Value, front, 0.001f), "the mouse is drawn to a corner that it is close to: " + S.Ruler.Mouse + " and " + front);
            yield return Look("5 at a corner");
            yield return PointBeside(front, -5f, 6f);
            Check(S.Ruler.IsCorner && Near(S.Ruler.Mouse.Value, front, 0.001f), "also from outside the thing");
            Input.Keys = Alt;
            yield return Frames(2);
            Check(!S.Ruler.IsCorner && !Near(S.Ruler.Mouse.Value, front, 0.05f), "with Alt it is not");
            Input.Keys = None;
            yield return PointBeside(hidden, 0f, 0f);
            Check(!(S.Ruler.IsCorner && Near(S.Ruler.Mouse.Value, hidden, 0.01f)), "a corner behind something does not count");
            yield return PointBeside(b.Middle + Vector3.up * b.Half.y, 0f, 0f);
            Check(!S.Ruler.IsCorner && Mathf.Abs(S.Ruler.Mouse.Value.y - Middle.y - 2f) < 0.01f, "in the middle of a side it is the place itself: " + S.Ruler.Mouse);
            // From the ground to the top.
            yield return ClickAt(Middle + new Vector3(0f, 0f, -6f));
            yield return PointBeside(front, 3f, -3f);
            yield return Press(true);
            yield return Press(false);
            yield return PointAway();
            Vector3 way = front - (Middle + new Vector3(0f, 0f, -6f));
            Check(Near(S.Ruler.Places[1], front, 0.001f) && Value(Text.HigherUp) == "+2.00 m" && Mathf.Abs(S.Ruler.Length - way.magnitude) < 0.02f, "a click there takes the corner: " + Value(Text.Distance) + " " + Value(Text.HigherUp) + " " + Value(Text.Steep));
            Check(Mathf.Abs(S.Ruler.Slope - Mathf.Atan2(2f, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg) < 0.1f, "and tells how steep it is: " + S.Ruler.Slope);
            yield return Look("6 up to a corner");
            S.StopMeasuring();

            // Things of the game.
            ushort pot = _city.Put(planter, Middle + new Vector3(4f, 0f, 0f), 30f), house = _city.Put(hangar, Middle + new Vector3(0f, 0f, 70f), 0f, 0);
            yield return Frames(3);
            S.StartMeasuring();
            Vector3 top = Highest(Drawing.Solid(S.Drawing.Catalog.Find(planter.name, false)), Middle + new Vector3(4f, 0f, 0f), 30f);
            yield return PointBeside(top, 2f, -5f);
            Check(S.Ruler.IsCorner && Near(S.Ruler.Mouse.Value, top, 0.3f), "a prop of the game has corners too: " + S.Ruler.Mouse + " and " + top);
            yield return Look("7 at a prop of the game");
            Look(Middle + new Vector3(0f, 40f, -40f), Middle + new Vector3(0f, 0f, 60f));
            yield return Frames(2);
            // The one to the right, because the panel lies over the other.
            Vector3 roof = Highest(Drawing.Solid(S.Drawing.Catalog.Find(hangar.name, true)), Middle + new Vector3(0f, 0f, 70f), 0f);
            roof.x = -roof.x;
            yield return PointBeside(roof, 0f, -4f);
            Check(S.Ruler.IsCorner && S.Ruler.Mouse.Value.y > Middle.y + 3f, "and so has a building: " + S.Ruler.Mouse + " and " + roof);
            yield return Look("8 at a building of the game");
            Stopwatch time = Stopwatch.StartNew();
            Ray line = Land.Camera.ScreenPointToRay(Input.mousePosition);
            for (int i = 0; i < 50; i++) { bool corner = true; S.PlaceOf(line, ref corner); }
            Note("Finding the corner takes " + (time.Elapsed.TotalMilliseconds / 50).ToString("0.00") + " ms at a building.");
            S.StopMeasuring();
            View();
            Check(_city.Has(pot) && _city.HasHouse(house), "measuring changes nothing in the city");
            while (E.CanUndo != null) E.Undo();
            yield return Frames(2);
        }

        /// <summary>The highest point of a shape that is nearest to the player.</summary>
        private static Vector3 Highest(Form form, Vector3 place, float degrees)
        {
            Vector3 best = new Vector3(0f, float.MinValue, 0f);
            foreach (Vector3 p in form.Points)
            {
                Vector3 at = place + Quaternion.AngleAxis(-degrees, Vector3.up) * p;
                if (at.y > best.y + 0.01f || at.y > best.y - 0.01f && at.z < best.z) best = at;
            }
            return best;
        }

        // Between two things

        private IEnumerator Between()
        {
            StoredObject a = Box(-3f, 0f, 0f, 1f, 2f, 1f), b = Box(3f, 0f, 0f, 1f, 2f, 1f);
            E.Choose(new List<StoredObject> { a, b });
            S.Panel.Show(Page.Chosen);
            yield return Frames(3);
            Check(Value(Text.BetweenThem) == "6.00 m", "the page behind the card tells how far two things are apart: " + Value(Text.BetweenThem));
            yield return Look("9 between two things");
            E.Choose(a);
            yield return Frames(3);
            Check(Value(Text.BetweenThem) == null, "with one thing there is nothing to tell");
            S.StartMeasuring();
            yield return Frames(3);
            Check(E.Main == null && S.Ruler != null, "measuring lets go of what is chosen");
            E.Undo();
            E.Redo();
            yield return Frames(3);
            Check(E.Main == null || S.Ruler == null, "and choosing something ends it");
            if (S.Ruler != null) S.StopMeasuring();
            while (E.CanUndo != null) E.Undo();
            yield return Frames(2);
        }

        // Counting

        private IEnumerator Numbers(string slab, string paint)
        {
            StoredObject one = Box(-3f, 0f, 0f, 1f, 2f, 1f), two = Box(3f, 0f, 0f, 1f, 2f, 1f);
            E.Choose(new List<StoredObject> { one, two });
            S.MakeGroup();
            foreach (string name in new string[] { slab, paint, paint })
            {
                Asset asset = S.Drawing.Catalog.Find(name, false);
                E.Put(Text.StepMake, new StoredObject[] { Standing.Make(Mod.Settings, asset, Middle + new Vector3(0f, 0f, 10f), Quaternion.identity, 1f, asset.Material.color) }, null);
            }
            E.Choose();
            yield return Frames(3);
            Check(Value(Text.Objects) == "5" && Value(Text.Groups) == null, "the start page tells how many objects there are");
            yield return Click(Find<UIButton>(Root, delegate(UIButton b) { return b.text == Text.Objects; }));
            yield return Frames(3);
            Check(Value(Text.Sorts[4]) == "2" && Value(Text.Sorts[2]) == "2" && Value(Text.Sorts[3]) == "1" && Value(Text.Sorts[0]) == null && Value(Text.Groups) == "1" && Value(Text.Reshaped) == "4", "a click counts them by kind: " + Value(Text.Reshaped));
            yield return PointAway();
            yield return Look("10 the numbers of the city");
            // With as much on the page as there can be.
            E.Choose(one);
            for (int i = 0; i < 9; i++) S.NewLayer();
            E.Choose();
            yield return Frames(3);
            yield return Look("11 the numbers and many layers");
            Vector3[] corners = Root.GetCorners();
            float low = Screen.Camera.WorldToScreenPoint(corners[3]).y, high = Screen.Camera.WorldToScreenPoint(corners[0]).y;
            Check(Mathf.Min(low, high) >= 0f && Mathf.Max(low, high) <= Screen.Camera.pixelHeight, "the panel is not taller than the screen: " + Root.size.y);
            yield return Click(Find<UIButton>(Root, delegate(UIButton b) { return b.text == Text.Sorts[2]; }));
            yield return Frames(3);
            Check(E.Chosen.Count == 2 && E.Chosen[0].Asset == paint && E.Chosen[1].Asset == paint, "a click on a kind chooses all of them: " + E.Chosen.Count);
            E.Choose();
            yield return Frames(3);
            yield return Click(Find<UIButton>(Root, delegate(UIButton b) { return b.text == Text.Objects; }));
            yield return Frames(3);
            Check(Value(Text.Sorts[2]) == null, "another click folds them away");
        }
    }
}
