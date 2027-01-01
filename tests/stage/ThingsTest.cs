using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using ColossalFramework.Math;
using ColossalFramework.UI;
using CS1ProceduralObjects;
using ICities;
using UnityEngine;
using Input = CS1ProceduralObjects.Input;

namespace Bench
{
    /// <summary>
    /// A small new city with props and buildings of the game in it. The player opens the panel with the button and the key, and makes free
    /// objects of what stands there. Whatever is taken back has to stand there again as before.
    /// </summary>
    public class ThingsTest : HandTest
    {
        private static readonly Vector3 Middle = new Vector3(0f, 60f, 0f);
        private GameCity _city;
        /// <summary>What the city has in its file.</summary>
        private readonly Dictionary<string, byte[]> _stored = new Dictionary<string, byte[]>();

        private List<StoredObject> Objects { get { return City.Record.Objects; } }
        private UIComponent OpenButton { get { return UIView.Find(CS1ProceduralObjects.OpenButton.RootName); } }

        protected override IEnumerator Play()
        {
            Longest = 200f;
            Ground.Height = delegate { return Middle.y; };
            _city = GameCity.Under(Screen);
            MakeGround(Middle);
            Dictionary<string, Packages.Thing> things = new Dictionary<string, Packages.Thing>();
            foreach (string city in new string[] { "Coop-Bird", "Haneda29" }) foreach (Packages.Thing t in new Packages(Land, Setup[3] + "/bin/bench/" + city + ".assets.bin").Things) things[t.Name] = t;
            Packages.Thing pot = things["1179245434.Planter (large)_Data"], marks = things["767695469.R69 Big Decal Skid Marks_Data"], house = things["1616850071.Roundabout building 004_Data"], hangar = things["1107052193.R69 Airport Hangar_Data"];
            PropInfo planter = _city.Prop(pot.Name, pot.Mesh, pot.Material, false, 0.8f, 1.4f, new Color(0.9f, 0.3f, 0.2f), new Color(0.3f, 0.7f, 0.3f), new Color(0.3f, 0.4f, 0.9f), new Color(0.9f, 0.8f, 0.3f));
            PropInfo skid = _city.Prop(marks.Name, marks.Mesh, marks.Material, true, 1f, 1f);
            PropInfo lamp = _city.Prop("A lamp", pot.Mesh, pot.Material, false, 1f, 1f);
            lamp.m_hasEffects = true;
            BuildingInfo tower = _city.House(house.Name, house.Mesh, house.Material, 4, 4), shed = _city.House(hangar.Name, hangar.Mesh, hangar.Material, 8, 8);
            BuildingInfo empty = _city.House("Without a shape", hangar.Mesh, hangar.Material, 1, 1);
            empty.m_mesh = null;
            for (int i = 0; i < 40; i++) _city.Put(planter, Middle + new Vector3(-300f - i, 0f, 0f), 0f);

            yield return Open(_stored, LoadMode.NewGame, "Small town");
            yield return PointAway();
            Check(Mod.Drawing == null && Mod.Studio != null, "a new city has nothing to show, and can be changed");

            // The button and the key.
            Look(Middle + new Vector3(0f, 9f, -17f), Middle);
            Check(OpenButton != null && OpenButton.isVisible, "there is a button in the city");
            yield return Shoot("1 the button");
            yield return Click(OpenButton);
            Check(S.IsOpen, "a click on it opens the panel");
            yield return PointAway();
            yield return Look("2 open");
            yield return Click(OpenButton);
            Check(!S.IsOpen, "and closes it again");
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            Check(S.IsOpen, "Ctrl + P opens it too");
            Check(ToolsModifierControl.toolController.CurrentTool is ObjectTool, "none of the game's own tools is active");
            yield return Hold(KeyCode.LeftControl, KeyCode.LeftShift, KeyCode.P);
            Check(S.IsOpen, "with another key held it is another shortcut");
            ToolsModifierControl.SetTool<BulldozeTool>();
            yield return Frames(2);
            Check(!S.IsOpen && ToolsModifierControl.toolController.CurrentTool is BulldozeTool, "another tool closes the panel, and stays");
            yield return Hold(KeyCode.LeftControl, KeyCode.P);

            yield return Props(planter, skid, lamp);
            yield return Surface(things["1258125733.R69 Ploppable Grass Square16_Data"]);
            yield return Closed(pot);
            yield return Houses(tower, shed, empty);
            yield return InHand(planter, skid, tower, shed);
            yield return ByOthers(planter, tower, shed);
            // Everything can be taken back, and then nothing is left in the city.
            int steps;
            while (E.CanUndo != null) E.Undo();
            yield return Frames(3);
            Check(Objects.Count == 0, "all of it can be taken back: " + Objects.Count);
            // What had been taken back before that comes again too.
            for (steps = 0; E.CanRedo != null; steps++) E.Redo();
            yield return Frames(3);
            Check(Objects.Count > 0, "and done again");
            while (steps-- > 0) E.Undo();
            yield return Frames(3);
            Check(Objects.Count == 0 && E.CanUndo == null, "and taken back once more");
            E.Redo();
            yield return Frames(3);
            yield return Pictures(planter);
            yield return Crowd(planter, skid);
            yield return Broken();

            yield return Leave();
            Check(OpenButton == null && UIView.Find(Panel.RootName) == null, "the button and the panel go with the city");
            Check(!(ToolsModifierControl.toolController.CurrentTool is ObjectTool) && FindObjectsOfType<ObjectTool>().Length == 0, "so does our tool");
            yield return WithoutList(planter, tower);
        }

        // Props

