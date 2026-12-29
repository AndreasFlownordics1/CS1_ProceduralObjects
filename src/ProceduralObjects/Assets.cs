using System;
using System.Collections.Generic;
using System.IO;
using ColossalFramework;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>
    /// The props and buildings the game has loaded, and our own cube and square. Some objects were made from copies that another mod had made of
    /// a prop or a vehicle. They are made from the original here, so the other mod is not needed.
    /// </summary>
    public sealed class Assets : ICatalog
    {
        /// <summary>What Non-Terrain Conforming Props and Tree and Vehicle Props have put in the names of their copies.</summary>
        private const string FlatCopy = " NTCP", VehicleCopy = " Prop";

        /// <summary>Finds the game's shaders by their names. The tests in Unity have them in a file of their own.</summary>
        public static Func<string, Shader> Shaders = Shader.Find;

        private readonly Dictionary<string, Asset> _props = new Dictionary<string, Asset>(), _buildings = new Dictionary<string, Asset>();
        private Material _concrete;

        /// <summary>
        /// Begins to look for the shapes that the game keeps to itself, in its own files. The first time that takes a moment, so it is done before
        /// anybody needs them.
        /// </summary>
        internal static void Look()
        {
            if (GameShapes.Running == null)
            {
                // On a Mac they are a little further in.
                string files = Application.dataPath, mac = Path.Combine(Path.Combine(files, "Resources"), "Data");
                GameShapes.Running = new GameShapes(Directory.Exists(mac) ? mac : files, Path.Combine(City.Folder, "Shapes of the game.bin"), Log.Write);
            }
            GameShapes.Running.Soon();
        }

        public Asset Find(string name, bool building)
        {
            if (string.IsNullOrEmpty(name)) return null;
            Dictionary<string, Asset> all = building ? _buildings : _props;
            Asset asset;
            if (!all.TryGetValue(name, out asset)) all[name] = asset = building ? Building(name) : Prop(name);
            return asset;
        }

        private Asset Building(string name)
        {
            BuildingInfo b = BuildingOf(name);
            return b == null || b.m_mesh == null || b.m_material == null ? null : new Asset(name, true, false, b.m_mesh, b.m_material, Shaders, false);
        }

        private Asset Prop(string name)
        {
            string known = Shapes.Known(name);
            if (known != null)
            {
                if (_concrete == null) _concrete = Concrete.Make(Shaders);
                return new Asset(known, _concrete);
            }
            PropInfo p = PropOf(name);
            if (p != null) return p.m_mesh == null || p.m_material == null ? null : Told(p, new Asset(name, false, p.m_isDecal, p.m_mesh, p.m_material, Shaders, false));
            VehicleInfo v = Loaded<VehicleInfo>(Without(name, VehicleCopy));
            return v == null || v.m_mesh == null || v.m_material == null ? null : new Asset(name, false, false, v.m_mesh, v.m_material, Shaders, true);
        }

        /// <summary>Adds what only the game knows about a prop.</summary>
        private static Asset Told(PropInfo p, Asset asset)
        {
            if (!asset.Decal && !asset.Bent)
                asset.Shine = new Shine((p.m_illuminationOffRange.x + p.m_illuminationOffRange.y) / 2f, p.m_illuminationBlinkType == LightEffect.BlinkType.None ? Vector4.zero : LightEffect.GetBlinkVector(p.m_illuminationBlinkType));
            if (p.m_eventBillboard) asset.Finish = Blank;
            return asset;
        }

        /// <summary>The game puts the posters of its races on some billboards. In between there is an empty one on them, and that is what an object shows.</summary>
        private static void Blank(Material m)
        {
            if (!Singleton<EventManager>.exists) return;
            EventManager races = Singleton<EventManager>.instance;
            if (races.billboardAtlas == null) return;
            m.SetTexture("_BillboardTex", races.billboardAtlas);
            m.SetVector("_BillboardRect", races.blankBillboardRect);
        }

        /// <summary>The prop of the game that an object is made from. Null when it is made from something else, or when it is not here.</summary>
        internal static PropInfo PropOf(string name)
        {
            PropInfo p = Loaded<PropInfo>(name);
            return p != null ? p : Loaded<PropInfo>(Without(name, FlatCopy));
        }

        internal static BuildingInfo BuildingOf(string name) { return Loaded<BuildingInfo>(name); }

        /// <summary>The name of what another mod has made a copy of, or null when the name is not that of a copy.</summary>
        internal static string Original(string name) { return Without(name, FlatCopy) ?? Without(name, VehicleCopy); }

        /// <summary>The name of the original, or null when the name is not that of a copy.</summary>
        private static string Without(string name, string mark)
        {
            int at = name.LastIndexOf(mark, StringComparison.Ordinal);
            return at < 0 || at + mark.Length < name.Length && name[at + mark.Length] != '_' ? null : name.Remove(at, mark.Length);
        }

        private static T Loaded<T>(string name) where T : PrefabInfo
        {
            if (string.IsNullOrEmpty(name)) return null;
            // The game writes in its log each time somebody asks for something that is not there.
            if (!PrefabCollection<T>.LoadedExists(name))
            {
                // It has given some of its own things other names over the years. What comes from a package never had another one, and looking
                // for it would go through all packages.
                if (Missing.Number(name) != 0) return null;
                name = BuildConfig.ResolveLegacyPrefab(name);
                if (string.IsNullOrEmpty(name) || !PrefabCollection<T>.LoadedExists(name)) return null;
            }
            return PrefabCollection<T>.FindLoaded(name);
        }

        /// <summary>Lets go of all that is only needed while shapes are made.</summary>
        public void Rest()
        {
            foreach (Asset a in _props.Values) if (a != null) a.Forget();
            foreach (Asset a in _buildings.Values) if (a != null) a.Forget();
        }

        public void Close()
        {
            foreach (Asset a in _props.Values) if (a != null && a.Known == null) a.Close();
            foreach (Asset a in _buildings.Values) if (a != null) a.Close();
            _props.Clear();
            _buildings.Clear();
            if (_concrete != null) Away.With(_concrete.mainTexture);
            Away.With(_concrete);
            _concrete = null;
        }
    }
}
