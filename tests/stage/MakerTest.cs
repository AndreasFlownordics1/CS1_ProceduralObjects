using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using ColossalFramework.UI;
using CS1ProceduralObjects;
using ICities;
using UnityEngine;
using Input = CS1ProceduralObjects.Input;

namespace Bench
{
    /// <summary>Somebody who makes assets says in the asset editor which corners move together.</summary>
    public class MakerTest : HandTest
    {
        private const string Pot = "1179245434.Planter (large)_Data", Net = "1368624040.(JP fence) White Net 16m_Data", Hangar = "1107052193.R69 Airport Hangar_Data", Skid = "767695469.R69 Big Decal Skid Marks_Data";
        /// <summary>The game shows the asset here.</summary>
        private static readonly Vector3 Middle = new Vector3(0f, 60f, 0f);

        private GameCity _city;
        private PropInfo _pot, _net, _skid;
        private BuildingInfo _hangar;
        private ushort _shown;

        private static Maker M { get { return Maker.Current; } }
        private static UIComponent W { get { return UIView.Find(MakerWindow.RootName); } }
        private static Ties T { get { return M.Ties; } }
        private static List<int> Chosen { get { return (List<int>)typeof(Maker).GetField("_chosen", Hidden).GetValue(M); } }
        private static UIButton Named(string word) { return Find<UIButton>(W, delegate(UIButton b) { return b.text == word; }); }
        private static UIButton Icon(string icon) { return Find<UIButton>(W, delegate(UIButton b) { return b.normalFgSprite == icon; }); }
        private static bool Tells(string words) { return Find<UILabel>(W, delegate(UILabel l) { return l.text == UiKit.Airy(words); }) != null; }
        private static int Tied(Material m) { return Ties.Read(m.name).Count; }

        /// <summary>The corner of the asset that is farthest in a direction.</summary>
        private static int Far(float x, float y, float z)
        {
            Vector3 way = new Vector3(x, y, z);
            Vector3[] all = T.Solid.Corners;
            int found = 0;
            for (int i = 1; i < all.Length; i++) if (Vector3.Dot(all[i], way) > Vector3.Dot(all[found], way) + 0.001f) found = i;
            return found;
        }

        private IEnumerator ClickOn(int corner, bool more)
        {
            Input.Keys = more ? new KeyCode[] { KeyCode.LeftControl } : new KeyCode[0];
            yield return ClickAt(Middle + T.Solid.Corners[corner]);
            Input.Keys = new KeyCode[0];
            yield return Frames(2);
        }

        /// <summary>Draws a frame between two places on the screen, as parts of it from the lower left.</summary>
        private IEnumerator Frame(Vector2 from, Vector2 to, string name)
        {
            Vector3 size = new Vector3(Screen.Camera.pixelWidth, Screen.Camera.pixelHeight);
            Input.mousePosition = Vector3.Scale(from, size);
            yield return Frames(2);
            yield return Press(true);
            for (int i = 1; i <= 5; i++) { Input.mousePosition = Vector3.Scale(Vector2.Lerp(from, to, i / 5f), size); yield return Frames(1); }
            if (name != null) yield return Shoot(name);
            yield return Press(false);
        }

        private IEnumerator Shot(string name)
        {
            yield return Frames(3);
            string bad = TooLong(W);
            Check(bad == "", "all texts have room in " + name + bad);
            yield return Shoot(name);
        }

        /// <summary>The game shows another asset.</summary>
        private void Edit(PrefabInfo asset)
        {
            if (_shown != 0) _city.Props.ReleaseProp(_shown);
            PropInfo prop = asset as PropInfo;
            _shown = prop == null ? (ushort)0 : _city.Put(prop, Middle, 0f);
            ToolsModifierControl.toolController.m_editPrefabInfo = asset;
        }

