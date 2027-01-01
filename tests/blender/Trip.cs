using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>
    /// Writes shapes to files, and checks what Blender has made of them. trip.py works on them in between. Each folder is one thing that a player
    /// could do with a shape in Blender.
    /// </summary>
    internal static class Trip
    {
        private static readonly string[] Ways = { "same", "triangles", "moved", "merged", "squares", "apart", "larger", "fewer" };
        private static int _failed, _passed;

        /// <param name="args">What to do, the folder, the folder with the old cities, and the list of what stands in one of them.</param>
        private static int Main(string[] args)
        {
            Dictionary<string, List<Model>> files = new Dictionary<string, List<Model>>();
            Known(files);
            City(files, args[2]);
            if (args.Length > 3) Things(files, args[3]);
            foreach (string way in Ways)
                foreach (KeyValuePair<string, List<Model>> f in files)
                {
                    string path = Path.Combine(Path.Combine(args[1], way), f.Key + Wavefront.End);
                    if (args[0] == "write") Write(path, f);
                    else Read(way, path, f);
                }
            if (args[0] == "write") return 0;
            Console.WriteLine("Blender: " + _passed + " shapes came back right, " + _failed + " did not");
            return _failed == 0 ? 0 : 1;
        }

        private static void Write(string path, KeyValuePair<string, List<Model>> f)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (StreamWriter to = new StreamWriter(path)) Wavefront.Write(to, f.Key + Wavefront.PaintEnd, f.Value.ToArray());
            using (StreamWriter to = new StreamWriter(Path.ChangeExtension(path, Wavefront.PaintEnd))) Wavefront.Write(to, new Wavefront.Paint[] { new Wavefront.Paint { Name = "paint", File = "paint.png", IsClear = true } });
        }

        private static void Read(string way, string path, KeyValuePair<string, List<Model>> f)
        {
            List<Wavefront.Body> all;
            using (StreamReader from = new StreamReader(path)) all = Wavefront.Read(from);
            int wrong = 0;
            string first = null;
            foreach (Model m in f.Value)
            {
                Wavefront.Body b = f.Value.Count == 1 && all.Count == 1 ? all[0] : all.Find(delegate(Wavefront.Body one) { return one.Name == m.Name || one.Name.StartsWith(m.Name + "_", StringComparison.Ordinal); });
                string trouble = b == null ? "it is not in the file" : Compare(way, m, m.In(b));
                if (trouble == null) { _passed++; continue; }
                _failed++;
                if (wrong++ == 0) first = m.Name + ", " + m.Corners.Count + " corners and " + m.Triangles.Count + " triangles" + (b == null ? "" : ", in the file " + b.Corners.Count + " and " + b.Faces.Count) + ": " + trouble;
            }
            if (wrong > 0) Console.WriteLine("FAILED: " + way + " " + f.Key + ", " + wrong + " of " + f.Value.Count + ". " + first);
        }

        private static string Compare(string way, Model m, Vector3[] now)
        {
            if (now == null) return "it is another shape";
            Vector3 moved = m.Form.Points[m.Corners[0]];
            float worst = 0f;
            int off = 0;
            for (int i = 0; i < now.Length; i++)
            {
                Vector3 to = m.Form.Points[i];
                // Points that were a hair apart come together when their corner is moved.
                if (m.CornerOf[i] >= 0 && way == "larger") to = 2f * m.Form.Points[m.Corners[m.CornerOf[i]]];
                if (m.CornerOf[i] == 0 && way == "moved") to += new Vector3(1f, 0.5f, -0.25f);
                float far = (now[i] - to).magnitude;
                if (far > Mathf.Max(0.0001f, 0.000001f * to.magnitude)) off++;
                worst = Mathf.Max(worst, far);
            }
            return off == 0 ? null : off + " of " + now.Length + " points are off, by " + worst + " m at most";
        }

        // What is written

        private static void Known(Dictionary<string, List<Model>> files)
        {
            Form cube = Shapes.Make(Shapes.Cube), square = Shapes.Make(Shapes.Square);
            One(files, "box", cube);
            One(files, "square", square);
            One(files, "thin", With(square, delegate(Vector3 p) { return new Vector3(p.x, 0f, p.z); }));
            One(files, "roof", With(cube, delegate(Vector3 p) { return p.y > 1f ? new Vector3(p.x, 8f, 0f) : p; }));
            One(files, "far", With(cube, delegate(Vector3 p) { return p + new Vector3(-1433.27817f, 0.123456f, 2335.81363f); }));
            List<Model> three = files["three"] = new List<Model>();
            for (int i = 0; i < 3; i++) { int n = i; three.Add(new Model((i * 9 + 1) + "_\u7FBD\u7530_box", "paint", With(cube, delegate(Vector3 p) { return p + new Vector3(10f * n, 0f, 0f); }), null)); }
        }

        private static void One(Dictionary<string, List<Model>> files, string name, Form f) { files[name] = new List<Model>(new Model[] { new Model("7_" + name, "paint", f, null) }); }

        private static Form With(Form f, Converter<Vector3, Vector3> how)
        {
            f = f.Copy();
            f.Points = Array.ConvertAll<Vector3, Vector3>(f.Points, how);
            return f;
        }

        /// <summary>The boxes and squares that somebody has made in a real city, all in one file.</summary>
        private static void City(Dictionary<string, List<Model>> files, string cities)
        {
            List<Model> all = files["city"] = new List<Model>();
            foreach (StoredObject o in Record.ReadObjects(File.ReadAllBytes(Path.Combine(cities, "Haneda29.objects.bin")), new List<string>()))
            {
                string known = Shapes.Known(o.Asset);
                Vector3[] points = known == null ? null : Shaping.Points(o);
                if (points == null || points.Length != Shapes.Make(known).Points.Length) continue;
                Form f = Shapes.Make(known).Copy();
                f.Points = points;
                Model m = new Model(o.Id + "_box", "paint", f, null);
                if (m.Triangles.Count > 0) all.Add(m);
            }
        }

        /// <summary>Everything from the Workshop that stands in it, each in a file of its own.</summary>
        private static void Things(Dictionary<string, List<Model>> files, string list)
        {
            using (BinaryReader r = new BinaryReader(File.OpenRead(list)))
                for (int n = 1; r.ReadByte() == 1; n++)
                {
                    string name = Words(r), package = Words(r);
                    Words(r);
                    Words(r);
                    r.ReadBoolean();
                    for (int k = r.ReadInt32(); k > 0; k--)
                    {
                        Words(r);
                        byte kind = r.ReadByte();
                        if (kind < 2) r.ReadBytes(kind == 0 ? 16 : 4);
                        else if (kind == 2) { Words(r); Words(r); r.ReadBytes(1 + 12 + 8 + 4); }
                    }
                    Form f = Shape(package, r.ReadInt64());
                    bool[] real = f.Real();
                    One(files, "thing_" + n + "_" + Wavefront.Plain(name), real == null ? f : f.Seen(real));
                }
        }

        private static string Words(BinaryReader r) { return Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())); }

        private static Form Shape(string file, long at)
        {
            using (BinaryReader r = new BinaryReader(File.OpenRead(file), Encoding.UTF8))
            {
                r.BaseStream.Position = at;
                r.ReadByte();
                r.ReadString();
                r.ReadString();
                Form f = new Form { Points = new Vector3[r.ReadInt32()] };
                for (int i = 0; i < f.Points.Length; i++) f.Points[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                r.ReadBytes(16 * r.ReadInt32());
                f.Picture = new Vector2[r.ReadInt32()];
                for (int i = 0; i < f.Picture.Length; i++) f.Picture[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                f.Normals = new Vector3[r.ReadInt32()];
                for (int i = 0; i < f.Normals.Length; i++) f.Normals[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                r.ReadBytes(16 * r.ReadInt32());
                r.ReadBytes(32 * r.ReadInt32());
                r.ReadBytes(64 * r.ReadInt32());
                List<int> triangles = new List<int>();
                for (int s = r.ReadInt32(); s > 0; s--) for (int k = r.ReadInt32(); k > 0; k--) triangles.Add(r.ReadInt32());
                f.Triangles = triangles.ToArray();
                if (f.Picture.Length == 0) f.Picture = new Vector2[f.Points.Length];
                if (f.Normals.Length == 0) f.Normals = new Vector3[f.Points.Length];
                return f;
            }
        }
    }
}
