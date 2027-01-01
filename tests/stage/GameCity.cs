using System;
using System.Collections.Generic;
using System.Reflection;
using ColossalFramework;
using ColossalFramework.Math;
using ColossalFramework.Threading;
using UnityEngine;

namespace Bench
{
    /// <summary>
    /// Props and buildings of the game below the interface. The game's own code makes, finds and removes them. The simulation does what it was
    /// asked for once in every frame, on the thread of the test.
    /// </summary>
    public class GameCity : MonoBehaviour
    {
        private const BindingFlags Hidden = BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        public PropManager Props;
        public BuildingManager Buildings;
        public DistrictManager Districts;
        public NetManager Roads;
        public TreeManager Trees;
        /// <summary>The simulation does nothing while it is false.</summary>
        public bool Runs = true;
        /// <summary>How high the water stands, for what floats.</summary>
        public float Water;
        /// <summary>How high the ground is, for the foundations of houses. Where nobody tells, they go one meter down.</summary>
        public Func<Vector3, float> HeightOf;
        /// <summary>1 by day and 0 by night. Some lamps are only on when it is low.</summary>
        public float Daylight = 1f;
        private MaterialPropertyBlock _told;
        private GameScreen _screen;
        private readonly Queue<AsyncTaskBase> _asked = new Queue<AsyncTaskBase>();
        private readonly Dictionary<string, GameObject> _shown = new Dictionary<string, GameObject>();

        public static GameCity Under(GameScreen screen)
        {
            GameCity c = new GameObject("GameCity").AddComponent<GameCity>();
            c._screen = screen;
            GameObject shelf = screen.Shelf.gameObject;
            SimulationManager simulation = SimulationManager.instance;
            GameScreen.Set(simulation, "m_simulationActions", c._asked);
            simulation.m_randomizer = new Randomizer(7);

            PropManager p = c.Props = GameScreen.Single<PropManager>(shelf);
            p.m_props = new Array16<PropInstance>(65536u);
            p.m_updatedProps = new ulong[1024];
            p.m_propGrid = new ushort[72900];
            BuildingManager b = c.Buildings = GameScreen.Single<BuildingManager>(shelf);
            b.m_buildings = new Array16<Building>(49152u);
            b.m_updatedBuildings = new ulong[768];
            b.m_buildingGrid = new ushort[72900];
            b.m_buildingGrid2 = new ushort[2025];
            GameScreen.Set(b, "m_serviceBuildingVehicleSelectionIndices", new Dictionary<ushort, int>());
            GameScreen.Set(b, "m_colorUpdateLock", new object());
            // Number 0 means nothing.
            ushort nothing;
            p.m_props.CreateItem(out nothing);
            b.m_buildings.CreateItem(out nothing);

            DistrictManager d = c.Districts = GameScreen.Single<DistrictManager>(shelf);
            d.m_districts = new Array8<District>(128u);
            d.m_parks = new Array8<DistrictPark>(128u);
            d.m_districtGrid = new DistrictManager.Cell[262144];
            d.m_parkGrid = new DistrictManager.Cell[262144];
            InstanceManager names = GameScreen.Single<InstanceManager>(shelf);
            foreach (string field in new string[] { "m_names", "m_groups", "m_lock" })
            {
                FieldInfo f = typeof(InstanceManager).GetField(field, Hidden);
                f.SetValue(names, Activator.CreateInstance(f.FieldType));
            }
            RenderManager render = GameScreen.Single<RenderManager>(shelf);
            render.m_groups = new RenderGroup[2025];
            GameScreen.Set(render, "m_updatedGroups1", new ulong[32]);
            ushort[] indices = new ushort[119042];
            for (int i = 0; i < indices.Length; i++) indices[i] = ushort.MaxValue;
            GameScreen.Set(render, "m_indices", indices);
            GameScreen.Single<NotificationManager>(shelf);
            GameScreen.Single<CitizenManager>(shelf);
            GameScreen.Single<VehicleManager>(shelf);
            NetManager n = c.Roads = GameScreen.Single<NetManager>(shelf);
            n.m_nodes = new Array16<NetNode>(32768u);
            n.m_segments = new Array16<NetSegment>(36864u);
            n.m_lanes = new Array32<NetLane>(262144u);
            n.m_nodes.CreateItem(out nothing);
            n.m_segments.CreateItem(out nothing);
            n.m_updatedNodes = new ulong[512];
            n.m_updatedSegments = new ulong[576];
            n.m_adjustedSegments = new ulong[576];
            FastList<ushort>[] services = new FastList<ushort>[42];
            for (int i = 0; i < services.Length; i++) services[i] = new FastList<ushort>();
            GameScreen.Set(n, "m_serviceSegments", services);
            n.m_nodeGrid = new ushort[72900];
            n.m_segmentGrid = new ushort[72900];
            GameScreen.Single<ElectricityManager>(shelf);
            GameScreen.Single<ZoneManager>(shelf).m_zoneGrid = new ushort[22500];
            TreeManager trees = c.Trees = GameScreen.Single<TreeManager>(shelf);
            uint none;
            trees.m_trees = new Array32<TreeInstance>(65536u);
            trees.m_trees.CreateItem(out none);
            trees.m_updatedTrees = new ulong[1024];
            trees.m_treeGrid = new uint[291600];
            // The simulation only notes where the ground has to be made again.
            TerrainManager ground = TerrainManager.instance;
            foreach (string field in new string[] { "m_heightsModified", "m_surfaceModified", "m_zonesModified" }) GameScreen.Set(ground, field, new TerrainArea(0, 0, 1080));
            GameScreen.Set(ground, "m_modifyingLevel", 1);
            foreach (string field in new string[] { "m_tempHeights", "m_tempSurface", "m_tempZones" })
            {
                FieldInfo f = typeof(TerrainManager).GetField(field, Hidden);
                f.SetValue(ground, Array.CreateInstance(f.FieldType.GetElementType(), 300000));
            }
            return c;
        }

