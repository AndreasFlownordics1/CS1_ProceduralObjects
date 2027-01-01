using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ColossalFramework.UI;
using CS1ProceduralObjects;
using ICities;
using UnityEngine;
using Input = CS1ProceduralObjects.Input;
using Alikeness = CS1ProceduralObjects.Same;

namespace Bench
{
    /// <summary>
    /// How the player chooses among many things: by kind, by what they have in common, one behind the other, and only what the mouse may take.
    /// The layers are tried here too, because they are chosen and named in the same places.
    /// </summary>
    public class ChoiceTest : HandTest
    {
        private static readonly Vector3 Middle = new Vector3(0f, 60f, 0f);
        private static readonly KeyCode[] None = new KeyCode[0], Ctrl = { KeyCode.LeftControl }, Alt = { KeyCode.LeftAlt };
        private readonly Dictionary<string, byte[]> _stored = new Dictionary<string, byte[]>();
        private GameCity _city;
        private readonly List<StoredObject> _boxes = new List<StoredObject>(), _pots = new List<StoredObject>();
        private StoredObject _slab, _paint, _shed;

        private List<StoredObject> Objects { get { return City.Record.Objects; } }
        private List<StoredLayer> Layers { get { return City.Record.Layers; } }
        private byte[] Now { get { return Record.WriteObjects(Objects); } }
        private byte[] LayersNow { get { return Record.WriteLayers(Layers); } }

        protected override IEnumerator Play()
        {
            Longest = 250f;
            Ground.Height = delegate { return Middle.y; };
            _city = GameCity.Under(Screen);
            MakeGround(Middle);
            Dictionary<string, Packages.Thing> things = new Dictionary<string, Packages.Thing>();
            foreach (string city in new string[] { "Coop-Bird", "Haneda29" }) foreach (Packages.Thing t in new Packages(Land, Setup[3] + "/bin/bench/" + city + ".assets.bin").Things) things[t.Name] = t;
            Packages.Thing pot = things["1179245434.Planter (large)_Data"], slab = things["1258125733.R69 Ploppable Grass Square16_Data"], paint = new Packages.Thing(), shed = things["1107052193.R69 Airport Hangar_Data"];
            foreach (Packages.Thing t in things.Values) if (t.Decal && t.Mesh.bounds.size.x >= 3f && t.Mesh.bounds.size.x <= 10f && t.Mesh.bounds.size.z >= 3f && t.Mesh.bounds.size.z <= 10f && paint.Name == null) paint = t;
            PropInfo planter = _city.Prop(pot.Name, pot.Mesh, pot.Material, false, 1f, 1f);
            _city.Prop(slab.Name, slab.Mesh, slab.Material, false, 1f, 1f);
            _city.Prop(paint.Name, paint.Mesh, paint.Material, true, 1f, 1f);
            _city.House(shed.Name, shed.Mesh, shed.Material, 4, 4);
            yield return Open(_stored, LoadMode.NewGame, "Small town");
            Look(Middle + new Vector3(6f, 34f, -34f), Middle + new Vector3(6f, 0f, 0f));
            yield return PointAway();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);

            // Three boxes in a row, a wall, three planters, a slab with paint on it, and a shed far behind.
            for (int i = 0; i < 3; i++) _boxes.Add(Box(-6f + 3f * i, 0f, 1.5f, 1f));
            StoredObject wall = Box(4f, 0f, 3f, 0.2f);
            for (int i = 0; i < 3; i++) _pots.Add(Put(pot.Name, false, -12f + 5f * i, -7f));
            _slab = Put(slab.Name, false, 24f, 0f);
            _paint = Put(paint.Name, false, 24f, 0f);
            _shed = Put(shed.Name, true, 0f, 90f);
            E.Choose();
            yield return Frames(3);
            Check(Objects.Count == 10, "ten things stand in the city: " + Objects.Count);

            yield return Kinds(wall);
            yield return Alike();
            yield return Behind();
            yield return Taken(planter);
            yield return OneByOne();
            yield return InLayers();

            while (E.CanUndo != null) E.Undo();
            yield return Frames(3);
            Check(Objects.Count == 0 && Layers.Count == 0, "everything can be taken back, also the layers: " + Objects.Count + " and " + Layers.Count);
            yield return Save();
            Check(!_stored.ContainsKey(CityRecord.ObjectsName) || Record.ReadObjects(_stored[CityRecord.ObjectsName], new List<string>()).Count == 0, "and then nothing is stored");
            yield return Leave();
        }