        /// <summary>Some assets have a shape that nobody can read. Everything that does not need it works for them too.</summary>
        private IEnumerator Closed(Packages.Thing pot)
        {
            Mesh closed = Instantiate(pot.Mesh);
            closed.UploadMeshData(true);
            PropInfo info = _city.Prop("A closed shape", closed, pot.Material, false, 1f, 1f);
            Vector3 at = Middle + new Vector3(60f, 0f, 60f);
            ushort number = _city.Put(info, at, 30f);
            int all = _city.PropCount, objects = Objects.Count;
            byte[] before = Record.WriteObjects(Objects);
            Look(at + new Vector3(0f, 5f, -9f), at + Vector3.up);
            yield return PointAway();
            yield return ClickAt(at + Vector3.up * 0.8f);
            Check(!closed.isReadable && E.Main != null && E.Main.Asset == info.name && E.OriginalOf(E.Main) != null, "a prop with a closed shape can be chosen");
            if (E.Main == null) yield break;
            for (Page page = Page.Move; page <= Page.Chosen; page++)
            {
                S.Panel.Show(page);
                yield return Frames(3);
                Check(S.IsOpen && TooLong(Root) == "", "the page " + page + " works for it" + (S.IsOpen ? TooLong(Root) : ", but the panel is gone"));
                if (!S.IsOpen) yield break;
                if (page == Page.Size) Check(Says(Text.ShapeIsLocked), "the player is told that its size stays");
            }
            S.Panel.Show(Page.Move);
            yield return Frames(3);
            Vector3 middle = Handles.All.Middle;
            yield return Pull(middle, middle + new Vector3(2f, 0f, 0f), false);
            yield return Frames(3);
            StoredObject free = E.Main;
            Check(Objects.Count == objects + 1 && !_city.Has(number) && Editor.At(free).x > at.x + 1f && S.Drawing.Shows == Objects.Count, "it can be moved, and is shown: " + S.Drawing.Shows);
            E.Do(Text.StepColor, delegate(StoredObject o) { o.Color = new float[] { 0.2f, 0.4f, 1f, 1f }; });
            E.Do(Text.StepTurn, delegate(StoredObject o) { o.Rotation = new float[] { 0f, 0.7071068f, 0f, 0.7071068f }; });
            E.End();
            S.Grow(2f);
            E.End();
            S.Mirror();
            S.OwnShape();
            S.SetEdges(2);
            S.Copy();
            yield return Frames(3);
            Check(Objects.Count == objects + 2 && S.Drawing.Shows == Objects.Count && E.Main.Points == null && S.IsOpen, "it can be painted, turned and copied, and what needs its shape does nothing");
            yield return PointAway();
            yield return Look("7 a closed shape");
            while (E.CanUndo != null && Objects.Count > objects) { E.Undo(); yield return Frames(2); }
            Check(_city.PropCount == all && Same(before, Record.WriteObjects(Objects)), "and all of it can be taken back");
            E.Choose();
            _city.Props.ReleaseProp(_city.Has(number) ? number : (ushort)0);
            yield return Frames(3);
        }

        /// <summary>A surface of the game. The game thinks that it is much smaller than it looks.</summary>
        private IEnumerator Surface(Packages.Thing grass)
        {
            PropInfo info = _city.Prop(grass.Name, grass.Mesh, grass.Material, false, 1f, 1f);
            // This is what the game works out, and what the mod Ploppable Asphalt makes of it.
            info.m_generatedInfo.m_size = new Vector3(24f * 0.4f, 16f, 10.8f * 2.174f * 0.4f);
            Vector3 at = Middle + new Vector3(0f, 0f, 60f);
            ushort number = _city.Put(info, at, 0f);
            int all = _city.PropCount, objects = Objects.Count;
            Look(at + new Vector3(0f, 22f, -20f), at);
            yield return PointAway();
            foreach (Vector3 v in new Vector3[] { Vector3.zero, new Vector3(7.5f, 0f, 7.5f), new Vector3(-7.5f, 0f, 7.5f), new Vector3(7.5f, 0f, -7.5f), new Vector3(-7.5f, 0f, -7.5f), new Vector3(0f, 0f, 7.8f) })
            {
                yield return PointAt(at + v);
                yield return Frames(3);
                Check(Handles.Pointed.Count == 1, "a surface of the game is found at " + v);
            }
            yield return PointAt(at + new Vector3(9.5f, 0f, 9.5f));
            yield return Frames(3);
            Check(Handles.Pointed.Count == 0, "but not beside it");
            yield return ClickAt(at + new Vector3(7.5f, 0f, -7.5f));
            Check(E.Main != null && E.Main.Asset == grass.Name && E.OriginalOf(E.Main) != null, "a click near its corner chooses it");
            yield return PointAway();
            yield return Look("7 a surface of the game");
            yield return Pull(at + new Vector3(3f, 0f, -3f), at + new Vector3(3f, 0f, 2f), false);
            yield return Frames(3);
            Check(Objects.Count == objects + 1 && _city.PropCount == all - 1 && Editor.At(E.Main).z > at.z + 2f, "it can be moved like any other prop");
            yield return Look("7 it has been moved");
            E.Undo();
            yield return Frames(3);
            Check(Objects.Count == objects && _city.PropCount == all, "and put back");
            E.Choose();
            _city.Props.ReleaseProp(number);
            yield return Frames(3);
        }

