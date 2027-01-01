using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using ColossalFramework;
using ColossalFramework.IO;
using ColossalFramework.Plugins;
using ColossalFramework.UI;
using ICities;
using UnityEngine;

namespace CS1ProceduralObjects.InGame
{
    /// <summary>
    /// Looks at many places in the open city: with the objects as our mod shows them, without them, and one by one as the old mod drew them. It
    /// saves pictures, counts what differs, and measures how long the game works on a frame. While the old mod is on, it takes the same pictures
    /// of that one, from the same places. The city is paused meanwhile, and the test never saves it. Afterwards it does what a player does, see
    /// GameWork.cs.
    /// </summary>
    public sealed partial class GameRun : MonoBehaviour
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        /// <summary>A part of the picture that is allowed to differ from the old way, in percent. It is mostly along edges.</summary>
        private const float Allowed = 0.3f;

        /// <summary>What is drawn now.</summary>
        private enum Show { Nothing, Ours, OneByOne, OldMod }

        /// <summary>Takes the picture where there is no screen, as in the tests in Unity.</summary>
        public static Func<Texture2D> Eye;
        /// <summary>How high the ground and what stands on it is at a place. The tests in Unity have no map.</summary>
        public static Func<Vector3, float> Height = Ground;
        /// <summary>How the last test went. Null while one is running.</summary>
        public static string Report { get; private set; }
        public static int Problems { get; private set; }
        public static string Folder { get { return Path.Combine(DataLocation.localApplicationData, "CS1_ProceduralObjects_Test"); } }

        private readonly StringBuilder _report = new StringBuilder();
        private readonly List<string> _errors = new List<string>();
        private string _folder;
        private Shots _shots;
        private OldWay _old;
        private Behaviour _oldMod;
        private GameObject _ours;
        private Controller _controller;
        private Assets _assets;
        private Pictures _pictures;
        private Show _show;
        private bool _ask, _finished;
        private Texture2D _taken;

        private Camera _camera;
        private CameraController _eye;
        private Shield _shield;
        private bool _frozen, _wasPaused;
        private Vector3 _place;
        private Quaternion _turn;
        private float _near, _far, _shadows, _nearest, _farthest;
        private View _view;

        /// <summary>From the last frames measured, in milliseconds.</summary>
        private float _frame, _slow, _drawing, _handing;
        private bool _free;
        private int _sync, _limit;
        private readonly Stopwatch _inCamera = new Stopwatch(), _inHanding = new Stopwatch();

        private void Start()
        {
            Report = null;
            Problems = 0;
            Application.logMessageReceived += OnLog;
            Camera.onPreCull += Before;
            Camera.onPostRender += After;
            StartCoroutine(Safely(Run()));
        }

        /// <summary>The player has had enough.</summary>
        public void Stop() { Finish("The player stopped it."); }

        private void OnDestroy()
        {
            Finish("The city was closed.");
            Application.logMessageReceived -= OnLog;
            Camera.onPreCull -= Before;
            Camera.onPostRender -= After;
        }

        private void OnLog(string message, string stack, LogType type)
        {
            if ((type == LogType.Error || type == LogType.Exception) && _errors.Count < 40) _errors.Add(message + " | " + stack.Replace("\n", " < "));
        }

        /// <summary>Runs the test with everything it waits for. An error ends it, and everything is given back.</summary>
        private IEnumerator Safely(IEnumerator test)
        {
            yield return StartCoroutine(Each(test, delegate(Exception e)
            {
                Problem(e.ToString());
                Finish("An error stopped it.");
            }));
            Finish(null);
        }

        /// <summary>Goes through a part of the test and everything it waits for, until the first error.</summary>
        private IEnumerator Each(IEnumerator test, Action<Exception> failed)
        {
            Stack<IEnumerator> waiting = new Stack<IEnumerator>();
            waiting.Push(test);
            while (waiting.Count > 0 && !_finished)
            {
                IEnumerator now = waiting.Peek();
                bool more;
                try { more = now.MoveNext(); }
                catch (Exception e)
                {
                    failed(e);
                    yield break;
                }
                if (!more) waiting.Pop();
                else if (now.Current is IEnumerator) waiting.Push((IEnumerator)now.Current);
                else yield return now.Current;
            }
        }

