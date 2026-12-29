using System;
using System.Collections.Generic;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>
    /// How some objects were at one time. Another mod that has an undo of its own keeps it, and has them put back to that later. The others in their
    /// groups are in it too, because they are changed when one of a group is deleted.
    /// </summary>
    internal sealed class Moment
    {
        private readonly CityRecord _of;
        /// <summary>The objects themselves, and how each of them was. Those that were asked for come first.</summary>
        private readonly List<StoredObject> _objects = new List<StoredObject>(), _were = new List<StoredObject>();
        private readonly int _asked;

        public Moment(CityRecord of, ICollection<StoredObject> which)
        {
            _of = of;
            Dictionary<StoredObject, bool> asked = new Dictionary<StoredObject, bool>();
            Dictionary<int, bool> groups = new Dictionary<int, bool>();
            foreach (StoredObject o in which)
            {
                Keep(o);
                asked[o] = true;
                if (o.InGroup) groups[Root(o)] = true;
            }
            _asked = _objects.Count;
            if (groups.Count > 0) foreach (StoredObject o in of.Objects) if (o.InGroup && groups.ContainsKey(Root(o)) && !asked.ContainsKey(o)) Keep(o);
        }

        private void Keep(StoredObject o)
        {
            _objects.Add(o);
            _were.Add(o.Copy());
        }

        private static int Root(StoredObject o) { return o.Group == StoredObject.Root ? o.Id : o.Group; }

        public bool IsOf(CityRecord record) { return _of == record; }

        /// <summary>Those that were asked for.</summary>
        public List<StoredObject> Objects { get { return _objects.GetRange(0, _asked); } }

        /// <summary>
        /// Puts them back to how they were. One that is gone comes again. It has its old number, unless another one has got that in the meantime, and
        /// it is in its old group when that can be put together again.
        /// </summary>
        /// <param name="mark">See <see cref="Editor.Beside(string, object, ICollection{StoredObject}, Action{StoredObject})"/>.</param>
        /// <returns>The numbers they have now, in the order they were asked for.</returns>
        public int[] Return(Editor editor, object mark)
        {
            Dictionary<StoredObject, bool> here = new Dictionary<StoredObject, bool>();
            Dictionary<int, bool> taken = new Dictionary<int, bool>();
            foreach (StoredObject o in _of.Objects) { here[o] = true; taken[o.Id] = true; }

            Dictionary<int, int> numbers = new Dictionary<int, int>();
            Dictionary<int, bool> groups = new Dictionary<int, bool>();
            int next = _of.NewId();
            int[] all = new int[_asked];
            for (int i = 0; i < _asked; i++)
            {
                StoredObject was = _were[i];
                all[i] = _objects[i].Id;
                if (!here.ContainsKey(_objects[i]))
                {
                    all[i] = was.Id;
                    // The numbers of those that still have to come are not free either.
                    if (taken.ContainsKey(all[i])) { while (taken.ContainsKey(next) || _were.Exists(delegate(StoredObject w) { return w.Id == next; })) next++; all[i] = next++; }
                    taken[all[i]] = true;
                    if (was.InGroup && !groups.ContainsKey(Root(was))) groups[Root(was)] = CanJoin(Root(was), here);
                }
                numbers[was.Id] = all[i];
            }
            for (int i = _asked; i < _objects.Count; i++) if (here.ContainsKey(_objects[i])) numbers[_were[i].Id] = _objects[i].Id;

            Dictionary<StoredObject, StoredObject> changed = new Dictionary<StoredObject, StoredObject>();
            List<StoredObject> back = new List<StoredObject>();
            for (int i = 0; i < _objects.Count; i++)
            {
                StoredObject o = _objects[i], to = _were[i].Copy();
                bool isHere = here.ContainsKey(o), joins = to.InGroup && groups.ContainsKey(Root(to)) && groups[Root(to)];
                // The others are only here because of their group.
                if (i >= _asked) { if (!isHere || !joins) continue; to = o.Copy(); to.Modules = _were[i].Modules; }
                to.Id = i < _asked ? all[i] : o.Id;
                if (joins) { to.InGroup = true; to.Group = _were[i].Group == StoredObject.Root ? StoredObject.Root : numbers[_were[i].Group]; }
                else { to.InGroup = isHere && o.InGroup; to.Group = isHere ? o.Group : 0; }
                if (to.Layer != 0 && !_of.Layers.Exists(delegate(StoredLayer l) { return l.Id == to.Layer; })) to.Layer = 0;
                if (isHere) { changed[o] = to; continue; }
                o.Take(to);
                back.Add(o);
            }
            if (changed.Count > 0) editor.Beside(Text.StepMod, mark, new List<StoredObject>(changed.Keys), delegate(StoredObject o) { o.Take(changed[o]); });
            if (back.Count > 0) editor.Beside(Text.StepMod, mark, back, true);
            return all;
        }

        /// <summary>
        /// Whether a group can be put together again. The one that led it has to be there, and one more, and nobody else may have joined what is left of it.
        /// </summary>
        private bool CanJoin(int root, Dictionary<StoredObject, bool> here)
        {
            Dictionary<StoredObject, bool> members = new Dictionary<StoredObject, bool>();
            Dictionary<int, bool> now = new Dictionary<int, bool>();
            bool led = false;
            int count = 0;
            for (int i = 0; i < _objects.Count; i++)
            {
                if (!_were[i].InGroup || Root(_were[i]) != root) continue;
                bool isHere = here.ContainsKey(_objects[i]);
                if (!isHere && i >= _asked) continue;
                members[_objects[i]] = true;
                count++;
                led |= _were[i].Group == StoredObject.Root;
                if (isHere && _objects[i].InGroup) now[Root(_objects[i])] = true;
            }
            if (!led || count < 2) return false;
            foreach (StoredObject o in _of.Objects) if (o.InGroup && now.ContainsKey(Root(o)) && !members.ContainsKey(o)) return false;
            return true;
        }
    }
}
