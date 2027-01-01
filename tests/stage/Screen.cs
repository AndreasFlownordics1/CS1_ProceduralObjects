using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using ColossalFramework;
using ColossalFramework.IO;
using ColossalFramework.Plugins;
using ColossalFramework.Threading;
using ColossalFramework.UI;
using UnityEngine;

namespace Bench
{
    /// <summary>The game's own interface, read from its files and run by its own code, with nothing below it. After CS1_CityCheck.</summary>
    public class GameScreen
    {
        private const BindingFlags Hidden = BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic;
        /// <summary>Parts of the screen that have nothing to do with the toolbar, or need a city to run.</summary>
        private static readonly string[] Closed = { "PoliciesPanel", "EconomyPanel", "UnlockingPanel", "ChirperPanel", "RadioPanel", "ThumbnailBar", "InfoPanel" };
        /// <summary>The game's own scripts that run. All of the interface code around them does too.</summary>
        private static readonly string[] Running = { "GameMainToolbar", "TutorialUITag", "TutorialAdvisorPanel", "AssetSearchBar", "PoliciesPanel", "EconomyPanel", "UnlockingPanel" };

        public readonly UIView View;
        public readonly Camera Camera;
        public readonly GameFiles Files;
        private readonly GameObject _root, _shelf;
        private readonly ToolController _tools;
        private readonly Dictionary<Type, ToolBase> _toolList = new Dictionary<Type, ToolBase>();

        public GameScreen(string game, Func<string, Font> fonts, Func<Camera, Camera> aim)
        {
            // Before anything else: the game saves next to this project, and never where the player's own cities and settings are.
            string here = Path.GetFullPath(".");
            DataLocation.companyName = Path.Combine(here, "Data");
            DataLocation.productName = "Game";
            DataLocation.isEditor = true;
            if (!DataLocation.localApplicationData.StartsWith(here, StringComparison.OrdinalIgnoreCase)) throw new Exception("The game would use " + DataLocation.localApplicationData);

            // Nothing in here wakes up, so the managers only answer what they are asked.
            GameObject shelf = _shelf = new GameObject("Shelf");
            shelf.SetActive(false);
            Single<GameSettings>(shelf);
            foreach (string file in new string[] { Settings.gameSettingsFile, Settings.userGameState, Settings.sharedSettings, Settings.devGameSettingsFile, "colossal" }) GameSettings.AddSettingsFile(new SettingsFile { fileName = file });
            UIMarkupTokenizer.settingsLocaleID = "KEYNAME";
            // The game sets it together with its language, and its fields for numbers need it.
            ColossalFramework.Globalization.LocaleManager.cultureInfo = new System.Globalization.CultureInfo("en-US");
            UIMarkupTokenizer.settingsFile = Settings.inputSettingsFile;
            UIMarkupTokenizer.settingsClass = typeof(DefaultSettings);
            UIMarkupTokenizer.settingsColor = new Color32(10, 33, 64, 255);
            ThreadHelper.EnsureHelper();
            Single<PluginManager>(shelf);
            Single<LoadingManager>(shelf);
            SimulationManager simulation = Single<SimulationManager>(shelf);
            simulation.m_metaData = new SimulationMetaData();
            simulation.m_serializableDataStorage = new Dictionary<string, byte[]>();
            Set(simulation, "m_ManagersWrapper", new ManagersWrapper());
            Single<InfoManager>(shelf);
            Single<TerrainManager>(shelf).m_properties = shelf.AddComponent<TerrainProperties>();
            Set(Single<EconomyManager>(shelf), "m_EconomyWrapper", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(EconomyWrapper)));
            _tools = shelf.AddComponent<ToolController>();
            _tools.m_mode = ItemClass.Availability.Game;
            foreach (Type t in typeof(ToolBase).Assembly.GetTypes()) if (typeof(ToolBase).IsAssignableFrom(t) && !t.IsAbstract) _toolList[t] = (ToolBase)shelf.AddComponent(t);
            Set(_tools, "m_tools", new List<ToolBase>(_toolList.Values).ToArray());
            Single<ToolManager>(shelf).m_properties = _tools;
            Hold();

            Files = new GameFiles(Path.Combine(game, "Cities_Data"), fonts, typeof(ToolBase).Assembly, typeof(UIView).Assembly);
            Files.Wants = delegate(Type t) { return t.Assembly == typeof(UIView).Assembly || Array.IndexOf(Running, t.Name) >= 0; };
            Files.Hollow = delegate(string name) { return Array.IndexOf(Closed, name) >= 0; };