        private IEnumerator Props(PropInfo planter, PropInfo skid, PropInfo lamp)
        {
            List<ushort> row = new List<ushort>();
            for (int i = 0; i < 5; i++) row.Add(_city.Put(planter, Middle + new Vector3(-6f + 3f * i, 0f, 0f), 20f * i));
            ushort painted = _city.Put(skid, Middle + new Vector3(0f, 0f, -5f), 30f), shining = _city.Put(lamp, Middle + new Vector3(9f, 0f, 0f), 0f);
            _city.Props.m_props.m_buffer[row[1]].FixedHeight = true;
            _city.Props.m_props.m_buffer[row[1]].m_posY += 32;
            int all = _city.PropCount;
            string before = Written();
            ushort one = row[1];
            PropInstance was = _city.Props.m_props.m_buffer[one];
            yield return PointAway();

            Vector3 middle = was.Position + Vector3.up * 0.4f;
            yield return PointAt(middle);
            yield return Frames(3);
            Check(Handles.Pointed.Count == 1, "a prop of the game is shown before the click");
            yield return Look("3 pointing at a prop");
            yield return Press(true);
            yield return Press(false);
            Check(E.Chosen.Count == 1 && E.OriginalOf(E.Main) != null && !E.IsFixed, "a click chooses it");
            Check(Objects.Count == 0 && _city.PropCount == all && Written() == before, "and nothing in the city has changed");
            // It has the size and the color of the prop, which follow from its number.
            Randomizer dice = new Randomizer(one);
            float scale = planter.m_minScale + dice.Int32(10000u) * (planter.m_maxScale - planter.m_minScale) * 0.0001f;
            Color color = planter.GetColor(ref dice);
            StoredObject like = E.Main;
            Check(Near(S.Drawing.BoxOf(like).size, planter.m_mesh.bounds.size * scale, 0.01f), "it is as large as the prop: " + S.Drawing.BoxOf(like).size + " and " + planter.m_mesh.bounds.size * scale);
            Check(like.Color != null && Mathf.Abs(like.Color[0] - color.r) + Mathf.Abs(like.Color[1] - color.g) + Mathf.Abs(like.Color[2] - color.b) < 0.01f, "and has its color");
            Check(Near(Editor.At(like), was.Position, 0.001f) && Quaternion.Angle(Editor.Facing(like), Quaternion.AngleAxis(was.Angle * Mathf.Rad2Deg, Vector3.down)) < 0.1f, "and stands where it stands");
            yield return PointAway();
            yield return Look("4 a prop is chosen");
            yield return Key(KeyCode.Escape);
            yield return Frames(2);
            Check(E.Main == null && Objects.Count == 0 && Written() == before, "it can be let go again");

            // One drag chooses and moves it.
            yield return Pull(middle, middle + new Vector3(0f, 0f, -3f), false);
            yield return Frames(3);
            Check(Objects.Count == 1 && !_city.Has(one) && _city.PropCount == all - 1, "one drag makes it free, and the prop has left the city");
            Check(E.CanUndo == Text.StepMove && Vector3.Distance(Editor.At(E.Main), was.Position) > 2f, "it has been moved, and that is one step: " + E.CanUndo);
            Check(S.Drawing.Shows == 1, "it is shown");
            E.Undo();
            yield return Frames(3);
            Check(Objects.Count == 0 && Written() == before, "undo puts the prop back with its number, height, turn and flags" + Difference(before));
            E.Redo();
            yield return Frames(3);
            Check(Objects.Count == 1 && _city.PropCount == all - 1, "it can be done again");
            yield return Look("5 moved");
            E.Undo();
            yield return Frames(3);

            // Its number can be taken by something else before it comes back.
            E.Redo();
            yield return Frames(3);
            ushort[] others = new ushort[3];
            for (int i = 0; i < others.Length; i++) others[i] = _city.Put(planter, Middle + new Vector3(-200f - i, 0f, 0f), 0f);
            Take(planter, one);
            E.Undo();
            yield return Frames(3);
            ushort back = At(was.Position);
            Check(back != 0 && back != one && _city.Has(back), "it comes back with another number when its own is taken: " + back + " for " + one);
            Randomizer again = new Randomizer(back);
            float size = planter.m_minScale + again.Int32(10000u) * (planter.m_maxScale - planter.m_minScale) * 0.0001f;
            Color dressed = planter.GetColor(ref again);
            Check(Mathf.Abs(size - scale) < 0.03f && dressed == color, "and still looks much like before: " + size + " for " + scale);

            // Deleting and copying.
            all = _city.PropCount;
            ushort third = row[3];
            yield return ClickAt(Stands(third));
            Check(E.Main != null && E.OriginalOf(E.Main) != null, "another one is chosen");
            yield return PointAway();
            S.Copy();
            yield return Frames(3);
            Check(Objects.Count == 1 && _city.PropCount == all && _city.Has(third), "a copy leaves the prop where it is");
            E.Undo();
            yield return ClickAt(Stands(third));
            yield return Key(KeyCode.Delete);
            yield return Frames(3);
            Check(Objects.Count == 0 && !_city.Has(third) && _city.PropCount == all - 1, "the Delete key takes a prop out of the city");
            Check(E.CanUndo == Text.StepDelete, "that is one step");
            E.Undo();
            yield return Frames(3);
            Check(_city.Has(third) && _city.PropCount == all && Objects.Count == 0, "undo brings it back");

            // Two at once, and one of them stays when the other is all that is changed.
            yield return ClickAt(Stands(row[2]));
            Input.Keys = new KeyCode[] { KeyCode.LeftControl };
            yield return ClickAt(Stands(row[4]));
            Input.Keys = new KeyCode[0];
            Check(E.Chosen.Count == 2 && Objects.Count == 0, "Ctrl chooses one more");
            yield return PointAway();
            yield return Look("6 two props");
            S.MakeGroup();
            yield return Frames(3);
            Check(Objects.Count == 2 && !_city.Has(row[2]) && !_city.Has(row[4]) && S.IsOneGroup, "both are free and in a group");
            E.Undo();
            yield return Frames(3);
            Check(Objects.Count == 0 && _city.Has(row[2]) && _city.Has(row[4]), "and one step brings both back");

            // Paint on the ground, and a lamp.
            yield return PointAt(Stands(painted));
            yield return Frames(2);
            yield return Look("7 pointing at a decal");
            yield return Press(true);
            yield return Press(false);
            Check(E.Main != null && S.BoxOf(E.Main).Half.y < 0.01f, "paint on the ground is flat");
            E.Choose();
            yield return ClickAt(Stands(shining));
            Check(S.Message == Text.NoLight, "the player is told that a free lamp does not shine");
            E.Choose();

            // Copied to another place.
            yield return ClickAt(Stands(row[0]));
            yield return Hold(KeyCode.LeftControl, KeyCode.C);
            Vector3 to = Middle + new Vector3(4f, 0f, -6f);
            yield return PointAt(to);
            yield return Hold(KeyCode.LeftControl, KeyCode.V);
            yield return Frames(3);
            Check(Objects.Count == 1 && _city.Has(row[0]) && Near(Editor.At(E.Main), to, 0.3f), "Ctrl + V puts a copy where the mouse is: " + (E.Main == null ? "" : Editor.At(E.Main).ToString()));
            yield return PointAway();
            yield return Look("8 a copy put down");

            // Turned off in the settings.
            E.Choose();
            Mod.Change(delegate(CS1ProceduralObjects.Settings s) { s.TakeProps = false; });
            yield return PointAt(Stands(row[0]));
            yield return Frames(3);
            Check(Handles.Pointed.Count == 0, "props are left alone when that is turned off");
            Mod.Change(delegate(CS1ProceduralObjects.Settings s) { s.TakeProps = true; });
            yield return PointAway();
        }

