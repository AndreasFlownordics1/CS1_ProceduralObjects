using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using ColossalFramework.UI;
using CS1ProceduralObjects;
using ICities;
using UnityEngine;

namespace Bench
{
    /// <summary>
    /// Takes shapes out to files and brings them back. What Blender does with them is done here by writing the files again. tests/blender lets
    /// the real one do it.
    /// </summary>
    public class BlenderTest : HandTest
    {
        private const string Pot = "1179245434.Planter (large)_Data", Net = "1368624040.(JP fence) White Net 16m_Data", Tar = "1258123334.R69 Ploppable Asphalt Circle16_Data", Grass = "1258125733.R69 Ploppable Grass Circle16_Data", Marks = "767695469.R69 Big Decal Skid Marks_Data", Tower = "1616850071.Roundabout building 004_Data", Hangar = "1107052193.R69 Airport Hangar_Data";
        private static readonly Vector3 Middle = new Vector3(0f, 60f, 0f);

        private List<StoredObject> Objects { get { return City.Record.Objects; } }
        private byte[] Now { get { return Record.WriteObjects(Objects); } }

        protected override IEnumerator Play()
        {
            Longest = 330f;
            Ground.Height = delegate { return Middle.y; };
            GameCity city = GameCity.Under(Screen);
            MakeGround(Middle);
            Dictionary<string, Packages.Thing> things = new Dictionary<string, Packages.Thing>();
            foreach (string from in new string[] { "Coop-Bird", "Haneda29" }) foreach (Packages.Thing t in new Packages(Land, Setup[3] + "/bin/bench/" + from + ".assets.bin").Things) things[t.Name] = t;
            foreach (string name in new string[] { Pot, Net, Tar, Grass }) city.Prop(name, things[name].Mesh, things[name].Material, false, 1f, 1f);
            city.Prop(Marks, things[Marks].Mesh, things[Marks].Material, true, 1f, 1f);
            foreach (string name in new string[] { Tower, Hangar }) city.House(name, things[name].Mesh, things[name].Material, 14, 8);
            Check(Library.Shapes.StartsWith(Path.GetFullPath("."), StringComparison.OrdinalIgnoreCase), "the player's own folder is not touched");

            yield return Open(new Dictionary<string, byte[]>(), LoadMode.NewGame, "First town");
            Look(Middle + new Vector3(0f, 5f, -11f), Middle + Vector3.up);
            yield return PointAway();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            yield return OutAndBack();
            if (Wants("Trouble")) yield return Trouble();
            if (Wants("Fence")) yield return Fence();
            if (Wants("Decal")) yield return Decal();
            if (Wants("Surface")) yield return Surface();
            if (Wants("Houses")) yield return Houses();
            if (Wants("Several")) yield return Several();
            if (Wants("Many")) yield return Many();
            if (Wants("Off")) yield return Off();
            yield return Leave();
        }

        // What a player and Blender would do

        /// <summary>Shows the two buttons for what is chosen.</summary>
        private IEnumerator Unfold()
        {
            S.Panel.Show(Page.More);
            yield return Frames(3);
            if (Labeled(Text.SendShape) == null) yield return Click(Labeled(Text.InBlender));
            yield return Frames(3);
        }

        private IEnumerator Send()
        {
            yield return Unfold();
            yield return Click(Labeled(Text.SendShape));
            yield return Frames(4);
        }

        private static float F(string number) { return float.Parse(number, CultureInfo.InvariantCulture); }
        private static string F(float number) { return number.ToString("0.000000", CultureInfo.InvariantCulture); }

        /// <summary>Writes a file again as Blender does it, with some corners in other places. They are given in the directions of the thing.</summary>
        private static void Rewrite(string path, Func<string, Vector3, Vector3> to)
        {
            List<string> lines = new List<string>(File.ReadAllLines(path));
            lines[0] = "# Blender 5.2.3";
            string name = "";
            for (int i = 0; i < lines.Count; i++)
            {
                string[] p = lines[i].Split(' ');
                if (p[0] == "o") name = p[1];
                if (p[0] != "v") continue;
                Vector3 v = to(name, new Vector3(-F(p[1]), F(p[2]), F(p[3])));
                lines[i] = "v " + F(-v.x) + " " + F(v.y) + " " + F(v.z);
            }
            File.WriteAllLines(path, lines.ToArray());
        }

