using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// Shapes something after the ground below it, a roof above it, or a wall behind it. Every corner goes the same way until something stops it.
    /// What is as thick everywhere, such as a sign or a floor, then lies on it all over. Anything else, such as a fence or a group, stands on it
    /// with its lowest corners and is bent as much as the ground is, so the rest of it stays as high above those as it was.
    /// </summary>
    public sealed class Laying
    {
        /// <summary>Corners are straight behind each other when they are no farther apart than this, in meters.</summary>
        private const float Beside = 0.003f;
        /// <summary>A thing is as thick everywhere when it differs no more than this, in meters and as a part of the thickness.</summary>
        private const float Even = 0.005f, EvenPart = 0.02f;
        /// <summary>
        /// Where the ground or a wall goes back by more than this from one line to the next, it ends there. In meters, and for each meter between the
        /// two lines.
        /// </summary>
        private const float Step = 0.5f, Steep = 1.5f;
        /// <summary>With more lines than this it would take too long to look for such edges.</summary>
        private const int MostLooked = 4000;

        private sealed class Part
        {
            public Vector3[] Corners;
            public float[] Depth;
            /// <summary>The line that each corner lies on.</summary>
            public int[] Line;
            public int[] Triangles;
            /// <summary>For something flat with several layers: how far each corner is before the last layer. Null when all are in one.</summary>
            public float[] Before;
            public bool IsThin;
        }

        /// <summary>A place between two or three corners, where the ground can come through.</summary>
        private struct Spot { public Part Of; public int A, B, C; }

        /// <summary>The way everything goes. It is 1 long.</summary>
        public readonly Vector3 Way;
        private readonly Vector3 _side, _over;
        private readonly List<Part> _parts = new List<Part>();
        /// <summary>For each line: where it is seen along the way, and how deep its first and its last corner are.</summary>
        private readonly List<Vector2> _at = new List<Vector2>();
        private readonly List<float> _low = new List<float>(), _high = new List<float>();
        private float _first = float.MaxValue, _last = float.MinValue;
        /// <summary>How deep each line gets before something stops it.</summary>
        private float[] _stop;
        private List<Spot> _spots;
        /// <summary>The shape has so many corners that nothing can come through between them.</summary>
        private const int MostSpots = 6000;

        public Laying(Vector3 way)
        {
            Way = way.normalized;
            _side = Vector3.Cross(Way, Mathf.Abs(Way.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            _over = Vector3.Cross(Way, _side);
        }

        /// <summary>How many lines there are. Corners straight behind each other share one.</summary>
        public int Lines { get { return _at.Count; } }

        /// <summary>Two are the same when they were laid down together.</summary>
        public readonly object Lot = new object();

        /// <summary>How many things it is made of.</summary>
        public int Count { get { return _parts.Count; } }

        /// <summary>Whether all of it is as thick everywhere, and so lies on what stops it all over. Several things together never are.</summary>
        public bool IsThin { get { return _parts.Count == 1 && _parts[0].IsThin; } }

        /// <summary>
        /// Whether the front of a sheet comes to lie on what stops it. Then the two would be seen through each other. Something that is closed has
        /// its back there.
        /// </summary>
        public bool IsOpen
        {
            get
            {
                if (_isOpen != null) return _isOpen.Value;
                _isOpen = false;
                foreach (Part p in _parts)
                {
                    float open = 0f, all = 0f;
                    for (int t = 0; t + 2 < p.Triangles.Length; t += 3)
                    {
                        int a = p.Triangles[t], b = p.Triangles[t + 1], c = p.Triangles[t + 2];
                        float area = Vector3.Dot(Vector3.Cross(p.Corners[b] - p.Corners[a], p.Corners[c] - p.Corners[a]), Way);
                        all += Math.Abs(area);
                        if (area < 0f && Before(p, a) < Even && Before(p, b) < Even && Before(p, c) < Even) open -= area;
                    }
                    if (open > all * OpenPart) _isOpen = true;
                }
                return _isOpen.Value;
            }
        }

        private bool? _isOpen;

        /// <summary>A smaller part than this does not count.</summary>
        private const float OpenPart = 0.05f;

        /// <summary>How thick it is, in meters.</summary>
        public float Thick
        {
            get
            {
                if (!IsThin) return _last - _first;
                float most = 0f;
                for (int i = 0; i < _at.Count; i++) most = Math.Max(most, _high[i] - _low[i]);
                foreach (Part p in _parts) if (p.Before != null) most = Math.Max(most, Mathf.Max(p.Before));
                return most;
            }
        }

        /// <summary>The corners of a shape. Points in the same place are one corner.</summary>
        /// <param name="of">For each point its corner, or -1 when no triangle uses it.</param>
        public static Vector3[] Corners(Vector3[] points, int[] triangles, out int[] of)
        {
            of = new int[points.Length];
            for (int i = 0; i < of.Length; i++) of[i] = -1;
            List<Vector3> all = new List<Vector3>();
            Dictionary<Shaping.Place, int> had = new Dictionary<Shaping.Place, int>();
            foreach (int p in triangles)
            {
                if (of[p] >= 0) continue;
                Shaping.Place at = new Shaping.Place(points[p]);
                if (!had.TryGetValue(at, out of[p]))
                {
                    had[at] = of[p] = all.Count;
                    all.Add(points[p]);
                }
            }
            return all.ToArray();
        }

        /// <summary>Adds something that is laid down together with the rest.</summary>
        /// <param name="corners">Not far from zero, because the numbers get less exact there.</param>
        /// <param name="triangles">Three corners for each.</param>
        /// <param name="before">For something flat: how far each corner was before its last layer when it was made. Null for anything else.</param>
        public void Add(Vector3[] corners, int[] triangles, float[] before)
        {
            Part part = new Part { Corners = corners, Triangles = triangles, Depth = new float[corners.Length], Line = new int[corners.Length] };
            int first = _at.Count;
            Dictionary<long, List<int>> near = new Dictionary<long, List<int>>();
            for (int i = 0; i < corners.Length; i++)
            {
                Vector2 at = Seen(corners[i]);
                float deep = part.Depth[i] = Vector3.Dot(corners[i], Way);
                int line = Find(near, at);
                if (line < 0)
                {
                    line = _at.Count;
                    _at.Add(at);
                    _low.Add(deep);
                    _high.Add(deep);
                    long key = Key(at, 0, 0);
                    List<int> there;
                    if (!near.TryGetValue(key, out there)) near[key] = there = new List<int>();
                    there.Add(line);
                }
                part.Line[i] = line;
                _low[line] = Math.Min(_low[line], deep);
                _high[line] = Math.Max(_high[line], deep);
                _first = Math.Min(_first, deep);
                _last = Math.Max(_last, deep);
            }
            float least = float.MaxValue, most = 0f;
            for (int i = first; i < _at.Count; i++)
            {
                least = Math.Min(least, _high[i] - _low[i]);
                most = Math.Max(most, _high[i] - _low[i]);
            }
            bool even = most - least <= Math.Max(Even, most * EvenPart);
            if (!even || most <= Beside) part.Before = before;
            part.IsThin = part.Before != null || even && (most > Beside || IsSheet(corners, triangles));
            _parts.Add(part);
            _isOpen = null;
            _spots = null;
        }

        private Vector2 Seen(Vector3 p) { return new Vector2(Vector3.Dot(p, _side), Vector3.Dot(p, _over)); }

        private static long Key(Vector2 at, int x, int y) { return ((long)((int)Math.Floor(at.x / Beside) + x) << 32) ^ (uint)((int)Math.Floor(at.y / Beside) + y); }

        private int Find(Dictionary<long, List<int>> near, Vector2 at)
        {
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                {
                    List<int> there;
                    if (!near.TryGetValue(Key(at, x, y), out there)) continue;
                    foreach (int line in there) if ((_at[line] - at).sqrMagnitude <= Beside * Beside) return line;
                }
            return -1;
        }

        /// <summary>Whether it is a single sheet, and not a body with a front and a back. Seen along the way, all of a sheet faces the same side.</summary>
        private bool IsSheet(Vector3[] corners, int[] triangles)
        {
            Dictionary<Triangle, float> had = new Dictionary<Triangle, float>();
            double one = 0.0, both = 0.0, all = 0.0;
            for (int t = 0; t + 2 < triangles.Length; t += 3)
            {
                int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
                Vector2 to = Seen(corners[b]) - Seen(corners[a]), other = Seen(corners[c]) - Seen(corners[a]);
                float area = to.x * other.y - to.y * other.x, twin;
                Triangle of = new Triangle(a, b, c);
                if (had.TryGetValue(of, out twin))
                {
                    // Some sheets were made with a second one that is seen from behind.
                    if (twin * area < 0f)
                    {
                        one -= twin;
                        both += Math.Abs(twin);
                        had[of] = 0f;
                    }
                    continue;
                }
                had[of] = area;
                one += area;
                all += Math.Abs(area);
            }
            return all > 1e-6 && Math.Abs(one) + both > all * 0.9;
        }

        /// <summary>Three corners, whichever comes first.</summary>
        private struct Triangle : IEquatable<Triangle>
        {
            private readonly int _a, _b, _c;

            public Triangle(int a, int b, int c)
            {
                _a = Math.Min(a, Math.Min(b, c));
                _c = Math.Max(a, Math.Max(b, c));
                _b = a + b + c - _a - _c;
            }

            public bool Equals(Triangle other) { return _a == other._a && _b == other._b && _c == other._c; }
            public override bool Equals(object other) { return other is Triangle && Equals((Triangle)other); }
            public override int GetHashCode() { return _a * 73856093 ^ _b * 19349663 ^ _c * 83492791; }
        }

        /// <summary>Where to look from.</summary>
        /// <param name="before">How far before the first corner on the line, in meters.</param>
        public Vector3 From(int line, float before) { return _side * _at[line].x + _over * _at[line].y + Way * (_low[line] - before); }

        /// <summary>
        /// Tells what stops the lines. Where one goes past the edge of a wall, and only meets something far behind it, the corner goes as far as the
        /// ones beside it.
        /// </summary>
        /// <param name="far">How far each line gets, counted from <see cref="From"/>. Not a number when nothing stops it.</param>
        /// <returns>False when nothing stops any of them.</returns>
        public bool Meet(float[] far, float before)
        {
            _stop = new float[_at.Count];
            for (int i = 0; i < _stop.Length; i++) _stop[i] = _low[i] - before + far[i];
            if (Settle(_stop, _at)) return true;
            _stop = null;
            return false;
        }

        /// <summary>Gives each line that goes past the edge of what stops the others the depth of the closest one that does not.</summary>
        /// <param name="stop">How deep each line gets. Not a number when nothing stops it.</param>
        /// <param name="at">Where the lines are, seen along the way.</param>
        /// <returns>False when nothing stops any of them.</returns>
        public static bool Settle(float[] stop, IList<Vector2> at)
        {
            List<int> past = new List<int>(), stopped = new List<int>();
            int nearest = -1;
            for (int i = 0; i < stop.Length; i++) if (!float.IsNaN(stop[i]) && (nearest < 0 || stop[i] < stop[nearest])) nearest = i;
            if (nearest < 0) return false;
            bool look = stop.Length <= MostLooked;
            for (int i = 0; i < stop.Length; i++) if (i == nearest || !look && !float.IsNaN(stop[i])) stopped.Add(i); else past.Add(i);
            // From the one that is stopped first to all that belong to the same ground or wall.
            for (int n = 0; look && n < stopped.Count; n++)
            {
                int k = stopped[n];
                for (int i = past.Count - 1; i >= 0; i--)
                {
                    float back = stop[past[i]] - stop[k];
                    if (!(back <= Step) && !(back * back <= Steep * Steep * (at[past[i]] - at[k]).sqrMagnitude)) continue;
                    stopped.Add(past[i]);
                    past[i] = past[past.Count - 1];
                    past.RemoveAt(past.Count - 1);
                }
            }
            foreach (int i in past)
            {
                float close = float.MaxValue;
                foreach (int k in stopped)
                {
                    float off = (at[k] - at[i]).sqrMagnitude;
                    if (off >= close) continue;
                    close = off;
                    stop[i] = stop[k];
                }
            }
            return true;
        }

        /// <summary>Where the corners of one of the things go.</summary>
        /// <param name="much">How much of the way they go, from 0 to 1.</param>
        /// <param name="thick">How much of its thickness is left, from 0 to 1.</param>
        /// <param name="gap">How far before what stops it, in meters.</param>
        public Vector3[] To(int part, float much, float thick, float gap)
        {
            Part p = _parts[part];
            Vector3[] to = (Vector3[])p.Corners.Clone();
            if (_stop == null) return to;
            for (int i = 0; i < to.Length; i++) to[i] += Way * (Goal(p, i, much, thick, gap) - p.Depth[i]);
            return to;
        }

        /// <summary>How deep a corner comes to be.</summary>
        private float Goal(Part p, int corner, float much, float thick, float gap)
        {
            float deep = p.Depth[corner];
            return deep + (_stop[p.Line[corner]] - gap - Before(p, corner) * thick - deep) * much;
        }

        /// <summary>How far before what stops it a corner stays, in meters.</summary>
        private float Before(Part p, int corner)
        {
            return !IsThin ? _last - p.Depth[corner] : p.Before != null ? p.Before[corner] : _high[p.Line[corner]] - p.Depth[corner];
        }

        /// <summary>
        /// Places between the corners of the side that is laid down. Something with few corners cannot follow what lies between them, so there it can
        /// come through.
        /// </summary>
        public int Spots
        {
            get
            {
                if (_spots != null) return _spots.Count;
                _spots = new List<Spot>();
                foreach (Part p in _parts)
                {
                    if (!p.IsThin) continue;
                    Dictionary<long, bool> had = new Dictionary<long, bool>();
                    for (int t = 0; t + 2 < p.Triangles.Length && _spots.Count < MostSpots; t += 3)
                    {
                        int a = p.Triangles[t], b = p.Triangles[t + 1], c = p.Triangles[t + 2];
                        if (!IsLast(p, a) || !IsLast(p, b) || !IsLast(p, c)) continue;
                        _spots.Add(new Spot { Of = p, A = a, B = b, C = c });
                        Between(p, a, b, had);
                        Between(p, b, c, had);
                        Between(p, c, a, had);
                    }
                }
                return _spots.Count;
            }
        }

        private bool IsLast(Part p, int corner) { return p.Before != null ? p.Before[corner] < Even : p.Depth[corner] > _high[p.Line[corner]] - Even; }

        private void Between(Part p, int a, int b, Dictionary<long, bool> had)
        {
            long key = ((long)Math.Min(a, b) << 32) | (uint)Math.Max(a, b);
            if (had.ContainsKey(key)) return;
            had[key] = true;
            _spots.Add(new Spot { Of = p, A = a, B = b, C = -1 });
        }

        private Vector2 Middle(Spot s)
        {
            Vector2 a = _at[s.Of.Line[s.A]], b = _at[s.Of.Line[s.B]];
            return s.C < 0 ? (a + b) / 2f : (a + b + _at[s.Of.Line[s.C]]) / 3f;
        }

        private float Lowest(Spot s)
        {
            float low = Math.Min(_low[s.Of.Line[s.A]], _low[s.Of.Line[s.B]]);
            return s.C < 0 ? low : Math.Min(low, _low[s.Of.Line[s.C]]);
        }

        /// <summary>Where to look from at a place between the corners.</summary>
        public Vector3 FromSpot(int spot, float before)
        {
            Vector2 at = Middle(_spots[spot]);
            return _side * at.x + _over * at.y + Way * (Lowest(_spots[spot]) - before);
        }

        /// <summary>How far what it lies on comes through it at most, in meters. Nothing when that is 0 or less.</summary>
        /// <param name="far">How far each line from <see cref="FromSpot"/> gets.</param>
        public float Through(float[] far, float before, float much, float thick, float gap)
        {
            float most = 0f;
            for (int i = 0; _stop != null && i < far.Length; i++)
            {
                Spot s = _spots[i];
                float deep = Goal(s.Of, s.A, much, thick, gap) + Goal(s.Of, s.B, much, thick, gap);
                deep = s.C < 0 ? deep / 2f : (deep + Goal(s.Of, s.C, much, thick, gap)) / 3f;
                float through = deep - (Lowest(s) - before + far[i]);
                if (through > most) most = through;
            }
            return most;
        }
    }
}