        // Buildings

        private IEnumerator Houses(BuildingInfo tower, BuildingInfo shed, BuildingInfo empty)
        {
            Vector3 place = Middle + new Vector3(0f, 0f, 60f);
            ushort main = _city.Put(tower, place, 25f, 0), side = _city.Put(shed, place + new Vector3(-45f, 0f, 10f), 90f, main), bare = _city.Put(empty, place + new Vector3(40f, 0f, -20f), 0f, 0);
            Building[] all = _city.Buildings.m_buildings.m_buffer;
            all[main].m_flags |= Building.Flags.Completed | Building.Flags.CustomName | Building.Flags.FixedHeight;
            InstanceManager.instance.SetName(new InstanceID { Building = main }, "Town hall");
            Look(place + new Vector3(-10f, 45f, -90f), place + new Vector3(-10f, 5f, 0f));
            int objects = Objects.Count, houses = _city.HouseCount;
            yield return Frames(3);
            yield return PointAt(place + Vector3.up * 5f);
            yield return Frames(3);
            Check(Handles.Pointed.Count == 1, "a building of the game is shown before the click");
            yield return Look("9 pointing at a building");
            yield return Press(true);
            yield return Press(false);
            Check(E.Main != null && E.IsFixed && Objects.Count == objects, "a click chooses it");
            yield return PointAway();
            yield return Look("10 a building is chosen");
            Check(Labeled(Text.FreeCopy) != null && Labeled(Text.MakeFree) != null && Labeled(Text.Tools[0]) == null, "there are two things to do with it, and no tools");

            // It cannot be changed where it stands.
            yield return PointAt(place + Vector3.up * 5f);
            yield return Press(true);
            for (int i = 0; i < 6; i++) { Input.mousePosition += new Vector3(20f, 0f); yield return Frames(1); }
            yield return Press(false);
            S.Delete();
            S.Copy();
            E.Do(Text.StepColor, delegate(StoredObject o) { o.Color = new float[] { 1f, 0f, 0f, 1f }; });
            E.End();
            yield return Frames(3);
            Check(Objects.Count == objects && _city.HasHouse(main) && _city.HouseCount == houses && E.IsFixed, "nothing happens to it by a drag, a delete or a color");

            yield return Click(Labeled(Text.FreeCopy));
            yield return Frames(3);
            Check(Objects.Count == objects + 2 && _city.HasHouse(main) && _city.HasHouse(side), "a free copy has all its parts, and the building stays");
            Check(S.IsOneGroup && E.Chosen.Count == 2 && !E.IsFixed, "the copy is a group, and can be changed");
            Handles.Box copied = Handles.All;
            Check(Vector3.Distance(copied.Middle, place) > 30f, "and it stands beside the building");
            yield return PointAway();
            yield return Look("11 a free copy");
            E.Undo();
            yield return Frames(3);

            yield return ClickAt(place + Vector3.up * 5f);
            yield return Click(Labeled(Text.MakeFree));
            yield return Frames(3);
            Check(Objects.Count == objects + 2 && !_city.HasHouse(main) && !_city.HasHouse(side) && _city.HouseCount == houses - 2, "the building and its parts are free, and have left the city");
            StoredObject free = Objects[objects];
            Vector3 stood;
            Quaternion faced;
            Building.CalculateMeshPosition(tower, place, 25f * Mathf.Deg2Rad, 4);
            stood = Building.CalculateMeshPosition(tower, place, 25f * Mathf.Deg2Rad, 4);
            faced = Quaternion.AngleAxis(25f, Vector3.down);
            Check(Near(Editor.At(free), stood, 0.001f) && Quaternion.Angle(Editor.Facing(free), faced) < 0.1f, "the free one stands where the building stood");
            Check(free.Points != null && free.Kind == StoredObject.Building && free.Group == StoredObject.Root, "it is stored so that the old mod can read it");
            yield return PointAway();
            yield return Look("12 made free");
            E.Undo();
            yield return Frames(3);
            ushort back = HouseAt(place), part = back == 0 ? (ushort)0 : all[back].m_subBuilding;
            Check(Objects.Count == objects && _city.HouseCount == houses && back != 0 && part != 0, "undo puts a new one there with its parts");
            if (back != 0 && part != 0)
            {
                Check(back == main && part == side, "with the numbers they had: " + back + ", " + part + " for " + main + ", " + side);
                Check(all[part].m_parentBuilding == back && (all[part].m_flags & Building.Flags.Untouchable) != 0 && Mathf.Abs(all[back].m_angle - 25f * Mathf.Deg2Rad) < 0.001f && (all[back].m_flags & Building.Flags.FixedHeight) != 0, "that belong together, turned as before");
                Check(InstanceManager.instance.GetName(new InstanceID { Building = back }) == "Town hall" && (all[back].m_flags & Building.Flags.CustomName) != 0, "and it has its name back");
                Check((all[back].m_flags & Building.Flags.Completed) == 0, "it has to be built up again");
            }

            // The gate of a park has to stay.
            _city.Districts.m_parks.m_buffer[3].m_mainGate = back;
            yield return ClickAt(place + Vector3.up * 5f);
            yield return PointAway();
            Check(E.IsFixed && Labeled(Text.MakeFree) == null && Labeled(Text.FreeCopy) != null, "the gate of an area has to stay");
            yield return Look("13 has to stay");
            S.MakeFree();
            yield return Frames(3);
            Check(_city.HasHouse(back) && Objects.Count == objects, "also when somebody asks for it");
            _city.Districts.m_parks.m_buffer[3].m_mainGate = 0;
            E.Choose();

            // Without a shape there is nothing to make an object of.
            float far = 5000f;
            Vector3 over = all[bare].m_position + new Vector3(0f, 20f, 0f);
            Standing none = S.StandingUnder(new Ray(over, Vector3.down), ref far, null);
            Check(none != null && none.IsBuilding && !S.Invite(none, false) && E.Main == null, "a building without a shape cannot be used");
            Check(S.Message != null && S.Message.Contains("Without a shape"), "and the player is told so: " + S.Message);
        }

