using System;
using System.Collections.Generic;
using ColossalFramework;
using ColossalFramework.Math;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>
    /// A prop or a building of the game that stands in the city. One of our objects can take its place, and it can come back afterwards. The game
    /// changes its city on a thread of its own, so that happens there, a moment after it was asked for and in the same order.
    /// </summary>
    public sealed class Standing : IOriginal
    {
        private const ushort Created = (ushort)PropInstance.Flags.Created, Deleted = (ushort)PropInstance.Flags.Deleted;
        /// <summary>What a prop is given again after it has been made anew. The rest the game works out itself.</summary>
        private const ushort KeptByProp = (ushort)(PropInstance.Flags.FixedHeight | PropInstance.Flags.LogoMask);
        private const Building.Flags KeptByBuilding = Building.Flags.FixedHeight | Building.Flags.HighDensity | Building.Flags.CustomName | Building.Flags.Untouchable;

        /// <summary>Something could not come back, because the game had no room for more. Whoever tells the player sets it back.</summary>
        public static volatile bool Full;

        public readonly bool IsBuilding;
        public readonly Vector3 At;
        public readonly Quaternion Turn;
        public readonly float Scale = 1f;
        private readonly PrefabInfo _info;
        /// <summary>The number the game has given it.</summary>
        private readonly ushort _number;
        /// <summary>A building and everything that belongs to it. The building itself is the first.</summary>
        private readonly List<Standing> _parts = new List<Standing>();

        /// <summary>Another mod takes it away at this moment, or has done so before.</summary>
        private bool _goes, _byOthers;

        // What is needed to put it back. From when it has been asked to leave, only the thread of the simulation touches this.
        private ushort _id;
        private bool _gone;
        private PropInstance _prop;
        private Building _building;
        private string _name;
        private int _paint = Shade.None;

        private Standing(ushort number, PropInstance prop)
        {
            PropInfo info = prop.Info;
            _info = info;
            AssetName = info.name;
            _number = _id = number;
            _prop = prop;
            At = Seen(prop.Position, info.m_requireWaterMap, info.m_requireHeightMap);
            Turn = Quaternion.AngleAxis(prop.Angle * Mathf.Rad2Deg, Vector3.down);
            Scale = ScaleOf(number, info);
        }

        private Standing(ushort number, Building building)
        {
            IsBuilding = true;
            _info = building.Info;
            AssetName = _info.name;
            _number = _id = number;
            _building = building;
            PlaceOf((BuildingInfo)_info, ref building, out At, out Turn);
        }

        /// <summary>Where the city has stored it.</summary>
        internal Vector3 Stored { get { return IsBuilding ? _building.m_position : _prop.Position; } }

        /// <summary>
        /// Where something of the game is seen. The city stores a boat at the bottom of the sea, but the game shows it on the water. A fence and a
        /// cliff are shown on the ground, also when they are stored over or below it.
        /// </summary>
        /// <param name="floats">What the game calls it when it needs the height of the water.</param>
        /// <param name="follows">The same for the height of the ground.</param>
        internal static Vector3 Seen(Vector3 at, bool floats, bool follows)
        {
            if (floats) at.y = Ground.Water(at);
            else if (follows) at.y = Ground.Height(at);
            return at;
        }

        /// <summary>Where a building is seen, and how it is turned.</summary>
        internal static void PlaceOf(BuildingInfo info, ref Building b, out Vector3 at, out Quaternion turn)
        {
            b.CalculateMeshPosition(out at, out turn);
            at = Seen(at, info.m_requireWaterMap, info.m_requireHeightMap);
        }

        /// <summary>The size of a prop follows from its number.</summary>
        public static float ScaleOf(ushort number, PropInfo info)
        {
            Randomizer dice = new Randomizer(number);
            return ScaleBy(ref dice, info);
        }

        private static float ScaleBy(ref Randomizer dice, PropInfo info) { return info.m_minScale + dice.Int32(10000u) * (info.m_maxScale - info.m_minScale) * 0.0001f; }

        /// <summary>
        /// Whether the game keeps the props of this city itself. Extended Managers Library, which Prop Anarchy needs, takes the game's list away
        /// before a city opens and has one of its own. We leave props alone then.
        /// </summary>
        internal static bool HasProps { get { return Singleton<PropManager>.exists && Singleton<PropManager>.instance.m_props != null; } }

        /// <summary>The prop with this number, or null when there is none.</summary>
        public static Standing Prop(ushort number)
        {
            if (!HasProps) return null;
            PropInstance p = Singleton<PropManager>.instance.m_props.m_buffer[number];
            return (p.m_flags & (Created | Deleted)) == Created ? new Standing(number, p) : null;
        }

        /// <summary>A prop or building that another mod is about to take away, or null when it is something else that has this number.</summary>
        public static Standing Going(InstanceID number, PrefabInfo info)
        {
            Standing s = number.Prop == 0 ? null : Prop(number.Prop);
            if (number.Building != 0 && (Singleton<BuildingManager>.instance.m_buildings.m_buffer[number.Building].m_flags & (Building.Flags.Created | Building.Flags.Deleted)) == Building.Flags.Created) s = Whole(number.Building);
            if (s == null || s._number != number.Prop + number.Building || s._info != info) return null;
            s._goes = s._byOthers = true;
            return s;
        }

        /// <summary>A building with everything that belongs to it, whichever part of it was found.</summary>
        public static Standing Whole(ushort building)
        {
            Building[] all = Singleton<BuildingManager>.instance.m_buildings.m_buffer;
            ushort first = Building.FindParentBuilding(building);
            // Pillars and the like belong to a road, and not to the player.
            if (first == 0) { if ((all[building].m_flags & Building.Flags.Untouchable) != 0) return null; first = building; }
            Standing whole = null;
            int count = 0;
            for (ushort part = first; part != 0 && ++count < 1000; part = all[part].m_subBuilding)
            {
                if (all[part].Info == null) continue;
                Standing s = new Standing(part, all[part]);
                if (whole == null) whole = s;
                whole._parts.Add(s);
            }
            return whole;
        }

        /// <summary>Whether it is the prop with this number, or a building that this one is a part of.</summary>
        public bool Is(ushort number, bool building)
        {
            if (IsBuilding != building) return false;
            if (_number == number) return true;
            for (int i = 0; i < _parts.Count; i++) if (_parts[i]._number == number) return true;
            return false;
        }

        public override bool Equals(object other)
        {
            Standing s = other as Standing;
            return s != null && s.IsBuilding == IsBuilding && s._number == _number;
        }
        public override int GetHashCode() { return IsBuilding ? -_number : _number; }

        // What it looks like

        /// <summary>Unity only wants to be asked for a name on the main thread.</summary>
        public readonly string AssetName;
        /// <summary>It shines or smokes, and an object made from it does not.</summary>
        public bool Shines { get { PropInfo p = _info as PropInfo; return p != null && p.m_hasEffects; } }

        /// <summary>The color it has now, also when our own mod Select has painted it.</summary>
        private Color ColorNow
        {
            get
            {
                if (IsBuilding)
                {
                    Building b = _building;
                    return ((BuildingInfo)_info).m_buildingAI.GetColor(_number, ref b, InfoManager.InfoMode.None, InfoManager.SubInfoMode.Default);
                }
                Randomizer dice = new Randomizer(_number);
                ScaleBy(ref dice, (PropInfo)_info);
                Color c = ((PropInfo)_info).GetColor(ref dice);
                int paint = Mods.PaintOf(_number);
                return paint < 0 ? c : new Color(Shade.Red(paint) / 255f, Shade.Green(paint) / 255f, Shade.Blue(paint) / 255f, c.a);
            }
        }

        /// <summary>An object that looks the same and stands in the same place.</summary>
        public StoredObject Like(Asset asset, Settings s) { return Make(s, asset, At, Turn, Scale, ColorNow); }

        /// <summary>Whether it is a building that smaller ones belong to.</summary>
        public bool HasParts { get { return _parts.Count > 1; } }

        /// <summary>One object for the building, and one for each of its parts that can be shown.</summary>
        /// <param name="parts">False for the building alone.</param>
        public List<StoredObject> All(ICatalog catalog, Settings s, bool parts)
        {
            List<StoredObject> all = new List<StoredObject>();
            foreach (Standing part in _parts)
            {
                if (!parts && part != this) continue;
                Asset asset = catalog.Find(part.AssetName, true);
                if (asset != null && asset.Form != null) all.Add(part.Like(asset, s));
            }
            return all;
        }

        /// <summary>The color that is seen when an object has none of its own.</summary>
        public static Color ColorOf(Asset asset)
        {
            Color c = asset.Bent ? Color.gray : asset.Material.HasProperty("_Color") ? asset.Material.color : Color.white;
            if (asset.Building) c.a = 1f;
            return c;
        }

        /// <summary>A new object, with what the player has chosen for those in the settings.</summary>
        public static StoredObject Make(Settings s, Asset asset, Vector3 at, Quaternion turn, float scale, Color color)
        {
            StoredObject o = Make(asset, at, turn, scale, color);
            if (!s.KeepColor) o.Color = null;
            if (asset.Decal && s.FlatDecals && Sizing.Can(o, asset) && IsEven(o, asset)) Sizing.Flatten(o, asset);
            Sizing.Begin(o, s);
            return o;
        }

        /// <summary>Whether the ground under a decal is nowhere higher than a flat one would be. There it could not be seen.</summary>
        private static bool IsEven(StoredObject o, Asset asset)
        {
            const int steps = 4;
            Bounds b = Sizing.Box(o, asset);
            for (int i = 0; i <= steps; i++)
                for (int k = 0; k <= steps; k++)
                {
                    Vector3 p = Editor.At(o) + Editor.Facing(o) * new Vector3(Mathf.Lerp(b.min.x, b.max.x, i / (float)steps), Sizing.FlatTop, Mathf.Lerp(b.min.z, b.max.z, k / (float)steps));
                    if (Finder.GroundAt(p) > p.y) return false;
                }
            return true;
        }

        /// <summary>A new object that looks as its asset does in the game.</summary>
        public static StoredObject Make(Asset asset, Vector3 at, Quaternion turn, float scale, Color color)
        {
            StoredObject o = new StoredObject
            {
                Asset = asset.Name, Kind = asset.Building ? StoredObject.Building : StoredObject.Prop, Picture = "", Scale = 1f, Tiling = Shapes.Usual,
                Position = new float[] { at.x, at.y, at.z }, Rotation = new float[] { turn.x, turn.y, turn.z, turn.w }, Modules = new List<StoredModule>()
            };
            // For a building the last part of it says whether there is power for its lights. Without that the shader does not even look at the color.
            if (asset.Building) color.a = 1f;
            // Without a color of its own it has that of its asset.
            Color own = ColorOf(asset);
            if (Mathf.Abs(own.r - color.r) + Mathf.Abs(own.g - color.g) + Mathf.Abs(own.b - color.b) + Mathf.Abs(own.a - color.a) > 0.004f) o.Color = new float[] { color.r, color.g, color.b, color.a };
            // Those from the old mod do not shine, and stay as the player knows them.
            o.Glow = asset.Glows;
            Sizing.Reset(o, asset);
            if (scale != 1f && Sizing.Can(o, asset)) Sizing.Stretch(o, asset, SizeOf(asset, scale), Vector3.zero);
            return o;
        }

        /// <summary>How large the game shows something in each direction. The shader of a fence makes a small one nearly as high as a large one.</summary>
        internal static Vector3 SizeOf(Asset asset, float scale) { return new Vector3(scale, asset.Follows ? scale * (2f - scale) : scale, scale); }

        // Leaving and coming back

        /// <summary>People live in a building, so it is only taken out when the player has asked for that.</summary>
        public bool Stays { get { return IsBuilding; } }

        /// <summary>Whether nothing but the building itself would go with it. Its roads, pipes and events cannot be put back.</summary>
        public bool CanLeave
        {
            get
            {
                Building[] all = Singleton<BuildingManager>.instance.m_buildings.m_buffer;
                DistrictPark[] areas = Singleton<DistrictManager>.instance.m_parks.m_buffer;
                foreach (Standing part in _parts)
                {
                    Building b = all[part._number];
                    if (!part.IsThere(b)) return false;
                    if (b.m_netNode != 0 || b.m_waterSource != 0 || b.m_eventIndex != 0 || b.Info.m_buildingAI.WorksAsNet()) return false;
                    // A park or an industry is closed when it loses its gate.
                    for (int i = 0; i < areas.Length; i++) if (areas[i].m_mainGate == part._number || areas[i].m_randomGate == part._number) return false;
                }
                return true;
            }
        }

        /// <summary>Whether the same thing still stands there. It can be gone since it was chosen, and something else can have got its number.</summary>
        private bool IsThere(Building b) { return (b.m_flags & (Building.Flags.Created | Building.Flags.Deleted)) == Building.Flags.Created && b.m_infoIndex == _building.m_infoIndex && b.m_position == _building.m_position; }
        private bool IsThere(PropInstance p) { return (p.m_flags & (Created | Deleted)) == Created && p.m_infoIndex == _prop.m_infoIndex && p.m_posX == _prop.m_posX && p.m_posZ == _prop.m_posZ; }

        public void Leave()
        {
            // Then there is only time to note down how it is.
            if (_goes) Note();
            bool taken = _goes;
            _goes = false;
            Later(delegate { if (taken) _gone = true; else if (!IsThereAgain) return; else if (IsBuilding) TakeBuilding(); else TakeProp(); });
        }

        public void Return()
        {
            Later(delegate
            {
                if (!_gone) return;
                // Whoever has taken it can have put it back too, or not have taken it after all.
                if (_byOthers && IsThereAgain) _gone = false;
                else if (IsBuilding) PutBuilding();
                else PutProp();
            });
        }

        /// <summary>Whether it stands in its place. Another mod can have put it back under another number, and then it is known by that from now on.</summary>
        private bool IsThereAgain
        {
            get
            {
                if (!IsBuilding)
                {
                    PropInstance[] props = Singleton<PropManager>.instance.m_props.m_buffer;
                    int n = IsThere(props[_id]) ? _id : Array.FindIndex(props, delegate(PropInstance p) { return IsThere(p); });
                    if (n > 0) _id = (ushort)n;
                    return n > 0;
                }
                Building[] buildings = Singleton<BuildingManager>.instance.m_buildings.m_buffer;
                foreach (Standing part in _parts)
                {
                    Standing one = part;
                    int n = one.IsThere(buildings[one._id]) ? one._id : Array.FindIndex(buildings, delegate(Building b) { return one.IsThere(b); });
                    if (n > 0) one._id = (ushort)n;
                    else if (one == this) return false;
                }
                return true;
            }
        }

        /// <summary>Everything that the number of a thing decides, or is stored under it.</summary>
        private void Note()
        {
            if (!IsBuilding)
            {
                _prop = Singleton<PropManager>.instance.m_props.m_buffer[_id];
                _paint = Mods.PaintOf(_id);
                return;
            }
            foreach (Standing part in _parts)
            {
                part._building = Singleton<BuildingManager>.instance.m_buildings.m_buffer[part._id];
                part._name = (part._building.m_flags & Building.Flags.CustomName) == 0 ? null : Singleton<InstanceManager>.instance.GetName(new InstanceID { Building = part._id });
            }
        }

        private void Later(Action what)
        {
            Singleton<SimulationManager>.instance.AddAction(delegate
            {
                try { what(); }
                catch (Exception e) { Log.Write("Something of the game could not leave the city or come back. " + AssetName + " " + e); }
            });
        }

        private void TakeProp()
        {
            Note();
            Singleton<PropManager>.instance.ReleaseProp(_id);
            _gone = true;
        }

        private void PutProp()
        {
            PropManager all = Singleton<PropManager>.instance;
            PropInfo info = (PropInfo)_info;
            Randomizer own = new Randomizer(_id);
            float scale = ScaleBy(ref own, info);
            Color color = info.GetColor(ref own);
            Randomizer dice = Dice(all.m_props, _id, delegate(ushort n)
            {
                Randomizer r = new Randomizer(n);
                float s = ScaleBy(ref r, info);
                Color c = info.GetColor(ref r);
                return Mathf.Abs(s - scale) + Mathf.Abs(c.r - color.r) + Mathf.Abs(c.g - color.g) + Mathf.Abs(c.b - color.b);
            });
            ushort id;
            if (!all.CreateProp(out id, ref dice, info, _prop.Position, _prop.Angle, _prop.Single)) { NoRoom(); return; }
            // It has to stand as before when the simulation takes its next step.
            PropInstance[] props = all.m_props.m_buffer;
            props[id].m_flags |= (ushort)(_prop.m_flags & KeptByProp);
            props[id].m_logoIndex = _prop.m_logoIndex;
            props[id].m_posY = _prop.m_posY;
            props[id].m_angle = _prop.m_angle;
            _id = id;
            _gone = false;
            if (_paint >= 0) Mods.Paint(id, _paint);
        }

        private void TakeBuilding()
        {
            // Everything is noted down before any of it goes.
            Note();
            Singleton<BuildingManager>.instance.ReleaseBuilding(_id);
            _gone = true;
        }

        /// <summary>A new building where the old one was. The game builds it up and lets people move in as usual.</summary>
        private void PutBuilding()
        {
            BuildingManager all = Singleton<BuildingManager>.instance;
            SimulationManager simulation = Singleton<SimulationManager>.instance;
            ushort last = 0;
            foreach (Standing part in _parts)
            {
                Building was = part._building;
                Randomizer dice = Dice(all.m_buildings, part._id, null);
                ushort id;
                if (!all.CreateBuilding(out id, ref dice, (BuildingInfo)part._info, was.m_position, was.m_angle, was.Length, simulation.m_currentBuildIndex)) { NoRoom(); return; }
                simulation.m_currentBuildIndex++;
                Building[] buildings = all.m_buildings.m_buffer;
                buildings[id].m_flags |= was.m_flags & KeptByBuilding;
                if (part._name != null) Singleton<InstanceManager>.instance.SetName(new InstanceID { Building = id }, part._name);
                if (last != 0)
                {
                    buildings[last].m_subBuilding = id;
                    buildings[id].m_parentBuilding = last;
                }
                part._id = last = id;
                _gone = false;
            }
        }

        private void NoRoom()
        {
            Log.Write("The game has no room for " + AssetName + ", so it could not come back.");
            Full = true;
        }

        /// <summary>
        /// The game throws dice about which number something new gets, and the number decides its size and color. These dice fall on the number it
        /// had before.
        /// </summary>
        /// <param name="different">How different another number would make it. It is asked when its own number is taken. Null when that is all the same.</param>
        public static Randomizer Dice<T>(Array16<T> all, ushort number, Func<ushort, float> different)
        {
            uint free = all.m_size - all.ItemCount();
            Randomizer best = new Randomizer(0UL);
            float least = float.MaxValue;
            // What was given back last is the last in the list.
            for (uint i = free; i-- > 0;)
            {
                Randomizer dice = new Randomizer(((((ulong)i << 32) + free - 1UL) / free) << 32), thrown = dice;
                ushort falls = all.NextFreeItem(ref thrown);
                if (falls == number) return dice;
                float off = different == null || falls == 0 ? float.MaxValue : different(falls);
                if (off < least) { least = off; best = dice; }
            }
            return best;
        }
    }
}
