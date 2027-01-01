using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;
using ColossalFramework.PlatformServices;
using ColossalFramework.UI;
using CS1ProceduralObjects;
using ICities;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif
using UnityEngine;
using Input = CS1ProceduralObjects.Input;

namespace Bench
{
    /// <summary>Opens the game's own interface and lets the finished mod run in it. The tests get a mouse, a keyboard and a camera.</summary>
    public abstract class PlayTest : MonoBehaviour
    {
        protected const BindingFlags Hidden = BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly string Out = Path.GetFullPath("Out");
        protected GameScreen Screen;
        /// <summary>The camera that sees the city, and the game's own shaders.</summary>
        protected Stage Land;
        private readonly List<string> _errors = new List<string>();
        private readonly Dictionary<string, int> _errorCount = new Dictionary<string, int>();
        private string _report = "";
        private int _passed, _failed;
        /// <summary>In seconds.</summary>
        protected float Longest = 75f;

        /// <summary>Started by the editor. The rest happens in play mode, where the interface behaves as in the game.</summary>
        public static void Run()
        {
#if UNITY_EDITOR
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = true;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("PlayTest").AddComponent(typeof(PlayTest).Assembly.GetType("Bench." + Setup[2]));
            EditorApplication.isPlaying = true;
#endif
        }

        /// <summary>The size of the screen, the game's folder, the name of the test, and the folder of this project.</summary>
        protected static string[] Setup { get { return File.ReadAllLines("setup.txt"); } }

        protected abstract IEnumerator Play();

        private void Awake() { Application.logMessageReceived += OnLog; }

        private void Update() { if (Screen != null) Screen.Hold(); }

        private void OnLog(string message, string stack, LogType type)
        {
            if (message.StartsWith(Log.Mark)) Note(message.Substring(Log.Mark.Length).Trim());
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
            string key = message + "\n" + stack;
            int n;
            if (!_errorCount.TryGetValue(key, out n)) _errors.Add(key);
            _errorCount[key] = n + 1;
        }

        private void Finish()
        {
            foreach (string e in _errors) _report += "ERROR " + _errorCount[e] + " times: " + e + "\n";
            File.WriteAllText("test.txt", _report + _passed + " passed, " + _failed + " failed, " + _errors.Count + " errors\n");
#if UNITY_EDITOR
            EditorApplication.Exit(_failed == 0 && _errors.Count == 0 && _passed > 0 ? 0 : 1);
#endif
        }

        private void Start()
        {
            Directory.CreateDirectory(Out);
            StartCoroutine(Safely(Begin()));
        }

        /// <summary>Runs a test with everything it waits for. It always ends, and tells how far it got.</summary>
        private IEnumerator Safely(IEnumerator test)
        {
            Stack<IEnumerator> waiting = new Stack<IEnumerator>();
            waiting.Push(test);
            while (waiting.Count > 0)
            {
                IEnumerator now = waiting.Peek();
                bool more;
                try
                {
                    if (Time.realtimeSinceStartup > Longest) throw new Exception("The test took too long.");
                    more = now.MoveNext();
                }
                catch (Exception e) { OnLog(e.ToString(), "", LogType.Exception); break; }
                if (!more) waiting.Pop();
                else if (now.Current is IEnumerator) waiting.Push((IEnumerator)now.Current);
                else yield return now.Current;
            }
            Finish();
        }

