using System;
using System.Collections;
using System.Collections.Generic;
using ColossalFramework.UI;
using CS1ProceduralObjects;
using ICities;
using UnityEngine;
using Input = CS1ProceduralObjects.Input;
using Movement = CS1ProceduralObjects.Movement;

namespace Bench
{
    /// <summary>Lets things move by themselves, with the panel and with the mouse in the city. Then the elevators of the largest old city run.</summary>
    public class MovesTest : HandTest
    {
        private static readonly Vector3 Middle = new Vector3(0f, 60f, 0f);
        private static readonly KeyCode[] None = new KeyCode[0];
        private Dictionary<string, byte[]> _stored = new Dictionary<string, byte[]>();

        protected override IEnumerator Play()
        {
            Longest = 280f;
            Ground.Height = delegate { return Middle.y; };
            GameCity.Under(Screen);
            MakeGround(Middle);
            yield return Open(_stored, LoadMode.NewGame, "Small town");
            View();
            yield return PointAway();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            StoredObject lift = Box(-4f), gate = Box(4f);
            yield return BackAndForth(lift);
            yield return Times(lift);
            yield return InTheCity(lift);
            yield return Turns(gate);
            yield return Group();
            yield return Again(lift, gate);
            yield return Leave();
            GameObject.Find("Ground").SetActive(false);
            yield return Elevators();
        }

        private void View() { Look(Middle + new Vector3(0f, 14f, -24f), Middle + new Vector3(0f, 3f, 0f)); }

        private StoredObject Box(float x)
        {
            S.Make(Kind.Box);
            E.Do(Text.StepSize, delegate(StoredObject o) { o.Position = new float[] { x, Middle.y, 0f }; });
            E.End();
            S.PutOnGround();
            return E.Main;
        }

        private string Value(string name)
        {
            UIButton line = Find<UIButton>(Root, delegate(UIButton b) { return b.text == UiKit.Airy(name); });
            return line == null ? null : Find<UILabel>(line, delegate { return true; }).text;
        }

        private UIComponent Choice(string word) { return Labeled(word); }

        /// <summary>Where an object is seen now.</summary>
        private Vector3 SeenAt(StoredObject o)
        {
            Vector3 at;
            Quaternion turn;
            S.Drawing.Find(o, out at, out turn);
            return at;
        }

        private Quaternion SeenTurned(StoredObject o)
        {
            Vector3 at;
            Quaternion turn;
            S.Drawing.Find(o, out at, out turn);
            return turn;
        }

        /// <summary>Lets time go by in the city.</summary>
        private IEnumerator Pass(float seconds)
        {
            SimulationManager.instance.m_simulationTimeDelta = seconds;
            yield return null;
            SimulationManager.instance.m_simulationTimeDelta = 0f;
            yield return Frames(2);
        }

        private static Vector3 Ends(StoredObject o, int end)
        {
            Movement m = Movement.Of(o);
            return Editor.At(o) + Editor.Facing(o) * (end == 0 ? m.A : m.B);
        }

        // Back and forth

