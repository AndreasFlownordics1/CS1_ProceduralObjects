using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// Works out the shape of an object from what the city has stored: corner points of its own or none, and rules for the picture and the light.
    /// Everything else comes from the asset it was made from.
    /// </summary>
    public static class Shaping
    {
        /// <summary>The numbers the old mod has for <see cref="StoredObject.Smoothing"/>.</summary>
        public const int Smooth60 = 0, AsAsset = 1, Usual = 2, Smooth30 = 3, Sharp = 4;

        /// <summary>
        /// The shape in the object's own space, or null when the asset has not the same points any more. Then there is <see cref="Refit"/>.
        /// </summary>
        /// <param name="shape">The shape of the asset.</param>
        /// <param name="known">The cube or the square when it is made from one of those, otherwise null.</param>
        /// <param name="light">False for a surface, which keeps the light of its asset.</param>
        public static Form Of(StoredObject o, Form shape, string known, bool light)
        {
            Vector3[] points = Points(o);
            if (points == null)
            {
                if (!o.Flipped) return shape;
                Form turned = shape.Copy();
                turned.Triangles = Flip(shape.Triangles);
                return turned;
            }
            if (points.Length != shape.Points.Length) return null;
            Form f = shape.Copy();
            f.Points = points;
            if (known != null && !o.FixedPicture) f.Picture = Shapes.Repeat(known, points, o.Tiling);
            if (o.Flipped) f.Triangles = Flip(shape.Triangles);
            if (light) f.Normals = Light(f, o.Smoothing);
            return f;
        }

        /// <summary>The points a city has stored for an object, or null when it has the shape of its asset.</summary>
        public static Vector3[] Points(StoredObject o)
        {
            if (o.Form == StoredObject.AssetForm || o.Points == null || o.Points.Length == 0) return null;
            float scale = o.Scale == 0f ? 1f : o.Scale;
            Vector3[] points = new Vector3[o.Points.Length / 3];
            for (int i = 0, k = 0; i < points.Length; i++, k += 3) points[i] = new Vector3(o.Points[k] * scale, o.Points[k + 1] * scale, o.Points[k + 2] * scale);
            return points;
        }

        /// <summary>
        /// How many times as long an object has become along each of its own directions, and how far it has been moved in there. When single corners
        /// have been pulled too, it is as near as that can be said for all of them. Less than 0 is mirrored.
        /// </summary>
        public static void Stretched(StoredObject o, Form shape, out Vector3 times, out Vector3 plus)
        {
            times = Vector3.one;
            plus = Vector3.zero;
            Vector3[] now = shape == null ? null : Points(o), was = now == null ? null : shape.Points;
            if (now == null || now.Length != was.Length) return;
            for (int i = 0; i < 3; i++)
            {
                double a = 0, b = 0, both = 0, own = 0;
                for (int k = 0; k < now.Length; k++) { a += was[k][i]; b += now[k][i]; }
                a /= now.Length;
                b /= now.Length;
                for (int k = 0; k < now.Length; k++) { both += (was[k][i] - a) * (now[k][i] - b); own += (was[k][i] - a) * (was[k][i] - a); }
                // What has no size in a direction, or lies flat in it now, says nothing about it.
                double t = own < 1e-9 || Math.Abs(both) < 1e-9 ? 1 : both / own;
                // Numbers that only differ by the way they were stored are the same.
                times[i] = (float)Math.Round(t, 4);
                plus[i] = (float)Math.Round(b - a * t, 4);
            }
        }

        private static int[] Flip(int[] triangles)
        {
            int[] t = (int[])triangles.Clone();
            for (int i = 0; i < t.Length; i += 3)
            {
                t[i] = triangles[i + 1];
                t[i + 1] = triangles[i];
            }
            return t;
        }

        // Light

        private static Vector3[] Light(Form f, int smoothing)
        {
            switch (smoothing)
            {
                case Smooth60: return Soft(f.Points, f.Triangles, 60f);
                case Smooth30: return Soft(f.Points, f.Triangles, 30f);
                case Sharp: return Soft(f.Points, f.Triangles, 0f);
                case Usual: return Even(f.Points, f.Triangles);
                default: return f.Normals;
            }
        }

        /// <summary>Each point gets the average of the triangles that use it, and a large triangle counts for more. This is what Unity does.</summary>
        public static Vector3[] Even(Vector3[] points, int[] triangles)
        {
            Vector3[] normals = new Vector3[points.Length];
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = points[triangles[i]], n = Vector3.Cross(points[triangles[i + 1]] - a, points[triangles[i + 2]] - a);
                for (int k = 0; k < 3; k++) normals[triangles[i + k]] += n;
            }
            for (int i = 0; i < normals.Length; i++) normals[i] = Unit(normals[i]);
            return normals;
        }

        /// <summary>
        /// An edge is soft when the triangles on both sides of it meet in no more than the given angle, also when each has points of its own there.
        /// </summary>
        public static Vector3[] Soft(Vector3[] points, int[] triangles, float degrees)
        {
            float enough = Mathf.Cos(degrees * Mathf.Deg2Rad);
            Vector3[] flat = new Vector3[triangles.Length / 3];
            // All corners in the same place are a chain, from the first one to the next.
            Dictionary<Place, int> first = new Dictionary<Place, int>(points.Length);
            int[] next = new int[triangles.Length];
            for (int i = triangles.Length - 1; i >= 0; i--)
            {
                if (i % 3 == 0)
                {
                    Vector3 a = points[triangles[i]];
                    flat[i / 3] = Unit(Vector3.Cross(points[triangles[i + 1]] - a, points[triangles[i + 2]] - a));
                }
                Place place = new Place(points[triangles[i]]);
                int other;
                next[i] = first.TryGetValue(place, out other) ? other : -1;
                first[place] = i;
            }
            Vector3[] normals = new Vector3[points.Length];
            for (int i = 0; i < triangles.Length; i++)
            {
                Vector3 sum = Vector3.zero, own = flat[i / 3];
                for (int k = first[new Place(points[triangles[i]])]; k >= 0; k = next[k])
                    if (triangles[k] == triangles[i] || Vector3.Dot(own, flat[k / 3]) >= enough) sum += flat[k / 3];
                normals[triangles[i]] = Unit(sum);
            }
            return normals;
        }

        /// <summary>Whether the triangles of a shape face other ways when its points are in other places. Then the light it was made with does not fit any more.</summary>
        public static bool Differs(Form made, Vector3[] points, bool flipped)
        {
            if (points.Length != made.Points.Length) return true;
            int[] t = made.Triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = made.Points[t[i]], was = Unit(Vector3.Cross(made.Points[t[i + 1]] - a, made.Points[t[i + 2]] - a));
                a = points[t[i]];
                Vector3 now = Unit(Vector3.Cross(points[t[i + 1]] - a, points[t[i + 2]] - a));
                if (was != Vector3.zero && now != Vector3.zero && Vector3.Dot(was, flipped ? -now : now) < SameWay) return true;
            }
            return false;
        }

        /// <summary>One degree.</summary>
        private const float SameWay = 0.99985f;

        /// <summary>
        /// The rule for the light that comes closest to how somebody made an asset. When its shape is changed, its edges stay as soft or as sharp
        /// as they were.
        /// </summary>
        public static int Closest(Form made)
        {
            int[] rules = { Usual, Smooth60, Smooth30, Sharp };
            bool[] used = new bool[made.Points.Length];
            foreach (int p in made.Triangles) used[p] = true;
            int best = Usual;
            float least = float.MaxValue;
            foreach (int rule in rules)
            {
                Vector3[] light = Light(made, rule);
                double off = 0.0;
                int n = 0;
                for (int i = 0; i < used.Length; i++)
                {
                    if (!used[i]) continue;
                    off += 1f - Vector3.Dot(light[i], Unit(made.Normals[i]));
                    n++;
                }
                float now = n == 0 ? 0f : (float)(off / n);
                // The first one is the simplest, so another one has to be better.
                if (now >= least - 0.002f) continue;
                least = now;
                best = rule;
            }
            return best;
        }

        /// <summary>Unity's own one makes a very short vector zero, and the triangles of small objects are that short.</summary>
        private static Vector3 Unit(Vector3 v)
        {
            double length = Math.Sqrt((double)v.x * v.x + (double)v.y * v.y + (double)v.z * v.z);
            return length < 1e-20 ? Vector3.zero : new Vector3((float)(v.x / length), (float)(v.y / length), (float)(v.z / length));
        }

        /// <summary>Points count as one when they are less than a hundredth of a millimeter apart.</summary>
        internal struct Place : IEquatable<Place>
        {
            private readonly long _x, _y, _z;
            private readonly int _of;

            public Place(Vector3 v) : this(v, 0) { }

            /// <param name="of">Points with different numbers are never one.</param>
            public Place(Vector3 v, int of)
            {
                _of = of;
                _x = (long)Math.Round(v.x * 100000.0);
                _y = (long)Math.Round(v.y * 100000.0);
                _z = (long)Math.Round(v.z * 100000.0);
            }

            public bool Equals(Place other) { return _x == other._x && _y == other._y && _z == other._z && _of == other._of; }
            public override bool Equals(object other) { return other is Place && Equals((Place)other); }
            public override int GetHashCode() { return ((_x * 73856093) ^ (_y * 19349663) ^ (_z * 83492791) ^ _of).GetHashCode(); }
        }
    }
}