        private IEnumerator Run()
        {
            _controller = Controller.Current;
            _camera = Camera.main;
            _eye = _camera.GetComponent<CameraController>();
            _oldMod = TheOldMod.Running;
            // What shows the objects is also there without any when the player has opened the panel, so that tells nothing here.
            int objects = City.Record == null ? 0 : City.Record.Objects.Count;
            if (_oldMod == null && (objects == 0 || objects < Few && IsNew && OldCity.IsIn(Folder))) yield return BringIn(objects);
            if (_finished) yield break;
            MakeFolder();
            _shots = new Shots(_folder);
            _ours = GameObject.Find("CS1_ProceduralObjects");
            _assets = (Assets)typeof(Controller).GetField("_assets", Hidden).GetValue(_controller);
            _pictures = (Pictures)typeof(Controller).GetField("_pictures", Hidden).GetValue(_controller);

            Say(new Message { Title = "Test", Words = "The test takes about six minutes. The camera moves by itself. The test opens the panel, makes a wall and moves a prop, and at the end it undoes all of it.\n\nDo not touch anything until a window tells you that it is done. Ctrl + Shift + F7 ends it before time." });
            yield return Wait(6f);
            Say(null);
            yield return Facts();
            yield return Windows();
            yield return MoveIt();
            _show = _controller.Drawing != null ? Show.Ours : Show.OldMod;
            List<View> views = Places();
            yield return Freeze();
            if (_controller.Drawing != null) yield return MakeOldWay();
            for (int i = 0; i < views.Count; i++) yield return Visit((i + 1).ToString("00") + " " + views[i].Name, views[i]);
            yield return Info(views);
            Line("");
            for (int i = 0; i < Math.Min(3, views.Count); i++) yield return Costs(views[i]);
            if (_controller.Drawing == null) yield break;
            Watching();
            // Should the game go down in what follows, this much is there.
            Keep(_report.ToString());
            yield return Work();
        }

        // What there is