        private IEnumerator BackAndForth(StoredObject lift)
        {
            E.Choose(lift);
            S.Panel.Show(Page.More);
            yield return Frames(3);
            Check(Value(Text.Moving) == Text.Movings[0], "it stands still at first: " + Value(Text.Moving));
            yield return Click(Labeled(Text.Moving));
            yield return PointAway();
            Check(Choice(Text.Movings[1]) != null && Labeled(Text.SeenWhen) == null && Labeled(Text.TimeEach) == null, "the line folds out, and the rest of the page makes room");
            yield return Look("1 stands still");
            Vector3 stored = Editor.At(lift);
            yield return Click(Choice(Text.Movings[1]));
            yield return PointAway();
            Movement m = Movement.Of(lift);
            Check(m != null && !m.Turns && m.A == Vector3.zero && m.B.y >= 1f && m.B.x == 0f && m.B.z == 0f, "one click lets it go up and down: " + (m == null ? "-" : m.B.ToString()));
            Check(Value(Text.Moving) == Text.Movings[1] && Handles.Stops != null && Handles.Stops.Length == 2 && Handles.StopNow == 1, "the line tells it, and the arrows are at the other end of its way");
            Check(Near(Handles.Stops[1] - Handles.Stops[0], m.B, 0.001f) && Handles.Ghosts[0].Count == 1 && Handles.Ghosts[1].Count == 1, "both ends are shown");
            // The player sees it move right away, also when the game is paused.
            float highest = 0f, lowest = 1000f;
            for (float until = Time.realtimeSinceStartup + 6f; Time.realtimeSinceStartup < until;)
            {
                yield return null;
                float up = SeenAt(lift).y - stored.y;
                highest = Mathf.Max(highest, up);
                lowest = Mathf.Min(lowest, up);
            }
            Check(highest > m.B.y - 0.01f && lowest < 0.01f && Editor.At(lift) == stored, "it is seen going from one end to the other, and is stored where it was: " + lowest + " to " + highest);
            yield return Look("2 back and forth");

            // The arrows pull the other end.
            Vector3 tip = Handles.Pivot + Vector3.up * Handles.RingSize(Overlay) * 0.9f;
            yield return PointAt(tip);
            Check(Handles.Hovered == 1 && Says(Text.PullStop), "the mouse is on the arrow, and the panel tells what it does");
            yield return Press(true);
            Vector3 a = Land.Camera.WorldToScreenPoint(tip), b = Land.Camera.WorldToScreenPoint(tip + Vector3.up * 3f);
            for (int i = 1; i <= 10; i++) { Input.mousePosition = Vector3.Lerp(a, b, i / 10f); yield return Frames(1); }
            yield return Frames(3);
            Check(Near(SeenAt(lift), Ends(lift, 1), 0.01f), "it stands at the end that is pulled: " + SeenAt(lift) + " and not " + Ends(lift, 1));
            yield return Shoot("3 the end is pulled");
            yield return Press(false);
            float higher = Movement.Of(lift).B.y - m.B.y;
            Check(Math.Abs(higher - 3f) < 0.15f && Editor.At(lift) == stored && Movement.Of(lift).A == Vector3.zero, "the other end is about three meters higher, and nothing else is different: " + higher);
            yield return Key(KeyCode.Z, EventModifiers.Control);
            yield return Frames(2);
            Check(Movement.Of(lift).B == m.B, "undo takes that back");
            yield return Key(KeyCode.Y, EventModifiers.Control);
            yield return Frames(2);
            Check(Math.Abs(Movement.Of(lift).B.y - m.B.y - higher) < 0.001f, "and redo does it again");

            // The dot goes along the ground.
            yield return PointAt(Handles.Pivot);
            Check(Handles.Hovered == Handles.Dot, "the dot is there too");
            yield return Pull(Handles.Pivot, Handles.Pivot + new Vector3(3f, 0f, 1f), false);
            Vector3 way = Ends(lift, 1) - stored;
            Check(Math.Abs(way.x - 3f) < 0.3f && Math.Abs(way.z - 1f) < 0.3f, "it can go in any direction: " + way);

            // The numbers.
            foreach (string name in new string[] { Text.Sideways, Text.Forward }) yield return TypeIn(name, "0");
            yield return TypeIn(Text.Up, "10");
            Check(Near(Movement.Of(lift).B, new Vector3(0f, 10f, 0f), 0.001f) && Near(S.WayNow, new Vector3(0f, 10f, 0f), 0.001f), "how far it goes can be typed: " + Movement.Of(lift).B);
            yield return TypeIn(Text.Up, "6");

            // A click on the dot at the first end gets the arrows there. When that end is moved, the thing goes along.
            yield return ClickAt(Handles.Stops[0]);
            Check(Handles.StopNow == 0 && Near(Handles.Pivot, Handles.Stops[0], 0.001f), "a click on the other dot gets the arrows there");
            Vector3 top = Ends(lift, 1);
            yield return Pull(Handles.Pivot + Handles.Axes * Vector3.right * Handles.RingSize(Overlay) * 0.9f, Handles.Pivot + Handles.Axes * Vector3.right * (Handles.RingSize(Overlay) * 0.9f + 2f), false);
            Check(Math.Abs(Vector3.Dot(Editor.At(lift) - stored, Handles.Axes * Vector3.right) - 2f) < 0.15f && Near(Ends(lift, 1), top, 0.001f) && Movement.Of(lift).A == Vector3.zero, "the first end is where the thing stands, and the other end stays: " + (Editor.At(lift) - stored));
            yield return Look("4 the first end");
            yield return Key(KeyCode.Z, EventModifiers.Control);
            yield return Frames(2);
            Check(Near(Editor.At(lift), stored, 0.0001f) && Near(Ends(lift, 1), top, 0.001f), "that is one step to take back");
            // The dot can be dragged at once.
            yield return Pull(Handles.Stops[1], Handles.Stops[1] + new Vector3(-2f, 0f, 0f), false);
            Check(Handles.StopNow == 1 && Math.Abs(Ends(lift, 1).x - stored.x + 2f) < 0.2f, "the other dot can be dragged at once: " + (Ends(lift, 1) - stored));
            yield return Key(KeyCode.Z, EventModifiers.Control);
            yield return Frames(2);
        }

