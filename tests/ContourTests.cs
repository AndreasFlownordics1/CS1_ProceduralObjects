using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>Tries what gives something flat the outline the player has clicked.</summary>
    internal static class ContourTests
    {
        public static void Run()
        {
            Round();
            Squares();
            Rows();
            Others();
            Clicks();
        }

        /// <summary>A round surface with a middle, such as the ploppable ones have.</summary>
        private static Contour Circle(int n, out Vector3[] points, out int[] triangles)
        {
            points = new Vector3[n + 1];
            List<int> t = new List<int>();
            for (int i = 0; i < n; i++)
            {
                double a = 2.0 * Math.PI * i / n;
                points[i] = new Vector3(8f * (float)Math.Sin(a), 0.1f, 8f * (float)Math.Cos(a));
                t.AddRange(new int[] { i, (i + 1) % n, n });
            }
            points[n] = new Vector3(0f, 0.1f, 0f);
            triangles = t.ToArray();
            return Contour.Of(points, triangles, null);
        }

        /// <summary>The area of all triangles together, in square meters, and the least of any of them.</summary>
        private static float Covered(Vector3[] at, int[] of, int[] triangles, out float least)
        {
            float all = 0f, turned = 0f;
            least = float.MaxValue;
            for (int t = 0; t < triangles.Length; t += 3)
            {
                Vector3 a = at[of[triangles[t]]], b = at[of[triangles[t + 1]]] - a, c = at[of[triangles[t + 2]]] - a;
                float area = (b.z * c.x - b.x * c.z) / 2f;
                all += area;
                turned += Math.Abs(area);
                least = Math.Min(least, area);
            }
            return Math.Abs(all - turned) < 0.01f || Math.Abs(all + turned) < 0.01f ? Math.Abs(all) : -1f;
        }

        private static List<Vector3> At(params float[] places)
        {
            List<Vector3> all = new List<Vector3>();
            for (int i = 0; i < places.Length; i += 2) all.Add(new Vector3(places[i], 3f, places[i + 1]));
            return all;
        }

        /// <summary>Whether each place that was clicked has a corner, and nothing is covered twice or outside.</summary>
        private static bool Fits(Contour c, int[] triangles, List<Vector3> corners, float area)
        {
            Contour.Drawn d = c.Draw(corners, Vector2.up);
            float least;
            if (d.Crosses || d.Spills || Math.Abs(d.Area - area) > area * 0.001f || Math.Abs(Covered(d.Places, c.CornerOf, triangles, out least) - area) > area * 0.001f) return false;
            int clicked = 0;
            for (int i = 0; i < d.Places.Length; i++) if (d.Clicked[i]) { clicked++; if (!corners.Exists(delegate(Vector3 p) { return p == d.Places[i]; })) return false; }
            return clicked == corners.Count;
        }

        private static void Round()
        {
            Vector3[] p;
            int[] t;
            Contour c = Circle(28, out p, out t);
            Tests.Check(c != null && c.Count == 28 && c.All == 29, "a round surface has an outline with 28 corners");
            Tests.Check(Fits(c, t, At(0, 0, 10, 0, 10, 20, 0, 20), 200f), "it can be a rectangle");
            Tests.Check(Fits(c, t, At(0, 20, 10, 20, 10, 0, 0, 0), 200f), "also when it is clicked the other way around");
            Tests.Check(Fits(c, t, At(0, 0, 10, 0, 5, 8), 40f), "it can be a triangle");
            Tests.Check(Fits(c, t, At(0, 0, 20, 0, 20, 5, 5, 5, 5, 20, 0, 20), 175f), "it can go around a corner");
            Contour.Drawn d = c.Draw(At(0, 0, 30, 0, 30, 20, 25, 20, 25, 5, 5, 5, 5, 20, 0, 20), Vector2.up);
            Tests.Check(d.Spills && !d.Crosses, "it cannot go around three sides of something, and that is told");
            d = c.Draw(At(0, 0, 10, 10, 10, 0, 0, 10), Vector2.up);
            Tests.Check(d.Crosses, "lines that cross are told");
            List<Vector3> star = new List<Vector3>();
            for (int i = 0; i < 10; i++) star.Add(new Vector3((i % 2 == 0 ? 10f : 5f) * (float)Math.Sin(i * Math.PI / 5), 0f, (i % 2 == 0 ? 10f : 5f) * (float)Math.Cos(i * Math.PI / 5)));
            Tests.Check(Fits(c, t, star, (float)(10 * 0.5 * 10 * 5 * Math.Sin(Math.PI / 5))), "it can be a star");

            // The places it was made with give the shape it was made with.
            bool same = true;
            for (int way = 0; way < 2; way++)
                for (int first = 0; first < 28; first += 9)
                {
                    List<Vector3> made = new List<Vector3>();
                    for (int i = 0; i < 28; i++) made.Add(p[(first + (way == 0 ? i : 28 - i)) % 28] + new Vector3(7000f, 60f, -8000f));
                    d = c.Draw(made, Vector2.up);
                    for (int i = 0; i < 29; i++) same &= Vector3.Distance(d.Places[c.CornerOf[i]] - new Vector3(7000f, 60f, -8000f), p[i]) < 0.004f;
                    same &= !d.Spills && !d.Crosses;
                }
            Tests.Check(same, "its own corners give it its own shape, wherever the player begins and also far away");

            // Just inside a corner, also where the outline goes around something.
            List<Vector3> l = At(0, 0, 20, 0, 20, 5, 5, 5, 5, 20, 0, 20);
            float far = 0.5f / (float)Math.Sqrt(2.0);
            Tests.Check(Vector3.Distance(Contour.Inside(l, 0, 0.5f), new Vector3(far, 3f, far)) < 0.001f && Vector3.Distance(Contour.Inside(l, 3, 0.5f), new Vector3(5f - far, 3f, 5f - far)) < 0.001f, "the inside of a corner is found");
            l.Reverse();
            Tests.Check(Vector3.Distance(Contour.Inside(l, 5, 0.5f), new Vector3(far, 3f, far)) < 0.001f && Vector3.Distance(Contour.Inside(l, 2, 0.5f), new Vector3(5f - far, 3f, 5f - far)) < 0.001f, "also the other way around");

            // The heights lie between the corners.
            d = c.Draw(new List<Vector3> { new Vector3(0f, 0f, 0f), new Vector3(10f, 1f, 0f), new Vector3(10f, 3f, 10f), new Vector3(0f, 2f, 10f) }, Vector2.up);
            bool even = true;
            foreach (Vector3 q in d.Places) even &= Math.Abs(q.y - (q.x * 0.1f + q.z * 0.2f)) < 0.001f;
            Tests.Check(even, "the corners between those that are clicked lie on the lines between them");
        }

        private static void Squares()
        {
            // Two triangles, as the ploppable squares have.
            Vector3[] p = { new Vector3(-8f, 0f, -8f), new Vector3(8f, 0f, -8f), new Vector3(8f, 0f, 8f), new Vector3(-8f, 0f, 8f) };
            int[] t = { 0, 2, 1, 0, 3, 2 };
            Contour c = Contour.Of(p, t, null);
            Tests.Check(c != null && c.Count == 4 && c.All == 4, "a square has four corners");
            Tests.Check(Fits(c, t, At(0, 0, 30, 5, 40, 30, 5, 20), 675f), "it can have four corners anywhere");
            Tests.Check(Fits(c, t, At(0, 0, 10, 0, 5, 8), 40f), "it can have three");
            Tests.Check(Fits(c, t, At(0, 0, 10, 20, 0, 5, -10, 20), 50f) && Fits(c, t, At(10, 20, 0, 5, -10, 20, 0, 0), 50f), "one of its corners can point inwards");
            // The corner in the north east stays there, so that the picture does not turn while it is drawn.
            bool still = true;
            for (int first = 0; first < 4; first++)
                for (int way = 0; way < 2; way++)
                {
                    List<Vector3> made = new List<Vector3>();
                    for (int i = 0; i < 4; i++) made.Add(p[(first + (way == 0 ? i : 4 - i)) % 4] * 2f);
                    Contour.Drawn d = c.Draw(made, Vector2.up);
                    for (int i = 0; i < 4; i++) still &= d.Places[c.CornerOf[i]] == p[i] * 2f;
                }
            Tests.Check(still, "its picture is not turned, wherever the player begins");
            // Turned to the east, its own up is to the east.
            Contour.Drawn east = c.Draw(new List<Vector3> { p[0], p[1], p[2], p[3] }, new Vector2(1f, 0f));
            Tests.Check(east.Places[c.CornerOf[0]] == p[3] && east.Places[c.CornerOf[3]] == p[2] && east.Places[c.CornerOf[1]] == p[0], "it is turned like the object is");

            // The top and the bottom of a slab, cut into triangles in two ways.
            Form box = Shapes.Make(Shapes.Square);
            Contour ours = Contour.Of(box.Points, box.Triangles, null);
            Tests.Check(ours != null && ours.Count == 4, "our own square can be drawn");
            Form cube = Shapes.Make(Shapes.Cube);
            ours = Contour.Of(cube.Points, cube.Triangles, null);
            Tests.Check(ours != null && ours.Count == 4 && ours.All == 4, "a cube has four corners seen from above");
            float[] high = ours.Heights(Array.ConvertAll<Vector3, Vector3>(cube.Points, delegate(Vector3 q) { return new Vector3(q.x, q.y * 0.05f + 7f, q.z); }));
            float least = float.MaxValue, most = float.MinValue, low = float.MaxValue, top = float.MinValue;
            foreach (float h in high) { least = Math.Min(least, h); most = Math.Max(most, h); }
            foreach (Vector3 q in cube.Points) { low = Math.Min(low, q.y); top = Math.Max(top, q.y); }
            Tests.Check(Math.Abs(least) < 1e-5f && Math.Abs(most - (top - low) * 0.05f) < 1e-4f, "it keeps how thick it is");
        }

        private static void Rows()
        {
            // Five rows with five corners each, and nine of them inside.
            List<Vector3> p = new List<Vector3>();
            List<int> t = new List<int>();
            for (int x = 0; x < 5; x++) for (int z = 0; z < 5; z++) p.Add(new Vector3(x, 0f, z));
            for (int x = 0; x < 4; x++) for (int z = 0; z < 4; z++) t.AddRange(new int[] { x * 5 + z, x * 5 + z + 1, x * 5 + z + 5, x * 5 + z + 1, x * 5 + z + 6, x * 5 + z + 5 });
            Contour c = Contour.Of(p.ToArray(), t.ToArray(), null);
            Tests.Check(c != null && c.Count == 16 && c.All == 25, "what is inside is not a corner of the outline");
            Tests.Check(Fits(c, t.ToArray(), At(0, 0, 40, 0, 40, 40, 0, 40), 1600f), "corners inside go along");
            Contour.Drawn d = c.Draw(At(0, 0, 40, 10, 50, 50, 10, 40), Vector2.up);
            bool even = !d.Spills;
            for (int i = 0; i < 25; i++)
            {
                Vector3 to = d.Places[c.CornerOf[i]], from = p[i] / 4f;
                even &= Math.Abs(to.x - (from.x * 40f + from.z * 10f)) < 0.01f && Math.Abs(to.z - (from.x * 10f + from.z * 40f)) < 0.01f;
            }
            Tests.Check(even, "they stay evenly between the others");
        }

        private static void Others()
        {
            // A ring has two outlines, two pieces have one each, and a wall has none.
            List<Vector3> ring = new List<Vector3>();
            List<int> t = new List<int>();
            for (int i = 0; i < 8; i++)
            {
                double a = i * Math.PI / 4;
                Vector3 out_ = new Vector3((float)Math.Sin(a), 0f, (float)Math.Cos(a));
                ring.Add(out_ * 2f);
                ring.Add(out_);
                int k = i * 2, n = (k + 2) % 16;
                t.AddRange(new int[] { k, n, k + 1, n, n + 1, k + 1 });
            }
            Tests.Check(Contour.Of(ring.ToArray(), t.ToArray(), null) == null, "a ring cannot be drawn");
            Vector3[] two = new Vector3[8];
            for (int i = 0; i < 4; i++) two[i] = new Vector3(i == 1 || i == 2 ? 1f : 0f, 0f, i > 1 ? 1f : 0f);
            for (int i = 0; i < 4; i++) two[i + 4] = two[i] + new Vector3(3f, 0f, 0f);
            Tests.Check(Contour.Of(two, new int[] { 0, 2, 1, 0, 3, 2, 4, 6, 5, 4, 7, 6 }, null) == null, "two pieces cannot be drawn");
            // The second one cannot be seen.
            Contour one = Contour.Of(two, new int[] { 0, 2, 1, 0, 3, 2, 4, 6, 5, 4, 7, 6 }, new bool[] { true, true, true, true, false, false, false, false });
            Tests.Check(one != null && one.Count == 4 && one.CornerOf[5] == -1, "what nobody can see does not count");
            Vector3[] wall = Array.ConvertAll<Vector3, Vector3>(two, delegate(Vector3 q) { return new Vector3(q.x, q.z, 0f); });
            Tests.Check(Contour.Of(wall, new int[] { 0, 2, 1, 0, 3, 2 }, null) == null, "a wall cannot be drawn");
            Vector3[] slope = Array.ConvertAll<Vector3, Vector3>(two, delegate(Vector3 q) { return new Vector3(q.x, q.x, q.z); });
            Tests.Check(Contour.Of(slope, new int[] { 0, 2, 1, 0, 3, 2 }, null) == null, "a slope cannot be drawn");
            // A slab with a top that is smaller than its bottom.
            List<Vector3> bevel = new List<Vector3>();
            foreach (float size in new float[] { 2f, 1.8f }) foreach (float side in new float[] { 0f, 1f, 2f, 3f })
                bevel.Add(new Vector3((side == 1f || side == 2f ? size : -size), size == 2f ? 0f : 0.2f, side >= 2f ? size : -size));
            t.Clear();
            t.AddRange(new int[] { 0, 1, 2, 0, 2, 3, 4, 7, 5, 5, 7, 6 });
            for (int i = 0; i < 4; i++) { int n = (i + 1) % 4; t.AddRange(new int[] { i, i + 4, n, n, i + 4, n + 4 }); }
            Contour sloped = Contour.Of(bevel.ToArray(), t.ToArray(), null);
            Tests.Check(sloped != null && sloped.Count == 4 && sloped.All == 8, "the top of a slab can be smaller than its bottom");
            Contour.Drawn d = sloped.Draw(At(-20, -20, 20, -20, 20, 20, -20, 20), Vector2.up);
            Tests.Check(!d.Spills && Vector3.Distance(d.Places[sloped.CornerOf[6]], new Vector3(18f, 3f, 18f)) < 0.01f, "and it stays that much smaller");
        }

        private static void Clicks()
        {
            Outline o = new Outline(4);
            Tests.Check(!o.IsWhole && o.Corners.Count == 0 && !o.Back() && !o.Click(), "nothing is drawn yet");
            o.Point(new Vector3(0f, 0f, 0f), false, false);
            int version = o.Version;
            o.Point(new Vector3(0f, 0f, 0f), false, false);
            Tests.Check(o.Version == version && o.Corners.Count == 1, "the mouse is the next corner");
            Tests.Check(!o.Click() && o.Clicked.Count == 1 && o.Corners.Count == 1, "a click sets it");
            o.Click();
            Tests.Check(o.Clicked.Count == 1, "two clicks at one place are one corner");
            o.Point(new Vector3(5f, 0f, 0f), false, false);
            o.Click();
            o.Point(new Vector3(5f, 0f, 5f), true, true);
            Tests.Check(o.Corners.Count == 3 && o.IsCorner && !o.Closes, "with two corners it cannot be finished");
            Tests.Check(!o.IsJoined(1) && o.IsJoined(2), "the mouse is at a corner of something else");
            o.Click();
            Tests.Check(!o.IsJoined(1) && o.IsJoined(2) && o.IsLast, "and so is what was clicked there");
            o.Point(new Vector3(0.1f, 0f, 0.1f), false, true);
            Tests.Check(o.Closes && o.Corners.Count == 3 && o.Click() && o.Clicked.Count == 3, "a click on the first corner finishes it and sets no other");
            Tests.Check(o.Back() && o.Clicked.Count == 2 && !o.Closes, "the last corner can be taken back");
            o.Point(new Vector3(5f, 0f, 5f), false, false);
            o.Click();
            o.Point(new Vector3(0f, 0f, 5f), false, false);
            Tests.Check(o.Corners.Count == 4 && o.Click() && o.Clicked.Count == 4, "the last corner it can have finishes it");
            o.Point(new Vector3(9f, 0f, 9f), false, false);
            Tests.Check(o.Corners.Count == 4, "there are never more");
            o.Point(null, false, false);
            Tests.Check(o.Mouse == null && o.Corners.Count == 4, "the corners stay when the mouse is elsewhere");
        }
    }
}
