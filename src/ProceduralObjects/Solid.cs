using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>What can be pulled on a shape.</summary>
    public enum Hold { Nothing, Corner, Edge, Side }

    /// <summary>
    /// A shape the way the player sees it: corners, edges and sides. The card only knows points and triangles. Where three sides of a box meet
    /// there are three points in the same place, and a flat side can be many triangles.
    /// </summary>
    public sealed class Solid
    {
        public const int None = -1;
        /// <summary>
        /// In degrees. Triangles that lie in one another's direction are one side, and those that were made that way stay one side until they are
        /// bent more than the second. An edge that turns less than the third is straight.
        /// </summary>
        private const float Flat = 1.5f, StillFlat = 25f, Straight = 2f;
        /// <summary>A triangle that is smaller than this cannot be seen, in square meters.</summary>
        private const float Tiny = 1e-10f;
        /// <summary>What lies this much closer to the eye hides what is behind it. It is a part of the way there.</summary>
        private const float Closer = 0.002f;

        public sealed class Side
        {
            public int[] Corners, Triangles;
            /// <summary>The direction away from it, and the middle of it.</summary>
            public Vector3 Facing, Middle;
            /// <summary>In square meters.</summary>
            public float Area;
        }

        public sealed class Edge
        {
            /// <summary>Its corners from one end to the other. There are more than two when there are points on it.</summary>
            public int[] Corners;
            /// <summary>The sides that meet there. The second one is <see cref="None"/> where the shape is open.</summary>
            public int One, Other;
        }

        /// <summary>Where each corner is.</summary>
        public Vector3[] Corners { get; private set; }
        /// <summary>The corner that each point belongs to, or <see cref="None"/> when no triangle uses the point.</summary>
        public int[] CornerOf { get; private set; }
        public Side[] Sides { get; private set; }
        /// <summary>The side that each triangle belongs to, or <see cref="None"/> when nobody can see it.</summary>
        public int[] SideOf { get; private set; }
        public Edge[] Edges { get; private set; }
        /// <summary>The sides that meet at each corner.</summary>
        public int[][] SidesAt { get; private set; }
        /// <summary>False for a corner in the middle of a flat side.</summary>
        public bool[] IsOnEdge { get; private set; }
        public Vector3[] Points { get; private set; }
        public int[] Triangles { get; private set; }

        private Solid() { }

        /// <param name="made">The points of the asset, to know what was made as one side. Null when there is nothing but the shape as it is now.</param>
        /// <param name="points">The points where they are seen now.</param>
        /// <param name="real">Which of them can be seen, or null when all can.</param>
        /// <param name="loose">A number for each point. Points in the same place with different numbers are different corners. Null when that is so for none.</param>
        /// <param name="tied">Points that the maker of the asset has said belong together. The first one of each leads the others.</param>
        public Solid(Vector3[] made, Vector3[] points, int[] triangles, bool[] real, int[] loose, IList<int[]> tied)
        {
            Points = points;
            Triangles = triangles;
            if (made != null && made.Length != points.Length) made = null;
            FindCorners(real, loose, tied);
            FindSides(made);
            FindEdges();
        }

        /// <summary>The same corners, edges and sides with the points in other places.</summary>
        public Solid At(Vector3[] points)
        {
            Solid s = new Solid { Points = points, Triangles = Triangles, CornerOf = CornerOf, SideOf = SideOf, Edges = Edges, SidesAt = SidesAt, IsOnEdge = IsOnEdge, _first = _first };
            s.Corners = Array.ConvertAll<int, Vector3>(_first, delegate(int i) { return points[i]; });
            s.Sides = Array.ConvertAll<Side, Side>(Sides, delegate(Side was)
            {
                Side now = new Side { Corners = was.Corners, Triangles = was.Triangles };
                s.Measure(now, was.Facing);
                return now;
            });
            return s;
        }

        /// <summary>The points when the corners go to other places. All that belong to a corner go as far as it does.</summary>
        public Vector3[] With(Vector3[] corners)
        {
            Vector3[] points = (Vector3[])Points.Clone();
            for (int i = 0; i < points.Length; i++) if (CornerOf[i] != None) points[i] += corners[CornerOf[i]] - Corners[CornerOf[i]];
            return points;
        }

        // Finding them

        /// <summary>The point of each corner that says where it is.</summary>
        private int[] _first;

        private void FindCorners(bool[] real, int[] loose, IList<int[]> tied)
        {
            Dictionary<Shaping.Place, int> at = new Dictionary<Shaping.Place, int>(Points.Length);
            List<int> first = new List<int>();
            int[] of = new int[Points.Length];
            for (int i = 0; i < of.Length; i++) of[i] = None;
            for (int i = 0; i < Triangles.Length; i++)
            {
                int p = Triangles[i];
                if (of[p] != None || real != null && !real[p]) continue;
                Shaping.Place place = new Shaping.Place(Points[p], loose == null ? 0 : loose[p]);
                int corner;
                if (!at.TryGetValue(place, out corner))
                {
                    at[place] = corner = first.Count;
                    first.Add(p);
                }
                of[p] = corner;
            }
            if (tied != null) Tie(of, first, tied, delegate(int p)
            {
                if (p < 0 || p >= of.Length) return None;
                // The maker can have named a point that no triangle uses, when there is another one in the same place.
                int corner;
                return of[p] != None ? of[p] : (real == null || real[p]) && at.TryGetValue(new Shaping.Place(Points[p], loose == null ? 0 : loose[p]), out corner) ? corner : None;
            });
            CornerOf = of;
            _first = first.ToArray();
            Corners = Array.ConvertAll<int, Vector3>(_first, delegate(int i) { return Points[i]; });
        }

        /// <summary>Lets the points that are tied to another one be a part of its corner.</summary>
        /// <param name="corner">The corner at a point, or <see cref="None"/>.</param>
        private static void Tie(int[] of, List<int> first, IList<int[]> tied, Converter<int, int> corner)
        {
            int[] to = new int[first.Count];
            for (int i = 0; i < to.Length; i++) to[i] = i;
            foreach (int[] group in tied)
            {
                int lead = corner(group[0]);
                if (lead == None) continue;
                lead = Last(to, lead);
                for (int i = 1; i < group.Length; i++)
                {
                    int other = corner(group[i]);
                    if (other != None) to[Last(to, other)] = lead;
                }
            }
            int[] number = new int[to.Length];
            List<int> left = new List<int>();
            for (int i = 0; i < to.Length; i++)
            {
                number[i] = None;
                if (Last(to, i) != i) continue;
                number[i] = left.Count;
                left.Add(first[i]);
            }
            for (int i = 0; i < of.Length; i++) if (of[i] != None) of[i] = number[Last(to, of[i])];
            first.Clear();
            first.AddRange(left);
        }

        private static int Last(int[] to, int i)
        {
            while (to[i] != i) i = to[i];
            return i;
        }

        // An edge of a triangle has the number of the triangle times three, and one or two more. All that lie between the same two corners are a
        // chain, from the first one to the next.
        private Dictionary<long, int> _firstBetween;
        private int[] _nextBetween;

        private static long Between(int a, int b) { return a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a; }

        private void FindSides(Vector3[] made)
        {
            int count = Triangles.Length / 3;
            SideOf = new int[count];
            _firstBetween = new Dictionary<long, int>(Triangles.Length);
            _nextBetween = new int[Triangles.Length];
            Vector3[] now = new Vector3[count], once = made == null ? null : new Vector3[count];
            float[] size = new float[count];
            int[] order = new int[count];
            for (int t = count - 1; t >= 0; t--)
            {
                order[t] = t;
                SideOf[t] = None;
                int a = Triangles[t * 3], b = Triangles[t * 3 + 1], c = Triangles[t * 3 + 2], ca = CornerOf[a], cb = CornerOf[b], cc = CornerOf[c];
                if (ca == None || cb == None || cc == None || ca == cb || cb == cc || cc == ca) continue;
                Vector3 n = Vector3.Cross(Points[b] - Points[a], Points[c] - Points[a]);
                float area = n.magnitude;
                if (area < Tiny) continue;
                // The largest one comes first.
                size[t] = -area;
                now[t] = n / area;
                if (made != null) once[t] = Unit(Vector3.Cross(made[b] - made[a], made[c] - made[a]));
                for (int k = 2; k >= 0; k--)
                {
                    long between = Between(CornerOf[Triangles[t * 3 + k]], CornerOf[Triangles[t * 3 + (k + 1) % 3]]);
                    int other;
                    _nextBetween[t * 3 + k] = _firstBetween.TryGetValue(between, out other) ? other : None;
                    _firstBetween[between] = t * 3 + k;
                }
            }
            Array.Sort(size, order);
            float flat = Mathf.Cos(Flat * Mathf.Deg2Rad), still = Mathf.Cos(StillFlat * Mathf.Deg2Rad);
            List<Side> sides = new List<Side>();
            List<int> all = new List<int>(), corners = new List<int>();
            int[] had = new int[Corners.Length];
            for (int i = 0; i < count; i++)
            {
                int seed = order[i];
                if (size[i] == 0f) break;
                if (SideOf[seed] != None) continue;
                all.Clear();
                corners.Clear();
                all.Add(seed);
                SideOf[seed] = sides.Count;
                for (int at = 0; at < all.Count; at++)
                    for (int k = 0; k < 3; k++)
                    {
                        int here = CornerOf[Triangles[all[at] * 3 + k]];
                        if (had[here] != sides.Count + 1)
                        {
                            had[here] = sides.Count + 1;
                            corners.Add(here);
                        }
                        for (int h = _firstBetween[Between(here, CornerOf[Triangles[all[at] * 3 + (k + 1) % 3]])]; h != None; h = _nextBetween[h])
                        {
                            int t = h / 3;
                            if (SideOf[t] != None) continue;
                            float same = Vector3.Dot(now[t], now[seed]);
                            if (same < flat && (once == null || same < still || Vector3.Dot(once[t], once[seed]) < flat)) continue;
                            SideOf[t] = sides.Count;
                            all.Add(t);
                        }
                    }
                Side side = new Side { Corners = corners.ToArray(), Triangles = all.ToArray() };
                Measure(side, now[seed]);
                sides.Add(side);
            }
            Sides = sides.ToArray();
        }

        /// <param name="before">Which way it faced, for a side that has been pulled flat until nothing is left of it.</param>
        private void Measure(Side side, Vector3 before)
        {
            Vector3 facing = Vector3.zero, middle = Vector3.zero;
            float size = 0f;
            foreach (int t in side.Triangles)
            {
                Vector3 a = Points[Triangles[t * 3]], b = Points[Triangles[t * 3 + 1]], c = Points[Triangles[t * 3 + 2]], n = Vector3.Cross(b - a, c - a);
                float area = n.magnitude;
                facing += n;
                middle += (a + b + c) * (area / 3f);
                size += area;
            }
            Vector3 unit = Unit(facing);
            side.Facing = unit == Vector3.zero ? before : unit;
            side.Area = size / 2f;
            if (size > Tiny) { side.Middle = middle / size; return; }
            foreach (int corner in side.Corners) side.Middle += Corners[corner] / side.Corners.Length;
        }

        private struct Piece { public int A, B, One, Other; }

        private void FindEdges()
        {
            List<Piece> pieces = new List<Piece>();
            for (int h = 0; h < Triangles.Length; h++)
            {
                int side = SideOf[h / 3];
                if (side == None) continue;
                int a = CornerOf[Triangles[h]], b = CornerOf[Triangles[h / 3 * 3 + (h + 1) % 3]];
                if (_firstBetween[Between(a, b)] != h) continue;
                int one = None, other = None;
                for (int i = h; i != None; i = _nextBetween[i])
                {
                    int here = SideOf[i / 3], count = 0;
                    if (here == one || here == other) continue;
                    // Where a side goes on to the other side of a line, it has two triangles there.
                    for (int k = h; k != None; k = _nextBetween[k]) if (SideOf[k / 3] == here) count++;
                    if (count % 2 == 0) continue;
                    if (one == None) one = here; else if (other == None) other = here;
                }
                if (one != None) pieces.Add(new Piece { A = a, B = b, One = one, Other = other });
            }
            IsOnEdge = new bool[Corners.Length];
            List<int>[] at = new List<int>[Corners.Length], sides = new List<int>[Corners.Length];
            for (int i = 0; i < at.Length; i++) { at[i] = new List<int>(); sides[i] = new List<int>(); }
            for (int i = 0; i < Sides.Length; i++) foreach (int corner in Sides[i].Corners) sides[corner].Add(i);
            SidesAt = Array.ConvertAll<List<int>, int[]>(sides, delegate(List<int> all) { return all.ToArray(); });
            for (int i = 0; i < pieces.Count; i++)
            {
                IsOnEdge[pieces[i].A] = IsOnEdge[pieces[i].B] = true;
                at[pieces[i].A].Add(i);
                at[pieces[i].B].Add(i);
            }
            // Those that go on in the same direction between the same two sides are one edge.
            bool[] used = new bool[pieces.Count];
            List<Edge> edges = new List<Edge>();
            for (int i = 0; i < pieces.Count; i++)
            {
                if (used[i]) continue;
                used[i] = true;
                List<int> line = new List<int> { pieces[i].A, pieces[i].B };
                for (int end = 0; end < 2; end++)
                {
                    int piece = i, next;
                    while ((next = After(pieces, at, used, line[line.Count - 2], line[line.Count - 1], piece)) != None)
                    {
                        used[next] = true;
                        line.Add(pieces[next].A == line[line.Count - 1] ? pieces[next].B : pieces[next].A);
                        piece = next;
                    }
                    line.Reverse();
                }
                edges.Add(new Edge { Corners = line.ToArray(), One = pieces[i].One, Other = pieces[i].Other });
            }
            Edges = edges.ToArray();
            _firstBetween = null;
            _nextBetween = null;
        }

        /// <summary>The piece that goes on straight after another one, or <see cref="None"/>.</summary>
        private int After(List<Piece> pieces, List<int>[] at, bool[] used, int from, int to, int piece)
        {
            int next = None;
            foreach (int i in at[to])
            {
                if (i == piece || !(pieces[i].One == pieces[piece].One && pieces[i].Other == pieces[piece].Other || pieces[i].One == pieces[piece].Other && pieces[i].Other == pieces[piece].One)) continue;
                // They part here, so this is an end.
                if (next != None) return None;
                next = i;
            }
            if (next == None || used[next]) return None;
            int end = pieces[next].A == to ? pieces[next].B : pieces[next].A;
            return Vector3.Dot(Unit(Corners[to] - Corners[from]), Unit(Corners[end] - Corners[to])) >= Mathf.Cos(Straight * Mathf.Deg2Rad) ? next : None;
        }

        // Pointing

        /// <summary>The side that a line meets first, or <see cref="None"/>. The back of a side cannot be seen.</summary>
        /// <param name="far">How far away it is, counted in lengths of the direction.</param>
        public int Under(Vector3 from, Vector3 way, out float far)
        {
            far = float.MaxValue;
            int found = None;
            for (int t = 0; t < SideOf.Length; t++)
            {
                float at;
                if (SideOf[t] == None || !Meets(t, from, way, out at) || at >= far) continue;
                far = at;
                found = SideOf[t];
            }
            return found;
        }

        /// <summary>Whether another part of the shape is before a place on it.</summary>
        public bool Hides(Vector3 eye, Vector3 place)
        {
            Vector3 way = place - eye;
            for (int t = 0; t < SideOf.Length; t++)
            {
                float at;
                if (SideOf[t] != None && Meets(t, eye, way, out at) && at < 1f - Closer) return true;
            }
            return false;
        }

        private bool Meets(int t, Vector3 from, Vector3 way, out float at)
        {
            Vector3 a = Points[Triangles[t * 3]], ab = Points[Triangles[t * 3 + 1]] - a, ac = Points[Triangles[t * 3 + 2]] - a;
            at = 0f;
            // By hand, because this is done for every triangle while the mouse moves.
            float px = way.y * ac.z - way.z * ac.y, py = way.z * ac.x - way.x * ac.z, pz = way.x * ac.y - way.y * ac.x;
            float d = ab.x * px + ab.y * py + ab.z * pz;
            if (d <= 1e-12f) return false;
            float sx = from.x - a.x, sy = from.y - a.y, sz = from.z - a.z, u = sx * px + sy * py + sz * pz;
            if (u < 0f || u > d) return false;
            float qx = sy * ab.z - sz * ab.y, qy = sz * ab.x - sx * ab.z, qz = sx * ab.y - sy * ab.x, v = way.x * qx + way.y * qy + way.z * qz;
            if (v < 0f || u + v > d) return false;
            at = (ac.x * qx + ac.y * qy + ac.z * qz) / d;
            return at > 0f;
        }

        /// <summary>Whether the front of a side is turned towards the eye.</summary>
        public bool IsFront(int side, Vector3 eye) { return side != None && Vector3.Dot(Sides[side].Facing, Sides[side].Middle - eye) < 0f; }

        /// <summary>Whether a corner lies on a side that is turned towards the eye. Something else can still be before it.</summary>
        public bool IsCornerFront(int corner, Vector3 eye)
        {
            foreach (int side in SidesAt[corner]) if (IsFront(side, eye)) return true;
            return false;
        }

        /// <summary>Less than this much of a side can be seen when it is nearly in line with the eye. 1 is all of it.</summary>
        private const float FromEdge = 0.15f;

        /// <summary>
        /// The direction that decides what a pull does. A side goes along it, because it is the way the side faces. A corner or an edge stays in
        /// the plane that it stands straight out from: that of the side there which the player sees best.
        /// </summary>
        /// <param name="eye">Where the player sees it from.</param>
        public Vector3 WayOf(Hold what, int number, Vector3 eye)
        {
            if (what == Hold.Side) return Sides[number].Facing;
            int[] sides = what == Hold.Corner ? SidesAt[number] : new int[] { Edges[number].One, Edges[number].Other };
            Vector3 sight = Unit(Corners[what == Hold.Corner ? number : Edges[number].Corners[0]] - eye), found = Vector3.zero;
            float best = 0f;
            foreach (int side in sides)
            {
                if (side == None) continue;
                float seen = Math.Abs(Vector3.Dot(Sides[side].Facing, sight));
                if (seen < FromEdge || seen * Sides[side].Area <= best) continue;
                best = seen * Sides[side].Area;
                found = Sides[side].Facing;
            }
            if (found != Vector3.zero) return found;
            // All of them are seen from their edge, so it is one of the thing's own directions.
            Vector3 own = new Vector3(Math.Abs(sight.x), Math.Abs(sight.y), Math.Abs(sight.z));
            return own.y >= own.x && own.y >= own.z ? Vector3.up : own.x >= own.z ? Vector3.right : Vector3.forward;
        }

        /// <summary>Whether it is pulled along <see cref="WayOf"/>. A corner in the middle of a flat side is too, because moving it about in the side changes nothing.</summary>
        public bool GoesAlong(Hold what, int number) { return what == Hold.Side || what == Hold.Corner && !IsOnEdge[number]; }

        // Choosing

        /// <summary>All corners of a corner, an edge or a side.</summary>
        public int[] Of(Hold what, int number)
        {
            return what == Hold.Corner ? new int[] { number } : what == Hold.Edge ? Edges[number].Corners : what == Hold.Side ? Sides[number].Corners : new int[0];
        }

        private static Vector3 Unit(Vector3 v)
        {
            double length = Math.Sqrt((double)v.x * v.x + (double)v.y * v.y + (double)v.z * v.z);
            return length < 1e-20 ? Vector3.zero : new Vector3((float)(v.x / length), (float)(v.y / length), (float)(v.z / length));
        }
    }
}
