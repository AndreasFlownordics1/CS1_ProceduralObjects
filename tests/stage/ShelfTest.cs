using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using ColossalFramework.UI;
using CS1ProceduralObjects;
using ICities;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Movement = CS1ProceduralObjects.Movement;

namespace Bench
{
    /// <summary>Keeps things for other cities, and takes them from the list in the panel.</summary>
    public class ShelfTest : HandTest
    {
        private const string Pot = "1179245434.Planter (large)_Data", Grass = "1258125733.R69 Ploppable Grass Circle16_Data", Marks = "767695469.R69 Big Decal Skid Marks_Data", Hangar = "1107052193.R69 Airport Hangar_Data";
        private const string Corner = "Flower corner";
        private static readonly Vector3 Middle = new Vector3(0f, 60f, 0f), Other = new Vector3(40f, 60f, 10f);
        private PropInfo _planter;
        private CameraController _flight;
        /// <summary>What was kept first, as it stood in the first city.</summary>
        private List<StoredObject> _corner;

        private List<StoredObject> Objects { get { return City.Record.Objects; } }
        private byte[] Now { get { return Record.WriteObjects(Objects); } }
        private static Kept K(string name) { return Mod.Studio.Shelf.All.Find(delegate(Kept k) { return k.Name == name; }); }

        protected override IEnumerator Play()
        {
            Longest = 330f;
            Ground.Height = delegate { return Middle.y; };
            GameCity city = GameCity.Under(Screen);
            MakeGround(Middle);
            Dictionary<string, Packages.Thing> things = new Dictionary<string, Packages.Thing>();
            foreach (string from in new string[] { "Coop-Bird", "Haneda29" }) foreach (Packages.Thing t in new Packages(Land, Setup[3] + "/bin/bench/" + from + ".assets.bin").Things) things[t.Name] = t;
            _planter = city.Prop(Pot, things[Pot].Mesh, things[Pot].Material, false, 1f, 1f, new Color(0.9f, 0.3f, 0.2f), new Color(0.9f, 0.3f, 0.2f), new Color(0.9f, 0.3f, 0.2f), new Color(0.9f, 0.3f, 0.2f));
            city.Prop(Grass, things[Grass].Mesh, things[Grass].Material, false, 1f, 1f);
            city.Prop(Marks, things[Marks].Mesh, things[Marks].Material, true, 1f, 1f);
            city.House(Hangar, things[Hangar].Mesh, things[Hangar].Material, 14, 8);
            // Only what the mod writes in it is looked at, so it never wakes up.
            GameObject asleep = new GameObject("Flight");
            asleep.SetActive(false);
            _flight = asleep.AddComponent<CameraController>();
            typeof(ToolsModifierControl).GetField("m_CameraController", Hidden).SetValue(null, _flight);
            Check(Library.Things.StartsWith(Path.GetFullPath("."), StringComparison.OrdinalIgnoreCase), "the player's own folder is not touched");

            yield return Open(new Dictionary<string, byte[]>(), LoadMode.NewGame, "First town");
            Look(Middle + new Vector3(0f, 7f, -14f), Middle);
            yield return PointAway();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            yield return Empty();
            yield return Keep();
            yield return Fetch();
            yield return Hanging();
            if (Wants("Names")) yield return Names();
            if (Wants("Instead")) yield return Instead();
            if (Wants("City")) yield return InOtherCity();
            if (Wants("Workshop")) yield return FromWorkshop();
            if (Wants("Lacking")) yield return Lacking();
            if (Wants("Many")) yield return Many();
            if (Wants("Large")) yield return Large();
            yield return Leave();
        }

        // Finding things on the panel

        private IEnumerator Until(Func<bool> done)
        {
            float since = Time.realtimeSinceStartup;
            while (!done() && Time.realtimeSinceStartup < since + 10f) yield return null;
            yield return Frames(4);
        }