        /// <summary>A prop of the game, with what it needs to stand in a city.</summary>
        public PropInfo Prop(string name, Mesh mesh, Material material, bool decal, float smallest, float largest, params Color[] colors)
        {
            return Known(_screen.Prefab<PropInfo>(name, delegate(PropInfo p)
            {
                p.m_mesh = mesh;
                p.m_material = material;
                p.m_isDecal = decal;
                p.m_minScale = smallest;
                p.m_maxScale = largest;
                Color own = material.HasProperty("_Color") ? material.color : Color.white;
                p.m_useColorVariations = colors.Length > 0;
                p.m_color0 = colors.Length > 0 ? colors[0] : own;
                p.m_color1 = colors.Length > 1 ? colors[1] : p.m_color0;
                p.m_color2 = colors.Length > 2 ? colors[2] : p.m_color0;
                p.m_color3 = colors.Length > 3 ? colors[3] : p.m_color0;
                p.m_generatedInfo = ScriptableObject.CreateInstance<PropInfoGen>();
                p.m_generatedInfo.m_size = mesh.bounds.size;
                // The game goes by a word in the shader.
                string kind = material.GetTag("RenderType", false);
                p.m_requireWaterMap = kind == "Floating";
                p.m_requireHeightMap = p.m_requireWaterMap || kind == "Fence";
                if (kind == "RotatingProp")
                {
                    p.m_rollLocation = new Vector4[4];
                    p.m_rollParams = new Vector4[4];
                    for (int i = 0; i < 4; i++) { p.m_rollLocation[i] = material.GetVector("_RollLocation" + i); p.m_rollParams[i] = material.GetVector("_RollParams" + i); }
                }
                p.m_prefabDataLayer = p.m_effectLayer = -1;
            }));
        }

        /// <summary>A building of the game that does nothing but stand there.</summary>
        public BuildingInfo House(string name, Mesh mesh, Material material, int width, int length)
        {
            return Known(_screen.Prefab<BuildingInfo>(name, delegate(BuildingInfo b)
            {
                b.m_mesh = mesh;
                b.m_material = material;
                b.m_cellWidth = width;
                b.m_cellLength = length;
                b.m_size = mesh.bounds.size;
                b.m_color0 = b.m_color1 = b.m_color2 = b.m_color3 = material.HasProperty("_Color") ? material.color : Color.white;
                b.m_generatedInfo = ScriptableObject.CreateInstance<BuildingInfoGen>();
                b.m_generatedInfo.m_heights = new float[0];
                b.m_lodMeshData = new RenderGroup.MeshData(mesh);
                b.m_generatedInfo.m_size = mesh.bounds.size;
                b.m_buildingAI = b.gameObject.AddComponent<BuildingAI>();
                b.m_buildingAI.m_info = b;
                string kind = material.GetTag("BuildingType", false);
                b.m_isFloating = b.m_requireWaterMap = kind == "Floating";
                b.m_requireHeightMap = b.m_requireWaterMap || kind == "Fence";
            }));
        }

