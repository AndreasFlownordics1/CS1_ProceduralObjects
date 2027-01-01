using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using ColossalFramework.UI;
using CS1ProceduralObjects;
using UnityEngine;
using Input = CS1ProceduralObjects.Input;

namespace Bench
{
    /// <summary>What a test needs to use the panel and the mouse in the city the way a player would.</summary>
    public abstract class HandTest : PlayTest
    {
        protected Studio S { get { return Mod.Studio; } }
        protected Editor E { get { return Mod.Studio.Editor; } }
        protected UIComponent Root { get { return UIView.Find(Panel.RootName); } }

        protected Handles Handles { get { return (Handles)typeof(Studio).GetField("_handles", Hidden).GetValue(S); } }
        protected Overlay Overlay { get { return (Overlay)typeof(Studio).GetField("_overlay", Hidden).GetValue(S); } }

        /// <summary>A picture of the screen, and whether every text in the panel has room.</summary>
        protected IEnumerator Look(string name)
        {
            yield return Frames(3);
            string bad = TooLong(Root);
            Check(bad == "", "all texts have room in " + name + bad);
            yield return Shoot(name);
        }

        /// <summary>A button by the word that is written in it.</summary>
        protected UIComponent Labeled(string word)
        {
            word = UiKit.Airy(word);
            UILabel l = Find<UILabel>(Root, delegate(UILabel x) { return x.text == word; });
            if (l != null) return l;
            return Find<UIButton>(Root, delegate(UIButton b) { return b.text == word; });
        }

        protected bool Says(string words) { return Find<UILabel>(Root, delegate(UILabel l) { return l.text == UiKit.Airy(words); }) != null; }
        protected bool Is(params StoredObject[] chosen) { return E.Chosen.Count == chosen.Length && Array.TrueForAll(chosen, E.IsChosen); }

        /// <summary>The player's own pictures and those of the packages on this computer. Steam does not run here, so it cannot tell where they are.</summary>
        protected static void GivePictures()
        {
            List<string> packs = new List<string>();
            foreach (string folder in Directory.GetDirectories("C:/Program Files (x86)/Steam/steamapps/workshop/content/255710")) if (File.Exists(folder + "/ProceduralObjectsTextures.cfg")) packs.Add(folder);
            PictureIndex index = Library.Index;
            index = new PictureIndex(new string[] { Library.Textures }, Library.FontFiles, packs);
            typeof(Library).GetField("_index", Hidden).SetValue(null, index);
        }

        // The mouse in the city

        protected IEnumerator PointAt(Vector3 place)
        {
            Input.mousePosition = Land.Camera.WorldToScreenPoint(place);
            return Frames(2);
        }

        protected IEnumerator Pull(Vector3 from, Vector3 to, bool right)
        {
            yield return PointAt(from);
            yield return Press(true);
            Vector3 a = Land.Camera.WorldToScreenPoint(from), b = Land.Camera.WorldToScreenPoint(to);
            for (int i = 1; i <= 10; i++) { Input.mousePosition = Vector3.Lerp(a, b, i / 10f); yield return Frames(1); }
            yield return Frames(2);
            yield return Shoot("drag " + E.CanUndo + (Handles.Held == Handles.None ? "" : " by " + Handles.Page));
            yield return Press(false);
        }

        protected IEnumerator ClickAt(Vector3 place)
        {
            yield return PointAt(place);
            yield return Frames(2);
            yield return Press(true);
            yield return Press(false);
        }

        /// <summary>Holds some keys down for a moment. The last one is the one that is pressed.</summary>
        protected IEnumerator Hold(params KeyCode[] keys)
        {
            Input.Keys = keys;
            Input.PressedAt = Time.frameCount + 1;
            // What has the focus is told by the interface.
            EventModifiers held = EventModifiers.None;
            foreach (KeyCode k in keys) held |= k == KeyCode.LeftControl ? EventModifiers.Control : k == KeyCode.LeftShift ? EventModifiers.Shift : k == KeyCode.LeftAlt ? EventModifiers.Alt : EventModifiers.None;
            yield return Key(keys[keys.Length - 1], held);
            Input.Keys = new KeyCode[0];
            yield return Frames(2);
        }

