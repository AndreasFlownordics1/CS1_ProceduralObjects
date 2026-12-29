using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>What can be done with the corners that are chosen. A whole drag is one step to take back, as everywhere else.</summary>
    public sealed partial class Shaper
    {
        /// <summary>The change that is going on, or null. Everything in it is counted from how it was when it began.</summary>
        private string _step;
        private Solid _from;
        private Vector3[] _storedFrom;
        private Vector3 _atFrom, _began;
        private Quaternion _facingFrom = Quaternion.identity;
        /// <summary>It is a move or a turn of the whole thing.</summary>
        private bool _carried;
        /// <summary>Nothing has been changed in it yet.</summary>
        private bool _fresh;
        /// <summary>The place and the rotation of the first thing after the last change. When they are others, it has been taken back.</summary>
        private float[] _lastPlace, _lastTurn;

        /// <summary>Where the middle of the chosen corners was in the city when they were chosen.</summary>
        private Vector3 _first;
        /// <summary>How far they have been turned with the sliders since the last other change: forward, around and sideways, in degrees.</summary>
        private Vector3 _turned, _turnedFrom;
        /// <summary>The directions they are turned in, from when all three were 0.</summary>
        private Quaternion _turnAxes = Quaternion.identity;

        /// <summary>Begins a change, or goes on with it.</summary>
        /// <param name="whole">It does not need any corners.</param>
        /// <returns>False when there is nothing to change.</returns>
        private bool Begin(string step, bool whole)
        {
            if (_step == step && (_fresh || E.IsDoing(step))) return true;
            Settle();
            if (Solid == null || Count == 0 && !whole) return false;
            _step = step;
            _fresh = true;
            _from = Solid;
            _storedFrom = _stored;
            _atFrom = At;
            _facingFrom = Facing;
            _carried = false;
            _began = InCity(Middle);
            _turnedFrom = _turned;
            if (_turned == Vector3.zero) _turnAxes = Axes;
            return true;
        }

        private void Finish()
        {
            _step = null;
            if (_fresh) { _fresh = false; return; }
            _again = true;
            _seen = -1;
            StoredObject first = E.Chosen.Count == 0 ? null : E.Chosen[0];
            _kept = first != null && first.Position == _lastPlace && first.Rotation == _lastTurn;
            if (_frame != null && _kept) RememberCage();
        }

        /// <summary>Something has been changed, and everything here fits it already.</summary>
        private void Done()
        {
            _fresh = false;
            _lastPlace = E.Chosen[0].Position;
            _lastTurn = E.Chosen[0].Rotation;
            _seen = E.Version;
            Version++;
        }

        /// <summary>Puts the corners in other places.</summary>
        private void Put(Vector3[] corners)
        {
            if (_frame != null) { Pull(_from.With(corners)); return; }
            Vector3[] seen = _from.With(corners), stored = (Vector3[])_storedFrom.Clone();
            Vector3 most = _asset.Decal ? Sizing.Picture(_of, _asset) / 2f : Vector3.zero;
            Slope hill = Hill;
            // What has not been moved keeps the exact numbers it was stored with.
            for (int i = 0; i < seen.Length; i++) if (seen[i] != _from.Points[i]) stored[i] = Stored(_asset, hill.Flat(seen[i]), stored[i], most);
            PutPoints(stored);
        }

        private void PutPoints(Vector3[] stored)
        {
            Asset asset = _asset;
            E.Do(_step, delegate(StoredObject o) { Sizing.Shape(o, asset, stored); });
            _stored = stored;
            _like = _of.Copy();
            Solid = _from.At(Seen(stored));
            Done();
        }

        private void Carry(Vector3 move, Quaternion turn, Vector3 around)
        {
            E.Carry(_step, move, turn, around);
            _carried = true;
            At = around + turn * (_atFrom - around) + move;
            Facing = turn * _facingFrom;
            // The ground is another there.
            if (_of != null && _of.Follows) Solid = _from.At(Seen(_stored));
            Done();
        }

        // By the mouse and the sliders. Places, ways and turns are those of the city, and they count from where the change began.

        public void Move(Vector3 by)
        {
            if (!Begin(Text.StepCorners, false)) return;
            _turned = Vector3.zero;
            if (IsAll) Carry(by, Quaternion.identity, Vector3.zero);
            else Put(Tidy.Moved(_from.Corners, Which, Quaternion.Inverse(_facingFrom) * by));
        }

        public void Turn(Quaternion turn, Vector3 around)
        {
            if (!Begin(Text.StepTurnCorners, false)) return;
            _turned = Vector3.zero;
            if (IsAll) { Carry(Vector3.zero, turn, around); return; }
            Quaternion back = Quaternion.Inverse(_facingFrom);
            Put(Tidy.Turned(_from.Corners, Which, back * (around - _atFrom), back * turn * _facingFrom));
        }

        /// <summary>Turns everything, also when no corner is chosen.</summary>
        public void TurnAll(Quaternion turn, Vector3 around) { if (Begin(Text.StepTurn, true)) Carry(Vector3.zero, turn, around); }

        /// <summary>Gives the box around the chosen corners another size in one of its own directions.</summary>
        /// <param name="still">The place that stays where it is.</param>
        public void Stretch(int axis, float size, Vector3 still)
        {
            if (!Begin(Text.StepSizeCorners, false)) return;
            _turned = Vector3.zero;
            float was = Tidy.Box(_from.Corners, Which).size[axis];
            if (was < Sizing.Thinnest) return;
            Vector3 factor = Vector3.one;
            factor[axis] = Mathf.Max(Sizing.Thinnest, size) / was;
            Put(Tidy.Stretched(_from.Corners, Which, still, factor));
        }

        /// <summary>The same from the middle of them.</summary>
        public void Stretch(int axis, float size) { if (Begin(Text.StepSizeCorners, false)) Stretch(axis, size, Tidy.Box(_from.Corners, Which).center); }

        /// <summary>Makes them larger or smaller around their middle, once more each time.</summary>
        public void Grow(float by)
        {
            if (!Begin(Text.StepSizeCorners, false)) return;
            Bounds was = Tidy.Box(_from.Corners, Which);
            int axis = was.size.x >= was.size.y && was.size.x >= was.size.z ? 0 : was.size.y >= was.size.z ? 1 : 2;
            if (was.size[axis] < Sizing.Thinnest) return;
            by *= Box.size[axis] / was.size[axis];
            Put(Tidy.Stretched(_from.Corners, Which, was.center, new Vector3(by, by, by)));
        }

        /// <summary>The directions of the rows and the arrows.</summary>
        private Quaternion Axes { get { return _studio.Settings.AlongMap ? Quaternion.identity : _step != null && E.IsDoing(_step) ? _facingFrom : Facing; } }

        /// <summary>How far the chosen corners have been moved since they were chosen, along the arrows.</summary>
        public Vector3 Moved
        {
            get { return Quaternion.Inverse(Axes) * (InCity(Middle) - _first); }
            set
            {
                if (!Begin(Text.StepCorners, false)) return;
                Move(_first + Axes * value - _began);
            }
        }

        /// <summary>Moves them on from where they are now.</summary>
        public void MoveOn(Vector3 by)
        {
            if (!Begin(Text.StepCorners, false)) return;
            Move(InCity(Middle) - _began + by);
        }

        /// <summary>How far they have been turned since the last other change: forward, around and sideways.</summary>
        public Vector3 Turned
        {
            get { return _turned; }
            set
            {
                if (!Begin(Text.StepTurnCorners, false)) return;
                Turn(_turnAxes * Quaternion.Euler(value) * Quaternion.Inverse(Quaternion.Euler(_turnedFrom)) * Quaternion.Inverse(_turnAxes), _began);
                _turned = value;
            }
        }

        /// <summary>How high the lowest one is above the ground.</summary>
        public float AboveGround
        {
            get
            {
                float least = float.MaxValue;
                for (int i = 0; i < Which.Length; i++)
                {
                    if (!Which[i]) continue;
                    Vector3 p = InCity(Solid.Corners[i]);
                    least = Math.Min(least, p.y - Ground.Height(p));
                }
                return least == float.MaxValue ? 0f : least;
            }
            set { MoveOn(Vector3.up * (value - AboveGround)); }
        }

        // Tidying up

        private void Once(string step, Func<Solid, Vector3[]> to)
        {
            if (!Begin(step, false)) return;
            _turned = Vector3.zero;
            Put(to(_from));
            Settle();
        }

        public void Merge()
        {
            if (Solid == null) return;
            Settle();
            // From now on they are one corner, also where the player had loosened them.
            if (_loose != null)
            {
                _loose = (int[])_loose.Clone();
                for (int i = 0; i < _loose.Length; i++) if (Solid.CornerOf[i] != Solid.None && Which[Solid.CornerOf[i]]) _loose[i] = 0;
            }
            Once(Text.StepMerge, delegate(Solid s) { return Tidy.Merged(s.Corners, Which); });
        }

        public void LineUp() { Once(Text.StepLineCorners, delegate(Solid s) { return Tidy.LinedUp(s.Corners, Which); }); }

        public void Flatten() { Once(Text.StepFlatten, delegate(Solid s) { return Tidy.Flattened(s.Corners, Which); }); }

        /// <summary>The way up in the city.</summary>
        private Vector3 Up { get { return Quaternion.Inverse(Facing) * Vector3.up; } }

        /// <param name="height">How high above the ground a place in the city is.</param>
        public void PutOnGround(Converter<Vector3, float> height)
        {
            Settle();
            if (Solid == null || Count == 0) return;
            float least = float.MaxValue;
            for (int i = 0; i < Which.Length; i++) if (Which[i]) least = Math.Min(least, height(InCity(Solid.Corners[i])));
            Move(Vector3.up * -least);
            Settle();
        }

        public void PutEachOnGround(Converter<Vector3, float> height)
        {
            Once(Text.StepGroundCorners, delegate(Solid s) { return Tidy.EachOnGround(s.Corners, Which, delegate(Vector3 p) { return height(InCity(p)); }, Up); });
        }

        public void FollowGround(Converter<Vector3, float> height)
        {
            Once(Text.StepGroundCorners, delegate(Solid s) { return Tidy.Following(s.Corners, Which, delegate(Vector3 p) { return height(InCity(p)); }, Up); });
        }

        /// <summary>
        /// Gives the chosen side corners of its own, so that it can be pulled away from the others. When only corners are chosen, every side gets its
        /// own there.
        /// </summary>
        /// <returns>How many more corners there are now.</returns>
        public int Loosen()
        {
            Settle();
            if (Solid == null || _frame != null || Count == 0) return 0;
            int more;
            int[] loose = Tidy.Split(Solid, Which, HasSide ? _sides : null, _loose, out more);
            if (more == 0) return 0;
            _loose = loose;
            _again = _kept = true;
            _seen = -1;
            Look();
            if (Solid == null) return more;
            // Only those of the side that was chosen are, so the next pull takes it away from the rest. Without one, the next click takes the corner of one side.
            Array.Clear(Which, 0, Which.Length);
            foreach (int side in _sides) foreach (int corner in Solid.Sides[side].Corners) Which[corner] = true;
            Chosen();
            return more;
        }

        /// <summary>Whether a side is chosen as a side, and not only by its corners.</summary>
        public bool HasSide { get { return Solid != null && _frame == null && _sides.Count > 0; } }

        /// <summary>Makes a hole where the chosen sides are.</summary>
        /// <returns>False when that cannot be done, because the asset was made with the same points for this side and for others.</returns>
        public bool TakeAway()
        {
            Settle();
            if (!HasSide) return false;
            Vector3[] seen = Tidy.Without(Solid, _sides);
            if (seen == null || !Begin(Text.StepHole, false)) return false;
            Vector3[] stored = (Vector3[])_storedFrom.Clone();
            Slope hill = Hill;
            for (int i = 0; i < seen.Length; i++) if (seen[i] != _from.Points[i]) stored[i] = Stored(_asset, hill.Flat(seen[i]), stored[i], Vector3.zero);
            PutPoints(stored);
            LetGo();
            return true;
        }
    }
}
