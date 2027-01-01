using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using ColossalFramework.UI;
using CS1ProceduralObjects;
using ICities;
using UnityEngine;
using Input = CS1ProceduralObjects.Input;
using What = CS1ProceduralObjects.Hold;

namespace Bench
{
    /// <summary>
    /// Fences, cliffs and houses on a hill. The game's shaders shape them after the ground below them. Ours have to look the same wherever they
    /// are dragged to, and are taken by their corners where they are seen.
    /// </summary>
    public class SlopeTest : SampleTest
    {
        private static readonly Vector3 Middle = new Vector3(0f, 60f, 0f);

        /// <summary>See <see cref="KindsTest"/>.</summary>
        private static readonly string[] Props =
        {
            "Hedge|Hedge|11|Props/Prop/Fence|1", "Wire fence|Chainlink16|55|Props/Prop/Fence|1", "Fallen tree|fallen_tree_01|11|Props/Prop/Fence|1", "Wood pile|wood_pile_03|11|Props/Prop/Fence|1",
            "Rubble|congrete_debree_01|11|Props/Prop/Fence|1", "Rock|rock_05|11|Props/Prop/Fence|1"
        };

        private static readonly string[] Houses =
        {
            "Boulder|boulder_01|11|Buildings/Building/Fence|1", "Cliff|cliff_10|11|Buildings/Building/Fence|1", "Cave|cave_03|11|Buildings/Building/Fence|1", "Rocks|rock_area_01|11|Buildings/Building/Fence|3",
            "Cemetery|cemetery_fence|11|Buildings/Building/Fence|1", "Tenement|tenement_hiden_lowtech02_2x3|11|Buildings/Building/Default|1", "Town hall|town_hall|11|Buildings/Building/Default|1",
            "Fountain|fancy_fountain|30|Buildings/Building/AnimUV|1"
        };

        private readonly Dictionary<string, byte[]> _stored = new Dictionary<string, byte[]>();
        private Func<Vector3, float> _ground;
        private GameObject _floor;
        private Sample _hedge, _cliff, _house;

        private static byte[] Now { get { return Record.WriteObjects(Objects); } }

        /// <summary>It goes up to the right and away from the camera at the middle, with up to 30 degrees.</summary>
        private static float Hill(float x, float z) { return Middle.y + 4f * Mathf.Sin(x / 9f) + 2.5f * Mathf.Sin(z / 7f); }
        private static float Other(float x, float z) { return Middle.y + 1f + 3f * Mathf.Sin(x / 6f + 2f) + 2f * Mathf.Cos(z / 9f); }

        protected override IEnumerator Play()
        {
            Longest = 400f;
            Begin(0f);
            Ground.Height = delegate(Vector3 at) { return _ground(at); };
            Town.HeightOf = Ground.Height;
            Make(Hill);
            yield return Open(_stored, LoadMode.NewGame, "Town on a hill");
            yield return PointAway();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            foreach (string line in Props) yield return Try(new Sample(line, false));
            foreach (string line in Houses) yield return Try(new Sample(line, true));
            Tell();
            while (E.CanUndo != null) E.Undo();
            yield return Frames(3);
            Check(Objects.Count == 0, "all of it can be taken back");
            for (int i = 1; i < 65536; i++) if (Town.Has((ushort)i)) Town.Props.ReleaseProp((ushort)i);
            for (int i = 1; i < 49152; i++) if (Town.HasHouse((ushort)i)) Town.Buildings.ReleaseBuilding((ushort)i);
            yield return Frames(3);
            Check(Town.PropCount == 0 && Town.HouseCount == 0, "the next ones stand alone");

            _hedge = new Sample(Props[0].Replace("Hedge|Hedge", "A hedge|Hedge"), false).Read(this);
            _cliff = new Sample(Houses[1].Replace("Cliff|", "A cliff|"), true).Read(this);
            _house = new Sample(Houses[5].Replace("Tenement|", "A tenement|"), true).Read(this);
            if (Wants("Pointed")) yield return Pointed();
            if (Wants("Dragged")) yield return Dragged();
            if (Wants("Behind")) yield return Behind();
            if (Wants("Straight")) yield return Straight();
            if (Wants("Corners")) yield return Corners();
            if (Wants("Sides")) yield return Sides();
            if (Wants("Cage")) yield return Cage();
            if (Wants("Switch")) yield return Switched();
            if (Wants("Changed")) yield return Changed();
            if (Wants("House")) yield return House();
            if (Wants("Saved")) yield return Saved();
            if (Wants("Quick")) yield return Quick();
            yield return Leave();
        }

        // The ground

        private void Make(Func<float, float, float> high)
        {
            if (_floor != null) DestroyImmediate(_floor);
            _ground = TellHeight(Middle, high);
            _floor = MakeGround(Middle, delegate(float x, float z) { return _ground(new Vector3(x, 0f, z)) - Middle.y; });
        }

        private Vector3 On(float x, float z) { return On(new Vector3(x, 0f, z)); }
        private Vector3 On(Vector3 at) { at.y = _ground(at); return at; }

        // Looking the same

