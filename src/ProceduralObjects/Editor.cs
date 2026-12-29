using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>Something that belongs to the game, and that one of our objects can take the place of.</summary>
    public interface IOriginal
    {
        /// <summary>It can be looked at and copied, but it is not changed where it stands. That is so for a building, because people live in it.</summary>
        bool Stays { get; }
        void Leave();
        /// <summary>Puts it back where it was, as it was.</summary>
        void Return();
    }

    /// <summary>A move and a turn of something as a whole.</summary>
    public sealed class Motion
    {
        public string Name;
        public Vector3 Move, Around;
        public Quaternion Turn = Quaternion.identity;
        /// <summary>A copy was moved, and what was there before stayed.</summary>
        public bool Copied;
        /// <summary>What was moved. Only known when it is finished.</summary>
        public StoredObject[] Of;

        /// <summary>Less than this is only what is left over from rounding. Unity itself takes everything below 0.16 degrees for nothing.</summary>
        private const float Least = 2e-6f;
        /// <summary>Whether it is turned at all.</summary>
        public bool Turns { get { return Turned > Least; } }
        private float Turned { get { return Mathf.Abs(Turn.x) + Mathf.Abs(Turn.y) + Mathf.Abs(Turn.z); } }
        /// <summary>Less than a millimeter, and nobody can see that.</summary>
        public bool IsNothing { get { return Move.sqrMagnitude < 1e-6f && Turned < 1e-4f; } }

        /// <summary>Moves and turns an object like that, from where it is now.</summary>
        public void Apply(StoredObject o)
        {
            // A move alone leaves the rotation as it is, down to the last bit.
            bool turns = Turns;
            Vector3 p = turns ? Around + Turn * (Editor.At(o) - Around) + Move : Editor.At(o) + Move;
            o.Position = new float[] { p.x, p.y, p.z };
            if (!turns) return;
            Quaternion q = Turn * Editor.Facing(o);
            o.Rotation = new float[] { q.x, q.y, q.z, q.w };
        }
    }

    /// <summary>
    /// What the player has chosen in the open city, and the only place where objects are changed. Every change is a step that can be taken back,
    /// however many objects it was, and however long the player held on to a slider.
    /// </summary>
    public sealed class Editor
    {
        /// <summary>The oldest steps are forgotten when there are more steps, or more copies of objects in them.</summary>
        private const int MostSteps = 500, MostCopies = 200000, MostMarks = 10;

        /// <summary>One object before and after. It did not exist where there is nothing.</summary>
        private sealed class Change
        {
            public StoredObject Object, Before, After;
            /// <summary>Where it stood in the list of the city, when it has been taken out or put in.</summary>
            public int Place = -1;
            /// <summary>Which part of its step it belongs to, when several became one. The place was counted when the parts before it had been done.</summary>
            public int Part;
            /// <summary>It has looked different in this step, or something else has been written on it. Only while that is going on.</summary>
            public bool Remade, Written;
        }

        private sealed class Step
        {
            public string Name;
            /// <summary>What it is about. Only while it is going on.</summary>
            public ICollection<StoredObject> Of;
            /// <summary>Set by whoever has made it, or null.</summary>
            public object Mark;
            public List<Change> Changes = new List<Change>();
            public StoredObject[] ChosenBefore, ChosenAfter;
            /// <summary>What belongs to the game and is not in the city after this step.</summary>
            public List<IOriginal> Gone = new List<IOriginal>();
            /// <summary>All layers of the city before and after. Null when they are the same.</summary>
            public StoredLayer[] LayersBefore, LayersAfter;
            public int Parts = 1;
            public bool IsEmpty { get { return Changes.Count == 0 && Gone.Count == 0 && LayersBefore == null; } }
        }

        private readonly CityRecord _record;
        private Drawing _drawing;
        private readonly List<StoredObject> _chosen = new List<StoredObject>();
        private readonly Dictionary<StoredObject, StoredObject> _atFirst = new Dictionary<StoredObject, StoredObject>();
        private readonly List<Step> _done = new List<Step>(), _undone = new List<Step>();
        /// <summary>What belongs to the game and is chosen. The game shows it, and our own object takes its place with the first change.</summary>
        private readonly Dictionary<StoredObject, IOriginal> _guests = new Dictionary<StoredObject, IOriginal>();
        /// <summary>The step that is still going on, or null.</summary>
        private Step _now;
        /// <summary>How each object was before it. Only made when somebody asks.</summary>
        private Dictionary<StoredObject, StoredObject> _before;
        private bool _carried;
        /// <summary>The step that is going on is only shown.</summary>
        private bool _trying;
        /// <summary>The name of the step when a copy was made to be carried away, or null. The copy goes again when it is not moved.</summary>
        private string _lifted;
        private Motion _motion;
        /// <summary>How many steps there were when something began that is one step for the player, or -1. The second is for what others do.</summary>
        private int _together = -1, _gather = -1;

        public Editor(CityRecord record, Drawing drawing)
        {
            _record = record;
            _drawing = drawing;
        }

        /// <summary>Goes up each time something has changed, so whoever shows it knows when to look again.</summary>
        public int Version { get; private set; }
        /// <summary>Goes up each time other things are chosen.</summary>
        public int Choice { get; private set; }

        /// <summary>Everything is shown anew by another one.</summary>
        public void Use(Drawing drawing)
        {
            End();
            _drawing = drawing;
            foreach (StoredObject o in _guests.Keys) _drawing.AddGuest(o);
            _drawing.Hold(_chosen);
            Version++;
        }

        // Choosing

        /// <summary>The objects the player has chosen. The last one is the one that is shown when there is only room for one.</summary>
        public IList<StoredObject> Chosen { get { return _chosen; } }
        public StoredObject Main { get { return _chosen.Count == 0 ? null : _chosen[_chosen.Count - 1]; } }
        public bool IsChosen(StoredObject o) { return _atFirst.ContainsKey(o); }

        /// <summary>What an object stands for as long as nobody has changed it. Null when it is an object in the city.</summary>
        public IOriginal OriginalOf(StoredObject o)
        {
            IOriginal original;
            return _guests.TryGetValue(o, out original) ? original : null;
        }

        /// <summary>The chosen object that stands for something of the game, or null when that is not chosen.</summary>
        public StoredObject GuestFor(IOriginal original)
        {
            foreach (KeyValuePair<StoredObject, IOriginal> g in _guests) if (g.Value.Equals(original)) return g.Key;
            return null;
        }

        /// <summary>What is chosen can only be looked at and copied.</summary>
        public bool IsFixed
        {
            get
            {
                // This is asked in every frame, and the list of values alone would be a new object each time.
                foreach (KeyValuePair<StoredObject, IOriginal> g in _guests) if (g.Value.Stays) return true;
                return false;
            }
        }

        /// <summary>Chooses something that belongs to the game. It stays in the city as it is until something in it is changed.</summary>
        /// <param name="like">An object that looks like it. It is not in the city yet.</param>
        /// <param name="others">What else is chosen, or null.</param>
        /// <returns>False when it cannot be shown.</returns>
        public bool Invite(StoredObject like, IOriginal original, IEnumerable<StoredObject> others)
        {
            End();
            if (!_drawing.AddGuest(like)) return false;
            _guests[like] = original;
            List<StoredObject> all = others == null ? new List<StoredObject>() : new List<StoredObject>(others);
            all.Add(like);
            Choose(all);
            return true;
        }

        /// <summary>Chooses these objects and nothing else.</summary>
        public void Choose(IEnumerable<StoredObject> objects)
        {
            End();
            objects = new List<StoredObject>(objects);
            if (_guests.Count > 0)
                foreach (StoredObject o in new List<StoredObject>(_guests.Keys))
                    if (!((List<StoredObject>)objects).Contains(o)) { _guests.Remove(o); _drawing.Remove(o); }
            _chosen.Clear();
            _atFirst.Clear();
            foreach (StoredObject o in objects)
            {
                if (_atFirst.ContainsKey(o)) continue;
                _chosen.Add(o);
                _atFirst[o] = o.Copy();
            }
            _drawing.Hold(_chosen);
            Choice++;
            Version++;
        }

        public void Choose(params StoredObject[] objects) { Choose((IEnumerable<StoredObject>)objects); }

        /// <summary>How an object was when it was chosen.</summary>
        public StoredObject AtFirst(StoredObject o)
        {
            StoredObject first;
            return _atFirst.TryGetValue(o, out first) ? first : o;
        }

        // Changing

        /// <summary>
        /// Changes everything that is chosen. While the player holds a slider this is called many times with the same name. Each time every object
        /// is first put back to how it was before the step began, so nothing adds up. <see cref="End"/> finishes the step.
        /// </summary>
        public void Do(string name, Action<StoredObject> change) { Do(name, _chosen, change); }

        /// <summary>The same for other objects than those that are chosen.</summary>
        public void Do(string name, ICollection<StoredObject> which, Action<StoredObject> change)
        {
            if (!Begin(name, which)) return;
            if (_carried) Land();
            Apply(change);
            foreach (Change c in _now.Changes)
            {
                c.Remade |= !c.Object.Bears(c.Before);
                c.Written |= !ReferenceEquals(c.Object.Fields, c.Before.Fields);
                Show(c);
            }
            Version++;
        }

        /// <summary>Shows an object as it is now, in the quickest way there is.</summary>
        private void Show(Change c)
        {
            if (c.Remade) { _drawing.Change(c.Object); return; }
            if (c.Written) _drawing.Write(c.Object);
            _drawing.Move(c.Object);
        }

        /// <summary>The same for a move or a turn of everything at once, which is shown without making anything again.</summary>
        /// <param name="around">The place on the map that everything is turned around.</param>
        public void Carry(string name, Vector3 move, Quaternion turn, Vector3 around)
        {
            if (!Begin(name, _chosen)) return;
            // They are carried away from where they are built.
            if (!_carried) _drawing.BuildHand();
            _motion = new Motion { Name = name, Move = move, Turn = turn, Around = around, Copied = _lifted != null };
            Apply(_motion.Apply);
            _drawing.Carry(around + move - turn * around, turn);
            _carried = true;
            Version++;
        }

        private void Apply(Action<StoredObject> change)
        {
            lock (_record)
            {
                try
                {
                    foreach (Change c in _now.Changes)
                    {
                        c.Object.Take(c.Before);
                        change(c.Object);
                    }
                }
                catch (Exception)
                {
                    foreach (Change c in _now.Changes) c.Object.Take(c.Before);
                    throw;
                }
                _record.Touch();
            }
        }

        /// <summary>False when there is nothing to change.</summary>
        private bool Begin(string name, ICollection<StoredObject> which)
        {
            if (_now != null && (_now.Name != name || _now.Of != which)) End();
            if (_now != null) return true;
            if (which.Count == 0 || IsFixed) return false;
            Enter(which);
            _now = new Step { Name = name, Of = which, ChosenBefore = _chosen.ToArray() };
            _before = null;
            foreach (StoredObject o in which) _now.Changes.Add(new Change { Object = o, Before = o.Copy() });
            // The game can save the city while something is only shown.
            if (_trying) { ListBefore(); lock (_record) _record.Meant = _before; }
            return true;
        }

        /// <summary>What belongs to the game leaves the city, and our objects take its place. It is one step together with the change that comes now.</summary>
        private void Enter(ICollection<StoredObject> which)
        {
            List<StoredObject> guests = new List<StoredObject>();
            foreach (StoredObject o in which) if (_guests.ContainsKey(o)) guests.Add(o);
            if (guests.Count == 0) return;
            Together();
            Step step = new Step { Name = Text.StepFree, ChosenBefore = _chosen.FindAll(delegate(StoredObject o) { return !guests.Contains(o); }).ToArray(), ChosenAfter = _chosen.ToArray() };
            lock (_record)
            {
                _record.Touch();
                int id = _record.NewId();
                foreach (StoredObject o in guests)
                {
                    o.Id = id++;
                    _atFirst[o] = o.Copy();
                    step.Changes.Add(new Change { Object = o, After = o.Copy(), Place = _record.Objects.Count });
                    step.Gone.Add(_guests[o]);
                    _guests.Remove(o);
                    _record.Objects.Add(o);
                }
            }
            // The change that comes now may move them in the hand, so they have to be in it.
            foreach (StoredObject o in guests) _drawing.Reveal(o);
            _drawing.Build(float.MaxValue);
            foreach (IOriginal g in step.Gone) g.Leave();
            Remember(step);
        }

        /// <summary>All steps from now on are one for the player, until <see cref="Apart"/> or the end of the first step that changes something.</summary>
        private void Together() { if (_together < 0) _together = _done.Count; }

        /// <summary>Makes one step of all that were made together.</summary>
        private void Apart()
        {
            int from = _together;
            _together = -1;
            if (from < 0) return;
            if (_done.Count > from + 1)
            {
                Dictionary<StoredObject, Change> first = ByObject(_done[from]);
                for (int i = from + 1; i < _done.Count; i++) Merge(_done[from], first, _done[i]);
                _done.RemoveRange(from + 1, _done.Count - from - 1);
            }
            Version++;
        }

        private static Dictionary<StoredObject, Change> ByObject(Step s)
        {
            Dictionary<StoredObject, Change> all = new Dictionary<StoredObject, Change>();
            foreach (Change c in s.Changes) all[c.Object] = c;
            return all;
        }

        /// <summary>Makes a step a part of the one before it.</summary>
        /// <param name="first">The changes in the one before.</param>
        private static void Merge(Step a, Dictionary<StoredObject, Change> first, Step b)
        {
            foreach (Change c in b.Changes)
            {
                Change was;
                c.Part += a.Parts;
                if (!first.TryGetValue(c.Object, out was)) { a.Changes.Add(c); first[c.Object] = c; continue; }
                was.After = c.After;
                // Where it stood before it went, or where it came.
                if (c.After == null) { was.Place = c.Place; was.Part = c.Part; }
                if (was.Before != null || was.After != null) continue;
                a.Changes.Remove(was);
                first.Remove(c.Object);
            }
            a.Parts += b.Parts;
            a.Gone.AddRange(b.Gone);
            a.LayersBefore = a.LayersBefore ?? b.LayersBefore;
            a.LayersAfter = b.LayersAfter ?? a.LayersAfter;
            a.Name = b.Name;
            a.Mark = b.Mark;
            a.ChosenAfter = b.ChosenAfter;
        }

        /// <summary>All steps from now on are one for the player, however many there are, until <see cref="Gathered"/>.</summary>
        public void Gather()
        {
            End();
            _gather = _done.Count;
        }

        public void Gathered()
        {
            End();
            int from = _gather;
            _gather = -1;
            if (from < 0 || from >= _done.Count) return;
            _together = from;
            Apart();
            Step one = _done[from];
            // What was made has gone again.
            if (one.IsEmpty) _done.RemoveAt(from);
        }

        /// <summary>How an object was before the step that is going on, or how it is now when there is none.</summary>
        public StoredObject Before(StoredObject o)
        {
            if (_now == null) return o;
            if (_before == null) ListBefore();
            StoredObject was;
            return _before.TryGetValue(o, out was) ? was : o;
        }

        private void ListBefore()
        {
            _before = new Dictionary<StoredObject, StoredObject>();
            foreach (Change c in _now.Changes) _before[c.Object] = c.Before;
        }

        public bool IsBusy { get { return _now != null; } }
        public bool IsDoing(string name) { return _now != null && _now.Name == name; }

        /// <summary>
        /// Shows a change without making it. It is put back by <see cref="End"/>, and so by anything else that happens. Nothing is shown when
        /// something of the game is chosen, because that would have to leave the city and come back.
        /// </summary>
        /// <param name="change">Changes something, and does not end it.</param>
        public void Try(Action change)
        {
            End();
            if (_guests.Count > 0) return;
            _trying = true;
            change();
            if (_now == null) _trying = false;
        }

        /// <summary>Finishes the step that is going on. The next change is a new one.</summary>
        public void End()
        {
            // A copy that is let go where it was made would never be found again.
            if (_trying || _lifted != null && (_now == null || _carried && _motion.IsNothing)) { Cancel(); return; }
            if (_now == null) return;
            Step step = _now;
            _now = null;
            step.Of = null;
            _drawing.Finish();
            bool carried = _carried;
            if (carried) { foreach (Change c in step.Changes) _drawing.Change(c.Object); Land(); }
            step.Changes.RemoveAll(delegate(Change c) { return c.Object.Same(c.Before); });
            if (step.Changes.Count == 0) { if (_lifted != null) Cancel(); else Apart(); return; }
            if (_lifted != null) step.Name = _lifted;
            _lifted = null;
            if (carried) { Last = _motion; Last.Of = _chosen.ToArray(); }
            foreach (Change c in step.Changes) c.After = c.Object.Copy();
            step.ChosenAfter = _chosen.ToArray();
            Remember(step);
            Apart();
        }

        /// <summary>Puts everything back to how it was before the step that is going on, as if it had never begun.</summary>
        public void Cancel()
        {
            Step step = _now;
            int from = _together;
            _now = null;
            _together = -1;
            _lifted = null;
            _trying = false;
            if (step != null)
            {
                lock (_record)
                {
                    foreach (Change c in step.Changes) c.Object.Take(c.Before);
                    _record.Meant = null;
                }
                foreach (Change c in step.Changes) { c.Remade |= _carried; Show(c); }
                _drawing.Finish();
                if (_carried) Land();
            }
            // What came before it is a part of it: a copy that was made, or something of the game that has left the city.
            while (from >= 0 && _done.Count > from) Forget();
            Version++;
        }

        /// <summary>Takes the last step back, and leaves nothing to do again.</summary>
        private void Forget()
        {
            Step step = _done[_done.Count - 1];
            _done.RemoveAt(_done.Count - 1);
            Show(step, false);
            Choose(Here(step.ChosenBefore));
        }

        /// <summary>The same for whoever has made the last step and wants to make it in another way.</summary>
        public void Withdraw()
        {
            End();
            if (_done.Count > 0) Forget();
        }

        /// <summary>
        /// A sign on the latest step, or null. With it, whoever has made that step can find out later that nothing has been done since then.
        /// </summary>
        public object Mark
        {
            get { Step s = Latest; return s == null ? null : s.Mark; }
            set { Step s = Latest; if (s != null) s.Mark = value; }
        }

        private Step Latest { get { return _now ?? (_done.Count > 0 ? _done[_done.Count - 1] : null); } }

        /// <summary>The last move or turn of everything that was finished, or null.</summary>
        public Motion Last { get; private set; }

        /// <summary>What was carried is built again where it is now.</summary>
        private void Land()
        {
            _carried = false;
            _drawing.Carry(Vector3.zero, Quaternion.identity);
            _drawing.Build(float.MaxValue);
        }

        // Layers

        /// <summary>Changes the layers themselves, and objects together with them. It is one step.</summary>
        /// <param name="change">Gets the layers of the city.</param>
        /// <param name="which">The objects that are changed too. Can be empty.</param>
        public void Relayer(string name, Action<List<StoredLayer>> change, ICollection<StoredObject> which, Action<StoredObject> also)
        {
            End();
            if (which.Count > 0 && IsFixed) return;
            Step step = new Step { Name = name, ChosenBefore = _chosen.ToArray(), ChosenAfter = _chosen.ToArray(), LayersBefore = Layers() };
            lock (_record)
            {
                _record.Touch();
                change(_record.Layers);
            }
            step.LayersAfter = Layers();
            Together();
            int from = _together;
            Remember(step);
            HideLayers(step.LayersBefore);
            _together = from;
            Do(name, which, also);
            End();
            Apart();
        }

        private StoredLayer[] Layers() { return _record.Layers.ConvertAll<StoredLayer>(delegate(StoredLayer l) { return new StoredLayer { Id = l.Id, Name = l.Name, Hidden = l.Hidden }; }).ToArray(); }

        /// <summary>Puts all layers back to how they were. Whether one is hidden is not a step, so that stays as it is now.</summary>
        private void PutLayers(StoredLayer[] layers)
        {
            StoredLayer[] now = Layers();
            _record.Layers.Clear();
            foreach (StoredLayer l in layers)
            {
                StoredLayer same = Array.Find(now, delegate(StoredLayer n) { return n.Id == l.Id; });
                _record.Layers.Add(new StoredLayer { Id = l.Id, Name = l.Name, Hidden = same == null ? l.Hidden : same.Hidden });
            }
        }

        /// <summary>Shows and hides what is in the layers as they are now.</summary>
        /// <param name="before">Those there were before. One that is gone hides nothing.</param>
        private void HideLayers(StoredLayer[] before)
        {
            foreach (StoredLayer l in before) if (!_record.Layers.Exists(delegate(StoredLayer n) { return n.Id == l.Id; })) _drawing.Hide(l.Id, false);
            foreach (StoredLayer l in _record.Layers) _drawing.Hide(l.Id, l.Hidden);
        }

        // What another mod does

        /// <summary>The step that grows while another mod goes on, and what is in it.</summary>
        private Step _grows;
        private Dictionary<StoredObject, Change> _growth;

        /// <summary>Whether one of these is in the step that is going on.</summary>
        public bool IsIn(ICollection<StoredObject> which) { return _now != null && _now.Changes.Exists(delegate(Change c) { return which.Contains(c.Object); }); }

        /// <summary>
        /// Changes objects for somebody who is not the player. What the player is in the middle of goes on, unless it is about the same objects.
        /// </summary>
        /// <param name="mark">The step becomes a part of the last one when that has the same mark.</param>
        public void Beside(string name, object mark, ICollection<StoredObject> which, Action<StoredObject> change)
        {
            if (IsIn(which)) End();
            Step step = new Step { Name = name, ChosenBefore = _chosen.ToArray() };
            lock (_record)
            {
                foreach (StoredObject o in which) step.Changes.Add(new Change { Object = o, Before = o.Copy() });
                try { foreach (Change c in step.Changes) change(c.Object); }
                catch (Exception)
                {
                    foreach (Change c in step.Changes) c.Object.Take(c.Before);
                    throw;
                }
                _record.Touch();
            }
            step.Changes.RemoveAll(delegate(Change c) { return c.Object.Same(c.Before); });
            if (step.Changes.Count == 0) return;
            foreach (Change c in step.Changes)
            {
                c.After = c.Object.Copy();
                bool written = !ReferenceEquals(c.Object.Fields, c.Before.Fields);
                // What the player writes on now has a picture that can be painted again in no time. The others are not left for later.
                if (!c.Object.Bears(c.Before) || written && c.Object != _drawing.Written) { _drawing.Change(c.Object); continue; }
                if (written) _drawing.Write(c.Object);
                _drawing.Move(c.Object);
            }
            step.ChosenAfter = _chosen.ToArray();
            Remember(step);
            Grow(mark);
        }

        /// <summary>Puts new objects in the city for somebody who is not the player. They are not chosen.</summary>
        /// <param name="numbered">They have their numbers already, and nobody else has got those. Otherwise they get them here.</param>
        public void Beside(string name, object mark, IList<StoredObject> made, bool numbered)
        {
            Put(name, made, null, false, numbered);
            Grow(mark);
        }

        /// <summary>Takes objects out of the city for somebody who is not the player.</summary>
        /// <param name="before">Changes what is left before that. Can be null.</param>
        public void DeleteBeside(string name, object mark, IEnumerable<StoredObject> which, Action before)
        {
            StoredObject[] chosen = _chosen.FindAll(delegate(StoredObject o) { return !_guests.ContainsKey(o); }).ToArray();
            Choose(which);
            Delete(name, before);
            Choose(Here(chosen));
            Grow(mark);
        }

        /// <summary>Makes the latest step a part of the one before it when both have the same mark. A mod can take many small steps, and the player only wants to take one back.</summary>
        private void Grow(object mark)
        {
            Step last = _done[_done.Count - 1], before = _done.Count > 1 ? _done[_done.Count - 2] : null;
            last.Mark = mark;
            if (before == null || before.Mark != mark) return;
            if (_grows != before)
            {
                _grows = before;
                _growth = ByObject(before);
            }
            Merge(before, _growth, last);
            _done.RemoveAt(_done.Count - 1);
            if (before.IsEmpty) _done.RemoveAt(_done.Count - 1);
        }

        // Making and deleting

        /// <summary>Puts new objects in the city and chooses them. They get their numbers here.</summary>
        /// <param name="original">What belongs to the game and leaves the city for them, or null.</param>
        public void Put(string name, IList<StoredObject> objects, IOriginal original) { Put(name, objects, original, true, false); }

        /// <summary>The same, but what is chosen stays chosen.</summary>
        public void Add(string name, IList<StoredObject> objects)
        {
            End();
            Put(name, objects, null, false, false);
        }

        /// <summary>Copies were made to be dragged away, and that has not ended yet.</summary>
        public bool IsLifted { get { return _lifted != null; } }

        /// <summary>Puts copies in the city that the player drags away at once. The two are one step.</summary>
        public void Lift(string name, IList<StoredObject> copies)
        {
            End();
            Together();
            Put(name, copies, null);
            _lifted = name;
        }

        private void Put(string name, IList<StoredObject> objects, IOriginal original, bool choose, bool numbered)
        {
            if (choose) End();
            Step step = new Step { Name = name, ChosenBefore = _chosen.ToArray() };
            if (original != null) step.Gone.Add(original);
            lock (_record)
            {
                _record.Touch();
                int id = _record.NewId();
                foreach (StoredObject o in objects)
                {
                    if (!numbered) o.Id = id++;
                    step.Changes.Add(new Change { Object = o, After = o.Copy(), Place = _record.Objects.Count });
                    _record.Objects.Add(o);
                }
            }
            foreach (StoredObject o in objects) _drawing.Add(o);
            if (choose) Choose(objects);
            step.ChosenAfter = _chosen.ToArray();
            foreach (IOriginal g in step.Gone) g.Leave();
            Remember(step);
        }

        /// <summary>Takes everything that is chosen out of the city.</summary>
        /// <param name="before">Changes what is left before that, in the same step. Can be null.</param>
        public void Delete(string name, Action before)
        {
            End();
            if (_chosen.Count == 0 || IsFixed) return;
            Enter(_chosen);
            Together();
            int from = _together;
            if (before != null) { before(); End(); }
            _together = from;
            Step step = new Step { Name = name, ChosenBefore = _chosen.ToArray() };
            for (int i = 0; i < _record.Objects.Count; i++) if (IsChosen(_record.Objects[i])) step.Changes.Add(new Change { Object = _record.Objects[i], Before = _record.Objects[i].Copy(), Place = i });
            step.ChosenAfter = new StoredObject[0];
            Show(step, true);
            _together = -1;
            Choose();
            Remember(step);
            _together = from;
            Apart();
        }

        /// <summary>Puts new objects in the place of everything that is chosen, in one step.</summary>
        /// <param name="make">Called when the old ones are gone, because the new ones may get their numbers.</param>
        /// <param name="before">Changes what is left before that. Can be null.</param>
        public void Swap(string name, Func<IList<StoredObject>> make, Action before)
        {
            End();
            if (_chosen.Count == 0 || IsFixed) return;
            Together();
            int from = _together;
            Delete(name, before);
            _together = from;
            Put(name, make(), null);
            Apart();
        }

        // Undo

        public string CanUndo { get { return _now != null && !_trying ? _now.Name : _done.Count > 0 ? _done[_done.Count - 1].Name : null; } }
        public string CanRedo { get { return (_now == null || _trying) && _undone.Count > 0 ? _undone[_undone.Count - 1].Name : null; } }

        public void Undo()
        {
            End();
            _together = -1;
            if (_done.Count == 0) return;
            Step step = _done[_done.Count - 1];
            _done.RemoveAt(_done.Count - 1);
            Show(step, false);
            _undone.Add(step);
            Choose(Here(step.ChosenBefore));
        }

        public void Redo()
        {
            End();
            _together = -1;
            if (_undone.Count == 0) return;
            Step step = _undone[_undone.Count - 1];
            _undone.RemoveAt(_undone.Count - 1);
            Show(step, true);
            _done.Add(step);
            Choose(Here(step.ChosenAfter));
        }

        /// <summary>Those that are still in the city. What belonged to the game may be back in its old shape.</summary>
        private StoredObject[] Here(StoredObject[] chosen) { return Array.FindAll(chosen, delegate(StoredObject o) { return _drawing.AssetOf(o) != null; }); }

        /// <summary>Puts the city in the state before or after a step.</summary>
        private void Show(Step step, bool after)
        {
            List<Change> gone = new List<Change>(), back = new List<Change>();
            // The game can save the city at any time. Then something is rather in it twice than not at all.
            if (!after) foreach (IOriginal g in step.Gone) g.Return();
            StoredLayer[] layers = after ? step.LayersAfter : step.LayersBefore, were = layers == null ? null : Layers();
            lock (_record)
            {
                _record.Touch();
                if (layers != null) PutLayers(layers);
                foreach (Change c in step.Changes)
                {
                    StoredObject was = after ? c.Before : c.After, now = after ? c.After : c.Before;
                    if (now == null) gone.Add(c);
                    else
                    {
                        c.Object.Take(now);
                        if (was == null) back.Add(c);
                    }
                }
                if (gone.Count > 0)
                {
                    Dictionary<StoredObject, bool> which = new Dictionary<StoredObject, bool>();
                    foreach (Change c in gone) which[c.Object] = true;
                    _record.Objects.RemoveAll(which.ContainsKey);
                }
                if (back.Count > 0) Insert(back, after);
            }
            if (layers != null) HideLayers(were);
            foreach (Change c in gone) _drawing.Remove(c.Object);
            foreach (Change c in step.Changes) if ((after ? c.After : c.Before) != null) _drawing.Change(c.Object);
            if (after) foreach (IOriginal g in step.Gone) g.Leave();
        }

        /// <summary>Puts objects back where they stood in the list, so the city is stored as before.</summary>
        /// <param name="made">They are new ones that come again. Those were all put at the end.</param>
        private void Insert(List<Change> back, bool made)
        {
            // Each place counts the ones before it, so they come back from the first to the last. What went later comes back first.
            back.Sort(delegate(Change a, Change b) { return made || a.Part == b.Part ? a.Place.CompareTo(b.Place) : b.Part.CompareTo(a.Part); });
            int next = 0;
            while (next < back.Count)
            {
                int part = back[next].Part;
                List<StoredObject> all = new List<StoredObject>(_record.Objects.Count + back.Count);
                foreach (StoredObject o in _record.Objects)
                {
                    while (next < back.Count && back[next].Place <= all.Count && (made || back[next].Part == part)) all.Add(back[next++].Object);
                    all.Add(o);
                }
                while (next < back.Count && (made || back[next].Part == part)) all.Add(back[next++].Object);
                _record.Objects.Clear();
                _record.Objects.AddRange(all);
            }
        }

        private void Remember(Step step)
        {
            // The city may have been saved while the step was going on.
            lock (_record) _record.Touch();
            _undone.Clear();
            _done.Add(step);
            // Whoever has made a step can keep a lot in its mark, and will not come back to it after so many others.
            if (_done.Count > MostMarks) _done[_done.Count - 1 - MostMarks].Mark = null;
            int copies = 0;
            foreach (Step s in _done) copies += s.Changes.Count;
            while (_done.Count > 1 && (_done.Count > MostSteps || copies > MostCopies))
            {
                copies -= _done[0].Changes.Count;
                _done.RemoveAt(0);
                if (_together > 0) _together--;
                if (_gather > 0) _gather--;
            }
            Version++;
        }

        // Places

        public static Vector3 At(StoredObject o) { return new Vector3(o.Position[0], o.Position[1], o.Position[2]); }
        public static Quaternion Facing(StoredObject o) { return new Quaternion(o.Rotation[0], o.Rotation[1], o.Rotation[2], o.Rotation[3]); }
    }
}
