using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>
    /// The cage around several things. It stays the way the player has pulled it until something else happens to what is in it, and it comes
    /// back when that is taken back.
    /// </summary>
    public sealed partial class Shaper
    {
        /// <summary>With more points than this in it, nobody could pull a cage. Every frame all of them are put in other places.</summary>
        private const int MostPoints = 300000;
        private const int MostStates = 200;

        /// <summary>One of the things in a cage, as it was when the cage was made. Its place and directions are counted from the cage.</summary>
        private sealed class Thing
        {
            public StoredObject Object;
            public Asset Asset;
            public Vector3 Place;
            public Quaternion Facing;
            /// <summary>Where its points were seen. Null when it keeps its shape and only goes to another place.</summary>
            public Vector3[] Points;
        }

        private sealed class Frame
        {
            public Vector3 At;
            public Quaternion Facing;
            public Bounds Room;
            /// <summary>The cage before anybody has pulled it.</summary>
            public Solid Solid;
            public Thing[] Things;
        }

        /// <summary>A way that a cage has been, and what was in it then.</summary>
        private sealed class State
        {
            public Frame Frame;
            public Solid Solid;
            /// <summary>The place, the rotation and the points of each thing. Nobody changes such a list; there is a new one after every change.</summary>
            public float[][] Left;
        }

        /// <summary>The cage, or null when the corners are those of a thing.</summary>
        private Frame _frame;
        private readonly List<State> _states = new List<State>();

        private void LookAtCage()
        {
            _of = null;
            _asset = null;
            for (int i = _states.Count - 1; i >= 0; i--)
            {
                State s = _states[i];
                if (!IsLeft(s)) continue;
                _frame = s.Frame;
                At = _frame.At;
                Facing = _frame.Facing;
                Show(s.Solid, true);
                return;
            }
            if (_states.Count > 0 && !AreIn(_states[0].Frame)) _states.Clear();
            Surround();
        }

        /// <summary>Whether these are the things that are chosen now.</summary>
        private bool AreIn(Frame f)
        {
            if (f.Things.Length != E.Chosen.Count) return false;
            for (int i = 0; i < f.Things.Length; i++) if (f.Things[i].Object != E.Chosen[i]) return false;
            return true;
        }

        private bool IsLeft(State s)
        {
            if (!AreIn(s.Frame)) return false;
            for (int i = 0, k = 0; i < s.Frame.Things.Length; i++)
            {
                StoredObject o = s.Frame.Things[i].Object;
                if (s.Left[k++] != o.Position || s.Left[k++] != o.Rotation || s.Left[k++] != o.Points) return false;
            }
            return true;
        }

        private void Remember(Solid solid)
        {
            float[][] left = new float[_frame.Things.Length * 3][];
            for (int i = 0, k = 0; i < _frame.Things.Length; i++)
            {
                StoredObject o = _frame.Things[i].Object;
                left[k++] = o.Position;
                left[k++] = o.Rotation;
                left[k++] = o.Points;
            }
            if (_states.Count >= MostStates) _states.RemoveAt(0);
            _states.Add(new State { Frame = _frame, Solid = solid, Left = left });
        }

        /// <summary>How much larger than what is in it a new cage is, as a part of its size.</summary>
        public float Room
        {
            get { return _room; }
            set
            {
                if (_room == value) return;
                _room = value;
                Renew();
            }
        }
        private float _room;

        /// <summary>Puts a new cage around the things as they are now.</summary>
        public void Renew()
        {
            Settle();
            if (_frame == null) return;
            Surround();
        }

        private void Surround()
        {
            IList<StoredObject> all = E.Chosen;
            StoredObject main = E.Main;
            Frame f = new Frame { At = Editor.At(main), Facing = all.Count == 1 ? Editor.Facing(main) : Studio.Heading(Editor.Facing(main)), Things = new Thing[all.Count] };
            Quaternion back = Quaternion.Inverse(f.Facing);
            Vector3 low = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue), high = -low;
            int points = 0;
            for (int i = 0; i < f.Things.Length; i++)
            {
                StoredObject o = all[i];
                Asset asset = _studio.Drawing.AssetOf(o);
                Thing t = f.Things[i] = new Thing { Object = o, Asset = asset, Place = back * (Editor.At(o) - f.At), Facing = back * Editor.Facing(o) };
                Form now = asset == null || asset.Decal || !Sizing.Can(o, asset) ? null : _studio.Drawing.FormOf(o);
                if (asset == null) continue;
                if (now == null)
                {
                    Handles.Box b = _studio.BoxOf(o);
                    for (int k = 0; k < 8; k++)
                    {
                        Vector3 p = back * (b.Corner(k) - f.At);
                        low = Vector3.Min(low, p);
                        high = Vector3.Max(high, p);
                    }
                    continue;
                }
                points += now.Points.Length;
                if (points > MostPoints) break;
                bool[] real = asset.Real != null && asset.Real.Length == now.Points.Length ? asset.Real : null;
                t.Points = (Vector3[])_studio.Drawing.SlopeOf(o).Rise(Seen(asset, now.Points)).Clone();
                for (int k = 0; k < t.Points.Length; k++)
                {
                    Vector3 p = t.Points[k] = t.Place + t.Facing * t.Points[k];
                    if (real != null && !real[k]) continue;
                    low = Vector3.Min(low, p);
                    high = Vector3.Max(high, p);
                }
            }
            if (points > MostPoints || low.x > high.x)
            {
                if (points > MostPoints) _studio.Say(Text.TooMuchForCage);
                Grasp = Grasp.Whole;
                Drop();
                return;
            }
            f.Room.SetMinMax(low, high);
            f.Room.Expand(f.Room.size * _room);
            f.Solid = new Solid(null, Cage.Around(f.Room), Cage.Triangles, null, null, Cage.Tied(f.Room));
            bool same = _frame != null && Solid != null && AreIn(_frame);
            _frame = f;
            At = f.At;
            Facing = f.Facing;
            Remember(f.Solid);
            Show(f.Solid, same);
        }

        /// <summary>Lets everything in the cage follow it.</summary>
        /// <param name="to">Where the eight points of the cage are now.</param>
        private void Pull(Vector3[] to)
        {
            Frame f = _frame;
            Cage cage = new Cage(f.Room, to);
            int i = 0;
            E.Do(_step, delegate(StoredObject o) { Follow(f, f.Things[i++], o, cage); });
            Solid = f.Solid.At(to);
            Done();
        }

        private void Follow(Frame f, Thing t, StoredObject o, Cage cage)
        {
            Vector3 place = cage.Near(t.Place), at = f.At + f.Facing * place;
            o.Position = new float[] { at.x, at.y, at.z };
            Movement.Each(o, delegate(Movement m) { return m.Shifted(m.Around - Quaternion.Inverse(t.Facing) * (cage.Near(t.Place + t.Facing * m.Around) - place)); });
            if (t.Points != null)
            {
                Quaternion back = Quaternion.Inverse(t.Facing);
                Vector3[] stored = new Vector3[t.Points.Length];
                Slope hill = _studio.Drawing.SlopeOf(o);
                for (int k = 0; k < stored.Length; k++) stored[k] = Stored(t.Asset, hill.Flat(back * (cage.Near(t.Points[k]) - place)), Vector3.zero, Vector3.zero);
                Sizing.Shape(o, t.Asset, stored);
            }
            else
            {
                // It cannot be bent, so it only turns on the map as much as the cage does where it stands.
                Vector3 ahead = t.Facing * Vector3.forward * 0.5f;
                if (Mathf.Abs((f.Facing * ahead).y) > 0.4f) ahead = t.Facing * Vector3.up * 0.5f;
                Vector3 was = f.Facing * ahead, now = f.Facing * (cage.Near(t.Place + ahead) - cage.Near(t.Place - ahead));
                float turn = Mathf.DeltaAngle(Mathf.Atan2(was.x, was.z) * Mathf.Rad2Deg, Mathf.Atan2(now.x, now.z) * Mathf.Rad2Deg);
                if (Mathf.Abs(turn) > 0.01f)
                {
                    Quaternion q = Quaternion.AngleAxis(turn, Vector3.up) * (f.Facing * t.Facing);
                    o.Rotation = new float[] { q.x, q.y, q.z, q.w };
                }
            }
        }

        /// <summary>A change of the cage is finished, and nobody has taken it back.</summary>
        private void RememberCage()
        {
            if (!AreIn(_frame)) return;
            // When everything has gone along, all places in the cage are the same as before.
            if (_carried) _frame = new Frame { At = At, Facing = Facing, Room = _frame.Room, Solid = _frame.Solid, Things = _frame.Things };
            Remember(Solid);
        }
    }
}
