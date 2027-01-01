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
    /// <summary>The colors and pictures of many things at once.</summary>
    public class LooksTest : HandTest
    {
        private const int Red = 0xFF0000, Blue = 0x0000FF;
        private static readonly Vector3 Middle = new Vector3(0f, 60f, 0f);
        private readonly Dictionary<string, byte[]> _stored = new Dictionary<string, byte[]>();
        private readonly List<StoredObject> _boxes = new List<StoredObject>(), _pots = new List<StoredObject>();
        private static readonly Color[] PotColors = { new Color(0.8f, 0.2f, 0.2f), new Color(0.2f, 0.6f, 0.2f), new Color(0.2f, 0.4f, 0.8f), new Color(0.2f, 0.6f, 0.2f) };

        private byte[] Now { get { return Record.WriteObjects(City.Record.Objects); } }

        protected override IEnumerator Play()
        {
            Longest = 250f;
            Ground.Height = delegate { return Middle.y; };
            GameCity city = GameCity.Under(Screen);
            MakeGround(Middle);
            Dictionary<string, Packages.Thing> things = new Dictionary<string, Packages.Thing>();
            foreach (string from in new string[] { "Coop-Bird", "Haneda29" }) foreach (Packages.Thing t in new Packages(Land, Setup[3] + "/bin/bench/" + from + ".assets.bin").Things) things[t.Name] = t;
            Packages.Thing pot = things["1179245434.Planter (large)_Data"];
            city.Prop(pot.Name, pot.Mesh, pot.Material, false, 1f, 1f, PotColors).m_useColorVariations = true;
            yield return Open(_stored, LoadMode.NewGame, "Small town");
            GivePictures();
            Look(Middle + new Vector3(0f, 14f, -20f), Middle);
            yield return PointAway();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            foreach (float x in new float[] { 6f, -6f, -4f, 0f, 2f }) _boxes.Add(Box(x, 0f, 1f));
            for (int i = 0; i < 6; i++) _pots.Add(Pot(pot.Name, -7f + 3f * i, -5f));

            yield return OneColor();
            yield return TwoColors();
            yield return Ends();
            yield return Mixed();
            yield return Pictures();

            while (E.CanUndo != null) E.Undo();
            yield return Frames(3);
            Check(City.Record.Objects.Count == 0, "everything can be taken back: " + City.Record.Objects.Count);
            yield return Leave();
        }

        private StoredObject Box(float x, float y, float size)
        {
            S.Make(Kind.Box);
            E.Do(Text.StepSize, delegate(StoredObject o)
            {
                Vector3 now = S.Drawing.BoxOf(o).size;
                Sizing.Stretch(o, S.Drawing.AssetOf(o), new Vector3(size / now.x, size / now.y, size / now.z), Vector3.zero);
                o.Position = new float[] { Middle.x + x, Middle.y, Middle.z };
                o.Rotation = new float[] { 0f, 0f, 0f, 1f };
            });
            E.End();
            S.PutOnGround();
            E.Do(Text.StepMove, delegate(StoredObject o) { o.Position = new float[] { o.Position[0], o.Position[1] + y, o.Position[2] }; });
            E.End();
            return E.Main;
        }

        private StoredObject Pot(string name, float x, float z)
        {
            Asset asset = S.Drawing.Catalog.Find(name, false);
            E.Put(Text.StepMake, new StoredObject[] { Standing.Make(asset, Middle + new Vector3(x, 0f, z), Quaternion.identity, 1f, asset.Material.color) }, null);
            return E.Main;
        }

        private UITextField Hex { get { return Find<UITextField>(Root, delegate(UITextField f) { return f.maxLength == 7; }); } }

        private IEnumerator Write(string color)
        {
            yield return Click(Hex);
            Hex.text = color;
            yield return Key(KeyCode.Return);
            yield return Frames(3);
        }

        private int[] Colors(IList<StoredObject> of) { return new List<StoredObject>(of).ConvertAll<int>(S.ColorOf).ToArray(); }
        private static string Words(int[] colors) { return string.Join(" ", Array.ConvertAll<int, string>(colors, Shade.Write)); }

        /// <summary>The number of steps that can be taken back.</summary>
        private int Steps
        {
            get
            {
                int n = 0;
                while (E.CanUndo != null) { E.Undo(); n++; }
                for (int i = 0; i < n; i++) E.Redo();
                return n;
            }
        }

        private IEnumerator OneColor()
        {
            E.Choose(_boxes[0]);
            S.Panel.Show(Page.Color);
            yield return Frames(3);
            Check(!Says(Text.Colorings[1]) && Labeled(Text.Colorings[1]) == null, "one thing has one color");
            Check(Labeled(Text.OwnColors) == null, "a box has no colors of an asset");
            yield return Write("8A5C2E");
            Check(S.ColorOf(_boxes[0]) == 0x8A5C2E && E.CanUndo == Text.StepColor, "a color can be written");
            E.Undo();
            E.Choose(_pots[0]);
            yield return Frames(3);
            Check(Hex.text == "", "without a color of its own the field is empty");
            Check(Labeled(Text.OwnColors) != null && Labeled(Text.MixColors) == null, "the asset's own colors are shown");
            Check(Studio.ColorsOf(_pots[0]).Length == 3, "each only once: " + Studio.ColorsOf(_pots[0]).Length);
            yield return Look("1 colors of an asset");
            UIComponent line = Labeled(Text.OwnColors).parent;
            yield return Click(Find<UIButton>(line, delegate(UIButton b) { return b.width < 40f * UiKit.Shared.Scale && b.relativePosition.x > 30f * UiKit.Shared.Scale; }));
            Check(S.ColorOf(_pots[0]) == Studio.ColorsOf(_pots[0])[1], "a click gives it one of them: " + Shade.Write(S.ColorOf(_pots[0])));
            E.Undo();
        }

        private IEnumerator TwoColors()
        {
            E.Choose(_boxes.ToArray());
            yield return Frames(3);
            byte[] before = Now;
            yield return Click(Labeled(Text.Colorings[1]));
            yield return Frames(3);
            Check(Same(before, Now), "nothing is different before a color has been chosen");
            Check(Handles.Ends != null && S.FadeNow.First == _boxes[1] && S.FadeNow.Last == _boxes[0], "it goes from the one at the left to the one at the right");
            int plain = S.ColorOf(_boxes[0]);
            yield return Write("FF0000");
            Check(S.ColorOf(_boxes[1]) == Red && S.ColorOf(_boxes[0]) == plain, "the first one gets the color, and the last one keeps its own: " + Words(Colors(_boxes)));
            Check(S.ColorOf(_boxes[3]) == Shade.Mix(Red, plain, 0.5f), "the one in the middle gets half of each: " + Shade.Write(S.ColorOf(_boxes[3])));
            yield return Click(EndButton(1));
            yield return Write("0000FF");
            Check(S.ColorOf(_boxes[1]) == Red && S.ColorOf(_boxes[0]) == Blue && S.ColorOf(_boxes[3]) == Shade.Mix(Red, Blue, 0.5f), "then the other end: " + Words(Colors(_boxes)));
            yield return Look("2 from one to another");
            E.Undo();
            E.Undo();
            Check(Same(before, Now), "that was two steps");
            E.Redo();
            E.Redo();

            // A slider is one step, however far it is dragged.
            yield return Frames(2);
            int[] were = Colors(_boxes);
            yield return Wheel(Labeled(Text.Hue).parent, 3);
            yield return Wait(1f);
            Check(S.ColorOf(_boxes[0]) != Blue && S.ColorOf(_boxes[1]) == Red, "a slider changes the end that is chosen: " + Words(Colors(_boxes)));
            E.Undo();
            Check(Words(Colors(_boxes)) == Words(were), "in one step");
            yield return Frames(3);
            yield return Click(Labeled(Text.SwapEnds));
            yield return Frames(3);
            Check(S.ColorOf(_boxes[1]) == Blue && S.ColorOf(_boxes[0]) == Red && S.ColorOf(_boxes[2]) == Shade.Mix(Blue, Red, 1f / 6f), "the two colors can change places: " + Words(Colors(_boxes)));
            E.Undo();
            yield return Frames(3);
        }

        /// <summary>The small color at one end of the band.</summary>
        private UIButton EndButton(int end)
        {
            UISprite band = Find<UISprite>(Root, delegate(UISprite s) { return s.spriteName == "cell " + (4 + 4 * PictureGrid.Columns); });
            UIButton found = null;
            foreach (UIComponent c in band.parent.components)
            {
                UIButton b = c as UIButton;
                if (b != null && (found == null || (b.relativePosition.x > found.relativePosition.x) == (end == 1))) found = b;
            }
            return found;
        }

        private IEnumerator Wheel(UIComponent over, int turns)
        {
            yield return Point(over);
            for (int i = 0; i < Math.Abs(turns); i++) { yield return Wheel(turns > 0 ? 1f : -1f); }
        }

        private Vector3 MiddleOf(StoredObject o) { return S.BoxOf(o).Middle; }

        // The two ends in the city

        private IEnumerator Ends()
        {
            byte[] before = Now;
            int steps = Steps;
            yield return PointAt(MiddleOf(_boxes[0]));
            Check(Handles.Hovered == Handles.End + 1 && Says(Text.PullEnd), "one can point at the end");
            S.Panel.EndNow = 0;
            yield return ClickAt(MiddleOf(_boxes[0]));
            yield return Frames(3);
            Check(S.Panel.EndNow == 1 && Same(before, Now) && Steps == steps && E.Chosen.Count == 5, "a click chooses that end, and changes nothing else");
            yield return Pull(MiddleOf(_boxes[0]), MiddleOf(_boxes[4]) + new Vector3(0.2f, 0f, 0.2f), false);
            yield return Frames(3);
            Check(S.FadeNow.Last == _boxes[4] && S.ColorOf(_boxes[4]) == Blue && S.ColorOf(_boxes[0]) == Blue && S.ColorOf(_boxes[2]) == Shade.Mix(Red, Blue, 0.25f), "it can be dragged to another one: " + Words(Colors(_boxes)));
            Check(Steps == steps + 1, "that is one step");
            yield return Look("3 a shorter way");
            yield return Write("00FF00");
            Check(S.ColorOf(_boxes[4]) == 0x00FF00 && S.ColorOf(_boxes[0]) == 0x00FF00 && S.ColorOf(_boxes[1]) == Red, "and gets another color where it is now: " + Words(Colors(_boxes)));
            E.Undo();
            E.Undo();
            yield return Frames(3);
            Check(Same(before, Now) && S.FadeNow.Last == _boxes[0], "Undo puts the end back too");

            yield return PointAt(MiddleOf(_boxes[1]));
            yield return Press(true);
            yield return PointAt(MiddleOf(_boxes[3]));
            Check(S.FadeNow.First == _boxes[3], "the other end follows the mouse");
            yield return Key(KeyCode.Escape);
            yield return Frames(2);
            Check(Same(before, Now) && S.FadeNow.First == _boxes[1], "Escape puts it back");
            yield return Press(false);
            yield return Frames(2);
            Check(Same(before, Now) && E.Chosen.Count == 5, "and it stays there");

            // Something else is chosen: one color again.
            E.Choose(_boxes[0]);
            yield return Frames(3);
            Check(Handles.Ends == null, "one thing has no ends");
            E.Choose(_boxes.ToArray());
            S.Panel.Show(Page.Move);
            yield return Frames(3);
            S.Panel.Show(Page.Color);
            yield return Frames(3);
            Check(Handles.Ends != null, "someone who comes back to it goes on with it");
            yield return Click(Labeled(Text.Colorings[0]));
            yield return Frames(3);
            Check(Handles.Ends == null && Same(before, Now), "back to one color, and nothing is different yet");
            yield return Click(Labeled(Text.AssetColor));
            Check(_boxes.TrueForAll(delegate(StoredObject o) { return o.Color == null; }), "all of them can get the color of the asset");

            // One on top of the other: from the top and down.
            StoredObject high = Box(2f, 3f, 1f);
            E.Choose(high, _boxes[4]);
            yield return Frames(3);
            Check(S.FadeNow.First == high, "of two on top of each other the upper one is the first");
        }

        private IEnumerator Mixed()
        {
            E.Choose(_pots.ToArray());
            S.Panel.Show(Page.Color);
            yield return Frames(3);
            bool many = false;
            for (int i = 0; i < 5; i++)
            {
                yield return Click(Labeled(Text.MixColors));
                int[] of = Studio.ColorsOf(_pots[0]);
                List<int> seen = new List<int>();
                foreach (int c in Colors(_pots)) { Check(Array.IndexOf(of, c) >= 0, "a color of the asset: " + Shade.Write(c)); if (!seen.Contains(c)) seen.Add(c); }
                many |= seen.Count > 1;
            }
            Check(many, "they do not get the same one");
            yield return Look("4 mixed colors");
            for (int i = 0; i < 5; i++) E.Undo();
        }

        // One picture each

        private IEnumerator Pictures()
        {
            E.Choose(_boxes.ToArray());
            S.Panel.Show(Page.Picture);
            yield return Frames(5);
            yield return Click(Labeled(Text.Picturings[1]));
            yield return Frames(3);
            byte[] before = Now;
            List<PictureFile> all = new List<PictureFile>(Library.Index.Pictures);
            // They are read one by one.
            yield return Wait(2f);
            yield return Click(Tile(2));
            yield return Wait(1.5f);
            string[] want = new string[5], got = new string[5];
            int[] order = { 1, 2, 3, 4, 0 };
            for (int i = 0; i < 5; i++) { want[i] = all[1 + i].Name; got[i] = _boxes[order[i]].Picture; }
            Check(string.Join(",", want) == string.Join(",", got), "each gets a picture, from the left: " + string.Join(", ", got));
            yield return Look("5 one picture each");
            E.Undo();
            Check(Same(before, Now), "in one step");
            Look(Middle + new Vector3(0f, 14f, 20f), Middle);
            yield return Frames(3);
            Check(S.InOrder()[0] == _boxes[0] && S.InOrder()[4] == _boxes[1], "seen from the other side they begin at the other end");

            // A wall of them.
            List<StoredObject> wall = new List<StoredObject>();
            foreach (float y in new float[] { 0f, 1.5f, 3f }) foreach (float x in new float[] { 1.5f, 0f, -1.5f }) wall.Add(Box(x, y, 1f));
            Look(Middle + new Vector3(2f, 4f, -9f), Middle + Vector3.up * 2f);
            yield return Frames(3);
            E.Choose(wall.ToArray());
            S.Panel.Show(Page.Picture);
            yield return Frames(3);
            yield return Click(Labeled(Text.Picturings[1]));
            List<StoredObject> lines = S.InOrder();
            string numbers = "";
            foreach (StoredObject o in lines) numbers += wall.IndexOf(o) + " ";
            Check(numbers == "8 7 6 5 4 3 2 1 0 ", "a wall is counted line by line from the top: " + numbers);
            yield return Frames(3);
            yield return Click(Tile(1));
            yield return Wait(1.5f);
            yield return Look("6 a wall of pictures");
            yield return Click(Labeled(Text.Picturings[0]));
            yield return Click(Tile(3));
            yield return Frames(3);
            Check(wall.TrueForAll(delegate(StoredObject o) { return o.Picture == all[2].Name; }), "and all can get the same one");
        }

        /// <summary>A small picture in the grid. The first one is the asset's own.</summary>
        private UIComponent Tile(int number)
        {
            UISprite s = Find<UISprite>(Root, delegate(UISprite x) { return x.spriteName == "cell " + (4 + number); });
            return s.parent;
        }
    }
}
