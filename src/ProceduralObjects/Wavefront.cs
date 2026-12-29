using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// The files that nearly every 3D program can read and write: .obj for the shapes, and .mtl for their pictures. Right and left change
    /// places in them, as the game does it when it reads such a file.
    /// </summary>
    public static class Wavefront
    {
        public const string End = ".obj", PaintEnd = ".mtl";
        /// <summary>What the files begin with that come from here. Other programs do not keep it when they write the file.</summary>
        private const string Sign = "# Procedural Objects for Cities: Skylines.";

        /// <summary>One shape in a file.</summary>
        public sealed class Body
        {
            public string Name = "";
            public List<Vector3> Corners = new List<Vector3>();
            /// <summary>The numbers of the corners around each side, counted from 0.</summary>
            public readonly List<int[]> Faces = new List<int[]>();
            /// <summary>How many corners were in the file before its first, and with its last.</summary>
            internal int From, To;
        }

        /// <summary>A picture that shapes in a file have on them.</summary>
        public sealed class Paint
        {
            public string Name, File;
            /// <summary>There are holes in it.</summary>
            public bool IsClear;
        }

        /// <summary>A name that every program can read, also those that stop at a space.</summary>
        public static string Plain(string name)
        {
            char[] c = name.Trim().ToCharArray();
            for (int i = 0; i < c.Length; i++) if (!char.IsLetterOrDigit(c[i]) && c[i] != '-' && c[i] != '_') c[i] = '_';
            string plain = new string(c);
            while (plain.Contains("__")) plain = plain.Replace("__", "_");
            return plain.Trim('_');
        }

        // Writing

        /// <param name="paints">The name of the file with the pictures.</param>
        public static void Write(TextWriter to, string paints, IEnumerable<Model> models)
        {
            to.WriteLine(Sign + " One unit is one meter, and Y is up.");
            to.WriteLine("mtllib " + paints);
            int corners = 1, places = 1, ways = 1;
            foreach (Model m in models)
            {
                Form f = m.Form;
                to.WriteLine("o " + m.Name);
                foreach (int i in m.Corners) to.WriteLine("v " + Number(-f.Points[i].x) + " " + Number(f.Points[i].y) + " " + Number(f.Points[i].z));
                Dictionary<Vector2, int> on = new Dictionary<Vector2, int>();
                Dictionary<Vector3, int> facing = new Dictionary<Vector3, int>();
                foreach (int t in m.Triangles)
                    for (int k = 0; k < 3; k++)
                    {
                        int i = m.Point(t, k);
                        if (!on.ContainsKey(f.Picture[i])) { on[f.Picture[i]] = places + on.Count; to.WriteLine("vt " + Number(f.Picture[i].x) + " " + Number(f.Picture[i].y)); }
                        if (!facing.ContainsKey(f.Normals[i])) { facing[f.Normals[i]] = ways + facing.Count; to.WriteLine("vn " + Number(-f.Normals[i].x) + " " + Number(f.Normals[i].y) + " " + Number(f.Normals[i].z)); }
                    }
                if (m.Paint != null) to.WriteLine("usemtl " + m.Paint);
                to.WriteLine("s 1");
                foreach (int t in m.Triangles)
                {
                    to.Write("f");
                    for (int k = 0; k < 3; k++)
                    {
                        int i = m.Point(t, k);
                        to.Write(" " + (corners + m.CornerOf[i]) + "/" + on[f.Picture[i]] + "/" + facing[f.Normals[i]]);
                    }
                    to.WriteLine();
                }
                corners += m.Corners.Count;
                places += on.Count;
                ways += facing.Count;
            }
        }

        public static void Write(TextWriter to, IEnumerable<Paint> paints)
        {
            foreach (Paint p in paints)
            {
                to.WriteLine("newmtl " + p.Name);
                to.WriteLine("Kd 1 1 1");
                to.WriteLine("Ks 0 0 0");
                to.WriteLine("illum 1");
                to.WriteLine("map_Kd " + p.File);
                if (p.IsClear) to.WriteLine("map_d " + p.File);
                to.WriteLine();
            }
        }

        private static string Number(float f)
        {
            // As a float it would only get seven digits, and that is not enough for a corner that is far away.
            string s = ((double)f).ToString("0.######", CultureInfo.InvariantCulture);
            return s == "-0" ? "0" : s;
        }

        // Reading

        /// <summary>Whether a file is as it was written here, so that there is no work in it that could be lost.</summary>
        public static bool IsUntouched(TextReader from)
        {
            string first = from.ReadLine();
            return first != null && first.StartsWith(Sign, StringComparison.Ordinal);
        }

        /// <summary>Everything in a file that has sides. What else a program has put there is left out.</summary>
        /// <exception cref="FormatException">It is not such a file.</exception>
        public static List<Body> Read(TextReader from)
        {
            List<string> lines = new List<string>();
            string line;
            bool named = false;
            while ((line = from.ReadLine()) != null)
            {
                // A long line can go on in the next one.
                while (line.EndsWith("\\", StringComparison.Ordinal)) line = line.Substring(0, line.Length - 1) + " " + from.ReadLine();
                lines.Add(line);
                named |= line.StartsWith("o ", StringComparison.Ordinal);
            }
            List<Vector3> corners = new List<Vector3>();
            List<Body> all = new List<Body>();
            Body now = null;
            // Some programs only write names of groups.
            string name = named ? "o" : "g";
            foreach (string whole in lines)
            {
                string[] parts = whole.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2) continue;
                if (parts[0] == name)
                {
                    if (now != null) now.To = corners.Count;
                    all.Add(now = new Body { Name = string.Join(" ", parts, 1, parts.Length - 1), From = corners.Count });
                }
                else if (parts[0] == "v")
                {
                    if (parts.Length < 4) throw new FormatException(whole);
                    corners.Add(new Vector3(-Read(parts[1]), Read(parts[2]), Read(parts[3])));
                }
                else if (parts[0] == "f")
                {
                    if (now == null) all.Add(now = new Body());
                    int[] face = new int[parts.Length - 1];
                    for (int i = 0; i < face.Length; i++)
                    {
                        int slash = parts[i + 1].IndexOf('/'), number;
                        if (!int.TryParse(slash < 0 ? parts[i + 1] : parts[i + 1].Substring(0, slash), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out number)) throw new FormatException(whole);
                        // Below zero it is counted back from the last one.
                        face[i] = number > 0 ? number - 1 : corners.Count + number;
                        if (number == 0 || face[i] < 0) throw new FormatException(whole);
                    }
                    now.Faces.Add(face);
                }
            }
            if (now != null) now.To = corners.Count;
            all.RemoveAll(delegate(Body b) { return b.Faces.Count == 0; });
            for (int i = 0; i < all.Count; i++) Own(all[i], corners);
            return all;
        }

        /// <summary>Gives a shape the corners that are its own, with numbers of its own.</summary>
        private static void Own(Body b, List<Vector3> corners)
        {
            int last = -1, first = int.MaxValue;
            foreach (int[] face in b.Faces) foreach (int i in face) { last = Math.Max(last, i); first = Math.Min(first, i); }
            if (last >= corners.Count) throw new FormatException("There is no corner " + (last + 1) + ".");
            // Most programs write the corners of a shape right before it. Corners without a side are among them, and they count.
            if (first >= b.From && b.To > last)
            {
                b.Corners = corners.GetRange(b.From, b.To - b.From);
                foreach (int[] face in b.Faces) for (int i = 0; i < face.Length; i++) face[i] -= b.From;
                return;
            }
            int[] own = new int[last - first + 1];
            foreach (int[] face in b.Faces) foreach (int i in face) own[i - first] = 1;
            for (int i = 0; i < own.Length; i++) if (own[i] == 1) { own[i] = b.Corners.Count; b.Corners.Add(corners[first + i]); }
            foreach (int[] face in b.Faces) for (int i = 0; i < face.Length; i++) face[i] = own[face[i] - first];
        }

        private static float Read(string number)
        {
            float f;
            if (!float.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out f) || float.IsNaN(f) || float.IsInfinity(f)) throw new FormatException(number);
            return f;
        }
    }
}
