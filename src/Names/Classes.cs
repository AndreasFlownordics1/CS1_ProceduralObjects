using System.Collections.Generic;
using CS1ProceduralObjects;
using ProceduralObjects.Classes;
using UnityEngine;

namespace ProceduralObjects.Classes
{
    /// <summary>One of our objects as Move It and Find It see it. They read and write these fields as they like.</summary>
    public class ProceduralObject
    {
        public int id;
        /// <summary>The name of the asset it is made from.</summary>
        public string basePrefabName, baseInfoType;
        // One of these two is there.
        public BuildingInfo _baseBuilding;
        public PropInfo _baseProp;
        public Vector3 m_position;
        public Quaternion m_rotation;
        public Color m_color;
        /// <summary>Only tells how large the object is.</summary>
        public Mesh m_mesh;
        public Layer layer;
        public POGroup group;
        public bool isRootOfGroup;

        /// <summary>Move It works with rounded numbers. A turn that is smaller than this is none. Its smallest real one is six times as large. It never means to tip something over, and what stands straight up is tipped by up to the second by its rounding.</summary>
        private const float Still = 2e-5f, Level = 2.5e-3f;

        internal readonly StoredObject Of;
        /// <summary>The object is in the city.</summary>
        internal bool IsHere;
        /// <summary>It is among those that are passed on now.</summary>
        internal bool IsNoted;

        // How it was the last time somebody looked, and how it was turned the time before.
        private Vector3 _position;
        private Quaternion _rotation, _rotationBefore;
        private Color _color;
        private POGroup _group;
        private bool _leads;
        // What another mod has given it since it was read from the city.
        private bool _colored, _grouped;
        private ProceduralObject _leader;
        /// <summary>How the object was turned before the step that is going on, and how this one was then.</summary>
        private float[] _was;
        private Quaternion _wasHere;

        internal ProceduralObject(StoredObject of) { Of = of; }

        internal POGroup GroupBefore { get { return _group; } }

        /// <summary>It has just been read from the city.</summary>
        internal void Begin()
        {
            _colored = _grouped = false;
            _leader = null;
            _was = null;
            _color = m_color;
            Remember();
        }

        /// <summary>What comes after this is a change.</summary>
        internal void Remember()
        {
            // The game could not show something that stands nowhere.
            float all = m_position.x + m_position.y + m_position.z + m_rotation.x + m_rotation.y + m_rotation.z + m_rotation.w;
            if (float.IsNaN(all) || float.IsInfinity(all)) { m_position = _position; m_rotation = _rotation; }
            _position = m_position;
            _rotationBefore = _rotation;
            _rotation = m_rotation;
            _colored |= !HasSameColor;
            _color = m_color;
            _group = group;
            _leads = isRootOfGroup;
        }

        /// <summary>Whether nobody has written anything in it. Unity calls two places the same when they are only nearly so.</summary>
        internal bool IsAsBefore
        {
            get
            {
                return m_position.x == _position.x && m_position.y == _position.y && m_position.z == _position.z
                    && m_rotation.x == _rotation.x && m_rotation.y == _rotation.y && m_rotation.z == _rotation.z && m_rotation.w == _rotation.w
                    && HasSameGroup && HasSameColor;
            }
        }

        internal bool HasSameGroup { get { return ReferenceEquals(group, _group) && isRootOfGroup == _leads; } }
        private bool HasSameColor { get { return m_color.r == _color.r && m_color.g == _color.g && m_color.b == _color.b && m_color.a == _color.a; } }

        /// <param name="leader">Who leads the group it is in now, or null when it is in none.</param>
        internal void Follow(ProceduralObject leader)
        {
            _grouped = true;
            _leader = leader;
        }

        /// <summary>Gives the object itself what has been written here. What has not been changed stays as it was, down to the last bit.</summary>
        internal void Write()
        {
            StoredObject o = Of;
            if (_position.x != o.Position[0] || _position.y != o.Position[1] || _position.z != o.Position[2]) o.Position = new float[] { _position.x, _position.y, _position.z };
            Turn(o);
            if (_colored) o.Color = new float[] { _color.r, _color.g, _color.b, _color.a };
            if (!_grouped) return;
            o.InGroup = _leader != null;
            o.Group = _leader == null ? 0 : _leader == this ? StoredObject.Root : _leader.id;
        }

        /// <summary>
        /// Move It takes a turn apart into three angles and puts them together again, also when something is only moved. What leans a little comes
        /// out of that standing straight. So the object is only turned by as much as Move It has turned what it got.
        /// </summary>
        private void Turn(StoredObject o)
        {
            // Within a step the object is put back to the same numbers each time before this.
            if (!ReferenceEquals(o.Rotation, _was)) { _was = o.Rotation; _wasHere = _rotationBefore; }
            Quaternion turn = _rotation * Quaternion.Inverse(Quaternion.Euler(_wasHere.eulerAngles)), now = _rotation;
            if (Mathf.Abs(turn.x) < Level && Mathf.Abs(turn.z) < Level)
            {
                if (Mathf.Abs(turn.y) < Still) return;
                float length = Mathf.Sqrt(turn.y * turn.y + turn.w * turn.w);
                now = new Quaternion(0f, turn.y / length, 0f, turn.w / length) * new Quaternion(_was[0], _was[1], _was[2], _was[3]);
            }
            o.Rotation = new float[] { now.x, now.y, now.z, now.w };
        }
    }

    public class POGroup
    {
        public List<ProceduralObject> objects = new List<ProceduralObject>();
        public ProceduralObject root;
    }

    public class Layer
    {
        public bool m_isHidden;
    }

    /// <summary>A prop or building of the game that an object can be made from.</summary>
    public class ProceduralInfo
    {
        public PropInfo propPrefab;
        public BuildingInfo buildingPrefab;
        /// <summary>Move It does something else with the cube and the square of the old mod. Ours are not in the list.</summary>
        public bool isBasicShape;
    }

    public static class ProceduralUtils
    {
        public static List<ProceduralInfo> CreateProceduralInfosList()
        {
            return Outside.Usable.ConvertAll<ProceduralInfo>(delegate(PrefabInfo p) { return new ProceduralInfo { propPrefab = p as PropInfo, buildingPrefab = p as BuildingInfo }; });
        }
    }

    /// <summary>Move It asks for the points of an object it has made, and only puts them away.</summary>
    public class Vertex
    {
        public static Vertex[] CreateVertexList(ProceduralObject of) { return new Vertex[0]; }
    }

    /// <summary>Move It asks here for a copy, and then again and again whether it is ready.</summary>
    public static class PO_MoveIt
    {
        public static void CallPOCloning(ProceduralObject of)
        {
            ProceduralObjectsLogic logic = ProceduralObjectsLogic.Current;
            if (!ReferenceEquals(logic, null)) logic.Wants(of, false);
        }

        public static bool TryRetrieveClone(ProceduralObject of, out ProceduralObject clone, out uint cloneId)
        {
            clone = null;
            ProceduralObjectsLogic logic = ProceduralObjectsLogic.Current;
            bool ready = ReferenceEquals(logic, null) || logic.TakeCopy(of, out clone);
            cloneId = clone == null ? 0u : (uint)clone.id;
            return ready;
        }
    }
}

namespace ProceduralObjects.SelectionMode
{
    /// <summary>Which objects can be chosen in Move It. It has its own choice for all of them together, so none is left out here.</summary>
    public class SelectionFilters
    {
        public bool c_groups = true;
        public bool FiltersAllow(ProceduralObject o) { return true; }
    }
}
