using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// Paints texts and colored rectangles on a picture. Places are counted from its upper left corner, and the first field is the lowest. They
    /// land on the same pixels as in the old mod, because signs in old cities were made by eye.
    /// </summary>
    public static class Painter
    {
        /// <param name="picture">Its pixels from the lowest row up, as Unity has them. They are changed.</param>
        /// <param name="font">Finds a font by its name, and has another one when it is not there.</param>
        public static void Paint(Color32[] picture, int width, int height, List<StoredField> fields, Func<string, Lettering> font)
        {
            foreach (StoredField f in fields)
            {
                if (f.Kind == StoredField.Rectangle) Fill(picture, width, height, f);
                else Put(picture, width, height, f, Letters(f, font));
            }
        }

        /// <summary>The letters of a text, turned the way they are on the picture. Null when there is nothing to see.</summary>
        public static Stamp Letters(StoredField f, Func<string, Lettering> font)
        {
            Lettering l = string.IsNullOrEmpty(f.Text) ? null : font(f.Font);
            Stamp stamp = l == null ? null : l.Write(f.Text, f.Style, (int)f.Spacing, f.Size, f.ScaleX, f.ScaleY);
            for (int turns = stamp == null ? 0 : Quarters(f.Turn); turns > 0; turns--) stamp.Turn();
            return stamp;
        }

        /// <summary>The same field on a picture that has been made smaller.</summary>
        /// <param name="part">How large the picture is now, as a part of what it was.</param>
        public static StoredField Smaller(StoredField f, float part)
        {
            StoredField n = f.Copy();
            n.X = f.X * part;
            n.Y = f.Y * part;
            // The size of letters is a whole number, so they are pressed together instead.
            n.ScaleX = f.ScaleX * part;
            n.ScaleY = f.ScaleY * part;
            n.Width = (uint)Math.Max(1f, f.Width * part + 0.5f);
            n.Height = (uint)Math.Max(1f, f.Height * part + 0.5f);
            n.Border = f.Border == 0 ? 0 : (uint)Math.Max(1f, f.Border * part + 0.5f);
            return n;
        }

        /// <summary>Whether there is anything to paint.</summary>
        public static bool Any(List<StoredField> fields)
        {
            if (fields == null) return false;
            foreach (StoredField f in fields) if (f.Kind == StoredField.Rectangle || !string.IsNullOrEmpty(f.Text)) return true;
            return false;
        }

        /// <summary>
        /// The side of a square picture that all fields fit on. Pictures nearly always have sides like 512 or 1024, so it is the next one of those.
        /// </summary>
        public static int Reach(List<StoredField> fields, Func<string, Lettering> font)
        {
            float most = 0f;
            foreach (StoredField f in fields)
            {
                float width = f.Width, height = f.Height;
                if (f.Kind != StoredField.Rectangle)
                {
                    Lettering l = string.IsNullOrEmpty(f.Text) ? null : font(f.Font);
                    if (l == null) continue;
                    width = l.Length(f.Text, f.Style, (int)f.Spacing) * (float)f.Size / l.Height * f.ScaleX;
                    height = f.Size * f.ScaleY;
                    if (Quarters(f.Turn) % 2 == 1) { float swap = width; width = height; height = swap; }
                }
                most = Math.Max(most, Math.Max(f.X + width, f.Y + height));
            }
            int side = Least;
            while (side < most && side < Most) side *= 2;
            return side;
        }

        private const int Least = 64, Most = 4096;

        /// <summary>Paints a colored rectangle.</summary>
        public static void Fill(Color32[] picture, int width, int height, StoredField f)
        {
            int left = (int)f.X, wide = (int)f.Width, tall = (int)f.Height, low = height - (int)f.Y - tall, border = (int)f.Border;
            float[] color = f.Color ?? White;
            // Many fields cover a whole picture, so what each shade turns into is worked out once.
            byte[][] inside = Shades(color, color[3]), edge = border > 0 ? Shades(f.BorderColor ?? color, color[3]) : null;
            for (int j = Math.Max(0, -low); j < tall; j++)
            {
                int row = Around(low + j, height) * width;
                if (edge == null) Line(picture, row, width, left, left + wide, inside);
                else if (j < border || j >= tall - border) Line(picture, row, width, left, left + wide, edge);
                else
                {
                    int first = Math.Min(border, wide), last = Math.Max(first, wide - border);
                    Line(picture, row, width, left, left + first, edge);
                    Line(picture, row, width, left + first, left + last, inside);
                    Line(picture, row, width, left + last, left + wide, edge);
                }
            }
        }

        /// <summary>A part of a row, from one place to another. What lies before the picture comes in on the other side, and what lies after it does not.</summary>
        private static void Line(Color32[] picture, int row, int width, int from, int to, byte[][] shades)
        {
            byte[] r = shades[0], g = shades[1], b = shades[2];
            for (int x = from; x < 0 && x < to; x++) Shade(ref picture[row + Around(x, width)], r, g, b);
            if (to > width) to = width;
            if (r[0] == r[255] && g[0] == g[255] && b[0] == b[255])
            {
                // Nothing of what is below can be seen.
                Color32 all = new Color32(r[0], g[0], b[0], 255);
                for (int at = row + Math.Max(0, from), end = row + to; at < end; at++) picture[at] = all;
                return;
            }
            for (int at = row + Math.Max(0, from), end = row + to; at < end; at++) Shade(ref picture[at], r, g, b);
        }

        private static void Shade(ref Color32 c, byte[] r, byte[] g, byte[] b)
        {
            c.r = r[c.r];
            c.g = g[c.g];
            c.b = b[c.b];
            c.a = 255;
        }

        private static byte[][] Shades(float[] color, float covered)
        {
            byte[][] shades = { new byte[256], new byte[256], new byte[256] };
            covered = Math.Max(0f, Math.Min(1f, covered));
            for (int k = 0; k < 3; k++) for (int i = 0; i < 256; i++) shades[k][i] = Mix((byte)i, color[k], covered);
            return shades;
        }

        /// <summary>Puts the letters of a text where it is on the picture.</summary>
        /// <param name="stamp">Null when there are none.</param>
        public static void Put(Color32[] picture, int width, int height, StoredField f, Stamp stamp)
        {
            if (stamp == null) return;
            int left = (int)f.X - stamp.Left, low = (int)(height - f.Y - (stamp.Height - stamp.Bottom - stamp.Top)) - stamp.Bottom;
            float[] color = f.Color ?? White;
            // The lowest row of the picture never got any letters.
            for (int j = Math.Max(0, 1 - low); j < stamp.Height; j++)
            {
                // What stands out of the box, such as the accent on a capital letter, does not come in on the other side.
                if (low + j >= height && j >= stamp.Height - stamp.Top) break;
                int row = Around(low + j, height) * width;
                for (int i = left < 0 && stamp.Left > 0 ? Math.Min(stamp.Left, -left) : 0; i < stamp.Width && left + i < width; i++)
                {
                    int from = j * stamp.Width + i, at = row + Around(left + i, width);
                    float covered = stamp.Covered[from];
                    if (covered <= 0f) continue;
                    picture[at] = stamp.Colors == null ? Mix(picture[at], color, covered) : Color32.LerpUnclamped(picture[at], stamp.Colors[from], covered);
                }
            }
        }

        private static readonly float[] White = { 1f, 1f, 1f, 1f };

        /// <summary>How often a text is turned to the right. These are the numbers the old mod has for it.</summary>
        public static int Quarters(byte turn) { return turn == 0 ? 0 : (turn + 1) % 4; }

        /// <summary>The number that stands for so many quarters.</summary>
        public static byte Turned(int quarters) { quarters = (quarters % 4 + 4) % 4; return (byte)(quarters == 0 ? 0 : quarters == 1 ? 4 : quarters - 1); }

        /// <summary>What goes over the left or the upper edge comes in again on the other side, because the picture repeats.</summary>
        private static int Around(int i, int size) { return i >= 0 && i < size ? i : (i % size + size) % size; }

        private static Color32 Mix(Color32 under, float[] over, float covered)
        {
            return new Color32(Mix(under.r, over[0], covered), Mix(under.g, over[1], covered), Mix(under.b, over[2], covered), 255);
        }

        private static byte Mix(byte under, float over, float covered)
        {
            float v = under + (over * 255f - under) * covered;
            return v <= 0f ? (byte)0 : v >= 255f ? (byte)255 : (byte)(v + 0.5f);
        }
    }
}
