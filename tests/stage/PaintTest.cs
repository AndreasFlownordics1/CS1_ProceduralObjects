using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ColossalFramework.UI;
using CS1ProceduralObjects;
using ICities;
using UnityEngine;

namespace Bench
{
    /// <summary>Pictures that are painted on the ground, and what new things begin with.</summary>
    public class PaintTest : HandTest
    {
        private static readonly Vector3 Middle = new Vector3(0f, 60f, 0f);
        private const string Hatched = "775511559.Hatched Marking 01 - part 2_Data", Skid = "767695469.R69 Big Decal Skid Marks_Data", Tiles = "2040732427.nn4 ConcPed Decal 8m_Data", PotName = "1179245434.Planter (large)_Data";
        private readonly Dictionary<string, byte[]> _stored = new Dictionary<string, byte[]>();
        private readonly Dictionary<string, Packages.Thing> _things = new Dictionary<string, Packages.Thing>();
        private GameCity _city;

        protected override IEnumerator Play()
        {
            Longest = 250f;
            Ground.Height = delegate { return Middle.y; };
            _city = GameCity.Under(Screen);
            MakeGround(Middle);
            foreach (string from in new string[] { "Coop-Bird", "Haneda29" }) foreach (Packages.Thing t in new Packages(Land, Setup[3] + "/bin/bench/" + from + ".assets.bin").Things) _things[t.Name] = t;
            PropInfo hatched = Decal(Hatched), skid = Decal(Skid), tiles = Decal(Tiles);
            yield return Open(_stored, LoadMode.NewGame, "Small town");
            Look(Middle + new Vector3(0f, 26f, -26f), Middle);
            yield return PointAway();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);

            yield return Sizes(hatched, skid, tiles);
            yield return Larger(hatched);
            yield return Cut();
            yield return Side();
            yield return Mirrored();
            yield return Slope(hatched);
            yield return Landing();
            yield return Stored();
            yield return NewThings();
            yield return Leave();
        }

        private PropInfo Decal(string name)
        {
            Packages.Thing t = _things[name];
            return _city.Prop(t.Name, t.Mesh, t.Material, true, 1f, 1f);
        }

        private StoredObject Lay(string name, float x, float z)
        {
            Asset asset = S.Drawing.Catalog.Find(name, false);
            E.Put(Text.StepMake, new StoredObject[] { Standing.Make(Mod.Settings, asset, Middle + new Vector3(x, 0f, z), Quaternion.identity, 1f, asset.Material.color) }, null);
            return E.Main;
        }

        /// <summary>The material an object is shown with.</summary>
        private Material Seen(StoredObject o)
        {
            IDictionary all = (IDictionary)typeof(Drawing).GetField("_objects", Hidden).GetValue(S.Drawing);
            object shown = all[o];
            return ((Look)shown.GetType().GetField("Look", Hidden | BindingFlags.Public).GetValue(shown)).Material;
        }

        private Bounds BoxNow { get { return S.Drawing.BoxOf(E.Main); } }

        /// <summary>Which part of its picture is painted at a place on the map.</summary>
        private Vector2 PictureAt(StoredObject o, Vector3 place)
        {
            Vector3 p = Quaternion.Inverse(Editor.Facing(o)) * (place - Editor.At(o));
            Vector4 size = Seen(o).GetVector("_DecalSize"), times = Seen(o).GetVector("_DecalTiling");
            return new Vector2((p.x / size.x + 0.5f) * times.x, (p.z / size.z + 0.5f) * times.z);
        }