        private StoredObject Box(float x, float z, float wide, float deep)
        {
            S.Make(Kind.Box);
            E.Do(Text.StepSize, delegate(StoredObject o)
            {
                Vector3 now = S.Drawing.BoxOf(o).size;
                Sizing.Stretch(o, S.Drawing.AssetOf(o), new Vector3(wide / now.x, 1.5f / now.y, deep / now.z), Vector3.zero);
                o.Position = new float[] { Middle.x + x, Middle.y, Middle.z + z };
                o.Rotation = new float[] { 0f, 0f, 0f, 1f };
            });
            E.End();
            S.PutOnGround();
            S.Panel.Show(Page.Move);
            return E.Main;
        }

        private StoredObject Put(string name, bool building, float x, float z)
        {
            Asset asset = S.Drawing.Catalog.Find(name, building);
            Color own = asset.Material.HasProperty("_Color") ? asset.Material.color : Color.white;
            E.Put(Text.StepMake, new StoredObject[] { Standing.Make(asset, Middle + new Vector3(x, 0f, z), Quaternion.identity, 1f, asset.Bent ? Color.gray : own) }, null);
            return E.Main;
        }

        private static Vector3 Over(StoredObject o) { return Editor.At(o) + Vector3.up * 0.75f; }

        /// <summary>The row of a list with this name.</summary>
        private UIButton Row(string name) { return Find<UIButton>(Root, delegate(UIButton b) { return b.text == UiKit.Airy(name); }); }

        /// <summary>The small button at the end of a row.</summary>
        private UIButton End(UIButton row)
        {
            return Find<UIButton>(row.parent, delegate(UIButton b) { return b != row && string.IsNullOrEmpty(b.text) && Mathf.Abs(b.relativePosition.y - row.relativePosition.y) < row.height / 2f && b.relativePosition.x > row.relativePosition.x + row.width / 2f; });
        }

        private UIComponent Card { get { return ((UIComponent)typeof(Panel).GetField("_card", Hidden).GetValue(S.Panel)); } }

        /// <summary>Draws a frame around everything but the shed.</summary>
        private IEnumerator Frame()
        {
            // It begins right beside the panel.
            Input.mousePosition = new Vector3(Land.Camera.pixelWidth * 0.215f, Land.Camera.WorldToScreenPoint(Middle + new Vector3(0f, 0f, 14f)).y);
            yield return Frames(2);
            yield return Press(true);
            Vector3 a = Input.mousePosition, b = Land.Camera.WorldToScreenPoint(Middle + new Vector3(30f, 0f, -11f));
            for (int i = 1; i <= 5; i++) { Input.mousePosition = Vector3.Lerp(a, b, i / 5f); yield return Frames(1); }
            yield return Press(false);
            yield return Frames(3);
        }

        private IEnumerator Kinds(StoredObject wall)
        {
            yield return Frame();
            Check(E.Chosen.Count == 9, "a frame chooses what is in it: " + E.Chosen.Count);
            yield return PointAway();
            byte[] before = Now;
            Page tool = S.Panel.Page;
            yield return Point(Card);
            Check(Says(Text.CardHelp), "the card says that it can be clicked");
            yield return Click(Card);
            yield return Frames(2);
            Check(S.Panel.Page == Page.Chosen, "and opens the page with what is chosen");
            yield return Look("1 what is chosen");
            foreach (string name in new string[] { "Planter (large)", Text.Kinds[(int)Kind.Box], Text.Kinds[(int)Kind.Wall], S.NameOf(_slab), S.NameOf(_paint) }) Check(Row(name) != null, name + " is in the list");
            Check(S.Bunches.Count == 5 && S.Bunches[0].Objects.Count == 3 && S.Bunches[4].Objects.Count == 1, "the most of a kind come first");

            yield return Click(End(Row(Text.Kinds[(int)Kind.Wall])));
            yield return Frames(2);
            Check(E.Chosen.Count == 8 && !E.IsChosen(wall) && S.Panel.Page == Page.Chosen, "the cross lets go of a kind: " + E.Chosen.Count);
            yield return Click(Row("Planter (large)"));
            yield return Frames(3);
            Check(Is(_pots.ToArray()), "a click on a kind keeps only that: " + E.Chosen.Count);
            Check(Says(Text.FromWorkshop), "one kind says where it comes from");
            yield return Look("2 one kind");
            yield return Click(Card);
            yield return Frames(2);
            Check(S.Panel.Page == tool && Same(before, Now), "the card goes back to the tool, and nothing in the city is different");

            yield return Click(Card);
            yield return ClickAt(Middle + new Vector3(0f, 0f, 20f));
            yield return Frames(3);
            Check(E.Main == null, "a click beside everything lets go of it");
            yield return ClickAt(Over(_boxes[0]));
            yield return Frames(3);
            Check(Is(_boxes[0]) && S.Panel.Page == tool, "the next thing begins with the tool: " + S.Panel.Page);
        }