            _root = Files.Make("level9", typeof(UIView), shelf.transform);
            _root.SetActive(false);
            _root.transform.SetParent(null, false);
            foreach (string name in Closed) { UIComponent c = Named(name); if (c != null) c.isVisible = false; }
            Camera = _root.AddComponent<Camera>();
            Camera.orthographic = true;
            Camera.orthographicSize = 1f;
            Camera.nearClipPlane = -10f;
            aim(Camera);
            View = _root.GetComponent<UIView>();
            Set(View, "m_UICamera", Camera);
            Set(View, "m_MeshRenderer", _root.GetComponent<MeshRenderer>());
            Set(View, "m_MeshFilter", _root.GetComponent<MeshFilter>());
            Set(_root.GetComponent<UIInput>(), "m_UICamera", Camera);
            Set(View, "m_PanelsLibrary", ScriptableObject.CreateInstance<UIDynamicPanels>());
            View.panelsLibrary.m_DynamicPanels = new UIDynamicPanels.DynamicPanelInfo[0];
            _root.AddComponent<TestMouse>();

            Single<UITemplateManager>(shelf);
        }

        /// <summary>A place for things that must never wake up, such as the game's assets.</summary>
        public Transform Shelf { get { return _shelf.transform; } }

        /// <summary>The interface wakes up as when a city is loaded.</summary>
        public void Open()
        {
            _root.SetActive(true);
            // What a page in the options is made from. The game has it in the file of its main menu, with one part inside the other, and it takes
            // them apart itself when they wake up.
            Files.Make("sharedassets6.assets", "OptionsScrollPanelTemplate", _shelf.transform).transform.SetParent(null, false);
            Files.Make("sharedassets6.assets", "KeyBindingTemplate", _shelf.transform).transform.SetParent(null, false);
        }

        /// <summary>The game tells everybody that the city is there. Its toolbar stays empty, because filling it takes longer than a whole test.</summary>
        public void LevelLoaded()
        {
            Tell("m_simulationDataReady");
            Tell("m_levelLoaded", SimulationManager.UpdateMode.LoadGame);
            // The toolbar would do this when it is full.
            UIView.Show(true);
        }

        private static void Tell(string what, params object[] about)
        {
            Delegate d = (Delegate)typeof(LoadingManager).GetField(what, Hidden).GetValue(Singleton<LoadingManager>.instance);
            if (d == null) return;
            foreach (Delegate one in d.GetInvocationList()) if (!(one.Target is MainToolbar)) one.DynamicInvoke(about);
        }

        /// <summary>The game lets go of its tools whenever a part of the toolbar is destroyed, and finds them again in the city.</summary>
        public void Hold()
        {
            typeof(ToolsModifierControl).GetField("m_ToolController", Hidden).SetValue(null, _tools);
            typeof(ToolsModifierControl).GetField("m_Tools", Hidden).SetValue(null, _toolList);
        }

        private UIComponent Named(string name)
        {
            foreach (UIComponent c in _root.GetComponentsInChildren<UIComponent>(true)) if (c.gameObject.name == name) return c;
            return null;
        }

        public static T Single<T>(GameObject shelf) where T : Component
        {
            T one = shelf.AddComponent<T>();
            typeof(Singleton<T>).GetField("sInstance", Hidden).SetValue(null, one);
            return one;
        }

        public static void Set(object target, string field, object value)
        {
            for (Type t = target.GetType(); t != null; t = t.BaseType)
            {
                FieldInfo f = t.GetField(field, Hidden | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (f == null) continue;
                f.SetValue(target, value);
                return;
            }
            throw new MissingFieldException(target.GetType().Name, field);
        }

        /// <summary>The game has loaded an asset.</summary>
        public T Prefab<T>(string name, Action<T> fill) where T : PrefabInfo
        {
            GameObject o = new GameObject(name);
            o.transform.SetParent(_shelf.transform, false);
            T p = o.AddComponent<T>();
            fill(p);
            p.m_prefabInitialized = true;
            FastList<PrefabCollection<T>.PrefabData> all = (FastList<PrefabCollection<T>.PrefabData>)typeof(PrefabCollection<T>).GetField("m_scenePrefabs", Hidden).GetValue(null);
            PrefabCollection<T>.PrefabData d = new PrefabCollection<T>.PrefabData { m_name = name, m_refcount = 1, m_prefab = p };
            p.m_prefabDataIndex = all.m_size;
            all.Add(d);
            ((Dictionary<string, PrefabCollection<T>.PrefabData>)typeof(PrefabCollection<T>).GetField("m_prefabDict", Hidden).GetValue(null))[name] = d;
            return p;
        }
    }
}