        private IEnumerator Try(Sample s)
        {
            if (!Wants(s.Name)) yield break;
            s.Read(this);
            const float turned = 25f;
            Vector3 at = On(0f, 0f);
            if (s.IsHouse)
            {
                // The game puts a house as high as the highest place of its lot.
                Quaternion turn = Quaternion.AngleAxis(turned, Vector3.down);
                float wide = s.House.m_cellWidth * 4f, far = s.House.m_cellLength * 4f;
                for (float x = -wide; x <= wide; x += 2f) for (float z = -far; z <= far; z += 2f) at.y = Mathf.Max(at.y, _ground(at + turn * new Vector3(x, 0f, z)));
            }
            yield return Try(s, at, turned, false, "");
        }

        /// <summary>How much an object looks different from what the game would show there, in percent. The panel and the frames are not looked at.</summary>
        private float Off(Sample s, StoredObject o, string name)
        {
            GameObject ours = (GameObject)typeof(Drawing).GetField("_root", Hidden).GetValue(S.Drawing);
            Color32[] mine = Seen(Wide, High);
            ours.SetActive(false);
            Color32[] none = Seen(Wide, High);
            GameObject game = Town.Sample(s.Prop, s.House, Editor.At(o), Editor.Facing(o));
            Color32[] own = Seen(Wide, High);
            DestroyImmediate(game);
            ours.SetActive(true);
            Strip(name, own, mine);
            int all = Different(none, own);
            return all < 300 ? 100f : 100f * Different(own, mine) / all;
        }

        private void IsLikeTheGame(Sample s, StoredObject o, string name, string what)
        {
            float off = Off(s, o, name);
            Check(off < 1f, what + ": " + off.ToString("0.0") + " % is different");
        }

        /// <summary>The box around everything of ours that can be seen, in the city.</summary>
        private Bounds Shown()
        {
            GameObject ours = (GameObject)typeof(Drawing).GetField("_root", Hidden).GetValue(S.Drawing);
            Bounds all = new Bounds();
            bool any = false;
            foreach (MeshRenderer r in ours.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled) continue;
                if (any) all.Encapsulate(r.bounds); else all = r.bounds;
                any = true;
            }
            return all;
        }

        /// <summary>Every point of an object where it is seen.</summary>
        private Vector3[] PointsSeen(StoredObject o)
        {
            Vector3 at = Editor.At(o);
            Quaternion turn = Editor.Facing(o);
            return Array.ConvertAll<Vector3, Vector3>(S.Drawing.SlopeOf(o).Rise(S.Drawing.FormOf(o).Points), delegate(Vector3 p) { return at + turn * p; });
        }

        /// <summary>A hedge of ours. It is 16 m long.</summary>
        private StoredObject Hedge(float x, float z, float turned)
        {
            StoredObject o = Put(_hedge.Name, false, On(x, z), Quaternion.AngleAxis(turned, Vector3.down));
            return o;
        }

        // The mouse

        private IEnumerator Pointed()
        {
            Vector3 at = On(0f, 0f);
            ushort number = Town.Put(_hedge.Prop, at, 0f);
            Look(new Vector3(-3f, Middle.y + 9f, -21f), at + Vector3.up);
            yield return PointAway();
            foreach (float x in new float[] { -7.6f, -4f, 0f, 4f, 7.6f })
            {
                yield return PointAt(On(x, 0f) + Vector3.up * 1.2f);
                yield return Frames(2);
                Check(Handles.Pointed.Count == 1, "the hedge is found at " + x + " m, where the ground is " + (_ground(On(x, 0f)) - at.y).ToString("0.0") + " m higher");
            }
            yield return Look("1 pointing at a hedge");
            foreach (float x in new float[] { -7.6f, 7.6f })
            {
                // Here its end would be on flat ground.
                yield return PointAt(new Vector3(x, at.y + (x < 0f ? 2f : -1.5f), 0f));
                yield return Frames(2);
                Check(Handles.Pointed.Count == 0, "and not where the ground is somewhere else, at " + x + " m");
            }
            yield return ClickAt(On(7f, 0f) + Vector3.up * 1.2f);
            Check(E.Main != null && E.OriginalOf(E.Main) != null && E.Main.Follows, "a click on its end chooses it");
            yield return PointAway();
            yield return Look("2 a hedge is chosen");
            Handles.Box b = S.BoxOf(E.Main);
            Check(Mathf.Abs(b.Corner(0).y - _ground(b.Corner(0))) < 0.01f && Mathf.Abs(b.Corner(1).y - _ground(b.Corner(1))) < 0.01f, "the frame around it stands on the ground at both ends: " + b.Corner(0) + " and " + b.Corner(1));
            E.Choose();
            Town.Props.ReleaseProp(number);

            // A cliff is a building for the game, and its place is as high as the highest ground around it.
            Vector3 high = On(0f, 0f) + Vector3.up * 4f;
            ushort cliff = Town.Put(_cliff.House, high, 0f, 0);
            LookAt(_cliff.Mesh, high, Quaternion.identity);
            yield return PointAway();
            Vector3 eye = Land.Camera.transform.position;
            Form f = S.Drawing.Catalog.Find(_cliff.Name, true).Form;
            int near = -1, far = -1;
            for (int i = 0; i < f.Points.Length; i++)
            {
                if (f.Points[i].y < 1f || Vector3.Dot(f.Normals[i], (eye - high - f.Points[i]).normalized) < 0.5f) continue;
                if (near < 0 || f.Points[i].x < f.Points[near].x) near = i;
                if (far < 0 || f.Points[i].x > f.Points[far].x) far = i;
            }
            int found = 0;
            foreach (int i in new int[] { near, far })
            {
                Vector3 p = f.Points[i];
                // A little inside its outline.
                yield return PointAt(On(p.x * 0.95f, p.z * 0.95f) + Vector3.up * p.y * 0.8f);
                yield return Frames(2);
                found += Handles.Pointed.Count;
            }
            yield return Look("3 pointing at a cliff");
            Check(found == 2, "the cliff is found at both ends: " + found);
            Town.Buildings.ReleaseBuilding(cliff);
            yield return Frames(3);
        }

