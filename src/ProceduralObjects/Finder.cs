using System;
using System.Collections.Generic;
using ColossalFramework;
using ColossalFramework.Math;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>
    /// Finds the prop or building of the game that the player points at. The game itself takes a prop for something round, so a painting on the
    /// ground hides everything that stands on it. Here the shape of the prop counts. A small thing is also meant when the mouse is just beside
    /// it, and of all that lies flat on the ground the smallest is meant.
    /// </summary>
    public sealed partial class Finder
    {
        /// <summary>The game keeps its props in a map with this many squares in each direction, and each is so wide in meters.</summary>
        private const int Squares = 270;
        private const float Side = 64f;
        /// <summary>A prop is only found when it is no farther from the mouse than this, in meters. The largest paintings are 64 m wide.</summary>
        private const float Widest = 46f;
        /// <summary>What is lower than this lies flat on the ground, in meters.</summary>
        private const float Low = 0.3f;
        /// <summary>A thing that reaches no farther from its middle than this is small, in meters.</summary>
        private const float Small = 3f;
        /// <summary>
        /// A thing of the game has to be this much nearer than an object of ours, in meters. Where a building begins is not known exactly, and the
        /// ground is a little uneven.
        /// </summary>
        private const float NearerProp = 0.1f, NearerBuilding = 1f, AtGround = 1f;
        /// <summary>A prop that stands this close to a building is in front of it, in meters.</summary>
        private const float AtBuilding = 0.5f;
        private const ushort Seen = (ushort)PropInstance.Flags.Created, Unseen = (ushort)(PropInstance.Flags.Deleted | PropInstance.Flags.Hidden | PropInstance.Flags.Blocked);

        /// <summary>The nearest of its kind so far.</summary>
        private struct Best
        {
            public ushort Number;
            public float At, Reach;

            public void Try(ushort number, float at, float reach)
            {
                // A small thing that lies on a large one is the one that is meant.
                if (Number != 0 && (at > At + Drawing.Together || at > At - Drawing.Together && reach >= Reach)) return;
                Number = number;
                At = at;
                Reach = reach;
            }
        }

        /// <summary>What a prop looks like, in its own directions.</summary>
        private sealed class Shape
        {
            public Bounds Box;
            public Form Form;
            public bool TakesPaint;
            /// <summary>How far from its place it reaches, in meters. Only known for buildings.</summary>
            public float Reach;
        }

        /// <summary>
        /// A ball that the whole prop is inside, in meters: how high its middle is, and how far it reaches from there. On a hill a fence goes up and
        /// down with the ground, and then it is inside the last one.
        /// </summary>
        private struct Ball { public float Up, Reach, OnHill; }

        /// <summary>How much farther something can reach on a hill, for a slope of a little more than 45 degrees.</summary>
        private const float Steep = 1.5f;

        /// <summary>The shape of something that goes up and down with the ground, where it stands.</summary>
        private sealed class OnHill
        {
            public Form Of;
            public Vector3 At;
            public Quaternion Turn;
            public float Scale;
            public Shape Shape;
        }

        /// <summary>By their numbers: props from 0, the rough shapes of buildings from the first of these and the fine ones from the second.</summary>
        private readonly Dictionary<int, OnHill> _onHill = new Dictionary<int, OnHill>();
        private const int Rough = 0x10000, Fine = 0x20000, MostOnHill = 300;

        private readonly ICatalog _catalog;
        /// <summary>Asked once for each city, because the mouse needs it in every frame.</summary>
        private readonly bool _hasProps = Standing.HasProps;
        private readonly Dictionary<PropInfo, Shape> _shapes = new Dictionary<PropInfo, Shape>();
        /// <summary>By the number that the game has given the kind of prop, because every prop near the line asks for it in every frame.</summary>
        private Ball[] _balls = new Ball[0];
        private Vector3 _from, _way;
        private float _end;
        private Best _solid, _beside, _flat;

        public Finder(ICatalog catalog) { _catalog = catalog; }

        /// <summary>Lets go of what is only needed while the player points at things.</summary>
        public void Rest()
        {
            _shapes.Clear();
            _balls = new Ball[0];
            _houses.Clear();
            _onHill.Clear();
        }

        /// <summary>The prop or building of the game that the player points at, or null.</summary>
        /// <param name="far">Where the line ends, in meters: on the ground or on an object of ours. Afterwards it is how far away the thing is.</param>
        /// <param name="ours">How far the object of ours reaches from its middle, or 0 when the line ends on the ground.</param>
        public Standing Under(Ray line, ref float far, float ours, bool props, bool buildings)
        {
            _from = line.origin;
            _way = line.direction;
            _end = far;
            _solid = _beside = _flat = new Best();
            _dragged = _source = null;
            _painted = false;
            if (props && _hasProps) LookAtProps();
            float inFront = far + (ours > 0f ? -NearerProp : AtGround);
            Best prop = _solid.Number != 0 && _solid.At < inFront ? _solid : _beside.Number != 0 && (ours == 0f || _beside.Reach < ours) ? _beside : new Best();

            float away = far + (ours > 0f ? -NearerBuilding : AtGround);
            ushort building = buildings && Singleton<BuildingManager>.exists ? House(line, ref away) : (ushort)0;

            if (prop.Number != 0 && building != 0 && prop.At > away + AtBuilding) prop = new Best();
            // The player can also point at the grass around a building, but not at a painting that is hidden by its walls.
            bool grass = building == 0 || away > far - AtGround;
            if (prop.Number == 0 && _flat.Number != 0 && grass && (ours == 0f || _flat.Reach < ours)) prop = _flat;
            if (prop.Number != 0)
            {
                far = prop.At;
                return Standing.Prop(prop.Number);
            }
            Standing found = building == 0 ? null : Standing.Whole(building);
            if (found != null) far = away;
            return found;
        }

        private static int SquareOf(float meters) { return Mathf.Clamp(Mathf.FloorToInt(meters / Side) + Squares / 2, 0, Squares - 1); }

        private static bool Has(IList<Standing> some, ushort number, bool building)
        {
            if (some != null) for (int i = 0; i < some.Count; i++) if (some[i].Is(number, building)) return true;
            return false;
        }

        private void LookAtProps()
        {
            PropManager all = Singleton<PropManager>.instance;
            PropInstance[] props = all.m_props.m_buffer;
            ushort[] squares = all.m_propGrid;
            Along(Widest, delegate(int square)
            {
                // The simulation can change the list while it is read.
                int count = 0;
                for (ushort p = squares[square]; p != 0 && ++count < 65536; p = props[p].m_nextGridProp) LookAt(p, props[p]);
            });
        }

        /// <summary>Goes through the squares below the line, and those beside it, one row at a time.</summary>
        /// <param name="widest">How far from the line the middle of a thing can be, in meters.</param>
        private void Along(float widest, Action<int> look)
        {
            // The rows lie across the longer side of the line.
            bool east = Mathf.Abs(_way.x) >= Mathf.Abs(_way.z);
            float start = east ? _from.x : _from.z, slope = east ? _way.x : _way.z, begin = east ? _from.z : _from.x, across = east ? _way.z : _way.x, stop = start + slope * _end;
            int last = SquareOf(Mathf.Max(start, stop) + widest);
            for (int row = SquareOf(Mathf.Min(start, stop) - widest); row <= last; row++)
            {
                // The part of the line that is above this row or close to it.
                float low = (row - Squares / 2) * Side - widest, high = low + Side + 2f * widest, a = 0f, b = _end;
                if (Mathf.Abs(slope) > 0.0001f)
                {
                    float t = (low - start) / slope, u = (high - start) / slope;
                    a = Mathf.Max(a, Mathf.Min(t, u));
                    b = Mathf.Min(b, Mathf.Max(t, u));
                }
                if (a > b) continue;
                float left = begin + across * a, right = begin + across * b;
                int end = SquareOf(Mathf.Max(left, right) + widest);
                for (int column = SquareOf(Mathf.Min(left, right) - widest); column <= end; column++) look(east ? column * Squares + row : row * Squares + column);
            }
        }

        private void LookAt(ushort number, PropInstance p)
        {
            if ((p.m_flags & (Seen | Unseen)) != Seen) return;
            PropInfo info = p.Info;
            // A marker can only be seen by those who make assets.
            if (info == null || info.m_isMarker || info.m_generatedInfo == null) return;
            if (Has(_dragged, number, false) || Has(_source, number, false)) return;
            Ball ball = BallOf(p.m_infoIndex, info);
            Vector3 size = info.m_generatedInfo.m_size, at = Standing.Seen(p.Position, info.m_requireWaterMap, info.m_requireHeightMap), to = at - _from;
            float largest = Mathf.Max(info.m_minScale, info.m_maxScale), reach = ball.OnHill * largest;
            to.y += ball.Up * largest;
            float along = Vector3.Dot(to, _way);
            if (along < -reach || along - reach > _end || to.sqrMagnitude - along * along > reach * reach) return;

            float scale = Standing.ScaleOf(number, info);
            // The line is moved to where the prop keeps its points. Its length stays in meters of the city.
            Quaternion back = Quaternion.AngleAxis(p.Angle * Mathf.Rad2Deg, Vector3.up);
            Vector3 from = back * (_from - at) / scale, way = back * _way / scale;
            reach = ball.Reach * scale;
            if (info.m_isDecal) { LookAtPainting(number, size, reach, from, way); return; }
            Shape shape = ShapeOf(info);
            if (_painted && !shape.TakesPaint) return;
            if (Follows(info)) shape = Here(number, shape.Form, at, Quaternion.AngleAxis(-p.Angle * Mathf.Rad2Deg, Vector3.up), scale);
            float enters = Enters(shape.Box, from, way);
            if (enters > _end + AtGround) return;
            float hit = Drawing.Hit(shape.Form, from, way);
            if (hit > _end + AtGround) { if (reach < Small) _beside.Try(number, enters, reach); }
            else if (shape.Box.size.y * scale < Low) _flat.Try(number, hit, reach);
            else _solid.Try(number, hit, reach);
        }

        private Ball BallOf(int kind, PropInfo info)
        {
            if (kind >= _balls.Length) Array.Resize(ref _balls, Mathf.Max(kind + 1, PrefabCollection<PropInfo>.PrefabCount()));
            Ball b = _balls[kind];
            if (b.OnHill > 0f) return b;
            Vector3 size = info.m_generatedInfo.m_size;
            b = new Ball { Up = size.y * 0.5f, Reach = size.magnitude * 0.5f };
            // The size that the game knows is too small for a surface. Its shader makes it longer, and the mod that gives it the shader makes the size
            // smaller, so the game shows it from less far away.
            if (info.m_mesh != null && Asset.IsSurface(info.m_mesh.name))
            {
                Bounds own = ShapeOf(info).Box;
                b.Up = own.center.y;
                b.Reach = own.extents.magnitude + new Vector2(own.center.x, own.center.z).magnitude;
            }
            b.OnHill = b.Reach * (Follows(info) ? Steep : 1f);
            return _balls[kind] = b;
        }

        /// <summary>Whether each point of it goes up and down with the ground. What floats does not.</summary>
        private static bool Follows(PropInfo info) { return info.m_requireHeightMap && !info.m_requireWaterMap; }
        private static bool Follows(BuildingInfo info) { return info.m_requireHeightMap && !info.m_requireWaterMap; }

        /// <summary>What something that follows the ground looks like where it stands.</summary>
        /// <param name="number">Which one it is, see <see cref="_onHill"/>.</param>
        private Shape Here(int number, Form f, Vector3 at, Quaternion turn, float scale)
        {
            OnHill h;
            if (_onHill.TryGetValue(number, out h) && h.Of == f && h.At.Equals(at) && h.Turn.Equals(turn) && h.Scale == scale) return h.Shape;
            if (_onHill.Count >= MostOnHill) _onHill.Clear();
            Shape s = new Shape { Form = new Slope(at, turn, Ground.Height).Follow(f, scale) };
            if (s.Form.Points.Length > 0)
            {
                s.Box = new Bounds(s.Form.Points[0], Vector3.zero);
                foreach (Vector3 p in s.Form.Points) s.Box.Encapsulate(p);
            }
            _onHill[number] = new OnHill { Of = f, At = at, Turn = turn, Scale = scale, Shape = s };
            return s;
        }

        /// <summary>It is painted on whatever is inside its box, and that is where the line ends.</summary>
        private void LookAtPainting(ushort number, Vector3 size, float reach, Vector3 from, Vector3 way)
        {
            float t = _end;
            if (Mathf.Abs(from.y + way.y * t) > size.y * 0.5f)
            {
                // It lies on a bridge, and the ground is farther down.
                if (way.y == 0f) return;
                t = -from.y / way.y;
                if (t < 0f || t > _end) return;
            }
            if (Mathf.Abs(from.x + way.x * t) > size.x * 0.5f || Mathf.Abs(from.z + way.z * t) > size.z * 0.5f) return;
            _flat.Try(number, t, reach);
        }

        private Shape ShapeOf(PropInfo info)
        {
            Shape s;
            if (_shapes.TryGetValue(info, out s)) return s;
            Asset asset = _catalog.Find(info.name, false);
            s = new Shape();
            // Without an asset nothing can be made from it, and the player is told so.
            if (asset == null) s.Form = Drawing.Box(s.Box = new Bounds(new Vector3(0f, info.m_generatedInfo.m_size.y * 0.5f, 0f), info.m_generatedInfo.m_size));
            else { s.Box = Sizing.Own(asset); s.Form = Drawing.Solid(asset); s.TakesPaint = asset.TakesPaint; }
            return _shapes[info] = s;
        }

        /// <summary>Where a line comes into a box, or a very large number when it goes past it.</summary>
        public static bool Meets(Ray line, Handles.Box box)
        {
            Quaternion back = Quaternion.Inverse(box.Turn);
            return Enters(new Bounds(Vector3.zero, box.Half * 2f), back * (line.origin - box.Middle), back * line.direction) < float.MaxValue;
        }

        private static float Enters(Bounds box, Vector3 from, Vector3 way)
        {
            Vector3 low = box.min, high = box.max;
            float first = 0f, last = float.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                if (Mathf.Abs(way[i]) < 1e-6f) { if (from[i] < low[i] || from[i] > high[i]) return float.MaxValue; continue; }
                float a = (low[i] - from[i]) / way[i], b = (high[i] - from[i]) / way[i];
                first = Mathf.Max(first, Mathf.Min(a, b));
                last = Mathf.Min(last, Mathf.Max(a, b));
            }
            return first > last ? float.MaxValue : first;
        }
    }
}