        /// <summary>Lets go of everything and folds the list out.</summary>
        private IEnumerator Shelf()
        {
            E.Choose();
            yield return Frames(3);
            if (Labeled(Text.ThingsFolder) == null) yield return Click(Labeled(Text.MyThings));
            yield return Until(delegate { return S.Shelf.IsReady && S.Shelf.All.TrueForAll(delegate(Kept k) { return k.IsRead || Labeled(k.Name) == null; }); });
        }

        /// <summary>The button with three dots in the line of a thing.</summary>
        private UIComponent More(string name)
        {
            UIComponent row = Labeled(name);
            while (row != null && !(row is UIButton)) row = row.parent;
            if (row == null) return null;
            float at = row.relativePosition.y + row.height / 2f;
            return Find<UIButton>(row.parent, delegate(UIButton b) { return b.normalFgSprite == UiKit.OthersIcon && Mathf.Abs(b.relativePosition.y + b.height / 2f - at) < 3f; });
        }

        /// <summary>Shows what else can be done with a thing, if that is not there already.</summary>
        private IEnumerator Choices(string name)
        {
            Kept shown = (Kept)typeof(CS1ProceduralObjects.Panel).GetField("_kept", Hidden).GetValue(S.Panel);
            if (shown == null || shown.Name != name || Labeled(Text.Rename) == null && Labeled(Text.ItsPage) == null) yield return Click(More(name));
            yield return Frames(3);
        }

        private IEnumerator Undo() { yield return Key(KeyCode.Z, EventModifiers.Control); yield return Frames(2); }

        private static bool HasPicture(Kept k)
        {
            if (k == null || k.Picture == null) return false;
            int seen = 0;
            foreach (Color32 c in k.Picture.Colors) if (c.a > 128) seen++;
            return seen > k.Picture.Colors.Length / 20;
        }

        /// <summary>How far some objects are from being the same as others that have been moved as one. Something large when anything else is different.</summary>
        private float Different(IList<StoredObject> a, IList<StoredObject> b)
        {
            if (a.Count != b.Count) return 1000f;
            float most = 0f;
            Vector3 move = Editor.At(b[0]) - Editor.At(a[0]);
            for (int i = 0; i < a.Count; i++)
            {
                StoredObject x = a[i], y = b[i];
                if (x.Asset != y.Asset || x.Id == y.Id || x.Picture != y.Picture || x.InGroup != y.InGroup || (x.Group == StoredObject.Root) != (y.Group == StoredObject.Root) || (x.Points == null) != (y.Points == null)) return 1000f;
                if ((x.Fields == null ? 0 : x.Fields.Count) != (y.Fields == null ? 0 : y.Fields.Count) || x.Modules.Count != y.Modules.Count) return 1000f;
                for (int k = 0; x.Fields != null && k < x.Fields.Count; k++) if (x.Fields[k].Text != y.Fields[k].Text || x.Fields[k].X != y.Fields[k].X) return 1000f;
                for (int k = 0; x.Color != null && k < x.Color.Length; k++) most = Mathf.Max(most, Mathf.Abs(x.Color[k] - y.Color[k]));
                for (int k = 0; x.Points != null && k < x.Points.Length; k++) most = Mathf.Max(most, Mathf.Abs(x.Points[k] - y.Points[k]));
                most = Mathf.Max(most, Vector3.Distance(Editor.At(x) + move, Editor.At(y)));
                for (int k = 0; k < 4; k++) most = Mathf.Max(most, Mathf.Abs(x.Rotation[k] - y.Rotation[k]));
            }
            return most;
        }

        // The parts of the test

        private IEnumerator Empty()
        {
            Check(Labeled(Text.MyThings) != null, "there is a line for the player's things");
            yield return Shelf();
            yield return PointAway();
            Check(Labeled(Text.ThingsFolder) != null && Labeled(Text.LookAgain) != null && Labeled(Text.Measure) == null, "it folds out, and what comes after it makes room");
            Check(Find<UILabel>(Root, delegate(UILabel l) { return l.text.StartsWith("There is nothing here yet"); }) != null, "it tells how to keep something");
            yield return Look("1 nothing yet");
        }