        private static List<Wavefront.Body> Read(string path) { using (StreamReader from = new StreamReader(path)) return Wavefront.Read(from); }

        /// <summary>Waits until the file has been read, but not for ever.</summary>
        private IEnumerator Until(Func<bool> done)
        {
            float since = Time.realtimeSinceStartup;
            while (!done() && Time.realtimeSinceStartup < since + 5f) yield return null;
            yield return Frames(4);
        }

        private IEnumerator Undo() { yield return Key(KeyCode.Z, EventModifiers.Control); yield return Frames(3); }

        private static Pixels Picture(string path)
        {
            Texture2D t = new Texture2D(2, 2);
            t.LoadImage(File.ReadAllBytes(path));
            Pixels p = new Pixels { Width = t.width, Height = t.height, Colors = t.GetPixels32() };
            Destroy(t);
            return p;
        }

        private static float Clear(Pixels p) { return Array.FindAll(p.Colors, delegate(Color32 c) { return c.a < 128; }).Length / (float)p.Colors.Length; }

        /// <summary>The small picture of what is chosen, with a green ground behind it so that holes can be seen.</summary>
        private float Seen()
        {
            Pixels p = S.Drawing.Portrait(E.Main, 100);
            return p == null ? 0f : 1f - Clear(p);
        }

        // The parts of the test

        private IEnumerator OutAndBack()
        {
            StoredObject box = Box(Middle, new Vector3(2f, 3f, 2f));
            E.Do(Text.StepColor, delegate(StoredObject o) { o.Color = new float[] { 0.8f, 0.4f, 0.2f, 1f }; });
            E.End();
            yield return Unfold();
            Check(Labeled(Text.SendShape) != null && !Labeled(Text.GetShape).isEnabled, "there is nothing to bring back before something has been taken out");
            yield return Point(Labeled(Text.SendShape));
            yield return Look("1 before");
            byte[] before = Now;
            string step = E.CanUndo;
            yield return Send();
            string file = S.ShapeFile;
            Check(File.Exists(file) && Path.GetFileName(file) == "Box_" + box.Id + "_First_town.obj", "the file is named after the thing and the city: " + Path.GetFileName(file));
            Check(File.Exists(Path.ChangeExtension(file, ".mtl")) && File.Exists(Path.ChangeExtension(file, ".png")), "its picture lies beside it");
            Check(S.Message == string.Format(Text.ShapeWentOut, Path.GetFileName(file)), "the player is told: " + S.Message);
            Check(Same(before, Now) && E.CanUndo == step, "nothing in the city has been changed");
            Check(Labeled(Text.GetShape).isEnabled && Says(Path.GetFileName(file)), "it can be brought back now, and the panel says which file it is");
            Fits("with the page More");
            yield return PointAway();
            yield return Look("2 taken out");
            Pixels paint = Picture(Path.ChangeExtension(file, ".png"));
            Color32 c = paint.Colors[paint.Colors.Length / 2];
            Check(paint.Width >= 512 && c.r > c.g * 1.4f && c.g > c.b * 1.4f && Clear(paint) == 0f, "the picture has the color of the thing: " + paint.Width + " x " + paint.Height + ", " + c);

            // One of the upper corners is pulled up, as in Blender.
            float side = S.Drawing.BoxOf(box).size.x / 2f;
            Rewrite(file, delegate(string name, Vector3 v) { return v.x > 0f && v.y > 1f && v.z > 0f ? v + new Vector3(0.5f, 1f, 0f) : v; });
            yield return Until(delegate { return E.CanUndo == Text.StepShape; });
            Vector3[] now = Points(box);
            Check(Array.FindAll(now, delegate(Vector3 p) { return Near(p, Middle + new Vector3(side + 0.5f, 4f, side), 0.002f); }).Length == 3, "when Blender has written the file, the thing changes by itself");
            Check(Array.FindAll(now, delegate(Vector3 p) { return p.y > 62.9f && p.y < 63.1f; }).Length == 9, "and its other corners stay");
            Check(S.Message == string.Format(Text.ShapeCameBack, Path.GetFileName(file)), "the player is told: " + S.Message);
            yield return Look("3 pulled in Blender");
            yield return Undo();
            Check(Same(before, Now), "it is one step that can be undone");
            yield return Wait(2f);
            Check(Same(before, Now), "the same file is not read twice");

            // While something else is chosen nothing happens. It is read when the thing is chosen again.
            Rewrite(file, delegate(string name, Vector3 v) { return v.y > 1f ? v + Vector3.up : v; });
            E.Choose();
            yield return Wait(2f);
            Check(Same(before, Now), "nothing changes that is not chosen");
            E.Choose(box);
            yield return Until(delegate { return !Same(before, Now); });
            Check(Off(Points(box), delegate(Vector3 p) { return p.y > 62f ? p.y - 65f : p.y < 61f ? p.y - 60f : 0f; }) < 1.01f && Points(box)[4].y > 63.5f, "what was written meanwhile comes when it is chosen again");
            yield return Undo();

            // The button reads it as often as the player wants.
            yield return Unfold();
            yield return Click(Labeled(Text.GetShape));
            yield return Frames(3);
            Check(!Same(before, Now) && E.CanUndo == Text.StepShape, "the button reads the file again");
            yield return Click(Labeled(Text.GetShape));
            yield return Frames(3);
            Check(S.Message == string.Format(Text.ShapeSame, Path.GetFileName(file)), "and says it when nothing is different: " + S.Message);
            yield return Undo();

            // Work in the other program is not thrown away without asking.
            yield return Click(Labeled(Text.SendShape));
            yield return Frames(3);
            Check(Window != null && Button(Text.KeepYes) != null, "it asks before it replaces what another program has written");
            yield return Shoot("4 replace it");
            yield return Click(Button(Text.KeepYes));
            yield return Frames(4);
            using (StreamReader from = new StreamReader(file)) Check(Wavefront.IsUntouched(from), "then the file is ours again");
            yield return Click(Labeled(Text.SendShape));
            yield return Frames(3);
            Check(Window == null, "it does not ask when nobody else has written it");
        }

