using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using CS1ProceduralObjects;
using UnityEditor;
using UnityEngine;

namespace Bench
{
    /// <summary>
    /// Draws a real old city twice: one thing at a time as the old mod did, and joined as ours does. The pictures have to be the same, and ours
    /// has to be quicker.
    /// </summary>
    public static class CityTest
    {
        private const int Width = 1280, Height = 720;
        private static readonly StringBuilder Said = new StringBuilder();
        private static int _failed;

        private static void Say(string line) { Said.AppendLine(line); }
        private static void Check(bool ok, string line) { if (!ok) _failed++; Say((ok ? "ok      " : "FAILED  ") + line); }

        public static void Run()
        {
            try
            {
                City("Haneda29");
                City("Coop-Bird");
                Say(_failed == 0 ? "PASSED" : _failed + " FAILED");
            }
            catch (Exception e) { _failed++; Say("FAILED: " + e); }
            File.WriteAllText("test.txt", Said.ToString());
            EditorApplication.Exit(_failed == 0 ? 0 : 1);
        }

        private static float Memory() { return GC.GetTotalMemory(true) / 1048576f; }

        private static void City(string city)
        {
            Say(city);
            Stage stage = new Stage();
            Stopwatch time = Stopwatch.StartNew();
            Packages packages = new Packages(stage, "../" + city + ".assets.bin");
            Say("Packages read in " + time.ElapsedMilliseconds + " ms, pictures " + packages.PictureBytes / 1048576 + " MB");
            List<StoredObject> objects = Record.ReadObjects(File.ReadAllBytes("../../../old/cities/" + city + ".objects.bin"), new List<string>());

            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + "/Colossal Order/Cities_Skylines/ProceduralObjects/";
            PictureIndex index = null;
            Pictures pictures = new Pictures(delegate
            {
                if (index != null) return index;
                Stopwatch t = Stopwatch.StartNew();
                index = new PictureIndex(new string[] { local + "Textures" }, local + "Fonts", Directory.GetDirectories("C:/Program Files (x86)/Steam/steamapps/workshop/content/255710"));
                Say("The list of pictures and fonts took " + t.ElapsedMilliseconds + " ms");
                return index;
            });

            // In the game the list is made in the background while the city loads.
            pictures.Fonts.Find("Arial");
            float before = Memory();
            time = Stopwatch.StartNew();
            pictures.Learn(objects);
            Say("Looked at the fields in " + time.ElapsedMilliseconds + " ms");
            time = Stopwatch.StartNew();
            foreach (StoredObject o in objects)
            {
                Asset asset = packages.Find(o.Asset, o.Kind == StoredObject.Building);
                if (asset != null && asset.Form == null) Say("No shape: " + o.Asset);
            }
            Say("Read the shapes of the assets in " + time.ElapsedMilliseconds + " ms");
            time = Stopwatch.StartNew();
            Drawing drawing = new Drawing(packages, pictures);
            int gone = 0;
            foreach (StoredObject o in objects) if (!drawing.Add(o)) gone++;
            long added = time.ElapsedMilliseconds;
            Say("Taken in after " + added + " ms: " + drawing.Shows + " shown, " + gone + " whose asset is not here, " + drawing.Looks + " looks, " + pictures.Count + " pictures of " + pictures.Bytes / 1048576 + " MB");
            drawing.Build(float.MaxValue);
            Say("Built after " + time.ElapsedMilliseconds + " ms: " + drawing.Meshes + " meshes");
            pictures.Rest();
            foreach (string p in pictures.Problems) Say("  picture: " + p);
            Say("Memory for it, without the graphics card: " + (Memory() - before).ToString("0.0") + " MB");

            // Every object, wherever it is seen from.
            drawing.Far = 1000f;
            Vector3[][] views = Views(objects, packages);
            Color air = stage.Camera.backgroundColor.linear;
            GameObject[] ours = Roots();
            List<Color[]> seen = new List<Color[]>();
            for (int i = 0; i < views.Length; i++)
            {
                Look(stage, views[i]);
                drawing.Watch(stage.Camera.transform.position, false);
                seen.Add(stage.Shoot(Width, Height, city + " ours " + i));
            }
            float[] cost = Cost(stage, views, drawing);
            foreach (GameObject g in ours) g.SetActive(false);

            time = Stopwatch.StartNew();
            GameObject old = OneByOne(objects, packages, pictures);
            Say("One by one: " + old.transform.childCount + " things in " + time.ElapsedMilliseconds + " ms");
            for (int i = 0; i < views.Length; i++)
            {
                Look(stage, views[i]);
                Color[] single = stage.Shoot(Width, Height, city + " single " + i);
                int different;
                string said = Stage.Compare(seen[i], single, 0.02f, out different);
                Difference(seen[i], single, city + " difference " + i);
                int there = 0;
                foreach (Color c in single) if (Mathf.Abs(c.r - air.r) + Mathf.Abs(c.g - air.g) + Mathf.Abs(c.b - air.b) > 0.01f) there++;
                // The whole city from far away shows very little when the objects are small.
                Check(different < Width * Height / 200 && (i < 2 || there > Width * Height / 50), "view " + i + ": " + said + ", " + there + " show something");
            }
            float[] costOld = Cost(stage, views, null);
            old.SetActive(false);
            float[] empty = Cost(stage, views, null);
            UnityEngine.Object.DestroyImmediate(old);
            for (int i = 0; i < views.Length; i++) Say("view " + i + ": a frame takes " + cost[i].ToString("0.00") + " ms with ours, " + costOld[i].ToString("0.00") + " ms one by one, " + empty[i].ToString("0.00") + " ms with nothing there");

            foreach (GameObject g in ours) g.SetActive(true);
            Look(stage, views[0]);
            drawing.Watch(stage.Camera.transform.position, false);
            long bytes = GC.GetTotalMemory(false);
            time = Stopwatch.StartNew();
            for (int i = 0; i < 1000; i++) drawing.Watch(stage.Camera.transform.position + Vector3.up * (i % 7), false);
            Check(GC.GetTotalMemory(false) == bytes, "looking at what can be seen takes " + (time.Elapsed.TotalMilliseconds / 1000.0).ToString("0.000") + " ms and no new memory");
            drawing.Close();
            pictures.Close();
            Check(Roots().Length == ours.Length - 1, "everything is gone afterwards");
            UnityEngine.Object.DestroyImmediate(stage.Camera.gameObject);
            UnityEngine.Object.DestroyImmediate(stage.Sun.gameObject);
        }