        // Others like it

        private IEnumerator Alike()
        {
            E.Do(Text.StepColor, delegate(StoredObject o) { o.Color = new float[] { 1f, 0f, 0f, 1f }; });
            E.End();
            E.Choose(_pots[0]);
            E.Do(Text.StepColor, delegate(StoredObject o) { o.Color = new float[] { 1f, 0f, 0f, 1f }; });
            E.Do(Text.StepPicture, delegate(StoredObject o) { o.HasPicture = true; o.Picture = "Not here/A picture"; });
            E.End();
            E.Choose(_boxes[1]);
            E.Do(Text.StepPicture, delegate(StoredObject o) { o.HasPicture = true; o.Picture = "Not here/A picture"; });
            E.End();

            E.Choose(_boxes[0]);
            yield return Click(Card);
            yield return Frames(2);
            yield return Point(Row(Text.Likes[(int)Alikeness.Color]));
            Check(Says(string.Format(Text.LikesHelp[(int)Alikeness.Color], 2)), "it tells how many have the same color");
            yield return Click(Row(Text.Likes[(int)Alikeness.Color]));
            yield return Frames(2);
            Check(Is(_boxes[0], _pots[0]) && E.Main == _boxes[0], "all with the same color are chosen: " + E.Chosen.Count);
            // The two of them have two kinds.
            yield return Click(Row(Text.Likes[(int)Alikeness.Thing]));
            yield return Frames(2);
            Check(E.Chosen.Count == 6, "all of the same kinds are chosen: " + E.Chosen.Count);
            E.Choose(_boxes[1]);
            yield return Frames(3);
            yield return Click(Row(Text.Likes[(int)Alikeness.Picture]));
            yield return Frames(2);
            Check(Is(_boxes[1], _pots[0]), "all with the same picture are chosen: " + E.Chosen.Count);
            Check(!Row(Text.Likes[(int)Alikeness.Layer]).isEnabled, "without a layer there is nothing to have in common");
            E.Choose(_shed);
            yield return Frames(3);
            yield return Point(Row(Text.Likes[(int)Alikeness.Thing]));
            Check(Says(Text.NoOthers), "it tells when there are no others");
            yield return Click(Card);
            E.Choose();
        }

        /// <summary>Two things behind each other, seen from the camera.</summary>
        private IEnumerator Behind()
        {
            yield return Frames(3);
            // The slab lies under the paint.
            Vector3 place = Middle + new Vector3(24f, 0f, 0f);
            yield return PointAt(place);
            Check(Says(string.Format(Text.ClickFlat, S.NameOf(_paint))), "what lies flat is not dragged by accident");
            byte[] before = Now;
            yield return Pull(place, Middle + new Vector3(14f, 0f, -11f), false);
            Check(Same(before, Now) && E.Main == null, "a drag that begins on it draws a frame: " + E.Chosen.Count);
            yield return ClickAt(place);
            Check(Is(_paint), "the paint is what one points at: " + (E.Main == null ? "nothing" : S.NameOf(E.Main)));
            Input.Keys = Alt;
            yield return ClickAt(place);
            Check(Is(_slab), "Alt and a click take the slab below it: " + (E.Main == null ? "nothing" : S.NameOf(E.Main)));
            yield return ClickAt(place);
            Check(Is(_paint), "and then the paint again: " + (E.Main == null ? "nothing" : S.NameOf(E.Main)));
            Input.Keys = None;
            E.Choose();
        }

        // What the mouse may take