        private IEnumerator Trouble()
        {
            string file = S.ShapeFile;
            byte[] before = Now;
            string whole = File.ReadAllText(file);
            File.WriteAllText(file, whole.Replace("# Procedural", "# Blender") + "v 1 9 1\nf 1/1/1 2/1/1 9/1/1\n");
            yield return Until(delegate { return S.Message != null && S.Message.StartsWith("It has"); });
            Check(Same(before, Now) && S.Message == string.Format(Text.ShapeOther, 8, 12, 9, 13), "a corner too many is told about: " + S.Message);
            yield return Look("5 a corner too many");
            File.WriteAllText(file, "hello there");
            yield return Until(delegate { return S.Message != null && S.Message.StartsWith("There is no shape"); });
            Check(Same(before, Now) && S.Message == string.Format(Text.ShapeBroken, Path.GetFileName(file)), "so is a file with something else in it: " + S.Message);
            // While the other program is still writing it.
            using (FileStream held = new FileStream(file, FileMode.Create, FileAccess.Write, FileShare.Read))
            {
                byte[] half = System.Text.Encoding.UTF8.GetBytes(whole.Replace("# Procedural", "# Blender").Replace("v -1 3 1", "v -1 5 1"));
                held.Write(half, 0, half.Length / 2);
                held.Flush();
                yield return Wait(2.5f);
                Check(Same(before, Now), "a file that is only half written is left alone");
                held.Write(half, half.Length / 2, half.Length - half.Length / 2);
            }
            yield return Until(delegate { return !Same(before, Now); });
            Check(!Same(before, Now), "and read when it is done");
            yield return Undo();
            File.Delete(file);
            yield return Wait(1.5f);
            S.Panel.Refresh();
            yield return Frames(3);
            Check(!Labeled(Text.GetShape).isEnabled && Same(before, Now), "nothing happens when the file is deleted");
            yield return Clear();
        }