        /// <summary>Types a number in the panel, beside its name.</summary>
        protected IEnumerator TypeIn(string name, string number)
        {
            // The button with the number is the only one with something written in it. A tool can have the same name as a row.
            UIButton found = null;
            foreach (UILabel l in Root.GetComponentsInChildren<UILabel>())
                if (l.isVisible && l.text == UiKit.Airy(name) && (found = Find<UIButton>(l.parent, delegate(UIButton b) { return !string.IsNullOrEmpty(b.text); })) != null) break;
            yield return Click(found);
            UITextField field = UIView.activeComponent as UITextField;
            if (field == null) throw new System.Exception("There is no field to type in at " + name + ".");
            field.text = number;
            yield return Key(KeyCode.Return);
            yield return Frames(3);
        }

        // Places

        protected GameObject MakeGround(Vector3 middle)
        {
            GameObject o = new GameObject("Ground");
            Mesh m = new Mesh { vertices = new Vector3[] { new Vector3(-200f, 0f, -200f), new Vector3(-200f, 0f, 200f), new Vector3(200f, 0f, 200f), new Vector3(200f, 0f, -200f) }, uv = new Vector2[] { Vector2.zero, new Vector2(0f, 80f), new Vector2(80f, 80f), new Vector2(80f, 0f) }, triangles = new int[] { 0, 1, 2, 0, 2, 3 } };
            m.RecalculateNormals();
            m.tangents = new Vector4[] { new Vector4(1f, 0f, 0f, -1f), new Vector4(1f, 0f, 0f, -1f), new Vector4(1f, 0f, 0f, -1f), new Vector4(1f, 0f, 0f, -1f) };
            o.AddComponent<MeshFilter>().sharedMesh = m;
            Material concrete = Concrete.Make(Land.Named), floor = Stage.Floor(concrete.color);
            floor.mainTexture = concrete.mainTexture;
            o.AddComponent<MeshRenderer>().sharedMaterial = floor;
            o.transform.position = middle;
            return o;
        }

        /// <summary>The same with hills. It is 100 m wide.</summary>
        protected GameObject MakeGround(Vector3 middle, Func<float, float, float> high)
        {
            const int n = 200;
            const float step = 0.5f;
            Vector3[] points = new Vector3[(n + 1) * (n + 1)];
            Vector2[] picture = new Vector2[points.Length];
            int[] triangles = new int[n * n * 6];
            for (int x = 0, i = 0, t = 0; x <= n; x++)
                for (int z = 0; z <= n; z++, i++)
                {
                    Vector3 p = new Vector3((x - n / 2) * step, 0f, (z - n / 2) * step);
                    points[i] = new Vector3(p.x, high(middle.x + p.x, middle.z + p.z), p.z);
                    picture[i] = new Vector2(p.x / 4f, p.z / 4f);
                    if (x == n || z == n) continue;
                    foreach (int k in new int[] { i, i + 1, i + n + 2, i, i + n + 2, i + n + 1 }) triangles[t++] = k;
                }
            Mesh m = new Mesh { vertices = points, uv = picture, triangles = triangles };
            m.RecalculateNormals();
            m.tangents = Array.ConvertAll<Vector3, Vector4>(points, delegate(Vector3 p) { return new Vector4(1f, 0f, 0f, -1f); });
            GameObject o = MakeGround(middle);
            o.GetComponent<MeshFilter>().sharedMesh = m;
            return o;
        }

        // Things