        private IEnumerator Taken(PropInfo planter)
        {
            ushort own = _city.Put(planter, Middle + new Vector3(3f, 0f, -7f), 0f);
            yield return PointAway();
            yield return Frames(3);
            yield return Click(Labeled(Text.CanBeClicked));
            yield return Look("3 what can be clicked");
            Check(Says(Text.Everything), "everything can be clicked as usual");
            Vector3 place = Middle + new Vector3(24f, 0f, 0f), beside = Middle + new Vector3(24f, 0f, 6.5f);
            yield return Click(Row(Text.Sorts[(int)Sort.Decal]));
            yield return Frames(2);
            Check(!S.Takes(Sort.Decal) && Says(string.Format(Text.NotThese, "decals")), "the line tells what is left out");
            yield return ClickAt(place);
            Check(Is(_slab), "without decals a click takes the slab");
            E.Choose();
            yield return Frames(3);
            yield return Click(Row(Text.Sorts[(int)Sort.Surface]));
            yield return ClickAt(beside);
            Check(E.Main == null, "without surfaces it takes nothing there");
            yield return Frame();
            Check(E.Chosen.Count == 7 && !E.IsChosen(_slab) && !E.IsChosen(_paint), "and a frame leaves them out too: " + E.Chosen.Count);
            E.Choose();
            yield return Frames(3);

            Vector3 at = Middle + new Vector3(3f, 0.5f, -7f);
            // The first word of that name is for the props of the game, and the second for objects.
            yield return Click(Row(Text.Sorts[(int)Sort.Prop]));
            yield return ClickAt(at);
            Check(E.Main == null && _city.Has(own), "a prop of the game can be left out");
            yield return ClickAt(Over(_pots[1]));
            Check(Is(_pots[1]), "and an object that looks the same is still taken");
            E.Choose();
            yield return Frames(3);
            yield return Look("4 some left out");
            yield return Wait(1.2f);
            CS1ProceduralObjects.Settings saved = CS1ProceduralObjects.Settings.Load(Controller.FilePath, Log.Write);
            Check(saved.Skip == (1 << (int)Sort.Decal | 1 << (int)Sort.Surface) && !saved.TakeProps && saved.TakeBuildings, "it is remembered: " + saved.Skip);
            foreach (string again in new string[] { Text.Sorts[(int)Sort.Prop], Text.Sorts[(int)Sort.Decal], Text.Sorts[(int)Sort.Surface] }) yield return Click(Row(again));
            yield return Frames(2);
            Check(Says(Text.Everything) && S.Settings.TakeProps && S.Wanted == null, "and can be taken in again");
        }

        private IEnumerator OneByOne()
        {
            E.Choose(_boxes[0], _boxes[1]);
            S.MakeGroup();
            E.Choose();
            yield return Frames(3);
            yield return ClickAt(Over(_boxes[0]));
            Check(Is(_boxes[0], _boxes[1]), "a click chooses the whole group: " + E.Chosen.Count);
            E.Choose();
            yield return Frames(3);
            if (Row(Text.GroupWays[1]) == null) yield return Click(Labeled(Text.CanBeClicked));
            yield return Click(Row(Text.GroupWays[1]));
            yield return ClickAt(Over(_boxes[0]));
            Check(Is(_boxes[0]), "one by one it takes only what one points at: " + E.Chosen.Count);
            E.Choose();
            yield return Frames(3);
            yield return Click(Row(Text.GroupWays[0]));
            Check(!S.Settings.OneByOne, "and whole again");
            yield return Click(Labeled(Text.CanBeClicked));
            E.Undo();
            E.Choose();
            yield return Frames(3);
        }

        // Layers

        private IEnumerator Write(string name)
        {
            UITextField field = UIView.activeComponent as UITextField;
            if (field == null) throw new Exception("There is no field to write in.");
            field.text = name;
            yield return Key(KeyCode.Return);
            yield return Frames(3);
        }

