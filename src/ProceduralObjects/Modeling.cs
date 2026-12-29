using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>What an object looks like, for somebody who wants to draw it without the game.</summary>
    public sealed partial class Drawing
    {
        /// <summary>The game leaves a hole where the second picture of an asset has more red than this.</summary>
        private const byte Hole = 128;
        /// <summary>The corners of a decal that lie over each other are a hair apart in some packages, in meters.</summary>
        private const float Over = 0.001f;

        /// <summary>The shape of an object as the player sees it, in its own directions. It has all its points. Null when the game keeps it to itself.</summary>
        /// <param name="counts">Whether a triangle can be seen, by where it begins. Null when all can.</param>
        internal Form SeenForm(StoredObject o, out Predicate<int> counts)
        {
            Shown s;
            counts = null;
            if (!_objects.TryGetValue(o, out s) || s.Asset.Form == null) return null;
            if (!s.Asset.Decal) return AsSeen(s);
            Form f = Safe(s);
            if (f == null) return null;
            f = f.Copy();
            Vector3[] flat = f.Points = Array.ConvertAll<Vector3, Vector3>(f.Points, delegate(Vector3 p) { return new Vector3(p.x, 0f, p.z); });
            for (int i = 1; i < flat.Length; i++)
                for (int k = 0; k < i; k++) if (Mathf.Abs(flat[i].x - flat[k].x) <= Over && Mathf.Abs(flat[i].z - flat[k].z) <= Over) { flat[i] = flat[k]; break; }
            OnFloor(f, s.Look.Material);
            int[] t = f.Triangles;
            // The lower side of its box lies right under the upper one, and would only be in the way.
            counts = delegate(int i) { return Vector3.Cross(flat[t[i + 1]] - flat[t[i]], flat[t[i + 2]] - flat[t[i]]).y > 0f; };
            return f;
        }

        /// <summary>Another name for everything that looks different, or null when an object is not shown.</summary>
        internal string LookOf(StoredObject o)
        {
            Shown s;
            return _objects.TryGetValue(o, out s) ? s.Look.Key : null;
        }

        /// <summary>Whether some of the picture on an object is clear.</summary>
        internal bool HasHoles(StoredObject o)
        {
            Shown s;
            Texture more = _objects.TryGetValue(o, out s) ? Second(s.Asset, s.Look.Material) : null;
            return more != null && (s.Asset.Decal || Array.Exists(Pictures.Read(more, 256, 256, true).Colors, delegate(Color32 c) { return c.r >= Hole / 4; }));
        }

        /// <summary>The picture on an object in its full size, with its color in it, and clear where the game leaves a hole. Null when it is not shown.</summary>
        internal Pixels PaintOf(StoredObject o)
        {
            Shown s;
            if (!_objects.TryGetValue(o, out s)) return null;
            Pixels p = _looks.Pictures.Whole(o, s.Asset);
            Material m = s.Look.Material;
            Texture more = Second(s.Asset, m);
            Pixels second = more == null ? null : Pictures.Read(more, p.Width, p.Height, true);
            return s.Asset.Decal ? OnFloor(p, second, m, false) : Dye(p, second, s.Asset, m);
        }

        /// <summary>The shape of an object that is no decal, as the player sees it.</summary>
        private Form AsSeen(Shown s)
        {
            Form f = Safe(s);
            if (f == null || f.Triangles.Length == 0) return null;
            f = f.Seen(s.Asset.Real);
            if (!s.Asset.Bent) return f;
            // The road shader would do this.
            f = f.Copy();
            Vector2[] picture = new Vector2[f.Points.Length];
            for (int i = 0; i < picture.Length; i++) picture[i] = new Vector2(f.Picture[i].x, Bend.Picture(f.Points[i].z, f.Picture[i].y, f.Colors == null ? 1f : f.Colors[i].g / 255f));
            f.Picture = picture;
            f.Points = Array.ConvertAll<Vector3, Vector3>(f.Points, Bend.Point);
            f.Normals = Array.ConvertAll<Vector3, Vector3>(f.Normals, delegate(Vector3 n) { return new Vector3(-n.x, n.y, -n.z); });
            return f;
        }

        /// <summary>The picture that says where there are holes, and what is not to be colored. Null when all of it is whole.</summary>
        private static Texture Second(Asset asset, Material m)
        {
            string name = asset.Bent ? "_APRMap" : "_ACIMap";
            return !asset.Grown && m.HasProperty(name) ? m.GetTexture(name) : null;
        }

        /// <summary>A smaller copy of the picture on a thing, as the game shows it.</summary>
        private static Pixels Skin(Asset asset, Material m)
        {
            const int side = 256;
            Texture more = Second(asset, m);
            Pixels second = more == null ? null : Pictures.Read(more, side, side, true);
            // Holes are often small. When the copy is too, there is nothing left of what is between them.
            bool holes = second != null && Array.Exists(second.Colors, delegate(Color32 c) { return c.r >= Hole / 4; });
            if (!holes) return Dye(Pictures.Read(m.mainTexture, side, side), second, asset, m);
            return Dye(Pictures.Read(m.mainTexture, 2 * side, 2 * side), Pictures.Read(more, 2 * side, 2 * side, true), asset, m);
        }

        /// <summary>Colors a picture as the game does.</summary>
        /// <param name="second">As large as the picture, or null.</param>
        private static Pixels Dye(Pixels p, Pixels second, Asset asset, Material m)
        {
            Color color = m.color;
            // The one of a surface has something else in its other colors.
            bool some = second != null && !asset.Bent;
            for (int i = 0; i < p.Colors.Length; i++)
            {
                Color32 c = p.Colors[i];
                float own = some ? second.Colors[i].g / 255f : 0f;
                p.Colors[i] = new Color32(Part(c.r, Mathf.Lerp(color.r, 1f, own)), Part(c.g, Mathf.Lerp(color.g, 1f, own)), Part(c.b, Mathf.Lerp(color.b, 1f, own)), second != null && second.Colors[i].r >= Hole ? (byte)0 : (byte)255);
            }
            return p;
        }

        private static byte Part(byte of, float much) { return (byte)Mathf.Clamp(of * much, 0f, 255f); }

        /// <summary>What a decal paints. Alone it lies on a gray floor, and otherwise it is clear where nothing is painted.</summary>
        private static Pixels OnFloor(Pixels p, Pixels second, Material m, bool alone)
        {
            const float gray = 92f;
            Color color = m.color;
            for (int i = 0; i < p.Colors.Length; i++)
            {
                Color32 c = p.Colors[i];
                float much = second == null ? 1f : 1f - second.Colors[i].r / 255f, over = alone ? much : 1f;
                p.Colors[i] = new Color32((byte)Mathf.Lerp(gray, c.r * color.r, over), (byte)Mathf.Lerp(gray, c.g * color.g, over), (byte)Mathf.Lerp(gray, c.b * color.b, over), alone ? (byte)255 : (byte)(much * 255f));
            }
            return p;
        }

        /// <summary>Puts the picture of a decal on a flat shape, where the game paints it on the ground.</summary>
        private static void OnFloor(Form f, Material m)
        {
            Vector4 size = m.GetVector("_DecalSize"), times = m.GetVector("_DecalTiling");
            f.Normals = Array.ConvertAll<Vector3, Vector3>(f.Points, delegate(Vector3 p) { return Vector3.up; });
            f.Picture = Array.ConvertAll<Vector3, Vector2>(f.Points, delegate(Vector3 p) { return new Vector2((p.x / size.x + 0.5f) * times.x, (p.z / size.z + 0.5f) * times.z); });
        }
    }
}