        protected override IEnumerator Play()
        {
            Longest = 200f;
            Ground.Height = delegate { return Middle.y; };
            _city = GameCity.Under(Screen);
            MakeGround(Middle);
            Dictionary<string, Packages.Thing> things = new Dictionary<string, Packages.Thing>();
            foreach (string from in new string[] { "Coop-Bird", "Haneda29" }) foreach (Packages.Thing t in new Packages(Land, Setup[3] + "/bin/bench/" + from + ".assets.bin").Things) things[t.Name] = t;
            _pot = _city.Prop(Pot, things[Pot].Mesh, things[Pot].Material, false, 1f, 1f);
            _net = _city.Prop(Net, things[Net].Mesh, things[Net].Material, false, 1f, 1f);
            _skid = _city.Prop(Skid, things[Skid].Mesh, things[Skid].Material, true, 1f, 1f);
            _hangar = _city.House(Hangar, things[Hangar].Mesh, things[Hangar].Material, 14, 4);
            string plain = _pot.m_material.name;

            yield return Open(new Dictionary<string, byte[]>(), LoadMode.NewAsset, "An asset");
            Look(Middle + new Vector3(2.5f, 4.5f, -7f), Middle + 0.4f * Vector3.up);
            Edit(_pot);
            yield return PointAway();
            Check(M != null && Mod == null && !M.IsOpen && W == null, "in the asset editor nothing is open");
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            Check(M.IsOpen && W != null && ToolsModifierControl.toolController.CurrentTool is ObjectTool, "the key that opens the panel in a city opens the window here");
            Check(T != null && T.Leads.Length == 0 && Tells(Text.TiesNone) && Tells(Text.TieNoGroups), "it knows the corners of the asset: " + (T == null ? 0 : T.Solid.Corners.Length));
            Check(!Named(Text.TieThem).isEnabled && !Named(Text.PartThem).isEnabled && !Icon(UiKit.Undo).isEnabled && Icon(UiKit.Next) == null, "there is nothing to do yet");
            yield return Shot("1 the corners of an asset");

            yield return Two(plain);
            yield return Framed();
            yield return Groups();
            yield return Keys(plain);
            yield return Others();
            yield return Large();
            yield return Off();
            yield return InCity();
        }

        private IEnumerator Two(string plain)
        {
            int left = Far(-1f, 3f, -1.1f), right = Far(1f, 3f, -1.1f);
            yield return ClickOn(left, false);
            Check(Chosen.Count == 1 && Chosen[0] == left && Tells(Text.TiesOne) && !Named(Text.TieThem).isEnabled, "a click chooses a corner: " + (Chosen.Count == 0 ? -1 : Chosen[0]) + " for " + left);
            yield return ClickOn(right, true);
            Check(Chosen.Count == 2 && Chosen[1] == right && Named(Text.TieThem).isEnabled && !Named(Text.PartThem).isEnabled, "with Ctrl there are two");
            yield return PointAway();
            yield return Shot("2 two corners are chosen");
            yield return Click(Named(Text.TieThem));
            Check(T.Leads.Length == 1 && T.LeadOf(right) == left && Tied(_pot.m_material) == 1 && _pot.m_material.name == T.Name, "the button lets them move together, and the asset says so: " + _pot.m_material.name);
            Check(!Named(Text.TieThem).isEnabled && Named(Text.PartThem).isEnabled && Tells(string.Format(Text.TiesGroup, 2)) && Tells(string.Format(Text.TieGroup, 1, 1)), "now they are a group");
            yield return PointAway();
            yield return Shot("3 they move together");
            yield return ClickOn(right, false);
            Check(T.LeadOf(left) == right && Ties.Read(_pot.m_material.name)[0].Length == 2 && Chosen.Count == 2, "a click on the other one lets it lead");
            yield return ClickOn(right, true);
            Check(Chosen.Count == 1 && Chosen[0] == left && T.Leads.Length == 1, "with Ctrl one of them is not chosen any more");
            yield return Click(Icon(UiKit.Undo));
            yield return Click(Icon(UiKit.Undo));
            Check(T.Leads.Length == 0 && _pot.m_material.name == plain && !Icon(UiKit.Undo).isEnabled, "undo takes it out of the asset again: " + _pot.m_material.name);
            yield return Click(Icon(UiKit.Redo));
            yield return Click(Icon(UiKit.Redo));
            Check(T.LeadOf(left) == right && Tied(_pot.m_material) == 1 && !Icon(UiKit.Redo).isEnabled, "and redo puts it back");
            // Beside everything
            Input.mousePosition = new Vector3(Screen.Camera.pixelWidth * 0.9f, Screen.Camera.pixelHeight * 0.3f);
            yield return Frames(2);
            yield return Press(true);
            yield return Press(false);
            Check(Chosen.Count == 0 && Tells(Text.TiesSome) && Tells(string.Format(Text.TieAllGroups, 1)), "a click beside the corners lets go");
        }

