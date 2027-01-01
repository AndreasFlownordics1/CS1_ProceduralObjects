using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using System.Threading;
using ColossalFramework;
using ColossalFramework.IO;
using ColossalFramework.Packaging;
using ColossalFramework.PlatformServices;
using ColossalFramework.Plugins;
using ColossalFramework.Threading;
using ColossalFramework.UI;
using ICities;
using UnityEngine;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>
    /// The game without its native part and without a map. It loads mods from folders, opens and saves cities and turns mods on and off with its
    /// own code. Only what lies between those steps is left out: scenes, prefabs and the loading screen. What belongs to the simulation runs on
    /// another thread, as in the game.
    /// </summary>
    internal sealed class Game
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        public readonly LittleUnity Unity = new LittleUnity();
        /// <summary>The player's folder. It is made anew for each test and lies in bin.</summary>
        public readonly string Folder;
        public readonly SimulationManager Simulation;
        public readonly LoadingManager Loading;
        public readonly PluginManager Plugins;
        private readonly ToolController _tools;

        public Game(string folder)
        {
            // Before anything else, so nothing here can touch the folder with the player's own cities and settings.
            folder = Path.GetFullPath(folder);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);
            DataLocation.companyName = folder;
            DataLocation.productName = "Player";
            DataLocation.isEditor = true;
            Folder = DataLocation.localApplicationData;
            Unity.Folder = folder;
            if (!Folder.StartsWith(folder, StringComparison.OrdinalIgnoreCase)) throw new Exception("The game would use " + Folder);

            ThreadHelper.EnsureHelper();
            // The list of what is turned on lies in a file with settings. The game saves them on a thread of its own, which looks for this part
            // the moment it starts. So the part has to be known before that, or now and then the thread stops with an error.
            Call(Manager<GameSettings>(), "Awake");
            GameSettings.AddSettingsFile(new SettingsFile[] { new SettingsFile { fileName = global::Settings.userGameState }, new SettingsFile { fileName = global::Settings.gameSettingsFile } });
            PluginManager.assetStateSettingsFile = global::Settings.userGameState;
            PluginManager.userModType = typeof(IUserMod);
            Plugins = Manager<PluginManager>();

            _tools = (ToolController)Unity.Asleep(typeof(ToolController));
            _tools.m_mode = ItemClass.Availability.Game;
            // The old mod puts its own tool in this list.
            Set(_tools, "m_tools", new ToolBase[0]);
            typeof(ToolsModifierControl).GetField("m_ToolController", Any).SetValue(null, _tools);
            Set(Manager<ToolManager>(), "m_properties", _tools);

            Loading = Manager<LoadingManager>();
            Set(Loading, "m_loadingAnimation", Unity.Asleep(typeof(LoadingAnimation)));
            Set(Loading, "m_AutoSaveTimer", FormatterServices.GetUninitializedObject(typeof(LoadingManager.AutoSaveTimer)));
            foreach (string name in new string[] { "m_loadingProfilerMain", "m_loadingProfilerSimulation", "m_loadingProfilerScenes" }) Set(Loading, name, new LoadingProfiler());
            Set(Loading, "m_essentialScenesLoaded", true);

            Simulation = Manager<SimulationManager>();
            Set(Simulation, "m_buildIndexHistory", new uint[32]);
            Set(Simulation, "m_nightCount", new SavedInt("night", global::Settings.userGameState, 0));
            Set(Simulation, "m_pauseOnLoad", new SavedBool("pause", global::Settings.gameSettingsFile, false));
            Simulation.m_ManagersWrapper = new ManagersWrapper();
            Loading.m_metaDataReady += delegate { Call(Loading, "CreateRelay"); Call(Simulation, "CreateRelay"); };
            Loading.m_levelUnloaded += delegate { Call(Loading, "ReleaseRelay"); Call(Simulation, "ReleaseRelay"); };
        }

        // Things in the game that can only be reached from inside

        private static FieldInfo Field(Type t, string name)
        {
            for (; t != null; t = t.BaseType)
            {
                FieldInfo f = t.GetField(name, Any);
                if (f != null) return f;
            }
            throw new MissingFieldException(name);
        }

        public static void Set(object o, string name, object value) { Field(o.GetType(), name).SetValue(o, value); }
        public static object Get(object o, string name) { return Field(o.GetType(), name).GetValue(o); }

        public static object Call(object o, string name, params object[] with)
        {
            for (Type t = o.GetType(); t != null; t = t.BaseType)
                foreach (MethodInfo m in t.GetMethods(Any))
                    if (m.Name == name && m.GetParameters().Length == with.Length)
                    {
                        try { return m.Invoke(o, with); }
                        catch (TargetInvocationException e) { throw new Exception(name + " failed. " + e.InnerException); }
                    }
            throw new MissingMethodException(name);
        }

        /// <summary>One of the game's managers. It is made without its constructor and start, which look for the rest of the game, and gets the empty lists and locks it would have made.</summary>
        private T Manager<T>() where T : MonoBehaviour
        {
            T m = (T)Part(typeof(T));
            typeof(Singleton<T>).GetField("sInstance", Any).SetValue(null, m);
            return m;
        }

        /// <summary>The same for something else in the game or in a mod.</summary>
        public Component Part(Type type)
        {
            Component c = Unity.Asleep(type);
            for (Type t = type; t != null && t.Namespace != "UnityEngine"; t = t.BaseType)
                foreach (FieldInfo f in t.GetFields(Any))
                {
                    if (f.IsStatic || f.FieldType.IsValueType || f.FieldType.IsArray || f.FieldType.IsAbstract || typeof(Delegate).IsAssignableFrom(f.FieldType) || f.GetValue(c) != null) continue;
                    if ((f.FieldType == typeof(object) || f.FieldType.IsGenericType) && f.FieldType.GetConstructor(Type.EmptyTypes) != null) f.SetValue(c, Activator.CreateInstance(f.FieldType));
                }
            return c;
        }

        /// <summary>The game has a map: land that goes up to the east by one meter for each 64, and room for a few buildings, roads and props.</summary>
        public void Map()
        {
            ushort nothing;
            Manager<BuildingManager>().m_buildings = new Array16<Building>(16);
            NetManager roads = Manager<NetManager>();
            roads.m_nodes = new Array16<NetNode>(16);
            roads.m_segments = new Array16<NetSegment>(16);
            roads.m_lanes = new Array32<NetLane>(16);
            PropManager props = Manager<PropManager>();
            props.m_props = new Array16<PropInstance>(16);
            props.m_props.CreateItem(out nothing);
            props.m_propGrid = new ushort[270 * 270];
            props.m_updatedProps = new ulong[1024];
            // What the game asks when a prop comes or goes.
            Manager<InstanceManager>();
            DistrictManager areas = Manager<DistrictManager>();
            areas.m_parks = new Array8<DistrictPark>(128);
            areas.m_parkGrid = new DistrictManager.Cell[512 * 512];
            RenderManager shown = Manager<RenderManager>();
            shown.m_groups = new RenderGroup[45 * 45];
            Set(shown, "m_updatedGroups1", new ulong[32]);
            Manager<TreeManager>().m_trees = new Array32<TreeInstance>(16);
            ushort[] heights = new ushort[1081 * 1081];
            // Each number is 16 meters from the next, and counts in steps of a 64th of a meter.
            for (int i = 0; i < heights.Length; i++) heights[i] = (ushort)(50 * 64 + (i % 1081) * 16);
            Set(Manager<TerrainManager>(), "m_rawHeights", heights);
        }

        /// <summary>The player has put a prop of the game in the city.</summary>
        public ushort Put(string name, Vector3 at, float angle)
        {
            ushort number = 0;
            Simulate(delegate
            {
                ColossalFramework.Math.Randomizer dice = new ColossalFramework.Math.Randomizer(7);
                Singleton<PropManager>.instance.CreateProp(out number, ref dice, PrefabCollection<PropInfo>.FindLoaded(name), at, angle, true);
            });
            return number;
        }

        /// <summary>The tool that the player has in the hand.</summary>
        public ToolBase Tool { set { Set(_tools, "m_currentTool", value); } }

        // Time

        /// <summary>The next pictures on the screen.</summary>
        public void Frames(int count) { for (int i = 0; i < count; i++) Unity.Frame(); }

        /// <summary>What the game does on the thread of the simulation. First comes what it has been asked to do there. The main thread goes on in the meantime.</summary>
        public void Simulate(Action what)
        {
            Exception wrong = null;
            Queue<AsyncTaskBase> asked = (Queue<AsyncTaskBase>)Get(Simulation, "m_simulationActions");
            Thread thread = new Thread(delegate()
            {
                try
                {
                    while (asked.Count > 0)
                    {
                        AsyncAction next = asked.Dequeue() as AsyncAction;
                        // The others are the game's own steps when a city is opened or closed, and those are done or left out by Open and Menu.
                        if (next != null) next.Execute();
                    }
                    what();
                }
                catch (Exception e) { wrong = e; }
            });
            thread.Start();
            for (int i = 0; !thread.Join(1); i++)
            {
                if (i > 60000) throw new Exception("The simulation never came to an end.");
                Frames(1);
            }
            if (wrong != null) throw new Exception("In the simulation. " + wrong);
        }

        // Mods

        private readonly Dictionary<string, PluginManager.PluginInfo> _new = new Dictionary<string, PluginManager.PluginInfo>();
        private readonly List<PluginManager.PluginInfo> _on = new List<PluginManager.PluginInfo>();

        /// <summary>Puts a mod on the computer. It comes to life with <see cref="Start"/>.</summary>
        /// <param name="number">Its number in the Workshop, or 0 for one in the player's own folder.</param>
        public PluginManager.PluginInfo Install(string name, ulong number, bool on, params string[] files)
        {
            string path = number == 0 ? Path.Combine(DataLocation.modsPath, name) : Path.Combine(Path.Combine(Folder, "Workshop"), number.ToString());
            Directory.CreateDirectory(path);
            foreach (string file in files) File.Copy(file, Path.Combine(path, Path.GetFileName(file)), true);
            PluginManager.PluginInfo p = new PluginManager.PluginInfo(path, false, number == 0 ? PublishedFileId.invalid : new PublishedFileId(number));
            _new.Add(path, p);
            if (on) _on.Add(p);
            return p;
        }

        /// <summary>The game is started and loads all mods, first the player's own and then the ones from the Workshop, as they were installed here.</summary>
        public void Start()
        {
            // The switch is in the settings before the mod is loaded, and it cannot be moved without a mod.
            foreach (PluginManager.PluginInfo p in _on) new SavedBool(p.name + p.modPath.GetHashCode() + ".enabled", PluginManager.assetStateSettingsFile, false).value = true;
            Call(Plugins, "LoadAssemblies", _new);
            Call(Plugins, "AddPlugins", _new);
            _new.Clear();
            _on.Clear();
            // The game knows its kinds of assets long before a city is opened. These have to be there before the ones that build on them. It looks
            // through all types to find those, also the ones of this test, and they need the mod.
            System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(Package.AssetType).TypeHandle);
        }

        /// <summary>The player gets a new version of a mod while the game runs.</summary>
        public PluginManager.PluginInfo Replace(PluginManager.PluginInfo p)
        {
            Call(Plugins, "LoadPluginAtPath", p.modPath, false, p.publishedFileID);
            foreach (PluginManager.PluginInfo now in Plugins.GetPluginsInfo()) if (now.modPath == p.modPath) return now;
            throw new Exception("The mod is gone.");
        }

        /// <summary>The player moves the switch of a mod in the list.</summary>
        public void Turn(PluginManager.PluginInfo p, bool on)
        {
            p.isEnabled = on;
            Frames(2);
        }

        // Assets

        /// <summary>The game has loaded a prop, a flat one with a picture.</summary>
        public PropInfo Prop(string name, float side)
        {
            PropInfo p = (PropInfo)Unity.Asleep(typeof(PropInfo));
            p.m_prefabDataLayer = p.m_effectLayer = -1;
            p.m_minScale = p.m_maxScale = 1f;
            p.m_generatedInfo = (PropInfoGen)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(PropInfoGen));
            p.m_generatedInfo.m_size = new Vector3(side, side, side);
            p.m_mesh = LittleUnity.Square(name, side);
            p.m_material = new Material(Shader.Find("Custom/Props/Prop/Default")) { name = name, mainTexture = new Texture2D(256, 256) };
            Load(name, p);
            return p;
        }

        public BuildingInfo Building(string name, float side)
        {
            BuildingInfo b = (BuildingInfo)Unity.Asleep(typeof(BuildingInfo));
            b.m_mesh = LittleUnity.Square(name, side);
            b.m_material = new Material(Shader.Find("Custom/Buildings/Building/Default")) { name = name, mainTexture = new Texture2D(256, 256) };
            Load(name, b);
            return b;
        }

        private static void Load<T>(string name, T asset) where T : PrefabInfo
        {
            asset.name = name;
            asset.m_prefabInitialized = true;
            PrefabCollection<T>.PrefabData data = new PrefabCollection<T>.PrefabData { m_name = name, m_refcount = 1, m_prefab = asset };
            FastList<PrefabCollection<T>.PrefabData> all = (FastList<PrefabCollection<T>.PrefabData>)typeof(PrefabCollection<T>).GetField("m_scenePrefabs", Any).GetValue(null);
            asset.m_prefabDataIndex = all.m_size;
            all.Add(data);
            ((FastList<PrefabCollection<T>.PrefabData>)typeof(PrefabCollection<T>).GetField("m_simulationPrefabs", Any).GetValue(null)).Add(data);
            ((Dictionary<string, PrefabCollection<T>.PrefabData>)typeof(PrefabCollection<T>).GetField("m_prefabDict", Any).GetValue(null))[name] = data;
        }

        // Cities

        /// <summary>The player opens something. The file is one from <see cref="Save"/> or <see cref="FileWith"/>.</summary>
        public void Open(byte[] file, SimulationManager.UpdateMode mode, string name)
        {
            SimulationMetaData about = new SimulationMetaData { m_updateMode = mode, m_CityName = name, m_environment = "Sunny" };
            Loading.LoadLevel((Package.Asset)null, "", "", about, false);
            _tools.m_mode = Kind(mode);
            Simulation.m_metaData = about;
            Call(Loading, "MetaDataLoaded");
            Set(Loading, "m_essentialScenesLoaded", true);
            Simulate(delegate
            {
                DataSerializer.Deserialize<SimulationManager.Data>(new MemoryStream(file), DataSerializer.Mode.File);
                Call(Simulation, "LateUpdateData", mode, 0.95f, 1f);
            });
            Loading.m_loadingComplete = true;
            Loading.m_currentlyLoading = false;
            Loading.m_LoadingWrapper.OnLevelLoaded(mode);
            Frames(3);
        }

        private static ItemClass.Availability Kind(SimulationManager.UpdateMode mode)
        {
            switch (mode)
            {
                case SimulationManager.UpdateMode.NewMap:
                case SimulationManager.UpdateMode.LoadMap: return ItemClass.Availability.MapEditor;
                case SimulationManager.UpdateMode.NewAsset:
                case SimulationManager.UpdateMode.LoadAsset: return ItemClass.Availability.AssetEditor;
                case SimulationManager.UpdateMode.NewTheme:
                case SimulationManager.UpdateMode.LoadTheme: return ItemClass.Availability.ThemeEditor;
                case SimulationManager.UpdateMode.LoadGame:
                case SimulationManager.UpdateMode.NewGameFromMap:
                case SimulationManager.UpdateMode.NewGameFromScenario: return ItemClass.Availability.Game;
                default: return ItemClass.Availability.ScenarioEditor;
            }
        }

        /// <summary>The player saves. The file is what the game writes about its simulation, and what mods store is in there.</summary>
        public byte[] Save()
        {
            MemoryStream file = new MemoryStream();
            Simulate(delegate { DataSerializer.Serialize(file, DataSerializer.Mode.File, BuildConfig.SAVE_DATA_FORMAT_VERSION, new SimulationManager.Data()); });
            Frames(2);
            return file.ToArray();
        }

        /// <summary>Back to the main menu.</summary>
        public void Menu()
        {
            Loading.UnloadLevel();
            IEnumerator rest = (IEnumerator)Call(Loading, "UnloadLevelComplete");
            while (rest.MoveNext()) { }
            Frames(3);
        }

        /// <summary>The player closes the game while a city is open.</summary>
        public void Quit()
        {
            Loading.QuitApplication();
            Frames(1);
        }

        /// <summary>A city that nobody has open, with something from mods in it.</summary>
        public byte[] FileWith(Dictionary<string, byte[]> stored) { return Aside(new Dictionary<string, byte[]>(stored), delegate { return Save(); }); }

        /// <summary>What mods have stored in a file.</summary>
        public Dictionary<string, byte[]> Stored(byte[] file)
        {
            Dictionary<string, byte[]> stored = new Dictionary<string, byte[]>();
            Aside(stored, delegate
            {
                Simulate(delegate { DataSerializer.Deserialize<SimulationManager.Data>(new MemoryStream(file), DataSerializer.Mode.File); });
                return null;
            });
            return stored;
        }

        private delegate byte[] Work();

        /// <summary>Does something with a file while no mod is listening.</summary>
        private byte[] Aside(Dictionary<string, byte[]> storage, Work work)
        {
            Dictionary<string, byte[]> was = Simulation.m_serializableDataStorage;
            SerializableDataWrapper wrapper = Simulation.m_SerializableDataWrapper;
            Simulation.m_serializableDataStorage = storage;
            Simulation.m_SerializableDataWrapper = (SerializableDataWrapper)FormatterServices.GetUninitializedObject(typeof(SerializableDataWrapper));
            Set(Simulation.m_SerializableDataWrapper, "m_SerializableDataExtensions", new List<ISerializableDataExtension>());
            if (Simulation.m_metaData == null) Simulation.m_metaData = new SimulationMetaData();
            try { return work(); }
            finally
            {
                Simulation.m_serializableDataStorage = was;
                Simulation.m_SerializableDataWrapper = wrapper;
            }
        }

        /// <summary>The windows with errors that the game would show the player.</summary>
        public int ErrorWindows { get { return Windows.Count; } }
        public void ForgetErrorWindows() { Windows.Clear(); }
        private static Queue<Exception> Windows { get { return (Queue<Exception>)typeof(UIView).GetField("sLastException", Any).GetValue(null); } }
    }
}