        private IEnumerator Facts()
        {
            Line("CS1_ProceduralObjects " + typeof(Mod).Assembly.GetName().Version + ", city \"" + City.Name + "\", screen " + Screen.width + " x " + Screen.height + ", " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            Line("Unity " + Application.unityVersion + ", draws on a thread of its own: " + SystemInfo.graphicsMultiThreaded + ", " + _camera.actualRenderingPath + ", anti-aliasing " + QualitySettings.antiAliasing + ", shadow cascades " + QualitySettings.shadowCascades);
            Line("Memory of the game's own code: " + GC.GetTotalMemory(false) / 1048576 + " MB");
            if (Singleton<PluginManager>.exists)
            {
                List<string> mods = new List<string>();
                foreach (PluginManager.PluginInfo p in Singleton<PluginManager>.instance.GetPluginsInfo())
                    if (p.isEnabled) mods.Add(p.name + (p.userModInstance is IUserMod ? " " + ((IUserMod)p.userModInstance).Name : ""));
                Line("Mods that are on: " + string.Join(", ", mods.ToArray()));
            }
            Line("");
            Drawing d = _controller.Drawing;
            if (d == null) { Line("The old mod shows the objects. Trouble: " + City.Trouble); yield break; }
            CityRecord record = City.Record;
            Missing missing = _controller.Missing;
            Line("Objects: " + record.Objects.Count + " in the city, " + d.Shows + " shown, " + missing.Hidden + " without an asset, " + d.Problems.Count + " that cannot be shown, " + missing.Plain + " without their picture or font");
            if (d.Shows + missing.Hidden + d.Problems.Count != record.Objects.Count || City.Trouble != Trouble.None) Problem("Not every object is accounted for. Trouble: " + City.Trouble + " " + City.Reason);
            foreach (string s in d.Problems) Problem(s);
            foreach (string s in _pictures.Problems) Problem(s);
            foreach (string s in _pictures.Fonts.Problems) Problem(s);
            Line("They are " + d.Meshes + " meshes with " + d.Looks + " looks, and " + _pictures.Count + " pictures of " + _pictures.Bytes / 1048576 + " MB");
            Line("Missing:");
            foreach (MissingThing t in missing.Things) Line("  " + t.Kind + " " + t.Name + ", " + t.Objects + " objects" + (t.Kind == MissingThing.Kinds.Package ? ", " + string.Join(", ", t.Assets.ToArray()) : ""));

            SortedDictionary<string, int> shaders = new SortedDictionary<string, int>(), locked = new SortedDictionary<string, int>();
            foreach (StoredObject o in record.Objects)
            {
                Asset a = _assets.Find(o.Asset, o.Kind == StoredObject.Building);
                if (a == null) continue;
                Material game = a.Known != null ? null : GameMaterial(o);
                Add(shaders, a.Material.shader.name + ", " + a.Way + (game != null && game.shader != a.Material.shader ? ", which the game itself draws with " + game.shader.name : ""));
                if (a.IsClosed && a.Form == null) Add(locked, a.Name);
            }
            Line("Shaders:");
            foreach (KeyValuePair<string, int> s in shaders) Line("  " + s.Key + ": " + s.Value + " objects");
            if (locked.Count > 0) Line("Assets whose shape cannot be read:");
            foreach (KeyValuePair<string, int> s in locked) Line("  " + s.Key + ": " + s.Value + " objects");
            _assets.Rest();
        }

        private static void Add(SortedDictionary<string, int> all, string key)
        {
            int n;
            all.TryGetValue(key, out n);
            all[key] = n + 1;
        }

        /// <summary>The material the game has for the same asset, or null.</summary>
        private static Material GameMaterial(StoredObject o)
        {
            if (o.Kind == StoredObject.Building) return PrefabCollection<BuildingInfo>.LoadedExists(o.Asset) ? PrefabCollection<BuildingInfo>.FindLoaded(o.Asset).m_material : null;
            return PrefabCollection<PropInfo>.LoadedExists(o.Asset) ? PrefabCollection<PropInfo>.FindLoaded(o.Asset).m_material : null;
        }

        /// <summary>The list of what is missing, as the player sees it.</summary>
        private IEnumerator Windows()
        {
            if (_controller.Drawing == null) yield break;
            _controller.TellMissing();
            // Steam takes a while to tell what the packages are called.
            yield return Wait(6f);
            Shot shot = null;
            yield return Take(delegate(Shot s) { shot = s; });
            _shots.Save(shot, "00 list of what is missing");
            _shots.SaveCrop(shot, new Vector2(0.5f, 0.5f), "00 list of what is missing, in full size");
            shot.Forget();
            Say(null);
        }

        private void Say(Message message) { typeof(Controller).GetMethod("Say", Hidden).Invoke(_controller, new object[] { message }); }

        /// <summary>Opens and closes Move It. Its part for these objects must not give errors.</summary>
        private IEnumerator MoveIt()
        {
            Type type = null;
            if (Singleton<PluginManager>.exists)
                foreach (PluginManager.PluginInfo p in Singleton<PluginManager>.instance.GetPluginsInfo())
                    if (p.isEnabled) foreach (Assembly a in p.GetAssemblies()) type = type ?? (a.GetName().Name == "MoveIt" ? a.GetType("MoveIt.MoveItTool") : null);
            FieldInfo one = type == null ? null : type.GetField("instance", Hidden);
            Behaviour tool = one == null ? null : one.GetValue(null) as Behaviour;
            if (tool == null) { Line("Move It is not there."); yield break; }
            if (type.GetField("PO", Hidden) == null) { Line("CS1_Select is there in place of Move It. It has no part of its own for these objects, so there is nothing to try."); yield break; }
            int before = _errors.Count;
            tool.enabled = true;
            yield return Frames(30);
            bool open = tool.enabled;
            tool.enabled = false;
            yield return Frames(10);
            Line("Move It was opened (" + open + ") and closed, with " + (_errors.Count - before) + " errors.");
            if (_errors.Count > before) Problem("Move It gives errors.");
        }

        // Where to look

        private const string PlacesName = "places.txt";

        private List<View> Places()
        {
            string path = Path.Combine(Folder, PlacesName);
            List<View> views = Views.Load(path, City.Name);
            if (views != null) { Line("Looks from the same places as last time."); return views; }
            views = new List<View>();
            Transform t = _camera.transform;
            Vector3 at = t.position + t.forward * 100f;
            if (_controller.Drawing != null) views.AddRange(Views.In(City.Record.Objects, delegate(StoredObject o) { return o.Position == null || o.Rotation == null ? null : _assets.Find(o.Asset, o.Kind == StoredObject.Building); }, Height));
            views.Add(new View { Name = "where the player was", From = t.position, At = at });
            Views.Save(path, City.Name, views);
            if (_assets != null) _assets.Rest();
            return views;
        }

        private static float Ground(Vector3 p)
        {
            return Mathf.Max(Singleton<TerrainManager>.instance.SampleRawHeightSmoothWithWater(p, false, 0f), Singleton<BuildingManager>.instance.SampleSmoothHeight(p, ItemClass.Layer.Default));
        }

        /// <summary>From here on nothing moves but what the test moves.</summary>
        private IEnumerator Freeze()
        {
            _frozen = true;
            _wasPaused = Singleton<SimulationManager>.instance.SimulationPaused;
            Singleton<SimulationManager>.instance.SimulationPaused = true;
            Transform t = _camera.transform;
            _place = t.position;
            _turn = t.rotation;
            _near = _camera.nearClipPlane;
            _far = _camera.farClipPlane;
            _shadows = QualitySettings.shadowDistance;
            _nearest = _near;
            _farthest = _far;
            if (_eye == null) yield break;
            _nearest = Private(_eye, "m_originalNearPlane", _near);
            _farthest = Private(_eye, "m_originalFarPlane", _far);
            // The game has a tool for looking without its interface. It takes away the names, the borders and the icons too.
            ToolsModifierControl.SetTool<CameraTool>();
            yield return Frames(3);
            _shield = Shield.Raise();
            _eye.enabled = false;
        }

        private static float Private(object o, string field, float otherwise)
        {
            FieldInfo f = o.GetType().GetField(field, Hidden);
            return f == null ? otherwise : (float)f.GetValue(o);
        }

        private void Unfreeze()
        {
            if (!_frozen) return;
            _frozen = false;
            if (Singleton<SimulationManager>.exists) Singleton<SimulationManager>.instance.SimulationPaused = _wasPaused;
            if (_camera != null)
            {
                _camera.transform.position = _place;
                _camera.transform.rotation = _turn;
                _camera.nearClipPlane = _near;
                _camera.farClipPlane = _far;
            }
            QualitySettings.shadowDistance = _shadows;
            if (_shield != null) _shield.Lower();
            if (_eye == null) return;
            _eye.enabled = true;
            ToolsModifierControl.SetTool<DefaultTool>();
        }

        private void Look(View view)
        {
            _view = view;
            Hold();
        }

        private void Hold()
        {
            if (_view == null || !_frozen || _camera == null) return;
            float far = _view.Distance;
            _camera.transform.position = _view.From;
            _camera.transform.LookAt(_view.At);
            _camera.nearClipPlane = Mathf.Max(_nearest, far * 0.004f);
            _camera.farClipPlane = Mathf.Max(_farthest, far * 2f);
            QualitySettings.shadowDistance = Mathf.Clamp(far * 4f, 400f, 4000f);
            if (Singleton<RenderManager>.exists) Singleton<RenderManager>.instance.CameraHeight = Mathf.Max(far * 0.17f, _view.From.y - _view.At.y);
        }

        // What is drawn

        private void Set(Show what, bool all)
        {
            _show = what;
            if (_ours != null) _ours.SetActive(what == Show.Ours);
            if (_controller != null && _controller.Drawing != null) _controller.Drawing.Far = all ? 1000f : _controller.Settings.Far;
            if (_old != null) { _old.On = what == Show.OneByOne; _old.All = all; }
            if (_oldMod != null) _oldMod.enabled = what == Show.OldMod;
        }

        private IEnumerator MakeOldWay()
        {
            Stopwatch time = Stopwatch.StartNew();
            _old = new OldWay(_assets, _pictures);
            Dictionary<uint, bool> hidden = new Dictionary<uint, bool>();
            foreach (StoredLayer l in City.Record.Layers) if (l.Hidden) hidden[l.Id] = true;
            List<StoredObject> objects = City.Record.Objects;
            for (int i = 0; i < objects.Count; i++)
            {
                if (!hidden.ContainsKey(objects[i].Layer)) _old.Add(objects[i]);
                if (i % 400 == 399) yield return null;
            }
            _assets.Rest();
            _pictures.Rest();
            Line("");
            Line("One by one: " + _old.Count + " objects, made in " + time.ElapsedMilliseconds + " ms");
        }

        private void Update() { Hold(); }

        private void LateUpdate()
        {
            Hold();
            if (_old != null && _old.On && _camera != null)
            {
                _inHanding.Start();
                _old.Draw(_camera.transform.position, _controller.Settings.Far, Singleton<SimulationManager>.instance.m_isNightTime);
                _inHanding.Stop();
            }
            if (_few != null && _few.On && _camera != null) _few.Draw(_camera.transform.position, 1f, false);
            if (!_ask || Eye == null) return;
            _ask = false;
            _taken = Eye();
        }

        // Pictures

        private IEnumerator Take(Action<Shot> done)
        {
            if (Eye != null)
            {
                _ask = true;
                while (_ask) yield return null;
            }
            else
            {
                yield return new WaitForEndOfFrame();
                _taken = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                _taken.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0, false);
                _taken.Apply(false);
            }
            done(_shots.Of(_taken));
            _taken = null;
        }