        private IEnumerator Times(StoredObject lift)
        {
            Movement m = Movement.Of(lift);
            Check(Says(Text.TimeEach) && Says(Text.RestEach) && !Says(Text.TimeBack), "there is one time for both ways");
            yield return TypeIn(Text.TimeEach, "4");
            yield return TypeIn(Text.RestEach, "1");
            m = Movement.Of(lift);
            Check(m.There == 4f && m.Back == 4f && m.RestA == 1f && m.RestB == 1f, "and one rest for both ends");
            yield return Click(Labeled(Text.TwoTimes));
            yield return PointAway();
            Check(Says(Text.TimeThere) && Says(Text.TimeBack) && Says(Text.RestThere) && Says(Text.RestHere) && !Says(Text.TimeEach), "the player can choose a time for each");
            yield return TypeIn(Text.TimeBack, "8");
            yield return TypeIn(Text.RestThere, "2,5");
            m = Movement.Of(lift);
            Check(m.There == 4f && m.Back == 8f && m.RestA == 1f && m.RestB == 2.5f, "they are kept apart: " + m.There + " " + m.Back + " " + m.RestA + " " + m.RestB);
            yield return Click(Choice(Text.Speeds[0]));
            Check(Movement.Of(lift).Curve == Movement.Even, "it can be as fast all the way");
            yield return PointAway();
            yield return Look("5 two times");
            yield return Click(Labeled(Text.TwoTimes));
            yield return PointAway();
            m = Movement.Of(lift);
            Check(m.Back == 4f && m.RestB == 1f && Says(Text.TimeEach), "both ways take as long again");
            // It remembers how it moved.
            yield return Click(Choice(Text.Movings[0]));
            yield return PointAway();
            Check(Movement.Of(lift) == null && lift.Modules != null && Near(SeenAt(lift), Editor.At(lift), 0.0001f) && Handles.Stops == null, "it stands still where it is stored");
            yield return Click(Choice(Text.Movings[1]));
            yield return PointAway();
            Movement again = Movement.Of(lift);
            Check(again != null && again.Same(m), "and moves the same way again when it is told to");
        }

