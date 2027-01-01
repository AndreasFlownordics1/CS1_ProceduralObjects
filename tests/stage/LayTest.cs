using System;
using System.Collections;
using System.Collections.Generic;
using CS1ProceduralObjects;
using ICities;
using UnityEngine;
using Input = CS1ProceduralObjects.Input;

namespace Bench
{
    /// <summary>Lays things on a hill, on a roof, up under a roof and against a wall.</summary>
    public class LayTest : HandTest
    {
        private const string Grass = "1258125733.R69 Ploppable Grass Circle16_Data", Net = "1368624040.(JP fence) White Net 16m_Data", Mark = "927916115.Airport_Stopbar_Large_Dash_Data", Hangar = "1107052193.R69 Airport Hangar_Data";
        private static readonly Vector3 Middle = new Vector3(0f, 60f, 0f);
        private readonly Dictionary<string, byte[]> _stored = new Dictionary<string, byte[]>();
        private readonly Dictionary<string, Packages.Thing> _things = new Dictionary<string, Packages.Thing>();
        private GameCity _city;

        private byte[] Now { get { return Record.WriteObjects(City.Record.Objects); } }

        private static float Hill(float x, float z) { return Middle.y + 2.2f * Mathf.Exp(-((x - 1f) * (x - 1f) + z * z) / 40f) + 0.6f * Mathf.Sin(x * 0.45f) * Mathf.Cos(z * 0.3f); }

        protected override IEnumerator Play()
        {
            Longest = 330f;
            Ground.Height = delegate(Vector3 p) { return Hill(p.x, p.z); };
            _city = GameCity.Under(Screen);
            MakeGround(Vector3.zero, Hill);
            foreach (string from in new string[] { "Coop-Bird", "Haneda29" }) foreach (Packages.Thing t in new Packages(Land, Setup[3] + "/bin/bench/" + from + ".assets.bin").Things) _things[t.Name] = t;
            foreach (string name in new string[] { Grass, Net, Mark }) _city.Prop(name, _things[name].Mesh, _things[name].Material, false, 1f, 1f);
            _city.House(Hangar, _things[Hangar].Mesh, _things[Hangar].Material, 14, 8);
            _city.Prop("Board", Board(24, 16, 0.25f, 0.04f), Checks(), false, 1f, 1f);
            yield return Open(_stored, LoadMode.NewGame, "Hills");
            View();
            yield return PointAway();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            if (Wants("Sheet")) yield return OfGrass();
            if (Wants("Marking")) yield return OnSlab();
            if (Wants("Fence")) yield return Fence();
            if (Wants("Wall")) yield return Wall();
            if (Wants("Above")) yield return Above();
            if (Wants("Group")) yield return Group();
            if (Wants("Many")) yield return Many();
            if (Wants("Saved")) yield return Saved();
            if (Wants("Quick")) yield return Quick();
            yield return Leave();
        }

        private void View() { Look(Middle + new Vector3(-9f, 9f, -15f), Middle + new Vector3(-1.5f, 0.8f, 0f)); }