        // In the hand of the game's own tools

        private IEnumerator InHand(PropInfo planter, PropInfo skid, BuildingInfo tower, BuildingInfo shed)
        {
            Look(Middle + new Vector3(0f, 12f, -22f), Middle);
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            Check(!S.IsOpen, "Ctrl + P closes the panel");
            yield return Hold(KeyCode.LeftShift, KeyCode.P);
            Check(!S.IsOpen, "Shift + P with nothing in the hand does nothing");
            int objects = Objects.Count;
            PropTool props = ToolsModifierControl.SetTool<PropTool>();
            props.m_prefab = planter;
            props.m_mode = PropTool.Mode.Single;
            props.m_angle = 40f;
            Vector3 at = Middle + new Vector3(2f, 0f, -8f);
            yield return PointAt(at);
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            yield return Frames(3);
            Check(S.IsOpen && Objects.Count == objects + 1 && E.Main != null && Near(Editor.At(E.Main), at, 0.3f), "Ctrl + P makes an object of the prop in the hand, where the mouse is");
            Check(E.Main != null && Quaternion.Angle(Editor.Facing(E.Main), Quaternion.AngleAxis(40f, Vector3.down)) < 0.1f && S.Panel.Page == Page.Move, "it is turned as in the hand, and ready to be moved");
            Check(ToolsModifierControl.toolController.CurrentTool is ObjectTool, "and the game's tool is put away");
            yield return PointAway();
            yield return Look("14 from the hand");

            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            Check(!S.IsOpen, "Ctrl + P closes the panel again");
            props = ToolsModifierControl.SetTool<PropTool>();
            props.m_prefab = planter;
            props.m_mode = PropTool.Mode.Single;
            props.m_angle = 40f;
            // Beside the first, or it would stand on top of it.
            Vector3 beside = at + new Vector3(3f, 0f, 0f);
            yield return PointAt(beside);
            yield return Hold(KeyCode.LeftShift, KeyCode.P);
            yield return Frames(3);
            Check(S.IsOpen && Objects.Count == objects + 2 && E.Main != null && Near(Editor.At(E.Main), beside, 0.3f), "Shift + P makes an object of the prop in the hand, as the old mod did");
            yield return PointAway();

            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            props = ToolsModifierControl.SetTool<PropTool>();
            props.m_prefab = skid;
            props.m_mode = PropTool.Mode.Single;
            yield return PointAt(at);
            yield return Hold(KeyCode.LeftShift, KeyCode.P);
            yield return Frames(3);
            Check(S.IsOpen && Objects.Count == objects + 3 && E.Main != null, "Shift + P makes an object of a decal in the hand");
            yield return PointAway();

            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            BuildingTool buildings = ToolsModifierControl.SetTool<BuildingTool>();
            tower.m_subBuildings = new BuildingInfo.SubInfo[] { new BuildingInfo.SubInfo { m_buildingInfo = shed, m_position = new Vector3(20f, 0f, 0f), m_angle = 90f } };
            buildings.m_prefab = tower;
            buildings.m_relocate = 0;
            Look(Middle + new Vector3(0f, 45f, -90f), Middle);
            yield return PointAt(Middle);
            yield return Hold(KeyCode.LeftShift, KeyCode.P);
            yield return Frames(3);
            Check(Objects.Count == objects + 5 && S.IsOneGroup, "a building in the hand comes with its parts: " + (Objects.Count - objects - 3));
            tower.m_subBuildings = null;
            yield return PointAway();
            yield return Look("15 a building from the hand");
        }

        // What other mods do