        private IEnumerator Visit(string name, View view)
        {
            Show mod = _controller.Drawing != null ? Show.Ours : Show.OldMod;
            Set(mod, false);
            Look(view);
            // Everything in view gets its full detail.
            yield return Frames(60);
            Shot seen = null, without = null;
            yield return Take(delegate(Shot s) { seen = s; });
            string about = name + (mod == Show.Ours ? ", ours" : ", old mod");
            _shots.Save(seen, about);
            _shots.SaveCrop(seen, new Vector2(0.5f, 0.5f), about + ", in full size");
            Set(Show.Nothing, false);
            yield return Frames(4);
            yield return Take(delegate(Shot s) { without = s; });
            _shots.Save(without, name + ", without");
            float fills = Shots.Different(seen.Small, without.Small, null);
            seen.Forget();
            without.Forget();
            if (mod == Show.OldMod) { Line(name + ": the objects fill " + Number(fills) + " % of the picture"); yield break; }

            // Now all objects in view, however far away, because the distance is not cut off at the same place for a mesh of many.
            Shot first = null, single = null, second = null;
            Set(Show.Ours, true);
            yield return Frames(4);
            yield return Take(delegate(Shot s) { first = s; });
            Set(Show.OneByOne, true);
            yield return Frames(4);
            yield return Take(delegate(Shot s) { single = s; });
            Set(Show.Ours, true);
            yield return Frames(4);
            yield return Take(delegate(Shot s) { second = s; });
            float itself = Shots.Different(first.Small, second.Small, null), different = Shots.Different(single.Small, first.Small, second.Small);
            Line(name + ": the objects fill " + Number(fills) + " % of the picture. Joined and one by one differ in " + Number(different) + " %, and two pictures of the same in " + Number(itself) + " %");
            if (different > Allowed) Problem("It does not look the same as one by one.");
            if (different > 0.02f)
            {
                Vector2 worst = _shots.Worst(single.Small, first.Small);
                _shots.Save(single, name + ", one by one");
                _shots.SaveDifference(first, single, name + ", what differs");
                _shots.SaveCrop(first, worst, name + ", where it differs, joined");
                _shots.SaveCrop(single, worst, name + ", where it differs, one by one");
            }
            first.Forget();
            single.Forget();
            second.Forget();
            Set(Show.Ours, false);
        }

