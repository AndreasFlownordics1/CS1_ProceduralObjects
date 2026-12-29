using System.Collections.Generic;
using CS1ProceduralObjects;
using ProceduralObjects.Classes;
using UnityEngine;

namespace ProceduralObjects
{
    /// <summary>What other mods see of our objects, one for each, and how the two are kept the same.</summary>
    internal sealed class Mirrors
    {
        private readonly Dictionary<StoredObject, ProceduralObject> _of = new Dictionary<StoredObject, ProceduralObject>();
        /// <summary>The groups by the number of the object that leads them.</summary>
        private readonly Dictionary<int, POGroup> _groups = new Dictionary<int, POGroup>();
        private readonly Dictionary<uint, Layer> _layers = new Dictionary<uint, Layer>();
        /// <summary>Move It asks a mesh how large the circle around an object has to be. These have nothing in them but that.</summary>
        private readonly Dictionary<int, Mesh> _sizes = new Dictionary<int, Mesh>();

        /// <summary>Those that are in the city, in its order.</summary>
        public List<ProceduralObject> All { get; private set; }

        public Mirrors() { All = new List<ProceduralObject>(); }

        public bool Has(ProceduralObject p)
        {
            ProceduralObject known;
            return _of.TryGetValue(p.Of, out known) && known == p && p.IsHere;
        }

        /// <summary>One for an object that has just come to the city.</summary>
        public ProceduralObject Add(StoredObject o, Outside outside)
        {
            ProceduralObject p = Of(o);
            Take(p, outside);
            p.group = null;
            p.isRootOfGroup = false;
            p.Begin();
            p.IsHere = true;
            All.Add(p);
            return p;
        }

        private ProceduralObject Of(StoredObject o)
        {
            ProceduralObject p;
            if (!_of.TryGetValue(o, out p)) _of[o] = p = new ProceduralObject(o);
            return p;
        }

        // From the city to the others

        /// <summary>Gives all of them what the city has now.</summary>
        public void Bring(Outside outside, GroupList groups)
        {
            foreach (ProceduralObject p in All) p.IsHere = false;
            // Another mod may still be going through the old list.
            List<ProceduralObject> all = new List<ProceduralObject>();
            Dictionary<int, POGroup> led = new Dictionary<int, POGroup>();
            foreach (StoredObject o in outside.Objects)
            {
                ProceduralObject p = Of(o);
                Take(p, outside);
                p.IsHere = true;
                all.Add(p);
                p.group = null;
                p.isRootOfGroup = false;
                if (o.InGroup)
                {
                    int leader = o.Group == StoredObject.Root ? o.Id : o.Group;
                    POGroup g;
                    if (!led.TryGetValue(leader, out g))
                    {
                        // Move It may know the group already.
                        if (!_groups.TryGetValue(leader, out g)) g = new POGroup();
                        g.objects = new List<ProceduralObject>();
                        g.root = null;
                        led[leader] = g;
                    }
                    g.objects.Add(p);
                    p.group = g;
                    if (o.Id == leader) Lead(g, p);
                }
            }
            _groups.Clear();
            foreach (KeyValuePair<int, POGroup> g in led)
            {
                // The leader can be one that is not shown. Move It needs one that is.
                if (g.Value.root == null) Lead(g.Value, g.Value.objects[0]);
                _groups[g.Key] = g.Value;
            }
            foreach (ProceduralObject p in all) p.Begin();
            groups.Set(led.Values);
            All = all;
        }

        private static void Lead(POGroup g, ProceduralObject p)
        {
            g.root = p;
            p.isRootOfGroup = true;
        }

        private void Take(ProceduralObject p, Outside outside)
        {
            StoredObject o = p.Of;
            p.id = o.Id;
            p.m_position = new Vector3(o.Position[0], o.Position[1], o.Position[2]);
            p.m_rotation = new Quaternion(o.Rotation[0], o.Rotation[1], o.Rotation[2], o.Rotation[3]);
            p.m_color = o.Color == null ? Color.white : new Color(o.Color[0], o.Color[1], o.Color[2], o.Color[3]);
            p.m_mesh = Size(outside.SizeOf(o));
            p.layer = LayerOf(o.Layer, outside);
            if (p.basePrefabName == o.Asset) return;
            p.basePrefabName = o.Asset;
            bool building = o.Kind == StoredObject.Building;
            p.baseInfoType = building ? "BUILDING" : "PROP";
            PrefabInfo info = outside.InfoOf(o);
            p._baseBuilding = info as BuildingInfo;
            p._baseProp = info as PropInfo;
        }

        private Mesh Size(float size)
        {
            // Move It does not draw smaller or larger circles than this.
            int meters = Mathf.Clamp(Mathf.CeilToInt(size), 2, 256);
            Mesh m;
            if (!_sizes.TryGetValue(meters, out m) || m == null) _sizes[meters] = m = new Mesh { bounds = new Bounds(Vector3.zero, new Vector3(meters * 2f, meters * 2f, meters * 2f)) };
            return m;
        }

        private Layer LayerOf(uint id, Outside outside)
        {
            if (id == 0) return null;
            Layer l;
            if (!_layers.TryGetValue(id, out l)) _layers[id] = l = new Layer();
            l.m_isHidden = outside.IsHidden(id);
            return l;
        }

        // From the others to the city

        private readonly List<ProceduralObject> _changed = new List<ProceduralObject>();
        private readonly List<POGroup> _regrouped = new List<POGroup>();

        /// <summary>Passes on what another mod has written since the last time.</summary>
        public void Pass(Outside outside)
        {
            _changed.Clear();
            _regrouped.Clear();
            List<ProceduralObject> all = All;
            for (int i = 0; i < all.Count; i++)
            {
                ProceduralObject p = all[i];
                if (p.IsAsBefore) continue;
                p.m_position = outside.Land(p.Of, p.m_position);
                Note(p);
                if (p.HasSameGroup) continue;
                // The group it was in goes on without it, and the one it is in now has one more.
                if (p.GroupBefore != null && !_regrouped.Contains(p.GroupBefore)) _regrouped.Add(p.GroupBefore);
                if (p.group != null && !_regrouped.Contains(p.group)) _regrouped.Add(p.group);
                p.Follow(null);
            }
            if (_changed.Count == 0) return;
            foreach (POGroup g in _regrouped) Regroup(g);
            foreach (ProceduralObject p in _changed) { p.Remember(); p.IsNoted = false; }
            outside.Change(_changed.ConvertAll<StoredObject>(delegate(ProceduralObject p) { return p.Of; }), Write);
        }

        private void Note(ProceduralObject p)
        {
            if (p.IsNoted) return;
            p.IsNoted = true;
            _changed.Add(p);
        }

        private void Regroup(POGroup g)
        {
            List<ProceduralObject> members = g.objects.FindAll(delegate(ProceduralObject p) { return p.group == g && p.IsHere; });
            if (members.Count == 0) return;
            // Copies come one after another, so the one that is to lead them may not be there yet.
            ProceduralObject leader = members.Find(delegate(ProceduralObject p) { return p.isRootOfGroup; }) ?? members[0];
            foreach (ProceduralObject p in members)
            {
                p.Follow(leader);
                Note(p);
            }
            _groups[leader.id] = g;
        }

        private void Write(StoredObject o)
        {
            ProceduralObject p;
            if (_of.TryGetValue(o, out p)) p.Write();
        }
    }
}
