using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects.InGame
{
    /// <summary>
    /// Draws the objects the way the old mod did: each with a mesh and a material of its own, handed to Unity again in every frame. It is written
    /// from what findings.md says about the old mod, and shows whether ours looks the same and what it saves.
    /// </summary>
    internal sealed class OldWay
    {
        private struct Thing
        {
            public Mesh Mesh;
            public Material Material;
            public Vector3 Position;
            public Quaternion Rotation;
            public float Limit;
            public int When;
            public bool Shadow;
            /// <summary>What is said about a building alone. The old mod did not, and all of them had the same windows lit.</summary>
            public MaterialPropertyBlock Told;
        }

        private readonly ICatalog _assets;
        private readonly Pictures _pictures;
        private readonly List<Thing> _things = new List<Thing>();
        private readonly List<Mesh> _meshes = new List<Mesh>();
        private readonly List<string> _names = new List<string>();
        private readonly Dictionary<string, Mesh> _wide = new Dictionary<string, Mesh>();
        /// <summary>Whether they are drawn now, and whether those too far away are drawn as well.</summary>
        public bool On, All;

        public OldWay(ICatalog assets, Pictures pictures)
        {
            _assets = assets;
            _pictures = pictures;
        }

        public int Count { get { return _things.Count; } }

        public void Add(StoredObject o)
        {
            Asset asset = _assets.Find(o.Asset, o.Kind == StoredObject.Building);
            if (asset == null || o.Position == null || o.Rotation == null) return;
            Material m = new Material(asset.Material);
            string picture = _pictures.Name(o, asset);
            if (picture != null)
            {
                Texture own = _pictures.Get(picture, o, asset);
                _names.Add(picture);
                if (own != null) m.mainTexture = own;
            }
            if (o.Color != null) m.color = new Color(o.Color[0], o.Color[1], o.Color[2], o.Color[3]);
            else if (asset.Bent) m.color = Color.gray;
            if (asset.Decal) m.SetFloat("_FadeDistanceFactor", 2.6f / (o.RenderDistance * o.RenderDistance));
            MaterialPropertyBlock told = null;
            if (asset.Building && !asset.Spins) (told = new MaterialPropertyBlock()).SetVector("_ObjectIndex", Drawing.Windows(o.Id));
            _things.Add(new Thing
            {
                Told = told,
                Mesh = Shape(o, asset), Material = m, Position = Views.Position(o), Rotation = new Quaternion(o.Rotation[0], o.Rotation[1], o.Rotation[2], o.Rotation[3]),
                Limit = o.RenderDistance >= Drawing.Always ? float.MaxValue : o.RenderDistance * o.RenderDistance, When = o.Visibility, Shadow = !o.NoShadow
            });
        }

        private Mesh Shape(StoredObject o, Asset asset)
        {
            bool own = asset.Known != null || asset.Building || o.Flipped || o.Form != StoredObject.AssetForm;
            if (asset.Form == null || !own && !asset.Bent) return asset.Mesh;
            Mesh mesh;
            // The game does not know that the shader makes a surface longer, and would leave some out at the edge of the screen.
            if (!own && _wide.TryGetValue(asset.Name, out mesh)) return mesh;
            Form f = Shaping.Of(o, asset.Form, asset.Known, !asset.Bent) ?? Refit.To(asset.Form, Shaping.Points(o));
            mesh = asset.Mesh != null ? Object.Instantiate(asset.Mesh) : new Mesh();
            mesh.triangles = new int[0];
            mesh.vertices = f.Points;
            mesh.normals = f.Normals;
            if (asset.Known != null) { mesh.uv = f.Picture; mesh.tangents = f.Tangents; }
            mesh.subMeshCount = 1;
            mesh.triangles = f.Triangles;
            mesh.RecalculateBounds();
            if (asset.Bent)
            {
                Bounds seen = new Bounds(Bend.Point(f.Points[0]), Vector3.zero);
                foreach (Vector3 p in f.Points) seen.Encapsulate(Bend.Point(p));
                mesh.bounds = seen;
            }
            _meshes.Add(mesh);
            if (!own) _wide[asset.Name] = mesh;
            return mesh;
        }

        /// <summary>Has to be called in each frame.</summary>
        public void Draw(Vector3 from, float far, bool night)
        {
            if (!On) return;
            far *= far;
            foreach (Thing t in _things)
                if (All || (t.When == 0 || t.When == 1 == night) && (t.Limit == float.MaxValue || (from - t.Position).sqrMagnitude <= t.Limit * far))
                    Graphics.DrawMesh(t.Mesh, t.Position, t.Rotation, t.Material, 0, null, 0, t.Told, t.Shadow, true);
        }

        public void Close()
        {
            On = false;
            foreach (Thing t in _things) Object.Destroy(t.Material);
            foreach (Mesh m in _meshes) Object.Destroy(m);
            foreach (string name in _names) _pictures.Leave(name);
            _things.Clear();
            _meshes.Clear();
            _names.Clear();
            _wide.Clear();
        }
    }
}