        /// <summary>It moves with the time of the city, and can be found there.</summary>
        private IEnumerator InTheCity(StoredObject lift)
        {
            Movement m = Movement.Of(lift);
            Vector3 stored = Editor.At(lift);
            E.Choose();
            yield return Frames(3);
            Vector3 first = SeenAt(lift);
            yield return Frames(10);
            Check(SeenAt(lift) == first, "it stands still while the game is paused");
            // To the start of a round.
            yield return Pass(100f * m.Round);
            Check(Near(SeenAt(lift), stored, 0.01f), "its first round begins where it is stored: " + (SeenAt(lift) - stored));
            yield return Pass(1f + 2f);
            Check(Near(SeenAt(lift), stored + m.B / 2f, 0.01f), "after its rest and half of the time it is halfway: " + (SeenAt(lift) - stored));
            yield return Pass(2.5f);
            Check(Near(SeenAt(lift), stored + m.B, 0.01f) && Editor.At(lift) == stored, "then it is at the other end, and is still stored where it was");
            yield return PointAt(SeenAt(lift) + Vector3.up * 0.5f);
            yield return Frames(3);
            Check(Handles.Pointed.Count == 1 && Near(Handles.Pointed[0].Middle - SeenAt(lift), S.BoxOf(lift).Middle - stored, 0.01f), "the mouse finds it where it is seen");
            yield return Shoot("6 seen at the other end");
            // The box goes along while the mouse stays where it is.
            yield return Pass(0.7f);
            Check(Handles.Pointed.Count == 1 && Near(Handles.Pointed[0].Middle - SeenAt(lift), S.BoxOf(lift).Middle - stored, 0.02f) && SeenAt(lift).y < stored.y + m.B.y - 0.1f, "and the box around it goes along");
            yield return PointAt(SeenAt(lift) + Vector3.up * 0.5f);
            yield return Press(true);
            yield return Press(false);
            Check(Is(lift), "a click chooses it");
            Check(S.Panel.Page == Page.More, "the panel is where it was");
            S.Panel.Show(Page.Move);
            yield return Frames(3);
            Check(Near(SeenAt(lift), stored, 0.0001f) && Handles.Stops == null && Near(Handles.Pivot, S.BoxOf(lift).Middle, 1f), "on the other pages it stands where it is stored, so it can be moved");
            yield return Look("7 where it is stored");
            // Its way goes along when it is moved.
            Vector3 b = Movement.Of(lift).B;
            E.Carry(Text.StepMove, new Vector3(0f, 0f, 2f), Quaternion.AngleAxis(90f, Vector3.up), stored);
            E.End();
            yield return Frames(3);
            Check(Movement.Of(lift).B == b && Near(Editor.At(lift), stored + new Vector3(0f, 0f, 2f), 0.001f), "its way goes along when it is moved");
            E.Undo();
            yield return Frames(3);
            // Without the function everything stands still.
            E.Choose();
            yield return Pass(100f * m.Round);
            yield return Pass(3f);
            Check(!Near(SeenAt(lift), stored, 0.5f), "it is on its way");
            Mod.Change(delegate(CS1ProceduralObjects.Settings s) { s.Turn(Function.Movement, false); });
            yield return Frames(4);
            Check(Near(SeenAt(lift), stored, 0.0001f), "everything stands still when that is turned off");
            E.Choose(lift);
            S.Panel.Show(Page.More);
            yield return Frames(3);
            Check(Labeled(Text.Moving) == null && Labeled(Text.SeenWhen) != null, "and the line on the panel is gone");
            Mod.Change(delegate(CS1ProceduralObjects.Settings s) { s.Turn(Function.Movement, true); });
            yield return Frames(4);
            Check(Labeled(Text.Moving) != null, "it comes back");
        }

        // Turning