        private IEnumerator InLayers()
        {
            byte[] before = Now;
            E.Choose(_boxes[0], _boxes[1]);
            S.Panel.Show(Page.More);
            yield return Frames(3);
            yield return Click(Labeled(Text.Layer));
            yield return Click(Labeled(Text.NewLayer));
            yield return Frames(2);
            Check(Layers.Count == 1 && UIView.activeComponent is UITextField, "a new layer asks for its name at once");
            yield return Look("5 name of a layer");
            yield return Write("Terminal");
            Check(Layers[0].Name == "Terminal" && _boxes[0].Layer == Layers[0].Id && _boxes[1].Layer == Layers[0].Id, "and gets it: " + Layers[0].Name);
            Check(S.LayerNow == "Terminal", "the page shows it");
            yield return Look("6 in a layer");
            E.Undo();
            Check(Layers[0].Name == string.Format(Text.LayerName, Layers[0].Id), "Undo takes the name back: " + Layers[0].Name);
            E.Undo();
            Check(Layers.Count == 0 && Same(before, Now), "and then the layer, with what was put in it: " + Layers.Count);
            E.Redo();
            E.Redo();
            Check(Layers.Count == 1 && Layers[0].Name == "Terminal" && _boxes[1].Layer == Layers[0].Id, "and both can be done again");

            E.Choose(_pots.ToArray());
            S.NewLayer();
            E.Choose(_shed);
            S.NewLayer();
            E.Choose();
            yield return Frames(3);
            yield return Look("7 three layers");
            Check(Layers.Count == 3 && Row("Terminal") != null, "the start page shows them");
            yield return Click(Row("Terminal"));
            yield return Frames(2);
            yield return Look("8 one is clicked");
            yield return Click(Row(Text.ChooseLayer));
            yield return Frames(2);
            Check(Is(_boxes[0], _boxes[1]), "everything in it can be chosen: " + E.Chosen.Count);
            E.Choose();
            yield return Frames(3);

            yield return Click(Row(Text.MoveDown));
            yield return Frames(2);
            Check(Layers[1].Name == "Terminal", "it moves down in the list");
            yield return Click(Row(Text.MoveUp));
            yield return Frames(2);
            Check(Layers[0].Name == "Terminal", "and up again");
            yield return Click(Row(Text.Rename));
            yield return Write("  Gates ");
            Check(Layers[0].Name == "Gates" && Row("Gates") != null, "it gets another name: " + Layers[0].Name);
            yield return Click(Row(Text.Rename));
            yield return Write("   ");
            Check(Layers[0].Name == "Gates", "but not an empty one");

            // An eye hides everything in it, and Undo leaves that alone.
            yield return Click(End(Row("Gates")));
            yield return Frames(3);
            Check(Layers[0].Hidden, "the eye hides it");
            yield return ClickAt(Over(_boxes[0]));
            Check(E.Main == null, "what is hidden cannot be clicked");
            E.Undo();
            Check(Layers[0].Name == "Terminal" && Layers[0].Hidden, "Undo takes the name back, and it stays hidden");
            yield return Frames(3);
            yield return Shoot("9 hidden");
            uint id = Layers[0].Id;
            byte[] were = Now, wereLayers = LayersNow;
            yield return Click(Row(Text.Remove));
            yield return Frames(3);
            Check(Layers.Count == 2 && _boxes[0].Layer == 0 && _boxes[1].Layer == 0, "a layer can be taken away: " + Layers.Count);
            yield return ClickAt(Over(_boxes[0]));
            Check(Is(_boxes[0]), "and what was in it can be seen again");
            E.Choose();
            E.Undo();
            yield return Frames(3);
            Check(Same(were, Now) && Same(wereLayers, LayersNow) && Layers[0].Id == id, "Undo brings the layer back, hidden as it was");
            yield return ClickAt(Over(_boxes[0]));
            Check(E.Main == null, "and what is in it is hidden again");

            yield return Click(Row("Terminal"));
            if (Row(Text.ChooseLayer) == null) yield return Click(Row("Terminal"));
            yield return Click(Row(Text.ChooseLayer));
            yield return Frames(3);
            Check(!Layers[0].Hidden && Is(_boxes[0], _boxes[1]), "choosing what is in it shows it first");
            yield return Click(Card);
            yield return Frames(2);
            Check(Row(Text.Likes[(int)Alikeness.Layer]).isEnabled, "now they have a layer in common");
            E.Choose(_boxes[1]);
            yield return Frames(3);
            yield return Click(Row(Text.Likes[(int)Alikeness.Layer]));
            yield return Frames(2);
            Check(Is(_boxes[0], _boxes[1]), "all in the same layer are chosen");
            yield return Click(Card);
            E.Choose();

            yield return Save();
            List<StoredLayer> stored = Record.ReadLayers(_stored[CityRecord.LayersName], new List<string>());
            Check(stored.Count == 3 && stored[0].Name == "Terminal", "the layers are stored with the city: " + stored.Count);
            yield return Frames(2);
        }
    }
}