        private IEnumerator Sizes(PropInfo hatched, PropInfo skid, PropInfo tiles)
        {
            Asset a = S.Drawing.Catalog.Find(Hatched, false), b = S.Drawing.Catalog.Find(Skid, false), c = S.Drawing.Catalog.Find(Tiles, false);
            Check(Near(a.PaintSize, new Vector3(4f, 8f, 16f), 0.1f) && Near(b.PaintSize, new Vector3(64f, 8f, 64f), 0.1f), "large decals tell how large they are: " + a.PaintSize + " " + b.PaintSize);
            Check(c.PaintSize == new Vector3(8f, 4f, 8f) && c.PaintTimes == new Vector3(4f, 0f, 4f), "and the others have it in their material: " + c.PaintSize + " " + c.PaintTimes);
            StoredObject one = Lay(Hatched, -8f, 0f);
            Vector4 size = Seen(one).GetVector("_DecalSize");
            Check(Near(size, a.PaintSize, 0.01f) && a.Material.GetVector("_DecalSize") == new Vector4(8f, 4f, 8f, 0f), "ours is painted in that size, and the game's own material is left alone: " + size);
            Check(Sizing.IsFlat(one, a) && Mathf.Abs(BoxNow.max.y - 0.008f) < 1e-4f, "a new one on even ground only paints the ground: " + BoxNow.max.y);
            Lay(Tiles, 4f, 4f);
            yield return Look("1 decals in their own size");
            Check(Says("8 x 8 m"), "only its two sides are told");
            while (E.CanUndo != null) E.Undo();
        }

        private IEnumerator Larger(PropInfo hatched)
        {
            ushort number = _city.Put(hatched, Middle, 0f);
            yield return Frames(2);
            S.Panel.Show(Page.Size);
            yield return ClickAt(Middle + new Vector3(0f, 0f, 2f));
            yield return Frames(3);
            Check(E.Main != null && E.Main.Asset == Hatched && _city.Has(number), "a decal of the game can be chosen where it is seen");
            Check(Labeled(Text.PaintSides) != null && Labeled(Text.PaintHeight) != null && Labeled(Text.HeightName) == null, "the page is made for decals");
            yield return TypeIn(Text.WidthName, "8");
            Check(E.Main.Painted != null && Mathf.Abs(E.Main.Painted[0] - 2f) < 0.001f && E.Main.Painted[2] == 1f && Mathf.Abs(BoxNow.size.x - 8f) < 0.01f, "it gets twice as wide with its picture");
            Check(Near(Seen(E.Main).GetVector("_DecalSize"), new Vector3(8f, 8f, 16f), 0.1f), "and is shown that way: " + Seen(E.Main).GetVector("_DecalSize"));
            Check(Near(Editor.At(E.Main), Middle, 0.02f) && Sizing.IsFlat(E.Main, S.Drawing.AssetOf(E.Main)), "it stays in its place, and flat");
            yield return Look("2 twice as wide");
            yield return TypeIn(Text.PaintHeight, "12");
            Check(Mathf.Abs(BoxNow.size.y - 12f) < 0.01f && Mathf.Abs(BoxNow.max.y - 0.008f) < 1e-4f, "it can paint further down: " + BoxNow.min.y + " to " + BoxNow.max.y);
            E.Undo();
            E.Undo();
            yield return Frames(3);
            Check(City.Record.Objects.Count == 0 && _city.PropCount == 1, "and it can all be taken back");
            // The game's own is painted in the usual size as long as no mod tells it better.
            _city.Props.ReleaseProp(number);
            Lay(Hatched, 0f, 0f);
        }

        private IEnumerator Cut()
        {
            StoredObject o = E.Main;
            S.Panel.Show(Page.Size);
            yield return Frames(3);
            yield return Click(Labeled(Text.PaintNames[1]));
            yield return Frames(3);
            Check(Mod.Settings.CutDecals, "a picture can be cut");
            yield return TypeIn(Text.WidthName, "2");
            Check(o.Painted == null && Mathf.Abs(BoxNow.size.x - 2f) < 0.01f && Near(Seen(o).GetVector("_DecalSize"), new Vector3(4f, 8f, 16f), 0.1f), "then the picture keeps its size");
            yield return Look("3 cut to half the width");
            yield return TypeIn(Text.WidthName, "30");
            Check(Mathf.Abs(BoxNow.size.x - 4f) < 0.05f, "and there is nothing outside it to show: " + BoxNow.size.x);
            E.Undo();
            E.Undo();
            yield return Click(Labeled(Text.PaintNames[0]));
            yield return Frames(3);
            Check(!Mod.Settings.CutDecals, "and it can follow the size again");
        }