        private void Paint(StoredObject o, float r, float g, float b)
        {
            E.Choose(o);
            E.Do(Text.StepColor, delegate(StoredObject x) { x.Color = new float[] { r, g, b, 1f }; });
            E.End();
        }

        private IEnumerator Keep()
        {
            StoredObject grass = Put(Grass, false, Middle + new Vector3(0f, 0.05f, 0f), Quaternion.identity), box = Box(Middle + new Vector3(2.6f, 0.05f, 0.5f), new Vector3(1f, 1.6f, 1f));
            Paint(box, 0.2f, 0.45f, 0.75f);
            S.Make(Kind.Sign);
            S.Pen.Write("TULIPS");
            S.Pen.Wrote();
            StoredObject sign = E.Main;
            E.Do(Text.StepMove, delegate(StoredObject o) { o.Position = new float[] { Middle.x - 2.4f, Middle.y + 1.3f, Middle.z }; });
            E.End();
            StoredObject pot = Put(Pot, false, Middle + new Vector3(0f, 0.05f, 0f), Quaternion.Euler(0f, 20f, 0f));
            E.Choose(new List<StoredObject> { grass, box, sign, pot });
            S.MakeGroup();
            yield return Frames(3);
            byte[] before = Now;
            string step = E.CanUndo;
            S.Panel.Show(Page.More);
            yield return Frames(3);
            Check(Labeled(Text.KeepThis) != null, "there is a button that keeps it");
            yield return Click(Labeled(Text.KeepThis));
            UITextField field = UIView.activeComponent as UITextField;
            Check(field != null && field.text == "Planter (large)", "it suggests the name of the one that leads the group: " + (field == null ? "no field" : field.text));
            yield return Look("2 a name for it");
            Fits("with the page More");
            field.text = Corner;
            yield return Key(KeyCode.Return);
            yield return Frames(3);
            Check(S.Message != null && S.Message.StartsWith("Kept as " + Corner), "the player is told where it is: " + S.Message);
            yield return Look("3 kept");
            Check(File.Exists(Path.Combine(Library.Things, Corner + ".pobj")), "there is a file with its name");
            Check(Same(before, Now) && E.CanUndo == step, "nothing in the city has been changed");
            _corner = new List<StoredObject>();
            foreach (StoredObject o in E.Chosen) _corner.Add(o.Copy());

            yield return Shelf();
            yield return Until(delegate { return HasPicture(K(Corner)); });
            Kept k = K(Corner);
            Check(k != null && k.IsRead && k.Count == 4 && k.HasPlaces && !k.Stays && k.Leader == Pot && k.Missing.Things.Count == 0, "it is on the list, and nothing is missing for it");
            Check(HasPicture(k), "with a small picture of it");
            Check(Labeled(Corner) != null && Says(MissingList.Objects(4)), "the line says what it is: " + MissingList.Objects(4));
            yield return PointAway();
            yield return Look("4 on the list");
            Fits("with the list");
        }

        private IEnumerator Fetch()
        {
            Look(Other + new Vector3(0f, 7f, -14f), Other);
            Vector3 looked = Land.Camera.transform.position + Land.Camera.transform.forward * ((Land.Camera.transform.position.y - Middle.y) / -Land.Camera.transform.forward.y);
            int objects = Objects.Count;
            yield return Click(Labeled(Corner));
            yield return Frames(3);
            Check(Objects.Count == objects + 4 && E.Chosen.Count == 4 && S.IsOneGroup && S.Panel.Page == Page.Move, "a click puts it in the city, chosen and ready to be moved: " + (Objects.Count - objects) + " new");
            Check(E.CanUndo == Text.StepFetch, "that is one step");
            float off = Different(_corner, new List<StoredObject>(E.Chosen));
            Check(off < 0.001f, "it is the same as in its own place: " + off);
            Check(Near(new Vector3(S.Foot.x, 0f, S.Foot.z), new Vector3(looked.x, 0f, looked.z), 0.05f) && Mathf.Abs(S.Foot.y - Middle.y) < 0.06f, "it stands where the player looks: " + S.Foot + ", " + looked);
            yield return PointAway();
            yield return Look("5 in another place");
            yield return Undo();
            Check(Objects.Count == objects, "one step back takes all of it away");
            yield return Key(KeyCode.Y, EventModifiers.Control);
            yield return Frames(2);
            Check(Objects.Count == objects + 4, "and one forth brings it back");
            yield return Undo();
        }