        private static GameObject[] Roots()
        {
            List<GameObject> found = new List<GameObject>();
            foreach (GameObject g in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) if (g.GetComponent<Camera>() == null && g.GetComponent<Light>() == null) found.Add(g);
            return found.ToArray();
        }

        private static Vector3 Position(StoredObject o) { return new Vector3(o.Position[0], o.Position[1], o.Position[2]); }

        private static void Look(Stage stage, Vector3[] view)
        {
            stage.Camera.transform.position = view[0];
            stage.Camera.transform.LookAt(view[1]);
        }

        /// <summary>From above, and close to the places where most objects stand.</summary>
        private static Vector3[][] Views(List<StoredObject> objects, Packages packages)
        {
            Dictionary<string, List<Vector3>> squares = new Dictionary<string, List<Vector3>>();
            Vector3 middle = Vector3.zero;
            foreach (StoredObject o in objects)
            {
                Vector3 p = Position(o);
                middle += p / objects.Count;
                string key = Mathf.Floor(p.x / 100f) + " " + Mathf.Floor(p.z / 100f);
                if (!squares.ContainsKey(key)) squares[key] = new List<Vector3>();
                squares[key].Add(p);
            }
            List<List<Vector3>> busy = new List<List<Vector3>>(squares.Values);
            busy.Sort(delegate(List<Vector3> a, List<Vector3> b) { return b.Count.CompareTo(a.Count); });
            List<Vector3[]> views = new List<Vector3[]>();
            views.Add(new Vector3[] { middle + new Vector3(0f, 1800f, -2200f), middle });
            views.Add(new Vector3[] { middle + new Vector3(900f, 400f, 900f), middle });
            for (int i = 0; i < 8; i++)
            {
                Vector3 at = Vector3.zero;
                foreach (Vector3 p in busy[i * 3]) at += p / busy[i * 3].Count;
                float turn = i * 0.8f, far = 25f + i * 20f;
                views.Add(new Vector3[] { at + new Vector3(Mathf.Sin(turn) * far, 8f + far * 0.4f, Mathf.Cos(turn) * far), at });
            }
            string[] signs = { "2667019200.Steelplate x_Data", "2758476138.ATSB 3_Data", "2758476138.ATSB 9_Data", "2667019200.Steelplate x_Data", "2758476138.ATSB 5_Data" };
            for (int i = 0, k = 0; i < objects.Count && k < signs.Length; i += 37)
            {
                int at = i;
                while (at < objects.Count && (objects[at].Asset != signs[k] || !Painter.Any(objects[at].Fields))) at++;
                if (at == objects.Count) break;
                views.Add(InFront(objects[at], packages.Find(signs[k++], false)));
                i = at;
            }
            return views.ToArray();
        }

