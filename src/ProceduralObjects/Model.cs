using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// A thing the way other 3D programs get it. Points that lie in the same place are one corner there, because nobody wants to pull at the
    /// same corner three times. When the file comes back, every point finds its place in it again.
    /// </summary>
    public sealed class Model
    {
        /// <summary>
        /// Points this close to each other are one corner, in meters. Blender joins what is a little closer when it cleans up a shape, so there
        /// is nothing left for it to join.
        /// </summary>
        private const float Join = 0.00015f;
        /// <summary>The points are looked for in cells with this side, in meters.</summary>
        private const float Cell = 0.001f;
        /// <summary>A corner that has come back this close to where it was has not been moved, in meters. Far away the numbers are less exact.</summary>
        private const float SamePlace = 0.0001f, SamePart = 0.000001f;

        public readonly string Name;
        /// <summary>The name of its picture in the file, or null.</summary>
        public readonly string Paint;
        /// <summary>The shape as the player sees it, with its places counted along the directions of the file.</summary>
        public readonly Form Form;
        /// <summary>The first point of each corner.</summary>
        internal readonly List<int> Corners = new List<int>();
        /// <summary>The corner of each point, or -1 when nothing that can be seen needs it.</summary>
        internal readonly int[] CornerOf;
        /// <summary>Where in the shape those triangles begin that are in the file. One that has two corners in the same place is not.</summary>
        internal readonly List<int> Triangles = new List<int>();

        /// <param name="counts">Whether a triangle can be seen, by where it begins. Null when all can.</param>
        public Model(string name, string paint, Form form, Predicate<int> counts)
        {
            Name = name;
            Paint = paint;
            Form = form;
            int places;
            int[] at = Joined(form.Points, out places), corners = new int[places];
            for (int i = 0; i < corners.Length; i++) corners[i] = -1;
            for (int t = 0; t < form.Triangles.Length; t += 3)
            {
                int a = at[form.Triangles[t]], b = at[form.Triangles[t + 1]], c = at[form.Triangles[t + 2]];
                if (a == b || b == c || c == a || counts != null && !counts(t)) continue;
                Triangles.Add(t);
                // Some programs number the corners the way they come up in the triangles. This is that way already.
                for (int k = 0; k < 3; k++)
                {
                    int point = Point(t, k);
                    if (corners[at[point]] >= 0) continue;
                    corners[at[point]] = Corners.Count;
                    Corners.Add(point);
                }
            }
            CornerOf = Array.ConvertAll<int, int>(at, delegate(int place) { return corners[place]; });
        }

        /// <summary>The points of a triangle in the order of the file. It is mirrored, so they go the other way around.</summary>
        internal int Point(int triangle, int k) { return Form.Triangles[triangle + (3 - k) % 3]; }

        /// <summary>Gives all points that lie together the same number.</summary>
        private static int[] Joined(Vector3[] points, out int count)
        {
            Dictionary<Shaping.Place, int> cells = new Dictionary<Shaping.Place, int>();
            // For each number its first point, and the number before it in the same cell.
            List<int> first = new List<int>(), before = new List<int>();
            int[] at = new int[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 p = points[i];
                int found = -1, last;
                Shaping.Place own = CellOf(p, 0f, 0f, 0f);
                // The other one can lie right behind the border to the next cell.
                if (CellOf(p, -Join, -Join, -Join).Equals(CellOf(p, Join, Join, Join))) found = In(cells, own, before, first, points, p);
                else for (int k = 0; k < 8 && found < 0; k++) found = In(cells, CellOf(p, (k & 1) == 0 ? -Join : Join, (k & 2) == 0 ? -Join : Join, (k & 4) == 0 ? -Join : Join), before, first, points, p);
                if (found < 0)
                {
                    found = first.Count;
                    first.Add(i);
                    before.Add(cells.TryGetValue(own, out last) ? last : -1);
                    cells[own] = found;
                }
                at[i] = found;
            }
            count = first.Count;
            return at;
        }

        private static Shaping.Place CellOf(Vector3 p, float x, float y, float z) { const float to = 0.00001f / Cell; return new Shaping.Place(new Vector3((p.x + x) * to, (p.y + y) * to, (p.z + z) * to)); }

        private static int In(Dictionary<Shaping.Place, int> cells, Shaping.Place cell, List<int> before, List<int> first, Vector3[] points, Vector3 p)
        {
            int n;
            if (!cells.TryGetValue(cell, out n)) return -1;
            while (n >= 0 && (points[first[n]] - p).sqrMagnitude > Join * Join) n = before[n];
            return n;
        }

        /// <summary>Finds each of its points in a shape that another program has written. The corners there can be moved, joined or torn apart.</summary>
        /// <returns>Where the points are now, or null when it is another shape. A point whose corner has not been moved stays exactly where it was.</returns>
        public Vector3[] In(Wavefront.Body b)
        {
            int[] to = Find(b);
            if (to == null) return null;
            Vector3[] points = (Vector3[])Form.Points.Clone();
            for (int i = 0; i < points.Length; i++)
            {
                if (to[i] < 0) continue;
                Vector3 was = Form.Points[Corners[CornerOf[i]]], now = b.Corners[to[i]];
                if ((now - was).magnitude > Mathf.Max(SamePlace, SamePart * was.magnitude)) points[i] = now;
            }
            return points;
        }

        /// <summary>The corner in a file that each point has become.</summary>
        private int[] Find(Wavefront.Body b)
        {
            // Nearly always the corners are still in their order. The sides can be other ones, because the program has made squares of them or
            // because the player has taken some away and made them anew.
            float alike = b.Corners.Count == Corners.Count ? Alike(b) : 0f;
            if (alike == 1f) return CornerOf;
            bool torn, joined;
            int[] to = ByTriangles(b, out torn, out joined);
            if (to != null && !torn && !joined) return to;
            if (alike >= 0.5f) return CornerOf;
            // Other sides in the same number would join corners in one place and tear them apart in another.
            return torn && joined ? null : to;
        }

        /// <summary>How many of the edges in a file, as a part of 1, go between corners that have an edge between them here too.</summary>
        private float Alike(Wavefront.Body b)
        {
            Dictionary<long, bool> edges = new Dictionary<long, bool>();
            foreach (int t in Triangles) for (int k = 0; k < 3; k++) edges[Edge(CornerOf[Point(t, k)], CornerOf[Point(t, (k + 1) % 3)])] = true;
            int all = 0, own = 0;
            foreach (int[] face in b.Faces)
                for (int k = 0; k < face.Length; k++)
                {
                    all++;
                    if (edges.ContainsKey(Edge(face[k], face[(k + 1) % face.Length]))) own++;
                }
            return all == 0 ? 0f : (float)own / all;
        }

        private static long Edge(int a, int b) { return a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a; }

        /// <summary>The corner in a file that each point has become, by the triangles it belongs to. Null when their number is another one.</summary>
        /// <param name="torn">Points that were one corner are several now.</param>
        /// <param name="joined">Several corners are one now.</param>
        private int[] ByTriangles(Wavefront.Body b, out bool torn, out bool joined)
        {
            torn = joined = false;
            List<int> triangles = Triangles;
            Dictionary<int, int> twins = null;
            if (b.Faces.Count != triangles.Count)
            {
                // Of two triangles with the same corners, such as the front and the back of a sheet, Blender only keeps the first.
                triangles = Single(out twins);
                if (b.Faces.Count != triangles.Count) return null;
            }
            int[] to = new int[CornerOf.Length], first = new int[Corners.Count], of = new int[b.Corners.Count];
            for (int i = 0; i < to.Length; i++) to[i] = -1;
            for (int i = 0; i < first.Length; i++) first[i] = -1;
            for (int i = 0; i < of.Length; i++) of[i] = -1;
            for (int i = 0; i < b.Faces.Count; i++)
            {
                if (b.Faces[i].Length != 3) return null;
                for (int k = 0; k < 3; k++)
                {
                    int point = Point(triangles[i], k), corner = CornerOf[point], now = b.Faces[i][k];
                    if (to[point] < 0) to[point] = now;
                    if (first[corner] < 0) first[corner] = now; else torn |= first[corner] != now;
                    if (of[now] < 0) of[now] = corner; else joined |= of[now] != corner;
                }
            }
            if (twins != null)
                foreach (KeyValuePair<int, int> two in twins)
                    for (int k = 0; k < 9; k++)
                    {
                        int point = Point(two.Key, k / 3), other = Point(two.Value, k % 3);
                        if (to[point] < 0 && CornerOf[point] == CornerOf[other]) to[point] = to[other];
                    }
            // A point that no triangle in the file has goes where the others went that lie in the same place.
            for (int i = 0; i < to.Length; i++) if (to[i] < 0 && CornerOf[i] >= 0) to[i] = first[CornerOf[i]];
            return to;
        }

        /// <summary>The triangles without those whose three corners another one has already.</summary>
        /// <param name="twins">The ones that are left out, each with the one that has its corners.</param>
        private List<int> Single(out Dictionary<int, int> twins)
        {
            List<int> single = new List<int>();
            twins = new Dictionary<int, int>();
            Dictionary<long, List<int>> known = new Dictionary<long, List<int>>();
            foreach (int t in Triangles)
            {
                int[] c = { CornerOf[Point(t, 0)], CornerOf[Point(t, 1)], CornerOf[Point(t, 2)] };
                Array.Sort(c);
                List<int> same;
                long key = Edge(c[0], c[1]);
                if (!known.TryGetValue(key, out same)) known[key] = same = new List<int>();
                int twin = same.FindIndex(delegate(int other) { return Has(other, c[2]); });
                if (twin >= 0) { twins[t] = same[twin]; continue; }
                same.Add(t);
                single.Add(t);
            }
            return single;
        }

        private bool Has(int triangle, int corner)
        {
            for (int k = 0; k < 3; k++) if (CornerOf[Point(triangle, k)] == corner) return true;
            return false;
        }
    }
}
