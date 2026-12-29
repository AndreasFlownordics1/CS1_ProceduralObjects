using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>What the player is doing with the chosen objects. It is a page of the panel, and it decides what can be dragged in the city.</summary>
    public enum Page
    {
        Move, Turn, Size, Picture, Color, Text, More,
        /// <summary>What is chosen, and how to choose more or less of it. It is behind the card, and not among the tools.</summary>
        Chosen
    }

    /// <summary>
    /// What the player can take hold of in the city: arrows to move, rings to turn and squares to pull a side. They are as large on the screen
    /// wherever the object is. This is where they are and how they look; what a drag does is up to <see cref="Hand"/>.
    /// </summary>
    public sealed partial class Handles
    {
        /// <summary>The box around a thing steps back while a text on it is chosen.</summary>
        private const byte AroundField = 90;
        /// <summary>The dot in the middle of the arrows moves everything along the ground. A small thing is hidden behind its arrows, and there may be nothing at all in the middle of many.</summary>
        public const int None = -1, Dot = 100;
        /// <summary>Where a color begins, and the one after it where it ends.</summary>
        public const int End = 110;
        /// <summary>An end of the way of something that moves by itself, and the one after it the other end.</summary>
        public const int Stop = 120;
        /// <summary>A corner, an edge or a side is held itself. None of the handles can be seen meanwhile.</summary>
        public const int Itself = 130;
        /// <summary>The same colors as the dots beside the sliders: along x, y and z.</summary>
        public static readonly Color32[] Colors = { new Color32(232, 98, 86, 255), new Color32(132, 200, 100, 255), new Color32(92, 152, 240, 255) };
        private static readonly Color32 Over = new Color32(255, 232, 170, 255);
        /// <summary>In units of the interface.</summary>
        private const float ArrowLong = 92f, ArrowStart = 16f, HeadLong = 17f, HeadWide = 6.5f, RingWide = 86f, Square = 6f, Wide = 2.6f, BoxWide = 1.5f, Near = 10f, DotSize = 5.5f, DotNear = 11f, EndSize = 9f, PlaceSize = 4f, CornerSize = 7f;
        private const int RingParts = 72;
        /// <summary>With more than this only one box around everything is drawn.</summary>
        private const int MostBoxes = 150;
        /// <summary>The corners of a box are counted like those of the cube: 1 for x, 2 for y and 4 for z.</summary>
        private static readonly int[] Edges = { 0, 1, 2, 3, 4, 5, 6, 7, 0, 2, 1, 3, 4, 6, 5, 7, 0, 4, 1, 5, 2, 6, 3, 7 };

        /// <summary>A box that can stand any way it likes.</summary>
        public struct Box
        {
            public Vector3 Middle, Half;
            public Quaternion Turn;
            /// <summary>How much higher its corners are at the bottom and at the top, when the ground shapes what is in it. Counted 1 for x and 2 for z, in meters.</summary>
            public Vector4 Low, High;

            public Vector3 Corner(int i) { return Middle + Turn * new Vector3((i & 1) != 0 ? Half.x : -Half.x, (i & 2) != 0 ? Half.y : -Half.y, (i & 4) != 0 ? Half.z : -Half.z) + Vector3.up * Rise(i); }

            /// <summary>The middle of a side: 0 and 1 in x, 2 and 3 in y, 4 and 5 in z, the second one in the direction of the axis.</summary>
            public Vector3 Side(int i)
            {
                float rise = 0f;
                for (int k = 0; k < 8; k++) if ((k >> i / 2 & 1) == i % 2) rise += Rise(k) / 4f;
                return Middle + Turn * (Way(i / 2) * (Half[i / 2] * (i % 2 == 0 ? -1f : 1f))) + Vector3.up * rise;
            }

            private float Rise(int corner)
            {
                int i = (corner & 1) + ((corner & 4) >> 1);
                return (corner & 2) == 0 ? Low[i] : High[i];
            }
        }

        public static Vector3 Way(int axis) { return axis == 0 ? Vector3.right : axis == 1 ? Vector3.up : Vector3.forward; }

        /// <summary>What can be done with the handles now.</summary>
        public Page Page;
        /// <summary>The boxes of everything that is chosen, and the one around all of it.</summary>
        public readonly List<Box> Boxes = new List<Box>();
        public Box All;
        /// <summary>What the arrows and rings are drawn around, and what everything is turned around.</summary>
        public Vector3 Pivot;
        /// <summary>The directions of the arrows and rings.</summary>
        public Quaternion Axes = Quaternion.identity;
        /// <summary>The handle the mouse is at, and the one that is held.</summary>
        public int Hovered = None, Held = None;
        /// <summary>The boxes of what the mouse points at.</summary>
        public readonly List<Box> Pointed = new List<Box>();
        /// <summary>The frame the player draws around what is to be chosen, in pixels, or null.</summary>
        public Rect? Frame;
        /// <summary>How large and how strong the player wants them, where 1 is the usual.</summary>
        public float Size = 1f, Strength = 1f;
        /// <summary>A side can only be pulled when the shape can be changed.</summary>
        public bool CanSize;
        /// <summary>The two places a color goes between, and the color at each. Null when there is only one color.</summary>
        public Vector3[] Ends;
        public Color32[] EndColors;
        /// <summary>The one of them the sliders are for.</summary>
        public int EndNow;
        /// <summary>The two ends of the way of something that moves by itself, or the one place on the line it turns around. Null when the player is not choosing that.</summary>
        public Vector3[] Stops;
        /// <summary>The one that the arrows are at.</summary>
        public int StopNow;
        /// <summary>The boxes of everything at each end.</summary>
        public readonly List<Box>[] Ghosts = { new List<Box>(), new List<Box>() };
        /// <summary>The direction of the line it turns around, and from there to what is farthest away from it.</summary>
        public Vector3 Axle, Rim;
        /// <summary>How far it turns, in degrees, and how far it reaches along the line, in meters.</summary>
        public float Sweep, AxleLong;
        /// <summary>How far the ring that is held has been turned, in degrees, and where that began.</summary>
        public float Turned;
        public Vector3 TurnedFrom;
        /// <summary>What the player measures with, or null.</summary>
        public Ruler Ruler;
        /// <summary>The outline the player draws, or null.</summary>
        public Outline Outline;

        private readonly Vector2[] _four = new Vector2[4], _head = new Vector2[3], _round = new Vector2[16];

        private bool Has(Page page) { return Page == page && HasAny; }
        private bool HasEnds { get { return Has(Page.Color) && Ends != null; } }
        private bool HasStops { get { return Stops != null && Boxes.Count > 0; } }

        // Finding

        /// <summary>The handle that is closest to a pixel, or <see cref="None"/>.</summary>
        public int Under(Overlay o, Vector2 mouse)
        {
            float best = Near * o.Scale;
            int found = None;
            if (HasEnds)
                // The last one is drawn on top.
                for (int i = 1; i >= 0; i--) if (o.Depth(Ends[i]) > 0f && Vector2.Distance(mouse, o.At(Ends[i])) < (EndSize + 3f) * Unit(o)) return End + i;
            if (!HasAny || o.Depth(Pivot) <= 0f) return None;
            if (Has(Page.Move) || HasStops)
            {
                if (HasDot && Vector2.Distance(mouse, o.At(Pivot)) < DotNear * Unit(o)) return Dot;
                for (int i = 0; HasStops && i < Stops.Length; i++) if (i != StopNow && o.Depth(Stops[i]) > 0f && Vector2.Distance(mouse, o.At(Stops[i])) < DotNear * Unit(o)) return Stop + i;
                for (int i = 0; i < 3; i++)
                {
                    Vector2 from, to;
                    if (IsOf(i) && Arrow(o, i, out from, out to)) Closer(ToLine(mouse, from, to), i, ref best, ref found);
                }
            }
            else if (Has(Page.Turn))
                for (int i = 0; i < 3; i++)
                {
                    if (!IsOf(i)) continue;
                    float near = float.MaxValue;
                    Vector2 last = Vector2.zero;
                    bool had = false;
                    for (int k = 0; k <= RingParts; k++)
                    {
                        Vector3 p = Ring(o, i, k);
                        bool front = IsFront(o, p);
                        Vector2 at = o.At(p);
                        if (front && had) near = Mathf.Min(near, ToLine(mouse, last, at));
                        last = at;
                        had = front;
                    }
                    Closer(near, i, ref best, ref found);
                }
            else if (Has(Page.Size) && CanSize)
                for (int i = 0; i < 6; i++)
                {
                    Vector3 p = All.Side(i);
                    if (o.Depth(p) > 0f && IsApart(o, i)) Closer(Mathf.Max(0f, Vector2.Distance(mouse, o.At(p)) - Square * Unit(o)), i, ref best, ref found);
                }
            return found;
        }

        private static void Closer(float distance, int i, ref float best, ref int found)
        {
            if (distance >= best) return;
            best = distance;
            found = i;
        }

        private static float ToLine(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 way = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, way) / Mathf.Max(1e-6f, way.sqrMagnitude));
            return Vector2.Distance(p, a + way * t);
        }

        // Places

        /// <summary>How large a ring is in the city, in meters.</summary>
        public float RingSize(Overlay o) { return RingWide * Meters(o); }

        /// <summary>How many pixels a unit is. It is a unit of the interface when the player has not chosen other handles.</summary>
        private float Unit(Overlay o) { return o.Scale * Size; }

        /// <summary>How many meters a unit is, where the handles are.</summary>
        private float Meters(Overlay o) { return Mathf.Max(0.1f, o.Depth(Pivot)) * o.PerPixel * Unit(o); }

        /// <returns>False when it points at the camera, because then it cannot be pulled.</returns>
        private bool Arrow(Overlay o, int i, out Vector2 from, out Vector2 to)
        {
            float m = Meters(o);
            Vector3 way = Axes * Way(i);
            from = to = Vector2.zero;
            Vector3 a = Pivot + way * (ArrowStart * m), b = Pivot + way * (ArrowLong * m);
            if (o.Depth(a) <= 0f || o.Depth(b) <= 0f) return false;
            from = o.At(a);
            to = o.At(b);
            return Vector2.Distance(from, to) > 14f * Unit(o);
        }

        private Vector3 Ring(Overlay o, int axis, int part)
        {
            float angle = part * 2f * Mathf.PI / RingParts;
            Vector3 a = Axes * Way((axis + 1) % 3), b = Axes * Way((axis + 2) % 3);
            return Pivot + (a * Mathf.Cos(angle) + b * Mathf.Sin(angle)) * (RingWide * Meters(o));
        }

        /// <summary>The far half of a ring is drawn weaker, and cannot be taken.</summary>
        private bool IsFront(Overlay o, Vector3 p) { return o.Depth(p) <= o.Depth(Pivot) + 0.02f * RingWide * Meters(o); }

        /// <summary>Two squares on top of each other are of no use.</summary>
        private bool IsApart(Overlay o, int side) { return Vector2.Distance(o.At(All.Side(side)), o.At(All.Side(side ^ 1))) > 2.5f * Square * Unit(o); }

        // Drawing

        public void Paint(Overlay o)
        {
            // Everything else would be in the way.
            if (Outline != null) { DrawOutline(o); return; }
            if (Ruler != null) DrawRuler(o);
            for (int i = 0; i < Pointed.Count && i < MostBoxes; i++) Draw(o, Pointed[i], UiKit.Light, 170);
            if (HasShape) DrawShape(o);
            if (Frame.HasValue) DrawFrame(o, Frame.Value);
            if (!HasAny) return;
            if (HasStops && Ghosts[0].Count > 0) DrawGhosts(o);
            else if (Boxes.Count <= MostBoxes) foreach (Box b in Boxes) Draw(o, b, UiKit.Accent, Field ? AroundField : (byte)235);
            else Draw(o, All, UiKit.Accent, Field ? AroundField : (byte)235);
            DrawFields(o);
            if (HasEnds) DrawEnds(o);
            if (HasStops) DrawWay(o);
            if (o.Depth(Pivot) <= 0f) return;
            if (Has(Page.Move) || HasStops)
            {
                for (int i = 0; i < 3; i++) if (IsOf(i)) DrawArrow(o, i);
                if (HasDot) DrawDot(o);
            }
            else if (Has(Page.Turn)) { for (int i = 0; i < 3; i++) if (IsOf(i)) DrawRing(o, i); }
            else if (Has(Page.Size) && CanSize) for (int i = 0; i < 6; i++) DrawSquare(o, i);
        }

        /// <summary>The one that is held stays, and the others make room.</summary>
        private bool Gone(int i) { return Held != None && Held != i; }
        private Color32 Ink(int i, Color32 color)
        {
            if (Held == i || Held == None && Hovered == i) return Over;
            color.a = (byte)(255f * Strength);
            return color;
        }

        private static void Draw(Overlay o, Box b, Color32 color, byte alpha)
        {
            color.a = alpha;
            for (int i = 0; i < Edges.Length; i += 2) o.Line(b.Corner(Edges[i]), b.Corner(Edges[i + 1]), BoxWide, color, true);
        }

        /// <summary>The lines that measure, a dot at each place, and where the next click goes. A square there is the sign for a corner.</summary>
        private void DrawRuler(Overlay o)
        {
            List<Vector3> p = Ruler.Places;
            for (int i = 1; i < p.Count; i++) o.Line(p[i - 1], p[i], Wide, i == p.Count - 1 && Ruler.IsDrawing ? UiKit.Light : UiKit.Accent, true);
            for (int i = 0; i < (Ruler.IsDrawing ? p.Count - 1 : p.Count); i++) if (o.Depth(p[i]) > 0f) DrawRound(o, p[i], PlaceSize, UiKit.Accent, true);
            if (Ruler.Mouse != null) DrawMouse(o, Ruler.Mouse.Value, Ruler.IsCorner);
        }

        /// <summary>Where the next click goes. There is a square around the corner of something.</summary>
        private void DrawMouse(Overlay o, Vector3 at, bool corner)
        {
            if (o.Depth(at) <= 0f) return;
            if (!corner) { DrawRound(o, at, PlaceSize, UiKit.Light, true); return; }
            Corners(o.At(at), CornerSize * Unit(o));
            for (int i = 0; i < 4; i++) o.Line(_four[i], _four[(i + 1) % 4], Wide, Over, true);
        }

        private void DrawOutline(Overlay o)
        {
            IList<Vector3> p = Outline.Clicked;
            Vector3? mouse = Outline.Closes ? null : Outline.Mouse;
            for (int i = 1; i < p.Count; i++) o.Line(p[i - 1], p[i], Wide, UiKit.Accent, true);
            if (p.Count > 0 && mouse != null) o.Line(p[p.Count - 1], mouse.Value, Wide, UiKit.Light, true);
            // The last line goes back to the first corner, and is not there yet.
            if (p.Count > 1) o.Line(mouse ?? p[p.Count - 1], p[0], BoxWide, Outline.Closes ? UiKit.Accent : UiKit.Soft, true);
            for (int i = p.Count - 1; i >= 0; i--) if (o.Depth(p[i]) > 0f) DrawRound(o, p[i], i == 0 && Outline.Closes ? EndSize : PlaceSize, i == 0 && Outline.Closes ? Over : (Color32)UiKit.Accent, true);
            if (mouse != null) DrawMouse(o, mouse.Value, Outline.IsCorner);
        }

        private void DrawFrame(Overlay o, Rect r)
        {
            _four[0] = new Vector2(r.xMin, r.yMin);
            _four[1] = new Vector2(r.xMax, r.yMin);
            _four[2] = new Vector2(r.xMax, r.yMax);
            _four[3] = new Vector2(r.xMin, r.yMax);
            Color32 inside = UiKit.Accent;
            inside.a = 28;
            if (r.width > 1f && r.height > 1f) o.Fill(_four, inside, false);
            for (int i = 0; i < 4; i++) o.Line(_four[i], _four[(i + 1) % 4], BoxWide, UiKit.Accent, true);
        }

        private void DrawArrow(Overlay o, int i)
        {
            Vector2 from, to;
            if (Gone(i) || !Arrow(o, i, out from, out to)) return;
            Color32 color = Ink(i, Colors[i]);
            Vector2 way = (to - from).normalized, side = new Vector2(-way.y, way.x), neck = to - way * (HeadLong * Unit(o));
            // The line goes a little into the head, so there is no gap between them.
            o.Line(from, neck + way * (2f * Unit(o)), Wide, color, true);
            _head[0] = to;
            _head[1] = neck + side * (HeadWide * Unit(o));
            _head[2] = neck - side * (HeadWide * Unit(o));
            o.Fill(_head, color, true);
        }

        private void DrawDot(Overlay o)
        {
            if (!Gone(Dot)) DrawRound(o, Pivot, DotSize, Ink(Dot, UiKit.Light), true);
        }

        private void DrawRound(Overlay o, Vector3 place, float size, Color32 color, bool edge)
        {
            Vector2 at = o.At(place);
            for (int i = 0; i < _round.Length; i++)
            {
                float angle = i * 2f * Mathf.PI / _round.Length;
                _round[i] = at + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (size * Unit(o));
            }
            o.Fill(_round, color, edge);
        }

        /// <summary>A line from one to the other, and at each end a dot with the color that is there.</summary>
        private void DrawEnds(Overlay o)
        {
            o.Line(Ends[0], Ends[1], Wide, UiKit.Light, true);
            for (int i = 0; i < 2; i++)
            {
                if (o.Depth(Ends[i]) <= 0f) continue;
                DrawRound(o, Ends[i], EndSize, Held == End + i || Held == None && Hovered == End + i ? Over : i == EndNow ? UiKit.Accent : UiKit.Light, true);
                DrawRound(o, Ends[i], EndSize - 2.5f, EndColors[i], false);
            }
        }

        /// <summary>Everything where it begins and where it ends. The end with the arrows is the stronger one.</summary>
        private void DrawGhosts(Overlay o)
        {
            foreach (Box b in Ghosts[1 - StopNow]) Draw(o, b, UiKit.Light, 120);
            foreach (Box b in Ghosts[StopNow]) Draw(o, b, UiKit.Accent, 235);
        }

        /// <summary>The way something goes, or the line it turns around with the circle its edge goes along.</summary>
        private void DrawWay(Overlay o)
        {
            if (Stops.Length == 2)
            {
                Vector3 other = Stops[1 - StopNow];
                int i = Stop + 1 - StopNow;
                o.Line(Stops[0], Stops[1], Wide, UiKit.Light, true);
                if (o.Depth(other) > 0f && !Gone(i)) DrawRound(o, other, DotSize, Ink(i, UiKit.Light), true);
                return;
            }
            float more = AxleLong + ArrowStart * Meters(o);
            o.Line(Pivot - Axle * more, Pivot + Axle * more, Wide, UiKit.Light, true);
            Vector3 last = Pivot + Rim;
            if (Mathf.Abs(Sweep) < 360f) o.Line(Pivot, last, BoxWide, UiKit.Light, true);
            for (int k = 1; k <= RingParts; k++)
            {
                Vector3 p = Pivot + Movement.About(Axle, Sweep * k / RingParts) * Rim;
                o.Line(last, p, BoxWide, UiKit.Light, true);
                last = p;
            }
            if (Mathf.Abs(Sweep) < 360f) o.Line(Pivot, last, BoxWide, UiKit.Light, true);
        }

        private void DrawRing(Overlay o, int i)
        {
            if (Gone(i)) return;
            Color32 color = Ink(i, Colors[i]), weak = color;
            weak.a = (byte)(70f * Strength);
            // First the far half, or its rim would lie over the near one.
            for (int pass = 0; pass < 2; pass++)
                for (int k = 1; k <= RingParts; k++)
                {
                    Vector3 p = Ring(o, i, k), before = Ring(o, i, k - 1);
                    bool front = IsFront(o, (p + before) / 2f) || Held == i;
                    if (front == (pass == 1)) o.Line(before, p, front ? Wide : BoxWide, front ? color : weak, front);
                }
            if (Held != i) return;
            o.Line(Pivot, TurnedFrom, BoxWide, weak, true);
            o.Line(Pivot, Pivot + Quaternion.AngleAxis(Turned, Axes * Way(i)) * (TurnedFrom - Pivot), BoxWide, color, true);
        }

        private void DrawSquare(Overlay o, int i)
        {
            Vector3 p = All.Side(i);
            if (Gone(i) || o.Depth(p) <= 0f || !IsApart(o, i)) return;
            Corners(o.At(p), Square * Unit(o));
            o.Fill(_four, Ink(i, Colors[i / 2]), true);
        }

        /// <summary>The corners of a square around a pixel.</summary>
        private void Corners(Vector2 at, float half)
        {
            _four[0] = at + new Vector2(-half, -half);
            _four[1] = at + new Vector2(half, -half);
            _four[2] = at + new Vector2(half, half);
            _four[3] = at + new Vector2(-half, half);
        }
    }
}