        /// <summary>Something that moves, high above the ground.</summary>
        private IEnumerator Hanging()
        {
            StoredObject box = Box(Middle + new Vector3(0f, 3f, 5f), new Vector3(2f, 0.5f, 2f));
            Paint(box, 0.9f, 0.7f, 0.2f);
            S.SetMovement(1);
            S.ChangeMovement(-1, delegate(StoredObject o, Movement m) { m.B = m.A + new Vector3(0f, 4f, 0f); });
            E.End();
            Movement was = Movement.Of(box);
            float foot = S.Foot.y;
            S.Keep("Lift");
            Check(was != null && S.Message.StartsWith("Kept as Lift"), "something that moves is kept: " + S.Message);
            // Its place in the city it comes from does not count any more.
            E.Do(Text.StepMove, delegate(StoredObject o) { o.Position = new float[] { o.Position[0], o.Position[1], o.Position[2] + 20f }; });
            E.End();
            yield return Shelf();
            yield return Click(Labeled("Lift"));
            yield return Frames(3);
            Movement now = Movement.Of(E.Main);
            Check(E.Main != box && Mathf.Abs(S.Foot.y - foot) < 0.01f && foot > Middle.y + 2.9f, "it hangs as high in its new place: " + (S.Foot.y - Middle.y) + " m");
            Check(now != null && now.On && Near(now.A, was.A, 0.001f) && Near(now.B, was.B, 0.001f) && now.There == was.There, "and moves the same way there: " + (now == null ? "not at all" : now.A + " to " + now.B + ", before " + was.A + " to " + was.B));
            yield return Undo();
            E.Choose(box);
            E.Delete(Text.StepDelete, null);
            // One that lies on the ground, and is painted there.
            StoredObject marks = Put(Marks, false, Middle + new Vector3(0f, 0f, -4f), Quaternion.Euler(0f, 60f, 0f));
            S.Keep("Skid marks");
            yield return Shelf();
            yield return Until(delegate { return HasPicture(K("Skid marks")); });
            yield return Click(Labeled("Skid marks"));
            yield return Frames(3);
            Check(E.Main != marks && E.Main.Asset == Marks && E.Main.Position[1] == marks.Position[1] && Different(new List<StoredObject> { marks }, new List<StoredObject> { E.Main }) < 0.001f, "a decal lies as low as before: " + E.Main.Position[1] + ", " + marks.Position[1]);
            yield return Undo();
            E.Choose(marks);
            E.Delete(Text.StepDelete, null);
            yield return Shelf();
            Check(S.Shelf.All.Count == 3, "three things have been kept");
        }

