using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>
    /// Lets what is chosen move by itself: back and forth as an elevator does, or around as a mill. A group moves as one, and one of the objects in
    /// it says how.
    /// </summary>
    public sealed partial class Studio
    {
        /// <summary>For something that has never moved. It goes up by its own height, but by no less and no more than this, in meters.</summary>
        private const float ShortestNew = 1f, LongestNew = 20f;
        /// <summary>In seconds: the way, the rest at each end, and a whole turn.</summary>
        private const float NewWay = 3f, NewRest = 2f, NewTurn = 10f;
        /// <summary>With more objects than this the boxes at the ends of their way are left out.</summary>
        private const int MostGhosts = 60;

        private int _driversIn = -1;
        private readonly Dictionary<StoredObject, Unit> _drivers = new Dictionary<StoredObject, Unit>();
        /// <summary>The one that says how the thing moves that was chosen last.</summary>
        private StoredObject _driver;

        /// <summary>For each thing that is chosen the object that says how it moves.</summary>
        private Dictionary<StoredObject, Unit> Drivers()
        {
            if (_driversIn == Editor.Version) return _drivers;
            _driversIn = Editor.Version;
            _drivers.Clear();
            _driver = null;
            foreach (Unit u in Apart(Editor.Chosen))
            {
                StoredObject d = DriverOf(u);
                _drivers[d] = u;
                if (u.Objects.Contains(Editor.Main)) _driver = d;
            }
            return _drivers;
        }

        private static StoredObject DriverOf(Unit u)
        {
            if (u.Objects.Count == 1) return u.First;
            StoredObject asleep = null;
            foreach (StoredObject o in u.Objects)
            {
                Movement m = Movement.Of(o);
                if (m != null && m.Group) return o;
                // One that has moved the group before goes on with it.
                if (asleep == null && (TookAlong(o, false) || TookAlong(o, true))) asleep = o;
            }
            return asleep ?? u.First;
        }

        private static bool TookAlong(StoredObject o, bool turns)
        {
            Movement m = Movement.Of(o, turns);
            return m != null && m.Group;
        }

        /// <summary>How the thing moves that was chosen last, or null when it stands still.</summary>
        public Movement MovementNow
        {
            get
            {
                Drivers();
                return _driver == null ? null : Movement.Of(_driver);
            }
        }

        /// <summary>The same in a few words.</summary>
        public string MovementWords
        {
            get
            {
                Movement m = MovementNow;
                if (m != null) return Text.Movings[m.Turns ? 2 : 1];
                foreach (StoredObject o in Editor.Chosen) if (Movement.Of(o) != null) return Text.SomeMove;
                return Drawing.Moves(Editor.Main) ? Text.MovesWithGroup : Text.Movings[0];
            }
        }

        /// <summary>Whether something that is chosen is in a group that can go along.</summary>
        public bool CanTakeGroup { get { foreach (StoredObject o in Drivers().Keys) if (o.InGroup) return true; return false; } }

        // Changing it

        /// <summary>Lets everything that is chosen stand still, go back and forth, or turn. How it moved before is remembered.</summary>
        /// <param name="kind">As in <see cref="Text.Movings"/>.</param>
        public void SetMovement(int kind)
        {
            Dictionary<StoredObject, Movement> to = new Dictionary<StoredObject, Movement>();
            if (kind > 0)
                foreach (KeyValuePair<StoredObject, Unit> d in Drivers())
                {
                    Movement was = Movement.Of(d.Key, kind == 2), m = was == null ? NewMovement(d.Key, d.Value, kind == 2) : was.Copy();
                    m.On = true;
                    if (d.Value.Objects.Count > 1) m.Group = true;
                    to[d.Key] = m;
                }
            Editor.Do(Text.StepMovement, delegate(StoredObject o)
            {
                Movement m;
                if (kind == 0) Movement.Stop(o);
                else if (to.TryGetValue(o, out m)) Movement.Put(o, m);
            });
            Editor.End();
            _stopNow = 1;
            _leaves = 0;
        }

        private Movement NewMovement(StoredObject o, Unit u, bool turns)
        {
            Quaternion back = Movement.Undo(Movement.Facing(o.Rotation));
            Movement m = new Movement { Turns = turns, There = turns ? NewTurn : NewWay, Back = turns ? NewTurn : NewWay, RestA = NewRest, RestB = NewRest };
            if (turns)
            {
                m.Around = back * (MiddleOf(u) - Editor.At(o));
                m.Axis = back * (Axes * Vector3.up);
            }
            else m.B = back * Vector3.up * Mathf.Clamp(Mathf.Round(Around(u.Objects).size.y * 10f) / 10f, ShortestNew, LongestNew);
            return m;
        }

        private Vector3 MiddleOf(Unit u)
        {
            StoredObject o = u.First;
            return u.Objects.Count > 1 ? Around(u.Objects).center : Editor.At(o) + Sizing.Pivot(o, AssetOf(o));
        }

        /// <summary>Changes how everything that is chosen moves. What stands still goes on standing still.</summary>
        /// <param name="end">The end it is shown at meanwhile, or -1 to let it move on.</param>
        /// <param name="change">Gets the object that says how, and how it moves.</param>
        public void ChangeMovement(int end, Action<StoredObject, Movement> change)
        {
            Dictionary<StoredObject, bool> which = new Dictionary<StoredObject, bool>();
            foreach (StoredObject o in Drivers().Keys) which[o] = true;
            Editor.Do(Text.StepMovement, delegate(StoredObject o)
            {
                Movement m = which.ContainsKey(o) ? Movement.Of(o) : null;
                if (m == null) return;
                m = m.Copy();
                change(o, m);
                Movement.Put(o, m);
            });
            _standsAt = end;
        }

        /// <summary>From one end of the way to the other, along the directions of the arrows, in meters.</summary>
        public Vector3 WayNow
        {
            get
            {
                Movement m = MovementNow;
                return m == null || m.Turns ? Vector3.zero : Quaternion.Inverse(Axes) * (Editor.Facing(_driver) * (m.B - m.A));
            }
        }

        /// <summary>Lets everything go so far in one of the directions of the arrows.</summary>
        public void SetWay(int axis, float far)
        {
            Quaternion axes = Axes;
            ChangeMovement(1, delegate(StoredObject o, Movement m)
            {
                if (m.Turns) return;
                Quaternion own = Movement.Undo(Movement.Facing(o.Rotation)) * axes;
                Vector3 way = Movement.Undo(own) * (m.B - m.A);
                way[axis] = far;
                m.B = m.A + own * way;
            });
        }

        /// <summary>Which of the directions of the arrows it turns around, or -1.</summary>
        public int TurnsLike
        {
            get
            {
                Movement m = MovementNow;
                if (m == null || !m.Turns) return -1;
                Vector3 line = Quaternion.Inverse(Axes) * (Editor.Facing(_driver) * m.Axis);
                for (int i = 0; i < 3; i++) if (Mathf.Abs(line[i]) > 0.9999f) return i;
                return -1;
            }
        }

        public void SetTurnsLike(int axis)
        {
            Vector3 line = Axes * Handles.Way(axis);
            ChangeMovement(-1, delegate(StoredObject o, Movement m) { if (m.Turns) m.Axis = Movement.Undo(Movement.Facing(o.Rotation)) * line; });
            Editor.End();
        }

        /// <summary>Lets all of them begin together, or each at a time of its own.</summary>
        public void KeepStep(bool together)
        {
            ChangeMovement(-1, delegate(StoredObject o, Movement m) { m.Begins = together ? 0f : (float)Math.Round(_chance.NextDouble() * m.Round, 2); });
            Editor.End();
        }

        /// <summary>What was in a group with something that moved all of it goes on, when that leaves.</summary>
        /// <param name="was">How the one was that leaves.</param>
        private static void TakeOver(StoredObject o, StoredObject was)
        {
            if (Movement.Of(o) == null) Movement.Put(o, Movement.Of(was).Given(was, o));
        }

        // In the city

        private int _stopNow = 1;
        private bool _showsWay;

        /// <summary>The end of its way that the arrows are at: 0 for the first and 1 for the second.</summary>
        public int StopNow { get { return _stopNow; } set { if (_stopNow == value) return; _stopNow = value; _seen = -1; } }

        /// <summary>From where a thing is stored to the place on its way that the arrows are at.</summary>
        public Vector3 StopFrom { get { Movement m = MovementNow; return m == null || m.Turns ? Vector3.zero : Editor.Facing(_driver) * (_handles.StopNow == 0 ? m.A : m.B); } }

        /// <summary>Moves the end of the way that the arrows are at, or the line it turns around. The other end stays.</summary>
        /// <param name="move">How far, counted from where it was when the player took hold of it.</param>
        public void Pull(Vector3 move)
        {
            int stop = _handles.StopNow;
            Dictionary<StoredObject, Unit> drivers = new Dictionary<StoredObject, Unit>(Drivers());
            // A thing that waits at its first end is moved together with that end. Otherwise it would be stored beside its way.
            Dictionary<StoredObject, bool> along = new Dictionary<StoredObject, bool>();
            if (stop == 0)
                foreach (KeyValuePair<StoredObject, Unit> d in drivers)
                {
                    Movement m = Movement.Of(Editor.Before(d.Key));
                    if (m == null || m.Turns || m.A.sqrMagnitude > 1e-6f || m.Group && WithGroups(d.Value.Objects).Count != d.Value.Objects.Count) continue;
                    foreach (StoredObject o in d.Value.Objects) along[o] = true;
                }
            Editor.Do(Text.StepMovement, delegate(StoredObject o)
            {
                Movement m = drivers.ContainsKey(o) ? Movement.Of(o) : null;
                if (m != null)
                {
                    Vector3 own = Movement.Undo(Movement.Facing(o.Rotation)) * move;
                    m = m.Copy();
                    if (m.Turns) m.Around += own; else if (stop == 1) m.B += own; else if (along.ContainsKey(o)) m.B -= own; else m.A += own;
                    Movement.Put(o, m);
                }
                if (!along.ContainsKey(o)) return;
                Vector3 p = Editor.At(o) + move;
                o.Position = new float[] { p.x, p.y, p.z };
            });
            _standsAt = stop;
        }

        /// <summary>Finds what the handles show of how something moves.</summary>
        private void MeasureWay()
        {
            Handles h = _handles;
            h.Stops = null;
            h.Ghosts[0].Clear();
            h.Ghosts[1].Clear();
            Movement now = _showsWay && h.Boxes.Count > 0 ? MovementNow : null;
            if (now == null) return;
            Vector3 middle = Editor.Chosen.Count == 1 ? h.Pivot : MiddleOf(_drivers[_driver]);
            Quaternion facing = Editor.Facing(_driver);
            if (now.Turns)
            {
                Vector3 line = facing * now.Axis, at = Editor.At(_driver) + facing * now.Around;
                h.Stops = new Vector3[] { at };
                h.Axle = line;
                h.Sweep = now.IsRound ? 360f : now.Degrees;
                h.Rim = Vector3.zero;
                h.AxleLong = 0f;
                // A circle shows how far out it reaches.
                foreach (StoredObject o in _drivers[_driver].Objects)
                {
                    if (AssetOf(o) == null) continue;
                    Handles.Box b = BoxOf(o);
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 p = b.Corner(i) - at, along = line * Vector3.Dot(p, line), beside = p - along;
                        if (beside.sqrMagnitude > h.Rim.sqrMagnitude) h.Rim = beside;
                        h.AxleLong = Mathf.Max(h.AxleLong, along.magnitude);
                    }
                }
            }
            else h.Stops = new Vector3[] { middle + facing * now.A, middle + facing * now.B };
            h.StopNow = Mathf.Min(_stopNow, h.Stops.Length - 1);
            h.Pivot = h.Stops[h.StopNow];
            if (Editor.Chosen.Count > MostGhosts) return;
            foreach (KeyValuePair<StoredObject, Unit> d in _drivers)
            {
                Movement m = Movement.Of(d.Key);
                for (int end = 0; end < 2; end++)
                    foreach (StoredObject o in d.Value.Objects)
                    {
                        // What stands still, or only turns round and round, has one place.
                        if (AssetOf(o) == null || end == 1 && (m == null || m.IsRound)) continue;
                        Handles.Box b = BoxOf(o);
                        if (m != null)
                        {
                            Quaternion turn;
                            b.Middle = m.Take(d.Key, end, b.Middle, out turn);
                            b.Turn = turn * b.Turn;
                        }
                        h.Ghosts[end].Add(b);
                    }
            }
        }

        // Showing it

        /// <summary>The end everything stands at while the step goes on that is changing it, or -1.</summary>
        private int _standsAt = -1;
        /// <summary>The end it begins from when it moves again, or -1 when it is moving already.</summary>
        private int _leaves;
        private int _shownIn = -1;
        private double _shownFrom;

        /// <summary>How what is chosen is shown now. The player sees it move while they choose how, also when the game is paused.</summary>
        /// <returns>Null when it stands where it is stored.</returns>
        public Preview? PreviewNow()
        {
            if (!IsOpen || !_panel.ShowsMovement || Editor.Main == null) return null;
            bool changing = Editor.IsDoing(Text.StepMovement);
            // It has to be where it is stored while it is dragged.
            if (Editor.IsBusy && !changing) return null;
            Movement m = MovementNow;
            if (m == null) return null;
            if (changing && _standsAt >= 0)
            {
                _leaves = _standsAt;
                return new Preview { End = _standsAt };
            }
            if (_shownIn != Editor.Choice) { _shownIn = Editor.Choice; _leaves = 0; }
            if (_leaves >= 0)
            {
                _shownFrom = Time.realtimeSinceStartup - m.Leaves(_leaves);
                _leaves = -1;
            }
            return new Preview { Time = Time.realtimeSinceStartup - _shownFrom, End = -1 };
        }

        /// <summary>Chooses all objects that move by themselves and can be seen.</summary>
        public void ChooseMoving()
        {
            List<StoredObject> all = _record.Objects.FindAll(delegate(StoredObject o) { return Movement.Of(o) != null && Drawing.AssetOf(o) != null && !IsHidden(o.Layer); });
            if (all.Count == 0) Say(Text.NoneSeen); else Editor.Choose(all);
        }
    }
}