        /// <summary>Straight in front of the largest side of an object.</summary>
        private static Vector3[] InFront(StoredObject o, Asset asset)
        {
            Form f = Shaping.Of(o, asset.Form, asset.Known, true) ?? asset.Form;
            Quaternion turn = new Quaternion(o.Rotation[0], o.Rotation[1], o.Rotation[2], o.Rotation[3]);
            Vector3 side = Vector3.up, low = f.Points[0], high = low;
            float largest = 0f;
            foreach (Vector3 p in f.Points) { low = Vector3.Min(low, p); high = Vector3.Max(high, p); }
            foreach (Vector3 to in new Vector3[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                float sum = 0f;
                for (int t = 0; t < f.Triangles.Length; t += 3)
                {
                    Vector3 a = f.Points[f.Triangles[t]];
                    sum += Mathf.Max(0f, Vector3.Dot(Vector3.Cross(f.Points[f.Triangles[t + 1]] - a, f.Points[f.Triangles[t + 2]] - a), to));
                }
                if (sum <= largest) continue;
                largest = sum;
                side = to;
            }
            Vector3 middle = Position(o) + turn * ((low + high) / 2f);
            return new Vector3[] { middle + turn * side * Mathf.Max(1.5f, (high - low).magnitude * 1.1f) + Vector3.up * 0.05f, middle };
        }

        /// <summary>How long the computer works on a frame, not counting what the graphics card does afterwards.</summary>
        private static float[] Cost(Stage stage, Vector3[][] views, Drawing drawing)
        {
            float[] cost = new float[views.Length];
            RenderTexture target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGBHalf);
            stage.Camera.targetTexture = target;
            for (int i = 0; i < views.Length; i++)
            {
                Look(stage, views[i]);
                double best = double.MaxValue;
                for (int k = 0; k < 12; k++)
                {
                    Stopwatch t = Stopwatch.StartNew();
                    if (drawing != null) drawing.Watch(stage.Camera.transform.position, false);
                    stage.Camera.Render();
                    best = Math.Min(best, t.Elapsed.TotalMilliseconds);
                    // Waits for the graphics card, so nothing piles up.
                    RenderTexture.active = target;
                    Texture2D one = new Texture2D(1, 1, TextureFormat.RGBAHalf, false);
                    one.ReadPixels(new Rect(0f, 0f, 1f, 1f), 0, 0);
                    UnityEngine.Object.DestroyImmediate(one);
                    RenderTexture.active = null;
                }
                cost[i] = (float)best;
            }
            stage.Camera.targetTexture = null;
            target.Release();
            return cost;
        }

        /// <summary>The way the old mod did it: a mesh and a material for each object, and the road shader with the curve the game gives it.</summary>
        private static GameObject OneByOne(List<StoredObject> objects, Packages packages, Pictures pictures)
        {
            GameObject root = new GameObject("One by one");
            Dictionary<string, Material> materials = new Dictionary<string, Material>();
            foreach (StoredObject o in objects)
            {
                Asset asset = packages.Find(o.Asset, o.Kind == StoredObject.Building);
                if (asset == null) continue;
                string picture = pictures.Name(o, asset);
                StringBuilder key = new StringBuilder(o.Kind + o.Asset + picture);
                if (o.Color != null) foreach (float f in o.Color) key.Append(' ').Append(f.ToString("R"));
                Vector3 paints = asset.Decal ? Sizing.Picture(o, asset) : Vector3.zero;
                if (asset.Decal) key.Append(' ').Append(o.RenderDistance.ToString("R")).Append(paints.x.ToString("R")).Append(' ').Append(paints.y.ToString("R")).Append(' ').Append(paints.z.ToString("R"));
                Material m;
                if (!materials.TryGetValue(key.ToString(), out m))
                {
                    materials[key.ToString()] = m = new Material(asset.Material);
                    if (picture != null) m.mainTexture = pictures.Get(picture, o, asset);
                    if (o.Color != null) m.color = new Color(o.Color[0], o.Color[1], o.Color[2], o.Color[3]);
                    else if (asset.Bent) m.color = Color.gray;
                    // How large a decal paints and how it fades is tried beside the game in DecalTest. Here only the city as a whole counts.
                    if (asset.Decal)
                    {
                        m.SetVector("_DecalSize", paints);
                        m.SetVector("_DecalTiling", asset.PaintTimes);
                        m.SetFloat("_FadeDistanceFactor", 2.6f / (o.RenderDistance * o.RenderDistance));
                    }
                }
                Mesh mesh = asset.Known == null ? UnityEngine.Object.Instantiate(asset.Mesh) : new Mesh();
                Form f2 = Shaping.Of(o, asset.Form, asset.Known, !asset.Bent) ?? Refit.To(asset.Form, Shaping.Points(o));
                mesh.triangles = new int[0];
                mesh.vertices = f2.Points;
                mesh.normals = f2.Normals;
                mesh.uv = f2.Picture;
                if (asset.Known != null) mesh.tangents = f2.Tangents;
                if (asset.Building) mesh.colors32 = new Color32[0];
                mesh.triangles = f2.Triangles;
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2000f);
                GameObject g = new GameObject(o.Asset);
                g.transform.parent = root.transform;
                g.transform.position = Position(o);
                g.transform.rotation = new Quaternion(o.Rotation[0], o.Rotation[1], o.Rotation[2], o.Rotation[3]);
                g.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer r = g.AddComponent<MeshRenderer>();
                r.sharedMaterial = m;
                r.shadowCastingMode = o.NoShadow ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            }
            return root;
        }

        private static void Difference(Color[] a, Color[] b, string name)
        {
            Texture2D t = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            Color[] c = new Color[a.Length];
            for (int i = 0; i < c.Length; i++) c[i] = new Color(Mathf.Abs(a[i].r - b[i].r) * 8f, Mathf.Abs(a[i].g - b[i].g) * 8f, Mathf.Abs(a[i].b - b[i].b) * 8f);
            t.SetPixels(c);
            t.Apply();
            File.WriteAllBytes("Out/" + name + ".png", t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
        }
    }
}