        private IEnumerator Dragged()
        {
            // From one side of the hill over its top.
            Vector3 at = On(-4f, 3f), to = On(17f, -2f);
            ushort number = Town.Put(_hedge.Prop, at, 30f);
            Look(new Vector3(2f, Middle.y + 17f, -30f), On(6f, 0f));
            yield return PointAway();
            // The game keeps the place of a prop to a quarter of a meter.
            at = Standing.Prop(number).At;
            Vector3 hold = at + Vector3.up * 1.2f;
            yield return PointAt(hold);
            yield return Press(true);
            Vector3 a = Land.Camera.WorldToScreenPoint(hold), b = Land.Camera.WorldToScreenPoint(to + Vector3.up * 1.2f);
            float most = 0f;
            for (int i = 1; i <= 8; i++)
            {
                Input.mousePosition = Vector3.Lerp(a, b, i / 8f);
                yield return Frames(2);
                if (Objects.Count == 1) most = Mathf.Max(most, Off(_hedge, E.Main, "4 on the way " + i));
            }
            StoredObject o = E.Main;
            Check(o != null && Objects.Count == 1 && !Town.Has(number), "one drag makes it free");
            if (o == null) yield break;
            Check(most < 1f, "while it is dragged it always has the shape of the hill: at most " + most.ToString("0.0") + " % is different");
            // The mouse holds the side of the hedge, half a meter before its middle, and does not see the hill from the same side everywhere.
            Vector3 now = Editor.At(o);
            Check(Near(now, to, 0.6f) && Mathf.Abs(now.y - _ground(now)) < 0.01f, "it is where the mouse is, and on the ground: " + now + " for " + to);
            yield return Look("4 in the hand");
            yield return Press(false);
            yield return PointAway();
            IsLikeTheGame(_hedge, o, "4 put down", "after that too");
            E.Choose();
            yield return Frames(3);
            IsLikeTheGame(_hedge, o, "4 let go", "and when it is not in the hand any more");

            // Turned around with the panel, and copied.
            E.Choose(o);
            E.Do(Text.StepTurn, delegate(StoredObject x) { Quaternion q = Quaternion.AngleAxis(70f, Vector3.up) * Editor.Facing(x); x.Rotation = new float[] { q.x, q.y, q.z, q.w }; });
            E.End();
            yield return Frames(3);
            IsLikeTheGame(_hedge, o, "4 turned", "it is shaped again when it is turned");
            S.Copy();
            yield return Frames(3);
            StoredObject copy = E.Main;
            Check(Objects.Count == 2 && copy != o && copy.Follows, "a copy follows the ground too");
            Check(Mathf.Abs(Editor.At(copy).y - _ground(Editor.At(copy))) < 0.01f, "and stands on it: " + (Editor.At(copy).y - _ground(Editor.At(copy))));
            while (E.CanUndo != null) E.Undo();
            yield return Frames(3);
            Check(Objects.Count == 0 && Town.Has(number), "everything can be taken back");
            E.Choose();
            Town.Props.ReleaseProp(number);
            yield return Frames(3);
        }