        /// <summary>A tree of the game that cannot be seen.</summary>
        public TreeInfo Tree(string name) { return Known(_screen.Prefab<TreeInfo>(name, delegate(TreeInfo t) { t.m_prefabDataLayer = -1; })); }

        /// <summary>The game's own land. It can change it, and does so at once.</summary>
        /// <param name="heights">One for every 16 m, in 1/64 m.</param>
        public static void Land(ushort[] heights)
        {
            const int patches = 9, side = 1081;
            TerrainManager ground = TerrainManager.instance;
            GameScreen.Set(ground, "m_rawHeights", heights);
            foreach (string field in new string[] { "m_rawHeights2", "m_finalHeights", "m_blockHeights2" }) GameScreen.Set(ground, field, heights.Clone());
            TerrainManager.CellBounds[][] bounds = new TerrainManager.CellBounds[5][];
            for (int i = 0, n = patches * patches; i < bounds.Length; i++, n *= 4) bounds[i] = new TerrainManager.CellBounds[n];
            GameScreen.Set(ground, "m_rawBounds", bounds);
            ground.m_patches = new TerrainPatch[patches * patches];
            for (int i = 0; i < ground.m_patches.Length; i++) ground.m_patches[i] = new TerrainPatch(i % patches, i / patches);
            ground.m_modifiedBlockMinX = new short[side];
            ground.m_modifiedBlockMaxX = new short[side];
            ground.m_TerrainWrapper = new TerrainWrapper(ground);
            ground.m_modifyingLevel = 0;
        }

        /// <summary>The city knows its assets by numbers.</summary>
        private static T Known<T>(T prefab) where T : PrefabInfo
        {
            FastList<PrefabCollection<T>.PrefabData> loaded = (FastList<PrefabCollection<T>.PrefabData>)typeof(PrefabCollection<T>).GetField("m_scenePrefabs", Hidden).GetValue(null);
            FastList<PrefabCollection<T>.PrefabData> city = (FastList<PrefabCollection<T>.PrefabData>)typeof(PrefabCollection<T>).GetField("m_simulationPrefabs", Hidden).GetValue(null);
            while (city.m_size < loaded.m_size) city.Add(loaded.m_buffer[city.m_size]);
            return prefab;
        }

        public ushort Put(PropInfo info, Vector3 at, float degrees)
        {
            ushort id;
            if (!Props.CreateProp(out id, ref SimulationManager.instance.m_randomizer, info, at, degrees * Mathf.Deg2Rad, true)) throw new Exception("There is no room for a prop.");
            return id;
        }

        public ushort Put(BuildingInfo info, Vector3 at, float degrees, ushort parent)
        {
            ushort id;
            SimulationManager s = SimulationManager.instance;
            if (!Buildings.CreateBuilding(out id, ref s.m_randomizer, info, at, degrees * Mathf.Deg2Rad, 0, s.m_currentBuildIndex++)) throw new Exception("There is no room for a building.");
            if (parent == 0) return id;
            Buildings.m_buildings.m_buffer[parent].m_subBuilding = id;
            Buildings.m_buildings.m_buffer[id].m_parentBuilding = parent;
            Buildings.m_buildings.m_buffer[id].m_flags |= Building.Flags.Untouchable;
            return id;
        }

