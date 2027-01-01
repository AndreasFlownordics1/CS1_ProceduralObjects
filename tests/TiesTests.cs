using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>The corners of an asset that its maker lets move together, and the name they are kept in.</summary>
    internal static class TiesTests
    {
        private const string Mark = "[ProceduralObj]dependencyGroups ";

        public static void Run()
        {
            Named();
            Steps();
            Strange();
            Large();
        }

        private static void Check(bool ok, string name) { Tests.Check(ok, name); }
        private static Ties Of(Form f, string name) { return new Ties(f.Points, f.Triangles, name, "Plain"); }
        private static string Say(Ties t) { return t.Name.Replace(Mark, ""); }

        /// <summary>The lowest number of the points at a corner. The old mod knows the corner by it.</summary>
        private static int First(Ties t, int corner) { return Array.FindIndex(t.Solid.Points, delegate(Vector3 p) { return p == t.Solid.Corners[corner]; }); }

        private static bool Same(int[] a, params int[] b)
        {
            bool same = a.Length == b.Length;
            for (int i = 0; same && i < a.Length; i++) same = a[i] == b[i];
            return same;
        }

        /// <summary>Whether an asset with this name has corners that lie where the maker wanted them.</summary>
        private static bool Works(Ties t, string name)
        {
            Solid s = new Solid(null, t.Solid.Points, t.Solid.Triangles, null, null, Ties.Read(name));
            int alone = 0;
            for (int i = 0; i < t.Solid.Corners.Length; i++) if (t.LeadOf(i) == i) alone++;
            bool ok = s.Corners.Length == alone;
            for (int p = 0; ok && p < t.Solid.CornerOf.Length; p++) if (t.Solid.CornerOf[p] != Solid.None) ok = s.Corners[s.CornerOf[p]] == t.Solid.Corners[t.LeadOf(t.Solid.CornerOf[p])];
            return ok;
        }

        private static void Named()
        {
            Form cube = Shapes.Make(Shapes.Cube);
            Ties t = Of(cube, "A box");
            Check(t.Leads.Length == 0 && t.Name == "A box" && !t.CanUndo && !t.CanRedo, "nothing is tied together from the beginning, and the name stays");
            Check(t.Tie(new int[] { 5, 2 }) && Same(t.Leads, 5) && t.LeadOf(2) == 5 && t.GroupOf(2) == 0 && t.GroupOf(5) == 0 && t.GroupOf(0) == Solid.None, "the first corner leads the other");
            Check(t.Name == Mark + "group " + First(t, 5) + " " + First(t, 2) + " ", "the name says so the way the old mod does: " + t.Name);
            Check(Works(t, t.Name), "and whoever uses the asset pulls them as one, at the place of the first");
            t.Tie(new int[] { 0, 7, 1 });
            Check(Same(t.With(1).ToArray(), 0, 1, 7) && t.Leads.Length == 2 && Ties.Read(t.Name).Count == 2 && Works(t, t.Name), "there can be several: " + Say(t));
            Ties again = Of(cube, t.Name + " (Instance)");
            Check(again.Name == t.Name && Same(again.Leads, t.Leads) && !again.CanUndo, "they are there when the asset is opened again");
            again.Part(new int[] { 0, 5 });
            Check(Same(again.Leads, 1) && Same(again.With(7).ToArray(), 1, 7) && again.With(2).Count == 1 && Works(again, again.Name), "those that stay when the leading one is taken away are led by the first of them: " + Say(again));
            again.Part(new int[] { 7 });
            Check(again.Name == "Plain" && again.Leads.Length == 0 && Works(again, again.Name), "one that is left is alone, and without any groups the name is plain");
            Ties sheet = Of(Shapes.Make(Shapes.Square), "");
            Check(sheet.Name == "" && sheet.Solid.Corners.Length == 8, "a material without a name has none afterwards");
        }

        private static void Steps()
        {
            Ties t = Of(Shapes.Make(Shapes.Cube), "A box");
            t.Tie(new int[] { 0, 1 });
            t.Tie(new int[] { 3, 2 });
            Check(!t.Tie(new int[] { 1, 0 }) && !t.Tie(new int[] { 4 }) && !t.Tie(new int[0]) && !t.Part(new int[] { 5 }) && !t.LetLead(0), "what is so already is no step");
            string two = t.Name;
            Check(t.Tie(new int[] { 2, 3, 0, 6 }) && Same(t.With(6).ToArray(), 3, 0, 2, 6) && t.Leads.Length == 1 && t.GroupOf(1) == Solid.None, "just these belong together, and the one that led the first leads them all: " + Say(t));
            string one = t.Name;
            Check(t.LetLead(6) && t.With(3)[0] == 6 && t.With(3).Count == 4 && Works(t, t.Name), "another one can lead them: " + Say(t));
            Check(t.Undo() && t.Name == one && t.Undo() && t.Name == two && t.CanUndo && t.CanRedo, "undo goes back one step at a time");
            Check(t.Redo() && t.Name == one && t.Redo() && !t.Redo() && t.With(0)[0] == 6, "and redo forward again");
            int version = t.Version;
            Check(t.Part(new int[] { 0, 3, 2, 6 }) && t.Leads.Length == 0 && t.Name == "A box" && t.Version > version && !t.CanRedo, "taken apart, each corner is alone");
            int back = 0;
            while (t.Undo()) back++;
            Check(back == 5 && t.Name == "A box" && t.Leads.Length == 0, "and all the way back nothing is tied");
        }

        private static void Strange()
        {
            Form cube = Shapes.Make(Shapes.Cube);
            Ties t = Of(cube, Mark + "group 999 1 group 0 -4 x 12345 group 3 group  group 0 0");
            Check(t.Leads.Length == 0 && t.Name == "Plain", "numbers that are not there say nothing: " + Say(t));
            // Two groups that share a corner are one.
            int a = First(t, 0), b = First(t, 1), c = First(t, 2);
            t = Of(cube, Mark + "group " + a + " " + b + " group " + b + " " + c + " ");
            Check(t.Leads.Length == 1 && t.With(2).Count == 3 && t.LeadOf(2) == 0 && Works(t, t.Name) && Works(t, Mark + "group " + a + " " + b + " group " + b + " " + c + " "), "groups that share a corner are one: " + Say(t));

            // The first point of a corner is used by no triangle, and another corner has two points that are a hair apart.
            Vector3[] points = new Vector3[cube.Points.Length + 1];
            cube.Points.CopyTo(points, 1);
            points[0] = cube.Points[cube.Triangles[0]];
            int[] triangles = Array.ConvertAll(cube.Triangles, delegate(int p) { return p + 1; });
            int corner = 1, moved = -1;
            Solid plain = new Solid(null, points, triangles, null, null, null);
            for (int i = 1; i < points.Length; i++) if (plain.CornerOf[i] == corner) moved = i;
            points[moved].x += 0.000001f;
            t = new Ties(points, triangles, "A box", "Plain");
            t.Tie(new int[] { 0, 1 });
            List<int[]> read = Ties.Read(t.Name);
            Check(t.Solid.Corners.Length == 8 && read.Count == 1 && read[0].Length == 3 && read[0][0] == 0 && Array.IndexOf(read[0], moved) > 0, "every point that the old mod sees by itself is named: " + Say(t));
            Check(Works(t, t.Name) && new Ties(points, triangles, t.Name, "Plain").Name == t.Name, "and it is read that way again");
        }

        /// <summary>A floor of 60 x 60 squares, tied together four by four.</summary>
        private static void Large()
        {
            const int n = 60;
            Vector3[] points = new Vector3[(n + 1) * (n + 1)];
            int[] triangles = new int[n * n * 6];
            for (int z = 0, i = 0; z <= n; z++) for (int x = 0; x <= n; x++) points[i++] = new Vector3(x, 0f, z);
            for (int z = 0, i = 0; z < n; z++) for (int x = 0; x < n; x++) { int a = z * (n + 1) + x; foreach (int p in new int[] { a, a + n + 1, a + 1, a + 1, a + n + 1, a + n + 2 }) triangles[i++] = p; }
            Ties t = new Ties(points, triangles, "A floor", "Plain");
            System.Diagnostics.Stopwatch time = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i + 3 < t.Solid.Corners.Length; i += 4) t.Tie(new int[] { i, i + 1, i + 2, i + 3 });
            string name = t.Name;
            long tied = time.ElapsedMilliseconds;
            time = System.Diagnostics.Stopwatch.StartNew();
            Ties again = new Ties(points, triangles, name, "Plain");
            Check(again.Leads.Length == 930 && again.Name == name && Works(t, name), "many corners: " + again.Leads.Length + " groups");
            Check(tied < 1500 && time.ElapsedMilliseconds < 1500, "and they take no time: " + tied + " and " + time.ElapsedMilliseconds + " ms");
            int back = 0;
            while (t.Undo()) back++;
            Check(back == 200, "the last 200 steps can be taken back: " + back);
        }
    }
}