        private IEnumerator Side()
        {
            StoredObject o = E.Main;
            Vector3 left = Middle + new Vector3(-2f, 0f, 0f), right = Middle + new Vector3(2f, 0f, 0f);
            Vector2 leftWas = PictureAt(o, left), rightWas = PictureAt(o, right);
            yield return Pull(right, right + new Vector3(3f, 0f, 0f), false);
            yield return Frames(2);
            float wide = BoxNow.size.x;
            Vector2 leftNow = PictureAt(o, left), rightNow = PictureAt(o, left + new Vector3(wide, 0f, 0f));
            Check(Mathf.Abs(wide - 7f) < 0.2f, "a side can be pulled: " + wide);
            Check((leftNow - leftWas).magnitude < 0.005f && (rightNow - rightWas).magnitude < 0.005f, "the picture goes along, and the other side stays where it is: " + leftNow + " " + rightNow);
            yield return Look("4 a side pulled out");
            E.Undo();
            // The same from the other side, on one that is turned.
            E.Do(Text.StepTurn, delegate(StoredObject x) { Quaternion q = Quaternion.Euler(0f, 30f, 0f); x.Rotation = new float[] { q.x, q.y, q.z, q.w }; });
            E.End();
            Vector3 way = Quaternion.Euler(0f, 30f, 0f) * Vector3.forward;
            Vector3 near = Middle - way * 8f, far = Middle + way * 8f;
            Vector2 was = PictureAt(o, far);
            Bounds b = BoxNow;
            S.Stretch(2, 4f, new Vector3(b.center.x, b.center.y, b.max.z));
            E.End();
            Check((PictureAt(o, far) - was).magnitude < 0.005f && Mathf.Abs(BoxNow.size.z - 4f) < 0.01f && Vector3.Distance(Editor.At(o), Middle + way * 6f) < 0.05f, "also when it is turned: " + PictureAt(o, far) + " " + Editor.At(o));
            E.Undo();
            E.Undo();
            yield return Frames(2);
        }

        private IEnumerator Mirrored()
        {
            StoredObject o = E.Main;
            Vector3 beside = Middle + new Vector3(0.7f, 0f, 1f), other = Middle + new Vector3(-0.7f, 0f, 1f);
            Vector2 was = PictureAt(o, beside);
            yield return Shoot("5 before the mirror");
            S.Mirror();
            yield return Frames(3);
            Vector2 now = PictureAt(o, other);
            // The picture goes on for ever, so whole ones do not count.
            Check(Mathf.Abs(Mathf.DeltaAngle(was.x * 360f, now.x * 360f)) < 1f && Mathf.Abs(Mathf.DeltaAngle(was.y * 360f, now.y * 360f)) < 1f, "left and right have changed places: " + was + " " + now);
            yield return Look("6 mirrored");
            S.Mirror();
            yield return Frames(3);
            Check(o.Painted == null, "and twice is nothing");
            E.Undo();
            E.Undo();
        }

        private IEnumerator Slope(PropInfo hatched)
        {
            Ground.Height = delegate(Vector3 p) { return Middle.y + p.z * 0.05f; };
            StoredObject o = Lay(Hatched, 12f, 0f);
            Asset asset = S.Drawing.AssetOf(o);
            Check(!Sizing.IsFlat(o, asset), "on a slope a new one paints as far up as its asset does: " + BoxNow.max.y);
            S.Panel.Show(Page.More);
            yield return Frames(3);
            Check(Labeled(Text.OnlyGround) != null && Labeled(Text.Shadow) == null && Labeled(Text.InsideOut) == null, "only what means something for a decal is there");
            yield return Look("7 more about a decal");
            S.SetFlat(true);
            Check(Sizing.IsFlat(o, asset), "it can be made flat");
            S.SetFlat(false);
            Check(Mathf.Abs(BoxNow.max.y - 4f) < 0.01f && Mathf.Abs(BoxNow.min.y + 4f) < 0.01f, "and high again: " + BoxNow.min.y + " to " + BoxNow.max.y);
            Ground.Height = delegate { return Middle.y; };
            Mod.Change(delegate(CS1ProceduralObjects.Settings s) { s.FlatDecals = false; });
            Check(!Sizing.IsFlat(Lay(Hatched, -12f, 0f), asset), "the player can have it that way every time");
            Mod.Change(delegate(CS1ProceduralObjects.Settings s) { s.FlatDecals = true; });
            while (E.CanUndo != null) E.Undo();
        }

