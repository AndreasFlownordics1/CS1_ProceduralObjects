using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>The corners, edges and sides that can be pulled: which of them is at the mouse, and how they look.</summary>
    public sealed partial class Handles
    {
        /// <summary>In units of the interface: how close the mouse has to be to a corner, to one in the middle of a flat side, and to an edge.</summary>
        private const float PointNear = 9f, InnerNear = 5f, EdgeNear = 6f;
        /// <summary>However small a side is on the screen, most of it is neither a corner nor an edge.</summary>
        private const float PartOfSide = 0.2f;
        /// <summary>Corners that are closer together on the screen than this cannot be told apart, so they are taken together.</summary>
        private const float Joined = 4f;
        /// <summary>A side is only taken together with its edge when it is as narrow as this part of the edge.</summary>
        private const float NarrowPart = 0.1f;
        /// <summary>No more than this are looked at, to see whether the thing itself hides them.</summary>
        private const int MostTried = 8;
        /// <summary>Of a shape with more edges or corners than this, only the outline is drawn and what is near the mouse.</summary>
        private const int MostEdges = 400, MostPoints = 60, MostLines = 1200, MostFaces = 2000, MostMarks = 800, Rimmed = 80;
        private const float NearMouse = 70f, PointSize = 3.2f, PointOver = 5f, InnerSize = 2.2f;
        /// <summary>The screen is divided into squares of this size, and very many corners get no more than one mark in each.</summary>
        private const float MarkStep = 7.5f;
        private const int MarksAcross = 512, MarksUp = 256;

        /// <summary>The corners, edges and sides of what is chosen. They are only there while the player pulls at them.</summary>
        public Shaper Shape;
        /// <summary>The one at the mouse, and its number.</summary>
        public Hold PointedHold;
        public int PointedNumber;
        /// <summary>The corner that what is pulled sticks to, or null.</summary>
        public Vector3? Stuck;
        /// <summary>Where the mouse is, in pixels.</summary>
        public Vector2 Mouse;

        private bool HasShape { get { return Shape != null && Shape.IsOn; } }
        /// <summary>Whether there is anything for the arrows, rings and squares to stand at.</summary>
        private bool HasAny { get { return Boxes.Count > 0 || HasShape && Shape.Count > 0; } }
        /// <summary>What is painted on the ground only goes along the ground, and turns around on it.</summary>
        private bool IsOf(int axis) { return !HasShape || !Shape.IsFlat || Page == Page.Turn == (axis == 1); }
        /// <summary>A corner, an edge or a side is pulled by itself. A dot in the middle of it would only be in the way.</summary>
        private bool HasDot { get { return !HasShape || Shape.What == Hold.Nothing; } }

        // Where they are on the screen. That is only found again when the shape or the camera is another than before.
        private int _spotsOf = -1, _spotsFrom = -1;
        private Vector3 _eye;
        private Vector3[] _spots = new Vector3[0];
        private Vector2[] _pixels = new Vector2[0];
        private bool[] _ahead = new bool[0], _turnedTo = new bool[0], _fronts = new bool[0];
        private readonly List<int> _sidesChosen = new List<int>(), _edgesChosen = new List<int>(), _tried = new List<int>();

        private Solid Spots(Overlay o)
        {
            Solid s = Shape.Solid;
            if (_spotsOf == Shape.Version && _spotsFrom == o.Version) return s;
            int n = s.Corners.Length;
            if (_spots.Length < n)
            {
                _spots = new Vector3[n];
                _pixels = new Vector2[n];
                _ahead = new bool[n];
                _turnedTo = new bool[n];
            }
            if (_fronts.Length < s.Sides.Length) _fronts = new bool[s.Sides.Length];
            _eye = Shape.Own(o.Eye);
            for (int i = 0; i < s.Sides.Length; i++) _fronts[i] = s.IsFront(i, _eye);
            for (int i = 0; i < n; i++)
            {
                _spots[i] = Shape.InCity(s.Corners[i]);
                _ahead[i] = o.Depth(_spots[i]) > 0.1f;
                if (_ahead[i]) _pixels[i] = o.At(_spots[i]);
                _turnedTo[i] = false;
                foreach (int side in s.SidesAt[i]) _turnedTo[i] |= _fronts[side];
            }
            if (_spotsOf != Shape.Version)
            {
                _sidesChosen.Clear();
                _edgesChosen.Clear();
                for (int i = 0; Shape.Count > 0 && i < s.Sides.Length; i++) if (Shape.Has(Hold.Side, i)) _sidesChosen.Add(i);
                for (int i = 0; Shape.Count > 0 && i < s.Edges.Length; i++) if (Shape.Has(Hold.Edge, i)) _edgesChosen.Add(i);
            }
            _spotsOf = Shape.Version;
            _spotsFrom = o.Version;
            return s;
        }

        // Finding

        /// <summary>
        /// The corner, edge or side at the mouse. A corner comes before an edge, and an edge before a side. What the thing itself hides cannot be
        /// taken, but what stands before the thing hides nothing, because all of it is drawn over the city.
        /// </summary>
        /// <param name="far">A side that is farther away than this lies behind something else, in meters.</param>
        /// <param name="at">The place in the city where it is held.</param>
        public Hold HoldUnder(Overlay o, Vector2 mouse, Ray line, float far, out int number, out Vector3 at)
        {
            Solid s = Spots(o);
            float away;
            int side = s.Under(Shape.Own(line.origin), Quaternion.Inverse(Shape.Facing) * line.direction, out away);
            if (side != Solid.None && away > far) side = Solid.None;
            float most = side == Solid.None ? float.MaxValue : WideOf(s.Sides[side]) * PartOfSide;
            for (_tried.Clear(); _tried.Count < MostTried; _tried.Add(number))
            {
                number = NearestCorner(o, s, mouse, most, side);
                if (number == Solid.None) break;
                if (s.Hides(_eye, s.Corners[number])) continue;
                at = _spots[number];
                return Together(o, s, ref number);
            }
            for (_tried.Clear(); _tried.Count < MostTried; _tried.Add(number))
            {
                number = NearestEdge(o, s, mouse, Mathf.Min(most, EdgeNear * Unit(o)), line, out at);
                if (number == Solid.None) break;
                if (s.Hides(_eye, Shape.Own(at))) continue;
                int narrow = NarrowSide(o, s, number);
                if (narrow == Solid.None) return Hold.Edge;
                number = narrow;
                return Hold.Side;
            }
            number = side;
            at = side == Solid.None ? Vector3.zero : line.GetPoint(away);
            return side == Solid.None ? Hold.Nothing : Hold.Side;
        }

        /// <summary>The corner closest to the mouse that stays where it is while others are pulled.</summary>
        /// <param name="near">How close it has to be, in pixels. Afterwards it is how close it is.</param>
        public bool Still(Overlay o, Vector2 mouse, ref float near, out Vector3 at)
        {
            Solid s = Spots(o);
            at = Vector3.zero;
            bool found = false;
            for (int i = 0; i < s.Corners.Length; i++)
            {
                if (Shape.Which[i] || !_ahead[i] || !_turnedTo[i]) continue;
                float far = Vector2.Distance(mouse, _pixels[i]);
                if (far >= near) continue;
                near = far;
                at = _spots[i];
                found = true;
            }
            return found;
        }

        /// <summary>How many pixels a side is across, where it is seen the narrowest.</summary>
        private float WideOf(Solid.Side side)
        {
            Vector2 low = new Vector2(float.MaxValue, float.MaxValue), high = -low;
            foreach (int corner in side.Corners)
            {
                // It reaches past the player, so there is room enough.
                if (!_ahead[corner]) return float.MaxValue;
                low = Vector2.Min(low, _pixels[corner]);
                high = Vector2.Max(high, _pixels[corner]);
            }
            return Mathf.Min(high.x - low.x, high.y - low.y);
        }

        private int NearestCorner(Overlay o, Solid s, Vector2 mouse, float most, int side)
        {
            float near = Mathf.Min(most, PointNear * Unit(o)), inner = Mathf.Min(most, InnerNear * Unit(o)), best = float.MaxValue;
            int found = Solid.None;
            for (int i = 0; i < s.Corners.Length; i++)
            {
                if (!_ahead[i] || !_turnedTo[i]) continue;
                float far = Vector2.Distance(mouse, _pixels[i]);
                if (far > (s.IsOnEdge[i] ? near : inner)) continue;
                // Where the player has loosened them, there is one for each side in the same place.
                if (side != Solid.None && Array.IndexOf(s.SidesAt[i], side) >= 0) far -= o.Scale;
                if (far >= best || _tried.Contains(i)) continue;
                best = far;
                found = i;
            }
            return found;
        }

        /// <summary>A corner, or the edge or side that it cannot be told apart from. A thin plate has two corners where the player sees one.</summary>
        private Hold Together(Overlay o, Solid s, ref int number)
        {
            int corner = number;
            float best = 0f;
            foreach (int side in s.SidesAt[corner])
            {
                if (s.Sides[side].Area <= best || !AreJoined(o, s.Sides[side].Corners, corner)) continue;
                best = s.Sides[side].Area;
                number = side;
            }
            if (best > 0f) return Hold.Side;
            for (int i = 0; i < s.Edges.Length; i++)
            {
                int[] c = s.Edges[i].Corners;
                if (Array.IndexOf(c, corner) < 0 || !AreJoined(o, c, corner)) continue;
                float length = Vector3.Distance(s.Corners[c[0]], s.Corners[c[c.Length - 1]]);
                if (length <= best) continue;
                best = length;
                number = i;
            }
            return best > 0f ? Hold.Edge : Hold.Corner;
        }

        private bool AreJoined(Overlay o, int[] corners, int with)
        {
            foreach (int corner in corners) if (!_ahead[corner] || Vector2.Distance(_pixels[corner], _pixels[with]) > Joined * o.Scale) return false;
            return true;
        }

        private int NearestEdge(Overlay o, Solid s, Vector2 mouse, float near, Ray line, out Vector3 at)
        {
            int found = Solid.None, from = 0, to = 0;
            for (int i = 0; i < s.Edges.Length; i++)
            {
                Solid.Edge e = s.Edges[i];
                if (!_fronts[e.One] && (e.Other == Solid.None || !_fronts[e.Other]) || _tried.Contains(i)) continue;
                for (int k = 1; k < e.Corners.Length; k++)
                {
                    Vector2 a, b;
                    if (!Piece(o, e.Corners[k - 1], e.Corners[k], out a, out b)) continue;
                    float far = ToLine(mouse, a, b);
                    if (far >= near) continue;
                    near = far;
                    found = i;
                    from = e.Corners[k - 1];
                    to = e.Corners[k];
                }
            }
            at = found == Solid.None ? Vector3.zero : Closest(line, _spots[from], _spots[to]);
            return found;
        }

        /// <summary>The line between two corners in pixels, or the part of it that is in front of the player.</summary>
        private bool Piece(Overlay o, int a, int b, out Vector2 from, out Vector2 to)
        {
            from = _pixels[a];
            to = _pixels[b];
            return _ahead[a] && _ahead[b] || o.Sees(_spots[a], _spots[b], out from, out to);
        }

        /// <summary>The place between two others that is closest to a line.</summary>
        private static Vector3 Closest(Ray line, Vector3 a, Vector3 b)
        {
            Vector3 way = b - a, from = a - line.origin;
            float along = Vector3.Dot(way, line.direction), off = way.sqrMagnitude - along * along;
            return off < 1e-8f ? a : a + way * Mathf.Clamp01((along * Vector3.Dot(line.direction, from) - Vector3.Dot(way, from)) / off);
        }

        /// <summary>The narrow side beside an edge, when nobody can see that it is not a line: the rim of a plate. Pulled, it makes the plate wider.</summary>
        private int NarrowSide(Overlay o, Solid s, int edge)
        {
            Solid.Edge e = s.Edges[edge];
            int first = e.Corners[0], last = e.Corners[e.Corners.Length - 1];
            if (!_ahead[first] || !_ahead[last]) return Solid.None;
            Vector3 way = s.Corners[last] - s.Corners[first];
            float most = way.magnitude * NarrowPart;
            way.Normalize();
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? e.One : e.Other;
                bool narrow = side != Solid.None;
                if (narrow) foreach (int c in s.Sides[side].Corners)
                    if (!_ahead[c] || ToLine(_pixels[c], _pixels[first], _pixels[last]) > Joined * o.Scale || Vector3.Cross(way, s.Corners[c] - s.Corners[first]).magnitude > most) { narrow = false; break; }
                if (narrow) return side;
            }
            return Solid.None;
        }

        // Drawing

        private void DrawShape(Overlay o)
        {
            Solid s = Spots(o);
            foreach (int side in _sidesChosen) DrawSide(o, s, side, UiKit.Accent, 60);
            if (IsPointed(Hold.Side, s.Sides.Length)) DrawSide(o, s, PointedNumber, Over, 75);
            bool all = s.Edges.Length <= MostEdges, rim = s.Edges.Length <= Rimmed;
            int left = MostLines;
            // Of very many, those near the mouse come first, and then the outline.
            for (int turn = all ? 1 : 0; turn < 2; turn++)
                for (int i = 0; i < s.Edges.Length && left > 0; i++)
                {
                    Solid.Edge e = s.Edges[i];
                    bool one = _fronts[e.One], other = e.Other != Solid.None && _fronts[e.Other];
                    if (!all && (!one && !other || turn == 1 && one == other || IsNear(o, e) != (turn == 0))) continue;
                    left -= DrawEdge(o, e, BoxWide, UiKit.Light, one || other ? (byte)200 : (byte)60, rim && (one || other));
                }
            foreach (int i in _edgesChosen)
            {
                if (left <= 0) break;
                left -= DrawEdge(o, s.Edges[i], Wide, UiKit.Accent, 235, rim);
            }
            if (IsPointed(Hold.Edge, s.Edges.Length)) DrawEdge(o, s.Edges[PointedNumber], Wide, Over, 255, true);
            if (IsPointed(Hold.Side, s.Sides.Length)) foreach (Solid.Edge e in s.Edges) if (e.One == PointedNumber || e.Other == PointedNumber) DrawEdge(o, e, Wide, Over, 255, rim);
            DrawPoints(o, s);
            DrawStuck(o);
        }

        private bool IsPointed(Hold what, int many) { return PointedHold == what && PointedNumber < many; }

        private bool IsNear(Overlay o, Solid.Edge e)
        {
            int a = e.Corners[0], b = e.Corners[e.Corners.Length - 1];
            return _ahead[a] && _ahead[b] && ToLine(Mouse, _pixels[a], _pixels[b]) < NearMouse * o.Scale;
        }

        private void DrawSide(Overlay o, Solid s, int side, Color32 color, byte alpha)
        {
            int[] triangles = s.Sides[side].Triangles;
            if (triangles.Length > MostFaces) return;
            color.a = _fronts[side] ? alpha : (byte)(alpha / 3);
            foreach (int t in triangles) o.Face(_spots[s.CornerOf[s.Triangles[t * 3]]], _spots[s.CornerOf[s.Triangles[t * 3 + 1]]], _spots[s.CornerOf[s.Triangles[t * 3 + 2]]], color);
        }

        /// <returns>How many lines it was.</returns>
        private int DrawEdge(Overlay o, Solid.Edge e, float wide, Color32 color, byte alpha, bool rim)
        {
            color.a = alpha;
            for (int k = 1; k < e.Corners.Length; k++)
            {
                Vector2 a, b;
                if (Piece(o, e.Corners[k - 1], e.Corners[k], out a, out b)) o.Line(a, b, wide, color, rim);
            }
            return e.Corners.Length - 1;
        }

        private void DrawPoints(Overlay o, Solid s)
        {
            int over = IsPointed(Hold.Corner, s.Corners.Length) ? PointedNumber : Solid.None;
            if (s.Corners.Length > MostPoints) DrawMany(o, s);
            else for (int i = 0; i < s.Corners.Length; i++) if (i != over && (_turnedTo[i] || Shape.Which[i])) DrawPoint(o, s, i, Shape.Which[i] ? UiKit.Accent : UiKit.Light, s.IsOnEdge[i] ? PointSize : InnerSize);
            if (over != Solid.None) DrawPoint(o, s, over, Over, PointOver);
        }

        private void DrawPoint(Overlay o, Solid s, int corner, Color32 color, float size)
        {
            if (!_ahead[corner]) return;
            if (!_turnedTo[corner]) color.a = 130;
            Corners(_pixels[corner], size * Unit(o));
            o.Fill(_four, color, true);
        }

        /// <summary>Of many corners, those that are chosen get a mark, and those near the mouse.</summary>
        private void DrawMany(Overlay o, Solid s)
        {
            if (_marked == null) _marked = new ushort[MarksAcross * MarksUp];
            if (++_picture == 0)
            {
                System.Array.Clear(_marked, 0, _marked.Length);
                _picture = 1;
            }
            float near = NearMouse * o.Scale;
            int left = MostMarks;
            for (int turn = 0; turn < 2; turn++)
            {
                // The chosen ones come first.
                bool chosen = turn == 0;
                if (chosen && Shape.Count == 0) continue;
                Color32 color = chosen ? UiKit.Accent : UiKit.Light, weak = color;
                weak.a = 130;
                Color ink = Overlay.Ink(color), rim = Overlay.RimInk(color), weakInk = Overlay.Ink(weak), weakRim = Overlay.RimInk(weak);
                for (int i = 0; i < s.Corners.Length && left > 0; i++)
                {
                    if (!_ahead[i] || Shape.Which[i] != chosen || !chosen && (!_turnedTo[i] || (_pixels[i] - Mouse).sqrMagnitude >= near * near) || IsMarked(_pixels[i], MarkStep * o.Scale)) continue;
                    o.Mark(_pixels[i], (s.IsOnEdge[i] ? PointSize : InnerSize) * Unit(o), _turnedTo[i] ? ink : weakInk, _turnedTo[i] ? rim : weakRim);
                    left--;
                }
            }
        }

        // The number of the picture in which each square of the screen last got a mark.
        private ushort[] _marked;
        private ushort _picture;

        /// <summary>Whether there is a mark at a place already. Another one on top of it would only take time. Beside the screen there is no need for any.</summary>
        private bool IsMarked(Vector2 at, float step)
        {
            if (at.x < 0f || at.y < 0f) return true;
            int x = (int)(at.x / step), y = (int)(at.y / step);
            if (x >= MarksAcross || y >= MarksUp) return true;
            int square = y * MarksAcross + x;
            if (_marked[square] == _picture) return true;
            _marked[square] = _picture;
            return false;
        }

        /// <summary>The sign for a corner, as the ruler has it.</summary>
        private void DrawStuck(Overlay o)
        {
            if (Stuck == null || o.Depth(Stuck.Value) <= 0f) return;
            Corners(o.At(Stuck.Value), CornerSize * Unit(o));
            for (int i = 0; i < 4; i++) o.Line(_four[i], _four[(i + 1) % 4], Wide, Over, true);
        }
    }
}
