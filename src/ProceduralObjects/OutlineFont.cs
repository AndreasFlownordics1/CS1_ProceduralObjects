using System;
using System.Collections.Generic;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>A font whose letters are outlines, so they are as sharp as the sign allows.</summary>
    public abstract class OutlineFont : Lettering
    {
        /// <summary>How high above the bottom the letters stand, and how high capital letters are. In the small pixels of <see cref="Lettering"/>.</summary>
        private const float Line = 11f;
        protected const float Capital = 37f;

        protected sealed class Letter
        {
            public TrueType.Stroke[] Outline;
            /// <summary>The font it comes from. Letters that a font does not have are taken from another one.</summary>
            public TrueType From;
            /// <summary>Its width, and the empty room before and after it that belongs to it.</summary>
            public float Width, Before, After;
            /// <summary>What a point of the outline is multiplied with, and where the letter begins in it.</summary>
            public float Across, Up, Start;
            /// <summary>How high above the bottom it stands.</summary>
            public float Foot;
            /// <summary>Its lowest and its highest point.</summary>
            public float Low, High;
            /// <summary>How much is empty on both sides, row by row. Null until somebody asks.</summary>
            public int[] Left, Right;
        }

        private readonly TrueType[] _fonts;
        private readonly Dictionary<int, Letter>[] _letters = { new Dictionary<int, Letter>(), new Dictionary<int, Letter>(), new Dictionary<int, Letter>() };
        private readonly Func<int, int, TrueType> _other;

        /// <param name="bold">Null when the font has no bold letters. The normal ones are used in their place.</param>
        /// <param name="other">Gives another font for a letter that this one does not have, by the number of the letter and the style. It can give null.</param>
        protected OutlineFont(TrueType normal, TrueType bold, TrueType italic, Func<int, int, TrueType> other)
        {
            _fonts = new TrueType[] { normal, bold, italic };
            _other = other;
        }

        public override bool HasStyle(int style) { return style >= 0 && style < 3 && _fonts[style] != null; }
        public override bool CanBorrow { get { return _fonts[0].Capital > 0f; } }
        public override bool Knows(int c, int style) { return c > ' ' && (Own(c, style) ?? _other(c, style)) != null; }

        private int Known(int style) { return HasStyle(style) ? style : Normal; }

        /// <summary>The font of a style when it has a letter itself. Otherwise null.</summary>
        internal TrueType Own(int c, int style) { TrueType f = _fonts[Known(style)]; return f.Has(c) ? f : null; }

        public override bool Has(int c, int style) { return c > ' ' && Get(c, style).Outline.Length > 0; }
        public override float Width(int c, int style) { return Get(c, style).Width; }
        public override List<int> All(int style) { return _fonts[Known(style)].All(); }

        /// <summary>Works out how wide and how high a letter is.</summary>
        /// <param name="low">Where its outline begins, in units of the font it comes from.</param>
        /// <param name="high">Where it ends.</param>
        protected virtual void Fit(Letter l, int c, int style, float low, float high)
        {
            // Capital letters are as high in every font. Small pictures get all the room there is from the bottom to the top.
            float capital = l.From.Capital;
            l.Up = l.Across = capital > 0f ? Capital / capital : (Height - 2f) / (l.From.Above + l.From.Below);
            if (capital == 0f) l.Foot = 1f + l.From.Below * l.Up;
            l.Start = low;
            l.Width = (high - low) * l.Across;
            l.Before = low * l.Across;
            l.After = (l.From.Step(c) - high) * l.Across;
        }

        protected Letter Get(int c, int style)
        {
            style = Known(style);
            Letter l;
            if (_letters[style].TryGetValue(c, out l)) return l;
            TrueType from = Own(c, style);
            if (from == null && c > ' ') from = _other(c, style);
            l = new Letter { From = from, Outline = from == null ? new TrueType.Stroke[0] : from.Letter(c), Foot = Line };
            float low = float.MaxValue, high = float.MinValue, bottom = float.MaxValue, top = float.MinValue;
            foreach (TrueType.Stroke s in l.Outline)
            {
                s.Reach(ref low, ref high);
                s.ReachUp(ref bottom, ref top);
            }
            if (l.Outline.Length > 0 && high > low)
            {
                Fit(l, c, style, low, high);
                l.Low = l.Foot + bottom * l.Up;
                l.High = l.Foot + top * l.Up;
            }
            else l.Outline = new TrueType.Stroke[0];
            return _letters[style][c] = l;
        }

        protected override void Reach(int c, int style, ref float low, ref float high)
        {
            Letter l = Get(c, style);
            if (l.Outline.Length == 0) return;
            low = Math.Min(low, l.Low);
            high = Math.Max(high, l.High);
        }

        protected override void Put(Stamp to, int c, int style, float left, float across, float up)
        {
            Letter l = Get(c, style);
            if (to.Ink == null) to.Ink = new Ink(to.Width, to.Height);
            to.Ink.Draw(l.Outline, l.Across * across, l.Up * up, (left - l.Start * l.Across) * across + to.Left, l.Foot * up + to.Bottom);
        }

        protected override void Finish(Stamp stamp)
        {
            if (stamp.Ink != null) stamp.Covered = stamp.Ink.Take();
            stamp.Ink = null;
        }
    }
}