        /// <summary>A prop as the game has it: nobody can ask for the numbers of its shape.</summary>
        /// <param name="mesh">The name of its shape in the game's files.</param>
        protected PropInfo ClosedProp(GameCity city, GameShapes shapes, string name, string file, string mesh, string shader)
        {
            GameShapes.Place place = shapes.All.Find(delegate(GameShapes.Place p) { return p.Name == mesh; });
            Form f = shapes.Read(place);
            Mesh m = new Mesh { name = mesh, vertices = f.Points, normals = f.Normals, tangents = f.Tangents, uv = f.Picture, triangles = f.Triangles };
            if (f.Colors != null) m.colors32 = f.Colors;
            m.bounds = new Bounds(place.Middle, place.Half * 2f);
            m.UploadMeshData(true);
            Note(name + ": " + f.Points.Length + " points, " + f.Triangles.Length / 3 + " triangles, " + m.bounds.size + (m.isReadable ? ", and Unity tells them" : ""));
            return city.Prop(name, m, Screen.Files.MaterialOf(file, mesh, Land.Named(shader)), false, 1f, 1f);
        }

        /// <summary>The game's fences ask for the height of the ground. This is for a ground that is the same everywhere.</summary>
        protected static void TellHeight(float high)
        {
            Shader.SetGlobalTexture("_HeightMap", Texture2D.whiteTexture);
            Shader.SetGlobalVector("_HeightMapping", new Vector4(0.001f, high / 0.999985f, 0.001f, 0f));
            Shader.SetGlobalVector("_SurfaceMapping", new Vector4(0f, 0f, 0.0001f, 0f));
        }

        /// <summary>The same for a ground with hills. The game knows a height for every fourth meter, to 1/64 m, and nothing else about them.</summary>
        /// <param name="middle">The heights are known for 256 m to each side of it.</param>
        /// <returns>How high the ground is with that.</returns>
        protected static Func<Vector3, float> TellHeight(Vector3 middle, Func<float, float, float> high)
        {
            const int n = 128;
            const float step = 4f, top = 1024f, wide = n * step;
            float left = middle.x - wide / 2f, front = middle.z - wide / 2f;
            float[] heights = new float[n * n];
            Color32[] told = new Color32[n * n];
            for (int z = 0, i = 0; z < n; z++)
                for (int x = 0; x < n; x++, i++)
                {
                    int h = Mathf.RoundToInt(high(left + x * step, front + z * step) * 64f);
                    heights[i] = h / 64f;
                    told[i] = new Color32((byte)(h >> 8), (byte)h, 0, 0);
                }
            Texture2D map = new Texture2D(n, n, TextureFormat.ARGB32, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            map.SetPixels32(told);
            map.Apply();
            Shader.SetGlobalTexture("_HeightMap", map);
            Shader.SetGlobalVector("_HeightMapping", new Vector4(1f / n, top, 1f / n, 0f));
            Shader.SetGlobalVector("_SurfaceMapping", new Vector4(-left / wide, -front / wide, 1f / wide, 0f));
            return delegate(Vector3 at)
            {
                float x = Mathf.Clamp((at.x - left) / step, 0f, n - 1.001f), z = Mathf.Clamp((at.z - front) / step, 0f, n - 1.001f);
                int i = (int)z * n + (int)x;
                float u = x - (int)x, v = z - (int)z;
                return Mathf.Lerp(Mathf.Lerp(heights[i], heights[i + 1], u), Mathf.Lerp(heights[i + n], heights[i + n + 1], u), v);
            };
        }

        /// <summary>The same for the water, which is as high everywhere. What floats asks for it.</summary>
        protected static void TellWater(float high)
        {
            Shader.SetGlobalTexture("_WaterHeightMap", Texture2D.whiteTexture);
            Shader.SetGlobalVector("_WaterHeightMapping", new Vector4(0.001f, high / 0.999985f, 0.001f, 0f));
        }

        /// <summary>What the camera sees of the city, without the panel.</summary>
        protected Color32[] Seen(int wide, int high)
        {
            RenderTexture own = Land.Camera.targetTexture, picture = RenderTexture.GetTemporary(wide, high, 24, RenderTextureFormat.ARGB32), was = RenderTexture.active;
            Land.Camera.targetTexture = picture;
            Land.Camera.Render();
            Land.Camera.targetTexture = own;
            RenderTexture.active = picture;
            Texture2D t = new Texture2D(wide, high, TextureFormat.ARGB32, false);
            t.ReadPixels(new Rect(0f, 0f, wide, high), 0, 0);
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(picture);
            Color32[] colors = t.GetPixels32();
            Destroy(t);
            return colors;
        }

        /// <summary>How many places of two such pictures look different.</summary>
        protected static int Different(Color32[] a, Color32[] b)
        {
            int n = 0;
            for (int i = 0; i < a.Length; i++) if (Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b) > 24) n++;
            return n;
        }

