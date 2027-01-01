using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CS1ProceduralObjects;
using UnityEngine;

namespace Bench
{
    /// <summary>The assets of a city, read straight from the packages in the Workshop folder. packages.py has found out where they are.</summary>
    public class Packages : ICatalog
    {
        private readonly Dictionary<string, Asset> _all = new Dictionary<string, Asset>();
        private readonly Dictionary<string, Texture2D> _pictures = new Dictionary<string, Texture2D>();
        private readonly Stage _stage;
        public readonly List<string> Lost = new List<string>();
        public long PictureBytes;

        /// <summary>One asset as the game would have it.</summary>
        public struct Thing
        {
            public string Name;
            public bool Building, Decal;
            public Mesh Mesh;
            public Material Material;
        }

        public readonly List<Thing> Things = new List<Thing>();

        public Packages(Stage stage, string file)
        {
            _stage = stage;
            Material concrete = Concrete.Make(stage.Named);
            foreach (string known in new string[] { Shapes.Cube, Shapes.Square }) _all["P" + known] = new Asset(known, concrete);
            using (BinaryReader r = new BinaryReader(File.OpenRead(file))) while (r.ReadByte() == 1) One(r);
        }

        public Asset Find(string name, bool building)
        {
            Asset a;
            if (_all.TryGetValue((building ? "B" : "P") + name, out a)) return a;
            if (!Lost.Contains(name)) Lost.Add(name);
            return null;
        }

        private static string Text(BinaryReader r) { return Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())); }

        private void One(BinaryReader r)
        {
            string name = Text(r), package = Text(r), shader = Text(r), title = Text(r);
            bool building = r.ReadBoolean();
            Material m = new Material(_stage.Named(shader)) { name = title };
            for (int n = r.ReadInt32(); n > 0; n--)
            {
                string key = Text(r);
                byte kind = r.ReadByte();
                if (kind == 0) m.SetVector(key, new Vector4(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
                else if (kind == 1) m.SetFloat(key, r.ReadSingle());
                else if (kind == 2) m.SetTexture(key, Picture(r, package));
            }
            Mesh mesh = Shape(package, r.ReadInt64());
            Things.Add(new Thing { Name = name, Building = building, Decal = shader.Contains("Decal"), Mesh = mesh, Material = m });
            _all[(building ? "B" : "P") + name] = new Asset(name, building, shader.Contains("Decal"), mesh, m, _stage.Named, false);
        }

        private Texture2D Picture(BinaryReader r, string package)
        {
            string key = package + Text(r), format = Text(r);
            bool linear = r.ReadBoolean();
            int width = r.ReadInt32(), height = r.ReadInt32(), copies = r.ReadInt32();
            long at = r.ReadInt64();
            int size = r.ReadInt32();
            Texture2D t;
            if (_pictures.TryGetValue(key, out t)) return t;
            byte[] data = Bytes(package, at, size);
            if (format == "PNG")
            {
                t = new Texture2D(2, 2, TextureFormat.ARGB32, true, linear);
                t.LoadImage(data);
            }
            else
            {
                t = new Texture2D(width, height, format == "DXT1" ? TextureFormat.DXT1 : TextureFormat.DXT5, copies > 1, linear);
                t.LoadRawTextureData(data);
                t.Apply(false, true);
            }
            t.anisoLevel = 4;
            t.filterMode = FilterMode.Trilinear;
            PictureBytes += size;
            return _pictures[key] = t;
        }

        private static byte[] Bytes(string file, long at, int size)
        {
            using (FileStream s = File.OpenRead(file))
            {
                s.Position = at;
                byte[] data = new byte[size];
                for (int got = 0, n; got < size; got += n) if ((n = s.Read(data, got, size - got)) == 0) throw new EndOfStreamException(file);
                return data;
            }
        }

        private static Mesh Shape(string file, long at)
        {
            using (BinaryReader r = new BinaryReader(File.OpenRead(file), Encoding.UTF8))
            {
                r.BaseStream.Position = at;
                r.ReadByte();
                r.ReadString();
                Mesh m = new Mesh { name = r.ReadString() };
                Vector3[] points = new Vector3[r.ReadInt32()];
                for (int i = 0; i < points.Length; i++) points[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                Color[] colors = new Color[r.ReadInt32()];
                for (int i = 0; i < colors.Length; i++) colors[i] = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                Vector2[] picture = new Vector2[r.ReadInt32()];
                for (int i = 0; i < picture.Length; i++) picture[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                Vector3[] normals = new Vector3[r.ReadInt32()];
                for (int i = 0; i < normals.Length; i++) normals[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                Vector4[] tangents = new Vector4[r.ReadInt32()];
                for (int i = 0; i < tangents.Length; i++) tangents[i] = new Vector4(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                // What bones do to it is not needed. The count has to be read before the place in the file is asked for.
                foreach (long size in new long[] { 32, 64 })
                {
                    long skip = size * r.ReadInt32();
                    r.BaseStream.Position += skip;
                }
                m.vertices = points;
                m.colors = colors;
                m.uv = picture;
                m.normals = normals;
                m.tangents = tangents;
                m.subMeshCount = r.ReadInt32();
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    int[] triangles = new int[r.ReadInt32()];
                    for (int i = 0; i < triangles.Length; i++) triangles[i] = r.ReadInt32();
                    m.SetTriangles(triangles, s);
                }
                if (m.triangles.Length == 0) throw new Exception("The shape " + m.name + " in " + file + " has no triangles.");
                m.RecalculateBounds();
                return m;
            }
        }
    }
}