        private IEnumerator ByOthers(PropInfo planter, BuildingInfo tower, BuildingInfo shed)
        {
            // Another mod makes an object of a building, and takes the building away itself. Then the simulation has not done it yet.
            Vector3 place = Middle + new Vector3(0f, 0f, 60f);
            ushort main = HouseAt(place), side = _city.Buildings.m_buildings.m_buffer[main].m_subBuilding;
            int objects = Objects.Count, houses = _city.HouseCount;
            Check(Standing.Going(new InstanceID { Building = side }, tower) == null && Standing.Going(new InstanceID { Prop = main }, tower) == null, "it is only the one that is asked for");
            Asset asset = S.Drawing.Catalog.Find(tower.name, true);
            foreach (bool others in new bool[] { false, true })
            {
                string about = others ? ", also when the other mod has put it back before" : "";
                StoredObject o = Standing.Make(asset, place, Quaternion.identity, 1f, tower.m_color0);
                E.Put(Text.StepOutside, new StoredObject[] { o }, Standing.Going(new InstanceID { Building = main }, tower));
                ushort gone = main;
                SimulationManager.instance.AddAction(delegate { _city.Buildings.ReleaseBuilding(gone); });
                yield return Frames(3);
                Check(Objects.Count == objects + 1 && _city.HouseCount == houses - 2, "a building that another mod has made an object of is gone" + about);
                if (others)
                {
                    main = _city.Put(tower, place, 25f, 0);
                    side = _city.Put(shed, place + new Vector3(-45f, 0f, 10f), 90f, main);
                }
                E.Undo();
                yield return Frames(3);
                Check(Objects.Count == objects && _city.HouseCount == houses && HouseAt(place) == main && _city.Buildings.m_buildings.m_buffer[main].m_subBuilding == side, "undo brings it back" + about);
                E.Redo();
                yield return Frames(3);
                Check(Objects.Count == objects + 1 && _city.HouseCount == houses - 2, "it can be done again" + about);
                E.Undo();
                yield return Frames(3);
                main = HouseAt(place);
                side = _city.Buildings.m_buildings.m_buffer[main].m_subBuilding;
                Check(_city.HouseCount == houses, "and taken back again" + about);
            }

            // Another mod moves some of them, a little in every frame. The building from the hand is in the way.
            E.Undo();
            Look(Middle + new Vector3(0f, 12f, -22f), Middle);
            List<StoredObject> some = new List<StoredObject>();
            for (int i = 0; i < 6; i++) some.Add(Standing.Make(S.Drawing.Catalog.Find(planter.name, false), Middle + new Vector3(-6f + 2f * i, 0f, 3f), Quaternion.Euler(0f, 30f * i, 0f), 1f, planter.m_color0));
            E.Put(Text.StepMake, some, null);
            yield return PointAway();
            int meshes = S.Drawing.Meshes;
            E.Choose();
            E.Gather();
            S.Drawing.Loose = true;
            E.Choose(some.GetRange(0, 4));
            for (int i = 1; i <= 20; i++)
            {
                float step = i;
                E.Do(Text.StepOutside, delegate(StoredObject o)
                {
                    o.Position = new float[] { o.Position[0] + 0.1f * step, o.Position[1] + 0.05f * step, o.Position[2] - 0.2f * step };
                    Quaternion q = Quaternion.Euler(step, 0f, 3f * step) * Editor.Facing(o);
                    o.Rotation = new float[] { q.x, q.y, q.z, q.w };
                });
                yield return Frames(1);
            }
            yield return Frames(3);
            Color32[] loose = Seen();
            yield return Look("16 moved by another mod");
            Check(S.Drawing.Meshes >= meshes + 3, "each of them is shown by itself in the meantime: " + S.Drawing.Meshes + " after " + meshes);
            E.Gathered();
            E.Choose();
            S.Drawing.Loose = false;
            yield return Frames(3);
            Color32[] joined = Seen();
            Check(Different(loose, joined) < loose.Length / 2000, "they look the same when they are joined with the others again: " + Different(loose, joined) + " of " + loose.Length);
            Check(S.Drawing.Meshes == meshes, "and then there are as many meshes as before: " + S.Drawing.Meshes);
            E.Undo();
            yield return Frames(3);
            Color32[] back = Seen();
            Check(Different(joined, back) > loose.Length / 2000 && Near(Editor.At(some[0]), Middle + new Vector3(-6f, 0f, 3f), 0.001f), "one step takes all of it back: " + Different(joined, back) + ", " + Editor.At(some[0]));
            yield return Look("16 taken back");

            // What is chosen in Move It is chosen in the panel too.
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            ushort one = _city.Put(planter, Middle + new Vector3(-3f, 0f, -3f), 10f), two = _city.Put(planter, Middle + new Vector3(4f, 0f, -3f), 80f);
            List<InstanceID> game = new List<InstanceID> { new InstanceID { Prop = one }, new InstanceID { Prop = two } };
            OpenWith(new List<int> { some[1].Id, some[2].Id, 123456 }, game);
            yield return PointAway();
            Check(S.IsOpen && E.Chosen.Count == 4 && E.IsChosen(some[1]) && E.IsChosen(some[2]) && E.OriginalOf(E.Main) != null && _city.Has(one) && _city.Has(two), "two objects and two props from Move It are chosen: " + E.Chosen.Count);
            yield return Look("17 from Move It");
            S.Toggle();
            OpenWith(new List<int>(), new List<InstanceID> { new InstanceID { Building = main } });
            Check(S.IsOpen && E.Chosen.Count == 1 && E.IsFixed, "so is a building");
            S.Toggle();
            for (int i = 0; i < 60; i++) game.Add(game[0]);
            OpenWith(new List<int> { some[1].Id }, game);
            Check(E.Chosen.Count == 1 && E.Main == some[1], "a whole part of the city is too much");
            E.Choose();
            _city.Props.ReleaseProp(one);
            _city.Props.ReleaseProp(two);
            yield return Frames(3);
        }

        private void OpenWith(List<int> ours, List<InstanceID> others) { typeof(Studio).GetMethod("OpenWith", Hidden).Invoke(S, new object[] { ours, others }); }

        /// <summary>What the camera sees of the city, without the panel.</summary>
        private Color32[] Seen() { return Seen(960, 540); }