        private IEnumerator Fence()
        {
            Look(Middle + new Vector3(-3f, 4f, -13f), Middle + 2f * Vector3.up);
            StoredObject net = Put(Net, false, Middle, Quaternion.Euler(0f, 90f, 0f));
            yield return Send();
            string file = S.ShapeFile;
            Pixels p = Picture(Path.ChangeExtension(file, ".png"));
            Check(Clear(p) > 0.05f && File.ReadAllText(Path.ChangeExtension(file, ".mtl")).Contains("map_d "), "the picture of a net is clear where its holes are: " + (100f * Clear(p)).ToString("0") + " % of " + p.Width + " x " + p.Height);
            Check(Seen() > 0.02f, "there is something left of it in the small picture");
            yield return PointAway();
            yield return Look("6 a net");
            StoredObject was = net.Copy();
            Rewrite(file, delegate(string name, Vector3 v) { return v.y > 1f ? new Vector3(v.x, v.y * 1.5f, v.z) : v; });
            yield return Until(delegate { return net.Points != was.Points; });
            Check(net.Points != null && net.Form == StoredObject.OwnForm, "a net can be made higher in Blender");
            yield return Look("7 a higher net");
            yield return Clear();
        }

        private IEnumerator Decal()
        {
            Look(Middle + new Vector3(0f, 14f, -14f), Middle);
            StoredObject marks = Put(Marks, false, Middle, Quaternion.Euler(0f, 30f, 0f));
            yield return Send();
            string file = S.ShapeFile;
            List<Wavefront.Body> all = Read(file);
            bool up = true;
            foreach (int[] f in all[0].Faces) up &= Vector3.Cross(all[0].Corners[f[1]] - all[0].Corners[f[0]], all[0].Corners[f[2]] - all[0].Corners[f[0]]).y < 0f;
            Check(all.Count == 1 && all[0].Corners.Count == 4 && all[0].Faces.Count == 2, "a mark on the ground is one flat square: " + all[0].Corners.Count + " and " + all[0].Faces.Count);
            Check(up, "it faces up");
            Pixels p = Picture(Path.ChangeExtension(file, ".png"));
            Check(Clear(p) > 0.3f, "its picture is clear where nothing is painted: " + (100f * Clear(p)).ToString("0") + " %");
            yield return PointAway();
            yield return Look("8 marks on the ground");
            Vector3 far = all[0].Corners[0], near = -all[0].Corners[0];
            float[] was = marks.Points;
            Rewrite(file, delegate(string name, Vector3 v) { return Near(v, far, 0.01f) ? v * 0.5f : v; });
            yield return Until(delegate { return marks.Points != was; });
            Vector3 to = Editor.At(marks) + Editor.Facing(marks) * (far * 0.5f), from = Editor.At(marks) + Editor.Facing(marks) * near;
            Check(Array.Exists(Points(marks), delegate(Vector3 v) { return Near(Flat(v), Flat(to), 0.01f); }) && Array.Exists(Points(marks), delegate(Vector3 v) { return Near(Flat(v), Flat(from), 0.01f); }), "one of its corners can be pulled in");
            yield return Look("9 a corner of it pulled in");
            yield return Clear();
        }

        private static Vector3 Flat(Vector3 v) { return new Vector3(v.x, 0f, v.z); }

