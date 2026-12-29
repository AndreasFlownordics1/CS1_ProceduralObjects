using System;
using System.Collections;
using System.Collections.Generic;
using ProceduralObjects.Classes;

namespace ProceduralObjects
{
    /// <summary>
    /// The objects of the city, as a list that other mods go through. Move It asks how many there are and takes them one by one, and Find It takes
    /// all of them. Both of that brings the list up to date first. So it costs nothing when no other mod looks.
    /// </summary>
    public class ObjectList : IList
    {
        private readonly ProceduralObjectsLogic _logic;
        private List<ProceduralObject> _now = new List<ProceduralObject>();

        internal ObjectList(ProceduralObjectsLogic logic) { _logic = logic; }

        public int Count { get { return (_now = _logic.All).Count; } }
        public ProceduralObject this[int i] { get { return _now[i]; } }

        /// <summary>Takes an object out of the city.</summary>
        public bool Remove(ProceduralObject o)
        {
            _logic.Wants(o, true);
            return true;
        }

        public IEnumerator GetEnumerator() { return (_now = _logic.All).GetEnumerator(); }

        // The rest of what a list has to have

        object IList.this[int i] { get { return _now[i]; } set { throw new NotSupportedException(); } }
        bool IList.IsReadOnly { get { return true; } }
        bool IList.IsFixedSize { get { return true; } }
        bool ICollection.IsSynchronized { get { return false; } }
        object ICollection.SyncRoot { get { return this; } }
        bool IList.Contains(object o) { return _now.Contains(o as ProceduralObject); }
        int IList.IndexOf(object o) { return _now.IndexOf(o as ProceduralObject); }
        void ICollection.CopyTo(Array to, int from) { ((ICollection)_now).CopyTo(to, from); }
        void IList.Remove(object o) { Remove(o as ProceduralObject); }
        int IList.Add(object o) { throw new NotSupportedException(); }
        void IList.Insert(int at, object o) { throw new NotSupportedException(); }
        void IList.RemoveAt(int at) { throw new NotSupportedException(); }
        void IList.Clear() { throw new NotSupportedException(); }
    }

    /// <summary>The groups. Move It puts new ones in on the thread of the simulation, and reads them on the other one.</summary>
    public class GroupList
    {
        private readonly List<POGroup> _groups = new List<POGroup>();

        public int Count { get { lock (_groups) return _groups.Count; } }
        public POGroup this[int i] { get { lock (_groups) return _groups[i]; } }
        public void Add(POGroup g) { lock (_groups) _groups.Add(g); }
        public bool Remove(POGroup g) { lock (_groups) return _groups.Remove(g); }

        internal void Set(IEnumerable<POGroup> groups)
        {
            lock (_groups)
            {
                _groups.Clear();
                _groups.AddRange(groups);
            }
        }
    }
}
