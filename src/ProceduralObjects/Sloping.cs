using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>Shows what the ground shapes. It is made again when it has been moved, and when somebody has changed the ground below it.</summary>
    public sealed partial class Drawing
    {
        /// <summary>
        /// How many things in the hand are shaped again all the time while they are carried over the ground, and how many points they can have
        /// together. The others are shaped when they are let go.
        /// </summary>
        private const int MostCarried = 50, MostCarriedPoints = 10000;
        /// <summary>For at least how many it is found out in each frame whether the ground below them is another now, and in how many frames for all.</summary>
        private const int AtOnce = 16, Round = 60;

        /// <summary>How high the ground is at a place in the city. As long as nobody can tell, everything looks as on flat ground.</summary>
        public Func<Vector3, float> GroundAt { get; set; }

        /// <summary>Everything that the ground shapes, and which of it was looked at last.</summary>
        private readonly List<Shown> _sloping = new List<Shown>();
        private int _slopingNow;
        /// <summary>Those that do not fit the ground any more.</summary>
        private readonly List<StoredObject> _uneven = new List<StoredObject>();
        /// <summary>The things in the hand that have a mesh of their own, which can be changed.</summary>
        private readonly List<Shown> _carried = new List<Shown>();
        private int _carriedPoints;

        /// <summary>Whether the ground shapes an object. Something that moves by itself would have to be made again all the time.</summary>
        private bool Slopes(Shown s) { return s.Object.Follows && s.Ride == null && GroundAt != null && s.Asset.Slopes; }

        /// <summary>How the ground shapes all of an object. For a house, where that is only the foundation, and for everything else it changes nothing.</summary>
        public Slope SlopeOf(StoredObject o)
        {
            Shown s;
            return o.Follows && _objects.TryGetValue(o, out s) && Slopes(s) ? SlopeOf(s.Asset, Position(o), Turn(o)) : new Slope();
        }

        /// <summary>The same for something of the game that stands there.</summary>
        public Slope SlopeOf(Asset asset, Vector3 at, Quaternion turn) { return asset.Follows && GroundAt != null ? new Slope(at, turn, GroundAt) : new Slope(); }

        /// <summary>The shape of an object where it stands. Null when it cannot be made.</summary>
        private Form Here(Shown s)
        {
            Form f = Safe(s);
            return f == null || !Slopes(s) ? f : Here(s, f);
        }

        /// <param name="f">Its shape on flat ground.</param>
        private Form Here(Shown s, Form f)
        {
            Slope slope = new Slope(Position(s.Object), Turn(s.Object), GroundAt);
            return s.Asset.Follows ? slope.Follow(f, 1f) : slope.Found(f, s.Asset.Form);
        }

        /// <summary>A mesh for something that is drawn by itself and does not look as on flat ground. Null for everything else.</summary>
        private Mesh Sloping(Piece piece, Shown s)
        {
            s.Straight = null;
            if (s.Asset.Form == null || !Slopes(s)) return null;
            Form f = Safe(s);
            if (f == null) return null;
            // In the hand it can come to a slope at any time.
            bool carried = _carried.Contains(s);
            Form here = Here(s, f);
            Remember(s);
            if (here == f && !carried) return null;
            if (carried) { s.Straight = f; s.Stood = s.Object.Position; s.Faced = s.Object.Rotation; }
            Mesh mesh = Own(s, here, !carried);
            piece.Meshes.Add(mesh);
            return mesh;
        }

        /// <summary>Shapes something in the hand after the ground that it is over now.</summary>
        private void Reshape(Shown s)
        {
            StoredObject o = s.Object;
            if (s.Straight == null || ReferenceEquals(s.Stood, o.Position) && ReferenceEquals(s.Faced, o.Rotation)) return;
            s.Stood = o.Position;
            s.Faced = o.Rotation;
            Form here = Here(s, s.Straight);
            Mesh mesh = s.Piece.Meshes[0];
            mesh.vertices = Raise(s.Asset, here.Points);
            if (!s.Asset.Follows) mesh.uv = here.Picture;
            mesh.RecalculateBounds();
            s.Form = s.Paper = null;
            Remember(s);
        }

        // Finding out whether the ground has been changed

        /// <summary>Whether something in the hand can be shaped again all the time. One thing always can.</summary>
        private bool CanCarry(Shown s)
        {
            return s.Held && s.Asset.Form != null && (_carried.Count == 0 || _carried.Count < MostCarried && _carriedPoints + s.Asset.Form.Points.Length <= MostCarriedPoints) && Slopes(s);
        }

        /// <param name="carried">It has a mesh of its own that is shaped again all the time.</param>
        private void Enlist(Shown s, bool carried)
        {
            if (!Slopes(s)) return;
            _sloping.Add(s);
            s.Sloping = _sloping.Count;
            if (!carried) return;
            _carried.Add(s);
            _carriedPoints += s.Asset.Form.Points.Length;
        }

        private void Dismiss(Shown s)
        {
            if (s.Sloping == 0) return;
            Shown last = _sloping[_sloping.Count - 1];
            _sloping[s.Sloping - 1] = last;
            last.Sloping = s.Sloping;
            _sloping.RemoveAt(_sloping.Count - 1);
            s.Sloping = 0;
            if (_carried.Remove(s)) _carriedPoints -= s.Asset.Form.Points.Length;
        }

        private void Remember(Shown s)
        {
            if (!Slopes(s)) return;
            Bounds box = BoxOf(s.Object);
            if (s.Heights == null) s.Heights = new float[Slope.Places];
            for (int i = 0; i < Slope.Places; i++) s.Heights[i] = GroundAt(Slope.Place(i, box, Position(s.Object), Turn(s.Object)));
        }

        private bool IsAsBefore(Shown s)
        {
            Bounds box = BoxOf(s.Object);
            for (int i = 0; i < Slope.Places; i++) if (Math.Abs(GroundAt(Slope.Place(i, box, Position(s.Object), Turn(s.Object))) - s.Heights[i]) > Slope.Least) return false;
            return true;
        }

        /// <summary>
        /// Looks at the ground below some of them. Those that do not fit it any more are made again when all have had their turn, because many of them
        /// can be in the same mesh.
        /// </summary>
        private void WatchGround()
        {
            for (int left = Math.Min(Math.Max(AtOnce, _sloping.Count / Round), _sloping.Count); left > 0; left--)
            {
                _slopingNow = (_slopingNow + 1) % _sloping.Count;
                Shown s = _sloping[_slopingNow];
                // What has not been built yet is built after the ground as it is now.
                if (s.Heights != null && !IsAsBefore(s))
                {
                    // When the player takes a house of the game, the game puts the hill back that was made flat for it.
                    if (s.Held) { s.Stood = null; Reshape(s); }
                    else _uneven.Add(s.Object);
                }
                if (_slopingNow > 0 || _uneven.Count == 0) continue;
                foreach (StoredObject o in _uneven) if (_objects.TryGetValue(o, out s) && !s.Held) Change(o);
                _uneven.Clear();
                return;
            }
        }

        /// <summary>How much farther an object can reach than on flat ground, in meters.</summary>
        private float Uneven(Shown s)
        {
            Bounds box = BoxOf(s.Object);
            Vector3 at = Position(s.Object);
            float here = GroundAt(at), most = 0f;
            for (int i = 1; i < Slope.Places; i++)
            {
                float ground = GroundAt(Slope.Place(i, box, at, Turn(s.Object)));
                most = Math.Max(most, Math.Max(Math.Abs(ground - here), at.y - ground));
            }
            // The ground can be higher and lower between those places.
            return most < Slope.Least ? 0f : most * 1.5f + 1f;
        }
    }
}