        /// <summary>Something new of an asset.</summary>
        protected StoredObject Put(string name, bool house, Vector3 at, Quaternion turn)
        {
            Asset asset = S.Drawing.Catalog.Find(name, house);
            Color own = asset.Material.HasProperty("_Color") ? asset.Material.color : Color.white;
            E.Put(Text.StepMake, new StoredObject[] { Standing.Make(Mod.Settings, asset, at, turn, 1f, asset.Bent ? new Color(0.35f, 0.55f, 0.3f) : own) }, null);
            return E.Main;
        }

        /// <summary>A box of our own.</summary>
        protected StoredObject Box(Vector3 foot, Vector3 size)
        {
            S.Make(Kind.Box);
            E.Do(Text.StepSize, delegate(StoredObject o)
            {
                Vector3 now = S.Drawing.BoxOf(o).size;
                Sizing.Stretch(o, S.Drawing.AssetOf(o), new Vector3(size.x / now.x, size.y / now.y, size.z / now.z), Vector3.zero);
                o.Position = new float[] { foot.x, foot.y, foot.z };
                o.Rotation = new float[] { 0f, 0f, 0f, 1f };
            });
            E.End();
            Vector3 up = Vector3.up * (foot.y - S.FootOf(E.Main).y);
            E.Do(Text.StepMove, delegate(StoredObject o) { o.Position = new float[] { o.Position[0], o.Position[1] + up.y, o.Position[2] }; });
            E.End();
            return E.Main;
        }

        /// <summary>Every point that can be seen, in the city.</summary>
        protected Vector3[] Points(StoredObject o)
        {
            Asset asset = S.Drawing.AssetOf(o);
            Vector3 at = Editor.At(o);
            Quaternion turn = Editor.Facing(o);
            Vector3[] seen = Shaper.Seen(asset, S.Drawing.FormOf(o).Points);
            List<Vector3> all = new List<Vector3>();
            for (int i = 0; i < seen.Length; i++) if (asset.Real == null || asset.Real[i]) all.Add(at + turn * seen[i]);
            return all.ToArray();
        }

        /// <summary>How far the points are from where they should be, at most.</summary>
        protected static float Off(Vector3[] points, Converter<Vector3, float> off)
        {
            float most = 0f;
            foreach (Vector3 p in points) most = Mathf.Max(most, Mathf.Abs(off(p)));
            return most;
        }

        protected static string Say(float meters) { return meters.ToString("0.0000") + " m"; }

        /// <summary>Everything goes, so the next one stands alone.</summary>
        protected IEnumerator Clear()
        {
            E.Choose(new List<StoredObject>(City.Record.Objects));
            E.Delete(Text.StepDelete, null);
            yield return Frames(2);
        }

        protected void Fits(string where)
        {
            float room = UiKit.ScreenSize.y / UiKit.Shared.Scale - 70f;
            Check(Root.height / UiKit.Shared.Scale <= room, "the panel has room on the screen " + where + ": " + (Root.height / UiKit.Shared.Scale).ToString("0") + " of " + room.ToString("0"));
        }

        /// <summary>The end of an arrow.</summary>
        protected Vector3 Tip(int axis)
        {
            Handles h = Handles;
            return h.All.Middle + h.Axes * Handles.Way(axis) * h.RingSize(Overlay) * 0.9f;
        }

        protected static bool Near(Vector3 a, Vector3 b, float off) { return Vector3.Distance(a, b) <= off; }

        protected static bool Same(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }
    }
}