        private IEnumerator Begin()
        {
            string[] size = Setup[0].Split('x');
            Screen = new GameScreen(Setup[1], LoadFont, delegate(Camera c) { Aim(c, int.Parse(size[0]), int.Parse(size[1])); return c; });
            Screen.Open();
            typeof(PlatformService).GetField("m_Workshop", Hidden).SetValue(null, System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Workshop)));
            // Unity complains about our own copy of the game's shaders, and then draws with them all the same.
            Application.logMessageReceived -= OnLog;
            Land = new Stage();
            Application.logMessageReceived += OnLog;
            Assets.Shaders = Land.Named;
            // The mod asks for the main camera, which has to be on.
            Land.Camera.tag = "MainCamera";
            Land.Camera.targetTexture = Screen.Camera.targetTexture;
            Land.Camera.enabled = true;
            yield return null;
            // There is no map here. A test says how high the ground is, and where nothing else is said the water has the same height.
            Ground.Water = delegate(Vector3 at) { return Ground.Height(at); };
            _loading.OnCreated(new LoadingWrapper(LoadingManager.instance));
            Screen.LevelLoaded();
            yield return Play();
        }

        /// <summary>
        /// Whether a part of the test is run. All are, unless there is a file with the names of a few, for somebody who works on one of them.
        /// </summary>
        protected bool Wants(string part)
        {
            string file = Setup[3] + "/bin/parts.txt";
            if (!File.Exists(file)) return true;
            bool wanted = Array.IndexOf(File.ReadAllLines(file), part) >= 0;
            if (!wanted) Note("LEFT OUT: " + part);
            return wanted;
        }

        /// <summary>Waits until nothing beside the game makes new memory any more, such as the one who reads all pictures.</summary>
        protected IEnumerator Quiet()
        {
            float since = Time.realtimeSinceStartup;
            long more = 1;
            while (more != 0 && Time.realtimeSinceStartup < since + 60f)
            {
                yield return null;
                long was = GC.GetTotalMemory(false);
                System.Threading.Thread.Sleep(300);
                more = GC.GetTotalMemory(false) - was;
            }
            Note("It was quiet after " + (Time.realtimeSinceStartup - since).ToString("0.0") + " s" + (more == 0 ? "." : ", or never."));
        }

        /// <summary>How many bytes of new memory something makes each time.</summary>
        protected static float Costs(Action act)
        {
            for (int i = 0; i < 50; i++) act();
            long least = long.MaxValue;
            // A round in which the old memory was cleaned up says nothing.
            for (int again = 0, good = 0; again < 8 && good < 2; again++)
            {
                int cleaned = GC.CollectionCount(0);
                long was = GC.GetTotalMemory(false);
                for (int i = 0; i < 5000; i++) act();
                long now = GC.GetTotalMemory(false);
                if (GC.CollectionCount(0) != cleaned) continue;
                good++;
                least = Math.Min(least, Math.Abs(now - was));
            }
            return least / 5000f;
        }

        protected void Note(string line) { _report += "  " + line + "\n"; }

        protected void Check(bool ok, string name) { _last = name; if (ok) _passed++; else { _failed++; _report += "FAILED: " + name + "\n"; } }
        private string _last;

        private static Font LoadFont(string name)
        {
#if UNITY_EDITOR
            return AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/" + (name.Contains("Semibold") ? "OpenSansSemibold" : "OpenSans") + ".ttf");
#else
            return null;
#endif
        }

        // The mod

        private readonly Loading _loading = new Loading();
        private readonly Storing _storing = new Storing();
        protected static Controller Mod { get { return Controller.Current; } }

        /// <summary>A city is opened. What the mod reads is read on another thread, as in the game.</summary>
        protected IEnumerator Open(Dictionary<string, byte[]> stored, LoadMode mode, string name)
        {
            SimulationManager simulation = SimulationManager.instance;
            simulation.m_metaData.m_CityName = name;
            simulation.m_serializableDataStorage = stored;
            LoadingManager.instance.m_loadingComplete = false;
            _storing.OnCreated(simulation.m_SerializableDataWrapper = new SerializableDataWrapper(simulation));
            yield return Aside(_storing.OnLoadData);
            LoadingManager.instance.m_loadingComplete = true;
            System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
            _loading.OnLevelLoaded(mode);
            Note("The mod was ready " + clock.ElapsedMilliseconds + " ms after the city was loaded.");
            yield return Frames(3);
        }

        /// <summary>Loads the assets from the Workshop that one of the old cities needs, as far as they are on this computer.</summary>
        protected void LoadAssets(string city)
        {
            System.Diagnostics.Stopwatch time = System.Diagnostics.Stopwatch.StartNew();
            Packages packages = new Packages(Land, Setup[3] + "/bin/bench/" + city + ".assets.bin");
            foreach (Packages.Thing t in packages.Things)
            {
                Packages.Thing thing = t;
                if (t.Building) Screen.Prefab<BuildingInfo>(t.Name, delegate(BuildingInfo b) { b.m_mesh = thing.Mesh; b.m_material = thing.Material; });
                else Screen.Prefab<PropInfo>(t.Name, delegate(PropInfo p) { p.m_mesh = thing.Mesh; p.m_material = thing.Material; p.m_isDecal = thing.Decal; });
            }
            Note("The assets were loaded in " + time.ElapsedMilliseconds + " ms.");
            // The game only tells where the folders of the Workshop are when Steam runs, so the fonts are put with the player's own.
            Directory.CreateDirectory(Library.FontFiles);
            Check(Library.FontFiles.StartsWith(Path.GetFullPath("."), StringComparison.OrdinalIgnoreCase), "the player's own folder is not touched");
            string[] fonts = Directory.GetFiles("C:/Program Files (x86)/Steam/steamapps/workshop/content/255710/2758476138", "*.pofont", SearchOption.AllDirectories);
            Check(fonts.Length > 0, "the font of the signs is there");
            // A font has its pictures beside it.
            foreach (string font in fonts) foreach (string file in Directory.GetFiles(Path.GetDirectoryName(font))) File.Copy(file, Path.Combine(Library.FontFiles, Path.GetFileName(file)), true);
        }

        /// <summary>Opens one of the old cities, with its assets.</summary>
        /// <param name="stored">Is filled with what the city has stored.</param>
        protected IEnumerator OpenOld(string city, Dictionary<string, byte[]> stored)
        {
            LoadAssets(city);
            byte[] all = File.ReadAllBytes(Setup[3] + "/old/cities/" + city + ".objects.bin");
            for (int at = 0, n = 0; at < all.Length; at += CityRecord.PartSize, n++)
            {
                byte[] part = new byte[Math.Min(CityRecord.PartSize, all.Length - at)];
                Buffer.BlockCopy(all, at, part, 0, part.Length);
                stored[CityRecord.ObjectsName + (n == 0 ? "" : n.ToString())] = part;
            }
            yield return Open(stored, LoadMode.LoadGame, city);
        }

        protected void Look(Vector3 from, Vector3 at)
        {
            Land.Camera.transform.position = from;
            Land.Camera.transform.LookAt(at);
        }

        protected IEnumerator Save() { return Aside(_storing.OnSaveData); }

        private static IEnumerator Aside(Action what)
        {
            Exception wrong = null;
            Thread thread = new Thread(delegate() { try { what(); } catch (Exception e) { wrong = e; } });
            thread.Start();
            while (thread.IsAlive) yield return null;
            if (wrong != null) throw new Exception("On the thread of the simulation: " + wrong);
        }

        protected IEnumerator Leave() { _loading.OnLevelUnloading(); return Frames(3); }

        // Finding things

        protected static T Find<T>(Component inside, Predicate<T> wanted) where T : UIComponent
        {
            foreach (T c in inside.GetComponentsInChildren<T>()) if (c.isVisible && wanted(c)) return c;
            return null;
        }

        protected static UIComponent Window
        {
            get
            {
                // An old one is only gone at the end of the frame.
                foreach (UIComponent c in UIView.GetAView().GetComponentsInChildren<UIPanel>()) if (c.name == Dialog.RootName && c.isVisible) return c;
                return null;
            }
        }

        protected static UIButton Button(string text) { return Find<UIButton>(Window, delegate(UIButton b) { return b.text == UiKit.Airy(text); }); }

        /// <summary>The texts in a part of the interface that do not fit where they are. The game cuts them off.</summary>
        protected static string TooLong(UIComponent inside)
        {
            string bad = "";
            foreach (UITextComponent c in inside.GetComponentsInChildren<UITextComponent>())
            {
                if (!c.isVisible) continue;
                string text = c is UIButton ? ((UIButton)c).text : c is UILabel ? ((UILabel)c).text : null;
                if (!Fits(c, text)) bad += "\n    " + text;
            }
            return bad;
        }

        private static bool Fits(UITextComponent c, string text)
        {
            if (string.IsNullOrEmpty(text)) return true;
            UILabel l = c as UILabel;
            bool wrap = l != null && l.wordWrap;
            float wide = c.width - (l == null ? ((UIButton)c).textPadding.horizontal : 0);
            using (UIFontRenderer r = c.font.ObtainRenderer())
            {
                r.maxSize = new Vector2(wrap ? wide : 9999f, 9999f);
                r.wordWrap = wrap;
                r.multiLine = true;
                r.pixelRatio = 1f;
                r.textScale = c.textScale;
                Vector2 size = r.MeasureString(text);
                return size.x <= wide + 0.5f && size.y <= c.height + 1f;
            }
        }

        // The mouse and the keys. The game reads them once in each frame.

        protected IEnumerator Point(UIComponent c) { return Point(c, 0.5f, 0.5f); }

        protected IEnumerator Point(UIComponent c, float across, float down)
        {
            if (c == null) throw new Exception("The test did not find what it wanted to point at, after: " + _last);
            Vector3[] corners = c.GetCorners();
            Input.mousePosition = Screen.Camera.WorldToScreenPoint(corners[0] + (corners[1] - corners[0]) * across + (corners[3] - corners[0]) * down);
            return Frames(2);
        }

        protected IEnumerator Drag(float x, float y) { Input.mousePosition += new Vector3(x, y); return Frames(2); }

        protected IEnumerator PointAway() { Input.mousePosition = new Vector3(Screen.Camera.pixelWidth * 0.5f, Screen.Camera.pixelHeight * 0.97f); return Frames(2); }

        protected IEnumerator Press(bool down) { Input.Down = down; return Frames(2); }

        protected IEnumerator Click(UIComponent c) { yield return Point(c); yield return Press(true); yield return Press(false); }

        protected IEnumerator Wheel(float turns) { Input.Wheel = turns; yield return null; Input.Wheel = 0; yield return Frames(2); }

        /// <summary>For the part of the interface that has the focus.</summary>
        protected IEnumerator Key(KeyCode key) { return Key(key, EventModifiers.None); }

        protected IEnumerator Key(KeyCode key, EventModifiers held)
        {
            typeof(UIInput).GetMethod("ProcessKeyEvent", Hidden).Invoke(Screen.View.GetComponent<UIInput>(), new object[] { UnityEngine.EventType.KeyDown, key, held });
            return Frames(2);
        }

        protected IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

        protected IEnumerator Wait(float seconds) { for (float until = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < until;) yield return null; }

        // Pictures

        protected static void Aim(Camera camera, int wide, int tall)
        {
            // The editor complains when a camera in use gets another target.
            camera.enabled = false;
            camera.targetTexture = new RenderTexture(wide, tall, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.enabled = true;
        }

        protected IEnumerator Shoot(string name)
        {
            yield return Frames(3);
            Camera camera = Screen.Camera;
            RenderTexture was = RenderTexture.active;
            RenderTexture.active = camera.targetTexture;
            Land.Camera.Render();
            // What the mod draws over the city.
            GameObject over = GameObject.Find("CS1_ProceduralObjects_Overlay");
            if (over != null && over.GetComponent<Camera>().enabled) over.GetComponent<Camera>().Render();
            camera.clearFlags = CameraClearFlags.Depth;
            camera.Render();
            RenderTexture.active = camera.targetTexture;
            Texture2D t = new Texture2D(camera.pixelWidth, camera.pixelHeight, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0);
            RenderTexture.active = was;
            File.WriteAllBytes(Path.Combine(Out, name + ".png"), t.EncodeToPNG());
            Destroy(t);
        }
    }
}
