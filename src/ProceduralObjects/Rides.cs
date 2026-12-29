using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>How something in the hand is shown that moves by itself.</summary>
    public struct Preview
    {
        /// <summary>In seconds, as for <see cref="Movement.Progress"/>.</summary>
        public double Time;
        /// <summary>It stands at this end, 0 for the first and 1 for the second. Below 0 it moves.</summary>
        public int End;
    }

    /// <summary>Lets objects move by themselves, alone or with their whole group. What is stored in the city stays as it is.</summary>
    public sealed partial class Drawing
    {
        /// <summary>
        /// What moves as one. All that shows it hangs in one place, so a frame only has to move that place, however much it is. In the hand it has
        /// another one, because what is in the hand can be carried away.
        /// </summary>
        private sealed class Ride
        {
            /// <summary>The object whose movement it is.</summary>
            public StoredObject Of;
            public Movement Movement;
            /// <summary>What the sights of those that go along were made for.</summary>
            public Movement Covered;
            /// <summary>The number of the group that goes along, or null.</summary>
            public int? Group;
            /// <summary>What moves all of this in turn, or null.</summary>
            public Ride In;
            /// <summary>The middle of what hangs in it, close to the objects so that small steps stay exact.</summary>
            public Vector3 Origin;
            public Hook Free, Held;
            public bool IsHeld;
            /// <summary>Some of it can be seen from here.</summary>
            public bool Seen;
        }

        private sealed class Hook
        {
            public Transform Transform;
            /// <summary>Where the origin of the ride is now, and how all is turned around it.</summary>
            public Vector3 To;
            public Quaternion Turn = Quaternion.identity;
            /// <summary>It is not where it is stored.</summary>
            public bool IsAway;
        }

        private readonly Dictionary<StoredObject, Ride> _rides = new Dictionary<StoredObject, Ride>();
        /// <summary>Those that take a group along, by the number of the group.</summary>
        private readonly Dictionary<int, Ride> _crews = new Dictionary<int, Ride>();
        /// <summary>Groups where something else goes along now. The second is true when everything in it has to be shown anew.</summary>
        private Dictionary<int, bool> _regroup = new Dictionary<int, bool>();
        /// <summary>Those that have ended. Something may still hang in them.</summary>
        private readonly List<Ride> _ended = new List<Ride>();
        /// <summary>In seconds, since the city was opened. It stands still while the game does.</summary>
        private double _time;

        private static int RootOf(StoredObject o) { return o.Group == StoredObject.Root ? o.Id : o.Group; }

        /// <summary>What an object moves with: a movement of its own, or that of its group. Null when it stands still.</summary>
        private Ride RideOf(StoredObject o)
        {
            Movement m = Movement.Of(o);
            Ride ride, crew = null;
            _rides.TryGetValue(o, out ride);
            if (m == null) { if (ride != null) End(ride); ride = null; }
            else
            {
                if (ride == null) _rides[o] = ride = new Ride { Of = o, Origin = Position(o) };
                ride.Movement = m;
                ride.IsHeld = _held.ContainsKey(o);
                int? group = m.Group && o.InGroup ? RootOf(o) : (int?)null;
                // One of them is enough to move a group.
                if (group != null && _crews.TryGetValue(group.Value, out crew) && crew != ride) group = null;
                if (group != ride.Group) { Leave(ride); Take(ride, group); }
                else if (group != null && !ride.IsHeld && ride.Covered != m) { _regroup[group.Value] = true; ride.Covered = m; }
            }
            crew = null;
            if (o.InGroup) _crews.TryGetValue(RootOf(o), out crew);
            if (ride == null) return crew;
            if (crew == ride) crew = null;
            if (ride.In != crew)
            {
                ride.In = crew;
                Hang(ride, false);
                Hang(ride, true);
            }
            return ride;
        }

        private void Take(Ride ride, int? group)
        {
            ride.Group = group;
            ride.Covered = ride.Movement;
            if (group == null) return;
            _crews[group.Value] = ride;
            _regroup[group.Value] = true;
        }

        private void Leave(Ride ride)
        {
            if (ride.Group == null) return;
            _crews.Remove(ride.Group.Value);
            _regroup[ride.Group.Value] = true;
            ride.Group = null;
        }

        private void End(Ride ride)
        {
            _rides.Remove(ride.Of);
            Leave(ride);
            _ended.Add(ride);
        }

        /// <summary>Shows those anew that go along now, or do not any more.</summary>
        private void Regroup()
        {
            while (_regroup.Count > 0)
            {
                Dictionary<int, bool> groups = _regroup;
                _regroup = new Dictionary<int, bool>();
                List<StoredObject> all = new List<StoredObject>();
                foreach (Shown s in _objects.Values)
                {
                    bool every;
                    if (s.Object.InGroup && groups.TryGetValue(RootOf(s.Object), out every) && (s.Ride != RideOf(s.Object) || every)) all.Add(s.Object);
                }
                foreach (StoredObject o in all) { Take(o); Add(o); }
            }
        }

        /// <summary>What has ended can go when nothing hangs in it any more.</summary>
        private void Sweep()
        {
            foreach (Ride r in _ended)
            {
                if (r.Free != null) Away.With(r.Free.Transform.gameObject);
                if (r.Held != null) Away.With(r.Held.Transform.gameObject);
            }
            _ended.Clear();
        }

        /// <summary>Where the things of a ride hang.</summary>
        private Transform In(Ride ride, bool held)
        {
            Hook h = held ? ride.Held : ride.Free;
            if (h == null)
            {
                h = new Hook { Transform = new GameObject("Moving").transform, To = ride.Origin };
                if (held) ride.Held = h; else ride.Free = h;
                Hang(ride, held);
            }
            return h.Transform;
        }

        private void Hang(Ride ride, bool held)
        {
            Hook h = held ? ride.Held : ride.Free;
            if (h == null) return;
            h.Transform.parent = ride.In != null ? In(ride.In, held) : held ? _hand : _root.transform;
            Put(ride, h);
        }

        private static void Put(Ride ride, Hook h)
        {
            h.Transform.localPosition = ride.In == null ? h.To : h.To - ride.In.Origin;
            h.Transform.localRotation = h.Turn;
        }

        /// <summary>Whether anything in this city moves by itself.</summary>
        public bool HasMoving { get { return _rides.Count > 0; } }

        /// <summary>Whether an object moves by itself, or with its group.</summary>
        public bool Moves(StoredObject o)
        {
            Shown s;
            return _objects.TryGetValue(o, out s) && s.Ride != null;
        }

        /// <summary>Moves what moves by itself. Has to be called each frame, after <see cref="Watch"/>. What is in the hand stands where it is stored.</summary>
        /// <param name="seconds">How much time has gone by in the city.</param>
        /// <param name="still">Everything stands where it is stored.</param>
        /// <param name="hand">How what is in the hand is shown. Null lets it stand where it is stored.</param>
        public void Run(float seconds, bool still, Preview? hand)
        {
            _time += seconds;
            if (_rides.Count == 0) return;
            Preview? free = still ? (Preview?)null : new Preview { Time = _time, End = -1 };
            // Asking for the values alone would make a new list of them each time in the Mono of the game.
            foreach (KeyValuePair<StoredObject, Ride> p in _rides)
            {
                Ride r = p.Value;
                if (!r.Seen) continue;
                r.Seen = false;
                if (r.Free != null) Move(r, r.Free, r.IsHeld ? hand : free);
                if (r.Held != null) Move(r, r.Held, r.IsHeld ? hand : null);
            }
            Sail();
        }

        private static void Move(Ride r, Hook h, Preview? how)
        {
            if (how == null)
            {
                if (!h.IsAway) return;
                h.IsAway = false;
                h.To = r.Origin;
                h.Turn = Quaternion.identity;
                Put(r, h);
                return;
            }
            Preview p = how.Value;
            Quaternion turn;
            Vector3 to = r.Movement.Take(r.Of, p.End < 0 ? r.Movement.Progress(p.Time) : p.End, r.Origin, out turn);
            h.IsAway = true;
            h.To = to;
            h.Turn = turn;
            Put(r, h);
        }

        /// <summary>Where an object is seen now. That is where it is stored, unless it moves by itself.</summary>
        public void Find(StoredObject o, out Vector3 at, out Quaternion turn)
        {
            Shown s;
            if (_objects.TryGetValue(o, out s)) { Seen(s, out at, out turn); return; }
            at = Position(o);
            turn = Turn(o);
        }

        private static void Seen(Shown s, out Vector3 at, out Quaternion turn)
        {
            at = Position(s.Object);
            turn = Turn(s.Object);
            for (Ride r = s.Ride; r != null; r = r.In)
            {
                Hook h = s.Held ? r.Held : r.Free;
                if (h == null || !h.IsAway) continue;
                at = h.To + h.Turn * (at - r.Origin);
                turn = h.Turn * turn;
            }
        }

        /// <summary>Makes a box so large that it is around all the places a ride takes it to.</summary>
        private static void Cover(Ride ride, ref Vector3 middle, ref Vector3 reach)
        {
            for (Ride r = ride; r != null; r = r.In)
            {
                Quaternion facing = Movement.Facing(r.Of.Rotation);
                Movement m = r.Movement;
                if (m.Turns)
                {
                    Vector3 around = Position(r.Of) + facing * m.Around;
                    float far = (middle - around).magnitude + reach.magnitude;
                    middle = around;
                    reach = new Vector3(far, far, far);
                    continue;
                }
                Vector3 a = facing * m.A, b = facing * m.B;
                middle += (a + b) / 2f;
                reach += new Vector3(Math.Abs(b.x - a.x), Math.Abs(b.y - a.y), Math.Abs(b.z - a.z)) / 2f;
            }
        }
    }
}
