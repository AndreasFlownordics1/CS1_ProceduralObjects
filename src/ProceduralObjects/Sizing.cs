using System;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// How large an object is, along its own directions and in meters, and how to give it another size. A city only stores where the corner
    /// points of an object lie, so an object that is made larger gets points of its own.
    /// </summary>
    public static class Sizing
    {
        /// <summary>Nothing can be made thinner than this, in meters. A side without any thickness could not be made thicker again.</summary>
        public const float Thinnest = 0.001f;
        /// <summary>An object that points up less than this leans so much that its foundation can be seen. 1 is upright and 0 is lying down.</summary>
        private const float Upright = 0.7f;

        /// <summary>The box around an object, before it is turned and moved to its place.</summary>
        public static Bounds Box(StoredObject o, Asset asset)
        {
            Vector3[] points = PointsOf(o, asset);
            if (points == null) return asset.Mesh.bounds;
            if (points.Length == 0) return new Bounds();
            Vector3 low = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue), high = -low;
            bool[] real = RealOf(points, asset);
            for (int i = 0; i < points.Length; i++)
            {
                if (real != null && !real[i]) continue;
                Vector3 p = points[i];
                float z = asset.Bent ? Bend.Point(p).z : p.z;
                if (p.x < low.x) low.x = p.x;
                if (p.y < low.y) low.y = p.y;
                if (z < low.z) low.z = z;
                if (p.x > high.x) high.x = p.x;
                if (p.y > high.y) high.y = p.y;
                if (z > high.z) high.z = z;
            }
            Bounds box = new Bounds();
            box.SetMinMax(low, high);
            return box;
        }

        /// <summary>The box around the shape that an asset was made with.</summary>
        public static Bounds Own(Asset asset) { return Box(new StoredObject { Form = StoredObject.AssetForm }, asset); }

        /// <summary>The place on an object that it stands with, in its own directions.</summary>
        public static Vector3 Stem(StoredObject o, Asset asset)
        {
            Bounds b = Box(o, asset);
            // It is painted on whatever is inside its box, high or low.
            return asset.Decal ? new Vector3(b.center.x, 0f, b.center.z) : b.min + Vector3.Scale(asset.Stem, b.size);
        }

        /// <summary>From the place of an object to where it stands on the ground, the way it is turned now.</summary>
        public static Vector3 Foot(StoredObject o, Asset asset)
        {
            Quaternion turn = Turn(o);
            Vector3 foot = turn * Stem(o, asset);
            // When nothing of it is made to be hidden in the ground, it stands on its lowest point.
            if (!asset.Decal && (asset.Stem.y == 0f || (turn * Vector3.up).y < Upright)) foot.y = Lowest(o, asset, turn);
            return foot;
        }

        /// <summary>From the place of an object to what it is turned around. That is halfway up, straight over the place it stands with.</summary>
        public static Vector3 Pivot(StoredObject o, Asset asset)
        {
            Vector3 stem = Stem(o, asset);
            if (!asset.Decal) stem.y = Box(o, asset).center.y;
            return Turn(o) * stem;
        }

        private static Quaternion Turn(StoredObject o) { return new Quaternion(o.Rotation[0], o.Rotation[1], o.Rotation[2], o.Rotation[3]); }

        private static float Lowest(StoredObject o, Asset asset, Quaternion turn)
        {
            float low = float.MaxValue;
            Vector3[] points = PointsOf(o, asset);
            if (points != null && points.Length > 0)
            {
                bool[] real = RealOf(points, asset);
                for (int i = 0; i < points.Length; i++) if (real == null || real[i]) low = Math.Min(low, (turn * (asset.Bent ? Bend.Point(points[i]) : points[i])).y);
                return low;
            }
            Bounds b = Box(o, asset);
            for (int i = 0; i < 8; i++) low = Math.Min(low, (turn * (b.center + new Vector3((i & 1) != 0 ? b.extents.x : -b.extents.x, (i & 2) != 0 ? b.extents.y : -b.extents.y, (i & 4) != 0 ? b.extents.z : -b.extents.z))).y);
            return low;
        }

        /// <summary>Whether the shape can be changed. The game keeps no readable copy of some assets, and then nobody can.</summary>
        public static bool Can(StoredObject o, Asset asset) { return PointsOf(o, asset) != null; }

        private static Vector3[] PointsOf(StoredObject o, Asset asset)
        {
            Vector3[] own = Shaping.Points(o);
            return own ?? (asset.Form == null ? null : asset.Form.Points);
        }

        /// <summary>Which of the points count, or null when all do. An object can have another number of points than its asset has today.</summary>
        private static bool[] RealOf(Vector3[] points, Asset asset)
        {
            bool[] real = asset.Real;
            return real != null && real.Length == points.Length ? real : null;
        }

        /// <summary>Makes an object larger or smaller along its own directions. The picture of a decal goes along.</summary>
        /// <param name="factor">How much in each direction.</param>
        /// <param name="still">The place on the object that stays where it is.</param>
        public static void Stretch(StoredObject o, Asset asset, Vector3 factor, Vector3 still)
        {
            if (asset.Decal)
            {
                // The picture always lies around the place of the object, so it is the object that moves.
                Vector3 p = new Vector3(o.Position[0], o.Position[1], o.Position[2]) + Turn(o) * (still - Vector3.Scale(still, factor)), was = Painted(o);
                o.Position = new float[] { p.x, p.y, p.z };
                o.Painted = new float[] { was.x * factor.x, was.y * factor.y, was.z * factor.z };
                if (Vector3.Scale(was, factor) == Vector3.one) o.Painted = null;
                still = Vector3.zero;
                if (IsFlat(o, asset))
                {
                    // The top stays just over the ground.
                    Points(o, asset, new Vector3(factor.x, 1f, factor.z), still);
                    for (int k = 1; k < o.Points.Length; k += 3) if (o.Points[k] < 0f) o.Points[k] *= factor.y;
                    return;
                }
            }
            Points(o, asset, factor, still);
        }

        /// <summary>The same for a decal whose picture stays as it is. The sides show more or less of it, and there is nothing outside it to show.</summary>
        public static void Cut(StoredObject o, Asset asset, Vector3 factor, Vector3 still)
        {
            Points(o, asset, new Vector3(factor.x, 1f, factor.z), still);
            Vector3 most = Picture(o, asset) / 2f;
            float[] p = o.Points;
            for (int k = 0; k < p.Length; k += 3)
            {
                p[k] = Mathf.Clamp(p[k], -most.x, most.x);
                p[k + 2] = Mathf.Clamp(p[k + 2], -most.z, most.z);
            }
            Reach(o, asset);
        }

        private static Vector3 Painted(StoredObject o) { return o.Painted == null ? Vector3.one : new Vector3(o.Painted[0], o.Painted[1], o.Painted[2]); }

        /// <summary>How large the picture of a decal is that lies around its place, and how far up and down it paints. In meters.</summary>
        public static Vector3 Picture(StoredObject o, Asset asset)
        {
            Vector3 size = Vector3.Scale(asset.PaintSize, Painted(o));
            return new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
        }

        /// <summary>
        /// How high the top of a flat decal is. Everything below the top is painted, so nothing that stands on the ground is. The game keeps
        /// heights in steps of 1/64 m, so this is just enough to be over the ground.
        /// </summary>
        public const float FlatTop = 0.008f;

        /// <summary>Whether a decal only paints the ground, and not what stands on it.</summary>
        public static bool IsFlat(StoredObject o, Asset asset) { return Box(o, asset).max.y <= FlatTop + 0.002f; }

        public static void Flatten(StoredObject o, Asset asset)
        {
            Points(o, asset, Vector3.one, Vector3.zero);
            for (int k = 1; k < o.Points.Length; k += 3) if (o.Points[k] > FlatTop) o.Points[k] = FlatTop;
        }

        /// <summary>Lets a decal paint as far up as its asset does, so it follows uneven ground.</summary>
        public static void Raise(StoredObject o, Asset asset)
        {
            Points(o, asset, Vector3.one, Vector3.zero);
            Vector3[] own = asset.Form.Points;
            if (own.Length * 3 == o.Points.Length) for (int i = 0; i < own.Length; i++) o.Points[i * 3 + 1] = own[i].y * Mathf.Abs(Painted(o).y);
        }

        private static void Points(StoredObject o, Asset asset, Vector3 factor, Vector3 still)
        {
            Vector3[] from = PointsOf(o, asset);
            float[] to = new float[from.Length * 3];
            for (int i = 0, k = 0; i < from.Length; i++, k += 3)
            {
                Vector3 p = asset.Bent ? Bend.Point(from[i]) : from[i];
                p = still + Vector3.Scale(p - still, factor);
                if (asset.Bent)
                {
                    p.z = Mathf.Clamp(p.z, -Bend.Farthest, Bend.Farthest);
                    p = Bend.Back(p);
                }
                to[k] = p.x;
                to[k + 1] = p.y;
                to[k + 2] = p.z;
            }
            // The light of its asset still fits.
            if (Shaping.Points(o) == null) o.Smoothing = Shaping.AsAsset;
            o.Points = to;
            o.Scale = 1f;
            o.Form = StoredObject.OwnForm;
            Reach(o, asset);
        }

        /// <summary>Puts the points of an object in other places, when its corners have been pulled.</summary>
        /// <param name="points">All of them, as a city stores them.</param>
        public static void Shape(StoredObject o, Asset asset, Vector3[] points)
        {
            if (Shaping.Points(o) == null) o.Smoothing = Shaping.AsAsset;
            float[] to = new float[points.Length * 3];
            for (int i = 0, k = 0; i < points.Length; i++, k += 3)
            {
                to[k] = points[i].x;
                to[k + 1] = points[i].y;
                to[k + 2] = points[i].z;
            }
            o.Points = to;
            o.Scale = 1f;
            o.Form = StoredObject.OwnForm;
            // The light it was made with is wrong when its sides face other ways.
            if (o.Smoothing == Shaping.AsAsset && !asset.Bent && !asset.Decal && asset.Form != null && Shaping.Differs(asset.Form, points, o.Flipped)) o.Smoothing = asset.Edges;
            Reach(o, asset);
        }

        /// <summary>The light that something has as long as the player has not chosen another. The one it was made with is wrong when its sides face other ways.</summary>
        public static int Light(StoredObject o, Asset asset)
        {
            if (asset.Known != null) return Shaping.Usual;
            Vector3[] points = asset.Bent || asset.Decal || asset.Form == null ? null : Shaping.Points(o);
            return points != null && Shaping.Differs(asset.Form, points, o.Flipped) ? asset.Edges : Shaping.AsAsset;
        }

        /// <summary>Puts the place that something is stored with where its asset has it, as a part of its size. Nothing of it can be seen to move.</summary>
        /// <returns>How far that is, in its own directions. Nothing when it is there already, or when it cannot be moved.</returns>
        public static Vector3 Center(StoredObject o, Asset asset)
        {
            // The picture of a decal lies around that place.
            if (asset.Decal || !Can(o, asset)) return Vector3.zero;
            Vector3 stem = Stem(o, asset), at = new Vector3(o.Position[0], o.Position[1], o.Position[2]) + Turn(o) * stem;
            if (stem.sqrMagnitude < 1e-6f) return Vector3.zero;
            Vector3[] points = Array.ConvertAll<Vector3, Vector3>(PointsOf(o, asset), delegate(Vector3 p) { return asset.Bent ? Bend.Back(Bend.Point(p) - stem) : p - stem; });
            o.Position = new float[] { at.x, at.y, at.z };
            int light = o.Smoothing;
            Shape(o, asset, points);
            o.Smoothing = light;
            return stem;
        }

        /// <summary>Gives an object the shape and size of its asset again. The ground shapes it as in the game, and the waves move it.</summary>
        public static void Reset(StoredObject o, Asset asset)
        {
            bool flat = asset.Decal && o.Points != null && IsFlat(o, asset);
            o.Form = StoredObject.AssetForm;
            o.Points = null;
            o.Painted = null;
            o.Flipped = false;
            o.Smoothing = Shaping.AsAsset;
            o.Follows = asset.Slopes || asset.Floats;
            // The old mod cannot load a building without points of its own, and the picture on a cube only repeats when the cube has them.
            if (o.Kind == StoredObject.Building || asset.Known != null) Stretch(o, asset, Vector3.one, Vector3.zero);
            if (asset.Known != null) o.Smoothing = Shaping.Usual;
            if (flat) Flatten(o, asset);
            Reach(o, asset);
        }

        /// <summary>Lets something new be seen from as far away as the player has chosen for that in the settings.</summary>
        public static void Begin(StoredObject o, Settings s)
        {
            if (s.NewFar == 0) return;
            o.RenderDistance = s.NewFar;
            o.FixedRenderDistance = true;
        }

        /// <summary>Lets a larger object be seen from farther away, unless the player has chosen the distance.</summary>
        public static void Reach(StoredObject o, Asset asset)
        {
            if (!o.FixedRenderDistance) o.RenderDistance = Distance(Box(o, asset).size);
        }

        /// <summary>From how far away something of this size can be seen, by the rule of the old mod.</summary>
        public static float Distance(Vector3 size)
        {
            float largest = Math.Max(size.x, Math.Max(size.y, size.z)), smallest = Math.Min(size.x, Math.Min(size.y, size.z)), second = size.x + size.y + size.z - largest - smallest;
            return Mathf.Clamp(Mathf.Ceil((70f * (largest + second) + 200f) / 10f) * 10f, 250f, 16000f);
        }
    }
}
