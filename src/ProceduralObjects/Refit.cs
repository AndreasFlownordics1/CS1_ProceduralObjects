using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// Authors change their assets after cities have been built with them. A city has stored where the points of a changed object lie, by the
    /// numbers they had then, and nothing says which points of the new asset they are. The object is still shown as well as it can be: first by
    /// looking for the stored points in the new asset, as many objects are only a part of one that was moved, and otherwise by stretching the new
    /// asset to the size of the old object. What the city has stored stays as it is.
    /// </summary>
    public static class Refit
    {
        /// <summary>How close two points have to be to count as the same one, in meters.</summary>
        private const float Near = 0.004f;
        /// <summary>So many of the stored points have to be found again before a part is believed.</summary>
        private const float Enough = 0.9f;
        private const int MostTried = 200, MostCompared = 6000;

        /// <param name="shape">The asset as it is now.</param>
        /// <param name="stored">The points of the object, in the order of an older one.</param>
        public static Form To(Form shape, Vector3[] stored)
        {
            Cloud wanted = new Cloud(stored), now = new Cloud(shape.Points);
            return Part(shape, wanted, now) ?? Stretched(shape, wanted, now);
        }

        /// <summary>The object is a part of the asset, moved but not turned or stretched. The other points were pushed together out of sight.</summary>
        private static Form Part(Form shape, Cloud wanted, Cloud now)
        {
            if (now.Points.Count > MostCompared) return null;
            // Every pair of a stored and a new point says how far it could have been moved. The right answer comes again and again.
            Dictionary<Spot, int> votes = new Dictionary<Spot, int>();
            Spot best = new Spot();
            int most = 0, step = Math.Max(1, wanted.Points.Count / MostTried);
            for (int i = 0; i < wanted.Points.Count; i += step)
                foreach (Vector3 p in now.Points)
                {
                    Spot way = new Spot(wanted.Points[i] - p, Near);
                    int n;
                    votes.TryGetValue(way, out n);
                    votes[way] = ++n;
                    if (n > most) { most = n; best = way; }
                }
            // An answer can lie on the edge between two spots, so the ones around the best count too.
            Vector3 sum = Vector3.zero;
            int near = 0;
            for (int i = 0; i < wanted.Points.Count; i += step)
                foreach (Vector3 p in now.Points)
                {
                    Vector3 way = wanted.Points[i] - p;
                    if (!new Spot(way, Near).Touches(best)) continue;
                    sum += way;
                    near++;
                }
            if (near == 0) return null;
            Vector3 moved = sum / near;
            int found = 0;
            foreach (Vector3 p in wanted.Points) { Vector3 other; if (now.Find(p - moved, out other)) found++; }
            if (found < wanted.Points.Count * Enough) return null;

            Form f = shape.Copy();
            f.Points = new Vector3[shape.Points.Length];
            bool[] there = new bool[shape.Points.Length];
            for (int i = 0; i < f.Points.Length; i++)
            {
                Vector3 other;
                there[i] = wanted.Find(shape.Points[i] + moved, out other);
                f.Points[i] = there[i] ? other : wanted.Commonest;
            }
            List<int> triangles = new List<int>(shape.Triangles.Length);
            for (int i = 0; i < shape.Triangles.Length; i += 3)
                if (there[shape.Triangles[i]] && there[shape.Triangles[i + 1]] && there[shape.Triangles[i + 2]]) for (int k = 0; k < 3; k++) triangles.Add(shape.Triangles[i + k]);
            f.Triangles = triangles.ToArray();
            return f;
        }

        /// <summary>
        /// The whole asset in the box of the stored points. In each direction either everything is stretched, or both halves keep their size and
        /// only what is between them gets longer. The one that brings most points where the stored ones are is taken.
        /// </summary>
        private static Form Stretched(Form shape, Cloud wanted, Cloud now)
        {
            int best = -1, choice = 0;
            for (int ways = 0; ways < 8; ways++)
            {
                int hits = 0;
                foreach (Vector3 p in now.Points) { Vector3 other; if (wanted.Find(Stretch(p, now, wanted, ways), out other)) hits++; }
                if (hits <= best) continue;
                best = hits;
                choice = ways;
            }
            Form f = shape.Copy();
            f.Points = new Vector3[shape.Points.Length];
            for (int i = 0; i < f.Points.Length; i++) f.Points[i] = Stretch(shape.Points[i], now, wanted, choice);
            return f;
        }

        private static Vector3 Stretch(Vector3 p, Cloud from, Cloud to, int ways)
        {
            for (int k = 0; k < 3; k++)
            {
                float low = from.Low[k], high = from.High[k], lowTo = to.Low[k], highTo = to.High[k];
                if ((ways & 1 << k) != 0) p[k] = p[k] < (low + high) / 2f ? p[k] - low + lowTo : p[k] - high + highTo;
                else p[k] = high - low < 0.0001f ? p[k] - low + lowTo : lowTo + (p[k] - low) / (high - low) * (highTo - lowTo);
            }
            return p;
        }

        /// <summary>Points without the ones that lie in the same place, and a quick way to find one again.</summary>
        private sealed class Cloud
        {
            public readonly List<Vector3> Points = new List<Vector3>();
            public readonly Vector3 Low, High, Commonest;
            private readonly Dictionary<Spot, int> _where = new Dictionary<Spot, int>();

            public Cloud(Vector3[] all)
            {
                List<int> times = new List<int>();
                Low = High = all.Length > 0 ? all[0] : Vector3.zero;
                int most = 0;
                foreach (Vector3 p in all)
                {
                    Low = Vector3.Min(Low, p);
                    High = Vector3.Max(High, p);
                    Spot spot = new Spot(p, Near);
                    int i;
                    if (!_where.TryGetValue(spot, out i))
                    {
                        _where[spot] = i = Points.Count;
                        Points.Add(p);
                        times.Add(0);
                    }
                    if (++times[i] <= most) continue;
                    most = times[i];
                    Commonest = p;
                }
            }

            public bool Find(Vector3 p, out Vector3 found)
            {
                Spot spot = new Spot(p, Near);
                float best = Near * Near;
                found = p;
                bool any = false;
                for (int n = 0; n < 27; n++)
                {
                    int i;
                    if (!_where.TryGetValue(spot.Beside(n % 3 - 1, n / 3 % 3 - 1, n / 9 - 1), out i)) continue;
                    float d = (Points[i] - p).sqrMagnitude;
                    if (d > best) continue;
                    best = d;
                    found = Points[i];
                    any = true;
                }
                return any;
            }
        }

        /// <summary>A small box in space.</summary>
        private struct Spot : IEquatable<Spot>
        {
            private readonly int _x, _y, _z;

            private Spot(int x, int y, int z) { _x = x; _y = y; _z = z; }
            public Spot(Vector3 v, float size) : this((int)Math.Floor(v.x / size), (int)Math.Floor(v.y / size), (int)Math.Floor(v.z / size)) { }

            public Spot Beside(int x, int y, int z) { return new Spot(_x + x, _y + y, _z + z); }
            public bool Touches(Spot other) { return Math.Abs(_x - other._x) <= 1 && Math.Abs(_y - other._y) <= 1 && Math.Abs(_z - other._z) <= 1; }
            public bool Equals(Spot other) { return _x == other._x && _y == other._y && _z == other._z; }
            public override bool Equals(object other) { return other is Spot && Equals((Spot)other); }
            public override int GetHashCode() { return _x * 73856093 ^ _y * 19349663 ^ _z * 83492791; }
        }
    }
}