        /// <summary>The same in one of the views where the game shows everything in gray.</summary>
        private IEnumerator Info(List<View> views)
        {
            if (!Singleton<InfoManager>.exists || _eye == null || views.Count < 2) yield break;
            InfoManager info = Singleton<InfoManager>.instance;
            info.SetCurrentMode(InfoManager.InfoMode.Density, InfoManager.SubInfoMode.Default);
            yield return Frames(30);
            yield return Visit("info view, " + views[1].Name, views[1]);
            info.SetCurrentMode(InfoManager.InfoMode.None, InfoManager.SubInfoMode.Default);
            yield return Frames(30);
        }

        // Time

        private void Before(Camera camera) { if (camera == _camera) _inCamera.Start(); }
        private void After(Camera camera) { if (camera == _camera) _inCamera.Stop(); }

        private IEnumerator Costs(View view)
        {
            Look(view);
            List<Show> ways = new List<Show> { Show.Nothing };
            if (_controller.Drawing != null) { ways.Add(Show.Ours); ways.Add(Show.OneByOne); }
            if (_oldMod != null) ways.Add(Show.OldMod);
            foreach (bool all in _controller.Drawing != null ? new bool[] { false, true } : new bool[] { false })
            {
                Dictionary<Show, float[]> sums = new Dictionary<Show, float[]>();
                // Each in turn, and the best of two, because other things on the computer take their time too.
                for (int round = 0; round < 2; round++)
                    foreach (Show way in ways)
                    {
                        Set(way, all);
                        yield return Measure(15, 30);
                        float[] now = { _drawing + _handing, _frame, _slow, _handing }, best;
                        if (!sums.TryGetValue(way, out best)) sums[way] = now; else for (int i = 0; i < now.Length; i++) best[i] = Mathf.Min(best[i], now[i]);
                    }
                Line("Time for a frame, " + view.Name + (all ? ", with every object turned on however far away" : ""));
                foreach (Show way in ways)
                {
                    float[] s = sums[way], nothing = sums[Show.Nothing];
                    Line("  " + (way + ":").PadRight(10) + " " + Number(s[0]) + " ms of drawing on the main thread" + (way == Show.Nothing ? "" : ", " + Number(s[0] - nothing[0]) + " ms of it for the objects") + ". Whole frame " + Number(s[1]) + " ms, the slowest " + Number(s[2]) + " ms");
                }
            }
            Set(ways[1], false);
        }