        /// <summary>A board that lies down, with corners in rows, and a front, a back and a rim.</summary>
        private static Mesh Board(int wide, int deep, float step, float thick)
        {
            List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            for (int side = 1; side >= -1; side -= 2)
            {
                int first = p.Count;
                for (int x = 0; x <= wide; x++)
                    for (int z = 0; z <= deep; z++)
                    {
                        p.Add(new Vector3((x - wide / 2f) * step, side > 0 ? thick : 0f, (z - deep / 2f) * step));
                        n.Add(Vector3.up * side);
                        uv.Add(new Vector2((float)x / wide, (float)z / deep));
                    }
                for (int x = 0; x < wide; x++)
                    for (int z = 0; z < deep; z++)
                    {
                        int a = first + x * (deep + 1) + z, b = a + 1, c = a + deep + 1, d = c + 1;
                        t.AddRange(side > 0 ? new int[] { a, b, d, a, d, c } : new int[] { a, d, b, a, c, d });
                    }
            }
            Vector3[] around = { Vector3.left, Vector3.right, Vector3.back, Vector3.forward };
            foreach (Vector3 way in around)
            {
                bool along = way.x == 0f;
                int count = along ? wide : deep, first = p.Count;
                for (int i = 0; i <= count; i++)
                    for (int k = 0; k < 2; k++)
                    {
                        float at = (i - count / 2f) * step, edge = (along ? deep : wide) / 2f * step;
                        p.Add(new Vector3(along ? at : way.x * edge, k * thick, along ? way.z * edge : at));
                        n.Add(way);
                        uv.Add(new Vector2((float)i / count, 0.02f * k));
                    }
                for (int i = 0; i < count; i++)
                {
                    int a = first + i * 2, b = a + 1, c = a + 2, d = a + 3;
                    bool turned = Vector3.Dot(Vector3.Cross(p[b] - p[a], p[c] - p[a]), way) < 0f;
                    t.AddRange(turned ? new int[] { a, c, b, b, c, d } : new int[] { a, b, c, b, d, c });
                }
            }
            Mesh m = new Mesh { name = "Board", vertices = p.ToArray(), normals = n.ToArray(), uv = uv.ToArray(), triangles = t.ToArray() };
            m.tangents = Array.ConvertAll<Vector3, Vector4>(m.vertices, delegate(Vector3 v) { return new Vector4(1f, 0f, 0f, -1f); });
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Squares in two colors, so that every bend can be seen.</summary>
        private Material Checks()
        {
            Texture2D squares = new Texture2D(96, 64, TextureFormat.RGB24, true);
            for (int x = 0; x < 96; x++) for (int y = 0; y < 64; y++) squares.SetPixel(x, y, (x / 8 + y / 8) % 2 == 0 ? new Color(0.85f, 0.35f, 0.2f) : new Color(0.95f, 0.92f, 0.85f));
            squares.Apply();
            return new Material(Concrete.Make(Land.Named)) { mainTexture = squares };
        }

        private IEnumerator Fold()
        {
            S.Panel.Show(Page.Size);
            yield return Frames(2);
            if (Labeled(Text.Lays[1]) == null) yield return Click(Labeled(Text.Lay));
            yield return Frames(3);
        }

        private IEnumerator Lay(Against on)
        {
            yield return Click(Labeled(Text.Lays[(int)on]));
            yield return Frames(3);
        }

        private IEnumerator Undo() { yield return Key(KeyCode.Z, EventModifiers.Control); yield return Frames(2); }

        private IEnumerator OfGrass()
        {
            StoredObject grass = Put(Grass, false, Middle + new Vector3(0f, 3.2f, 0f), Quaternion.Euler(0f, 30f, 0f));
            yield return Frames(3);
            S.Panel.Show(Page.Size);
            yield return PointAway();
            byte[] before = Now;
            Check(Labeled(Text.Lay) != null, "a surface can be laid on something");
            yield return Look("1 a surface above a hill");
            yield return Fold();
            Check(Labeled(Text.Lays[3]) != null && Labeled(Text.OnRoofs) != null && !Says(Text.LayGap), "the line folds out");
            yield return Look("2 the line");
            Fits("with the line");
            yield return Lay(Against.Below);
            float off = Off(Points(grass), delegate(Vector3 p) { return p.y - Hill(p.x, p.z) - 0.05f; });
            Check(off < 0.002f && E.CanUndo == Text.StepLay && S.LaidNow != null, "every corner of it lies on the hill: " + Say(off));
            Check(Says(Text.LayGap) && Says(Text.LayMuch) && !Says(Text.LayThick), "the gap can be changed now, and it has no thickness");
            Fits("with all rows");
            yield return PointAway();
            yield return Look("3 laid on the hill");

            Vector3[] stoodAt = null;
            byte[] laid = Now;
            Check(Says(string.Format(Text.GroundThrough, Units.Length(S.LaidNow.Through), S.LaidNow.Corners)) && S.LaidNow.Through > 0.3f, "the panel tells that the hill comes through between the corners: " + Say(S.LaidNow.Through) + ", " + S.LaidNow.Corners);
            yield return Undo();
            stoodAt = Points(grass);
            yield return Lay(Against.Below);
            yield return TypeIn(Text.LayGap, "0.5");
            off = Off(Points(grass), delegate(Vector3 p) { return p.y - Hill(p.x, p.z) - 0.5f; });
            Check(off < 0.002f, "half a meter above it: " + Say(off));
            yield return TypeIn(Text.LayMuch, "50");
            off = Off(Points(grass), delegate(Vector3 p) { return p.y - (Hill(p.x, p.z) + 0.5f + stoodAt[0].y) / 2f; });
            Check(off < 0.01f, "halfway between that and how it was: " + Say(off));
            yield return Look("4 half of the way");
            yield return Undo();
            Check(Same(before, Now), "all of that is one step");
            yield return Key(KeyCode.Y, EventModifiers.Control);
            yield return Frames(2);
            yield return Lay(Against.Nothing);
            Check(Same(before, Now) && S.LaidNow == null, "Nothing takes it back too");
            yield return Lay(Against.Below);
            Check(Same(laid, Now), "and below is as it was the first time");

            // After a move it is laid down once more.
            Vector3 stood = S.Foot;
            E.Carry(Text.StepMove, new Vector3(-3f, 2f, 1.5f), Quaternion.Euler(0f, 40f, 0f), stood);
            E.End();
            yield return Frames(2);
            Check(S.LaidNow == null && !Says(Text.LayGap), "after a move the line is as it was at first");
            yield return Lay(Against.Below);
            off = Off(Points(grass), delegate(Vector3 p) { return p.y - Hill(p.x, p.z) - 0.05f; });
            Check(off < 0.002f, "and it fits the ground there as well: " + Say(off));
            yield return PointAway();
            yield return Look("5 laid down again somewhere else");
            yield return Lay(Against.Above);
            Check(S.Message == Text.LayNothing[2] && Off(Points(grass), delegate(Vector3 p) { return p.y - Hill(p.x, p.z) - 0.05f; }) > 0.5f, "there is nothing above it, so it goes back to how it was before: " + S.Message);
            yield return Clear();
        }

        /// <summary>A flat marking that comes down on the ground and on a slab that lies there.</summary>
        private IEnumerator OnSlab()
        {
            StoredObject slab = Box(new Vector3(0f, Middle.y + 1f, 0f), new Vector3(8f, 1.6f, 8f));
            StoredObject mark = Put(Mark, false, Middle + new Vector3(0f, 6f, 0f), Quaternion.Euler(0f, 90f, 0f));
            Look(Middle + new Vector3(-8f, 13f, -22f), Middle + new Vector3(-1f, 1f, 0f));
            yield return Fold();
            yield return Lay(Against.Below);
            float top = Middle.y + 2.6f;
            Converter<Vector3, float> under = delegate(Vector3 p) { return Mathf.Abs(p.x) < 4f && Mathf.Abs(p.z) < 4f ? Mathf.Max(top, Hill(p.x, p.z)) : Hill(p.x, p.z); };
            Vector3[] points = Points(mark);
            float off = Off(points, delegate(Vector3 p) { return Mathf.Abs(Mathf.Abs(p.x) - 4f) < 0.05f ? 0f : p.y - under(p); });
            Check(off < 0.062f && off > 0.055f && Says(Text.LayThick), "a marking comes down on a slab, and on the ground beside it, with its letters a centimeter over the rest: " + Say(off));
            yield return PointAway();
            yield return Look("6 a marking on a slab");
            yield return Click(Labeled(Text.OnRoofs));
            yield return Frames(3);
            off = Off(Points(mark), delegate(Vector3 p) { return p.y - Hill(p.x, p.z); });
            Check(off < 0.062f && S.LaidNow != null, "or only on the ground, below the slab: " + Say(off));
            yield return Click(Labeled(Text.OnRoofs));
            yield return Frames(3);
            Check(Off(Points(mark), delegate(Vector3 p) { return Mathf.Abs(Mathf.Abs(p.x) - 4f) < 0.05f ? 0f : p.y - under(p); }) < 0.062f, "and on the slab again");
            yield return Clear();
        }

        private IEnumerator Fence()
        {
            StoredObject net = Put(Net, false, new Vector3(-2f, Middle.y + 5f, -3f), Quaternion.Euler(0f, 90f, 0f));
            View();
            yield return Fold();
            yield return PointAway();
            yield return Look("7 a fence above the ground");
            Vector3[] was = Points(net);
            float low = float.MaxValue;
            foreach (Vector3 p in was) low = Mathf.Min(low, p.y);
            yield return Lay(Against.Below);
            Vector3[] now = Points(net);
            float most = 0f, aside = 0f;
            for (int i = 0; i < now.Length; i++)
            {
                most = Mathf.Max(most, Mathf.Abs(now[i].y - Hill(now[i].x, now[i].z) - (was[i].y - low)));
                aside = Mathf.Max(aside, Mathf.Abs(now[i].x - was[i].x) + Mathf.Abs(now[i].z - was[i].z));
            }
            Check(most < 0.002f && aside < 0.002f, "a fence follows the hill, and every part of it is as high above the ground as it was above its feet: " + Say(most) + ", " + Say(aside));
            yield return PointAway();
            yield return Look("8 the fence on the hill");

            // Moved and laid down again, it is not bent twice. The same goes for a copy.
            for (int i = 0; i < 3; i++)
            {
                if (i == 1) S.Copy();
                // The copy is taken away from the other one, because it would climb over it.
                E.Carry(Text.StepMove, new Vector3(i == 0 ? 4f : -1f, i == 2 ? -4f : 3f, i == 1 ? 6f : 1f), Quaternion.Euler(0f, i == 0 ? 25f : 0f, 0f), S.Foot);
                E.End();
                yield return Frames(2);
                yield return Lay(Against.Below);
                now = Points(E.Main);
                most = 0f;
                for (int k = 0; k < now.Length; k++) most = Mathf.Max(most, Mathf.Abs(now[k].y - Hill(now[k].x, now[k].z) - (was[k].y - low)));
                Check(most < 0.002f && E.Main == net == (i == 0), new string[] { "it is not bent twice when it is laid down somewhere else", "and neither is a copy", "nor something that has come below the ground" }[i] + ": " + Say(most));
            }
            yield return PointAway();
            yield return Look("8 the fence and its copy");
            yield return Clear();
        }

        private IEnumerator Wall()
        {
            Ground.Height = delegate { return Middle.y; };
            Look(Middle + new Vector3(-5f, 4.5f, -9f), Middle + new Vector3(0f, 1.8f, 2f));
            Box(new Vector3(-1f, Middle.y, 3f), new Vector3(6f, 5f, 1f));
            Box(new Vector3(-1.6f, Middle.y, 2.4f), new Vector3(0.7f, 5f, 0.4f));
            StoredObject board = Put("Board", false, new Vector3(0f, Middle.y + 2.4f, 0.4f), Quaternion.Euler(-90f, 0f, 0f));
            yield return Fold();
            yield return PointAway();
            yield return Look("9 a board before a wall");
            byte[] before = Now;
            yield return Lay(Against.Behind);
            float front = 2.5f, pillar = 2.2f;
            float off = Off(Points(board), delegate(Vector3 p)
            {
                // The pillar ends between two corners.
                float x = Mathf.Abs(p.x + 1.6f);
                float back = x < 0.34f ? pillar : front;
                return x > 0.34f && x < 0.36f ? 0f : Mathf.Min(Mathf.Abs(p.z - back), Mathf.Abs(p.z - back + 0.04f));
            });
            Check(off < 0.003f && S.LaidNow != null && Labeled(Text.LayThick) != null, "a board lies against the wall and around the pillar, also where it goes past the end of the wall: " + Say(off));
            yield return PointAway();
            yield return Look("10 the board on the wall");
            Look(Middle + new Vector3(6f, 3f, -5f), Middle + new Vector3(0f, 2.2f, 2f));
            yield return Frames(2);
            yield return Look("11 from the side");
            yield return TypeIn(Text.LayThick, "0");
            off = Off(Points(board), delegate(Vector3 p) { return Mathf.Abs(Mathf.Abs(p.x + 1.6f) - 0.35f) < 0.01f ? 0f : p.z - (Mathf.Abs(p.x + 1.6f) < 0.34f ? pillar : front); });
            Check(off < 0.003f, "or as flat as paint: " + Say(off));
            yield return Undo();
            Check(Same(before, Now), "undo takes it off the wall");
            // From the other side there is nothing behind it.
            Look(Middle + new Vector3(0f, 3f, 12f), Middle + new Vector3(0f, 2.2f, 0f));
            yield return Frames(2);
            yield return Lay(Against.Behind);
            Check(S.Message == Text.LayNothing[3] && Same(before, Now), "from the other side there is nothing behind it: " + S.Message);
            yield return Clear();
        }

        private IEnumerator Above()
        {
            Ground.Height = delegate { return Middle.y; };
            Look(Middle + new Vector3(-8f, 2.2f, -10f), Middle + new Vector3(0f, 2.4f, 0f));
            Box(new Vector3(0f, Middle.y + 4f, 0f), new Vector3(8f, 0.4f, 6f));
            StoredObject board = Put("Board", false, new Vector3(0f, Middle.y + 1.5f, 0f), Quaternion.identity);
            yield return Fold();
            yield return Lay(Against.Above);
            float off = Off(Points(board), delegate(Vector3 p) { return Mathf.Min(Mathf.Abs(p.y - Middle.y - 4f), Mathf.Abs(p.y - Middle.y - 3.96f)); });
            Check(off < 0.002f, "a board goes up under a roof: " + Say(off));
            yield return PointAway();
            yield return Look("12 under a roof");
            yield return Clear();
        }

        /// <summary>A board on two posts is one thing.</summary>
        private IEnumerator Group()
        {
            Ground.Height = delegate(Vector3 p) { return Hill(p.x, p.z); };
            View();
            StoredObject a = Box(new Vector3(-5f, Middle.y + 4f, -2f), new Vector3(0.2f, 3f, 0.2f)), b = Box(new Vector3(0f, Middle.y + 4f, -2f), new Vector3(0.2f, 3f, 0.2f));
            StoredObject board = Put("Board", false, new Vector3(-2.5f, Middle.y + 7f, -2.12f), Quaternion.Euler(-90f, 0f, 0f));
            E.Choose(a, b, board);
            S.MakeGroup();
            yield return Fold();
            Vector3[] was = Points(board);
            yield return Lay(Against.Below);
            Vector3[] now = Points(board);
            float most = 0f;
            for (int i = 0; i < now.Length; i++) most = Mathf.Max(most, Mathf.Abs(now[i].y - Hill(now[i].x, now[i].z) - (was[i].y - Middle.y - 4f)));
            Check(most < 0.002f, "a sign on two posts stays on its posts: " + Say(most));
            most = Off(Points(a), delegate(Vector3 p) { float up = p.y - Hill(p.x, p.z); return Mathf.Min(Mathf.Abs(up), Mathf.Abs(up - 3f)); });
            Check(most < 0.002f, "and the posts stand on the hill: " + Say(most));
            yield return PointAway();
            yield return Look("13 a sign on posts");
            E.Carry(Text.StepMove, new Vector3(3f, 1f, 1.5f), Quaternion.Euler(0f, -30f, 0f), S.Foot);
            E.End();
            yield return Frames(2);
            yield return Lay(Against.Below);
            now = Points(board);
            most = 0f;
            for (int i = 0; i < now.Length; i++) most = Mathf.Max(most, Mathf.Abs(now[i].y - Hill(now[i].x, now[i].z) - (was[i].y - Middle.y - 4f)));
            Check(most < 0.002f, "somewhere else it is not bent twice: " + Say(most));
            yield return Clear();
        }

        private IEnumerator Many()
        {
            List<StoredObject> all = new List<StoredObject>();
            for (int i = 0; i < 30; i++) all.Add(Box(new Vector3((i % 6 - 3f) * 1.6f, Middle.y + 4f + i * 0.05f, (i / 6 - 2f) * 1.6f), new Vector3(1.2f, 0.5f, 1.2f)));
            E.Choose(all);
            yield return Fold();
            yield return Lay(Against.Below);
            float most = 0f;
            foreach (StoredObject o in all) most = Mathf.Max(most, Off(Points(o), delegate(Vector3 p) { float up = p.y - Hill(p.x, p.z); return Mathf.Min(Mathf.Abs(up), Mathf.Abs(up - 0.5f)); }));
            Check(most < 0.002f, "thirty boxes each lie on the ground below them: " + Say(most));
            Fits("with thirty boxes");
            yield return PointAway();
            yield return Look("14 thirty boxes");
            yield return Clear();
        }

        private IEnumerator Saved()
        {
            Put(Grass, false, Middle + new Vector3(0f, 3.2f, 0f), Quaternion.Euler(0f, 30f, 0f));
            S.LayOn(Against.Below);
            yield return Frames(2);
            Vector3[] was = Points(E.Main);
            byte[] before = Now;
            yield return Save();
            yield return Leave();
            yield return Open(_stored, LoadMode.LoadGame, "Hills");
            Check(Same(before, Now), "a city keeps the shape");
            View();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            E.Choose(City.Record.Objects[0]);
            yield return Frames(3);
            Vector3[] now = Points(E.Main);
            float most = 0f;
            for (int i = 0; i < now.Length; i++) most = Mathf.Max(most, Vector3.Distance(was[i], now[i]));
            Check(most < 0.0001f, "and every point of it is in the same place: " + Say(most));
            yield return Clear();
        }

        private IEnumerator Quick()
        {
            foreach (string name in new string[] { Net, Hangar })
            {
                StoredObject o = Put(name, name == Hangar, new Vector3(0f, Middle.y + 6f, 0f), Quaternion.identity);
                yield return Frames(3);
                System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew();
                S.LayOn(Against.Below);
                float first = (float)w.Elapsed.TotalMilliseconds;
                w = System.Diagnostics.Stopwatch.StartNew();
                S.ChangeLaid(delegate(Studio.Laid l) { l.Gap = 0.1f; });
                Note("Laying " + name + " with " + S.LaidNow.Corners + " corners down takes " + first.ToString("0.0") + " ms, and each step of a slider " + w.Elapsed.TotalMilliseconds.ToString("0.0") + " ms.");
                E.End();
                Look(Middle + new Vector3(-50f, 45f, -70f), Middle);
                yield return Frames(2);
                if (name == Hangar) yield return Look("15 a hangar on a hill");
                yield return Clear();
            }
        }
    }
}
