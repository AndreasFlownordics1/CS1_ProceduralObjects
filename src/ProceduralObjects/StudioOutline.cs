using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>Lets the player draw the outline of something flat anew, by clicking its corners in the city.</summary>
    public sealed partial class Studio
    {
        /// <summary>What is in the way of the outline.</summary>
        public enum OutlineTrouble { None, Crosses, Spills, TooWide }

        /// <summary>A thing is flat enough when it is no thicker than this part of its width.</summary>
        private const float FlatEnough = 0.25f;
        /// <summary>Something smaller cannot be seen, in square meters.</summary>
        private const float SmallestArea = 0.0025f;
        /// <summary>With more corners than this only the ground is looked at while the mouse is moved.</summary>
        private const int MostFollowed = 200;
        /// <summary>How the lines turn and how long they get in steps, in degrees and in meters.</summary>
        private const float LineTurn = 15f, LineStep = 0.5f;

        /// <summary>The next corner is only drawn to one that is no higher and no lower than this beside the mouse, in meters.</summary>
        private const float SameHeight = 0.5f;
        /// <summary>What is no higher than this lies on the ground, in meters. Roads and their pavements do too.</summary>
        private const float OverGround = 0.4f;
        /// <summary>Something that is closer than this lies on what is below it, in meters.</summary>
        private const float Touches = 0.02f;

        private Asset _contourOf;
        private Contour _contour;
        private bool _contourFlat;
        private StoredObject _outlined;
        private int _outlineSeen = -1, _outlineMost, _outlineMostIn = -1;
        /// <summary>The points it had when the drawing began, as they are stored, and how high each of them is over what it lies on.</summary>
        private Vector3[] _outlinePoints;
        private float[] _outlineHigh;
        /// <summary>How far it is over what it lies on, and how thick it is. In meters.</summary>
        private float _outlineGap, _outlineThick;

        /// <summary>The outline that is being drawn, or null.</summary>
        public Outline Outline { get { return _handles.Outline; } }
        /// <summary>The area inside it, in square meters. Nothing until there are three corners.</summary>
        public float OutlineArea { get; private set; }
        public OutlineTrouble Trouble { get; private set; }

        /// <summary>How many corners the outline of what is chosen can have. Nothing when it has none that can be drawn.</summary>
        public int OutlineMost
        {
            get
            {
                if (_outlineMostIn == Editor.Version) return _outlineMost;
                _outlineMostIn = Editor.Version;
                _outlineMost = 0;
                if (Editor.IsFixed || Editor.Chosen.Count != 1) return 0;
                StoredObject o = Editor.Main;
                Asset asset = AssetOf(o);
                if (asset == null || asset.Decal || asset.Form == null || !Sizing.Can(o, asset)) return 0;
                Contour c = ContourOf(asset);
                if (c != null && (_contourFlat || IsLow(c, Shaper.Seen(asset, Drawing.FormOf(o).Points)))) _outlineMost = c.Count;
                return _outlineMost;
            }
        }

        /// <summary>Whether something is much wider than it is thick, also when it follows a hill.</summary>
        /// <param name="points">Where they are seen, in its own directions.</param>
        private static bool IsLow(Contour c, Vector3[] points)
        {
            Vector2 low = new Vector2(float.MaxValue, float.MaxValue), high = -low;
            for (int i = 0; i < points.Length; i++)
            {
                if (c.CornerOf[i] < 0) continue;
                Vector2 at = new Vector2(points[i].x, points[i].z);
                low = Vector2.Min(low, at);
                high = Vector2.Max(high, at);
            }
            return Mathf.Max(c.Heights(points)) <= Mathf.Min(high.x - low.x, high.y - low.y) * FlatEnough;
        }

        private Contour ContourOf(Asset asset)
        {
            if (_contourOf == asset) return _contour;
            _contourOf = asset;
            Vector3[] made = Shaper.Seen(asset, asset.Form.Points);
            _contour = Contour.Of(made, asset.Form.Triangles, asset.Real);
            _contourFlat = _contour != null && IsLow(_contour, made);
            return _contour;
        }

        /// <summary>The next clicks in the city are the corners of what is chosen.</summary>
        public void StartOutline()
        {
            int most = OutlineMost;
            if (most == 0) return;
            Editor.End();
            _hand.Stop();
            _outlined = Editor.Main;
            Asset asset = AssetOf(_outlined);
            Form now = Drawing.FormOf(_outlined);
            _outlinePoints = now.Points;
            _outlineHigh = _contour.Heights(Shaper.Seen(asset, now.Points));
            _outlineThick = Mathf.Max(_outlineHigh);
            // Laid flat as thick as it is now, to see whether its front would lie on the ground.
            Vector3[] made = Shaper.Seen(asset, asset.Form.Points), flat = new Vector3[made.Length];
            for (int i = 0; i < flat.Length; i++) flat[i] = new Vector3(made[i].x, _outlineHigh[i], made[i].z);
            int[] of;
            Vector3[] corners = Laying.Corners(flat, asset.Form.Triangles, out of);
            Laying down = new Laying(Vector3.down);
            down.Add(corners, Array.ConvertAll<int, int>(asset.Form.Triangles, delegate(int p) { return of[p]; }), null);
            _outlineGap = Laid.GapFor(down);
            OutlineArea = 0f;
            Trouble = OutlineTrouble.None;
            _outlineSeen = 0;
            _handles.Outline = new Outline(most);
            _panel.Refresh();
        }

        /// <summary>It keeps the corners that were clicked. With fewer than three of them it is put back to how it was.</summary>
        public void FinishOutline()
        {
            if (Outline == null) return;
            if (!Outline.IsWhole) { CancelOutline(); return; }
            // The mouse is not a corner any more.
            Outline.Point(null, false, false);
            ShowOutline(true);
            Editor.End();
            LeaveOutline();
        }

        public void CancelOutline()
        {
            if (Outline == null) return;
            if (Editor.IsDoing(Text.StepOutline)) Editor.Cancel();
            LeaveOutline();
        }

        /// <summary>Takes the last corner back, and ends when there is none.</summary>
        public void BackOutline() { if (!Outline.Back()) CancelOutline(); }

        private void LeaveOutline()
        {
            _handles.Outline = null;
            _outlined = null;
            _outlinePoints = null;
            _outlineHigh = null;
            _hand.Stop();
            _panel.Refresh();
        }

        private void TickOutline()
        {
            if (Outline == null) return;
            // Something else has been chosen in another way.
            if (Editor.Main != _outlined || Editor.Chosen.Count != 1) { LeaveOutline(); return; }
            if (Outline.Version != _outlineSeen) ShowOutline(false);
        }

        /// <summary>Gives the thing the outline that has been clicked, with the mouse as its last corner.</summary>
        /// <param name="last">The player has finished it, so it can take a little longer.</param>
        private void ShowOutline(bool last)
        {
            _outlineSeen = Outline.Version;
            OutlineArea = 0f;
            Trouble = OutlineTrouble.None;
            List<Vector3> corners = Outline.Corners;
            Asset asset = AssetOf(_outlined);
            Quaternion turn = Heading(Editor.Facing(Editor.Before(_outlined)));
            Vector3 ahead = turn * Vector3.forward;
            bool ground = corners.Count > 2 && Rest(corners);
            Contour.Drawn d = corners.Count < 3 ? null : ContourOf(asset).Draw(corners, new Vector2(ahead.x, ahead.z));
            if (d == null || d.Area < SmallestArea && !d.Crosses)
            {
                // It goes back to how it was, and the step is still the same.
                if (Editor.IsDoing(Text.StepOutline)) Editor.Do(Text.StepOutline, delegate { });
                return;
            }
            if (!d.Crosses) OutlineArea = d.Area;
            if (ground) for (int i = 0; i < d.Places.Length; i++) d.Places[i].y += Ground.Height(d.Places[i]);
            else Follow(d, last);
            Vector3 low, high;
            BoxOf(d.Places, turn, out low, out high);
            if (asset.Bent && high.z - low.z > 2f * Bend.Farthest)
            {
                // Such a surface can only be so long in one of its directions, but in the other one it can be as long as it has to be.
                turn = Narrowest(d.Places, turn);
                BoxOf(d.Places, turn, out low, out high);
            }
            Trouble = d.Crosses ? OutlineTrouble.Crosses : asset.Bent && high.z - low.z > 2f * Bend.Farthest + 0.01f ? OutlineTrouble.TooWide : d.Spills ? OutlineTrouble.Spills : OutlineTrouble.None;
            Vector3 place = turn * new Vector3((low.x + high.x) / 2f, low.y, (low.z + high.z) / 2f);
            Contour c = _contour;
            Editor.Do(Text.StepOutline, delegate(StoredObject o)
            {
                new Motion { Move = place - Editor.At(o), Turn = turn * Quaternion.Inverse(Editor.Facing(o)), Around = Editor.At(o) }.Apply(o);
                o.Flipped = false;
                Vector3 at = Editor.At(o);
                Quaternion back = Quaternion.Inverse(Editor.Facing(o));
                Vector3[] stored = (Vector3[])_outlinePoints.Clone();
                for (int i = 0; i < stored.Length; i++)
                    if (c.CornerOf[i] >= 0) stored[i] = Shaper.Stored(asset, back * (d.Places[c.CornerOf[i]] + Vector3.up * _outlineHigh[i] - at), stored[i], Vector3.zero);
                Sizing.Shape(o, asset, stored);
                o.Follows = false;
                PutInMiddle(o, asset);
            });
        }

        /// <summary>
        /// Lets the corners rest on what they were clicked on. A sheet goes up a little, so that what is below does not come through. Beside
        /// another surface or slab a corner gets as high as the corner of that one.
        /// </summary>
        /// <returns>Whether all of them lie on the ground. Then their heights are counted from there, and what is between them follows the ground too.</returns>
        private bool Rest(List<Vector3> corners)
        {
            List<Standing> own = Invited;
            float[] high = new float[corners.Count];
            bool ground = true;
            for (int i = 0; i < high.Length; i++)
            {
                high[i] = corners[i].y + _outlineGap;
                ground &= Mathf.Abs(corners[i].y - Ground.Height(corners[i])) < OverGround;
                if (!Outline.IsJoined(i)) continue;
                // What will be below it begins a little to the inside, and goes on to the corner like that.
                float below = Below(corners, i, 1f, own), over = corners[i].y - below;
                if (_outlineGap > 0f) { if (over > Touches) high[i] = corners[i].y; continue; }
                // Beside a slab of about the same thickness their tops are level.
                float top = Mathf.Max(corners[i].y, Below(corners, i, -1f, own));
                if (Mathf.Abs(top - below - _outlineThick) < _outlineThick * 0.5f) high[i] = top - _outlineThick;
                else if (over < _outlineThick * 1.5f) high[i] = below;
            }
            for (int i = 0; i < high.Length; i++) corners[i] = new Vector3(corners[i].x, ground ? high[i] - Ground.Height(corners[i]) : high[i], corners[i].z);
            return ground;
        }

        /// <summary>How high it is at a corner, on whatever lies to the inside of it or to the outside.</summary>
        /// <param name="side">1 to the inside and -1 to the outside.</param>
        private float Below(List<Vector3> corners, int i, float side, List<Standing> own)
        {
            // It is looked at beside the corner in two places, and goes on to the corner like that.
            return 2f * Below(Contour.Inside(corners, i, 0.2f * side), own) - Below(Contour.Inside(corners, i, 0.4f * side), own);
        }

        /// <summary>How high the first thing is that lies below a place, or a little above it.</summary>
        private float Below(Vector3 place, List<Standing> own) { return place.y + SameHeight - Stop(place + Vector3.up * SameHeight, Vector3.down, true, own); }

        /// <summary>Lets the corners between those that were clicked follow what is below them, which can be a roof. Those that were clicked stay where they are.</summary>
        private void Follow(Contour.Drawn d, bool last)
        {
            Vector3[] p = d.Places;
            Vector3 low = p[0], high = p[0];
            foreach (Vector3 one in p) { low = Vector3.Min(low, one); high = Vector3.Max(high, one); }
            bool everything = p.Length <= MostFollowed || last;
            List<Standing> own = Invited;
            if (everything) Drawing.Narrow((low + high) / 2f, Vector3.down, FarthestSide, (high - low).magnitude / 2f + RoofAbove);
            float[] stop = new float[p.Length];
            for (int i = 0; i < p.Length; i++) stop[i] = d.Clicked[i] ? -p[i].y : Stop(p[i] + Vector3.up * RoofAbove, Vector3.down, everything, own) - p[i].y - RoofAbove - _outlineGap;
            Drawing.Widen();
            Laying.Settle(stop, Array.ConvertAll<Vector3, Vector2>(p, delegate(Vector3 one) { return new Vector2(one.x, one.z); }));
            for (int i = 0; i < p.Length; i++) p[i].y = -stop[i];
        }

        /// <summary>The box around some places in the directions of something that is turned like this.</summary>
        private static void BoxOf(Vector3[] places, Quaternion turn, out Vector3 low, out Vector3 high)
        {
            Quaternion back = Quaternion.Inverse(turn);
            low = high = back * places[0];
            foreach (Vector3 p in places)
            {
                Vector3 own = back * p;
                low = Vector3.Min(low, own);
                high = Vector3.Max(high, own);
            }
        }

        /// <summary>The way something has to face to be as short as possible from its front to its back.</summary>
        private static Quaternion Narrowest(Vector3[] places, Quaternion turn)
        {
            float least = float.MaxValue;
            Quaternion best = turn;
            for (int degrees = 0; degrees < 180; degrees += 2)
            {
                Quaternion now = Quaternion.Euler(0f, degrees, 0f) * turn;
                Vector3 low, high;
                BoxOf(places, now, out low, out high);
                if (high.z - low.z >= least) continue;
                least = high.z - low.z;
                best = now;
            }
            return best;
        }

        /// <summary>Where a corner comes when the player clicks there: at the corner of something else, or on whatever is below the mouse.</summary>
        /// <param name="exact">Only below the mouse.</param>
        /// <param name="steps">The line to it turns in steps, and is a whole number of steps long.</param>
        /// <returns>Null when the mouse is in the sky.</returns>
        internal Vector3? OutlinePlace(Ray line, bool exact, bool steps, out bool corner)
        {
            corner = false;
            List<Standing> own = Invited;
            Vector3 at, near = Vector3.zero, foot;
            if (!Meets(line, own, false, out at)) return null;
            // At a wall it is at the foot of the wall, just before it.
            if (Meets(new Ray(at - Flat(line.direction).normalized * 0.02f + Vector3.up * 0.05f, Vector3.down), own, false, out foot)) at = foot;
            corner = !exact && Corner(line, own, at, CornerNear * _overlay.Scale * _overlay.PerPixel, Editor.IsChosen, delegate(Vector3 p) { return Mathf.Abs(p.y - at.y) < SameHeight; }, MostCorners, out near);
            if (corner) return near;
            IList<Vector3> all = Outline.Clicked;
            if (!steps || all.Count == 0) return at;
            Vector3 from = all[all.Count - 1], way = Flat(at - from);
            if (way.sqrMagnitude < 0.01f) return at;
            float begin = all.Count > 1 ? Around(all[all.Count - 1] - all[all.Count - 2]) : Editor.Facing(_outlined).eulerAngles.y;
            Vector3 along = Quaternion.Euler(0f, begin + Mathf.Round((Around(way) - begin) / LineTurn) * LineTurn, 0f) * Vector3.forward;
            Vector3 to = from + along * (Mathf.Round(Vector3.Dot(way, along) / LineStep) * LineStep);
            return Meets(new Ray(new Vector3(to.x, at.y + RoofAbove, to.z), Vector3.down), own, false, out foot) ? foot : new Vector3(to.x, at.y, to.z);
        }

        /// <summary>The way something goes on the map, in degrees from north.</summary>
        private static float Around(Vector3 way) { return Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg; }

        /// <summary>What a key does while an outline is being drawn.</summary>
        /// <returns>False when it does nothing about that. Then the drawing is finished, unless the key is for the camera.</returns>
        private bool DoOutline(Press p)
        {
            if (Outline == null) return false;
            if (p.Key == KeyCode.Return || p.Key == KeyCode.KeypadEnter) { FinishOutline(); return true; }
            if (p.Key == KeyCode.Backspace) { BackOutline(); return true; }
            return false;
        }
    }
}
