using System;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>Makes pictures smaller, or a little larger.</summary>
    public static class Shrink
    {
        /// <summary>Half as wide and half as high. Each new pixel is the average of four.</summary>
        public static Pixels Half(Pixels p)
        {
            int width = Math.Max(1, p.Width / 2), height = Math.Max(1, p.Height / 2), right = p.Width > 1 ? 1 : 0, up = p.Height > 1 ? p.Width : 0;
            Color32[] colors = new Color32[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int at = (p.Height > 1 ? y * 2 : 0) * p.Width + (p.Width > 1 ? x * 2 : 0);
                    Color32 a = p.Colors[at], b = p.Colors[at + right], c = p.Colors[at + up], d = p.Colors[at + right + up];
                    colors[y * width + x] = new Color32((byte)(a.r + b.r + c.r + d.r + 2 >> 2), (byte)(a.g + b.g + c.g + d.g + 2 >> 2), (byte)(a.b + b.b + c.b + d.b + 2 >> 2), (byte)(a.a + b.a + c.a + d.a + 2 >> 2));
                }
            return new Pixels { Width = width, Height = height, Colors = colors };
        }

        /// <summary>
        /// The side a picture gets when it is packed. The smallest copies of it, which are seen from far away, only come out right when it is one
        /// of 16, 32, 64 and so on. It becomes a little smaller or up to 1.7 times as large.
        /// </summary>
        public static int Side(int pixels)
        {
            int side = 1;
            while (side * 1.2f < pixels) side *= 2;
            return side;
        }

        /// <summary>Another size that is about the same. The pixels in between are mixed.</summary>
        public static Pixels To(Pixels p, int width, int height)
        {
            Color32[] colors = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float fy = Math.Max(0f, Math.Min(p.Height - 1f, (y + 0.5f) * p.Height / height - 0.5f));
                int y0 = (int)fy, y1 = Math.Min(y0 + 1, p.Height - 1);
                for (int x = 0; x < width; x++)
                {
                    float fx = Math.Max(0f, Math.Min(p.Width - 1f, (x + 0.5f) * p.Width / width - 0.5f));
                    int x0 = (int)fx, x1 = Math.Min(x0 + 1, p.Width - 1);
                    colors[y * width + x] = Color32.LerpUnclamped(Color32.LerpUnclamped(p.Colors[y0 * p.Width + x0], p.Colors[y0 * p.Width + x1], fx - x0), Color32.LerpUnclamped(p.Colors[y1 * p.Width + x0], p.Colors[y1 * p.Width + x1], fx - x0), fy - y0);
                }
            }
            return new Pixels { Width = width, Height = height, Colors = colors };
        }
    }
}