        private IEnumerator Framed()
        {
            int before = T.With(Far(-1f, 3f, -1.1f)).Count;
            // Around the foot of its front
            Vector3 low = Land.Camera.WorldToViewportPoint(Middle), high = low;
            foreach (Vector3 c in T.Solid.Corners)
            {
                Vector3 at = Land.Camera.WorldToViewportPoint(Middle + c);
                low = Vector3.Min(low, at);
                high = Vector3.Max(high, at);
            }
            Rect view = Land.Camera.rect;
            Vector2 from = new Vector2(low.x - 0.02f, view.y + view.height * (low.y - 0.02f)), to = new Vector2(high.x + 0.02f, view.y + view.height * Mathf.Lerp(low.y, high.y, 0.13f));
            yield return Frame(from, to, "4 a frame");
            int many = Chosen.Count;
            Check(many > 1 && many < T.Solid.Corners.Length && Tells(string.Format(Text.TiesMany, many)), "a frame chooses all that is in it: " + many + " of " + T.Solid.Corners.Length);
            yield return Key(KeyCode.Return);
            Check(T.Leads.Length == 2 && M.Group != Solid.None && T.With(Chosen[0]).Count == many && before == 2, "Enter lets them move together: " + T.Leads.Length + " groups");
            Input.Keys = new KeyCode[] { KeyCode.LeftControl };
            yield return Frame(new Vector2(from.x, view.y + view.height * (low.y - 0.02f)), new Vector2(to.x, view.y + view.height * (high.y + 0.02f)), null);
            Input.Keys = new KeyCode[0];
            Check(Chosen.Count == T.Solid.Corners.Length, "with Ctrl a frame adds to it");
            yield return Key(KeyCode.Escape);
            Check(Chosen.Count == 0 && M.IsOpen, "Escape lets go of them first");
        }

        private IEnumerator Groups()
        {
            // Some more groups, to see their colors.
            List<int> alone = new List<int>();
            for (int i = 0; i < T.Solid.Corners.Length; i++) if (T.GroupOf(i) == Solid.None) alone.Add(i);
            for (int i = 0; i + 3 < alone.Count; i += 4)
            {
                Chosen.Clear();
                Chosen.AddRange(alone.GetRange(i, 4));
                M.Tie();
            }
            yield return Key(KeyCode.Escape);
            yield return PointAway();
            yield return Shot("5 many groups");
            int all = T.Leads.Length;
            yield return Click(Icon(UiKit.Next));
            Check(M.Group == 0 && Tells(string.Format(Text.TieGroup, 1, all)), "the arrow chooses the first group of " + all);
            yield return Click(Icon(UiKit.Before));
            Check(M.Group == all - 1, "and the other one the last");
            yield return Click(Icon(UiKit.Next));
            yield return Click(Icon(UiKit.Next));
            Check(M.Group == 1, "they go around");
            yield return Shot("6 one of the groups");
        }

        private IEnumerator Keys(string plain)
        {
            int all = T.Leads.Length;
            yield return Key(KeyCode.Delete);
            Check(T.Leads.Length == all - 1, "Delete takes a group apart");
            yield return Key(KeyCode.Z, EventModifiers.Control);
            Check(T.Leads.Length == all, "Ctrl + Z brings it back");
            yield return Key(KeyCode.Y, EventModifiers.Control);
            Check(T.Leads.Length == all - 1, "and Ctrl + Y takes it apart again");
            yield return Key(KeyCode.A, EventModifiers.Control);
            Check(Chosen.Count == T.Solid.Corners.Length, "Ctrl + A chooses every corner");
            yield return Key(KeyCode.G, EventModifiers.Control | EventModifiers.Shift);
            Check(T.Leads.Length == 0 && _pot.m_material.name == plain, "Ctrl + Shift + G takes everything apart");
            yield return Key(KeyCode.G, EventModifiers.Control);
            Check(T.Leads.Length == 1 && T.With(0).Count == T.Solid.Corners.Length, "and Ctrl + G lets all of it move together");
            yield return Key(KeyCode.Z, EventModifiers.Control);
            yield return Key(KeyCode.Z, EventModifiers.Control);
            yield return Key(KeyCode.Escape);
            yield return Key(KeyCode.Escape);
            Check(!M.IsOpen && W == null && ToolsModifierControl.toolController.CurrentTool is DefaultTool, "Escape closes the window when nothing is chosen");
            Check(Tied(_pot.m_material) == all - 1, "the asset still has its groups: " + Tied(_pot.m_material));
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            Check(T.Leads.Length == all - 1 && !T.CanUndo, "and they are there when the window is opened again");
        }

        /// <summary>The player goes on to another asset while the window is open.</summary>
        private IEnumerator Others()
        {
            Edit(_net);
            yield return Frames(3);
            Check(T != null && T.Leads.Length == 0 && T.Solid.Corners.Length > 100 && Chosen.Count == 0, "another asset has its own corners: " + (T == null ? 0 : T.Solid.Corners.Length));
            Look(Middle + new Vector3(6f, 6f, -14f), Middle + 2f * Vector3.up);
            yield return PointAway();
            yield return Shot("7 a fence");
            Edit(_skid);
            yield return Frames(3);
            Check(T == null && Tells(Text.TiesDecal) && Named(Text.TieThem) == null && !Tells(Text.TiesSaved), "a decal has no need for it");
            yield return Shot("8 a decal");
            Edit(Screen.Prefab<TreeInfo>("Tree", delegate { }));
            yield return Frames(3);
            Check(T == null && Tells(Text.TiesOther), "a tree cannot be pulled");
            yield return Key(KeyCode.Return);
            yield return Key(KeyCode.Delete);
            yield return Key(KeyCode.A, EventModifiers.Control);
            yield return ClickAt(Middle);
            yield return Shot("9 a tree");
            Edit(null);
            yield return Frames(3);
            Check(M.IsOpen && T == null && Tells(Text.TiesOther), "nor can nothing");
        }

