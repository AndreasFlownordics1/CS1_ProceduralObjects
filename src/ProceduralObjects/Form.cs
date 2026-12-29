using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// A shape as plain numbers: its corner points with what belongs to each of them, and the triangles between them. Several objects can have
    /// the same arrays, so an array is replaced and never changed.
    /// </summary>
    public sealed class Form
    {
        public Vector3[] Points, Normals;
        public Vector4[] Tangents;
        /// <summary>Where each point lies on the picture.</summary>
        public Vector2[] Picture;
        /// <summary>Null when the shape has none.</summary>
        public Color32[] Colors;
        public int[] Triangles;

        public Form Copy() { return (Form)MemberwiseClone(); }

        /// <summary>
        /// Which points belong to a side that can be seen. Some assets have a few points far away from everything else, with a triangle between
        /// them that is thinner than a hair, so that the game draws the asset from farther away. Null when there are no such points.
        /// </summary>
        public bool[] Real()
        {
            // How wide the widest triangle at each point is, straight across from its longest side.
            float[] wide = new float[Points.Length];
            float widest = 0f;
            for (int i = 0; i < Triangles.Length; i += 3)
            {
                Vector3 a = Points[Triangles[i]], b = Points[Triangles[i + 1]], c = Points[Triangles[i + 2]];
                float longest = Mathf.Sqrt(Mathf.Max((b - a).sqrMagnitude, Mathf.Max((c - b).sqrMagnitude, (a - c).sqrMagnitude)));
                if (longest == 0f) continue;
                float across = Vector3.Cross(b - a, c - a).magnitude / longest;
                for (int k = 0; k < 3; k++) wide[Triangles[i + k]] = Mathf.Max(wide[Triangles[i + k]], across);
                widest = Mathf.Max(widest, across);
            }
            // Something tiny has thin triangles all over, and they can be seen.
            float least = Mathf.Min(0.0001f, widest * 0.001f);
            bool[] real = System.Array.ConvertAll<float, bool>(wide, delegate(float across) { return across > least; });
            return System.Array.IndexOf(real, false) < 0 || System.Array.IndexOf(real, true) < 0 ? null : real;
        }

        /// <summary>The same shape without the points that cannot be seen. The others keep their numbers.</summary>
        public Form Seen(bool[] real)
        {
            if (real == null || real.Length != Points.Length) return this;
            Form f = Copy();
            Vector3 one = Points[System.Array.IndexOf(real, true)];
            f.Points = (Vector3[])Points.Clone();
            for (int i = 0; i < real.Length; i++) if (!real[i]) f.Points[i] = one;
            System.Collections.Generic.List<int> triangles = new System.Collections.Generic.List<int>(Triangles.Length);
            for (int i = 0; i < Triangles.Length; i += 3)
                if (real[Triangles[i]] && real[Triangles[i + 1]] && real[Triangles[i + 2]]) triangles.AddRange(new int[] { Triangles[i], Triangles[i + 1], Triangles[i + 2] });
            f.Triangles = triangles.ToArray();
            return f;
        }
    }
}