        private IEnumerator Turns(StoredObject gate)
        {
            E.Choose(gate);
            S.Panel.Show(Page.More);
            yield return Frames(3);
            if (!S.Panel.ShowsMovement) yield return Click(Labeled(Text.Moving));
            yield return Click(Choice(Text.Movings[2]));
            yield return PointAway();
            Movement m = Movement.Of(gate);
            Check(m != null && m.Turns && m.IsRound && Near(m.Axis, Vector3.up, 0.001f) && m.There == 10f, "it turns round and round like a door");
            Check(Handles.Stops != null && Handles.Stops.Length == 1 && Says(Text.TurnTime) && !Says(Text.RestEach), "the panel shows what counts for that");
            Quaternion was = SeenTurned(gate);
            yield return Wait(1f);
            Check(Quaternion.Angle(was, SeenTurned(gate)) > 20f, "it is seen turning");
            yield return Look("8 turns");
            Check(Choice(Text.TurnLikes[0]) != null && S.TurnsLike == 1, "the first choice is the one that counts");
            yield return Click(Choice(Text.TurnLikes[2]));
            Check(Near(Movement.Of(gate).Axis, Vector3.forward, 0.001f) && S.TurnsLike == 2, "it can turn like a mill");
            yield return PointAway();
            yield return Look("9 like a mill");
            yield return Click(Choice(Text.TurnLikes[0]));
            yield return TypeIn(Text.TurnsFar, "90");
            yield return PointAway();
            m = Movement.Of(gate);
            Check(m.Degrees == 90f && !m.IsRound && Says(Text.RestEach) && Says(Text.TimeEach), "it can turn a part of the way, and then it rests and comes back");
            // The line is pulled to the edge, where the hinge of a gate is.
            float half = S.Drawing.BoxOf(gate).size.x / 2f;
            Vector3 along = Handles.Axes * Vector3.right * Handles.RingSize(Overlay) * 0.9f, stored = Editor.At(gate);
            yield return Pull(Handles.Pivot + along, Handles.Pivot + along + Handles.Axes * Vector3.right * half, false);
            m = Movement.Of(gate);
            Check(Math.Abs(m.Around.x - half) < 0.15f && Editor.At(gate) == stored, "the line can be pulled to its edge: " + m.Around);
            yield return PointAway();
            yield return Look("10 a gate");
            E.Choose();
            yield return Frames(3);
            float round = m.Round;
            // From a round of the first one to the start of a round of this one.
            double time = Clock;
            yield return Pass((float)(100.0 * round - time % round));
            Check(Quaternion.Angle(SeenTurned(gate), Editor.Facing(gate)) < 0.1f, "it begins as it is stored");
            yield return Pass(m.RestA + m.There + 0.5f);
            Check(Math.Abs(Quaternion.Angle(SeenTurned(gate), Editor.Facing(gate)) - 90f) < 0.1f, "and turns as far as it was told: " + Quaternion.Angle(SeenTurned(gate), Editor.Facing(gate)));
            Vector3 hinge = stored + Editor.Facing(gate) * m.Around;
            Check(Near(SeenAt(gate) + SeenTurned(gate) * m.Around, hinge, 0.001f), "its hinge stays in its place");
            yield return Shoot("11 the gate is open");
            // A larger gate has its hinge at its edge too.
            E.Choose(gate);
            yield return Frames(2);
            S.Stretch(0, S.Drawing.BoxOf(gate).size.x * 2f, null);
            E.End();
            yield return Frames(3);
            Check(Math.Abs(Movement.Of(gate).Around.x - m.Around.x * 2f) < 0.01f, "the hinge of a wider gate is still at its edge: " + Movement.Of(gate).Around.x);
            E.Undo();
            yield return Frames(3);
        }

        private double Clock { get { return (double)typeof(Drawing).GetField("_time", Hidden).GetValue(S.Drawing); } }

        // Groups

