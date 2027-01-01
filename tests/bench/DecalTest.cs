using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CS1ProceduralObjects;
using UnityEditor;
using UnityEngine;

namespace Bench
{
    /// <summary>
    /// Paints the decals of two old cities on a floor: with the asset's own box, as the game does, and with ours. The pictures have to be the
    /// same, and a decal that has been stretched has to look as if its asset had been made larger.
    /// </summary>
    public static class DecalTest
    {
        private const int Width = 960, Height = 540;
        private static readonly StringBuilder Said = new StringBuilder();
        private static readonly Vector3 Place = new Vector3(0f, 60f, 0f);
        private static int _failed;

        private static void Say(string line) { Said.AppendLine(line); }
        private static void Check(bool ok, string line) { if (!ok) _failed++; Say((ok ? "ok      " : "FAILED  ") + line); }

        public static void Run()
        {
            try { All(); Say(_failed == 0 ? "PASSED" : _failed + " FAILED"); }
            catch (Exception e) { _failed++; Say("FAILED: " + e); }
            File.WriteAllText("test.txt", Said.ToString());
            EditorApplication.Exit(_failed == 0 ? 0 : 1);
        }

        private static void All()
        {
            Stage stage = new Stage();
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.position = Place;
            floor.transform.localScale = new Vector3(40f, 1f, 40f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = Stage.Floor(new Color(0.45f, 0.45f, 0.42f));
            List<string> done = new List<string>();
            foreach (string city in new string[] { "Haneda29", "Coop-Bird" })
            {
                Packages packages = new Packages(stage, "../" + city + ".assets.bin");
                PictureIndex index = PictureIndex.None;
                foreach (Packages.Thing t in packages.Things) if (t.Decal && !done.Contains(t.Name)) { done.Add(t.Name); One(stage, packages, new Pictures(delegate { return index; }), t); }
            }
            Check(done.Count > 20, done.Count + " decals");
        }

        private static Vector3 Rgb(Material m, string name) { Color c = m.GetColor(name) * 255f; return new Vector3(Mathf.Round(c.r), Mathf.Round(c.g), Mathf.Round(c.b)); }

        private static void One(Stage stage, Packages packages, Pictures pictures, Packages.Thing thing)
        {
            Bounds box = thing.Mesh.bounds;
            float far = Mathf.Max(box.size.x, box.size.z) * 2.2f;
            stage.Camera.transform.position = Place + new Vector3(0f, far, -far * 0.6f);
            stage.Camera.transform.LookAt(Place);
            Color[] empty = stage.Shoot(Width, Height, null);

            // As the game does it. Large decals carry their size in their colors, and two known mods give it to the material.
            Material material = new Material(thing.Material);
            if (Rgb(material, "_ColorV0") == new Vector3(12f, 34f, 56f))
            {
                material.SetVector("_DecalSize", Rgb(material, "_ColorV1"));
                material.SetVector("_DecalTiling", Rgb(material, "_ColorV2"));
            }
            material.SetFloat("_FadeDistanceFactor", 1e-6f);
            string file = "decal " + thing.Name.Replace(".", " ");
            Color[] game = Game(stage, thing.Mesh, material, file + " game");
            int shown, different;
            Stage.Compare(game, empty, 0.004f, out shown);
            Check(shown > 200, thing.Name + ": the game paints " + shown + " pixels; color " + material.color + " size " + material.GetVector("_DecalSize") + " times " + material.GetVector("_DecalTiling") + " box " + box.min + " to " + box.max + " words " + string.Join(" ", material.shaderKeywords));

            Asset asset = packages.Find(thing.Name, false);
            StoredObject o = new StoredObject { Id = 1, Kind = StoredObject.Prop, Asset = thing.Name, Position = new float[] { Place.x, Place.y, Place.z }, Rotation = new float[] { 0f, 0f, 0f, 1f }, Form = StoredObject.AssetForm, RenderDistance = 1000f };
            string said = Stage.Compare(game, Ours(stage, packages, pictures, o, file + " ours"), 0.01f, out different);
            Check(different < shown / 200, "  ours: " + said);
            Sizing.Flatten(o, asset);
            said = Stage.Compare(game, Ours(stage, packages, pictures, o, file + " flat"), 0.01f, out different);
            Check(different < shown / 50, "  only on the ground: " + said);

            // One and a half times as wide.
            Mesh wide = UnityEngine.Object.Instantiate(thing.Mesh);
            wide.vertices = Array.ConvertAll<Vector3, Vector3>(wide.vertices, delegate(Vector3 v) { return new Vector3(v.x * 1.5f, v.y, v.z); });
            wide.RecalculateBounds();
            Vector4 size = material.GetVector("_DecalSize");
            size.x *= 1.5f;
            material.SetVector("_DecalSize", size);
            Color[] larger = Game(stage, wide, material, file + " wide game");
            Sizing.Stretch(o, asset, new Vector3(1.5f, 1f, 1f), Vector3.zero);
            said = Stage.Compare(larger, Ours(stage, packages, pictures, o, file + " wide ours"), 0.01f, out different);
            Check(different < shown / 50, "  wider: " + said);
            UnityEngine.Object.DestroyImmediate(wide);
        }

        private static Color[] Game(Stage stage, Mesh mesh, Material material, string file)
        {
            GameObject o = new GameObject("Decal");
            o.transform.position = Place;
            o.AddComponent<MeshFilter>().sharedMesh = mesh;
            o.AddComponent<MeshRenderer>().sharedMaterial = material;
            Color[] seen = stage.Shoot(Width, Height, file);
            UnityEngine.Object.DestroyImmediate(o);
            return seen;
        }

        private static Color[] Ours(Stage stage, Packages packages, Pictures pictures, StoredObject o, string file)
        {
            Drawing drawing = new Drawing(packages, pictures);
            drawing.Add(o);
            drawing.Build(float.MaxValue);
            drawing.Watch(stage.Camera.transform.position, false);
            Color[] seen = stage.Shoot(Width, Height, file);
            drawing.Close();
            return seen;
        }
    }
}
