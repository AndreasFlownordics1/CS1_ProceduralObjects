using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>Finds out which object the player points at.</summary>
    public sealed partial class Drawing
    {
        /// <summary>The asset of an object that is shown, or null when it is not.</summary>
        public Asset AssetOf(StoredObject o)
        {
            Shown s;
            return _objects.TryGetValue(o, out s) ? s.Asset : null;
        }

        /// <summary>The asset an object is made from, or null when it is not on this computer. The object does not have to be shown.</summary>
        public Asset Find(StoredObject o) { return _catalog.Find(o.Asset, o.Kind == StoredObject.Building); }

        /// <summary>The shape of an object with the points a city stores, or null when the game keeps it to itself.</summary>
        public Form FormOf(StoredObject o)
        {
            Shown s;
            return _objects.TryGetValue(o, out s) && s.Asset.Form != null ? Safe(s) : null;
        }

        /// <summary>The box around an object in its own directions, before it is turned and moved to its place. Empty when it is not shown.</summary>
        public Bounds BoxOf(StoredObject o)
        {
            Shown s;
            if (!_objects.TryGetValue(o, out s)) return new Bounds();
            if (!s.Measured) { s.Box = Sizing.Box(o, s.Asset); s.Measured = true; }
            return s.Box;
        }

        /// <summary>A small picture of an object as it looks now, or null when that cannot be made.</summary>
        public Pixels Portrait(StoredObject o, int side)
        {
            Shown s;
            if (!_objects.TryGetValue(o, out s) || s.Asset.Form == null) return null;
            Figure f = FigureOf(s, true, null);
            return f == null ? null : CS1ProceduralObjects.Portrait.Of(new Figure[] { f }, side);
        }

        /// <summary>An object as it stands in a small picture. Null when there is nothing to see.</summary>
        /// <param name="alone">Nothing else is in the picture.</param>
        /// <param name="pictures">What has been read from the graphics card already, or null.</param>
        private Figure FigureOf(Shown s, bool alone, Dictionary<string, Pixels> pictures)
        {
            StoredObject o = s.Object;
            Vector3 at = new Vector3(o.Position[0], o.Position[1], o.Position[2]);
            Pixels on = null;
            if (pictures != null) pictures.TryGetValue(s.Look.Key, out on);
            bool known = on != null;
            Material m = s.Look.Material;
            Form f = s.Asset.Decal ? Floor(s) : AsSeen(s);
            if (f == null) return null;
            if (!known)
            {
                on = s.Asset.Decal ? OnFloor(Pictures.Read(m.mainTexture, 256, 256), Second(s.Asset, m) == null ? null : Pictures.Read(Second(s.Asset, m), 256, 256, true), m, alone) : Skin(s.Asset, m);
                if (pictures != null) pictures[s.Look.Key] = on;
            }
            return new Figure { Form = f, At = at, Turn = Turn(o), Picture = on, Thin = s.Asset.Bent || s.Asset.Decal, Nearer = s.Asset.Decal && !alone ? OverOthers : 0f };
        }

        /// <summary>In a small picture a decal is seen in front of what it is painted on, in meters.</summary>
        private const float OverOthers = 0.4f;

        /// <summary>A decal as the player sees it: flat, and with its picture on it.</summary>
        private static Form Floor(Shown s)
        {
            Form f = Outline(s);
            OnFloor(f, s.Look.Material);
            return f;
        }

        /// <summary>The nearest object on a line that can be seen now, or null.</summary>
        /// <param name="far">Nothing farther away is looked at, in meters. Afterwards it is how far away the object is.</param>
        /// <param name="wanted">Null when every object will do.</param>
        public StoredObject Under(Ray line, ref float far, Predicate<StoredObject> wanted)
        {
            Shown found = null;
            float nearest = far;
            if (_near != null) foreach (Shown s in _near) Look(s, line.origin, line.direction, far, wanted, ref found, ref nearest);
            else foreach (Shown s in _objects.Values) Look(s, line.origin, line.direction, far, wanted, ref found, ref nearest);
            if (found == null) return null;
            far = nearest;
            return found.Object;
        }

        private void Look(Shown s, Vector3 from, Vector3 way, float far, Predicate<StoredObject> wanted, ref Shown found, ref float nearest)
        {
            // What is in the hand can be moved without being built again.
            if (s.Reach == 0f || s.Held || s.Ride != null) Measure(s);
            float x = s.Middle.x - from.x, y = s.Middle.y - from.y, z = s.Middle.z - from.z, along = x * way.x + y * way.y + z * way.z;
            if (along < -s.Reach || along - s.Reach > nearest + Together || x * x + y * y + z * z - along * along > s.Reach * s.Reach) return;
            if (!IsSeen(s) || wanted != null && !wanted(s.Object)) return;
            float at = Hit(s, from, way);
            if (at >= far) return;
            // A line on a large slab lies in the slab, and it is the line the player points at.
            if (found != null && (at > nearest + Together || at > nearest - Together && s.Reach >= found.Reach)) return;
            nearest = at;
            found = s;
        }

        /// <summary>The only objects that <see cref="Under"/> looks at, or null when it looks at all of them.</summary>
        private List<Shown> _near;

        /// <summary>Makes it quicker to look along many lines that go the same way and lie close together.</summary>
        /// <param name="far">How far the lines go, in meters.</param>
        /// <param name="wide">How far beside this one they can be.</param>
        public void Narrow(Vector3 from, Vector3 way, float far, float wide)
        {
            _near = new List<Shown>();
            foreach (Shown s in _objects.Values)
            {
                if (s.Reach == 0f || s.Held || s.Ride != null) Measure(s);
                float along = Mathf.Clamp(Vector3.Dot(s.Middle - from, way), -wide, far + wide), reach = s.Reach + wide;
                if ((s.Middle - from - way * along).sqrMagnitude <= reach * reach) _near.Add(s);
            }
        }

        /// <summary>From now on it looks at everything again.</summary>
        public void Widen() { _near = null; }

        /// <summary>Two things that are no farther apart than this lie on top of each other, in meters.</summary>
        public const float Together = 0.3f;

        /// <summary>All objects that can be seen now and whose middle is where the player wants it.</summary>
        public List<StoredObject> Within(Predicate<Vector3> inside)
        {
            List<StoredObject> found = new List<StoredObject>();
            foreach (Shown s in _objects.Values)
            {
                if (s.Reach == 0f || s.Held || s.Ride != null) Measure(s);
                if (inside(s.Middle) && IsSeen(s)) found.Add(s.Object);
            }
            return found;
        }

        /// <summary>Lets go of what is only needed while the player points at things and changes them.</summary>
        public void Rest()
        {
            foreach (Shown s in _objects.Values) s.Form = s.Paper = null;
            _looks.Pictures.DropLeft();
        }

        private bool IsSeen(Shown s)
        {
            // What has just been put down is shown in a moment.
            if (s.Piece.Sights.Count == 0 && s.Piece.Waiting && !s.Piece.Guest) return !_hidden.ContainsKey(s.Object.Layer);
            foreach (int i in s.Piece.Sights) if (_sights[i].On) return true;
            return false;
        }

        /// <summary>Finds the middle of an object on the map, and how far it reaches from there.</summary>
        private void Measure(Shown s)
        {
            Bounds box = BoxOf(s.Object);
            Vector3 at;
            Quaternion turn;
            Seen(s, out at, out turn);
            s.Middle = at + turn * box.center;
            s.Reach = box.extents.magnitude + 0.01f;
            // Much can be in the hand, and there it is measured all the time. As far again is enough for a slope of 45 degrees.
            if (Slopes(s)) s.Reach += s.Held && s.Straight == null ? s.Reach : Uneven(s);
        }

        /// <summary>How far away a line meets an object, or a very large number.</summary>
        private float Hit(Shown s, Vector3 from, Vector3 way)
        {
            Form f = Met(s);
            // The line is moved to where the object keeps its points, and not the other way around.
            Vector3 at;
            Quaternion turn;
            Seen(s, out at, out turn);
            Quaternion back = Quaternion.Inverse(turn);
            return Hit(f, back * (from - at), back * way);
        }

        /// <summary>What a line can meet of an object.</summary>
        private Form Met(Shown s) { return s.Form ?? (s.Form = Slopes(s) ? Here(s, Solid(s)) : Solid(s)); }

        /// <summary>How far along a line it meets a shape, in lengths of its direction, or a very large number.</summary>
        public static float Hit(Form form, Vector3 from, Vector3 way)
        {
            Vector3[] points = form.Points;
            int[] triangles = form.Triangles;
            float nearest = float.MaxValue;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = points[triangles[i]], b = points[triangles[i + 1]], c = points[triangles[i + 2]];
                float bx = b.x - a.x, by = b.y - a.y, bz = b.z - a.z, cx = c.x - a.x, cy = c.y - a.y, cz = c.z - a.z;
                float px = way.y * cz - way.z * cy, py = way.z * cx - way.x * cz, pz = way.x * cy - way.y * cx, area = bx * px + by * py + bz * pz;
                if (area > -1e-9f && area < 1e-9f) continue;
                float tx = from.x - a.x, ty = from.y - a.y, tz = from.z - a.z, u = (tx * px + ty * py + tz * pz) / area;
                if (u < 0f || u > 1f) continue;
                float qx = ty * bz - tz * by, qy = tz * bx - tx * bz, qz = tx * by - ty * bx, v = (way.x * qx + way.y * qy + way.z * qz) / area;
                if (v < 0f || u + v > 1f) continue;
                float at = (cx * qx + cy * qy + cz * qz) / area;
                if (at > 0f && at < nearest) nearest = at;
            }
            return nearest;
        }

        private static readonly Form Nothing = new Form { Points = new Vector3[0], Triangles = new int[0] };

        /// <summary>The points of an object where the player sees them on flat ground, and the triangles between them.</summary>
        private static Form Solid(Shown s)
        {
            if (s.Asset.Decal) return Outline(s);
            if (s.Asset.Form == null) return Box(s.Asset.Mesh.bounds);
            Vector3[] points = Shaping.Points(s.Object) ?? s.Asset.Form.Points;
            int[] triangles = s.Asset.Form.Triangles;
            if (points.Length != s.Asset.Form.Points.Length)
            {
                Form other;
                try { other = Shape(s); }
                catch (Exception) { return Nothing; }
                points = other.Points;
                triangles = other.Triangles;
            }
            return Solid(points, triangles, s.Asset.Bent);
        }

        /// <summary>The same for an asset the way the game shows it.</summary>
        public static Form Solid(Asset asset) { return asset.Form == null ? Box(asset.Mesh.bounds) : Solid(asset.Form.Points, asset.Form.Triangles, asset.Bent); }

        private static Form Solid(Vector3[] points, int[] triangles, bool bent)
        {
            if (bent) points = Array.ConvertAll<Vector3, Vector3>(points, Bend.Point);
            return new Form { Points = points, Triangles = triangles };
        }

        /// <summary>A painting on the ground with its own outline, when the player has pulled its corners.</summary>
        private static Form Outline(Shown s)
        {
            Bounds b = Sizing.Box(s.Object, s.Asset);
            Vector3 low = b.min, high = b.max;
            Vector3[] own = s.Asset.Form == null ? null : Shaping.Points(s.Object);
            if (own == null || own.Length != s.Asset.Form.Points.Length || Array.TrueForAll(own, delegate(Vector3 p) { return IsEnd(p.x, low.x, high.x) && IsEnd(p.z, low.z, high.z); })) return Flat(b);
            return new Form { Points = Array.ConvertAll<Vector3, Vector3>(own, delegate(Vector3 p) { return new Vector3(p.x, 0f, p.z); }), Triangles = s.Asset.Form.Triangles };
        }

        private static bool IsEnd(float v, float low, float high) { return v - low < 0.001f || high - v < 0.001f; }

        /// <summary>Where a painting on the ground can be seen. Its own shape is a box that reaches far up and down.</summary>
        private static Form Flat(Bounds b)
        {
            Vector3 low = b.min, high = b.max;
            return new Form { Points = new Vector3[] { new Vector3(low.x, 0f, low.z), new Vector3(high.x, 0f, low.z), new Vector3(high.x, 0f, high.z), new Vector3(low.x, 0f, high.z) }, Triangles = new int[] { 0, 1, 2, 0, 2, 3 } };
        }

        /// <summary>Stands in for a shape that the game keeps to itself.</summary>
        public static Form Box(Bounds b)
        {
            Form cube = Shapes.Make(Shapes.Cube);
            // The cube is 8 m wide and stands on the ground.
            return new Form { Triangles = cube.Triangles, Points = Array.ConvertAll<Vector3, Vector3>(cube.Points, delegate(Vector3 p) { return b.center + Vector3.Scale(new Vector3(p.x / 8f, p.y / 8f - 0.5f, p.z / 8f), b.size); }) };
        }
    }
}