        private IEnumerator Group()
        {
            StoredObject one = Box(-1.5f), two = Box(0.5f);
            E.Choose(new List<StoredObject> { one, two });
            S.MakeGroup();
            S.Panel.Show(Page.More);
            yield return Frames(3);
            if (!S.Panel.ShowsMovement) yield return Click(Labeled(Text.Moving));
            yield return Click(Choice(Text.Movings[1]));
            yield return PointAway();
            StoredObject driver = Movement.Of(one) != null ? one : two, other = driver == one ? two : one;
            Movement m = Movement.Of(driver);
            Check(m != null && m.Group && Movement.Of(other) == null && S.Drawing.Moves(other), "one of a group moves all of it");
            Check(Handles.Ghosts[1].Count == 2 && Labeled(Text.GroupAlong) != null, "both are shown at the other end");
            yield return Look("12 a group");
            // One of them alone.
            E.Choose(other);
            yield return Frames(3);
            Check(S.MovementNow == null && Value(Text.Moving) == Text.MovesWithGroup, "the other one tells that it goes along: " + Value(Text.Moving));
            E.Choose();
            yield return Frames(3);
            yield return Pass((float)(100.0 * m.Round - Clock % m.Round));
            yield return Pass(m.RestA + m.There + 0.5f);
            Check(Near(SeenAt(one) - Editor.At(one), m.B, 0.01f) && Near(SeenAt(two) - Editor.At(two), m.B, 0.01f), "both go the same way: " + (SeenAt(one) - Editor.At(one)) + (SeenAt(two) - Editor.At(two)));
            // Each at its own.
            E.Choose(new List<StoredObject> { one, two });
            S.TakeApart();
            yield return Frames(3);
            Check(Movement.Of(driver) != null && Movement.Of(other) == null && !S.Drawing.Moves(other), "when it is taken apart, the other one stands still");
            E.Undo();
            yield return Frames(3);
            // The one that moved them is deleted.
            E.Choose(driver);
            S.Delete();
            yield return Frames(3);
            Check(Movement.Of(other) != null, "when the one that moved them is gone, the other one goes on");
            E.Undo();
            yield return Frames(3);
            Check(Movement.Of(other) == null && Movement.Of(driver) != null && S.Drawing.Moves(other), "undo gives it back");
            // Two that go out of step.
            E.Choose(new List<StoredObject> { one, two });
            S.TakeApart();
            S.SetMovement(1);
            yield return Frames(3);
            S.Panel.Show(Page.More);
            yield return Frames(3);
            Check(Movement.Of(one) != null && Movement.Of(two) != null && Labeled(Text.OutOfStep) != null, "each of them moves by itself");
            yield return Click(Labeled(Text.OutOfStep));
            Check(Movement.Of(one).Begins != Movement.Of(two).Begins, "they can begin at other times");
            yield return PointAway();
            yield return Look("13 two that move");
            yield return Click(Labeled(Text.InStep));
            Check(Movement.Of(one).Begins == 0f && Movement.Of(two).Begins == 0f, "or together");
            E.Choose();
            yield return Frames(3);
            UIButton city = Find<UIButton>(Root, delegate(UIButton b) { return b.text == Text.Objects; });
            yield return Click(city);
            yield return PointAway();
            Check(Value(Text.MovingNow) == "4", "the start page counts those that move: " + Value(Text.MovingNow));
            yield return Look("14 how many move");
            yield return Click(Find<UIButton>(Root, delegate(UIButton b) { return b.text == Text.MovingNow; }));
            yield return Frames(3);
            Check(E.Chosen.Count == 4, "a click chooses all of them");
        }

        /// <summary>The city is saved while things move, and opened again.</summary>
        private IEnumerator Again(StoredObject lift, StoredObject gate)
        {
            E.Choose();
            yield return Pass(2.2f);
            yield return Save();
            Dictionary<string, byte[]> first = new Dictionary<string, byte[]>(_stored);
            yield return Pass(3.7f);
            yield return Save();
            bool same = first.Count == _stored.Count;
            foreach (KeyValuePair<string, byte[]> p in first) same &= _stored.ContainsKey(p.Key) && Same(p.Value, _stored[p.Key]);
            Check(same, "nothing in the city is different because something moves");
            Vector3 at = Editor.At(lift), way = Movement.Of(lift).B, around = Movement.Of(gate).Around;
            int id = lift.Id, other = gate.Id;
            yield return Leave();
            yield return Open(_stored, LoadMode.LoadGame, "Small town");
            View();
            yield return Frames(5);
            lift = City.Record.Objects.Find(delegate(StoredObject o) { return o.Id == id; });
            gate = City.Record.Objects.Find(delegate(StoredObject o) { return o.Id == other; });
            Movement m = Movement.Of(lift);
            Check(m != null && Near(m.B, way, 0.0001f) && Near(Movement.Of(gate).Around, around, 0.0001f) && Editor.At(lift) == at, "what moves is there again, and moves as before");
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            yield return Pass(m.RestA + m.There + 0.5f);
            Check(Near(SeenAt(lift), at + way, 0.01f), "it runs: " + (SeenAt(lift) - at));
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
        }

        // The old city

