using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>The shapes that are only in the game's own files: in files that are made here, and in the real ones when the game is on the computer.</summary>
    internal static class GameShapesTests
    {
        private static readonly List<string> Told = new List<string>();

        private static void Check(bool ok, string name) { Tests.Check(ok, "The game's shapes: " + name); }

        /// <param name="game">The game's own files.</param>
        public static void Run(string game)
        {
            Numbers();
            string folder = Path.Combine(Path.GetTempPath(), "CS1_ProceduralObjects shapes " + System.Diagnostics.Process.GetCurrentProcess().Id);
            Directory.CreateDirectory(folder);
            try
            {
                Made(folder);
                if (game != null && Directory.Exists(game)) Real(game, Path.Combine(folder, "real.bin"));
                else Console.WriteLine("The game is not on this computer, so its own files are not read.");
            }
            finally { Directory.Delete(folder, true); }
        }

        private static void Numbers()
        {
            Check(GameShapes.Half(0x3C00) == 1f && GameShapes.Half(0xBC00) == -1f && GameShapes.Half(0) == 0f, "one, minus one and nothing in two bytes");
            Check(GameShapes.Half(0x7BFF) == 65504f && GameShapes.Half(0x3555) == 0.333251953125f && GameShapes.Half(0x8001) == -5.9604644775390625e-8f, "the largest, a third and the smallest");
        }

        /// <summary>What a shape in a file is made of.</summary>
        private sealed class Thing
        {
            public string Name = "a prop";
            public bool Told, Painted = true, Exact;
            public int Points = 5, Parts = 1, Kind = 43, Wrong = -1;
            public float Size = 2f;

            public Vector3 At(int i) { return new Vector3(i * Size, 1f + i % 2, -i); }

            public byte[] Bytes()
            {
                MemoryStream s = new MemoryStream();
                BinaryWriter w = new BinaryWriter(s, Encoding.UTF8);
                byte[] name = Encoding.UTF8.GetBytes(Name);
                w.Write(name.Length);
                w.Write(name);
                Even(w);
                int corners = (Points - 2) * 3;
                w.Write(Parts);
                Vector3 low = At(0), high = At(0);
                for (int i = 0; i < Points; i++) { low = Vector3.Min(low, At(i)); high = Vector3.Max(high, At(i)); }
                Vector3 middle = (low + high) * 0.5f, half = (high - low) * 0.5f;
                for (int i = 0; i < Parts; i++)
                {
                    foreach (int n in new int[] { 0, corners, 0, 0, Points }) w.Write(n);
                    Write(w, middle);
                    Write(w, half);
                }
                for (int i = 0; i < 6; i++) w.Write(0);
                w.Write(0);
                w.Write((byte)0);
                w.Write(Told);
                w.Write((byte)1);
                w.Write((byte)1);
                w.Write(corners * 2);
                for (int i = 2; i < Points; i++) foreach (int n in new int[] { 0, i - 1, i }) w.Write((ushort)(i == 3 && Wrong >= 0 && n == 0 ? Wrong : n));
                Even(w);
                w.Write(0);
                w.Write(0);
                w.Write(Points);
                w.Write(8);
                int color = Painted ? 4 : 0, wide = Exact ? 4 : 2, picture = 24 + color, tangent = picture + 2 * wide;
                foreach (int n in new int[] { 0, 0, 0, 3, 0, 12, 0, 3, 0, 24, 2, color, 0, picture, Exact ? 0 : 1, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, tangent, Exact ? 0 : 1, 4 }) w.Write((byte)n);
                w.Write(Points * (tangent + 4 * wide));
                for (int i = 0; i < Points; i++)
                {
                    Write(w, At(i));
                    Write(w, Vector3.up);
                    if (Painted) foreach (int n in new int[] { i, 100, 255, 7 }) w.Write((byte)n);
                    if (Exact) foreach (float f in new float[] { 0.5f, 1f, 1f, 0f, 0f, -1f }) w.Write(f);
                    else foreach (int n in new int[] { 0x3800, 0x3C00, 0x3C00, 0, 0, 0xBC00 }) w.Write((ushort)n);
                }
                Even(w);
                // Everything after this is not read.
                for (int i = 0; i < 40; i++) w.Write(i);
                return s.ToArray();
            }
        }

        private static void Even(BinaryWriter w) { while (w.BaseStream.Position % 4 != 0) w.Write((byte)0); }
        private static void Write(BinaryWriter w, Vector3 v) { for (int i = 0; i < 3; i++) w.Write(v[i]); }
        private static void Back(BinaryWriter w, int n) { byte[] b = BitConverter.GetBytes(n); Array.Reverse(b); w.Write(b); }

        /// <summary>A file as Unity makes it.</summary>
        private static byte[] FileOf(int layout, params Thing[] things)
        {
            MemoryStream table = new MemoryStream(), all = new MemoryStream();
            BinaryWriter t = new BinaryWriter(table, Encoding.UTF8), w = new BinaryWriter(all, Encoding.UTF8);
            t.Write(Encoding.ASCII.GetBytes("5.6.7f1\0"));
            t.Write(19);
            t.Write((byte)0);
            t.Write(3);
            foreach (int kind in new int[] { 114, 43, 21 })
            {
                t.Write(kind);
                t.Write((byte)0);
                t.Write((short)-1);
                t.Write(new byte[kind == 114 ? 32 : 16]);
            }
            t.Write(things.Length);
            MemoryStream inside = new MemoryStream();
            for (int i = 0; i < things.Length; i++)
            {
                Even(t);
                t.Write(i + 1L);
                byte[] b = things[i].Bytes();
                t.Write((int)inside.Position);
                t.Write(b.Length);
                t.Write(things[i].Kind == 43 ? 1 : things[i].Kind == 21 ? 2 : 0);
                inside.Write(b, 0, b.Length);
                while (inside.Position % 8 != 0) inside.WriteByte(0);
            }
            t.Write(new byte[13]);
            int data = 20 + (int)table.Length + 7 & ~7;
            Back(w, (int)table.Length);
            Back(w, data + (int)inside.Length);
            Back(w, layout);
            Back(w, data);
            w.Write(0);
            w.Write(table.ToArray());
            while (w.BaseStream.Position < data) w.Write((byte)0);
            w.Write(inside.ToArray());
            return all.ToArray();
        }

        private static GameShapes Of(string folder, string list)
        {
            Told.Clear();
            GameShapes g = new GameShapes(folder, list, delegate(string s) { lock (Told) Told.Add(s); });
            g.Wait(true);
            return g;
        }

        private static Bounds BoxOf(Thing t)
        {
            Bounds b = new Bounds(t.At(0), Vector3.zero);
            for (int i = 1; i < t.Points; i++) b.Encapsulate(t.At(i));
            return b;
        }

        private static void Made(string folder)
        {
            string file = Path.Combine(folder, "sharedassets3.assets"), other = Path.Combine(folder, "sharedassets12.assets"), list = Path.Combine(Path.Combine(folder, "ours"), "list.bin");
            Thing one = new Thing(), same = new Thing { Size = 3f }, told = new Thing { Name = "told", Told = true }, exact = new Thing { Name = "exact, \u00C5", Exact = true, Painted = false, Points = 60 };
            Thing parts = new Thing { Name = "two parts", Parts = 2 }, long1 = new Thing { Name = new string('x', 2000) }, material = new Thing { Name = "not a shape", Kind = 21 }, wrong = new Thing { Name = "wrong", Wrong = 77 };
            File.WriteAllBytes(file, FileOf(17, one, material, told, exact));
            File.WriteAllBytes(other, FileOf(17, parts, same, long1, wrong));
            File.WriteAllBytes(Path.Combine(folder, "sharedassets4.assets"), FileOf(21, new Thing { Name = "another Unity" }));
            File.WriteAllBytes(Path.Combine(folder, "sharedassets5.assets"), new byte[3]);
            File.WriteAllBytes(Path.Combine(folder, "level3"), FileOf(17, new Thing { Name = "in a level" }));
            GameShapes g = Of(folder, list);
            Check(g.IsReady && g.Count == 4, "only those that Unity does not tell are found: " + g.Count);
            Form f = g.Of("a prop", 5, BoxOf(one));
            Check(f != null && f.Points.Length == 5 && f.Points[3] == one.At(3) && f.Normals[4] == Vector3.up, "a shape has its points");
            Check(f != null && f.Triangles.Length == 9 && f.Triangles[7] == 3 && f.Triangles[8] == 4, "and its triangles");
            Check(f != null && f.Picture[2] == new Vector2(0.5f, 1f) && f.Tangents[1] == new Vector4(1f, 0f, 0f, -1f), "and the place of each point on the picture");
            Check(f != null && f.Colors != null && f.Colors[4].r == 4 && f.Colors[4].g == 100 && f.Colors[4].b == 255 && f.Colors[4].a == 7, "and its colors");
            Form second = g.Of("a prop", 5, BoxOf(same));
            Check(second != null && second.Points[3] == same.At(3), "two with the same name are told apart by their size");
            Check(g.Of("a prop", 6, BoxOf(one)) == null && g.Of("told", 5, BoxOf(told)) == null && g.Of("in a level", 5, BoxOf(one)) == null && g.Of("nobody", 5, BoxOf(one)) == null, "what is not there is not found");
            f = g.Of("exact, \u00C5", 60, BoxOf(exact));
            Check(f != null && f.Colors == null && f.Picture[59] == new Vector2(0.5f, 1f) && f.Tangents[59].w == -1f && f.Points[59] == exact.At(59), "one without colors and with whole numbers");
            Check(Told.Count == 1, "that is told once: " + Told.Count);
            Check(g.Of("wrong", 5, BoxOf(wrong)) == null && Told.Count == 2, "one with a point that is not there cannot be used, and that is told: " + Told[Told.Count - 1]);

            // The second time.
            Check(File.Exists(list), "it is remembered");
            g = Of(folder, list);
            Check(g.Count == 4 && Told.Count == 0 && g.Of("a prop", 5, BoxOf(same)) != null, "and nobody has to look again: " + g.Count + ", " + Told.Count);
            File.WriteAllBytes(file, FileOf(17, told, one));
            g = Of(folder, list);
            Check(g.Count == 3 && Told.Count == 1 && g.Of("a prop", 5, BoxOf(one)) != null, "when the game has changed it is looked through again: " + g.Count);
            // The game changes while it is known what is where.
            File.WriteAllBytes(file, FileOf(17, new Thing { Name = "another one with a long name" }, one));
            Check(g.Of("a prop", 5, BoxOf(one)) == null && Told.Count == 2, "something else in its place is not taken for it: " + Told[Told.Count - 1]);
            File.Delete(file);
            Check(g.Of("a prop", 5, BoxOf(one)) == null && Told.Count == 3, "nor is a file that has gone");

            // Whatever is in the files, nothing goes wrong.
            byte[] whole = FileOf(17, one, exact), remembered = File.ReadAllBytes(list);
            System.Random dice = new System.Random(3);
            int found = 0;
            for (int i = 0; i < 400; i++)
            {
                byte[] b = (byte[])whole.Clone();
                if (i % 4 == 0) Array.Resize(ref b, dice.Next(b.Length));
                else for (int k = 0; k < 1 + i % 5; k++) b[dice.Next(i % 4 == 1 ? 200 : b.Length)] = (byte)dice.Next(256);
                File.WriteAllBytes(file, b);
                g = Of(folder, null);
                if (g.Of("a prop", 5, BoxOf(one)) != null) found++;
                g.Of("exact, \u00C5", 60, BoxOf(exact));
            }
            Check(found > 50 && found < 350, "broken files are left alone: " + found + " of 400 could still be read");
            for (int i = 0; i < 60; i++)
            {
                byte[] b = (byte[])remembered.Clone();
                if (i % 2 == 0) Array.Resize(ref b, dice.Next(b.Length)); else b[dice.Next(60)] ^= 65;
                File.WriteAllBytes(list, b);
                g = Of(folder, list);
                if (!g.IsReady) Check(false, "a broken list is made again");
            }
            Check(new GameShapes(Path.Combine(folder, "nowhere"), null, delegate { }).Wait(true), "a folder that is not there has none");
        }

        /// <summary>All that is in the game itself.</summary>
        private static void Real(string game, string list)
        {
            System.Diagnostics.Stopwatch time = System.Diagnostics.Stopwatch.StartNew();
            GameShapes g = Of(game, list);
            long looked = time.ElapsedMilliseconds;
            Check(g.Count > 1000 && Told.Count == 1, "those of the game are found: " + (Told.Count == 0 ? "" : Told[0]));
            time.Reset();
            time.Start();
            g = Of(game, list);
            long again = time.ElapsedMilliseconds;
            int points = 0, bad = 0, large = 0, unlit = 0, painted = 0, outside = 0;
            double slowest = 0.0;
            time.Reset();
            time.Start();
            foreach (GameShapes.Place p in g.All)
            {
                System.Diagnostics.Stopwatch one = System.Diagnostics.Stopwatch.StartNew();
                Form f = g.Of(p.Name, p.Points, new Bounds(p.Middle, p.Half * 2f));
                slowest = Math.Max(slowest, one.Elapsed.TotalMilliseconds);
                if (f == null) { bad++; continue; }
                points += f.Points.Length;
                if (f.Points.Length > 65000) large++;
                if (f.Colors != null) painted++;
                Vector3 low = f.Points[0], high = low;
                foreach (Vector3 v in f.Points) { low = Vector3.Min(low, v); high = Vector3.Max(high, v); }
                float off = 0.001f * (1f + (high - low).magnitude);
                if (((low + high) * 0.5f - p.Middle).magnitude > off || ((high - low) * 0.5f - p.Half).magnitude > off) outside++;
                if (f.Normals.Length != f.Points.Length || f.Picture.Length != f.Points.Length || f.Tangents.Length != f.Points.Length) { bad++; continue; }
                foreach (Vector3 n in f.Normals) if (Math.Abs(n.magnitude - 1f) > 0.02f) { unlit++; break; }
            }
            long read = time.ElapsedMilliseconds;
            Check(bad == 0 && outside == 0 && large == 0, "each of them can be read, and fills its box: " + bad + " cannot, " + outside + " do not");
            Check(unlit < 20, "they have normals: " + unlit + " have one of another length");
            Check(again < 1000 && read < 20000, "it is quick");
            Console.WriteLine("The game's own files: {0} shapes with {1} points, {2} with colors, {3} with odd normals. Found in {4} ms, remembered in {5} ms, all read in {6} ms, one in {7:0.0} ms at most.", g.Count, points, painted, unlit, looked, again, read, slowest);
        }
    }
}