        /// <summary>A house in a valley, of which only the upper half can be seen over a hill. It has to go on from where it is.</summary>
        private IEnumerator Behind()
        {
            float high = _house.Mesh.bounds.max.y * 0.8f;
            StoredObject o = Put(_house.Name, true, On(42f, 0f), Quaternion.identity);
            S.PutOnGround();
            Vector3 at = Editor.At(o), hold = at + Vector3.up * high, crest = On(14f, 0f);
            Check(Mathf.Abs(at.y - Highest(o)) < 0.3f, "a house stands as high as the highest ground below it: " + at.y + " for " + Highest(o));
            Vector3 eye = new Vector3(-6f, 0f, 0f);
            // The line to the place that is held goes over the hill, but lower than that place would be if the house stood there.
            eye.y = crest.y + high * 0.5f + (crest.y + high * 0.5f - hold.y) * (14f - eye.x) / (42f - 14f);
            Look(eye, hold);
            E.Choose();
            yield return PointAway();
            yield return Look("4 a house behind a hill");
            yield return PointAt(hold);
            Check(Handles.Pointed.Count == 1, "the upper half of a house can be seen over a hill");
            yield return Press(true);
            Vector3 mouse = Input.mousePosition;
            float side = Land.Camera.pixelWidth * 0.004f;
            Vector3 last = at;
            float most = 0f;
            for (int i = 1; i <= 10; i++)
            {
                Input.mousePosition = mouse + new Vector3(i * side, 0f, 0f);
                yield return Frames(2);
                most = Mathf.Max(most, Vector3.Distance(Editor.At(o), last));
                last = Editor.At(o);
            }
            yield return Press(false);
            yield return PointAway();
            Check(E.CanUndo == Text.StepMove && most < 3f && Vector3.Distance(last, at) > 1f && last.x > 30f && Mathf.Abs(last.y - Highest(o)) < 0.3f, "and it is dragged from where it is, without a jump: " + last + " from " + at + ", at most " + most.ToString("0.0") + " m at a time");
            yield return Clear();
        }

        /// <summary>On a roof or in the air the ground has nothing to say.</summary>
        private IEnumerator Straight()
        {
            StoredObject o = Hedge(0f, 0f, 0f);
            Look(new Vector3(-3f, Middle.y + 9f, -24f), On(0f, 0f) + Vector3.up * 3f);
            yield return PointAway();
            float high = S.Drawing.BoxOf(o).size.y;
            Bounds on = Shown();
            Check(high < 2.7f && on.size.y > high + 4f, "on the hill it reaches from the bottom to the top: " + on.size.y + " m, and it is " + high + " m high");
            S.Panel.Show(Page.Move);
            yield return PointAway();
            yield return TypeIn(Text.AboveGround, "6");
            yield return PointAway();
            Bounds over = Shown();
            Check(Mathf.Abs(over.size.y - high) < 0.01f && Mathf.Abs(over.min.y - _ground(On(0f, 0f)) - 6f) < 0.05f, "six meters up it is straight: " + over.size.y + " m, " + (over.min.y - _ground(On(0f, 0f))) + " m above the ground");
            Handles.Box b = S.BoxOf(o);
            Check(Mathf.Abs(b.Corner(0).y - b.Corner(1).y) < 0.001f, "and so is the frame around it");
            yield return Look("5 in the air");
            yield return Click(Labeled(Text.OnGround));
            yield return PointAway();
            Check(Near(Shown().size, on.size, 0.01f), "put on the ground it follows it again");
            IsLikeTheGame(_hedge, o, "5 on the ground again", "and looks as before");
            E.Undo();
            E.Undo();
            yield return Clear();
        }

        // Its shape

        private IEnumerator Corners()
        {
            StoredObject o = Hedge(0f, 0f, 0f);
            byte[] before = Now;
            Look(On(8f, 0f) + new Vector3(-0.6f, 3.4f, -5.5f), On(8f, 0f) + Vector3.up * 1.2f);
            S.Panel.Show(Page.Size);
            yield return Frames(3);
            yield return Click(Labeled(Text.Grasps[1]));
            yield return PointAway();
            Shaper shaper = S.Shaper;
            Check(shaper.IsOn, "it can be taken by its corners");
            if (!shaper.IsOn) yield break;
            float off = 0f;
            Vector3[] seen = PointsSeen(o);
            foreach (Vector3 c in shaper.Solid.Corners)
            {
                float near = float.MaxValue;
                foreach (Vector3 p in seen) near = Mathf.Min(near, Vector3.Distance(p, shaper.InCity(c)));
                off = Mathf.Max(off, near);
            }
            Check(off < 0.01f, "all corners are where they are seen: " + Say(off));
            int top = 0;
            for (int i = 1; i < shaper.Solid.Corners.Length; i++) if (shaper.InCity(shaper.Solid.Corners[i]).y > shaper.InCity(shaper.Solid.Corners[top]).y) top = i;
            Vector3 at = shaper.InCity(shaper.Solid.Corners[top]);
            Check(at.y - _ground(at) > 2f, "the highest one is at the upper end: " + at);
            yield return Look("6 corners on a hill");
            Vector3 way = shaper.Facing * shaper.Solid.WayOf(What.Corner, top, shaper.Own(Overlay.Eye)), to = at + Vector3.ProjectOnPlane(new Vector3(-0.8f, 0.7f, 0f), way);
            Vector3[] was = S.Drawing.FormOf(o).Points;
            Input.Keys = new KeyCode[] { KeyCode.LeftControl };
            yield return Pull(at, to, false);
            Input.Keys = new KeyCode[0];
            yield return Frames(3);
            float least = float.MaxValue;
            foreach (Vector3 c in shaper.Solid.Corners) least = Mathf.Min(least, Vector3.Distance(shaper.InCity(c), to));
            Vector3[] now = S.Drawing.FormOf(o).Points;
            int moved = 0;
            float highest = 0f;
            for (int i = 0; i < now.Length; i++) { if (!now[i].Equals(was[i])) moved++; highest = Mathf.Max(highest, now[i].y); }
            Check(least < 0.02f, "with Ctrl a corner goes where it is pulled, also when the ground is lower there: " + Say(least));
            Check(moved > 0 && moved < 10 && highest < 4.5f && o.Points != null, "only that corner is another one, and it is stored as on flat ground: " + moved + " points, up to " + highest + " m");
            yield return PointAway();
            yield return Look("7 a corner has been pulled");

            // Elsewhere it has the same shape on another slope.
            shaper.Take(Grasp.Whole);
            E.Do(Text.StepMove, delegate(StoredObject x) { Vector3 p = On(16f, 6f); x.Position = new float[] { p.x, p.y, p.z }; });
            E.End();
            yield return Frames(3);
            Check(Same(now, S.Drawing.FormOf(o).Points), "it keeps its shape when it is moved");
            E.Undo();
            E.Undo();
            yield return Frames(3);
            Check(Same(before, Now), "and everything can be taken back");
            yield return Clear();
        }