        private IEnumerator Names()
        {
            yield return Choices(Corner);
            yield return PointAway();
            Check(Labeled(Text.WhereItStood) != null && Labeled(Text.Rename) != null && Labeled(Text.DeleteKept) != null, "its other choices are below the list");
            yield return Look("6 other choices");
            Fits("with the other choices");
            yield return Point(Labeled(string.Format(Text.InPlaceOf, "Planter (large)")));
            yield return Look("7 the help for one of them");

            yield return Click(Labeled(Text.Rename));
            UITextField field = UIView.activeComponent as UITextField;
            Check(field != null && field.text == Corner, "its name can be written over");
            yield return Look("8 another name");
            field.text = "Tulips";
            yield return Key(KeyCode.Return);
            yield return Until(delegate { return K("Tulips") != null && Labeled("Tulips") != null; });
            Check(K(Corner) == null && Labeled("Tulips") != null && File.Exists(Path.Combine(Library.Things, "Tulips.pobj")) && !File.Exists(Path.Combine(Library.Things, Corner + ".pobj")), "it has another name, and so has its file");
            Check(HasPicture(K("Tulips")) && K("Tulips").Count == 4, "what was known about it is still known");

            // Something else with the same name.
            StoredObject box = Box(Middle + new Vector3(6f, 0f, 0f), new Vector3(1f, 1f, 1f));
            foreach (bool replace in new bool[] { false, true })
            {
                E.Choose(box);
                S.Panel.Show(Page.More);
                yield return Frames(3);
                yield return Click(Labeled(Text.KeepThis));
                field = UIView.activeComponent as UITextField;
                field.text = "tulips";
                yield return Key(KeyCode.Return);
                yield return Frames(3);
                Check(Window != null && Button(Text.KeepYes) != null, "a name that is taken is asked about");
                if (replace) yield return Shoot("9 the name is taken");
                if (replace) yield return Click(Button(Text.KeepYes));
                else yield return Key(KeyCode.Escape);
                yield return Frames(3);
                yield return Shelf();
                Kept k = S.Shelf.Named("Tulips");
                yield return Until(delegate { return S.Shelf.Named("Tulips").IsRead; });
                k = S.Shelf.Named("Tulips");
                Check(S.Shelf.All.Count == 3 && k.Count == (replace ? 1 : 4), replace ? "then it takes the place of the old one: " + k.Count : "the old one stays when the player does not want that: " + k.Count);
            }

            yield return Choices("tulips");
            yield return Click(Labeled(Text.DeleteKept));
            yield return Frames(3);
            Check(Window != null && Button(Text.DeleteYes) != null, "the player is asked before it is deleted");
            yield return Shoot("10 delete it");
            yield return Click(Button(Text.DeleteYes));
            yield return Until(delegate { return S.Shelf.Named("Tulips") == null; });
            Check(S.Shelf.Named("Tulips") == null && Labeled("tulips") == null && Directory.GetFiles(Library.Things).Length == 2, "then it is gone, and its file too: " + Directory.GetFiles(Library.Things).Length + " left");
            // The first one once more, for what comes after this.
            E.Choose(Objects.FindAll(delegate(StoredObject o) { return _corner.Exists(delegate(StoredObject c) { return c.Id == o.Id; }); }));
            S.Keep(Corner);
            E.Choose(box);
            E.Delete(Text.StepDelete, null);
            yield return Shelf();
        }

        /// <summary>The prop in the hand of the game's tool becomes something that was kept.</summary>
        private IEnumerator Instead()
        {
            yield return Shelf();
            string words = string.Format(Text.InPlaceOf, "Planter (large)");
            yield return Choices(Corner);
            yield return Click(Labeled(words));
            yield return Until(delegate { return K(Corner).Instead == Pot; });
            Check(K(Corner).Instead == Pot && HasPicture(K(Corner)), "it can be used each time there is a planter in the hand");
            yield return Look("11 in place of a planter");
            for (int again = 0; again < 2; again++)
            {
                Look(Middle + new Vector3(12f, 12f, -22f), Middle + new Vector3(12f, 0f, 0f));
                if (S.IsOpen) yield return Hold(KeyCode.LeftControl, KeyCode.P);
                int objects = Objects.Count;
                PropTool props = ToolsModifierControl.SetTool<PropTool>();
                props.m_prefab = _planter;
                props.m_mode = PropTool.Mode.Single;
                props.m_angle = 130f;
                Vector3 at = Middle + new Vector3(14f, 0f, -4f);
                yield return PointAt(at);
                yield return Hold(KeyCode.LeftControl, KeyCode.P);
                yield return Frames(3);
                StoredObject pot = new List<StoredObject>(E.Chosen).Find(delegate(StoredObject o) { return o.Asset == Pot; });
                bool instead = again == 0;
                Check(S.IsOpen && Objects.Count == objects + (instead ? 4 : 1), (instead ? "the whole corner is made of it: " : "without that it is only a planter again: ") + (Objects.Count - objects) + " new");
                Check(pot != null && Near(Editor.At(pot), at, 0.3f) && Quaternion.Angle(Editor.Facing(pot), Quaternion.AngleAxis(130f, Vector3.down)) < 0.1f, "the planter stands and faces as it did in the hand: " + (pot == null ? "none" : Editor.At(pot) + ", " + Editor.Facing(pot).eulerAngles));
                yield return PointAway();
                yield return Look(instead ? "12 made of the planter in the hand" : "13 only a planter");
                yield return Undo();
                yield return Shelf();
                if (!instead) break;
                yield return Choices(Corner);
                yield return Click(Labeled(words));
                yield return Until(delegate { return K(Corner).Instead == null; });
            }
        }