        /// <summary>The game only paints decals on the ground, on roads and on what has the shader of a road.</summary>
        private IEnumerator Landing()
        {
            StoredObject o = Lay(Hatched, 0f, 0f);
            E.Put(Text.StepMake, new StoredObject[] { new StoredObject { Kind = StoredObject.Prop, Asset = Shapes.Cube, Form = StoredObject.AssetForm, Position = new float[] { -12f, Middle.y, 0f }, Rotation = new float[] { 0f, 0f, 0f, 1f }, RenderDistance = 1000f } }, null);
            StoredObject box = E.Main;
            float top = BoxNow.max.y + Middle.y;
            const string name = "1258123334.R69 Ploppable Asphalt Square4_Data";
            Packages.Thing thing = _things[name];
            _city.Prop(thing.Name, thing.Mesh, thing.Material, false, 1f, 1f);
            StoredObject road = Lay(name, 14f, 0f);
            E.Do(Text.StepMove, delegate(StoredObject x) { x.Position = new float[] { x.Position[0], Middle.y + 3f, x.Position[2] }; });
            E.End();
            yield return Frames(3);
            Check(S.Drawing.AssetOf(road).TakesPaint && !S.Drawing.AssetOf(box).TakesPaint, "decals can be painted on " + name + " and not on a box");
            E.Choose(o);
            Check(Mathf.Abs(Lands(-12f) - Middle.y) < 0.01f, "a decal goes through the roof of a box to the ground: " + Lands(-12f));
            Check(Lands(14f) > Middle.y + 2.5f, "and lands on a surface: " + Lands(14f));
            E.Choose(road);
            Check(Mathf.Abs(Lands(-12f) - top) < 0.01f, "other things land on the box: " + Lands(-12f));
            E.Choose(o);
            S.Panel.Show(Page.Move);
            yield return Look("8 moving a decal");
            Check(Labeled(Text.Follows) != null, "the choice of what it follows is there once");
            while (E.CanUndo != null) E.Undo();
            yield return Frames(2);
        }

        private float Lands(float x)
        {
            Vector3 at;
            return S.Meets(new Ray(Middle + new Vector3(x, 30f, 0.5f), Vector3.down), new List<Standing>(), false, out at) ? at.y : float.NaN;
        }

        private IEnumerator Stored()
        {
            StoredObject o = Lay(Hatched, 0f, 0f);
            S.Stretch(0, 6f, null);
            E.End();
            float[] painted = o.Painted;
            yield return Save();
            yield return Leave();
            yield return Open(_stored, LoadMode.LoadGame, "Small town");
            o = City.Record.Objects[0];
            Check(o.Painted != null && o.Painted[0] == painted[0] && Near(((Look)Look(o)).Material.GetVector("_DecalSize"), new Vector3(6f, 8f, 16f), 0.1f), "the size of the picture is saved with the city");
            yield return PointAway();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            E.Choose(o);
            S.Delete();
        }

        private object Look(StoredObject o)
        {
            IDictionary all = (IDictionary)typeof(Drawing).GetField("_objects", Hidden).GetValue(Mod.Drawing);
            return all[o].GetType().GetField("Look", Hidden | BindingFlags.Public).GetValue(all[o]);
        }

        private IEnumerator NewThings()
        {
            Mod.Change(delegate(CS1ProceduralObjects.Settings s) { s.NewFar = 500; s.KeepColor = false; });
            S.Make(Kind.Box);
            Check(E.Main.RenderDistance == 500f && E.Main.FixedRenderDistance, "new things are seen from as far away as the player wants");
            Packages.Thing pot = _things[PotName];
            Asset asset = S.Drawing.Catalog.Find(_city.Prop(pot.Name, pot.Mesh, pot.Material, false, 1f, 1f, Color.red, Color.red).name, false);
            StoredObject o = Standing.Make(Mod.Settings, asset, Middle, Quaternion.identity, 1f, Color.red);
            Check(o.Color == null && o.RenderDistance == 500f, "and without the color they had");
            Mod.Change(delegate(CS1ProceduralObjects.Settings s) { s.NewFar = 0; s.KeepColor = true; });
            o = Standing.Make(Mod.Settings, asset, Middle, Quaternion.identity, 1f, Color.red);
            Check(o.Color != null && !o.FixedRenderDistance, "or as they are in the city");
            yield return Frames(2);
        }
    }
}