        private IEnumerator Elevators()
        {
            Dictionary<string, byte[]> stored = new Dictionary<string, byte[]>();
            yield return OpenOld("Haneda29", stored);
            Dictionary<string, byte[]> before = new Dictionary<string, byte[]>(stored);
            if (Window != null) yield return Key(KeyCode.Escape);
            List<StoredObject> cabins = City.Record.Objects.FindAll(delegate(StoredObject o) { return Movement.Of(o) != null; });
            Check(cabins.Count == 29, "there are 29 elevators: " + cabins.Count);
            // Where several of them stand together.
            StoredObject best = null;
            int most = 0;
            foreach (StoredObject c in cabins)
            {
                int near = cabins.FindAll(delegate(StoredObject o) { return Vector3.Distance(Editor.At(o), Editor.At(c)) < 40f; }).Count;
                if (near > most) { most = near; best = c; }
            }
            Vector3 middle = Editor.At(best) + Vector3.up * 3f;
            Look(middle + new Vector3(26f, 14f, 26f), middle);
            yield return PointAway();
            yield return Frames(20);
            Drawing drawing = Mod.Drawing;
            int shown = cabins.FindAll(delegate(StoredObject o) { return drawing.Moves(o); }).Count;
            Check(shown == 29, "all of them are shown and can move: " + shown);
            yield return Shoot("20 elevators as they are stored");
            int right = 0;
            float farthest = 0f;
            for (int k = 0; k < 6; k++)
            {
                yield return Pass(1.5f);
                if (k == 1 || k == 4) yield return Shoot("20 elevators after " + (1.5f * (k + 1)).ToString("0.0") + " s");
            }
            Vector3 at;
            Quaternion turn;
            for (int k = 0; k < 40; k++)
            {
                yield return Pass(0.31f);
                foreach (StoredObject c in cabins)
                {
                    drawing.Find(c, out at, out turn);
                    float up = at.y;
                    if (up >= 247.27f && up <= 253.73f && Math.Abs(at.x - Editor.At(c).x) < 0.001f && Math.Abs(at.z - Editor.At(c).z) < 0.001f) right++;
                    farthest = Mathf.Max(farthest, Math.Abs(up - Editor.At(c).y));
                }
            }
            // Those that are far away are only placed when they can be seen.
            Check(right == 40 * 29 && farthest > 2f, "they go up and down in their shafts: " + right + ", up to " + farthest + " m");
            System.Reflection.MethodInfo watch = typeof(Controller).GetMethod("LateUpdate", Hidden);
            Action frame = (Action)Delegate.CreateDelegate(typeof(Action), Mod, watch);
            SimulationManager.instance.m_simulationTimeDelta = 0.02f;
            frame();
            long least = long.MaxValue;
            System.Diagnostics.Stopwatch time = System.Diagnostics.Stopwatch.StartNew();
            // Twice, because something may happen once in that time, such as saving the settings. And so often that a few bytes each time cannot
            // hide in what was free before.
            for (int again = 0; again < 2; again++)
            {
                long bytes = GC.GetTotalMemory(false);
                for (int k = 0; k < 5000; k++) frame();
                least = Math.Min(least, Math.Abs(GC.GetTotalMemory(false) - bytes));
            }
            time.Stop();
            Note("Our own work in a frame takes " + (time.Elapsed.TotalMilliseconds / 10000.0).ToString("0.000") + " ms while the elevators run.");
            Check(least == 0, "and makes no new memory: " + least + " bytes");
            SimulationManager.instance.m_simulationTimeDelta = 0f;
            yield return Save();
            bool same = stored.Count == before.Count;
            foreach (KeyValuePair<string, byte[]> p in before) same &= stored.ContainsKey(p.Key) && ReferenceEquals(stored[p.Key], p.Value);
            Check(same, "the stored data is not touched because the elevators run");
            // Something else is moved and put back, so the mod has to write the whole city itself.
            yield return Pass(1.3f);
            StoredObject any = City.Record.Objects[0];
            float[] was = any.Position;
            lock (City.Record)
            {
                any.Position = new float[] { was[0] + 5f, was[1], was[2] };
                City.Record.Touch();
                any.Position = was;
            }
            yield return Save();
            System.IO.MemoryStream all = new System.IO.MemoryStream();
            byte[] part;
            for (int i = 0; stored.TryGetValue(CityRecord.ObjectsName + (i == 0 ? "" : i.ToString()), out part); i++) all.Write(part, 0, part.Length);
            Check(!ReferenceEquals(stored[CityRecord.ObjectsName], before[CityRecord.ObjectsName]) && Same(all.ToArray(), System.IO.File.ReadAllBytes(Setup[3] + "/bin/cities/Haneda29.objects.bin")), "a save while they run holds the same as the old mod's own");
            yield return Leave();
        }
    }
}