        private IEnumerator InOtherCity()
        {
            if (S.IsOpen) yield return Hold(KeyCode.LeftControl, KeyCode.P);
            yield return Leave();
            yield return Open(new Dictionary<string, byte[]>(), LoadMode.NewGame, "Second town");
            Look(Other + new Vector3(0f, 7f, -14f), Other);
            yield return PointAway();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            yield return Shelf();
            Stopwatch time = Stopwatch.StartNew();
            yield return Until(delegate { return HasPicture(K(Corner)); });
            Check(Objects.Count == 0 && HasPicture(K(Corner)), "it is there in another city too, with its picture after " + time.ElapsedMilliseconds + " ms");
            yield return PointAway();
            yield return Look("14 in another city");
            yield return Choices(Corner);
            yield return Click(Labeled(Text.WhereItStood));
            yield return Frames(3);
            List<StoredObject> now = new List<StoredObject>(E.Chosen);
            bool same = now.Count == _corner.Count;
            for (int i = 0; same && i < now.Count; i++) same = Vector3.Distance(Editor.At(now[i]), Editor.At(_corner[i])) == 0f && Editor.Facing(now[i]) == Editor.Facing(_corner[i]);
            Check(same, "it stands exactly where it stood in the first one");
            Check(Near(_flight.m_targetPosition, Handles.All.Middle, 0.01f) && _flight.m_targetSize >= 80f, "and the camera goes there: " + _flight.m_targetPosition + ", " + _flight.m_targetSize);
            Look(Middle + new Vector3(0f, 7f, -14f), Middle);
            yield return PointAway();
            yield return Look("15 where it stood");
            Dictionary<string, byte[]> stored = SimulationManager.instance.m_serializableDataStorage;
            byte[] before = Now;
            yield return Save();
            yield return Leave();
            yield return Open(stored, LoadMode.LoadGame, "Second town");
            Check(Objects.Count == 4 && Same(before, Now), "a saved city has it like everything else");
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
        }

        private IEnumerator FromWorkshop()
        {
            string package = Path.GetFullPath("Data/255710/2618000001");
            Directory.CreateDirectory(package);
            Parcel art = new Parcel { Name = "Art by somebody", HasPlaces = true, Stays = true };
            StoredObject part = _corner[1].Copy();
            part.InGroup = false;
            part.Group = 0;
            part.Position = new float[] { 25f, 60f, -3f };
            art.Objects.Add(part);
            StringWriter text = new StringWriter();
            art.Write(text, delegate { return false; });
            File.WriteAllText(Path.Combine(package, "Art.pobj"), text.ToString());
            typeof(Library).GetField("_index", Hidden).SetValue(null, new PictureIndex(new string[] { Library.Textures }, Library.FontFiles, new string[] { package }));
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            yield return Shelf();
            yield return Until(delegate { return HasPicture(K("Art by somebody")); });
            Kept k = K("Art by somebody");
            Check(k != null && !k.IsOwn && k.Package == 2618000001 && k.Stays && S.Shelf.All[S.Shelf.All.Count - 1] == k, "what came with a package is the last on the list");
            Check(Says(MissingList.Objects(1) + ", " + Text.CameWith), "and says where it is from");
            yield return Choices(k.Name);
            yield return PointAway();
            Check(Labeled(Text.WhereILook) != null && Labeled(Text.ItsPage) != null && Labeled(Text.Rename) == null && Labeled(Text.DeleteKept) == null, "it cannot be renamed or deleted, but its page can be opened");
            yield return Look("16 from the Workshop");
            yield return Click(Labeled(k.Name));
            yield return Frames(3);
            Check(E.Main != null && Editor.At(E.Main) == new Vector3(25f, 60f, -3f), "a click puts it where its maker wants it");
            yield return Undo();
            Look(Middle + new Vector3(0f, 7f, -14f), Middle);
            yield return Shelf();
            yield return Choices(k.Name);
            yield return Click(Labeled(Text.WhereILook));
            yield return Frames(3);
            Check(E.Main != null && Near(S.Foot, Middle, 0.3f), "but it can stand where the player looks too: " + (E.Main == null ? "nothing" : S.Foot.ToString()));
            yield return Undo();
        }

