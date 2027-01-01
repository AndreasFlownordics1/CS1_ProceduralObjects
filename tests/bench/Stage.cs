using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Bench
{
    /// <summary>A camera, a sun and the game's shaders, set up as the game has them.</summary>
    public class Stage
    {
        public readonly Camera Camera;
        public readonly Light Sun;
        public readonly Dictionary<string, Shader> Shaders = new Dictionary<string, Shader>();

        public Stage()
        {
            PlayerSettings.colorSpace = ColorSpace.Linear;
            Batching(false);
            QualitySettings.antiAliasing = 0;
            QualitySettings.shadowDistance = 400f;
            QualitySettings.shadowCascades = 4;
            AssetBundle bundle = AssetBundle.LoadFromFile(Path.GetFullPath("gameshaders"));
            if (bundle == null) throw new Exception("The file with the game's shaders cannot be loaded.");
            foreach (Shader s in bundle.LoadAllAssets<Shader>()) Shaders[s.name] = s;
            bundle.Unload(false);

            Sun = new GameObject("Sun").AddComponent<Light>();
            Sun.type = LightType.Directional;
            Sun.transform.rotation = Quaternion.Euler(50f, 30f, 0f);
            Sun.intensity = 1.2f;
            Sun.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.35f, 0.4f, 0.5f);

            Camera = new GameObject("Camera").AddComponent<Camera>();
            Camera.enabled = false;
            Camera.renderingPath = RenderingPath.DeferredLighting;
            Camera.allowHDR = true;
            Camera.nearClipPlane = 1f;
            Camera.farClipPlane = 5000f;
            Camera.fieldOfView = 45f;
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = new Color(0.5f, 0.65f, 0.85f);
            // As CameraController does. A decal reads how far away the ground is.
            Camera.depthTextureMode |= DepthTextureMode.Depth;
            Camera camera = Camera;
            Camera.onPreCull += delegate(Camera c) { if (c == camera) Tell(c); };

            // The words the game switches on for all its shaders in the normal view, without snow.
            Shader.EnableKeyword("INFOMODE_OFF");
            Shader.EnableKeyword("SHADING");
            Roads();
        }

        /// <summary>
        /// What the game tells its shaders about the camera in every frame (RenderManager.UpdateCameraInfo). A decal finds the place on the
        /// ground with it.
        /// </summary>
        private static void Tell(Camera c)
        {
            float high = Mathf.Tan(c.fieldOfView * 0.5f * Mathf.Deg2Rad);
            Shader.SetGlobalVector("_ViewportRight", c.transform.right * (high * c.aspect));
            Shader.SetGlobalVector("_ViewportUp", c.transform.up * high);
            Shader.SetGlobalVector("_ViewportForward", c.transform.forward);
        }

        /// <summary>
        /// Unity can join small meshes by itself, and moves their points to do so. The game has that turned off, and several of its shaders
        /// would draw wrong with it. The setting has no public name.
        /// </summary>
        public static void Batching(bool dynamic)
        {
            System.Reflection.MethodInfo set = typeof(PlayerSettings).GetMethod("SetBatchingForPlatform", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            set.Invoke(null, new object[] { BuildTarget.StandaloneWindows64, 0, dynamic ? 1 : 0 });
            set.Invoke(null, new object[] { EditorUserBuildSettings.activeBuildTarget, 0, dynamic ? 1 : 0 });
        }

        /// <summary>What decals can be painted on. The game only paints them on the ground, on roads and on what else has one of the road shaders.</summary>
        public static Material Floor(Color color) { return new Material(Shader.Find("Bench/Floor")) { color = color }; }

        public Shader Named(string name)
        {
            Shader s;
            if (!Shaders.TryGetValue(name, out s)) throw new Exception(name + " is not among the game's shaders.");
            return s;
        }

        /// <summary>What the game gives its road shaders for a prop that uses one of them (NetProperties.InitializeShaderProperties).</summary>
        private static void Roads()
        {
            Matrix4x4 left = Curve(-10f), right = Curve(10f);
            Shader.SetGlobalMatrix("_LeftMatrix", left);
            Shader.SetGlobalMatrix("_RightMatrix", right);
            Shader.SetGlobalVector("_MeshScale", new Vector4(0.05f, 0.05f, 1f, 1f));
            Shader.SetGlobalTexture("_RoadUpwardDiffuse", Noise(new Color(0.35f, 0.35f, 0.36f), new Color(0.45f, 0.45f, 0.46f)));
            Shader.SetGlobalTexture("_RoadDownwardDiffuse", Noise(new Color(0.6f, 0.55f, 0.5f), new Color(0.7f, 0.65f, 0.6f)));
        }

        private static Matrix4x4 Curve(float x)
        {
            Matrix4x4 m = new Matrix4x4();
            m.SetColumn(0, new Vector4(x, 0f, 20f, 0f));
            m.SetColumn(1, new Vector4(x, 0f, 10f, 0.5f));
            m.SetColumn(2, new Vector4(x, 0f, -10f, 1.5f));
            m.SetColumn(3, new Vector4(x, 0f, -20f, 2f));
            return m;
        }

        public static Texture2D Noise(Color a, Color b)
        {
            Texture2D t = new Texture2D(64, 64, TextureFormat.RGBA32, true, true);
            System.Random random = new System.Random(5);
            Color[] c = new Color[64 * 64];
            for (int i = 0; i < c.Length; i++) c[i] = Color.Lerp(a, b, (float)random.NextDouble());
            t.SetPixels(c);
            t.Apply();
            t.wrapMode = TextureWrapMode.Repeat;
            return t;
        }

        /// <summary>One picture of what stands there now, as plain numbers.</summary>
        public Color[] Shoot(int width, int height, string file)
        {
            RenderTexture target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            Camera.targetTexture = target;
            Camera.Render();
            Camera.targetTexture = null;
            RenderTexture.active = target;
            Texture2D t = new Texture2D(width, height, TextureFormat.RGBAHalf, false, true);
            t.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            t.Apply();
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(target);
            Color[] pixels = t.GetPixels();
            if (file != null)
            {
                Texture2D p = new Texture2D(width, height, TextureFormat.RGB24, false);
                Color[] shown = new Color[pixels.Length];
                for (int i = 0; i < shown.Length; i++) shown[i] = new Color(Mathf.LinearToGammaSpace(Mathf.Clamp01(pixels[i].r)), Mathf.LinearToGammaSpace(Mathf.Clamp01(pixels[i].g)), Mathf.LinearToGammaSpace(Mathf.Clamp01(pixels[i].b)));
                p.SetPixels(shown);
                p.Apply();
                File.WriteAllBytes("Out/" + file + ".png", p.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(p);
            }
            UnityEngine.Object.DestroyImmediate(t);
            return pixels;
        }

        /// <summary>How many pixels differ, and by how much at most.</summary>
        public static string Compare(Color[] a, Color[] b, float enough, out int different)
        {
            float most = 0f;
            different = 0;
            for (int i = 0; i < a.Length; i++)
            {
                float d = Mathf.Max(Mathf.Abs(a[i].r - b[i].r), Mathf.Max(Mathf.Abs(a[i].g - b[i].g), Mathf.Abs(a[i].b - b[i].b)));
                if (d > enough) different++;
                if (d > most) most = d;
            }
            return different + " of " + a.Length + " pixels differ, the most by " + most.ToString("0.0000");
        }
    }
}
