using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>One thing in a small picture.</summary>
    public sealed class Figure
    {
        /// <summary>Its shape, with the points where they are seen.</summary>
        public Form Form;
        /// <summary>Where it stands, and how it is turned.</summary>
        public Vector3 At;
        public Quaternion Turn = Quaternion.identity;
        /// <summary>What is on it. The pixels lie in the same order as Unity's. Where they are clear, nothing is drawn.</summary>
        public Pixels Picture;
        public Color Color = Color.white;
        /// <summary>A surface without a back. It can be seen from both sides.</summary>
        public bool Thin;
        /// <summary>It is seen in front of what is no more than this nearer, in meters. A painting on the ground lies exactly on other things.</summary>
        public float Nearer;
    }

    /// <summary>
    /// A small picture of one object or more, drawn without the graphics card. It has a light of its own, so an object looks the same by day and
    /// by night and in all of the game's views, and nothing in the game has to be changed for it.
    /// </summary>
    public static class Portrait
    {
        /// <summary>It is drawn larger first, so the edges become smooth.</summary>
        private const int Finer = 2;
        private const float Down = 25f, DownOnFlat = 50f, Flat = 0.12f;
        /// <summary>Below this a pixel is a hole.</summary>
        private const byte Clear = 128;
        private static readonly Vector3 Light = new Vector3(-0.45f, 0.75f, -0.5f).normalized;

        /// <summary>Draws them as they stand together. Only the direction they are looked at from is chosen here. Can be called from any thread.</summary>
        /// <returns>Null when there is nothing to see.</returns>
        public static Pixels Of(IList<Figure> figures, int side)
        {
            int big = side * Finer;
            Quaternion view = View(figures);
            Vector3 low = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue), high = -low;
            Vector3[][] all = new Vector3[figures.Count][];
            for (int n = 0; n < all.Length; n++)
            {
                Figure f = figures[n];
                Vector3[] points = all[n] = new Vector3[f.Form.Points.Length];
                Quaternion turn = view * f.Turn;
                // Counted from the first one, because far out on the map there are not enough digits left for something small.
                Vector3 at = view * (f.At - figures[0].At);
                foreach (int i in f.Form.Triangles)
                {
                    Vector3 p = points[i] = at + turn * f.Form.Points[i];
                    low = Vector3.Min(low, p);
                    high = Vector3.Max(high, p);
                }
            }
            if (low.x > high.x) return null;
            float scale = (big - 2) / Math.Max(1e-6f, Math.Max(high.x - low.x, high.y - low.y));
            Vector3 middle = (low + high) / 2f;
            Color32[] colors = new Color32[big * big];
            float[] far = new float[big * big];
            for (int i = 0; i < far.Length; i++) far[i] = float.MaxValue;
            for (int n = 0; n < all.Length; n++)
            {
                Vector3[] points = all[n];
                for (int i = 0; i < points.Length; i++) points[i] = new Vector3((points[i].x - middle.x) * scale + big / 2f, (points[i].y - middle.y) * scale + big / 2f, points[i].z - low.z - figures[n].Nearer);
                Draw(figures[n], points, view * figures[n].Turn, colors, far, big);
            }
            Pixels done = new Pixels { Width = big, Height = big, Colors = colors };
            for (int s = Finer; s > 1; s /= 2) done = Smaller(done);
            return done;
        }

        private static void Draw(Figure figure, Vector3[] points, Quaternion view, Color32[] colors, float[] far, int big)
        {
            Form f = figure.Form;
            Color color = figure.Color;
            bool thin = figure.Thin;
            for (int t = 0; t < f.Triangles.Length; t += 3)
            {
                int i = f.Triangles[t], j = f.Triangles[t + 1], k = f.Triangles[t + 2];
                Vector3 a = points[i], b = points[j], c = points[k];
                // Twice the area. It is below zero for a triangle that turns its front to us.
                float area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                if (thin ? Math.Abs(area) < 1e-6f : area > -1e-6f) continue;
                int left = Math.Max(0, (int)Math.Min(a.x, Math.Min(b.x, c.x))), right = Math.Min(big - 1, (int)Math.Max(a.x, Math.Max(b.x, c.x))), bottom = Math.Max(0, (int)Math.Min(a.y, Math.Min(b.y, c.y))), top = Math.Min(big - 1, (int)Math.Max(a.y, Math.Max(b.y, c.y)));
                Vector3 na = view * f.Normals[i], nb = view * f.Normals[j], nc = view * f.Normals[k];
                Vector2 pa = f.Picture[i], pb = f.Picture[j], pc = f.Picture[k];
                for (int y = bottom; y <= top; y++)
                    for (int x = left; x <= right; x++)
                    {
                        float px = x + 0.5f, py = y + 0.5f;
                        float u = ((b.x - px) * (c.y - py) - (b.y - py) * (c.x - px)) / area, v = ((c.x - px) * (a.y - py) - (c.y - py) * (a.x - px)) / area, w = 1f - u - v;
                        if (u < 0f || v < 0f || w < 0f) continue;
                        float z = a.z * u + b.z * v + c.z * w;
                        int at = y * big + x;
                        if (z >= far[at]) continue;
                        Color32 on = At(figure.Picture, pa.x * u + pb.x * v + pc.x * w, pa.y * u + pb.y * v + pc.y * w);
                        if (on.a < Clear) continue;
                        far[at] = z;
                        float light = 0.5f + 0.62f * Math.Max(0f, (na.x * u + nb.x * v + nc.x * w) * Light.x + (na.y * u + nb.y * v + nc.y * w) * Light.y + (na.z * u + nb.z * v + nc.z * w) * Light.z);
                        colors[at] = new Color32(Byte(on.r * color.r * light), Byte(on.g * color.g * light), Byte(on.b * color.b * light), 255);
                    }
            }
        }

        /// <summary>From a little above, and from where most of it can be seen.</summary>
        private static Quaternion View(IList<Figure> figures)
        {
            // One thing is measured along itself. Several are measured the way the largest of them faces, and that is often the front of all.
            Figure first = figures[0];
            Quaternion turn = figures.Count == 1 ? first.Turn : Heading(Largest(figures).Turn), back = Movement.Undo(turn);
            Vector3 low = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue), high = -low;
            foreach (Figure f in figures)
            {
                Quaternion to = back * f.Turn;
                Vector3 at = back * (f.At - first.At);
                foreach (Vector3 own in f.Form.Points)
                {
                    Vector3 p = at + to * own;
                    low = Vector3.Min(low, p);
                    high = Vector3.Max(high, p);
                }
            }
            Vector3 size = high - low, sides = new Vector3(size.y * size.z, size.x * size.z, size.x * size.y);
            Vector3 x = turn * Vector3.right, y = turn * Vector3.up, z = turn * Vector3.forward;
            float tall = Math.Abs(x.y) * size.x + Math.Abs(y.y) * size.y + Math.Abs(z.y) * size.z;
            Quaternion lean = Movement.About(Vector3.right, tall < Flat * size.magnitude ? -DownOnFlat : -Down), best = lean;
            float most = -1f;
            for (int i = 0; i < 8; i++)
            {
                Quaternion q = lean * Movement.About(Vector3.up, i * 45f + 30f);
                float area = Math.Abs((q * x).z) * sides.x + Math.Abs((q * y).z) * sides.y + Math.Abs((q * z).z) * sides.z;
                if (area <= most * 1.001f) continue;
                most = area;
                best = q;
            }
            return best;
        }

        private static Figure Largest(IList<Figure> figures)
        {
            Figure largest = null;
            float most = -1f;
            foreach (Figure f in figures)
            {
                Vector3 low = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue), high = -low;
                foreach (Vector3 p in f.Form.Points) { low = Vector3.Min(low, p); high = Vector3.Max(high, p); }
                float size = f.Form.Points.Length == 0 ? 0f : (high - low).sqrMagnitude;
                if (size <= most) continue;
                most = size;
                largest = f;
            }
            return largest;
        }

        /// <summary>The way something faces on the map, without its lean.</summary>
        private static Quaternion Heading(Quaternion turn)
        {
            Vector3 way = turn * Vector3.forward;
            // It looks straight up or down.
            if (way.x * way.x + way.z * way.z < 0.01f) way = turn * Vector3.up;
            return Movement.About(Vector3.up, (float)(Math.Atan2(way.x, way.z) * 180.0 / Math.PI));
        }

        private static Color32 At(Pixels p, float u, float v)
        {
            int x = (int)((u - Math.Floor(u)) * p.Width), y = (int)((v - Math.Floor(v)) * p.Height);
            return p.Colors[Math.Min(y, p.Height - 1) * p.Width + Math.Min(x, p.Width - 1)];
        }

        private static byte Byte(float v) { return v >= 255f ? (byte)255 : v <= 0f ? (byte)0 : (byte)v; }

        /// <summary>Half as large. An empty pixel has no color, so it must not make the others darker.</summary>
        private static Pixels Smaller(Pixels p)
        {
            int side = p.Width / 2;
            Color32[] colors = new Color32[side * side];
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    int r = 0, g = 0, b = 0, all = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        Color32 c = p.Colors[(y * 2 + (k >> 1)) * p.Width + x * 2 + (k & 1)];
                        r += c.r * c.a; g += c.g * c.a; b += c.b * c.a; all += c.a;
                    }
                    if (all > 0) colors[y * side + x] = new Color32((byte)(r / all), (byte)(g / all), (byte)(b / all), (byte)(all / 4));
                }
            return new Pixels { Width = side, Height = side, Colors = colors };
        }
    }
}
