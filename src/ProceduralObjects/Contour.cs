using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// The outline of something that lies flat and has only one, such as a ploppable surface. When the player draws it anew, each corner they
    /// have clicked gets a corner of it, the others lie along the lines between those, and what is inside goes along.
    /// </summary>
    public sealed class Contour
    {
        /// <summary>Points over each other are one corner when they are no farther apart than this, seen from above. In meters.</summary>
        private const float Beside = 0.003f;
        /// <summary>What it lies on has to be as level as this, in meters.</summary>
        private const float Level = 0.2f;
        /// <summary>With more numbers than this it would take too long.</summary>
        private const int MostNumbers = 1000000;
        /// <summary>No more corners than this are tried as the one the player has clicked first, and no more triangles are looked at for that.</summary>
        private const int MostTurns = 400, MostTried = 100000;

        /// <summary>For each point the corner it belongs to, or -1 when nobody can see it.</summary>
        public int[] CornerOf { get; private set; }
        /// <summary>How high the lowest point of each corner is over what the whole lies on, as it was made. In meters.</summary>
        private float[] _foot;
        /// <summary>The number of corners, also of those inside.</summary>
        public int All { get { return _made.Length; } }
        /// <summary>How many corners the outline has. No more can be drawn.</summary>
        public int Count { get { return _border.Length; } }

        private Vector2[] _made;
        /// <summary>The corners of the outline in their order, and the ones inside it.</summary>
        private int[] _border, _inside;
        /// <summary>Three corners for each, turned so that they all go the same way around.</summary>
        private int[] _triangles;
        /// <summary>How much each of those inside belongs to each corner of the outline.</summary>
        private float[][] _belongs;

        private Contour() { }

        /// <param name="points">The points of the asset where they are seen.</param>
        /// <param name="real">Which of them can be seen, or null when all can.</param>
        /// <returns>Null when it has no outline, or more than one.</returns>
        public static Contour Of(Vector3[] points, int[] triangles, bool[] real)
        {
            Contour c = new Contour();
            List<int> up = new List<int>(), down = new List<int>();
            if (!c.FindCorners(points, triangles, real, up, down)) return null;
            // The top and the bottom of a slab can have different triangles. Then the larger one of the two has the outline.
            bool more = Area(c._made, up) >= Area(c._made, down);
            foreach (IList<int> side in new IList<int>[] { c._triangles, more ? up : down, more ? down : up }) if (c.FindBorder(side) && c.FindInside()) return c;
            return null;
        }

        private bool FindCorners(Vector3[] points, int[] triangles, bool[] real, List<int> up, List<int> down)
        {
            CornerOf = new int[points.Length];
            for (int i = 0; i < CornerOf.Length; i++) CornerOf[i] = -1;
            List<Vector2> made = new List<Vector2>();
            List<float> low = new List<float>();
            Dictionary<long, List<int>> near = new Dictionary<long, List<int>>();
            foreach (int p in triangles)
            {
                if (CornerOf[p] >= 0 || real != null && !real[p]) continue;
                Vector2 at = new Vector2(points[p].x, points[p].z);
                int corner = Find(near, made, at);
                if (corner < 0)
                {
                    corner = made.Count;
                    made.Add(at);
                    low.Add(points[p].y);
                    long key = Key(at, 0, 0);
                    List<int> there;
                    if (!near.TryGetValue(key, out there)) near[key] = there = new List<int>();
                    there.Add(corner);
                }
                CornerOf[p] = corner;
                low[corner] = Math.Min(low[corner], points[p].y);
            }
            if (made.Count < 3) return false;
            float least = float.MaxValue, most = float.MinValue;
            foreach (float y in low) { least = Math.Min(least, y); most = Math.Max(most, y); }
            if (most - least > Level) return false;
            _foot = Array.ConvertAll<float, float>(low.ToArray(), delegate(float y) { return y - least; });
            _made = made.ToArray();
            // What stands upright cannot be seen from above, and a slab has its top over its bottom.
            List<int> seen = new List<int>();
            Dictionary<Trio, int> had = new Dictionary<Trio, int>();
            for (int t = 0; t + 2 < triangles.Length; t += 3)
            {
                int a = CornerOf[triangles[t]], b = CornerOf[triangles[t + 1]], d = CornerOf[triangles[t + 2]];
                if (a < 0 || b < 0 || d < 0 || a == b || b == d || d == a) continue;
                float area = Area(_made[a], _made[b], _made[d]);
                if (Math.Abs(area) < 1e-7f) continue;
                Trio of = new Trio(a, b, d);
                int before, side = area > 0f ? 1 : 2;
                had.TryGetValue(of, out before);
                had[of] = before | side;
                int[] three = new int[] { a, area > 0f ? b : d, area > 0f ? d : b };
                if (before == 0) seen.AddRange(three);
                if ((before & side) == 0) (area > 0f ? up : down).AddRange(three);
            }
            _triangles = seen.ToArray();
            return seen.Count > 0;
        }

        private static long Key(Vector2 at, int x, int y) { return ((long)((int)Math.Floor(at.x / Beside) + x) << 32) ^ (uint)((int)Math.Floor(at.y / Beside) + y); }

        private static int Find(Dictionary<long, List<int>> near, List<Vector2> made, Vector2 at)
        {
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                {
                    List<int> there;
                    if (!near.TryGetValue(Key(at, x, y), out there)) continue;
                    foreach (int i in there) if ((made[i] - at).sqrMagnitude <= Beside * Beside) return i;
                }
            return -1;
        }

        /// <summary>Three corners, whichever comes first.</summary>
        private struct Trio : IEquatable<Trio>
        {
            private readonly int _a, _b, _c;

            public Trio(int a, int b, int c)
            {
                _a = Math.Min(a, Math.Min(b, c));
                _c = Math.Max(a, Math.Max(b, c));
                _b = a + b + c - _a - _c;
            }

            public bool Equals(Trio other) { return _a == other._a && _b == other._b && _c == other._c; }
            public override bool Equals(object other) { return other is Trio && Equals((Trio)other); }
            public override int GetHashCode() { return _a * 73856093 ^ _b * 19349663 ^ _c * 83492791; }
        }

        /// <summary>Twice the area of a triangle. It is below zero when it goes the other way around.</summary>
        private static float Area(Vector2 a, Vector2 b, Vector2 c) { return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x); }

        /// <summary>The same for a shape with any number of corners.</summary>
        private static float Area(IList<Vector2> ring)
        {
            double sum = 0.0;
            for (int i = 0; i < ring.Count; i++)
            {
                // From the first one, because the numbers of a city are large.
                Vector2 a = ring[i] - ring[0], b = ring[(i + 1) % ring.Count] - ring[0];
                sum += (double)a.x * b.y - (double)a.y * b.x;
            }
            return (float)sum;
        }

        private static float Area(Vector2[] at, IList<int> triangles)
        {
            float all = 0f;
            for (int t = 0; t < triangles.Count; t += 3) all += Area(at[triangles[t]], at[triangles[t + 1]], at[triangles[t + 2]]);
            return all;
        }

        /// <summary>An edge that only one triangle has is a part of the outline. All of them have to make one ring.</summary>
        private bool FindBorder(IList<int> triangles)
        {
            Dictionary<long, int> edges = new Dictionary<long, int>();
            for (int t = 0; t < triangles.Count; t += 3)
                for (int k = 0; k < 3; k++)
                {
                    long key = Edge(triangles[t + k], triangles[t + (k + 1) % 3]);
                    // Two triangles that use an edge the same way lie over each other.
                    if (edges.ContainsKey(key)) return false;
                    edges[key] = t;
                }
            Dictionary<int, int> next = new Dictionary<int, int>();
            foreach (KeyValuePair<long, int> e in edges)
            {
                int from = (int)(e.Key >> 32), to = (int)(e.Key & 0xffffffff);
                if (edges.ContainsKey(Edge(to, from))) continue;
                if (next.ContainsKey(from)) return false;
                next[from] = to;
            }
            if (next.Count < 3) return false;
            List<int> ring = new List<int>();
            int first = -1;
            foreach (KeyValuePair<int, int> e in next) if (first < 0 || e.Key < first) first = e.Key;
            for (int at = first; ;)
            {
                ring.Add(at);
                if (!next.TryGetValue(at, out at) || ring.Count > next.Count) return false;
                if (at == first) break;
            }
            if (ring.Count != next.Count) return false;
            _border = ring.ToArray();
            // Triangles that lie over each other have more area than what is inside the outline.
            float whole = Area(Array.ConvertAll<int, Vector2>(_border, delegate(int i) { return _made[i]; })), all = Area(_made, triangles);
            return whole > 0f && Math.Abs(whole - all) < all * 0.01f;
        }

        private static long Edge(int from, int to) { return ((long)from << 32) | (uint)to; }

        private bool FindInside()
        {
            bool[] around = new bool[_made.Length], used = new bool[_made.Length];
            foreach (int i in _border) around[i] = true;
            foreach (int i in _triangles) used[i] = true;
            List<int> inside = new List<int>();
            for (int i = 0; i < _made.Length; i++) if (!around[i]) { if (!used[i]) return false; inside.Add(i); }
            if ((long)inside.Count * _border.Length > MostNumbers) return false;
            _inside = inside.ToArray();
            Vector2[] ring = Array.ConvertAll<int, Vector2>(_border, delegate(int i) { return _made[i]; });
            _belongs = Array.ConvertAll<int, float[]>(_inside, delegate(int i) { return Belongs(ring, _made[i]); });
            return Array.IndexOf(_belongs, null) < 0;
        }

        /// <summary>
        /// How much a place inside a ring belongs to each corner of it. It is the average of the corners with these numbers, and when they are
        /// moved it moves with the closest ones. They are called mean value coordinates.
        /// </summary>
        /// <returns>Null when the place is outside the ring.</returns>
        private static float[] Belongs(Vector2[] ring, Vector2 at)
        {
            int n = ring.Length;
            float[] w = new float[n];
            double[] half = new double[n];
            double around = 0.0;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = ring[i] - at, b = ring[(i + 1) % n] - at;
                if (a.sqrMagnitude < 1e-10f) { w[i] = 1f; return w; }
                double cross = (double)a.x * b.y - (double)a.y * b.x, dot = (double)a.x * b.x + (double)a.y * b.y;
                // On the line between the two.
                if (Math.Abs(cross) < 1e-9 && dot < 0.0)
                {
                    float far = a.magnitude / (a.magnitude + b.magnitude);
                    w[i] = 1f - far;
                    w[(i + 1) % n] = far;
                    return w;
                }
                double angle = Math.Atan2(cross, dot);
                around += angle;
                half[i] = Math.Tan(angle / 2.0);
            }
            if (around < Math.PI) return null;
            double sum = 0.0;
            double[] all = new double[n];
            for (int i = 0; i < n; i++) sum += all[i] = (half[(i + n - 1) % n] + half[i]) / (ring[i] - at).magnitude;
            for (int i = 0; i < n; i++) w[i] = (float)(all[i] / sum);
            return w;
        }

        /// <summary>How high each point is over what the whole lies on, when it is as thick as it is now and lies on something level.</summary>
        /// <param name="now">The points where they are now, in its own directions.</param>
        public float[] Heights(Vector3[] now)
        {
            float[] low = new float[_made.Length], high = new float[now.Length];
            for (int i = 0; i < low.Length; i++) low[i] = float.MaxValue;
            for (int i = 0; i < now.Length; i++) if (CornerOf[i] >= 0) low[CornerOf[i]] = Math.Min(low[CornerOf[i]], now[i].y);
            for (int i = 0; i < now.Length; i++) if (CornerOf[i] >= 0) high[i] = now[i].y - low[CornerOf[i]] + _foot[CornerOf[i]];
            return high;
        }

        /// <summary>The shape with another outline.</summary>
        public sealed class Drawn
        {
            /// <summary>Where each corner goes. The height is between those of the corners that were clicked.</summary>
            public Vector3[] Places;
            /// <summary>Those that lie where the player has clicked.</summary>
            public bool[] Clicked;
            /// <summary>The lines cross each other.</summary>
            public bool Crosses;
            /// <summary>Some of it lies outside the outline, because it cannot be bent that much.</summary>
            public bool Spills;
            /// <summary>In square meters, seen from above.</summary>
            public float Area;
        }

        /// <param name="corners">Where the player has clicked, one after the other. There are at least three, and no more than <see cref="Count"/>.</param>
        /// <param name="ahead">The direction its picture has upwards, seen from above. It is 1 long.</param>
        public Drawn Draw(IList<Vector3> corners, Vector2 ahead)
        {
            Drawn d = new Drawn { Places = new Vector3[_made.Length], Clicked = new bool[_made.Length], Crosses = Crosses(corners) };
            List<Vector3> way = new List<Vector3>(corners);
            float area = Area(way.ConvertAll<Vector2>(Flat));
            if (area < 0f) way.Reverse();
            d.Area = Math.Abs(area) / 2f;
            bool[] clicked;
            Vector3[] ring = Spread(way, _border.Length, out clicked);
            List<int> starts = Starts(ring, ahead);
            Put(d, ring, clicked, starts[0]);
            if (d.Crosses || !d.Spills) return d;
            if (_inside.Length == 1)
            {
                // All triangles meet in the middle, so that has to be where the whole outline can be seen from.
                Vector2? middle = SeesAll(Array.ConvertAll<Vector3, Vector2>(ring, Flat));
                if (middle == null) return d;
                Vector3 was = d.Places[_inside[0]];
                d.Places[_inside[0]] = new Vector3(middle.Value.x, was.y, middle.Value.y);
                d.Spills = Spills(d.Places, d.Area);
                if (d.Spills) d.Places[_inside[0]] = was;
                return d;
            }
            // Its triangles can lie better when another corner of it is the first one, but then its picture is turned.
            for (int i = 1; i < starts.Count && i * _triangles.Length < MostTried; i++)
            {
                Put(d, ring, clicked, starts[i]);
                if (!d.Spills) return d;
            }
            Put(d, ring, clicked, starts[0]);
            return d;
        }

        /// <summary>Lets the corner of the outline with this number be the first one of a ring.</summary>
        private void Put(Drawn d, Vector3[] ring, bool[] clicked, int first)
        {
            for (int i = 0; i < ring.Length; i++)
            {
                int corner = _border[(i + first) % ring.Length];
                d.Places[corner] = ring[i];
                d.Clicked[corner] = clicked[i];
            }
            for (int i = 0; i < _inside.Length; i++) d.Places[_inside[i]] = Sum(_belongs[i], d.Places);
            d.Spills = Spills(d.Places, d.Area);
        }

        /// <summary>A place inside a ring that is close to one of its corners.</summary>
        /// <param name="far">How close, in meters. It is closer when the lines there are short.</param>
        public static Vector3 Inside(IList<Vector3> ring, int number, float far)
        {
            int n = ring.Count;
            Vector2 at = Flat(ring[number]), before = Flat(ring[(number + n - 1) % n]) - at, after = Flat(ring[(number + 1) % n]) - at;
            // The inside is to the left of each line when the ring goes around like that.
            float side = Area(new List<Vector3>(ring).ConvertAll<Vector2>(Flat)) > 0f ? 1f : -1f;
            Vector2 way = (new Vector2(before.y, -before.x).normalized + new Vector2(-after.y, after.x).normalized) * side;
            // Both lines go the same way when nothing is between them.
            if (way.sqrMagnitude < 1e-6f) way = (before + after) * side;
            way = way.normalized * Math.Min(far, Math.Min(before.magnitude, after.magnitude) / 4f);
            return ring[number] + new Vector3(way.x, 0f, way.y);
        }

        private static Vector2 Flat(Vector3 p) { return new Vector2(p.x, p.z); }

        private Vector3 Sum(float[] belongs, Vector3[] places)
        {
            // From the first one, because the numbers of a city are large.
            Vector3 from = places[_border[0]], sum = Vector3.zero;
            for (int i = 0; i < belongs.Length; i++) sum += (places[_border[i]] - from) * belongs[i];
            return from + sum;
        }

        /// <summary>Lets every corner that was clicked have one of the ring, and spreads the rest evenly along the lines between them.</summary>
        private static Vector3[] Spread(List<Vector3> corners, int count, out bool[] clicked)
        {
            int n = corners.Count;
            float[] length = new float[n];
            int[] parts = new int[n];
            for (int i = 0; i < n; i++)
            {
                length[i] = Vector3.Distance(corners[i], corners[(i + 1) % n]);
                parts[i] = 1;
            }
            for (int left = count - n; left > 0; left--)
            {
                int longest = 0;
                for (int i = 1; i < n; i++) if (length[i] / parts[i] > length[longest] / parts[longest] * 1.0001f) longest = i;
                parts[longest]++;
            }
            List<Vector3> ring = new List<Vector3>(count);
            clicked = new bool[count];
            for (int i = 0; i < n; i++)
            {
                clicked[ring.Count] = true;
                for (int k = 0; k < parts[i]; k++) ring.Add(corners[i] + (corners[(i + 1) % n] - corners[i]) * ((float)k / parts[i]));
            }
            return ring.ToArray();
        }

        /// <summary>The corners of the outline that the first one of a ring can be. With the first of them the picture is turned and pulled the least.</summary>
        private List<int> Starts(Vector3[] ring, Vector2 ahead)
        {
            int n = ring.Length;
            Vector2[] made = Even(Array.ConvertAll<int, Vector2>(_border, delegate(int i) { return _made[i]; }), Vector2.up), to = Even(Array.ConvertAll<Vector3, Vector2>(ring, Flat), ahead);
            List<int> starts = new List<int>();
            List<float> off = new List<float>();
            for (int s = 0; s < n; s += Math.Max(1, n / MostTurns))
            {
                float sum = 0f;
                for (int i = 0; i < n; i++) sum += (made[(i + s) % n] - to[i]).sqrMagnitude;
                int at = off.Count;
                while (at > 0 && sum < off[at - 1] * 0.9999f) at--;
                off.Insert(at, sum);
                starts.Insert(at, s);
            }
            return starts;
        }

        /// <summary>The same ring with its middle in zero, as large as any other, and turned so that <paramref name="ahead"/> is up.</summary>
        private static Vector2[] Even(Vector2[] ring, Vector2 ahead)
        {
            Vector2 middle = Vector2.zero;
            foreach (Vector2 p in ring) middle += (p - ring[0]) / ring.Length;
            middle += ring[0];
            float size = 0f;
            foreach (Vector2 p in ring) size += (p - middle).sqrMagnitude / ring.Length;
            size = (float)Math.Sqrt(Math.Max(size, 1e-12f));
            return Array.ConvertAll<Vector2, Vector2>(ring, delegate(Vector2 p)
            {
                p = (p - middle) / size;
                return new Vector2(p.x * ahead.y - p.y * ahead.x, p.x * ahead.x + p.y * ahead.y);
            });
        }

        /// <summary>Whether a triangle has been turned over. Then it covers something that is outside, or something else twice.</summary>
        private bool Spills(Vector3[] places, float area)
        {
            for (int t = 0; t < _triangles.Length; t += 3)
            {
                Vector2 a = Flat(places[_triangles[t]]), b = Flat(places[_triangles[t + 1]]), c = Flat(places[_triangles[t + 2]]);
                if (Area(a, b, c) < -area * 1e-4f) return true;
            }
            return false;
        }

        /// <summary>Whether two lines of a ring cross. Lines that only meet in a corner do not.</summary>
        private static bool Crosses(IList<Vector3> ring)
        {
            int n = ring.Count;
            for (int i = 0; i < n; i++)
                for (int k = i + 2; k < n; k++)
                {
                    if (i == 0 && k == n - 1) continue;
                    Vector2 a = Flat(ring[i]), b = Flat(ring[i + 1]), c = Flat(ring[k]), d = Flat(ring[(k + 1) % n]);
                    if (Area(a, b, c) > 0f != Area(a, b, d) > 0f && Area(c, d, a) > 0f != Area(c, d, b) > 0f) return true;
                }
            return false;
        }

        /// <summary>A place that the whole of a ring can be seen from, or null when there is none. The ring goes around with its inside to the left.</summary>
        private static Vector2? SeesAll(Vector2[] ring)
        {
            Vector2 low = ring[0], high = ring[0];
            foreach (Vector2 p in ring) { low = Vector2.Min(low, p); high = Vector2.Max(high, p); }
            List<Vector2> left = new List<Vector2> { low, new Vector2(high.x, low.y), high, new Vector2(low.x, high.y) };
            for (int i = 0; i < ring.Length && left.Count > 2; i++)
            {
                Vector2 a = ring[i], b = ring[(i + 1) % ring.Length];
                if ((b - a).sqrMagnitude < 1e-10f) continue;
                List<Vector2> cut = new List<Vector2>();
                for (int k = 0; k < left.Count; k++)
                {
                    Vector2 p = left[k], q = left[(k + 1) % left.Count];
                    float at = Area(a, b, p), then = Area(a, b, q);
                    if (at >= 0f) cut.Add(p);
                    if (at > 0f && then < 0f || at < 0f && then > 0f) cut.Add(p + (q - p) * (at / (at - then)));
                }
                left = cut;
            }
            if (left.Count < 3 || Area(left) < 1e-6f) return null;
            Vector2 sum = Vector2.zero;
            float all = 0f;
            for (int i = 1; i + 1 < left.Count; i++)
            {
                float area = Area(left[0], left[i], left[i + 1]);
                sum += ((left[i] - left[0]) + (left[i + 1] - left[0])) / 3f * area;
                all += area;
            }
            return left[0] + sum / all;
        }
    }
}
