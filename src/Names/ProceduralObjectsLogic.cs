using System;
using System.Collections.Generic;
using ColossalFramework;
using CS1ProceduralObjects;
using ProceduralObjects.Classes;
using ProceduralObjects.SelectionMode;
using UnityEngine;

namespace ProceduralObjects
{
    /// <summary>
    /// Where other mods look for the objects of the open city. Each object has one <see cref="ProceduralObject"/> here for as long as the city is
    /// open, because Move It holds on to them and writes in them as it likes. Once a frame this looks at what has been written, and passes it on
    /// to <see cref="Outside"/>. Move It copies and deletes on the thread of the simulation, so that is put in a line until the next frame.
    /// </summary>
    public class ProceduralObjectsLogic : MonoBehaviour
    {
        // What Move It and Find It read and write

        public ObjectList proceduralObjects;
        public GroupList groups = new GroupList();
        public List<ProceduralObject> pObjSelection = new List<ProceduralObject>();
        public SelectionFilters filters = new SelectionFilters();
        /// <summary>Move It makes the list itself when there is none.</summary>
        public List<ProceduralInfo> availableProceduralInfos;
        public List<Texture2D> basicTextures = new List<Texture2D>();
        public ProceduralInfo chosenProceduralInfo;
        public ProceduralObject currentlyEditingObject;
        public Vertex[] tempVerticesBuffer;

        /// <summary>The one of the open city, or null.</summary>
        internal static ProceduralObjectsLogic Current { get; private set; }

        private Outside _outside;
        private readonly Mirrors _mirrors = new Mirrors();
        private readonly System.Threading.Thread _main = System.Threading.Thread.CurrentThread;

        /// <summary>What has been asked for on any thread. It is also the lock for the copies that are ready.</summary>
        private readonly List<Wish> _wishes = new List<Wish>();
        private readonly Dictionary<ProceduralObject, Queue<ProceduralObject>> _ready = new Dictionary<ProceduralObject, Queue<ProceduralObject>>();

        private struct Wish
        {
            public ProceduralObject Of;
            public bool Delete;
        }

        internal void Begin(Outside outside)
        {
            _outside = outside;
            proceduralObjects = new ObjectList(this);
            Current = this;
        }

        private void OnDestroy() { if (ReferenceEquals(Current, this)) Current = null; }

        private void LateUpdate()
        {
            if (_outside == null) return;
            try
            {
                if (_outside.IsInUse) Work();
                _outside.Tick();
            }
            catch (Exception e) { Fail(e); }
        }

        private void Fail(Exception e)
        {
            Outside o = _outside;
            _outside = null;
            if (o != null) o.Fail(e);
        }

        // What there is

        /// <summary>The objects as they are now. Another mod asks for them when it opens or looks for something.</summary>
        internal List<ProceduralObject> All
        {
            get
            {
                if (_outside != null && System.Threading.Thread.CurrentThread == _main)
                    try
                    {
                        // What has been written in them comes first, or it would be lost.
                        Work();
                        _mirrors.Bring(_outside, groups);
                        _outside.LetGo();
                    }
                    catch (Exception e) { Fail(e); }
                return _mirrors.All;
            }
        }

        // What Move It asks for

        /// <summary>Move It lets a prop or building of the game become an object. It gives it its place afterwards, and takes the original away itself.</summary>
        public void SpawnObject(ProceduralInfo info, Texture2D texture)
        {
            StoredObject o = _outside == null || info == null ? null : _outside.Make(info.propPrefab != null ? (PrefabInfo)info.propPrefab : info.buildingPrefab);
            currentlyEditingObject = o == null ? null : _mirrors.Add(o, _outside);
            // Move It keeps the original when it does not find this, and that is what is wanted when nothing can be made of it.
            pObjSelection = o == null ? null : new List<ProceduralObject>();
        }

        internal void Wants(ProceduralObject of, bool delete)
        {
            if (of == null) return;
            lock (_wishes) _wishes.Add(new Wish { Of = of, Delete = delete });
        }

        /// <returns>False when the copy is not ready yet.</returns>
        internal bool TakeCopy(ProceduralObject of, out ProceduralObject copy)
        {
            copy = null;
            // Without a copy, Move It writes something in the log and goes on. Otherwise it would ask for over an hour.
            if (_outside == null) return true;
            lock (_wishes)
            {
                Queue<ProceduralObject> ready;
                if (!_ready.TryGetValue(of, out ready)) return false;
                copy = ready.Dequeue();
                if (ready.Count == 0) _ready.Remove(of);
                return true;
            }
        }

        // Passing it on

        private void Work()
        {
            Wish[] wishes = null;
            lock (_wishes)
                if (_wishes.Count > 0)
                {
                    wishes = _wishes.ToArray();
                    _wishes.Clear();
                }
            // What was written before that belongs to the objects as they were.
            _mirrors.Pass(_outside);
            if (wishes == null) return;
            // Each run of the same kind is done at once.
            for (int from = 0, to; from < wishes.Length; from = to)
            {
                List<ProceduralObject> which = new List<ProceduralObject>();
                for (to = from; to < wishes.Length && wishes[to].Delete == wishes[from].Delete; to++) if (_mirrors.Has(wishes[to].Of)) which.Add(wishes[to].Of);
                if (wishes[from].Delete) Delete(which); else Copy(which);
            }
        }

        private void Delete(List<ProceduralObject> which)
        {
            if (which.Count == 0) return;
            _outside.Delete(which.ConvertAll<StoredObject>(delegate(ProceduralObject p) { return p.Of; }));
            // The groups of others may be different now.
            _mirrors.Bring(_outside, groups);
        }

        private void Copy(List<ProceduralObject> which)
        {
            if (which.Count == 0) return;
            List<StoredObject> copies = _outside.Copy(which.ConvertAll<StoredObject>(delegate(ProceduralObject p) { return p.Of; }));
            List<ProceduralObject> made = copies.ConvertAll<ProceduralObject>(delegate(StoredObject o) { return _mirrors.Add(o, _outside); });
            // Move It asks for them while its own step on the thread of the simulation is still going on, and only has a list to put them in when
            // that is over. A copy it gets before is missing there. The simulation does this after that step.
            Singleton<SimulationManager>.instance.AddAction(delegate { Give(which, made); });
        }

        private void Give(List<ProceduralObject> of, List<ProceduralObject> copies)
        {
            lock (_wishes)
                for (int i = 0; i < copies.Count; i++)
                {
                    Queue<ProceduralObject> ready;
                    if (!_ready.TryGetValue(of[i], out ready)) _ready[of[i]] = ready = new Queue<ProceduralObject>();
                    ready.Enqueue(copies[i]);
                }
        }
    }
}