        private IEnumerator Surface()
        {
            StoredObject tar = Put(Tar, false, Middle + 0.05f * Vector3.up, Quaternion.Euler(0f, 200f, 0f));
            E.Do(Text.StepColor, delegate(StoredObject o) { o.Color = new float[] { 0.5f, 0.5f, 0.55f, 1f }; });
            E.End();
            yield return Send();
            string file = S.ShapeFile;
            List<Wavefront.Body> all = Read(file);
            Vector3[] city = Points(tar);
            bool same = true;
            foreach (Vector3 c in all[0].Corners) { Vector3 at = Editor.At(tar) + Editor.Facing(tar) * c; same &= Array.Exists(city, delegate(Vector3 v) { return Near(v, at, 0.002f); }); }
            Check(same && all[0].Corners.Count >= 28, "a surface goes out as it is seen: " + all[0].Corners.Count + " corners");
            yield return PointAway();
            yield return Look("10 asphalt");
            float[] was = tar.Points;
            Rewrite(file, delegate(string name, Vector3 v) { return v.x > 0f ? new Vector3(v.x * 1.5f, v.y, v.z) : v; });
            yield return Until(delegate { return tar.Points != was; });
            Vector3[] now = Points(tar);
            Quaternion back = Quaternion.Inverse(Editor.Facing(tar));
            float left = 0f, right = 0f, most = 0f;
            foreach (Vector3 v in now) { Vector3 own = back * (v - Editor.At(tar)); left = Mathf.Min(left, own.x); right = Mathf.Max(right, own.x); most = Mathf.Max(most, Mathf.Abs(own.z)); }
            Check(Mathf.Abs(right + 1.5f * left) < 0.02f && Mathf.Abs(most + left) < 0.1f, "a circle that was pulled to one side in Blender is just that in the city: " + left + " to " + right + ", " + most);
            yield return Look("11 asphalt pulled to one side");
            yield return Clear();

            // The grass of the ground shows through this one. That is no hole.
            Put(Grass, false, Middle + 0.05f * Vector3.up, Quaternion.identity);
            yield return Send();
            Check(Clear(Picture(Path.ChangeExtension(S.ShapeFile, ".png"))) == 0f && Seen() > 0.2f, "there are no holes in grass");
            yield return Clear();
        }

        private IEnumerator Houses()
        {
            foreach (string name in new string[] { Tower, Hangar })
            {
                bool tower = name == Tower;
                Look(Middle + (tower ? new Vector3(-20f, 25f, -45f) : new Vector3(-50f, 50f, -110f)), Middle + 8f * Vector3.up);
                StoredObject house = Put(name, true, Middle, Quaternion.Euler(0f, 160f, 0f));
                yield return Unfold();
                float since = Time.realtimeSinceStartup;
                S.TakeShapeOut();
                float took = (Time.realtimeSinceStartup - since) * 1000f;
                yield return Frames(4);
                string file = S.ShapeFile;
                List<Wavefront.Body> all = Read(file);
                Note(name + ": " + all[0].Corners.Count + " corners and " + all[0].Faces.Count + " triangles in " + took.ToString("0") + " ms, " + new FileInfo(file).Length / 1024 + " KB");
                Check(took < 400f, "a large building is written at once");
                yield return PointAway();
                yield return Look(tower ? "12 a building" : "14 a hangar");
                byte[] before = Now;
                since = Time.realtimeSinceStartup;
                S.BringShapeBack();
                took = (Time.realtimeSinceStartup - since) * 1000f;
                Check(Same(before, Now) && S.Message == string.Format(Text.ShapeSame, Path.GetFileName(file)), "it is the same when nobody has changed it");
                Check(took < 400f, "and it is read at once: " + took.ToString("0") + " ms");
                Rewrite(file, delegate(string n, Vector3 v) { return new Vector3(v.x, v.y * 2f, v.z); });
                yield return Until(delegate { return !Same(before, Now); });
                Check(house.Points != null && Mathf.Abs(S.Drawing.BoxOf(house).size.y - 2f * S.Drawing.AssetOf(house).Mesh.bounds.size.y) < 0.02f, "it can be twice as high: " + S.Drawing.BoxOf(house).size.y);
                yield return Look(tower ? "13 twice as high" : "15 a high hangar");
                yield return Clear();
            }
        }