        /// <summary>A straight bridge with a pavement of 3 m on each side, and the road 0.3 m lower.</summary>
        public ushort Bridge(Vector3 from, Vector3 to, float wide)
        {
            NetInfo info = Known(_screen.Prefab<NetInfo>("A bridge", delegate(NetInfo i)
            {
                i.m_halfWidth = wide / 2f;
                i.m_pavementWidth = 3f;
                i.m_surfaceLevel = -0.3f;
                i.m_class = ScriptableObject.CreateInstance<ItemClass>();
                i.m_class.m_service = ItemClass.Service.Road;
                i.m_class.m_layer = ItemClass.Layer.Default;
                i.m_netAI = i.gameObject.AddComponent<RoadBridgeAI>();
                i.m_netAI.m_info = i;
            }));
            Vector3 way = (to - from).normalized, middle = (from + to) / 2f;
            ushort number = (ushort)info.m_prefabDataIndex, first, last, road;
            Roads.m_nodes.CreateItem(out first);
            Roads.m_nodes.CreateItem(out last);
            Roads.m_segments.CreateItem(out road);
            Roads.m_nodes.m_buffer[first] = new NetNode { m_flags = NetNode.Flags.Created | NetNode.Flags.End, m_infoIndex = number, m_position = from, m_segment0 = road };
            Roads.m_nodes.m_buffer[last] = new NetNode { m_flags = NetNode.Flags.Created | NetNode.Flags.End, m_infoIndex = number, m_position = to, m_segment0 = road };
            Bounds all = new Bounds(middle, Vector3.zero);
            all.Encapsulate(from);
            all.Encapsulate(to);
            all.Expand(wide);
            Roads.m_segments.m_buffer[road] = new NetSegment { m_flags = NetSegment.Flags.Created, m_infoIndex = number, m_startNode = first, m_endNode = last, m_startDirection = way, m_endDirection = -way, m_middlePosition = middle, m_bounds = all };
            Roads.m_segmentGrid[(int)(middle.z / 64f + 135f) * 270 + (int)(middle.x / 64f + 135f)] = road;
            GameObject shown = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(shown.GetComponent<Collider>());
            shown.transform.position = middle - Vector3.up * 0.8f;
            shown.transform.rotation = Quaternion.LookRotation(way);
            shown.transform.localScale = new Vector3(wide, 1f, Vector3.Distance(from, to));
            return road;
        }

        public bool Has(ushort prop) { return Props.m_props != null && (Props.m_props.m_buffer[prop].m_flags & 1) != 0; }
        public bool HasHouse(ushort building) { return (Buildings.m_buildings.m_buffer[building].m_flags & Building.Flags.Created) != 0; }
        /// <summary>How many there are.</summary>
        public int PropCount { get { return (int)Props.m_props.ItemCount() - 1; } }
        public int HouseCount { get { return (int)Buildings.m_buildings.ItemCount() - 1; } }

        private void Update()
        {
            if (!Runs) return;
            while (_asked.Count > 0) _asked.Dequeue().Execute();
            Show();
        }

        /// <summary>The game draws them itself. Here each of them is an object of Unity's, when it is not too far away.</summary>
        private void Show()
        {
            Dictionary<string, bool> there = new Dictionary<string, bool>();
            for (ushort i = 65535; i > 0; i--) if (Has(i) && Vector3.Distance(Props.m_props.m_buffer[i].Position, Camera.main.transform.position) < 400f)
            {
                PropInstance p = Props.m_props.m_buffer[i];
                Randomizer r = new Randomizer(i);
                float scale = p.Info.m_minScale + r.Int32(10000u) * (p.Info.m_maxScale - p.Info.m_minScale) * 0.0001f;
                Vector3 at = p.Position;
                if (p.Info.m_requireWaterMap) at.y = Water;
                Tell(p.Info.GetColor(ref r), Glow(p.Info, i));
                Material own = Show(there, "prop " + i, p.Info.m_mesh, p.Info.m_material, at, Quaternion.AngleAxis(p.Angle * Mathf.Rad2Deg, Vector3.down), scale);
                if (p.Info.m_rollLocation == null) continue;
                own.SetVectorArray("_RollLocation", p.Info.m_rollLocation);
                own.SetVectorArray("_RollParams", p.Info.m_rollParams);
            }
            for (ushort i = 1; i < 49152; i++) if (HasHouse(i))
            {
                Building b = Buildings.m_buildings.m_buffer[i];
                Vector3 at;
                Quaternion turn;
                b.CalculateMeshPosition(out at, out turn);
                // It has its color from a picture with a place for each building. Its lights are on.
                Color color = b.Info.m_buildingAI.GetColor(i, ref Buildings.m_buildings.m_buffer[i], InfoManager.InfoMode.None, InfoManager.SubInfoMode.Default);
                Tell(color, b.Info, at, turn);
                Show(there, "building " + i, b.Info.m_mesh, b.Info.m_material, at, turn, 1f);
            }
            foreach (string gone in new List<string>(_shown.Keys)) if (!there.ContainsKey(gone)) { Destroy(_shown[gone].GetComponent<MeshRenderer>().sharedMaterial); Destroy(_shown[gone]); _shown.Remove(gone); }
        }

