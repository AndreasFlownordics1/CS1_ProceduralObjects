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
    /// <summary>The panel with everything the player can choose in the settings. All of it can be changed while the panel is open.</summary>
    public class SettingsTest : HandTest
    {
        private static readonly Vector3 Middle = new Vector3(0f, 60f, 0f);
        private readonly Dictionary<string, byte[]> _stored = new Dictionary<string, byte[]>();

        private IEnumerator Change(Action<CS1ProceduralObjects.Settings> change)
        {
            Mod.Change(change);
            return Frames(4);
        }

        protected override IEnumerator Play()
        {
            Longest = 200f;
            Ground.Height = delegate { return Middle.y; };
            GameCity.Under(Screen);
            MakeGround(Middle);
            yield return Open(_stored, LoadMode.NewGame, "Small town");
            Look(Middle + new Vector3(0f, 16f, -26f), Middle);
            yield return PointAway();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            StoredObject one = Box(-3f), two = Box(3f);

            yield return Without(one);
            yield return OtherUnits(one, two);
            yield return OtherKeys(one);
            yield return Asking(one, two);
            yield return Looks(one);
            yield return Leave();
        }

        private StoredObject Box(float x)
        {
            S.Make(Kind.Box);
            E.Do(Text.StepSize, delegate(StoredObject o) { o.Position = new float[] { x, Middle.y, 0f }; });
            E.End();
            S.PutOnGround();
            return E.Main;
        }

        // Functions that are turned off

        private IEnumerator Without(StoredObject one)
        {
            string[] tools = Text.Tools;
            for (Function f = 0; (int)f < Text.FunctionNames.Length; f++)
            {
                Function off = f;
                yield return Change(delegate(CS1ProceduralObjects.Settings s) { s.Turn(off, false); });
                E.Choose(one);
                string bad = "";
                for (Page p = Page.Move; p <= Page.Chosen; p++)
                {
                    S.Panel.Show(p);
                    yield return Frames(2);
                    bad += TooLong(Root);
                    if ((int)f < tools.Length && (int)p == (int)f && S.Panel.Page == p) bad += "\n    the page " + p + " can still be opened";
                }
                S.Panel.Show(Page.Move);
                yield return Frames(3);
                // The page behind the card has buttons with some of the same words.
                if ((int)f < tools.Length && Labeled(tools[(int)f]) != null) bad += "\n    " + tools[(int)f] + " is still there";
                E.Choose();
                yield return Frames(3);
                bad += TooLong(Root);
                Check(bad == "", "without " + f + " everything else is there" + bad);
                if (f == Function.Move) { E.Choose(one); yield return Look("1 without a tool"); }
                yield return Change(delegate(CS1ProceduralObjects.Settings s) { s.Turn(off, true); });
            }
            E.Choose(one);
            S.Panel.Show(Page.Move);
            yield return Frames(3);
            Check(Labeled(Text.InRow) != null, "a row can be made");
            yield return Change(delegate(CS1ProceduralObjects.Settings s) { s.Turn(Function.Row, false); });
            Check(Labeled(Text.InRow) == null, "but not when that is turned off");
            yield return Change(delegate(CS1ProceduralObjects.Settings s) { for (Function f = 0; (int)f < Text.FunctionNames.Length; f++) s.Turn(f, false); });
            yield return Look("2 without everything");
            Check(S.Panel.Page == Page.Chosen && Labeled(tools[0]) == null, "without any tools only the page behind the card is left");
            Check(Says(Text.FromHere), "a box is made by this mod");
            Vector3 was = Editor.At(one);
            yield return Key(KeyCode.RightArrow);
            yield return Key(KeyCode.G, EventModifiers.Control);
            Check(Editor.At(one) == was && !one.InGroup, "and their keys do nothing");
            yield return Change(delegate(CS1ProceduralObjects.Settings s) { for (Function f = 0; (int)f < Text.FunctionNames.Length; f++) s.Turn(f, true); });
            E.Choose(one);
            S.Panel.Show(Page.Move);
            yield return Frames(3);
            Check(Labeled(tools[0]) != null && Labeled(tools[6]) != null, "all of it comes back");
        }

        // Units

        private IEnumerator OtherUnits(StoredObject one, StoredObject two)
        {
            float wide = S.Drawing.BoxOf(one).size.x;
            for (int unit = CS1ProceduralObjects.Units.Feet; unit <= CS1ProceduralObjects.Units.Yards; unit++)
            {
                int chosen = unit;
                yield return Change(delegate(CS1ProceduralObjects.Settings s) { s.Lengths = chosen; s.Radians = true; });
                E.Choose(new List<StoredObject> { one, two });
                string bad = "";
                for (Page p = Page.Move; p <= Page.Chosen; p++) { S.Panel.Show(p); yield return Frames(2); bad += TooLong(Root); }
                Check(bad == "", "all texts have room in other units" + bad);
                E.Choose(one);
                S.Panel.Show(Page.Size);
                yield return Frames(3);
                double each = unit == CS1ProceduralObjects.Units.Feet ? 0.3048 : 0.9144;
                yield return TypeIn(Text.WidthName, "10");
                Check(Mathf.Abs(S.Drawing.BoxOf(one).size.x - (float)(10 * each)) < 0.001f, "10 is counted in the unit of the player: " + S.Drawing.BoxOf(one).size.x);
                yield return TypeIn(Text.WidthName, "2 m");
                Check(Mathf.Abs(S.Drawing.BoxOf(one).size.x - 2f) < 0.001f, "and one can write another");
                if (unit == CS1ProceduralObjects.Units.Feet) yield return Look("3 in feet");
                E.Undo();
                E.Undo();
                yield return Frames(3);
                Check(Mathf.Abs(S.Drawing.BoxOf(one).size.x - wide) < 0.0001f, "both are taken back");
            }
            S.Panel.Show(Page.Turn);
            yield return Look("4 in radians");
            yield return Change(delegate(CS1ProceduralObjects.Settings s) { s.Lengths = CS1ProceduralObjects.Units.Meters; s.Radians = false; });
        }

        // Keys

        private IEnumerator OtherKeys(StoredObject one)
        {
            E.Choose(one);
            S.Panel.Show(Page.Move);
            yield return Frames(3);
            int before = City.Record.Objects.Count;
            yield return Change(delegate(CS1ProceduralObjects.Settings s) { Keys.Set(s, Command.Delete, new Press(KeyCode.K, false, false, false)); Keys.Set(s, Command.Upright, new Press(KeyCode.H, false, false, false)); });
            yield return Key(KeyCode.Delete);
            Check(City.Record.Objects.Count == before, "the old key does nothing more");
            yield return Key(KeyCode.K);
            yield return Frames(2);
            Check(City.Record.Objects.Count == before - 1, "the new one does");
            E.Undo();
            E.Choose(one);
            yield return Frames(3);
            yield return Point(Find<UIButton>(Root, delegate(UIButton b) { return b.normalFgSprite == UiKit.Delete; }));
            yield return Frames(2);
            Check(Says("K"), "and stands below the help of the button");
            yield return Look("5 another key");
            yield return PointAway();
            // The panel is opened with another key.
            yield return Change(delegate(CS1ProceduralObjects.Settings s) { Keys.Set(s, Command.Open, new Press(KeyCode.O, true, false, true)); });
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            Check(S.IsOpen, "the usual key does not close it any more");
            yield return Hold(KeyCode.LeftControl, KeyCode.LeftAlt, KeyCode.O);
            Check(!S.IsOpen, "the new one does");
            yield return Hold(KeyCode.LeftControl, KeyCode.LeftAlt, KeyCode.O);
            Check(S.IsOpen, "and opens it");
            yield return Change(delegate(CS1ProceduralObjects.Settings s) { s.Keys = new CS1ProceduralObjects.Settings.KeyOf[0]; });
        }

        // The question before something is deleted

        private IEnumerator Asking(StoredObject one, StoredObject two)
        {
            int before = City.Record.Objects.Count;
            yield return Change(delegate(CS1ProceduralObjects.Settings s) { s.AskFrom = 2; });
            E.Choose(new List<StoredObject> { one, two });
            yield return Frames(3);
            yield return Key(KeyCode.Delete);
            yield return Frames(3);
            Check(Window != null && Button(Text.DeleteYes) != null && City.Record.Objects.Count == before, "the player is asked first");
            string bad = Window == null ? "" : TooLong(Window);
            Check(bad == "", "the question has room" + bad);
            yield return Shoot("6 the question");
            yield return Key(KeyCode.Escape);
            yield return Frames(3);
            Check(Window == null && City.Record.Objects.Count == before && E.Chosen.Count == 2, "Escape keeps everything");
            yield return Key(KeyCode.Delete);
            yield return Frames(3);
            yield return Click(Button(Text.DeleteYes));
            yield return Frames(3);
            Check(Window == null && City.Record.Objects.Count == before - 2, "the button deletes both");
            E.Undo();
            yield return Frames(3);
            E.Choose(one);
            yield return Frames(3);
            yield return Key(KeyCode.Delete);
            yield return Frames(3);
            Check(Window == null && City.Record.Objects.Count == before - 1, "one alone is deleted without a question");
            E.Undo();
            yield return Change(delegate(CS1ProceduralObjects.Settings s) { s.AskFrom = 0; });
        }

        // How it looks

        private IEnumerator Looks(StoredObject one)
        {
            E.Choose(one);
            S.Panel.Show(Page.Move);
            yield return Frames(3);
            float high = Root.size.y, ring = Handles.RingSize(Overlay);
            yield return Change(delegate(CS1ProceduralObjects.Settings s) { s.ShowHelp = false; s.ArrowSize = 2f; s.ArrowStrength = 0.4f; });
            yield return Look("7 without help and with large arrows");
            Check(Root.size.y < high - 50f, "without the help the panel is not as tall: " + Root.size.y + " and " + high);
            Check(Mathf.Abs(Handles.RingSize(Overlay) - 2f * ring) < 0.01f, "the arrows are twice as large");
            // Something to tell comes up all the same.
            S.Say("Something has happened.");
            yield return Frames(3);
            Check(Says("Something has happened."), "the player is still told what happens");
            // The arrow can be taken where it is seen now.
            Vector3 was = Editor.At(one);
            yield return Pull(Tip(0), Tip(0) + new Vector3(2f, 0f, 0f), false);
            yield return Frames(3);
            Check(Mathf.Abs(Editor.At(one).x - was.x - 2f) < 0.1f && Mathf.Abs(Editor.At(one).z - was.z) < 0.001f, "and can be pulled: " + (Editor.At(one) - was));
            yield return Change(delegate(CS1ProceduralObjects.Settings s) { s.ShowHelp = true; s.ArrowSize = 1f; s.ArrowStrength = 1f; });
        }
    }
}