        private IEnumerator Several()
        {
            Look(Middle + new Vector3(0f, 6f, -12f), Middle + Vector3.up);
            StoredObject pot = Put(Pot, false, Middle + new Vector3(3f, 0f, 1f), Quaternion.Euler(0f, 40f, 0f)), box = Box(Middle, new Vector3(1f, 2f, 1f)), net = Put(Net, false, Middle + new Vector3(0f, 0f, 3f), Quaternion.Euler(0f, 90f, 0f));
            E.Choose(new List<StoredObject> { net, box, pot });
            S.MakeGroup();
            yield return Send();
            string file = S.ShapeFile;
            List<Wavefront.Body> all = Read(file);
            Check(all.Count == 3 && Path.GetFileName(file).Contains("_and_2_more_"), "several things go in one file: " + Path.GetFileName(file));
            Check(File.Exists(Path.Combine(Library.Shapes, Path.GetFileNameWithoutExtension(file) + "_3.png")), "each has its own picture");
            // The one that leads the group stands in the middle of the file, and the file goes along its heading.
            StoredObject lead = E.Chosen[0].Group == StoredObject.Root ? E.Chosen[0] : E.Chosen[1].Group == StoredObject.Root ? E.Chosen[1] : E.Chosen[2];
            Quaternion heading = Studio.Heading(Editor.Facing(lead));
            bool same = true;
            foreach (StoredObject o in new StoredObject[] { pot, box, net })
            {
                Vector3[] city = Points(o);
                Wavefront.Body b = all.Find(delegate(Wavefront.Body one) { return one.Name.StartsWith(o.Id + "_"); });
                foreach (Vector3 c in b.Corners) { Vector3 at = Editor.At(lead) + heading * c; same &= Array.Exists(city, delegate(Vector3 v) { return Near(v, at, 0.002f); }); }
            }
            Check(same, "they stand together in the file as they do in the city");
            yield return PointAway();
            yield return Look("16 several things");
            byte[] others = Record.WriteObjects(new List<StoredObject> { pot, net });
            Vector3[] was = Points(box);
            Rewrite(file, delegate(string name, Vector3 v) { return name.StartsWith(box.Id + "_") ? v + new Vector3(0f, 1.5f, 0f) : v; });
            yield return Until(delegate { return Points(box)[0] != was[0]; });
            Vector3[] now = Points(box);
            float off = 0f;
            for (int i = 0; i < now.Length; i++) off = Mathf.Max(off, Vector3.Distance(now[i], was[i] + new Vector3(0f, 1.5f, 0f)));
            Check(off < 0.002f && Same(others, Record.WriteObjects(new List<StoredObject> { pot, net })), "only the one that was moved in Blender is changed, " + Say(off));
            yield return Look("17 one of them lifted");
            yield return Clear();
        }

        private IEnumerator Many()
        {
            Look(Middle + new Vector3(0f, 40f, -60f), Middle);
            List<StoredObject> all = new List<StoredObject>();
            Asset pot = S.Drawing.Catalog.Find(Pot, false);
            for (int i = 0; i < 1000; i++) all.Add(Standing.Make(Mod.Settings, pot, Middle + new Vector3(3f * (i % 40) - 60f, 0f, 3f * (i / 40) - 35f), Quaternion.Euler(0f, 7f * i, 0f), 1f, Color.white));
            E.Put(Text.StepMake, all, null);
            yield return Frames(5);
            int points = 0;
            foreach (StoredObject o in all) points += S.Drawing.FormOf(o).Points.Length;
            float since = Time.realtimeSinceStartup;
            S.TakeShapeOut();
            Note("1,000 things with " + points + " points written in " + ((Time.realtimeSinceStartup - since) * 1000f).ToString("0") + " ms, " + new FileInfo(S.ShapeFile).Length / 1024 + " KB");
            since = Time.realtimeSinceStartup;
            S.BringShapeBack();
            Note("and read in " + ((Time.realtimeSinceStartup - since) * 1000f).ToString("0") + " ms");
            Check(S.Message == string.Format(Text.ShapeSame, Path.GetFileName(S.ShapeFile)), "nothing is different in a thousand things: " + S.Message);
            yield return Unfold();
            yield return Look("18 a thousand things");
            yield return Quiet();
            Check(Costs(S.Tick) < 1f, "looking at the panel makes no new memory: " + Costs(S.Tick));
            yield return Clear();
        }

        private IEnumerator Off()
        {
            Box(Middle, new Vector3(1f, 2f, 1f));
            Mod.Change(delegate(CS1ProceduralObjects.Settings s) { s.Turn(Function.Blender, false); });
            yield return Frames(4);
            S.Panel.Show(Page.More);
            yield return Frames(4);
            Check(Labeled(Text.InBlender) == null, "it can be turned off");
            Mod.Change(delegate(CS1ProceduralObjects.Settings s) { s.Turn(Function.Blender, true); });
            yield return Frames(4);
            S.Panel.Show(Page.More);
            yield return Frames(4);
            Check(Labeled(Text.InBlender) != null, "and on again");
            yield return Clear();
        }
    }
}
