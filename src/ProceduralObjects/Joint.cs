using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>Puts many shapes into one mesh.</summary>
    public sealed class Joint
    {
        /// <summary>A triangle smaller than this cannot be seen. Some assets have one far away, only to be drawn when they are out of the picture.</summary>
        private const float Nothing = 1e-14f;

        public readonly List<Vector3> Points = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Vector4> _tangents = new List<Vector4>();
        private readonly List<Vector2> _picture = new List<Vector2>();
        private readonly List<Color32> _colors = new List<Color32>();
        private readonly List<int> _triangles = new List<int>();
        private int[] _number = new int[0];

        /// <param name="bent">It is a surface. Its points are put where the road shader would show them.</param>
        public void Add(Form f, Quaternion turn, Vector3 at, bool bent)
        {
            if (_number.Length < f.Points.Length) _number = new int[f.Points.Length * 2];
            for (int i = 0; i < f.Points.Length; i++) _number[i] = -1;
            // The three directions of the object, so a point costs nine multiplications.
            Vector3 x = turn * Vector3.right, y = turn * Vector3.up, z = turn * Vector3.forward;
            for (int t = 0; t < f.Triangles.Length; t += 3)
            {
                Vector3 a = f.Points[f.Triangles[t]];
                if (Vector3.Cross(f.Points[f.Triangles[t + 1]] - a, f.Points[f.Triangles[t + 2]] - a).sqrMagnitude < Nothing) continue;
                for (int k = 0; k < 3; k++)
                {
                    int i = f.Triangles[t + k], n = _number[i];
                    if (n < 0)
                    {
                        _number[i] = n = Points.Count;
                        Vector3 p = f.Points[i], normal = f.Normals[i];
                        Vector4 along = f.Tangents[i];
                        Vector2 picture = f.Picture[i];
                        if (bent)
                        {
                            picture.y = Bend.Picture(p.z, picture.y, f.Colors == null ? 1f : f.Colors[i].g / 255f);
                            p = Bend.Point(p);
                            normal = new Vector3(-normal.x, normal.y, -normal.z);
                            along = new Vector4(-along.x, along.y, -along.z, along.w);
                            // Green says how much of the curve the picture follows, and that is done already.
                            _colors.Add(new Color32(255, 0, 255, 255));
                        }
                        Points.Add(new Vector3(x.x * p.x + y.x * p.y + z.x * p.z + at.x, x.y * p.x + y.y * p.y + z.y * p.z + at.y, x.z * p.x + y.z * p.y + z.z * p.z + at.z));
                        _normals.Add(new Vector3(x.x * normal.x + y.x * normal.y + z.x * normal.z, x.y * normal.x + y.y * normal.y + z.y * normal.z, x.z * normal.x + y.z * normal.y + z.z * normal.z));
                        _tangents.Add(new Vector4(x.x * along.x + y.x * along.y + z.x * along.z, x.y * along.x + y.y * along.y + z.y * along.z, x.z * along.x + y.z * along.y + z.z * along.z, along.w));
                        _picture.Add(picture);
                    }
                    _triangles.Add(n);
                }
            }
        }

        /// <summary>The mesh, or null when nothing was put in. It can be filled again afterwards.</summary>
        public Mesh Take()
        {
            if (_triangles.Count == 0) return null;
            Mesh m = new Mesh { name = "Joined" };
            m.SetVertices(Points);
            m.SetNormals(_normals);
            m.SetTangents(_tangents);
            m.SetUVs(0, _picture);
            if (_colors.Count > 0) m.SetColors(_colors);
            m.SetTriangles(_triangles, 0);
            m.UploadMeshData(true);
            Points.Clear();
            _normals.Clear();
            _tangents.Clear();
            _picture.Clear();
            _colors.Clear();
            _triangles.Clear();
            return m;
        }
    }
}
