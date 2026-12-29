using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// A font for signs. It counts in its own small pixels, <see cref="Height"/> of them from the bottom of a line to its top, and a text is
    /// made larger or smaller as a whole. So the letters of a sign keep their places whatever its size is.
    /// </summary>
    public abstract class Lettering
    {
        /// <summary>The styles have Unity's numbers. Bold and italic together never were a style of their own.</summary>
        public const int Normal = 0, Bold = 1, Italic = 2;

        public string Name;
        public int Height = 50;
        public float Space;
        /// <summary>The distance between letters that a new text gets.</summary>
        public int Spacing = 2;

        /// <param name="c">The number of a letter. That of a plane or a bus can be too large for a char.</param>
        public abstract bool Has(int c, int style);
        /// <summary>Whether it has letters of its own for a style. Otherwise the normal ones are used.</summary>
        public abstract bool HasStyle(int style);
        /// <summary>Whether a sign that it does not have is taken from another font.</summary>
        public virtual bool CanBorrow { get { return false; } }
        /// <summary>Like <see cref="Has"/>, but without reading how the letter looks. So thousands of them can be asked for.</summary>
        public virtual bool Knows(int c, int style) { return Has(c, style); }
        /// <summary>How wide a letter is, without the space around it.</summary>
        public abstract float Width(int c, int style);
        /// <summary>How much closer than usual two letters stand, such as an A and a V.</summary>
        public abstract float Closer(int left, int right, int style);
        /// <summary>All letters that are its own, in the order they have in it.</summary>
        public abstract List<int> All(int style);
        /// <summary>Which form a letter has in this place. Arabic letters look different when they are joined to others.</summary>
        public virtual int Shape(string text, int i) { return Code(text, i); }

        /// <summary>Puts one letter on a stamp.</summary>
        /// <param name="left">Where it begins, in the small pixels of the font.</param>
        protected abstract void Put(Stamp to, int c, int style, float left, float across, float up);

        /// <summary>Makes a range so high that a letter lies in it. The accent on a capital letter is above the line that the text has for itself.</summary>
        protected virtual void Reach(int c, int style, ref float low, ref float high) { }

        private struct Letter { public int Code; public float Left; }

        /// <summary>The number of the letter in a place of a text. Those that are too large for a char take up two places.</summary>
        public static int Code(string text, int i)
        {
            return char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]) ? char.ConvertToUtf32(text[i], text[i + 1]) : text[i];
        }

        /// <summary>Whether a place in a text is in the middle of a letter that takes up two.</summary>
        public static bool IsInside(string text, int i) { return i > 0 && i < text.Length && char.IsLowSurrogate(text[i]) && char.IsHighSurrogate(text[i - 1]); }

        /// <summary>A text without half letters. The text box of the game deletes only one half of a letter that takes up two places.</summary>
        /// <param name="at">A place in the text, which moves along with it.</param>
        public static string Whole(string text, ref int at)
        {
            System.Text.StringBuilder s = null;
            for (int i = 0; i < text.Length; i++)
            {
                bool pair = char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]);
                if (!pair && char.IsSurrogate(text[i]))
                {
                    if (s == null) s = new System.Text.StringBuilder(text, 0, i, text.Length);
                    if (i < at) at--;
                    continue;
                }
                if (s != null) s.Append(text, i, pair ? 2 : 1);
                if (pair) i++;
            }
            return s == null ? text : s.ToString();
        }

        /// <summary>The length of a text, also with nothing in it to see.</summary>
        public int Length(string text, int style, int spacing) { return Length(text, text.Length, style, spacing); }

        /// <summary>The length of the first letters of a text.</summary>
        public int Length(string text, int count, int style, int spacing) { return (int)Math.Ceiling(Place(text, count, style, spacing, null) - 0.001f); }

        private float Place(string text, int count, int style, int spacing, List<Letter> letters)
        {
            float at = 0f;
            int before = ' ';
            for (int i = 0; i < count; i++)
            {
                int c = Code(text, i);
                bool two = c > char.MaxValue;
                c = Has(c, style) ? Shape(text, i) : ' ';
                if (two) i++;
                if (c == ' ') at += Space;
                else
                {
                    float closer = before == ' ' ? 0f : Closer(before, c, style);
                    if (letters != null) letters.Add(new Letter { Code = c, Left = at - closer });
                    at += Width(c, style) + spacing - closer;
                }
                before = c;
            }
            return at;
        }

        /// <summary>How large the box around a text is, in pixels. Nothing when it has no letters.</summary>
        public void Measure(string text, int style, int spacing, uint size, float scaleX, float scaleY, out int width, out int height)
        {
            Fit(Length(text, style, spacing), size, scaleX, scaleY, out width, out height);
        }

        private void Fit(int length, uint size, float scaleX, float scaleY, out int width, out int height)
        {
            // The old mod rounded down twice on the way, and a sign has to keep its size to the pixel.
            width = length <= 0 ? 0 : (int)((float)(length * size / (uint)Height) * scaleX);
            height = (int)((float)size * scaleY);
        }

        /// <summary>Writes a text in a box of its own.</summary>
        /// <returns>Null when there is nothing to see.</returns>
        public Stamp Write(string text, int style, int spacing, uint size, float scaleX, float scaleY)
        {
            List<Letter> letters = new List<Letter>();
            int length = (int)Math.Ceiling(Place(text, text.Length, style, spacing, letters) - 0.001f), width, height;
            Fit(length, size, scaleX, scaleY, out width, out height);
            if (width <= 0 || height <= 0) return null;
            float low = 0f, high = Height, up = (float)height / Height;
            foreach (Letter l in letters) Reach(l.Code, style, ref low, ref high);
            // Less than half a small pixel over the edge has always been left out.
            int below = low < -0.5f ? (int)Math.Ceiling(-low * up) : 0, above = high > Height + 0.5f ? (int)Math.Ceiling((high - Height) * up) : 0;
            if ((long)width * (height + below + above) > 1 << 26) return null;
            Stamp stamp = new Stamp(width, height + below + above) { Bottom = below, Top = above };
            foreach (Letter l in letters) Put(stamp, l.Code, style, l.Left, (float)width / length, up);
            Finish(stamp);
            return stamp;
        }

        /// <summary>Is called when all letters are on the stamp.</summary>
        protected virtual void Finish(Stamp stamp) { }
    }

    /// <summary>A small picture that can be put on a large one. The first row is the lowest.</summary>
    public sealed class Stamp
    {
        public int Width, Height;
        /// <summary>How much of each pixel is covered, from 0 to 1.</summary>
        public float[] Covered;
        /// <summary>For fonts with letters in several colors, otherwise null.</summary>
        public Color32[] Colors;
        /// <summary>How much of it lies outside the box that the text has on the picture, on each side.</summary>
        public int Left, Right, Bottom, Top;
        /// <summary>For fonts that draw outlines, until the text is finished.</summary>
        internal Ink Ink;

        public Stamp(int width, int height)
        {
            Width = width;
            Height = height;
            Covered = new float[width * height];
        }

        /// <summary>Turns it a quarter to the right.</summary>
        public void Turn()
        {
            float[] covered = new float[Covered.Length];
            Color32[] colors = Colors == null ? null : new Color32[Colors.Length];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int to = (Width - 1 - x) * Height + y;
                    covered[to] = Covered[y * Width + x];
                    if (colors != null) colors[to] = Colors[y * Width + x];
                }
            int width = Width, bottom = Bottom;
            Bottom = Right;
            Right = Top;
            Top = Left;
            Left = bottom;
            Width = Height;
            Height = width;
            Covered = covered;
            Colors = colors;
        }
    }
}