        private static bool Same(Vector3[] a, Vector3[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (!a[i].Equals(b[i])) return false;
            return true;
        }

        private IEnumerator Sides()
        {
            StoredObject o = Hedge(0f, 0f, 0f);
            Look(new Vector3(3f, Middle.y + 12f, -26f), On(3f, 0f) + Vector3.up);
            S.Panel.Show(Page.Size);
            Mod.Settings.KeepShape = false;
            yield return PointAway();
            Vector3 was = S.Drawing.BoxOf(o).size;
            float left = float.MaxValue;
            foreach (Vector3 p in PointsSeen(o)) left = Mathf.Min(left, p.x);
            Vector3 from = Handles.All.Side(1);
            Check(Mathf.Abs(from.x - 8f) < 0.05f && from.y - _ground(from) > 0.5f && from.y - _ground(from) < 2.5f, "the square to pull is at the end of the hedge: " + from);
            yield return Pull(from, from + Vector3.right * 4f, false);
            yield return Frames(3);
            Vector3 size = S.Drawing.BoxOf(o).size;
            float now = float.MaxValue;
            foreach (Vector3 p in PointsSeen(o)) now = Mathf.Min(now, p.x);
            Check(Mathf.Abs(size.x - was.x - 4f) < 0.1f && Mathf.Abs(size.y - was.y) < 0.01f, "it is 4 m longer: " + size + " for " + was);
            Check(Mathf.Abs(now - left) < 0.01f, "and its other end stayed: " + (now - left));
            float gap = 0f;
            foreach (Vector3 p in PointsSeen(o)) gap = Mathf.Max(gap, _ground(p) - p.y);
            Check(gap < 0.01f, "nothing of it is in the ground: " + Say(gap));
            yield return PointAway();
            yield return Look("8 a longer hedge");
            E.Undo();
            yield return Clear();
        }

        private IEnumerator Cage()
        {
            StoredObject a = Hedge(-3f, 0f, 0f), b = Hedge(6f, 5f, 90f);
            byte[] before = Now;
            Look(new Vector3(3f, Middle.y + 15f, -28f), On(3f, 0f) + Vector3.up);
            E.Choose(a, b);
            S.Panel.Show(Page.Size);
            yield return Frames(3);
            yield return Click(Labeled(Text.Grasps[2]));
            yield return PointAway();
            Shaper shaper = S.Shaper;
            Check(shaper.IsCage, "there is a cage around both");
            if (!shaper.IsCage) yield break;
            float low = float.MaxValue, high = float.MinValue;
            foreach (Vector3 c in shaper.Solid.Corners) { low = Mathf.Min(low, shaper.InCity(c).y); high = Mathf.Max(high, shaper.InCity(c).y); }
            List<Vector3> was = new List<Vector3>(PointsSeen(a));
            was.AddRange(PointsSeen(b));
            float bottom = float.MaxValue, top = float.MinValue;
            foreach (Vector3 p in was) { bottom = Mathf.Min(bottom, p.y); top = Mathf.Max(top, p.y); }
            Check(Mathf.Abs(low - bottom) < 0.1f && Mathf.Abs(high - top) < 0.1f, "it is around what is seen of them: " + low + " to " + high + " for " + bottom + " to " + top);
            yield return Look("9 a cage on a hill");
            shaper.ChooseWithin(delegate(Vector3 p) { return p.y > (low + high) / 2f; }, false);
            shaper.Move(Vector3.up * 2f);
            shaper.Settle();
            yield return Frames(3);
            List<Vector3> now = new List<Vector3>(PointsSeen(a));
            now.AddRange(PointsSeen(b));
            float off = 0f;
            for (int i = 0; i < was.Count; i++) off = Mathf.Max(off, Vector3.Distance(now[i], was[i] + Vector3.up * 2f * (was[i].y - low) / (high - low)));
            Check(now.Count == was.Count && off < 0.02f, "what is in it is pulled along where it is seen: " + Say(off));
            yield return PointAway();
            yield return Look("10 pulled up");
            shaper.Take(Grasp.Whole);
            E.Undo();
            yield return Frames(3);
            Check(Same(before, Now), "and back");
            yield return Clear();
        }

        // The switch, the ground and the file

        private IEnumerator Switched()
        {
            StoredObject o = Hedge(0f, 0f, 0f);
            Look(new Vector3(-3f, Middle.y + 9f, -24f), On(0f, 0f) + Vector3.up);
            S.Panel.Show(Page.More);
            yield return PointAway();
            Check(Labeled(Text.OnSlopes) != null && Labeled(Text.Foundation) == null && o.Follows, "there is a switch for it, and it is on");
            Bounds on = Shown();
            yield return Click(Labeled(Text.OnSlopes));
            yield return PointAway();
            Check(!o.Follows && Mathf.Abs(Shown().size.y - S.Drawing.BoxOf(o).size.y) < 0.01f && E.CanUndo == Text.StepLook, "turned off it is straight: " + Shown().size.y + " m");
            yield return Look("11 straight");
            yield return Click(Labeled(Text.OnSlopes));
            yield return PointAway();
            Check(o.Follows && Near(Shown().size, on.size, 0.01f), "and turned on it follows the ground again");
            IsLikeTheGame(_hedge, o, "11 follows again", "as in the game");
            // Another kind of thing has no such switch.
            S.Make(Kind.Box);
            S.Panel.Show(Page.More);
            yield return PointAway();
            Check(Labeled(Text.OnSlopes) == null && Labeled(Text.Foundation) == null && !E.Main.Follows, "a box of our own has none");
            yield return Clear();
        }

        /// <summary>Somebody changes the ground below what stands there.</summary>
        private IEnumerator Changed()
        {
            StoredObject o = Hedge(0f, 0f, 0f);
            E.Choose();
            Look(new Vector3(-3f, Middle.y + 12f, -26f), On(0f, 0f) + Vector3.up);
            yield return PointAway();
            IsLikeTheGame(_hedge, o, "12 before", "it is on the hill");
            byte[] before = Now;
            Make(Other);
            // The place of a prop is told in the city as well. An object of ours stays as high as it is.
            Vector3 at = On(0f, 0f);
            float over = Editor.At(o).y - at.y;
            yield return Frames(5);
            Bounds shown = Shown();
            Note("The ground is " + over.ToString("0.00") + " m lower there now, and the hedge reaches from " + shown.min.y + " to " + shown.max.y + ".");
            Check(Same(before, Now), "nothing in the city's data is different");
            E.Choose(o);
            S.PutOnGround();
            E.Choose();
            yield return Frames(5);
            IsLikeTheGame(_hedge, o, "12 on the new ground", "put on the new ground it has the shape of that");
            // A little at a time, while nobody touches the hedge.
            Make(delegate(float x, float z) { return Other(x, z) + 0.3f * Mathf.Sin(x / 3f); });
            yield return Frames(5);
            Vector3 now = Editor.At(o);
            float off = Off(_hedge, o, "12 changed again");
            Check(off < 25f && Mathf.Abs(now.y - _ground(now)) < 0.5f, "it follows when the ground is changed below it: " + off.ToString("0.0") + " % is different, and it stands " + (now.y - _ground(now)).ToString("0.00") + " m over the ground");
            Vector3[] seen = PointsSeen(o);
            float lowest = float.MaxValue, highest = float.MinValue;
            foreach (Vector3 p in seen) { lowest = Mathf.Min(lowest, p.y); highest = Mathf.Max(highest, p.y); }
            Check(Mathf.Abs(Shown().min.y - lowest) < 0.05f && Mathf.Abs(Shown().max.y - highest) < 0.05f, "what is seen is what can be taken by the mouse: " + Shown().min.y + " to " + Shown().max.y + " for " + lowest + " to " + highest);
            Make(Hill);
            yield return Clear();
        }

        /// <summary>How high the ground reaches below a house.</summary>
        private float Highest(StoredObject o)
        {
            Bounds box = S.Drawing.BoxOf(o);
            float high = float.MinValue;
            for (float x = box.min.x; x <= box.max.x; x += 0.5f) for (float z = box.min.z; z <= box.max.z; z += 0.5f) high = Mathf.Max(high, _ground(Editor.At(o) + Editor.Facing(o) * new Vector3(x, 0f, z)));
            return high;
        }

        /// <summary>The foundation of a house goes down as far as it has to.</summary>
        private IEnumerator House()
        {
            Vector3 at = On(4f, 0f);
            Quaternion turn = Quaternion.AngleAxis(20f, Vector3.down);
            float wide = _house.House.m_cellWidth * 4f, far = _house.House.m_cellLength * 4f;
            for (float x = -wide; x <= wide; x += 2f) for (float z = -far; z <= far; z += 2f) at.y = Mathf.Max(at.y, _ground(at + turn * new Vector3(x, 0f, z)));
            ushort number = Town.Put(_house.House, at, 20f, 0);
            LookAt(_house.Mesh, at, turn);
            yield return PointAway();
            E.Choose();
            yield return Free(_house, number);
            StoredObject o = Objects.Count == 1 ? Objects[0] : null;
            Check(o != null && o.Follows, "a house has it as in the game");
            if (o == null) yield break;
            IsLikeTheGame(_house, o, "13 a house", "it looks the same");
            float deep = Shown().min.y;
            float low = float.MaxValue;
            for (float x = -wide; x <= wide; x += 2f) for (float z = -far; z <= far; z += 2f) low = Mathf.Min(low, _ground(at + turn * new Vector3(x, 0f, z)));
            Check(deep < low && deep > low - 4f, "its foundation reaches below the lowest ground: " + deep + " for " + low);

            // Dragged over the hill.
            float start = at.y - Highest(o);
            E.Choose(o);
            S.Panel.Show(Page.Move);
            yield return PointAway();
            // Beside the arrows.
            Vector3 middle = Handles.All.Middle + Land.Camera.transform.right * 4f + Vector3.up * 9f;
            yield return PointAt(middle);
            yield return Press(true);
            Vector3 a = Land.Camera.WorldToScreenPoint(middle), b = Land.Camera.WorldToScreenPoint(middle + new Vector3(9f, 0f, -3f));
            float most = 0f;
            for (int i = 1; i <= 6; i++)
            {
                Input.mousePosition = Vector3.Lerp(a, b, i / 6f);
                yield return Frames(2);
                most = Mathf.Max(most, Off(_house, o, "13 on the way " + i));
            }
            yield return Press(false);
            yield return PointAway();
            Note("It began " + start.ToString("0.00") + " m over the highest ground below it at " + at + ", and now it is " + (Editor.At(o).y - Highest(o)).ToString("0.00") + " m over it at " + Editor.At(o) + ".");
            Check(Mathf.Abs(Editor.At(o).y - Highest(o)) < 0.3f, "and it goes up and down with the hill, as high as the highest ground below it: " + Editor.At(o).y + " for " + Highest(o));
            Check(most < 1f && Vector3.Distance(Editor.At(o), at) > 5f, "while it is dragged the foundation always fits: at most " + most.ToString("0.0") + " % is different, " + Vector3.Distance(Editor.At(o), at) + " m away");
            yield return Look("14 a house on a hill");

            S.Panel.Show(Page.More);
            yield return PointAway();
            Check(Labeled(Text.Foundation) != null && Labeled(Text.OnSlopes) == null, "a house has a switch for its foundation");
            float before = Shown().min.y;
            yield return Click(Labeled(Text.Foundation));
            yield return PointAway();
            float box = Editor.At(o).y + S.Drawing.BoxOf(o).min.y;
            Check(!o.Follows && Mathf.Abs(Shown().min.y - box) < 0.05f && box > before + 0.5f, "turned off it is as it was made: down to " + Shown().min.y + " and not " + before);
            yield return Look("15 without a foundation");
            E.Undo();
            yield return Frames(3);
            Check(o.Follows && Mathf.Abs(Shown().min.y - before) < 0.01f, "and back again");
            S.Panel.Show(Page.Move);
            S.Copy();
            yield return PointAway();
            StoredObject copy = E.Main;
            Check(copy != o && Mathf.Abs(Editor.At(copy).y - Highest(copy)) < 0.3f, "a second one beside it stands there as the game would put it: " + Editor.At(copy).y + " for " + Highest(copy));
            yield return TypeIn(Text.AboveGround, "30");
            Check(Mathf.Abs(Editor.At(copy).y - Highest(copy) - 30f) < 0.3f, "high above the ground: " + (Editor.At(copy).y - Highest(copy)));
            yield return PointAway();
            yield return Click(Labeled(Text.OnGround));
            yield return PointAway();
            Check(Mathf.Abs(Editor.At(copy).y - Highest(copy)) < 0.3f, "and put on it again: " + Editor.At(copy).y);
            while (E.CanUndo != null) E.Undo();
            yield return Frames(3);
            Check(Objects.Count == 0 && Town.HasHouse(number), "the house of the game is back");
            E.Choose();
            Town.Buildings.ReleaseBuilding(number);
            yield return Frames(3);
        }

        private IEnumerator Saved()
        {
            StoredObject follows = Hedge(0f, -3f, 10f), straight = Hedge(0f, 5f, 0f);
            E.Choose(straight);
            S.SetFollows(false);
            StoredObject house = Put(_house.Name, true, On(25f, 10f) + Vector3.up, Quaternion.identity);
            E.Choose();
            Look(new Vector3(6f, Middle.y + 22f, -34f), On(8f, 2f));
            yield return PointAway();
            Check(follows.Follows && !straight.Follows && house.Follows, "two of three follow the ground");
            Color32[] before = Seen(Wide, High);
            byte[] now = Now;
            yield return Save();
            yield return Leave();
            yield return Open(_stored, LoadMode.LoadGame, "Town on a hill");
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            yield return PointAway();
            yield return Frames(3);
            Check(Objects.Count == 3 && Objects[0].Follows && !Objects[1].Follows && Objects[2].Follows && Same(now, Now), "they are the same when the city is opened again");
            int off = Different(before, Seen(Wide, High));
            Check(off < Wide * High / 1000, "and look the same: " + off + " pixels are different");
            // The old mod only knows the usual shape, so it is not told about the hill.
            Vector3[] made = S.Drawing.Catalog.Find(_house.Name, true).Form.Points;
            float most = 0f;
            for (int i = 0; i < made.Length; i++) most = Mathf.Max(most, Vector3.Distance(made[i], new Vector3(Objects[2].Points[i * 3], Objects[2].Points[i * 3 + 1], Objects[2].Points[i * 3 + 2])));
            Check(Objects[0].Points == null && Objects[2].Points.Length == made.Length * 3 && most < 0.001f, "what is stored is the shape for flat ground");
            yield return Clear();
        }

        /// <summary>A long hedge around a park is many of them.</summary>
        private IEnumerator Quick()
        {
            const int many = 600;
            Asset asset = S.Drawing.Catalog.Find(_hedge.Name, false);
            List<StoredObject> all = new List<StoredObject>();
            for (int i = 0; i < many; i++) all.Add(Standing.Make(Mod.Settings, asset, On(-45f + i % 10 * 10f, -45f + i / 10 * 1.5f), Quaternion.AngleAxis(i % 3 * 15f, Vector3.up), 1f, asset.Material.color));
            Stopwatch clock = Stopwatch.StartNew();
            E.Put(Text.StepMake, all, null);
            yield return Frames(10);
            Note(many + " hedges of " + asset.Form.Points.Length + " points can be seen after " + clock.ElapsedMilliseconds + " ms.");
            Look(new Vector3(0f, Middle.y + 40f, -60f), Middle);
            S.Panel.Show(Page.Move);
            yield return PointAway();

            // All of them in the hand.
            Drawing drawing = S.Drawing;
            clock = Stopwatch.StartNew();
            for (int i = 1; i <= 20; i++) { E.Carry(Text.StepMove, new Vector3(i * 0.1f, 0f, 0f), Quaternion.identity, Vector3.zero); S.Tick(); drawing.Watch(Land.Camera.transform.position, false); }
            float carried = (float)clock.Elapsed.TotalMilliseconds / 20f;
            clock = Stopwatch.StartNew();
            E.End();
            S.Tick();
            float down = (float)clock.Elapsed.TotalMilliseconds;
            yield return Frames(5);
            Check(carried < 25f, "dragging all of them takes " + carried.ToString("0.0") + " ms for each step, and putting them down " + down.ToString("0") + " ms");
            clock = Stopwatch.StartNew();
            E.Choose();
            S.Tick();
            float gone = (float)clock.Elapsed.TotalMilliseconds;
            yield return Frames(10);
            Note("Letting go of them takes " + gone.ToString("0") + " ms.");

            // Nobody touches them.
            yield return PointAway();
            yield return Quiet();
            Vector3 eye = Land.Camera.transform.position;
            float bytes = Costs(delegate { drawing.Watch(eye, false); });
            clock = Stopwatch.StartNew();
            for (int i = 0; i < 2000; i++) drawing.Watch(eye, false);
            float watched = (float)clock.Elapsed.TotalMilliseconds / 2000f;
            Check(bytes == 0f && watched < 0.1f, "looking whether the ground is another takes " + watched.ToString("0.000") + " ms and " + bytes + " bytes in each frame");
            foreach (Page page in new Page[] { Page.Move, Page.More })
            {
                E.Choose(all[0]);
                S.Panel.Show(page);
                yield return PointAway();
                yield return Quiet();
                Action frame = (Action)Delegate.CreateDelegate(typeof(Action), Mod, typeof(Controller).GetMethod("LateUpdate", Hidden));
                bytes = Costs(frame);
                clock = Stopwatch.StartNew();
                for (int i = 0; i < 1000; i++) frame();
                Check(bytes == 0f, "a frame with one of them chosen on the page " + page + " makes no new memory: " + bytes + " bytes, " + ((float)clock.Elapsed.TotalMilliseconds / 1000f).ToString("0.000") + " ms");
            }
            // One day somebody makes the whole hill flat.
            clock = Stopwatch.StartNew();
            Make(delegate(float x, float z) { return Middle.y; });
            int frames = 0;
            float slowest = 0f;
            while (frames < 900 && !Fit(drawing))
            {
                Stopwatch one = Stopwatch.StartNew();
                drawing.Watch(eye, false);
                drawing.Build(3f);
                slowest = Mathf.Max(slowest, (float)one.Elapsed.TotalMilliseconds);
                frames++;
                if (frames % 50 == 0) yield return null;
            }
            Check(frames < 150, "after the ground was changed below all of them, they were shaped again in " + frames + " frames of at most " + slowest.ToString("0.0") + " ms");
            Make(Hill);
            yield return Clear();
        }

        /// <summary>Whether everything that is shown fits the ground as it is now.</summary>
        private static bool Fit(Drawing drawing)
        {
            if (!drawing.Build(0f)) return false;
            System.Reflection.MethodInfo same = typeof(Drawing).GetMethod("IsAsBefore", Hidden);
            foreach (object s in (IList)typeof(Drawing).GetField("_sloping", Hidden).GetValue(drawing)) if (!(bool)same.Invoke(drawing, new object[] { s })) return false;
            return true;
        }
    }
}