        /// <summary>Files with things that are not on this computer, and files with nothing.</summary>
        private IEnumerator Lacking()
        {
            string[] lines = File.ReadAllLines(Path.Combine(Library.Things, Corner + ".pobj"));
            string all = string.Join("\n", lines).Replace("name = " + Corner, "name = Lost garden");
            File.WriteAllText(Path.Combine(Library.Things, "Lost garden.pobj"), all.Replace("basePrefabName = " + Pot, "basePrefabName = 2999000001.Rose bed_Data").Replace("customTexture = null", "customTexture = LOCALFOLDER/not here"));
            File.WriteAllText(Path.Combine(Library.Things, "Gone.pobj"), "name = Gone\nbaseInfoType = PROP\nbasePrefabName = 2999000002.Bench_Data\nabsPosition = (1, 60, 2)\nrotation = (0, 0, 0, 1)\nrenderDistance = 500\ncustomTexture = null\nORIGINALMODEL\n");
            File.WriteAllText(Path.Combine(Library.Things, "Empty.pobj"), "");
            yield return Shelf();
            yield return Click(Labeled(Text.LookAgain));
            yield return Until(delegate { return K("Gone") != null && K("Gone").IsRead && K("Lost garden").IsRead && HasPicture(K("Lost garden")); });
            Check(S.Shelf.Broken.Count == 1 && Labeled(Text.BrokenThings) != null, "an empty file is told about");
            Check(Says(MissingList.Objects(1) + ", " + Text.NoneShown) && Find<UILabel>(Root, delegate(UILabel l) { return l.text.StartsWith(UiKit.Airy(MissingList.Objects(4) + ", 1 cannot")); }) != null, "the lines say what cannot be shown");
            Check(K("Gone").Picture == null && HasPicture(K("Lost garden")), "what is there of the other one has a picture");
            yield return Point(Labeled(Text.BrokenThings));
            yield return Look("17 something is missing");
            int objects = Objects.Count;
            yield return Click(Labeled("Gone"));
            yield return Frames(3);
            Check(Window != null && Button(Text.PutRest) == null && Objects.Count == objects, "nothing is put in the city when nothing of it is there");
            yield return Shoot("18 nothing of it is there");
            yield return Key(KeyCode.Escape);
            yield return Frames(3);
            yield return Click(Labeled("Lost garden"));
            yield return Frames(3);
            Check(Window != null && Button(Text.PutRest) != null && Objects.Count == objects, "the player is told what is missing first");
            yield return Shoot("19 some of it is missing");
            yield return Click(Button(Text.PutRest));
            yield return Frames(3);
            Check(Window == null && Objects.Count == objects + 3 && E.Chosen.Count == 3, "and can use the rest: " + (Objects.Count - objects));
            yield return PointAway();
            yield return Look("20 the rest of it");
            yield return Undo();
            File.Delete(Path.Combine(Library.Things, "Empty.pobj"));
        }