        // Pictures

        /// <summary>All that look the same get another picture, also one that is still the game's own.</summary>
        private IEnumerator Pictures(PropInfo planter)
        {
            Look(Middle + new Vector3(0f, 9f, -17f), Middle);
            ushort one = _city.Put(planter, Middle + new Vector3(-3f, 0f, 3f), 10f), two = _city.Put(planter, Middle + new Vector3(4f, 0f, 3f), 80f);
            yield return Frames(3);
            yield return ClickAt(Stands(one));
            yield return PointAway();
            S.Copy();
            yield return Frames(3);
            StoredObject copy = E.Main;
            int objects = Objects.Count, like = Objects.FindAll(delegate(StoredObject o) { return o.Asset == planter.name; }).Count;
            yield return ClickAt(Stands(two));
            Check(E.OriginalOf(E.Main) != null, "a prop that looks like some of the objects is chosen");
            S.Panel.Show(Page.Picture);
            yield return PointAway();
            yield return Frames(3);
            yield return Look("18 pictures");
            UIComponent all = Labeled(string.Format(Text.Everywhere, like + 1));
            Check(all != null, "it counts among those that look the same: " + (like + 1));
            if (all == null) yield break;
            yield return Click(all);
            E.Do(Text.StepPicture, new List<StoredObject>(Objects) { E.Main }, delegate(StoredObject o) { o.HasPicture = false; });
            E.End();
            yield return Frames(3);
            Check(Objects.Count == objects + 1 && !_city.Has(two), "it is free when it has been changed with the others");
            E.Undo();
            yield return Frames(3);
            Check(Objects.Count == objects && _city.Has(two) && Objects.Contains(copy), "and one step takes that back");
            E.Choose();
            S.Panel.Show(Page.Move);
        }

        // Many things

        /// <summary>As many props as there are in a busy place in a large city.</summary>
        private IEnumerator Crowd(PropInfo planter, PropInfo skid)
        {
            System.Random r = new System.Random(3);
            for (int i = 0; i < 6000; i++) _city.Put(i % 10 == 0 ? skid : planter, Middle + new Vector3((float)r.NextDouble() * 1000f - 500f, 0f, (float)r.NextDouble() * 1000f - 100f), i);
            Look(Middle + new Vector3(0f, 60f, -160f), Middle + new Vector3(0f, 0f, 40f));
            yield return Frames(3);
            int props = 0, paintings = 0, nothing = 0;
            double longest = 0, all = 0;
            for (int i = 0; i < 400; i++)
            {
                Ray ray = Land.Camera.ScreenPointToRay(new Vector3((float)r.NextDouble() * UiKit.ScreenSize.x, (float)r.NextDouble() * UiKit.ScreenSize.y * 0.7f));
                Vector3 ground;
                float far = Ground.Hit(ray, out ground) ? Vector3.Distance(ray.origin, ground) + 0.3f : 5000f;
                System.Diagnostics.Stopwatch time = System.Diagnostics.Stopwatch.StartNew();
                Standing s = S.StandingUnder(ray, ref far, null);
                double took = time.Elapsed.TotalMilliseconds;
                all += took;
                // The first time an asset is looked at, its shape has to be read.
                if (i > 5) longest = Math.Max(longest, took);
                if (s == null) nothing++; else if (s.AssetName == skid.name) paintings++; else props++;
            }
            Note("Among 6000 props the mouse finds what it points at in " + (all / 400.0).ToString("0.000") + " ms, and in " + longest.ToString("0.00") + " ms at most. " + props + " props, " + paintings + " paintings, " + nothing + " times nothing.");
            Check(props > 20 && paintings > 20 && all / 400.0 < 1.0, "it is quick among many props");
        }

        // When something goes wrong

        private IEnumerator Broken()
        {
            Look(Middle + new Vector3(0f, 9f, -17f), Middle);
            int objects = Objects.Count, shows = Mod.Drawing.Shows;
            Check(S.IsOpen && objects > 0 && City.Record.Changed, "there are changes that have not been saved");
            Func<Vector3, float> ground = Ground.Height;
            Studio was = S;
            Ground.Height = delegate { throw new InvalidOperationException("A test has broken the panel."); };
            yield return PointAt(Middle + new Vector3(1f, 0f, -1f));
            Ground.Height = ground;
            yield return Frames(3);
            Check(Mod.Studio != null && Mod.Studio != was && !S.IsOpen && City.Trouble == Trouble.None, "the panel is closed when something goes wrong in it");
            Check(Window != null && TooLong(Window) == "", "the player is told");
            Check(Objects.Count == objects && Mod.Drawing != null && Mod.Drawing.Shows == shows, "and the objects are still shown: " + objects + ", " + shows + ", " + (Mod.Drawing == null ? -1 : Mod.Drawing.Shows));
            yield return Shoot("19 told");
            yield return Key(KeyCode.Escape);
            yield return Click(OpenButton);
            yield return PointAway();
            Check(S.IsOpen, "it can be opened again");
            S.Make(Kind.Wall);
            yield return Frames(3);
            Check(Objects.Count == objects + 1, "and used");

            // The drawing cannot go on.
            object sights = typeof(Drawing).GetField("_sights", Hidden).GetValue(Mod.Drawing);
            typeof(Drawing).GetField("_sights", Hidden).SetValue(Mod.Drawing, null);
            yield return Frames(3);
            Check(sights != null && Mod.Drawing == null && Mod.Studio == null && City.Trouble == Trouble.NotShown && Window != null, "when they cannot be shown any more the player is told so");
            yield return Key(KeyCode.Escape);
            yield return Save();
            Check(_stored.ContainsKey(CityRecord.ObjectsName) && Record.ReadObjects(_stored[CityRecord.ObjectsName], new List<string>()).Count == objects + 1, "and what was changed before that is still saved");
        }

