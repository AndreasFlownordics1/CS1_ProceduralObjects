using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// The cube and the square that walls, signs and floors are made from. The cities know them by the names they had in the old mod and store
    /// their corner points in a certain order, so names, measures and order must stay as they are.
    /// </summary>
    public static class Shapes
    {
        public const string Cube = "1094334744.Cube_Data", Square = "1094334744.Square_Data";
        /// <summary>What a picture covers in meters when an object does not say it.</summary>
        public const int Usual = 8;

        /// <summary>Half the width of both.</summary>
        private const float Half = 4f;

        // The sides, each with its four points: where the picture begins, then the ends of its lower and its left edge, then the corner across.
        private static readonly int[] CubeSides = { 0, 3, 2, 1, 9, 8, 4, 5, 10, 14, 11, 6, 16, 15, 17, 7, 22, 23, 12, 13, 20, 19, 21, 18 };
        private static readonly int[] SquareSides = { 0, 3, 2, 1, 4, 7, 6, 5 };

        /// <summary>A point of the cube is one of its eight corners: 1 for the far side in x, 2 for the top and 4 for the far side in z.</summary>
        private static readonly int[] CubeCorners = { 0, 5, 1, 4, 3, 7, 6, 2, 5, 1, 5, 7, 7, 3, 4, 0, 4, 6, 3, 1, 0, 2, 6, 2 };
        private static readonly int[] SquareCorners = { 0, 5, 1, 4, 6, 3, 7, 2 };

        private static readonly int[] CubeTriangles = { 0, 2, 1, 1, 3, 0, 4, 5, 8, 8, 9, 4, 6, 14, 10, 10, 11, 6, 15, 16, 17, 17, 7, 15, 18, 19, 20, 20, 21, 18, 22, 12, 13, 13, 23, 22 };
        private static readonly int[] SquareTriangles = { 0, 2, 1, 1, 3, 0, 4, 6, 5, 5, 7, 4 };

        /// <summary>The name in <see cref="Cube"/> or <see cref="Square"/>, or null for everything else. An old mod in Addons\Mods gave them other names.</summary>
        public static string Known(string asset)
        {
            if (asset == Cube || asset == "NativeCube_Procedural.Cube_Data") return Cube;
            return asset == Square || asset == "NativeSquare_Procedural.Square_Data" ? Square : null;
        }

        /// <param name="shape"><see cref="Cube"/> or <see cref="Square"/>.</param>
        public static Form Make(string shape)
        {
            if (shape != Cube && shape != Square) throw new System.ArgumentException("There is no shape with the name " + shape + ".");
            bool cube = shape == Cube;
            int[] corners = cube ? CubeCorners : SquareCorners;
            float low = cube ? 0f : 0.74937f, high = cube ? 8f : 0.76937f;
            Form f = new Form { Points = new Vector3[corners.Length], Triangles = cube ? CubeTriangles : SquareTriangles };
            for (int i = 0; i < corners.Length; i++) f.Points[i] = new Vector3((corners[i] & 1) != 0 ? Half : -Half, (corners[i] & 2) != 0 ? high : low, (corners[i] & 4) != 0 ? Half : -Half);
            f.Normals = new Vector3[corners.Length];
            f.Tangents = new Vector4[corners.Length];
            int[] sides = cube ? CubeSides : SquareSides;
            for (int i = 0; i < sides.Length; i += 4)
            {
                Vector3 right = (f.Points[sides[i + 1]] - f.Points[sides[i]]).normalized, up = (f.Points[sides[i + 2]] - f.Points[sides[i]]).normalized, away = Outside(f, sides, i);
                float hand = Vector3.Dot(Vector3.Cross(away, right), up) < 0f ? -1f : 1f;
                for (int k = 0; k < 4; k++)
                {
                    f.Normals[sides[i + k]] = away;
                    f.Tangents[sides[i + k]] = new Vector4(right.x, right.y, right.z, hand);
                }
            }
            f.Picture = cube ? CubePicture() : SquarePicture();
            return f;
        }

        /// <summary>
        /// Where the points lie on a picture that covers a number of meters and repeats. Lengths are measured along the edges as they are now, so
        /// bricks keep their size when a wall is made longer.
        /// </summary>
        public static Vector2[] Repeat(string shape, Vector3[] points, int meters)
        {
            if (meters == 0) meters = Usual;
            int[] sides = shape == Cube ? CubeSides : SquareSides;
            Vector2[] picture = new Vector2[points.Length];
            for (int i = 0; i < sides.Length; i += 4)
            {
                Vector3 start = points[sides[i]], right = points[sides[i + 1]], up = points[sides[i + 2]], across = points[sides[i + 3]];
                picture[sides[i]] = Vector2.zero;
                picture[sides[i + 1]] = new Vector2(Vector3.Distance(start, right) / meters, 0f);
                picture[sides[i + 2]] = new Vector2(0f, Vector3.Distance(start, up) / meters);
                picture[sides[i + 3]] = new Vector2(Vector3.Distance(up, across) / meters, Vector3.Distance(right, across) / meters);
            }
            return picture;
        }

        /// <summary>
        /// Points for the square that make it a plate standing on its lower edge. When it keeps its picture as it is, both sides show all of it the
        /// right way up. The first side faces forward.
        /// </summary>
        public static Vector3[] Plate(float width, float height, float thick)
        {
            Vector2[] picture = SquarePicture();
            Vector3[] points = new Vector3[picture.Length];
            for (int side = 0; side < SquareSides.Length; side += 4)
            {
                Vector2 low = picture[SquareSides[side]];
                for (int k = 1; k < 4; k++) low = Vector2.Min(low, picture[SquareSides[side + k]]);
                float to = side == 0 ? 1f : -1f;
                for (int k = 0; k < 4; k++)
                {
                    int i = SquareSides[side + k];
                    points[i] = new Vector3(to * (0.5f - picture[i].x + low.x) * width, (picture[i].y - low.y) * height, to * thick / 2f);
                }
            }
            return points;
        }

        /// <summary>The square is two sheets with nothing between them, so a corner of one goes along with the corner of the other. In meters, and as a part of its longest side.</summary>
        private const float Thin = 0.05f, ThinPart = 0.02f;

        /// <summary>The points that have to stay together when a corner is pulled, or null when there are none.</summary>
        public static List<int[]> Tied(string known, Vector3[] points)
        {
            if (known != Square || points.Length != 8) return null;
            Vector3 low = points[0], high = low;
            foreach (Vector3 p in points) { low = Vector3.Min(low, p); high = Vector3.Max(high, p); }
            Vector3 size = high - low;
            float most = Mathf.Max(Thin, ThinPart * Mathf.Max(size.x, Mathf.Max(size.y, size.z)));
            List<int[]> tied = new List<int[]>();
            bool[] had = new bool[8];
            for (int i = 0; i < 4; i++)
            {
                int found = -1;
                float near = most;
                for (int k = 4; k < 8; k++)
                {
                    float far = Vector3.Distance(points[i], points[k]);
                    if (had[k] || far > near) continue;
                    near = far;
                    found = k;
                }
                if (found < 0) continue;
                had[found] = true;
                tied.Add(new int[] { i, found });
            }
            return tied;
        }

        /// <summary>The way a side faces, taken from the triangle that begins in it.</summary>
        private static Vector3 Outside(Form f, int[] sides, int side)
        {
            for (int t = 0; t < f.Triangles.Length; t += 3)
            {
                int inside = 0;
                for (int c = 0; c < 3; c++) for (int k = 0; k < 4; k++) if (f.Triangles[t + c] == sides[side + k]) inside++;
                if (inside < 3) continue;
                Vector3 a = f.Points[f.Triangles[t]];
                return Vector3.Cross(f.Points[f.Triangles[t + 1]] - a, f.Points[f.Triangles[t + 2]] - a).normalized;
            }
            return Vector3.up;
        }

        // How the picture lies on an object that keeps it as it is, once every 8 m. It is not the same as Repeat gives.

        private static Vector2[] CubePicture()
        {
            float[] x = { 1, 0, 1, 0, 2, 3, 0, 1, 3, 2, -1, -1, 0, 1, 0, 1, 0, 0, 2, 2, 1, 1, 0, 1 }, y = { 0, -1, -1, 0, 1, 1, 1, 1, 0, 0, 0, 1, 2, 2, 0, 0, 0, 1, 1, 0, 0, 1, 1, 1 };
            return Pairs(x, y);
        }

        private static Vector2[] SquarePicture() { return Pairs(new float[] { 1, 0, 1, 0, 0, 1, 0, 1 }, new float[] { 2, 1, 1, 2, 1, 2, 2, 1 }); }

        private static Vector2[] Pairs(float[] x, float[] y)
        {
            Vector2[] pairs = new Vector2[x.Length];
            for (int i = 0; i < x.Length; i++) pairs[i] = new Vector2(x[i], y[i]);
            return pairs;
        }
    }
}