        private IEnumerator Many()
        {
            for (int i = 1; i <= 40; i++)
            {
                StoredObject o = _corner[i % 4].Copy();
                o.InGroup = false;
                o.Group = 0;
                o.Color = new float[] { 0.3f + 0.6f * (i % 5) / 5f, 0.3f + 0.6f * (i % 7) / 7f, 0.4f, 1f };
                Kept.Write(Library.Things, Parcel.Of("Part " + i.ToString("00") + (i % 3 == 0 ? " of the harbor" : " of the town"), new StoredObject[] { o }), delegate(StoredObject x) { return x.Asset == Grass; }, null);
            }
            yield return Shelf();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            yield return Shelf();
            yield return Until(delegate { return S.Shelf.All.Count > 40; });
            UITextField search = Find<UITextField>(Root, delegate(UITextField f) { return true; });
            Check(search != null, "with many there is a field to search in");
            yield return Until(delegate { return S.Shelf.All.FindAll(delegate(Kept k) { return k.Picture != null; }).Count >= 6; });
            yield return PointAway();
            yield return Look("21 many things");
            Fits("with many things");
            int known = S.Shelf.All.FindAll(delegate(Kept k) { return k.IsRead; }).Count;
            Check(known < 20, "only what the player looks at is read: " + known);
            yield return Point(Labeled("Gone") ?? Labeled(Corner));
            yield return Wheel(-1f);
            yield return Wheel(-1f);
            yield return Wheel(-1f);
            yield return Frames(20);
            Check(Labeled(Corner) == null, "the wheel shows the next ones");
            yield return Click(search);
            search.text = "harbor part";
            yield return Frames(3);
            yield return Until(delegate { return Find<UILabel>(Root, delegate(UILabel l) { return l.text.StartsWith("Part 03"); }) != null; });
            Check(Labeled("Part 03 of the harbor") != null && Labeled("Part 02 of the town") == null, "words in any order find them");
            yield return Until(delegate { return HasPicture(K("Part 18 of the harbor")); });
            yield return Look("22 a search");
            yield return Key(KeyCode.Escape);
            yield return PointAway();
            yield return Quiet();
            float costs = Costs(delegate { S.Tick(); });
            Check(costs == 0f, "the list makes no new memory while nothing changes: " + costs + " bytes for each frame");
            search.text = "";
            yield return Frames(3);
        }

        /// <summary>Something with thousands of objects.</summary>
        private IEnumerator Large()
        {
            List<StoredObject> many = new List<StoredObject>();
            for (int x = 0; x < 60; x++)
                for (int z = 0; z < 50; z++)
                {
                    StoredObject o = _corner[(x + z) % 2 == 0 ? 3 : 1].Copy();
                    o.Id = many.Count + 1;
                    o.InGroup = false;
                    o.Group = 0;
                    o.Position = new float[] { x * 3f - 90f, 60f, z * 3f - 75f };
                    many.Add(o);
                }
            Stopwatch time = Stopwatch.StartNew();
            S.Shelf.Add(Kept.Write(Library.Things, Parcel.Of("A whole park", many), delegate { return false; }, null));
            Note("3,000 objects were written in " + time.ElapsedMilliseconds + " ms, " + new FileInfo(Path.Combine(Library.Things, "A whole park.pobj")).Length / 1024 + " KB.");
            time = Stopwatch.StartNew();
            float longest = 0f;
            while (!HasPicture(K("A whole park")) && time.ElapsedMilliseconds < 20000)
            {
                Stopwatch frame = Stopwatch.StartNew();
                S.Shelf.Tick();
                longest = Mathf.Max(longest, (float)frame.Elapsed.TotalMilliseconds);
                yield return null;
            }
            Check(HasPicture(K("A whole park")) && K("A whole park").Count == 3000, "3,000 objects have a picture after " + time.ElapsedMilliseconds + " ms");
            Check(longest < 40f, "and the game goes on meanwhile. The longest frame took " + longest.ToString("0.0") + " ms");
            yield return Look("23 a whole park");
            Look(Middle + new Vector3(0f, 60f, -120f), Middle);
            int objects = Objects.Count;
            time = Stopwatch.StartNew();
            S.Fetch(K("A whole park"), false);
            long took = time.ElapsedMilliseconds;
            yield return Frames(3);
            Check(Objects.Count == objects + 3000 && E.Chosen.Count == 3000 && took < 2000, "all of them are put in the city in " + took + " ms");
            yield return PointAway();
            yield return Look("24 the park in the city");
            yield return Undo();
            Check(Objects.Count == objects, "and one step back takes them away");
        }
    }
}