        /// <summary>Extended Managers Library takes the game's list of props away before a city opens. Everything else works as before.</summary>
        private IEnumerator WithoutList(PropInfo planter, BuildingInfo tower)
        {
            // The pot is so far from the house that the player does not mean the house there.
            Vector3 place = Middle + new Vector3(120f, 0f, -120f);
            ushort pot = _city.Put(planter, place + new Vector3(-150f, 0f, 0f), 0f), house = _city.Put(tower, place, 0f, 0);
            _city.Buildings.m_buildings.m_buffer[house].m_flags |= Building.Flags.Completed;
            Vector3 over = Stands(pot), at;
            yield return Frames(3);
            PropManager all = _city.Props;
            Array16<PropInstance> props = all.m_props;
            ushort[] squares = all.m_propGrid;
            all.m_props = null;
            all.m_propGrid = null;

            yield return Open(new Dictionary<string, byte[]>(), LoadMode.NewGame, "Another list");
            yield return PointAway();
            yield return Click(OpenButton);
            Check(S.IsOpen, "the panel opens in a city where another mod has the list of props");
            Look(over + new Vector3(0f, 5f, -9f), over);
            yield return ClickAt(over);
            Check(S.IsOpen && E.Main == null, "a prop there is left alone: " + S.IsOpen + ", " + (E.Main == null ? "nothing" : E.Main.Asset));
            Check(Standing.Prop(pot) == null && Standing.Going(new InstanceID { Prop = pot }, planter) == null, "also when Move It asks for it");
            Check(S.Meets(new Ray(over + Vector3.up * 10f, Vector3.down), new List<Standing>(), false, out at) && Near(at, new Vector3(over.x, Middle.y, over.z), 0.01f), "what is dragged there comes to the ground: " + at);
            yield return Click(Labeled(Text.CanBeClicked));
            Check(Says(string.Format(Text.NotThese, Text.PropsOfGame)), "the panel says what is left out");
            yield return Point(Find<UIButton>(Root, delegate(UIButton b) { return b.text == UiKit.Airy(Text.Sorts[(int)Sort.Prop]); }));
            yield return Look("20 props elsewhere");
            yield return Click(Labeled(Text.CanBeClicked));
            Look(place + new Vector3(0f, 45f, -90f), place + Vector3.up * 5f);
            yield return ClickAt(place + Vector3.up * 5f);
            Check(E.Main != null && E.IsFixed, "a building can still be chosen");
            S.FreeCopy();
            yield return Frames(3);
            Check(Objects.Count > 0 && Mod.Drawing.Shows == Objects.Count, "and copied: " + Objects.Count);
            // The game asks if another prop is in the way of the one in the hand. The library answers that itself, and here none is.
            all.m_propGrid = new ushort[squares.Length];
            int objects = Objects.Count;
            PropTool hand = ToolsModifierControl.SetTool<PropTool>();
            hand.m_prefab = planter;
            hand.m_mode = PropTool.Mode.Single;
            Vector3 beside = Middle + new Vector3(-30f, 0f, -90f);
            Look(beside + new Vector3(0f, 12f, -22f), beside);
            yield return PointAt(beside);
            yield return Hold(KeyCode.LeftShift, KeyCode.P);
            yield return Frames(3);
            Check(S.IsOpen && Objects.Count == objects + 1 && E.Main != null && E.Main.Asset == planter.name && Near(Editor.At(E.Main), beside, 0.3f), "an object can still be made of a prop in the hand");
            yield return Leave();
            all.m_props = props;
            all.m_propGrid = squares;
        }

        // Help

        private Vector3 Stands(ushort prop) { return _city.Props.m_props.m_buffer[prop].Position + (_city.Props.m_props.m_buffer[prop].Info.m_isDecal ? Vector3.zero : Vector3.up * 0.4f); }

        private ushort At(Vector3 place)
        {
            for (int i = 1; i < 65536; i++) if (_city.Has((ushort)i) && Near(_city.Props.m_props.m_buffer[i].Position, place, 0.001f)) return (ushort)i;
            return 0;
        }

        private ushort HouseAt(Vector3 place)
        {
            for (int i = 1; i < 49152; i++) if (_city.HasHouse((ushort)i) && Near(_city.Buildings.m_buildings.m_buffer[i].m_position, place, 0.001f)) return (ushort)i;
            return 0;
        }

        /// <summary>Lets another prop have a number.</summary>
        private void Take(PropInfo info, ushort number)
        {
            Randomizer dice = Standing.Dice(_city.Props.m_props, number, null);
            ushort id;
            _city.Props.CreateProp(out id, ref dice, info, Middle + new Vector3(-250f, 0f, 0f), 0f, true);
            Check(id == number, "a chosen number can be thrown: " + id + " for " + number);
        }

        /// <summary>All props as the game stores them. In which order they lie in a square of the map means nothing.</summary>
        private string Written()
        {
            StringWriter w = new StringWriter();
            PropInstance[] all = _city.Props.m_props.m_buffer;
            for (int i = 1; i < all.Length; i++) if (all[i].m_flags != 0) w.WriteLine(i + " " + all[i].m_infoIndex + " " + all[i].m_flags + " " + all[i].m_posX + " " + all[i].m_posY + " " + all[i].m_posZ + " " + all[i].m_angle + " " + all[i].m_logoIndex);
            return w.ToString();
        }

        private string Difference(string before)
        {
            List<string> was = new List<string>(before.Split('\n')), now = new List<string>(Written().Split('\n'));
            string d = "";
            foreach (string line in was) if (!now.Contains(line)) d += "\n    was " + line.Trim();
            foreach (string line in now) if (!was.Contains(line)) d += "\n    now " + line.Trim();
            return d;
        }
    }
}
