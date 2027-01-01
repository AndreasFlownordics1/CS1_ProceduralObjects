using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>Shapes in files for other 3D programs. tests/blender lets the real Blender read and write them.</summary>
    internal static class ModelTests
    {
        public static void Run(string cities)
        {
            Unchanged();
            Facing();
            Moved();
            Torn();
            OtherOrder();
            Close();
            OtherShape();
            OtherPrograms();
            Broken();
            Names();
            Cities(Path.Combine(cities, "Haneda29.objects.bin"));
        }

        private static void Check(bool ok, string name) { Tests.Check(ok, name); }

        private static Model Cube(string name) { return new Model(name, "stone", Shapes.Make(Shapes.Cube), null); }

        private static string Written(params Model[] models)
        {
            StringWriter s = new StringWriter();
            Wavefront.Write(s, "stone.mtl", models);
            return s.ToString();
        }

        private static List<Wavefront.Body> Read(string text) { return Wavefront.Read(new StringReader(text)); }

        private static bool Same(Vector3[] a, Vector3[] b)
        {
            if (a == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if ((a[i] - b[i]).sqrMagnitude > 1e-10f) return false;
            return true;
        }

        private static void Unchanged()
        {
            Model m = Cube("17_Box");
            string text = Written(m);
            List<Wavefront.Body> all = Read(text);
            Check(all.Count == 1 && all[0].Name == "17_Box", "the name of a shape comes along");
            Check(all[0].Corners.Count == 8 && all[0].Faces.Count == 12, "a box has 8 corners and 12 triangles in a file, not 24 points");
            Check(Same(m.In(all[0]), m.Form.Points), "a box is the same after a file has held it");
            Check(text.Contains("mtllib stone.mtl") && text.Contains("usemtl stone"), "its picture is named in the file");
            StringWriter paint = new StringWriter();
            Wavefront.Write(paint, new Wavefront.Paint[] { new Wavefront.Paint { Name = "stone", File = "stone.png" }, new Wavefront.Paint { Name = "net", File = "net.png", IsClear = true } });
            Check(paint.ToString().Contains("newmtl stone") && paint.ToString().Contains("map_Kd stone.png") && !paint.ToString().Contains("map_d stone.png") && paint.ToString().Contains("map_d net.png"), "only a picture with holes is said to be clear");

            // The square is two sheets with their fronts to both sides. When it is made thinner they lie in the same place.
            Form thin = Shapes.Make(Shapes.Square).Copy();
            thin.Points = Array.ConvertAll<Vector3, Vector3>(thin.Points, delegate(Vector3 p) { return new Vector3(p.x, 0f, p.z); });
            Model square = new Model("1", null, thin, null);
            all = Read(Written(square));
            Check(all[0].Corners.Count == 4 && all[0].Faces.Count == 4 && Same(square.In(all[0]), thin.Points), "both sheets of a thin square have the same four corners, " + all[0].Corners.Count + " and " + all[0].Faces.Count);
            // Blender only keeps one of two sides with the same corners.
            all[0].Faces.RemoveRange(2, 2);
            all[0].Corners[1] += Vector3.up;
            Check(Array.FindAll(square.In(all[0]), delegate(Vector3 p) { return p.y == 1f; }).Length == 2, "and both of them follow when a program has only kept one");

            // Something far away has as many meters before the point as it wants.
            Form far = Shapes.Make(Shapes.Cube).Copy();
            far.Points = Array.ConvertAll<Vector3, Vector3>(far.Points, delegate(Vector3 p) { return p + new Vector3(-1433.27817f, 0.123456f, 2335.81363f); });
            m = new Model("1", null, far, null);
            Check(Same(m.In(Read(Written(m))[0]), far.Points), "corners far away keep their exact places");
        }

        /// <summary>A program finds the front of a side by the order of its corners. A mirrored shape would be seen from the inside.</summary>
        private static void Facing()
        {
            string[] lines = Written(Cube("1")).Split(new string[] { Environment.NewLine }, StringSplitOptions.None);
            List<Vector3> corners = new List<Vector3>(), ways = new List<Vector3>();
            bool ok = true, read = false;
            foreach (string line in lines)
            {
                string[] p = line.Split(' ');
                if (p[0] == "v") corners.Add(Three(p));
                if (p[0] == "vn") ways.Add(Three(p));
                if (p[0] != "f") continue;
                int[] v = new int[3], n = new int[3];
                for (int i = 0; i < 3; i++) { string[] of = p[i + 1].Split('/'); v[i] = int.Parse(of[0]) - 1; n[i] = int.Parse(of[2]) - 1; }
                Vector3 front = Vector3.Cross(corners[v[1]] - corners[v[0]], corners[v[2]] - corners[v[0]]);
                ok &= Vector3.Dot(front, ways[n[0]]) > 0f && Vector3.Dot(front, (corners[v[0]] + corners[v[1]] + corners[v[2]]) / 3f - new Vector3(0f, 4f, 0f)) > 0f;
                read = true;
            }
            Check(ok && read, "the sides of a box face outwards in a file");
        }

        private static Vector3 Three(string[] p) { return new Vector3(Number(p[1]), Number(p[2]), Number(p[3])); }
        private static float Number(string s) { return float.Parse(s, System.Globalization.CultureInfo.InvariantCulture); }

        private static void Moved()
        {
            Model m = Cube("1");
            Wavefront.Body b = Read(Written(m))[0];
            Vector3 was = b.Corners[3], to = was + new Vector3(1f, 0.5f, -0.25f);
            b.Corners[3] = to;
            Vector3[] now = m.In(b);
            int moved = 0;
            bool ok = true;
            for (int i = 0; i < now.Length; i++)
                if ((m.Form.Points[i] - was).sqrMagnitude < 1e-10f) { moved++; ok &= (now[i] - to).sqrMagnitude < 1e-10f; }
                else ok &= (now[i] - m.Form.Points[i]).sqrMagnitude < 1e-10f;
            Check(ok && moved == 3, "a corner that was moved in the file takes all its three points along, and no others");

            // Right and left change places in the file.
            string text = Written(m).Replace("v -4 0 -4", "v -5 0 -4");
            now = m.In(Read(text)[0]);
            Check(Array.Exists(now, delegate(Vector3 p) { return p == new Vector3(5f, 0f, -4f); }) && !Array.Exists(now, delegate(Vector3 p) { return p == new Vector3(4f, 0f, -4f); }), "right is still right when a file comes back");
        }

        private static void Torn()
        {
            // Every triangle gets corners of its own, as when all edges are split.
            Model m = Cube("1");
            Wavefront.Body b = Read(Written(m))[0], torn = new Wavefront.Body();
            foreach (int[] face in b.Faces)
            {
                int first = torn.Corners.Count;
                foreach (int i in face) torn.Corners.Add(b.Corners[i]);
                torn.Faces.Add(new int[] { first, first + 1, first + 2 });
            }
            Check(torn.Corners.Count == 36 && Same(m.In(torn), m.Form.Points), "a box whose sides were torn apart is still found");
            for (int i = 0; i < 6; i++) torn.Corners[i] += new Vector3(0f, 0f, 2f);
            Vector3[] now = m.In(torn);
            int moved = 0;
            for (int i = 0; i < now.Length; i++) if ((now[i] - m.Form.Points[i]).sqrMagnitude > 1f) moved++;
            Check(moved == 4, "one side of it can be pulled away from the others, " + moved);

            // Two corners that have become one.
            b = Read(Written(m))[0];
            Wavefront.Body joined = new Wavefront.Body();
            joined.Corners.AddRange(b.Corners);
            joined.Corners.RemoveAt(7);
            foreach (int[] face in b.Faces) joined.Faces.Add(Array.ConvertAll<int, int>(face, delegate(int i) { return i == 7 ? 6 : i; }));
            now = m.In(joined);
            Check(now != null && Array.TrueForAll(now, delegate(Vector3 p) { return (p - b.Corners[7]).sqrMagnitude > 1f; }), "two corners that were joined come back in one place");
        }

        private static void OtherOrder()
        {
            Model m = Cube("1");
            Wavefront.Body b = Read(Written(m))[0], other = new Wavefront.Body();
            other.Corners.AddRange(b.Corners);
            for (int i = 0; i < b.Faces.Count; i++) other.Faces.Add(b.Faces[(i * 5 + 3) % b.Faces.Count]);
            Check(Same(m.In(other), m.Form.Points), "the triangles can be in another order when the corners are not");
            // A program can make squares of the triangles.
            Wavefront.Body squares = new Wavefront.Body();
            squares.Corners.AddRange(b.Corners);
            for (int i = 0; i < 6; i++) squares.Faces.Add(new int[] { 0, 1, 2, 3 });
            Check(Same(m.In(squares), m.Form.Points), "the triangles can have become squares");

            // A side is taken away and made anew, so it comes last. On a sheet of two triangles that looks as if it had been turned around.
            Form flat = Shapes.Make(Shapes.Square).Copy();
            flat.Triangles = new int[] { flat.Triangles[0], flat.Triangles[1], flat.Triangles[2], flat.Triangles[3], flat.Triangles[4], flat.Triangles[5] };
            Model sheet = new Model("1", null, flat, null);
            b = Read(Written(sheet))[0];
            b.Faces.Reverse();
            Check(Same(sheet.In(b), flat.Points), "a side that was made anew does not turn a sheet around");

            // Squares can be cut into triangles the other way.
            b = Read(Written(m))[0];
            Wavefront.Body cut = new Wavefront.Body();
            cut.Corners.AddRange(b.Corners);
            for (int i = 0; i < 12; i += 2)
            {
                List<int> four = new List<int>(b.Faces[i]);
                int across = Array.Find(b.Faces[i + 1], delegate(int c) { return !four.Contains(c); });
                for (int k = 0; k < 3; k++)
                {
                    int one = four[k], two = four[(k + 1) % 3], three = four[(k + 2) % 3];
                    // The long edge is the one that both triangles have.
                    if (Array.IndexOf(b.Faces[i + 1], one) < 0 || Array.IndexOf(b.Faces[i + 1], two) < 0) continue;
                    cut.Faces.Add(new int[] { three, one, across });
                    cut.Faces.Add(new int[] { across, two, three });
                }
            }
            Check(cut.Faces.Count == 12 && Same(m.In(cut), m.Form.Points), "squares can be cut into triangles the other way, " + cut.Faces.Count);

            // Another program numbers the corners the way it wants, but keeps the triangles in their order.
            Wavefront.Body numbered = new Wavefront.Body();
            int[] to = { 5, 2, 7, 0, 3, 6, 1, 4 };
            for (int i = 0; i < 8; i++) numbered.Corners.Add(b.Corners[Array.IndexOf(to, i)]);
            foreach (int[] face in b.Faces) numbered.Faces.Add(Array.ConvertAll<int, int>(face, delegate(int i) { return to[i]; }));
            Check(Same(m.In(numbered), m.Form.Points), "the corners can have other numbers when the triangles have not");
        }

        /// <summary>Points that are a hair apart are one corner, and they keep their exact places as long as nobody moves it.</summary>
        private static void Close()
        {
            System.Random random = new System.Random(5);
            Form f = Shapes.Make(Shapes.Cube).Copy();
            f.Points = Array.ConvertAll<Vector3, Vector3>(f.Points, delegate(Vector3 p) { return p + 0.00004f * new Vector3((float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f); });
            Model m = new Model("1", null, f, null);
            Wavefront.Body b = Read(Written(m))[0];
            Vector3[] now = m.In(b);
            bool exact = true;
            for (int i = 0; i < now.Length; i++) exact &= now[i].x == f.Points[i].x && now[i].y == f.Points[i].y && now[i].z == f.Points[i].z;
            Check(b.Corners.Count == 8 && exact, "corners whose points are a hair apart are one, " + b.Corners.Count);
            b.Corners[2] += Vector3.right;
            now = m.In(b);
            Check(Array.FindAll(now, delegate(Vector3 p) { return p.x == b.Corners[2].x && p.y == b.Corners[2].y && p.z == b.Corners[2].z; }).Length == 3, "when it is moved they come exactly together");

            // The front and the back of a sheet have the same corners. Blender takes the back away, and a player pulls the front apart.
            Vector3[] four = { new Vector3(-1f, 0f, -1f), new Vector3(1f, 0f, -1f), new Vector3(1f, 0f, 1f), new Vector3(-1f, 0f, 1f) };
            int[] corner = { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 };
            Form thin = new Form { Points = new Vector3[12], Normals = new Vector3[12], Picture = new Vector2[12], Triangles = new int[12] };
            for (int i = 0; i < 12; i++) { thin.Points[i] = four[corner[i]]; thin.Triangles[i] = i; }
            Model sheet = new Model("1", null, thin, null);
            b = Read(Written(sheet))[0];
            Check(b.Corners.Count == 4 && b.Faces.Count == 4, "a sheet with two sides has four corners and four triangles");
            Wavefront.Body torn = new Wavefront.Body();
            for (int i = 0; i < 2; i++)
            {
                foreach (int c in b.Faces[i]) torn.Corners.Add(b.Corners[c] + 3f * i * Vector3.up);
                torn.Faces.Add(new int[] { 3 * i, 3 * i + 1, 3 * i + 2 });
            }
            now = sheet.In(torn);
            bool follows = now != null;
            for (int i = 0; i < 12 && follows; i++) follows &= now[i] == four[corner[i]] + (i / 3 % 2 == 1 ? 3f : 0f) * Vector3.up;
            Check(follows, "the back of a sheet follows its front, also when the front is pulled apart");
        }

        private static void OtherShape()
        {
            Model m = Cube("1");
            Wavefront.Body b = Read(Written(m))[0];
            b.Corners.Add(Vector3.zero);
            b.Faces.Add(new int[] { 0, 1, 8 });
            Check(m.In(b) == null, "a shape with a corner more is another shape");

            // A side that has no width any more is not in the file, but its corners find their way.
            Form flat = Shapes.Make(Shapes.Cube).Copy();
            flat.Points = Array.ConvertAll<Vector3, Vector3>(flat.Points, delegate(Vector3 p) { return p.y > 1f ? new Vector3(p.x, 8f, 0f) : p; });
            Model roof = new Model("1", null, flat, null);
            b = Read(Written(roof))[0];
            Check(b.Corners.Count == 6 && b.Faces.Count == 8, "a box that is pulled together to a roof has six corners, " + b.Corners.Count + " and " + b.Faces.Count);
            Check(Same(roof.In(b), flat.Points), "and it comes back as it was");
            for (int i = 0; i < b.Corners.Count; i++) if (b.Corners[i].y > 1f) b.Corners[i] += Vector3.up;
            Check(Array.FindAll(roof.In(b), delegate(Vector3 p) { return p.y == 9f; }).Length == 12, "its top takes all twelve points along");

            // Only what can be seen is written.
            Form cube = Shapes.Make(Shapes.Cube);
            Model top = new Model("1", null, cube, delegate(int t) { return cube.Points[cube.Triangles[t]].y > 7f && cube.Points[cube.Triangles[t + 1]].y > 7f && cube.Points[cube.Triangles[t + 2]].y > 7f; });
            b = Read(Written(top))[0];
            Check(b.Corners.Count == 4 && b.Faces.Count == 2 && Same(top.In(b), cube.Points), "sides that nobody sees are left out");
            b.Corners[0] += Vector3.up;
            Check(Array.FindAll(top.In(b), delegate(Vector3 p) { return p.y == 9f; }).Length == 3, "their points follow the corners they share with the others");
        }

        private static void OtherPrograms()
        {
            // Without names, with all corners first, and counted from the end.
            string text = "v 0 0 0\nv 1 0 0\nv 1 1 0 0.5 0.5 0.5\nv 0 1 0\n\nf -4 -3 -2\nf -4/1 -2/2 \\\n -1/3\n";
            List<Wavefront.Body> all = Read(text);
            Check(all.Count == 1 && all[0].Corners.Count == 4 && all[0].Faces.Count == 2 && all[0].Faces[1][2] == 3, "a file without names, with numbers from the end and with a long line");
            text = "v 9 9 9\nv 0 0 0\nv 1 0 0\nv 1 1 0\nv 0 1 0\ng one\nf 2 3 4\ng two\nf 5//1 3//1 4//1\n";
            all = Read(text);
            Check(all.Count == 2 && all[0].Name == "one" && all[1].Name == "two" && all[1].Corners.Count == 3 && all[1].Corners[all[1].Faces[0][0]] == new Vector3(0f, 1f, 0f), "a file with groups, and with all corners at the top");
            text = "o 12 my box\ng inner\nv 0 0 0\nv 1 0 0\nv 1 1 0\nf 1 2 3\ng outer\nf 1 3 2\no camera\n";
            all = Read(text);
            Check(all.Count == 1 && all[0].Name == "12 my box" && all[0].Faces.Count == 2, "groups inside a named shape do not cut it, and an empty one is left out");
        }

        private static void Broken()
        {
            foreach (string text in new string[] { "f 1 2 3\n", "v 0 0\nf 1 1 1\n", "v a b c\n", "v 0 0 0\nf 0 1 1\n", "v 0 0 NaN\n", "v 0 0 0\nf x/1 1 1\n" })
            {
                bool refused = false;
                try { Read(text); }
                catch (FormatException) { refused = true; }
                Check(refused, "it is said when a file cannot be read: " + text.Replace("\n", "|"));
            }
            Check(Read("").Count == 0 && Read("hello there\n# f 1 2 3\n").Count == 0, "a file with something else in it has no shapes");
            Check(Wavefront.IsUntouched(new StringReader(Written(Cube("1")))) && !Wavefront.IsUntouched(new StringReader("# Blender 5.2.3\n")) && !Wavefront.IsUntouched(new StringReader("")), "it is known whether another program has written a file");
        }

        private static void Names()
        {
            Check(Wavefront.Plain("Haneda 29: Box (large) 17") == "Haneda_29_Box_large_17", "a name for a file, " + Wavefront.Plain("Haneda 29: Box (large) 17"));
            Check(Wavefront.Plain("\u7FBD\u7530 \u00C5rhus") == "\u7FBD\u7530_\u00C5rhus" && Wavefront.Plain(" a/b\\c ") == "a_b_c", "letters of other languages stay, and nothing else does that means something in a path");
        }

        /// <summary>The boxes and squares that somebody has made in a real city.</summary>
        private static void Cities(string path)
        {
            List<StoredObject> objects = Record.ReadObjects(File.ReadAllBytes(path), new List<string>());
            int all = 0, same = 0;
            List<Model> models = new List<Model>();
            foreach (StoredObject o in objects)
            {
                string known = Shapes.Known(o.Asset);
                Vector3[] points = known == null ? null : Shaping.Points(o);
                if (points == null) continue;
                Form f = Shapes.Make(known).Copy();
                if (f.Points.Length != points.Length) continue;
                f.Points = points;
                models.Add(new Model(o.Id + "_box", null, f, null));
            }
            List<Wavefront.Body> read = Read(Written(models.ToArray()));
            foreach (Model m in models)
            {
                all++;
                Wavefront.Body b = read.Find(delegate(Wavefront.Body one) { return one.Name == m.Name; });
                if (b != null && Same(m.In(b), m.Form.Points)) same++;
            }
            Check(all > 400 && same == all, same + " of " + all + " boxes and squares of Haneda29 are the same after one file has held them all");
        }
    }
}