        private IEnumerator Large()
        {
            Look(Middle + new Vector3(60f, 70f, -110f), Middle + 14f * Vector3.up);
            Stopwatch time = Stopwatch.StartNew();
            _city.Put(_hangar, Middle, 0f, 0);
            Edit(_hangar);
            yield return null;
            yield return null;
            Note("The hangar with its " + T.Solid.Corners.Length + " corners took " + time.ElapsedMilliseconds + " ms.");
            Check(T.Solid.Corners.Length > 2000 && time.ElapsedMilliseconds < 1500, "a large building takes a moment");
            yield return PointAt(Middle + T.Solid.Corners[Far(1f, 0.2f, -1f)]);
            yield return Shot("10 a large building");
            yield return Key(KeyCode.A, EventModifiers.Control);
            time = Stopwatch.StartNew();
            for (int i = 0; i < 20; i++)
            {
                // Seen from somewhere else in each picture
                Land.Camera.transform.position += 0.1f * Vector3.up;
                Land.Camera.Render();
                yield return null;
            }
            float each = time.ElapsedMilliseconds / 20f;
            Check(each < 60f, "and it can be looked at from all sides: " + each.ToString("0.0") + " ms for each picture");
            yield return Key(KeyCode.Return);
            Check(T.Leads.Length == 1 && Ties.Read(_hangar.m_material.name).Count == 1, "all of it can move together");
            yield return Shot("11 all of it");
            yield return Key(KeyCode.Z, EventModifiers.Control);
            Check(Tied(_hangar.m_material) == 0, "and be taken back");
        }

        private IEnumerator Off()
        {
            System.Reflection.MethodInfo edit = typeof(OptionsPage).GetMethod("Edit", Hidden);
            edit.Invoke(null, new object[] { (Action<CS1ProceduralObjects.Settings>)delegate(CS1ProceduralObjects.Settings s) { s.Turn(Function.Ties, false); } });
            yield return Frames(3);
            Check(!M.IsOpen, "it is closed when the function is turned off");
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            Check(!M.IsOpen, "and the key does nothing");
            edit.Invoke(null, new object[] { (Action<CS1ProceduralObjects.Settings>)delegate(CS1ProceduralObjects.Settings s) { s.Turn(Function.Ties, true); CS1ProceduralObjects.Keys.Set(s, Command.Open, new Press(KeyCode.F9, false, true, false)); } });
            yield return Hold(KeyCode.LeftShift, KeyCode.F9);
            Check(M.IsOpen, "another key can open it");
            ToolsModifierControl.SetTool<PropTool>();
            yield return Frames(3);
            Check(!M.IsOpen && ToolsModifierControl.toolController.CurrentTool is PropTool, "taking another tool closes it, and that tool stays");
            ToolsModifierControl.SetTool<DefaultTool>();
            edit.Invoke(null, new object[] { (Action<CS1ProceduralObjects.Settings>)delegate(CS1ProceduralObjects.Settings s) { s.Keys = new CS1ProceduralObjects.Settings.KeyOf[0]; } });
        }

        /// <summary>Whoever uses the asset in a city pulls the corners as one.</summary>
        private IEnumerator InCity()
        {
            Edit(null);
            int groups = Tied(_pot.m_material);
            yield return Leave();
            Check(M == null, "nothing is left when the asset editor is closed");
            yield return Open(new Dictionary<string, byte[]>(), LoadMode.NewGame, "Town");
            Check(M == null && Mod != null, "in a city there is the panel, and not the window");
            // Beside the hangar
            Vector3 place = Middle - 80f * Vector3.forward;
            Look(place + new Vector3(2.5f, 4.5f, -7f), place + 0.4f * Vector3.up);
            int pot = Api.Make(Pot, false, place, Quaternion.identity);
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            Api.Chosen = new int[] { pot };
            S.Panel.Show(Page.Size);
            S.Shaper.Take(Grasp.Corners);
            yield return PointAway();
            Asset asset = Mod.Drawing.AssetOf(E.Main);
            Solid each = new Solid(null, asset.Form.Points, asset.Form.Triangles, asset.Real, null, null);
            Check(groups > 1 && S.Shaper.IsOn && S.Shaper.Solid.Corners.Length < each.Corners.Length, "the corners are pulled as the maker has said: " + S.Shaper.Solid.Corners.Length + " in place of " + each.Corners.Length);
            yield return Shoot("12 in a city");
            yield return Leave();
        }
    }
}