        /// <summary>What the game says to a shader about each single thing.</summary>
        private void Tell(Color color, float glow)
        {
            if (_told == null) _told = new MaterialPropertyBlock();
            _told.Clear();
            _told.SetColor("_Color", color);
            _told.SetVector("_ObjectIndex", new Vector4(0.5f / 512f, 0.5f / 256f, glow, 0f));
        }

        /// <summary>The place that the next buildings have on the game's map of colors. Their windows depend on it.</summary>
        public Vector4 Windows = new Vector4(0.5f / 512f, 0.5f / 256f, 1f, 0f);

        /// <summary>The same for a building, with how far down its foundation goes.</summary>
        private void Tell(Color color, BuildingInfo info, Vector3 at, Quaternion turn)
        {
            color.a = 1f;
            Tell(color, 1f);
            _told.SetVector("_ObjectIndex", Windows);
            _told.SetVector("_BuildingState", new Vector4(0f, 1000f, 0f, FootOf(info, at, turn)));
        }

        /// <summary>In meters, as Building.CalculateBuilding works it out from the lowest place of its lot.</summary>
        private float FootOf(BuildingInfo info, Vector3 at, Quaternion turn)
        {
            if (HeightOf == null) return 1f;
            float low = at.y, wide = info.m_cellWidth * 4f, far = info.m_cellLength * 4f;
            for (float x = -wide; x <= wide; x += 2f) for (float z = -far; z <= far; z += 2f) low = Mathf.Min(low, HeightOf(at + turn * new Vector3(x, 0f, z)));
            return at.y - low < 0.04f ? 0f : Mathf.Ceil(at.y - low) + 1f;
        }

        /// <summary>Something as the game would show it at a place, without being in the city.</summary>
        public GameObject Sample(PropInfo prop, BuildingInfo house, Vector3 at, Quaternion turn)
        {
            Material material = prop != null ? prop.m_material : house.m_material;
            Color color = material.HasProperty("_Color") ? material.color : Color.white;
            if (prop != null) Tell(color, 1f); else Tell(color, house, at, turn);
            GameObject o = new GameObject("Sample");
            o.AddComponent<MeshFilter>().sharedMesh = prop != null ? prop.m_mesh : house.m_mesh;
            MeshRenderer seen = o.AddComponent<MeshRenderer>();
            seen.sharedMaterial = material;
            seen.SetPropertyBlock(_told);
            o.transform.position = at;
            o.transform.rotation = turn;
            return o;
        }

        /// <summary>How much a prop shines now (PropInstance.RenderInstance). The clock stands still here.</summary>
        private float Glow(PropInfo info, ushort number)
        {
            if (info.m_illuminationOffRange.x >= 1000f && info.m_illuminationBlinkType == LightEffect.BlinkType.None) return 1f;
            float off = info.m_illuminationOffRange.x + new Randomizer((int)number).Int32(100000u) * 1E-05f * (info.m_illuminationOffRange.y - info.m_illuminationOffRange.x);
            float glow = MathUtils.SmoothStep(off + 0.01f, off - 0.01f, Daylight);
            if (info.m_illuminationBlinkType == LightEffect.BlinkType.None) return glow;
            Vector4 blink = LightEffect.GetBlinkVector(info.m_illuminationBlinkType);
            float t = off * 3.71f + SimulationManager.instance.m_simulationTimer / blink.w;
            t = (t - Mathf.Floor(t)) * blink.w;
            return glow * (1f - MathUtils.SmoothStep(blink.x, blink.y, t) * MathUtils.SmoothStep(blink.w, blink.z, t));
        }

        private Material Show(Dictionary<string, bool> there, string name, Mesh mesh, Material material, Vector3 at, Quaternion turn, float scale)
        {
            there[name] = true;
            GameObject o;
            if (!_shown.TryGetValue(name, out o))
            {
                _shown[name] = o = new GameObject(name);
                o.AddComponent<MeshFilter>().sharedMesh = mesh;
                o.AddComponent<MeshRenderer>().sharedMaterial = new Material(material);
            }
            MeshRenderer seen = o.GetComponent<MeshRenderer>();
            seen.SetPropertyBlock(_told);
            o.transform.position = at;
            o.transform.rotation = turn;
            o.transform.localScale = new Vector3(scale, scale, scale);
            return seen.sharedMaterial;
        }
    }
}
