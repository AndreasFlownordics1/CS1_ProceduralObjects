using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>Corners, edges and sides: how they are found in a shape, and where they go when they are changed.</summary>
    internal static class CornerTests
    {
        public static void Run()
        {
            Box();
            Flat();
            Round();
            Pulled();
            Apart();
            Pointing();
            Tidying();
            OnTheGround();
            Caged();
            Light();
            Ways();
        }

        private static void Check(bool ok, string name) { Tests.Check(ok, name); }
        private static bool Near(Vector3 a, Vector3 b) { return (a - b).magnitude < 0.001f; }
        private static Solid Of(Form f) { return new Solid(f.Points, f.Points, f.Triangles, null, null, null); }
        private static string Say(Solid s) { return s.Corners.Length + " corners, " + s.Edges.Length + " edges, " + s.Sides.Length + " sides"; }

        /// <summary>The corner at a place.</summary>
        private static int At(Solid s, float x, float y, float z)
        {
            for (int i = 0; i < s.Corners.Length; i++) if (Near(s.Corners[i], new Vector3(x, y, z))) return i;
            return Solid.None;
        }

        private static int Facing(Solid s, Vector3 way)
        {
            for (int i = 0; i < s.Sides.Length; i++) if (Vector3.Dot(s.Sides[i].Facing, way) > 0.99f) return i;
            return Solid.None;
        }

        private static bool[] These(Solid s, params int[] corners)
        {
            bool[] which = new bool[s.Corners.Length];
            foreach (int c in corners) which[c] = true;
            return which;
        }

        private static Vector3[] Put(Solid s, Vector3[] corners)
        {
            Vector3[] now = (Vector3[])s.Points.Clone();
            for (int i = 0; i < now.Length; i++) if (s.CornerOf[i] != Solid.None) now[i] += corners[s.CornerOf[i]] - s.Corners[s.CornerOf[i]];
            return now;
        }

        /// <summary>What a pull does, and what goes along with a cage from outside it.</summary>
        private static void Ways()
        {
            Solid s = Of(Shapes.Make(Shapes.Cube)), floor = Of(Floor(5));
            Vector3 eye = new Vector3(50f, 0.1f, 0.1f);
            int right = Facing(s, Vector3.right);
            Check(Near(s.WayOf(Hold.Side, right, eye), Vector3.right) && Near(s.WayOf(Hold.Corner, s.Sides[right].Corners[0], eye), Vector3.right), "a side goes the way it faces, and a corner stays in the plane of the side that is seen best");
            Check(s.GoesAlong(Hold.Side, right) && !s.GoesAlong(Hold.Corner, 0) && !s.GoesAlong(Hold.Edge, 0) && floor.GoesAlong(Hold.Corner, At(floor, 2f, 0f, 2f)), "a corner in the middle of a floor goes up and down, and one at an edge does not");
            Bounds flat = new Bounds(Vector3.zero, new Vector3(10f, 0.01f, 10f)), room = new Bounds(new Vector3(0.5f, 0.5f, 0.5f), Vector3.one);
            Check(Cage.Tied(flat).Count == 4 && Cage.Tied(room) == null && Cage.Tied(new Bounds(Vector3.zero, new Vector3(0.01f, 0.01f, 0.01f))) == null, "a cage around something flat is pulled like a sheet");
            Vector3[] to = Cage.Around(room);
            for (int i = 0; i < 8; i++) if ((i & 1) != 0) to[i].x += 1f;
            Cage cage = new Cage(room, to);
            Check(Near(cage.Near(new Vector3(2f, 0.5f, 0.5f)), new Vector3(3f, 0.5f, 0.5f)) && Near(cage.Near(new Vector3(0.5f, 0.5f, 0.5f)), new Vector3(1f, 0.5f, 0.5f)), "what is outside a cage goes as far as the nearest place in it");
            Movement m = new Movement { Around = new Vector3(1f, 2f, 3f) };
            Check(Near(m.Shifted(new Vector3(1f, 0f, 0f)).Around, new Vector3(0f, 2f, 3f)) && Near(m.Around, new Vector3(1f, 2f, 3f)), "a hinge stays where it is when the place of the thing goes elsewhere");
        }

        private static void Box()
        {
            Form cube = Shapes.Make(Shapes.Cube);
            Solid s = Of(cube);
            Check(s.Corners.Length == 8 && s.Edges.Length == 12 && s.Sides.Length == 6, "a box has 8 corners, 12 edges and 6 sides: " + Say(s));
            bool out4 = true, three = true, two = true;
            Vector3 middle = Vector3.zero;
            foreach (Vector3 c in s.Corners) middle += c / 8f;
            foreach (Solid.Side side in s.Sides) out4 &= side.Corners.Length == 4 && side.Triangles.Length == 2 && Vector3.Dot(side.Facing, side.Middle - middle) > 0.1f;
            foreach (int[] at in s.SidesAt) three &= at.Length == 3;
            foreach (Solid.Edge e in s.Edges) two &= e.Corners.Length == 2 && e.One != Solid.None && e.Other != Solid.None && e.One != e.Other;
            Check(out4 && three && two && Array.TrueForAll(s.IsOnEdge, delegate(bool on) { return on; }), "each side of it has 4 corners and faces outward, and three meet in a corner");
            Form square = Shapes.Make(Shapes.Square);
            foreach (Vector3[] points in new Vector3[][] { square.Points, Shapes.Plate(3f, 1.5f, 0.03f), Shapes.Plate(60f, 40f, 0.3f) })
            {
                Solid plate = new Solid(points, points, square.Triangles, null, null, Shapes.Tied(Shapes.Square, points));
                bool near = true;
                for (int i = 0; i < 8; i++) near &= (points[i] - plate.Corners[plate.CornerOf[i]]).magnitude < 0.31f;
                Check(plate.Corners.Length == 4 && plate.Edges.Length == 4 && plate.Sides.Length == 2 && near, "the two sheets of a plate have their corners together: " + Say(plate));
            }
            Check(Shapes.Tied(Shapes.Square, Shapes.Plate(3f, 1.5f, 1f)).Count == 0 && Shapes.Tied(Shapes.Cube, cube.Points) == null, "but not when they are far apart, and a box has walls between them");
        }

        /// <summary>A floor of many small squares.</summary>
        private static Form Floor(int n)
        {
            Form f = new Form { Points = new Vector3[(n + 1) * (n + 1)], Triangles = new int[n * n * 6] };
            for (int z = 0, i = 0; z <= n; z++) for (int x = 0; x <= n; x++) f.Points[i++] = new Vector3(x, 0f, z);
            for (int z = 0, i = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    int a = z * (n + 1) + x, b = a + 1, c = a + n + 1, d = c + 1;
                    foreach (int p in new int[] { a, c, b, b, c, d }) f.Triangles[i++] = p;
                }
            return f;
        }

        private static void Flat()
        {
            Solid s = Of(Floor(5));
            Check(s.Corners.Length == 36 && s.Sides.Length == 1 && s.Edges.Length == 4 && Near(s.Sides[0].Facing, Vector3.up), "a floor of many squares is one side with 4 edges: " + Say(s));
            bool six = true;
            foreach (Solid.Edge e in s.Edges) six &= e.Corners.Length == 6 && e.Other == Solid.None && Near((s.Corners[e.Corners[0]] - s.Corners[e.Corners[5]]) / 5f, s.Corners[e.Corners[0]] - s.Corners[e.Corners[1]]);
            Check(six, "the points on an edge belong to it, from one end to the other");
            Check(!s.IsOnEdge[At(s, 2f, 0f, 2f)] && s.IsOnEdge[At(s, 0f, 0f, 2f)], "those in the middle of the floor lie on no edge");
            // A part of it is lifted like a step.
            Vector3[] now = Tidy.Moved(s.Points, Array.ConvertAll<Vector3, bool>(s.Points, delegate(Vector3 p) { return p.x > 1.5f && p.x < 3.5f && p.z > 1.5f && p.z < 3.5f; }), new Vector3(0f, 1f, 0f));
            Solid step = new Solid(s.Points, now, s.Triangles, null, null, null);
            Check(step.Sides[step.SideOf[24]].Corners.Length == 4 && Near(step.Sides[step.SideOf[24]].Middle, new Vector3(2.5f, 1f, 2.5f)), "a part of it that has been lifted is a side of its own: " + Say(step));
            Stopwatch time = Stopwatch.StartNew();
            Solid large = Of(Floor(100));
            time.Stop();
            Check(large.Sides.Length == 1 && large.Edges.Length == 4 && time.ElapsedMilliseconds < 1000, "20,000 triangles take a moment: " + time.ElapsedMilliseconds + " ms");
        }

        /// <summary>A pillar with a number of sides around it, whose points are shared around but not with the top and the bottom.</summary>
        private static Form Pillar(int n)
        {
            List<Vector3> points = new List<Vector3>();
            List<int> triangles = new List<int>();
            for (int part = 0; part < 2; part++)
                for (int y = 0; y < 2; y++)
                    for (int i = 0; i < n; i++) points.Add(new Vector3(Mathf.Cos(i * 2f * Mathf.PI / n), y * 3f, Mathf.Sin(i * 2f * Mathf.PI / n)));
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                triangles.AddRange(new int[] { i, i + n, next, next, i + n, next + n });
                if (i > 0 && next > 0) triangles.AddRange(new int[] { 2 * n, 2 * n + i, 2 * n + next, 3 * n, 3 * n + next, 3 * n + i });
            }
            return new Form { Points = points.ToArray(), Triangles = triangles.ToArray() };
        }

        private static void Round()
        {
            Solid s = Of(Pillar(12));
            Check(s.Corners.Length == 24 && s.Sides.Length == 14 && s.Edges.Length == 36, "a pillar has a side for each of its twelve faces: " + Say(s));
            int top = Facing(s, Vector3.up);
            Check(top != Solid.None && s.Sides[top].Corners.Length == 12, "and its top is one");
            bool outward = true;
            foreach (Solid.Side side in s.Sides) outward &= Vector3.Dot(side.Facing, side.Middle - new Vector3(0f, 1.5f, 0f)) > 0.5f;
            Check(outward, "all of them face outward");
        }

        private static void Pulled()
        {
            Form cube = Shapes.Make(Shapes.Cube);
            Solid s = Of(cube);
            Vector3 size = Tidy.Box(s.Corners, These(s, 0, 1, 2, 3, 4, 5, 6, 7)).size, high = s.Corners[0];
            foreach (Vector3 c in s.Corners) high = Vector3.Max(high, c);
            int corner = At(s, high.x, high.y, high.z);
            foreach (float up in new float[] { 0.2f, 0.9f })
            {
                Vector3[] now = Put(s, Tidy.Moved(s.Corners, These(s, corner), new Vector3(0f, up * size.x, 0f)));
                Solid pulled = new Solid(cube.Points, now, cube.Triangles, null, null, null);
                Check(pulled.Corners.Length == 8 && (pulled.Sides.Length == 6) == (up < 0.5f), "a side with one corner pulled " + up + " times its width is " + (up < 0.5f ? "still one side: " : "two: ") + Say(pulled));
            }
            Solid moved = s.At(Put(s, Tidy.Moved(s.Corners, These(s, corner), Vector3.up)));
            Check(Near(moved.Corners[corner], s.Corners[corner] + Vector3.up) && moved.Edges == s.Edges && Near(s.Corners[corner], high), "while something is pulled its corners keep their numbers");
            // A box that is pressed flat still has its sides, and can be pulled up again.
            int top = Facing(s, Vector3.up);
            float tall = 2f * Mathf.Abs(s.Sides[top].Middle.y);
            Solid flat = s.At(Put(s, Tidy.Moved(s.Corners, These(s, s.Sides[top].Corners), new Vector3(0f, -tall, 0f))));
            Check(Array.TrueForAll(flat.Sides, delegate(Solid.Side side) { return side.Facing != Vector3.zero && !float.IsNaN(side.Middle.x); }), "a side that is pressed flat still knows which way it faced");
        }

        private static void Apart()
        {
            Form cube = Shapes.Make(Shapes.Cube);
            Solid s = Of(cube);
            int top = Facing(s, Vector3.up), more;
            int[] loose = Tidy.Split(s, These(s, s.Sides[top].Corners), null, null, out more);
            Solid open = new Solid(cube.Points, cube.Points, cube.Triangles, null, loose, null);
            Check(more == 8 && open.Corners.Length == 16 && open.Sides.Length == 6, "the top of a box can come loose from its four walls: " + Say(open));
            int lid = Facing(open, Vector3.up);
            Vector3[] now = Put(open, Tidy.Moved(open.Corners, These(open, open.Sides[lid].Corners), Vector3.up));
            int up = 0, stay = 0;
            for (int i = 0; i < now.Length; i++) if (Near(now[i], cube.Points[i] + Vector3.up)) up++; else if (Near(now[i], cube.Points[i])) stay++;
            Check(up == 4 && stay == 20, "and be lifted without them: " + up + " and " + stay);
            loose = Tidy.Split(s, These(s, s.Sides[top].Corners), new int[] { top }, null, out more);
            open = new Solid(cube.Points, cube.Points, cube.Triangles, null, loose, null);
            Check(more == 4 && open.Corners.Length == 12, "or only the top does, and the walls still hang together: " + Say(open));
            Tidy.Split(s, These(s, s.Sides[top].Corners), new int[] { top, Facing(s, Vector3.right) }, null, out more);
            Check(more == 4, "two sides that come away together stay together: " + more);
            Solid pillar = Of(Pillar(8));
            int side = Facing(pillar, pillar.Sides[pillar.SideOf[0]].Facing);
            Tidy.Split(pillar, These(pillar, pillar.Sides[side].Corners), null, null, out more);
            Check(more == 4, "a side of a pillar only comes loose from the top and the bottom, because it shares its points with the ones beside it: " + more);

            Vector3[] without = Tidy.Without(s, new int[] { top });
            Solid hole = new Solid(cube.Points, without, cube.Triangles, null, null, null);
            Check(hole.Sides.Length == 5 && Facing(hole, Vector3.up) == Solid.None && hole.Corners.Length == 8, "a side of a box can go away: " + Say(hole));
            int open4 = 0;
            foreach (Solid.Edge e in hole.Edges) if (e.Other == Solid.None) open4++;
            Check(open4 == 4, "and there is a hole with four edges: " + open4);
            Check(Tidy.Without(pillar, new int[] { side }) == null, "one that shares its points cannot");

            // The maker of an asset has said that the points of a small edge go along with a corner.
            List<int[]> tied = new List<int[]> { new int[] { cube.Triangles[0], cube.Triangles[1] } };
            Solid one = new Solid(cube.Points, cube.Points, cube.Triangles, null, null, tied);
            Check(one.Corners.Length == 7 && one.CornerOf[cube.Triangles[0]] == one.CornerOf[cube.Triangles[1]] && Near(one.Corners[one.CornerOf[cube.Triangles[1]]], cube.Points[cube.Triangles[0]]), "points that are tied are one corner: " + Say(one));
        }

        private static void Pointing()
        {
            Solid s = Of(Shapes.Make(Shapes.Cube));
            Vector3 low = s.Corners[0], high = low;
            foreach (Vector3 c in s.Corners) { low = Vector3.Min(low, c); high = Vector3.Max(high, c); }
            Vector3 middle = (low + high) / 2f, eye = middle + new Vector3(1f, 2f, -5f) * (high.x - low.x);
            float far;
            Check(s.Under(eye, middle + new Vector3(0f, 0f, low.z - middle.z) - eye, out far) == Facing(s, Vector3.back) && Math.Abs(far - 1f) < 0.001f, "the side before the player is found: " + far);
            Check(s.Under(eye, eye - middle, out far) == Solid.None, "and none when the line goes the other way");
            Check(s.Under(middle, Vector3.up, out far) == Solid.None, "from inside only the backs are there, and nobody sees those");
            int front = 0, seen = 0;
            for (int i = 0; i < s.Corners.Length; i++) { if (s.IsCornerFront(i, eye)) front++; if (!s.Hides(eye, s.Corners[i])) seen++; }
            Check(front == 7 && seen == 7, "seven corners of a box can be seen, and the one at the back is hidden: " + front + " and " + seen);
            Check(s.Of(Hold.Side, 0).Length == 4 && s.Of(Hold.Edge, 0).Length == 2 && s.Of(Hold.Corner, 3)[0] == 3 && s.Of(Hold.Nothing, 0).Length == 0, "a side has four corners, an edge two and a corner itself");
        }

        private static void Tidying()
        {
            Vector3[] all = { new Vector3(0f, 0f, 0f), new Vector3(1f, 0.2f, 0f), new Vector3(2f, -0.1f, 0.1f), new Vector3(4f, 0f, 0f), new Vector3(9f, 9f, 9f) };
            bool[] which = { true, true, true, true, false };
            Vector3[] line = Tidy.LinedUp(all, which);
            Check(line[0] == all[0] && line[3] == all[3] && Near(line[1], new Vector3(1f, 0f, 0f)) && Near(line[2], new Vector3(2f, 0f, 0f)) && line[4] == all[4], "corners are put on the line between the two that are farthest apart");
            Vector3[] flat = Tidy.Flattened(all, which);
            Check(Math.Abs(flat[0].z - 0.05f) < 1e-6f && Math.Abs(flat[2].z - 0.05f) < 1e-6f && flat[1].x == 1f && flat[1].y == 0.2f && flat[4] == all[4], "corners are put in the plane that is closest to them");
            Vector3[] one = Tidy.Merged(all, which);
            Check(Near(one[0], new Vector3(2f, 0.05f, 0.05f)) && one[3] == one[0] && one[4] == all[4], "corners become one in the middle of them");
            Vector3 middle = Tidy.Middle(all, which);
            Quaternion quarter = new Quaternion(0f, Mathf.Sqrt(0.5f), 0f, Mathf.Sqrt(0.5f));
            Vector3[] turned = Tidy.Turned(all, which, middle, quarter), large = Tidy.Stretched(all, which, middle, new Vector3(2f, 3f, 1f));
            Check(Near(Tidy.Middle(turned, which), middle) && Near(Tidy.Middle(large, which), middle) && Near(turned[0], middle + new Vector3(-middle.z, -middle.y, middle.x)) && turned[4] == all[4], "they are turned and stretched around their middle: " + turned[0]);
            Check(Tidy.Count(which) == 4 && Near(Tidy.Box(all, which).size, new Vector3(4f, 0.3f, 0.1f)), "and counted and measured");
            Vector3[] many = new Vector3[2000];
            for (int i = 0; i < many.Length; i++) many[i] = new Vector3((i * 37 % 101) * 0.01f, 0f, (i * 61 % 97) * 0.02f);
            many[700] = new Vector3(-50f, 0f, 0f);
            many[1500] = new Vector3(50f, 0f, 1f);
            bool[] every = Array.ConvertAll<Vector3, bool>(many, delegate(Vector3 p) { return true; });
            Vector3[] long4 = Tidy.LinedUp(many, every);
            Check(long4[700] == many[700] && long4[1500] == many[1500], "also when there are thousands of them");
        }

        private static void Caged()
        {
            Bounds b = new Bounds(new Vector3(1f, 2f, 3f), new Vector3(2f, 4f, 6f));
            Vector3[] corners = Cage.Around(b);
            Solid s = new Solid(corners, corners, Cage.Triangles, null, null, null);
            bool outward = s.Corners.Length == 8;
            foreach (Solid.Side side in s.Sides) outward &= side.Corners.Length == 4 && Vector3.Dot(side.Facing, side.Middle - b.center) > 0.5f;
            Check(outward && s.Sides.Length == 6 && s.Edges.Length == 12, "a cage is a box whose sides face outward: " + Say(s));
            Vector3 inside = new Vector3(0.7f, 1.2f, 4.4f);
            Check(Near(new Cage(b, corners).Map(inside), inside) && Near(new Cage(b, corners).Map(new Vector3(-3f, 9f, 11f)), new Vector3(-3f, 9f, 11f)), "nothing moves until it is pulled");
            Vector3[] pulled = (Vector3[])corners.Clone();
            pulled[7] += new Vector3(0f, 8f, 0f);
            Cage c = new Cage(b, pulled);
            Check(Near(c.Map(corners[7]), pulled[7]) && Near(c.Map(corners[3]), corners[3]) && Near(c.Map(b.center), b.center + Vector3.up), "what is in it follows the corners, and the middle goes an eighth of the way");
            Vector3[] flat = Cage.Around(new Bounds(Vector3.zero, new Vector3(2f, 0f, 2f)));
            Check(flat[2].y > flat[0].y && Near(new Cage(new Bounds(Vector3.zero, new Vector3(2f, 0f, 2f)), flat).Map(new Vector3(0.3f, 0f, 0.4f)), new Vector3(0.3f, 0f, 0.4f)), "also around something flat");
        }

        /// <summary>The light on something whose shape has been changed.</summary>
        private static void Light()
        {
            Form cube = Shapes.Make(Shapes.Cube);
            Check(Shaping.Closest(cube) == Shaping.Usual, "a box has sharp edges by itself");
            Form pillar = Pillar(12);
            pillar.Normals = Shaping.Soft(pillar.Points, pillar.Triangles, 60f);
            Check(Shaping.Closest(pillar) == Shaping.Usual, "a pillar whose sides share their points is soft around by itself");
            // The same with four points for each side.
            Form apart = new Form { Points = new Vector3[pillar.Triangles.Length], Triangles = new int[pillar.Triangles.Length] };
            for (int i = 0; i < apart.Points.Length; i++) { apart.Points[i] = pillar.Points[pillar.Triangles[i]]; apart.Triangles[i] = i; }
            apart.Normals = Shaping.Soft(apart.Points, apart.Triangles, 60f);
            Check(Shaping.Closest(apart) == Shaping.Smooth60, "with points for each side it needs the rule for soft edges: " + Shaping.Closest(apart));
            apart.Normals = Shaping.Even(apart.Points, apart.Triangles);
            Check(Shaping.Closest(apart) == Shaping.Usual, "unless it was made with sharp ones");
            Vector3[] large = Array.ConvertAll<Vector3, Vector3>(cube.Points, delegate(Vector3 p) { return new Vector3(p.x * 3f, p.y, p.z * 0.1f); }), leaning = Array.ConvertAll<Vector3, Vector3>(cube.Points, delegate(Vector3 p) { return new Vector3(p.x + p.y * 0.2f, p.y, p.z); });
            Check(!Shaping.Differs(cube, large, false) && Shaping.Differs(cube, leaning, false) && Shaping.Differs(cube, large, true), "a box that is stretched keeps its light, and one that leans does not");
        }

        private static void OnTheGround()
        {
            // The ground goes up a meter for every two to the side, and the thing stands turned so that its own x is down.
            Converter<Vector3, float> above = delegate(Vector3 p) { return p.y - p.x * 0.5f; };
            Vector3[] all = { new Vector3(0f, 5f, 0f), new Vector3(2f, 5f, 0f), new Vector3(4f, 5f, 0f), new Vector3(4f, 7f, 0f) };
            bool[] every = { true, true, true, true };
            Vector3[] together = Tidy.OnGround(all, every, above, Vector3.up), each = Tidy.EachOnGround(all, every, above, Vector3.up), cloth = Tidy.Following(all, every, above, Vector3.up);
            Check(Near(together[2], new Vector3(4f, 2f, 0f)) && Near(together[0], new Vector3(0f, 2f, 0f)) && Near(together[3], new Vector3(4f, 4f, 0f)), "a shape is put on the ground and keeps its form: " + together[2]);
            Check(Near(each[0], Vector3.zero) && Near(each[1], new Vector3(2f, 1f, 0f)) && Near(each[2], each[3]), "each corner is put on the ground");
            Check(Near(cloth[0], Vector3.zero) && Near(cloth[1], new Vector3(2f, 1f, 0f)) && Near(cloth[2], new Vector3(4f, 2f, 0f)) && Near(cloth[3], new Vector3(4f, 4f, 0f)), "a shape follows the ground, and what is higher stays higher: " + cloth[3]);
        }
    }
}
