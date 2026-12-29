using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// Where the corners of a shape go when some of them are changed. Each of these gets the places of all corners and which of them are chosen,
    /// and gives new places. Those that are not chosen stay where they are.
    /// </summary>
    public static class Tidy
    {
        /// <summary>With more corners than this, the two that are farthest apart are only found nearly.</summary>
        private const int Exact = 600;

        public static int Count(bool[] which)
        {
            int n = 0;
            foreach (bool one in which) if (one) n++;
            return n;
        }

        /// <summary>The average of all that are chosen. It stays where it is when they are turned or stretched around it.</summary>
        public static Vector3 Middle(Vector3[] all, bool[] which)
        {
            double x = 0.0, y = 0.0, z = 0.0;
            int n = 0;
            for (int i = 0; i < all.Length; i++)
            {
                if (!which[i]) continue;
                x += all[i].x;
                y += all[i].y;
                z += all[i].z;
                n++;
            }
            return n == 0 ? Vector3.zero : new Vector3((float)(x / n), (float)(y / n), (float)(z / n));
        }

        public static Bounds Box(Vector3[] all, bool[] which)
        {
            Vector3 low = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue), high = -low;
            for (int i = 0; i < all.Length; i++)
            {
                if (!which[i]) continue;
                low = Vector3.Min(low, all[i]);
                high = Vector3.Max(high, all[i]);
            }
            Bounds b = new Bounds();
            if (low.x <= high.x) b.SetMinMax(low, high);
            return b;
        }

        private static Vector3[] Each(Vector3[] all, bool[] which, Converter<Vector3, Vector3> to)
        {
            Vector3[] now = (Vector3[])all.Clone();
            for (int i = 0; i < now.Length; i++) if (which[i]) now[i] = to(now[i]);
            return now;
        }

        public static Vector3[] Moved(Vector3[] all, bool[] which, Vector3 by) { return Each(all, which, delegate(Vector3 p) { return p + by; }); }

        public static Vector3[] Turned(Vector3[] all, bool[] which, Vector3 around, Quaternion turn) { return Each(all, which, delegate(Vector3 p) { return around + turn * (p - around); }); }

        public static Vector3[] Stretched(Vector3[] all, bool[] which, Vector3 still, Vector3 factor) { return Each(all, which, delegate(Vector3 p) { return still + Vector3.Scale(p - still, factor); }); }

        /// <summary>All in one place, in the middle of them.</summary>
        public static Vector3[] Merged(Vector3[] all, bool[] which)
        {
            Vector3 middle = Box(all, which).center;
            return Each(all, which, delegate(Vector3 p) { return middle; });
        }

        /// <summary>All on the line between the two that are farthest from each other. Those two stay.</summary>
        public static Vector3[] LinedUp(Vector3[] all, bool[] which)
        {
            Vector3 a, b;
            Farthest(all, which, out a, out b);
            Vector3 way = b - a;
            float far = way.sqrMagnitude;
            return Each(all, which, delegate(Vector3 p) { return p == a || p == b || far < 1e-12f ? p : a + way * (Vector3.Dot(p - a, way) / far); });
        }

        private static void Farthest(Vector3[] all, bool[] which, out Vector3 a, out Vector3 b)
        {
            List<Vector3> of = new List<Vector3>();
            for (int i = 0; i < all.Length; i++) if (which[i]) of.Add(all[i]);
            a = b = of.Count == 0 ? Vector3.zero : of[0];
            float best = 0f;
            if (of.Count <= Exact)
            {
                for (int i = 0; i < of.Count; i++)
                    for (int k = i + 1; k < of.Count; k++)
                    {
                        float far = (of[i] - of[k]).sqrMagnitude;
                        if (far <= best) continue;
                        best = far;
                        a = of[i];
                        b = of[k];
                    }
                return;
            }
            // From one to the one farthest from it, and on from there.
            for (int again = 0; again < 8; again++)
            {
                Vector3 next = b;
                float more = best;
                foreach (Vector3 p in of) if ((p - b).sqrMagnitude > more) { more = (p - b).sqrMagnitude; next = p; }
                if (more <= best) return;
                best = more;
                a = b;
                b = next;
            }
        }

        /// <summary>All in one plane. It is the one where they have to go the shortest way: level, or upright in one of the two directions of the thing.</summary>
        public static Vector3[] Flattened(Vector3[] all, bool[] which)
        {
            Bounds b = Box(all, which);
            int axis = b.size.y <= b.size.x && b.size.y <= b.size.z ? 1 : b.size.x <= b.size.z ? 0 : 2;
            return Each(all, which, delegate(Vector3 p) { p[axis] = b.center[axis]; return p; });
        }

        // The ground

        /// <summary>Down or up together, until the first one is on the ground and none is below it.</summary>
        /// <param name="above">How high above the ground a place is.</param>
        /// <param name="up">The way up in the city, in the thing's own directions.</param>
        public static Vector3[] OnGround(Vector3[] all, bool[] which, Converter<Vector3, float> above, Vector3 up)
        {
            float least = float.MaxValue;
            for (int i = 0; i < all.Length; i++) if (which[i]) least = Math.Min(least, above(all[i]));
            return least == float.MaxValue ? all : Moved(all, which, up * -least);
        }

        /// <summary>Each one straight down or up to the ground.</summary>
        public static Vector3[] EachOnGround(Vector3[] all, bool[] which, Converter<Vector3, float> above, Vector3 up) { return Each(all, which, delegate(Vector3 p) { return p - up * above(p); }); }

        /// <summary>As if the ground was a cloth that is pulled up below them. The lowest ones come to lie on it, and the others stay as high above those as they were.</summary>
        public static Vector3[] Following(Vector3[] all, bool[] which, Converter<Vector3, float> above, Vector3 up)
        {
            float low = float.MaxValue;
            for (int i = 0; i < all.Length; i++) if (which[i]) low = Math.Min(low, Vector3.Dot(all[i], up));
            return Each(all, which, delegate(Vector3 p) { return p + up * (Vector3.Dot(p, up) - low - above(p)); });
        }

        // Taking apart

        /// <summary>
        /// Gives the points at the chosen corners numbers, so that sides have corners of their own there and can be pulled away from each other.
        /// That is only possible where the asset was made with points for each side.
        /// </summary>
        /// <param name="sides">Only these come away from the rest, and they stay together. When it is null, every side comes away from every other.</param>
        /// <param name="loose">The numbers from before, or null.</param>
        /// <param name="more">How many more corners there are now.</param>
        public static int[] Split(Solid s, bool[] which, ICollection<int> sides, int[] loose, out int more)
        {
            int[] number = loose == null ? new int[s.Points.Length] : (int[])loose.Clone();
            int next = 1;
            foreach (int n in number) next = Math.Max(next, n + 1);
            // Points that the same side uses in one corner stay together.
            int[] to = new int[s.Points.Length];
            for (int i = 0; i < to.Length; i++) to[i] = i;
            Dictionary<long, int> first = new Dictionary<long, int>();
            for (int h = 0; h < s.Triangles.Length; h++)
            {
                int p = s.Triangles[h], corner = s.CornerOf[p], side = s.SideOf[h / 3], other;
                if (side == Solid.None || !which[corner]) continue;
                long key = ((long)corner << 32) | (uint)(sides == null ? side : sides.Contains(side) ? 1 : 0);
                if (!first.TryGetValue(key, out other)) { first[key] = p; continue; }
                to[Last(to, p)] = Last(to, other);
            }
            Dictionary<int, int> had = new Dictionary<int, int>();
            Dictionary<int, bool> corners = new Dictionary<int, bool>();
            foreach (KeyValuePair<long, int> f in first)
            {
                corners[(int)(f.Key >> 32)] = true;
                int root = Last(to, f.Value);
                if (!had.ContainsKey(root)) had[root] = next++;
            }
            for (int i = 0; i < number.Length; i++)
            {
                int now;
                if (s.CornerOf[i] != Solid.None && which[s.CornerOf[i]] && had.TryGetValue(Last(to, i), out now)) number[i] = now;
            }
            more = had.Count - corners.Count;
            return number;
        }

        private static int Last(int[] to, int i)
        {
            while (to[i] != i) i = to[i];
            return i;
        }

        /// <summary>
        /// Pulls sides together until nothing is left of them, so that there is a hole. A city stores as many points as the asset has, so nothing
        /// can really be taken away.
        /// </summary>
        /// <returns>The new places of all points, or null when these sides share their points with others.</returns>
        public static Vector3[] Without(Solid s, ICollection<int> sides)
        {
            bool[] own = new bool[s.Points.Length];
            for (int h = 0; h < s.Triangles.Length; h++) if (sides.Contains(s.SideOf[h / 3])) own[s.Triangles[h]] = true;
            for (int h = 0; h < s.Triangles.Length; h++) if (s.SideOf[h / 3] != Solid.None && !sides.Contains(s.SideOf[h / 3])) own[s.Triangles[h]] = false;
            Vector3[] now = (Vector3[])s.Points.Clone();
            foreach (int side in sides)
            {
                Vector3 to = s.Corners[s.Sides[side].Corners[0]];
                foreach (int t in s.Sides[side].Triangles)
                {
                    int free = 0;
                    for (int k = 0; k < 3; k++)
                    {
                        int p = s.Triangles[t * 3 + k];
                        if (!own[p]) continue;
                        now[p] = to;
                        free++;
                    }
                    // With two points in one place there is nothing between them.
                    if (free < 2) return null;
                }
            }
            return now;
        }
    }
}
