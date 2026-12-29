using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// A flat part of a shape with a part of a picture on it. It tells where a place on the shape is on the picture and the other way around,
    /// also beyond its edges, as if both went on there.
    /// </summary>
    public struct Patch
    {
        /// <summary>A place on it.</summary>
        public Vector3 Place;
        /// <summary>
        /// Where that is on the picture: from 0 to 1 from the left and from the bottom. A picture that is repeated goes on after that, and each
        /// whole number is a new one.
        /// </summary>
        public Vector2 At;
        /// <summary>The way from the left edge of the picture to the right one, and from the bottom to the top.</summary>
        public Vector3 Across, Up;

        /// <summary>The way it faces.</summary>
        public Vector3 Facing;

        /// <summary>Less than this, in meters or as a part of a picture, and there is nothing to see.</summary>
        private const float Least = 1e-12f;

        /// <param name="a">The corners of a triangle, and where they lie on the picture.</param>
        /// <returns>False when the triangle shows no more than a line or a point of the picture.</returns>
        public static bool Of(Vector3 a, Vector3 b, Vector3 c, Vector2 pa, Vector2 pb, Vector2 pc, out Patch patch)
        {
            patch = new Patch { Place = a, At = pa };
            Vector3 ab = b - a, ac = c - a;
            Vector2 u = pb - pa, v = pc - pa;
            float whole = u.x * v.y - v.x * u.y;
            patch.Facing = Vector3.Cross(ab, ac);
            float size = patch.Facing.magnitude;
            if (Math.Abs(whole) < Least || size < Least) return false;
            patch.Facing /= size;
            patch.Across = (ab * v.y - ac * u.y) / whole;
            patch.Up = (ac * u.x - ab * v.x) / whole;
            return true;
        }

        /// <summary>The place on the shape that shows a place on the picture.</summary>
        public Vector3 To(Vector2 at) { return Place + Across * (at.x - At.x) + Up * (at.y - At.y); }

        /// <summary>The place on the picture that is shown at a place on the shape. What is beside it counts as if it lay on it.</summary>
        public Vector2 Of(Vector3 place)
        {
            Vector3 way = place - Place;
            float aa = Vector3.Dot(Across, Across), uu = Vector3.Dot(Up, Up), au = Vector3.Dot(Across, Up), a = Vector3.Dot(way, Across), u = Vector3.Dot(way, Up), whole = aa * uu - au * au;
            return whole == 0f ? At : At + new Vector2((a * uu - u * au) / whole, (u * aa - a * au) / whole);
        }

        /// <summary>Where a line meets it, on the picture.</summary>
        /// <returns>False when the line goes along it or away from it.</returns>
        public bool Meets(Vector3 from, Vector3 way, out Vector2 at)
        {
            float toward = Vector3.Dot(way, Facing), far = toward == 0f ? -1f : Vector3.Dot(Place - from, Facing) / toward;
            at = far > 0f ? Of(from + way * far) : At;
            // Seen nearly from the side, a small step of the mouse would be a very long one.
            return far > 0f && Math.Abs(toward) > 0.02f * way.magnitude;
        }

        /// <summary>The same part of an object that stands somewhere.</summary>
        public Patch Moved(Vector3 place, Quaternion turn) { return new Patch { Place = place + turn * Place, At = At, Across = turn * Across, Up = turn * Up, Facing = turn * Facing }; }

        /// <summary>The part of a shape that is seen where a line meets it. Its place is right there.</summary>
        /// <param name="far">How far along the line that is, in lengths of its direction.</param>
        /// <returns>False when the line meets nothing that shows a picture. A triangle that turns its back is not seen.</returns>
        public static bool Under(Form f, Vector3 from, Vector3 way, out Patch patch, out float far)
        {
            patch = new Patch();
            int found = Hit(f, from, way, out far);
            if (found < 0 || !Of(f, found, out patch)) return false;
            Vector3 place = from + way * far;
            patch.At = patch.Of(place);
            patch.Place = place;
            return true;
        }

        /// <returns>Where the triangle begins that the line meets first, or -1.</returns>
        private static int Hit(Form f, Vector3 from, Vector3 way, out float far)
        {
            far = float.MaxValue;
            int found = -1;
            for (int i = 0; i < f.Triangles.Length; i += 3)
            {
                Vector3 a = f.Points[f.Triangles[i]], ab = f.Points[f.Triangles[i + 1]] - a, ac = f.Points[f.Triangles[i + 2]] - a, p = Vector3.Cross(way, ac);
                // Above 0 the triangle faces the line.
                float area = Vector3.Dot(ab, p);
                if (area < 1e-9f) continue;
                Vector3 t = from - a, q = Vector3.Cross(t, ab);
                float u = Vector3.Dot(t, p) / area, v = Vector3.Dot(way, q) / area, at = Vector3.Dot(ac, q) / area;
                if (u < 0f || v < 0f || u + v > 1f || at <= 0f || at >= far) continue;
                far = at;
                found = i;
            }
            return found;
        }

        private static bool Of(Form f, int triangle, out Patch patch)
        {
            int a = f.Triangles[triangle], b = f.Triangles[triangle + 1], c = f.Triangles[triangle + 2];
            return Of(f.Points[a], f.Points[b], f.Points[c], f.Picture[a], f.Picture[b], f.Picture[c], out patch);
        }

        /// <summary>Two flat parts that meet at less than this are one side. It is the cosine of 30 degrees.</summary>
        private const float OneSide = 0.866f;
        /// <summary>In meters.</summary>
        private const float Before = 0.001f;

        /// <summary>Whether what is written here can only be read in a mirror.</summary>
        public bool IsMirrored { get { return Vector3.Dot(Vector3.Cross(Across, Up), Facing) > 0f; } }

        /// <summary>
        /// A part of a shape that can be written on: it faces the player, and its picture is not the other way around there. A shape can show the
        /// same part of its picture on two halves, and on one of them everything is mirrored.
        /// </summary>
        /// <returns>The one closest to a line, with its place in the middle. Small ones do not count when there are large ones.</returns>
        public static bool Readable(Form f, Vector3 from, Vector3 way, out Patch patch)
        {
            patch = new Patch();
            way = way.normalized;
            float largest = 0f, best = float.MaxValue;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < f.Triangles.Length; i += 3)
                {
                    Patch p;
                    if (!Of(f, i, out p) || p.IsMirrored || Vector3.Dot(p.Facing, p.Place - from) >= 0f) continue;
                    Vector3 a = f.Points[f.Triangles[i]], b = f.Points[f.Triangles[i + 1]], c = f.Points[f.Triangles[i + 2]], middle = (a + b + c) / 3f, beside = middle - from;
                    float size = Vector3.Cross(b - a, c - a).magnitude;
                    if (pass == 0) { largest = Math.Max(largest, size); continue; }
                    float far = (beside - way * Vector3.Dot(beside, way)).sqrMagnitude;
                    if (size < largest * Small || far >= best) continue;
                    best = far;
                    patch = p;
                    patch.At = p.Of(middle);
                    patch.Place = middle;
                }
            return best < float.MaxValue;
        }

        private const float Small = 0.05f;

        /// <summary>
        /// How much of the picture one side of the shape shows around this place, so that something new has room there. Another side begins at an
        /// edge, and where the picture lies the other way around.
        /// </summary>
        /// <returns>From the left and from the bottom like <see cref="At"/>. It is larger than the picture when that is repeated.</returns>
        public Rect Room(Form f)
        {
            float far;
            int first = Hit(f, Place + Facing * Before, -Facing, out far);
            if (first < 0) return new Rect(Mathf.Floor(At.x), Mathf.Floor(At.y), 1f, 1f);
            int[] t = f.Triangles;
            // Two triangles that lie side by side can have points of their own.
            Dictionary<Vector3, List<int>> at = new Dictionary<Vector3, List<int>>();
            for (int i = 0; i < t.Length; i += 3)
            {
                Patch p;
                if (i != first && (!Of(f, i, out p) || Vector3.Dot(p.Facing, Facing) < OneSide || p.IsMirrored != IsMirrored)) continue;
                for (int k = 0; k < 3; k++)
                {
                    List<int> here;
                    if (!at.TryGetValue(f.Points[t[i + k]], out here)) at[f.Points[t[i + k]]] = here = new List<int>();
                    here.Add(i);
                }
            }
            Vector2 min = At, max = At;
            Dictionary<int, bool> seen = new Dictionary<int, bool> { { first, true } };
            Queue<int> next = new Queue<int>();
            next.Enqueue(first);
            while (next.Count > 0)
            {
                int i = next.Dequeue();
                for (int k = 0; k < 3; k++)
                {
                    min = Vector2.Min(min, f.Picture[t[i + k]]);
                    max = Vector2.Max(max, f.Picture[t[i + k]]);
                    foreach (int other in at[f.Points[t[i + k]]])
                    {
                        if (seen.ContainsKey(other) || !AreJoined(f, i, other)) continue;
                        seen[other] = true;
                        next.Enqueue(other);
                    }
                }
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>Whether two triangles have an edge together, and the picture goes on from one to the other.</summary>
        private static bool AreJoined(Form f, int one, int other)
        {
            int same = 0;
            for (int i = 0; i < 3; i++)
                for (int k = 0; k < 3; k++)
                {
                    int a = f.Triangles[one + i], b = f.Triangles[other + k];
                    if (f.Points[a] != f.Points[b] || (f.Picture[a] - f.Picture[b]).sqrMagnitude > 1e-8f) continue;
                    same++;
                    break;
                }
            return same >= 2;
        }

        /// <summary>A picture that is repeated more often than this on one triangle is only looked for in the first of them.</summary>
        private const int MostTimes = 24;

        /// <summary>Finds where a shape shows a place on the picture, as close as can be to a line, on a side that faces it.</summary>
        /// <param name="at">From 0 to 1 from the left and from the bottom.</param>
        /// <returns>False when no part of the shape that can be seen from there shows it.</returns>
        public static bool Showing(Form f, Vector2 at, Vector3 from, Vector3 way, out Patch patch)
        {
            patch = new Patch();
            float best = float.MaxValue;
            bool mirrored = true;
            way = way.normalized;
            for (int i = 0; i < f.Triangles.Length; i += 3)
            {
                Patch p;
                if (!Of(f, i, out p) || Vector3.Dot(p.Facing, p.Place - from) >= 0f) continue;
                // Where a text can be read comes first, also when it is farther away.
                bool other = p.IsMirrored;
                if (other && !mirrored) continue;
                Vector2 a = f.Picture[f.Triangles[i]], b = f.Picture[f.Triangles[i + 1]], c = f.Picture[f.Triangles[i + 2]];
                int left = (int)Math.Ceiling(Math.Min(a.x, Math.Min(b.x, c.x)) - at.x), right = (int)Math.Floor(Math.Max(a.x, Math.Max(b.x, c.x)) - at.x);
                int low = (int)Math.Ceiling(Math.Min(a.y, Math.Min(b.y, c.y)) - at.y), high = (int)Math.Floor(Math.Max(a.y, Math.Max(b.y, c.y)) - at.y);
                for (int x = left; x <= right && x < left + MostTimes; x++)
                    for (int y = low; y <= high && y < low + MostTimes; y++)
                    {
                        Vector2 here = new Vector2(at.x + x, at.y + y);
                        if (!Inside(here, a, b, c)) continue;
                        Vector3 place = p.To(here), beside = place - from;
                        float far = (beside - way * Vector3.Dot(beside, way)).sqrMagnitude;
                        if (far >= best && other == mirrored) continue;
                        best = far;
                        mirrored = other;
                        patch = p;
                        patch.Place = place;
                        patch.At = here;
                    }
            }
            return best < float.MaxValue;
        }

        private static bool Inside(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float x = Turn(a, b, p), y = Turn(b, c, p), z = Turn(c, a, p);
            const float edge = 1e-5f;
            return x >= -edge && y >= -edge && z >= -edge || x <= edge && y <= edge && z <= edge;
        }

        private static float Turn(Vector2 a, Vector2 b, Vector2 p) { return (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x); }

        /// <summary>
        /// How many meters the whole picture covers from side to side and from top to bottom, where most of a shape is. The narrow edges of a wall
        /// show it pressed together, and they do not count.
        /// </summary>
        /// <returns>Nothing when the shape shows no picture.</returns>
        public static Vector2 Meters(Form f)
        {
            List<float> across = new List<float>(), up = new List<float>(), areas = new List<float>();
            for (int i = 0; i < f.Triangles.Length; i += 3)
            {
                Patch p;
                if (!Of(f, i, out p)) continue;
                Vector3 a = f.Points[f.Triangles[i]];
                across.Add(p.Across.magnitude);
                up.Add(p.Up.magnitude);
                areas.Add(Vector3.Cross(f.Points[f.Triangles[i + 1]] - a, f.Points[f.Triangles[i + 2]] - a).magnitude);
            }
            return areas.Count == 0 ? Vector2.zero : new Vector2(Middle(across, areas), Middle(up, areas));
        }

        /// <summary>The length in the middle of all, when each of them counts as much as its triangle is large.</summary>
        private static float Middle(List<float> lengths, List<float> areas)
        {
            float[] sorted = lengths.ToArray(), weights = areas.ToArray();
            Array.Sort(sorted, weights);
            float half = 0f, sum = 0f;
            foreach (float w in weights) half += w / 2f;
            for (int i = 0; i < sorted.Length; i++) if ((sum += weights[i]) >= half) return sorted[i];
            return sorted[sorted.Length - 1];
        }
    }
}