        private IEnumerator Measure(int skip, int count)
        {
            // Without a limit, or everything looks equally fast.
            if (!_free)
            {
                _sync = QualitySettings.vSyncCount;
                _limit = Application.targetFrameRate;
                _free = true;
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
            }
            GC.Collect();
            yield return Frames(skip);
            float[] frame = new float[count], drawing = new float[count], handing = new float[count];
            for (int i = 0; i < count; i++)
            {
                _inCamera.Reset();
                _inHanding.Reset();
                yield return null;
                frame[i] = Time.unscaledDeltaTime * 1000f;
                drawing[i] = (float)_inCamera.Elapsed.TotalMilliseconds;
                handing[i] = (float)_inHanding.Elapsed.TotalMilliseconds;
            }
            Limited();
            Array.Sort(frame);
            Array.Sort(drawing);
            Array.Sort(handing);
            _frame = frame[count / 2];
            _slow = frame[count - 1];
            _drawing = drawing[count / 2];
            _handing = handing[count / 2];
        }

        private void Limited()
        {
            if (!_free) return;
            _free = false;
            QualitySettings.vSyncCount = _sync;
            Application.targetFrameRate = _limit;
        }

        /// <summary>Our own work in a frame, and whether it makes new memory. Other threads can make some meanwhile, so the best of a few tries counts.</summary>
        private void Watching()
        {
            Vector3 from = _camera.transform.position;
            long least = long.MaxValue;
            double time = double.MaxValue;
            for (int k = 0; k < 5; k++)
            {
                _controller.Drawing.Watch(from, false);
                long bytes = GC.GetTotalMemory(false);
                Stopwatch t = Stopwatch.StartNew();
                for (int i = 0; i < 100; i++) _controller.Drawing.Watch(from, false);
                time = Math.Min(time, t.Elapsed.TotalMilliseconds / 100.0);
                least = Math.Min(least, GC.GetTotalMemory(false) - bytes);
            }
            Line("Our own work in a frame: " + time.ToString("0.000", CultureInfo.InvariantCulture) + " ms and " + Math.Max(0, least) / 100 + " bytes of new memory");
            if (least > 0) Problem("It makes new memory in every frame.");
        }

