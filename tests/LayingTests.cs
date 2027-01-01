using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>Tries what presses a shape on the ground or against a wall.</summary>
    internal static class LayingTests
    {
        public static void Run()
        {
            Sheets();
            Plates();
            Fences();
            Walls();
        }

        private static float Hill(float x, float z) { return 0.5f * x + 0.1f * z * z; }

        /// <summary>Corners in rows, and the triangles between them.</summary>
        private static Vector3[] Grid(int n, float step, Func<float, float, float> high, out int[] triangles)
        {
            List<Vector3> all = new List<Vector3>();
            List<int> t = new List<int>();
            for (int x = 0; x < n; x++) for (int z = 0; z < n; z++) all.Add(new Vector3(x * step, high(x * step, z * step), z * step));
            for (int x = 0; x + 1 < n; x++)
                for (int z = 0; z + 1 < n; z++)
                {
                    int a = x * n + z;
                    t.AddRange(new int[] { a, a + 1, a + n, a + 1, a + n + 1, a + n });
                }
            triangles = t.ToArray();
            return all.ToArray();
        }

        /// <summary>A box or a floor, with corners in rows on both sides.</summary>
        private static Vector3[] Plate(int n, float step, float thick, float high, out int[] triangles)
        {
            int[] top;
            Vector3[] up = Grid(n, step, delegate(float x, float z) { return high + thick; }, out top);
            List<Vector3> all = new List<Vector3>(up);
            foreach (Vector3 p in up) all.Add(p + Vector3.down * thick);
            List<int> t = new List<int>(top);
            for (int i = 0; i < top.Length; i += 3) t.AddRange(new int[] { up.Length + top[i], up.Length + top[i + 2], up.Length + top[i + 1] });
            for (int i = 0; i + 1 < n; i++)
            {
                int a = i, b = i + 1, u = up.Length;
                t.AddRange(new int[] { a, u + a, b, b, u + a, u + b });
            }
            triangles = t.ToArray();
            return all.ToArray();
        }

        private static float[] Down(Laying l, Func<float, float, float> ground, float before)
        {
            float[] far = new float[l.Lines];
            for (int i = 0; i < far.Length; i++) { Vector3 from = l.From(i, before); far[i] = from.y - ground(from.x, from.z); }
            return far;
        }

        private static bool All(Vector3[] points, Predicate<Vector3> fits) { return Array.TrueForAll(points, fits); }
        private static bool Is(float a, float b) { return Math.Abs(a - b) < 0.002f; }
        private static void Check(bool ok, string name) { Tests.Check(ok, "Laying: " + name); }

        private static void Sheets()
        {
            int[] t;
            Vector3[] flat = Grid(5, 1f, delegate(float x, float z) { return 7f; }, out t);
            Laying l = new Laying(Vector3.down);
            l.Add(flat, t, null);
            Check(l.Lines == 25 && l.IsThin && l.Thick < 0.001f, "a sheet has one line for each corner, and it is thin: " + l.Lines);
            Check(l.Meet(Down(l, Hill, 1f), 1f), "the ground stops it");
            Vector3[] on = l.To(0, 1f, 1f, 0f);
            Check(All(on, delegate(Vector3 p) { return Is(p.y, Hill(p.x, p.z)); }), "every corner of a sheet comes to lie on the ground");
            Check(All(l.To(0, 1f, 1f, 0.25f), delegate(Vector3 p) { return Is(p.y, Hill(p.x, p.z) + 0.25f); }), "or a little above it");
            Check(All(l.To(0, 0.5f, 1f, 0f), delegate(Vector3 p) { return Is(p.y, (7f + Hill(p.x, p.z)) / 2f); }), "or only halfway down");
            Check(All(l.To(0, 0f, 1f, 0f), delegate(Vector3 p) { return p.y == 7f; }), "or not at all");

            // It has been moved after that, and is laid down once more.
            Vector3[] moved = Array.ConvertAll<Vector3, Vector3>(on, delegate(Vector3 p) { return p + new Vector3(2f, 3f, 1f); });
            l = new Laying(Vector3.down);
            l.Add(moved, t, null);
            l.Meet(Down(l, Hill, 1f), 1f);
            Check(l.IsThin && All(l.To(0, 1f, 1f, 0f), delegate(Vector3 p) { return Is(p.y, Hill(p.x, p.z)); }), "and it fits again after it has been moved");

            // With a second side that is seen from below.
            List<int> two = new List<int>(t);
            for (int i = 0; i < t.Length; i += 3) two.AddRange(new int[] { t[i], t[i + 2], t[i + 1] });
            l = new Laying(Vector3.down);
            l.Add(moved, two.ToArray(), null);
            Check(l.IsThin, "a sheet with two sides is still a sheet");
            l = new Laying(Vector3.down);
            l.Add(Array.ConvertAll<Vector3, Vector3>(flat, delegate(Vector3 p) { return new Vector3(p.x, p.y + p.x * 0.3f, p.z); }), t, null);
            Check(l.IsThin, "and so is one that leans");

            // A marking with letters that lie a centimeter over the rest.
            float[] before = new float[flat.Length];
            for (int i = 0; i < before.Length; i++) before[i] = i % 3 == 0 ? 0f : 0.01f;
            l = new Laying(Vector3.down);
            l.Add(moved, t, before);
            l.Meet(Down(l, Hill, 1f), 1f);
            on = l.To(0, 1f, 1f, 0f);
            bool layers = true;
            for (int i = 0; i < on.Length; i++) layers &= Math.Abs(on[i].y - Hill(on[i].x, on[i].z) - before[i]) < 0.0005f;
            Check(l.IsThin && layers && Is(l.Thick, 0.01f), "flat layers stay over each other");

            // One square over a hill that is 2 m high in its middle.
            Vector3[] square = Grid(2, 4f, delegate(float x, float z) { return 5f; }, out t);
            Func<float, float, float> top = delegate(float x, float z) { return Math.Max(0f, 2f - (float)Math.Sqrt((x - 2f) * (x - 2f) + (z - 2f) * (z - 2f))); };
            l = new Laying(Vector3.down);
            l.Add(square, t, null);
            l.Meet(Down(l, top, 1f), 1f);
            float[] far = new float[l.Spots];
            for (int i = 0; i < far.Length; i++) { Vector3 from = l.FromSpot(i, 1f); far[i] = from.y - top(from.x, from.z); }
            Check(far.Length == 7 && Is(l.Through(far, 1f, 1f, 1f, 0f), 2f) && Is(l.Through(far, 1f, 1f, 1f, 0.5f), 1.5f), "it is known how far a hill comes through between the corners: " + l.Through(far, 1f, 1f, 1f, 0f));
            Check(Is(l.Through(far, 1f, 0.5f, 1f, 0f), 0f), "and that nothing does while it still hangs above it");
        }

        private static void Plates()
        {
            int[] t;
            Vector3[] plate = Plate(5, 1f, 0.2f, 10f, out t);
            Laying l = new Laying(Vector3.down);
            l.Add(plate, t, null);
            Check(l.Lines == 25 && l.IsThin && Is(l.Thick, 0.2f), "a plate shares its lines between both sides: " + l.Lines + ", " + l.Thick);
            l.Meet(Down(l, Hill, 1f), 1f);
            Vector3[] on = l.To(0, 1f, 1f, 0f);
            Check(All(Part(on, 0, 25), delegate(Vector3 p) { return Is(p.y, Hill(p.x, p.z) + 0.2f); }) && All(Part(on, 25, 25), delegate(Vector3 p) { return Is(p.y, Hill(p.x, p.z)); }), "it lies on the ground, and is as thick as before");
            Check(All(l.To(0, 1f, 0f, 0f), delegate(Vector3 p) { return Is(p.y, Hill(p.x, p.z)); }), "or as flat as the ground");
            l = new Laying(Vector3.down);
            l.Add(Array.ConvertAll<Vector3, Vector3>(on, delegate(Vector3 p) { return p + new Vector3(-1f, 5f, 2f); }), t, null);
            l.Meet(Down(l, Hill, 1f), 1f);
            on = l.To(0, 1f, 1f, 0f);
            Check(l.IsThin && All(Part(on, 25, 25), delegate(Vector3 p) { return Is(p.y, Hill(p.x, p.z)); }) && All(Part(on, 0, 25), delegate(Vector3 p) { return Is(p.y, Hill(p.x, p.z) + 0.2f); }), "the same after it has been moved");

            // One that leans is a body, and not a sheet.
            l = new Laying(Vector3.down);
            Quaternion lean = Movement.About(Vector3.right, 20f);
            Vector3[] leans = Array.ConvertAll<Vector3, Vector3>(plate, delegate(Vector3 p) { return lean * p; });
            l.Add(leans, t, null);
            l.Meet(Down(l, delegate(float x, float z) { return 0f; }, 1f), 1f);
            on = l.To(0, 1f, 1f, 0f);
            float least = float.MaxValue;
            foreach (Vector3 p in on) least = Math.Min(least, p.y);
            Check(!l.IsThin && Is(least, 0f) && Is((on[7] - on[3]).magnitude, (leans[7] - leans[3]).magnitude), "a plate that leans keeps its shape on level ground");
        }

        private static Vector3[] Part(Vector3[] all, int from, int count)
        {
            Vector3[] some = new Vector3[count];
            Array.Copy(all, from, some, 0, count);
            return some;
        }

        private static void Fences()
        {
            // Three posts, and a rail that hangs between them.
            List<Vector3> c = new List<Vector3>();
            for (int i = 0; i < 3; i++) { c.Add(new Vector3(i * 2f, 0f, 0f)); c.Add(new Vector3(i * 2f, 1f, 0f)); }
            c.Add(new Vector3(1f, 0.8f, 0f));
            c.Add(new Vector3(3f, 0.8f, 0f));
            Laying l = new Laying(Vector3.down);
            l.Add(c.ToArray(), new int[] { 0, 1, 6, 6, 1, 3, 3, 2, 6, 2, 3, 7, 7, 3, 5, 5, 4, 7 }, null);
            l.Meet(Down(l, delegate(float x, float z) { return 50f + x; }, 1f), 1f);
            Vector3[] on = l.To(0, 1f, 1f, 0f);
            Check(!l.IsThin && Is(on[0].y, 50f) && Is(on[2].y, 52f) && Is(on[4].y, 54f) && Is(on[5].y, 55f) && Is(on[6].y, 51.8f) && Is(on[7].y, 53.8f), "a fence follows the slope, and its rail stays as high above the ground: " + on[6].y + ", " + on[7].y);

            // A sign on a pole is one thing.
            int[] t;
            Vector3[] sign = Grid(2, 1f, delegate(float x, float z) { return 3f; }, out t);
            l = new Laying(Vector3.down);
            l.Add(c.ToArray(), new int[] { 0, 1, 6 }, null);
            l.Add(sign, t, null);
            l.Meet(Down(l, delegate(float x, float z) { return 10f; }, 1f), 1f);
            Check(!l.IsThin && All(l.To(1, 1f, 1f, 0f), delegate(Vector3 p) { return Is(p.y, 13f); }), "what stands on something else stays on it when they are laid down together");
        }

        private static void Walls()
        {
            int[] t;
            Vector3[] sign = Grid(5, 0.5f, delegate(float x, float z) { return 0f; }, out t);
            // Upright, 2 m wide and high, and the wall behind it is at 3 m. The last row goes past its edge, where the next thing is 40 m away.
            sign = Array.ConvertAll<Vector3, Vector3>(sign, delegate(Vector3 p) { return new Vector3(p.x, p.z, 0f); });
            Laying l = new Laying(Vector3.forward);
            l.Add(sign, t, null);
            float[] far = new float[l.Lines];
            for (int i = 0; i < far.Length; i++)
            {
                Vector3 from = l.From(i, 1f);
                far[i] = from.x > 1.9f ? from.y > 1.9f ? float.NaN : 41f : 4f + (from.x > 0.9f ? 0.3f : 0f);
            }
            Check(l.Meet(far, 1f), "a wall stops it");
            Vector3[] on = l.To(0, 1f, 1f, 0.01f);
            Check(All(on, delegate(Vector3 p) { return Is(p.z, (p.x > 0.9f ? 3.3f : 3f) - 0.01f); }), "what goes past the edge of a wall goes as far as the corners beside it");
            // A pole stands before the middle of it.
            for (int i = 0; i < far.Length; i++)
            {
                Vector3 from = l.From(i, 1f);
                far[i] = Is(from.x, 1f) && Is(from.y, 1f) ? 2f : 4f;
            }
            l.Meet(far, 1f);
            Check(All(l.To(0, 1f, 1f, 0f), delegate(Vector3 p) { return Is(p.z, Is(p.x, 1f) && Is(p.y, 1f) ? 1f : 3f); }), "a pole before the wall holds back only the corner that meets it");
            Check(!l.Meet(Array.ConvertAll<float, float>(far, delegate(float f) { return float.NaN; }), 1f) && All(l.To(0, 1f, 1f, 0f), delegate(Vector3 p) { return p.z == 0f; }), "it stays where it is when there is nothing");
            // Behind the wall already.
            l.Meet(Array.ConvertAll<float, float>(far, delegate(float f) { return 0.4f; }), 1f);
            Check(All(l.To(0, 1f, 1f, 0f), delegate(Vector3 p) { return Is(p.z, -0.6f); }), "and it comes out of a wall that it stood in");
        }
    }
}
