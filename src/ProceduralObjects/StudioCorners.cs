using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>Corners, edges and sides: what the panel, the keys and the mouse ask for.</summary>
    public sealed partial class Studio
    {
        /// <summary>No more corners of other things than this are looked at while something is pulled, to see whether they are hidden.</summary>
        private const int MostSticks = 3;
        /// <summary>A roof or a road that is no more than this above a corner can still be what it is put on, in meters.</summary>
        private const float RoofAbove = 3f;

        private Shaper _shaper;
        private int _shapeSeen = -1;

        /// <summary>What the player does with corners, edges and sides.</summary>
        public Shaper Shaper { get { return _shaper ?? (_shaper = _handles.Shape = new Shaper(this)); } }

        /// <summary>The handles stand at the corners that are chosen.</summary>
        private void MeasureShape()
        {
            Handles h = _handles;
            h.Boxes.Clear();
            h.Page = Shaper.Tool;
            h.CanSize = true;
            Bounds b = Shaper.Count > 0 ? Shaper.Box : Shaper.Whole;
            h.All = new Handles.Box { Middle = Shaper.InCity(b.center), Half = b.extents, Turn = Shaper.Facing };
            h.Axes = Axes;
            h.Pivot = Shaper.Count > 0 ? Shaper.InCity(Shaper.Middle) : Shaper.IsCage ? h.All.Middle : _middle;
        }

        /// <summary>The corner of another thing that is seen closest to the mouse.</summary>
        /// <param name="wide">How far beside the line it can be, for each meter that it is away.</param>
        public bool CornerAt(Ray line, float wide, out Vector3 corner)
        {
            Vector3 at;
            List<Standing> own = Invited;
            return Corner(line, own, Meets(line, own, null, false, false, out at) ? at : (Vector3?)null, wide, Editor.IsChosen, null, MostSticks, out corner);
        }

        /// <summary>Moves the chosen corners a little to one side, as the player sees it.</summary>
        /// <param name="to">1 or -1 in one of them: to the right, up, and away from the player.</param>
        public void NudgeCorners(Vector3 to, float far) { Shaper.MoveOn(WayTo(to) * far); }

        // Tidying up

        public void MergeCorners() { if (Enough(2)) Shaper.Merge(); }
        public void LineUpCorners() { if (Enough(3)) Shaper.LineUp(); }
        public void FlattenCorners() { if (Enough(2)) Shaper.Flatten(); }

        private bool Enough(int corners)
        {
            if (Shaper.Count >= corners) return true;
            Say(corners == 2 ? Text.TooFewCorners : Text.TooFewToLine);
            return false;
        }

        public void LoosenCorners()
        {
            if (Shaper.Count == 0) Say(Text.ChooseCorners); else Say(Shaper.Loosen() == 0 ? Text.CannotLoosen : Text.Loosened);
        }

        public void TakeSideAway()
        {
            if (!Shaper.HasSide) Say(Text.NoSide); else if (!Shaper.TakeAway()) Say(Text.SideIsShared);
        }

        /// <summary>Puts the chosen corners on the ground. When none are chosen, all of them are meant.</summary>
        /// <param name="how">0 together, 1 each by itself, and 2 so that they follow the ground.</param>
        public void PutCorners(int how)
        {
            if (!Shaper.IsOn) return;
            bool all = Shaper.Count == 0;
            if (all) Shaper.ChooseAll();
            Drawing.Narrow(_handles.All.Middle, Vector3.down, FarthestSide, _handles.All.Half.magnitude + RoofAbove);
            if (how == 0) Shaper.PutOnGround(Heights); else if (how == 1) Shaper.PutEachOnGround(Heights); else Shaper.FollowGround(Heights);
            Drawing.Widen();
            if (all) Shaper.LetGo();
        }

        /// <summary>Puts the place that something is stored with back to where it stands. Nothing of it can be seen to move.</summary>
        public void Center()
        {
            bool any = false;
            Editor.Do(Text.StepCenter, delegate(StoredObject o)
            {
                Asset asset = AssetOf(o);
                if (asset == null || !Sizing.Can(o, asset)) return;
                any |= PutInMiddle(o, asset) != Vector3.zero;
            });
            Editor.End();
            if (!any) Say(Text.IsCentered);
        }

        /// <summary>The keys that mean the corners while the player pulls at them.</summary>
        /// <returns>False when the key means the whole thing.</returns>
        private bool DoShape(Command c)
        {
            if (!Shaper.IsOn) return false;
            if (c == Command.All) { Shaper.ChooseAll(); return true; }
            if (Shaper.Count == 0 || Shaper.IsAll) return false;
            if (c == Command.PutOnGround && !Shaper.IsFlat) PutCorners(0); else if (c == Command.Delete && !Shaper.IsCage) TakeSideAway(); else return false;
            return true;
        }

        /// <summary>Lets go of the corners first, and then takes the thing whole again.</summary>
        private bool LeaveShape()
        {
            if (!Shaper.IsOn) return false;
            if (Shaper.Count > 0) Shaper.LetGo(); else Shaper.Take(Grasp.Whole);
            return true;
        }
    }
}