        // The end

        private void Finish(string why)
        {
            if (_finished) return;
            _finished = true;
            bool ours = _controller != null && _controller.Drawing != null;
            try
            {
                Limited();
                TakeBack();
                Set(ours ? Show.Ours : Show.OldMod, false);
                if (_old != null) _old.Close();
                if (_few != null) _few.Close();
                Unfreeze();
                if (_shots != null) _shots.Close();
                // The next save goes through our own writer, as if something had been changed and put back.
                if (why == null && ours && City.Trouble == Trouble.None) lock (City.Record) City.Record.Touch();
            }
            catch (Exception e) { Problem(e.ToString()); }
            Line("");
            if (why != null) Line("NOT FINISHED. " + why);
            Line("Problems: " + Problems);
            Line("Errors in the game's log meanwhile: " + _errors.Count);
            foreach (string e in _errors) Line("  " + e);
            Report = _report.ToString();
            Keep(Report);
            Log.Write("The test in the game has ended. " + (why ?? "") + " Problems: " + Problems);
            Destroy(this);
            if (_controller == null || Controller.Current != _controller) return;
            Say(new Message { Title = "Test", Words = (why == null ? "The test is done. It made " + _shots.Count + " pictures.\n\n" + (!ours ? "Now close the game without saving." : !_brought ? "Now save this copy of the city under the same name, and close the game." : "Look around as long as you like. Then save the city under a new name, and close the game.") : "The test was not finished. " + why) });
        }

        /// <summary>Each test has a folder of its own.</summary>
        private void MakeFolder()
        {
            if (_folder != null) return;
            string folder = Path.Combine(Folder, DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
            Directory.CreateDirectory(folder);
            _folder = folder;
        }

        private void Keep(string report)
        {
            try
            {
                MakeFolder();
                File.WriteAllText(Path.Combine(_folder, "report.txt"), report);
            }
            catch (Exception e) { Log.Write("The report could not be saved. " + e); }
        }

        // Small things

        private static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
        private static IEnumerator Wait(float seconds) { for (float until = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < until;) yield return null; }
        private static string Number(float v) { return v.ToString("0.00", CultureInfo.InvariantCulture); }
        private void Line(string s) { _report.AppendLine(s); }

        private void Problem(string s)
        {
            Problems++;
            Line("  PROBLEM: " + s);
        }
    }

    /// <summary>Keeps mouse and keys away from the city the way the game's own messages do, but shows nothing.</summary>
    internal sealed class Shield : MonoBehaviour
    {
        private UIComponent _panel;
        private bool _done;

        public static Shield Raise()
        {
            UIComponent panel = UIView.GetAView().AddUIComponent(typeof(UIPanel));
            panel.size = Vector2.zero;
            Shield shield = panel.gameObject.AddComponent<Shield>();
            shield._panel = panel;
            UIView.PushModal(panel);
            return shield;
        }

        public void Lower()
        {
            _done = true;
            Update();
        }

        private void Update()
        {
            // A message of the game can lie on top, and that one has to go first.
            if (!_done || UIView.GetModalComponent() != _panel) return;
            UIView.PopModal();
            Destroy(gameObject);
        }
    }
}
