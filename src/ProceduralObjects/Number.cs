using System;
using System.Globalization;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// A number the player can change: what it is called, how a slider goes through it, how it is written, and what happens when it is changed.
    /// </summary>
    public sealed class Number
    {
        /// <summary>How the length of the slider is shared out.</summary>
        public enum Ways
        {
            Even,
            /// <summary>Both ways from 0, with most of the length for the small numbers.</summary>
            FromZero,
            /// <summary>Each step to the right multiplies the number.</summary>
            Growing
        }

        /// <summary>What Reset does may be said in its own words. Null for the usual ones.</summary>
        public string Name, Help, ResetHelp, Unit = "";
        /// <summary>What it measures. A length is in meters here and an angle in degrees, and <see cref="Units"/> shows them as the player wants.</summary>
        public Measure Measure;
        /// <summary>The direction it is about, 0 for x, 1 for y and 2 for z. It gets the color of the arrow in the city. Otherwise -1.</summary>
        public int Axis = -1;
        public Ways Way;
        /// <summary>The ends of the slider.</summary>
        public float From, To;
        /// <summary>The right end when it is not always the same, such as the width of a picture. Null when it is <see cref="To"/>.</summary>
        public Func<float> Reach;
        /// <summary>What can be typed. It may be more than the slider has.</summary>
        public float Least = float.MinValue, Most = float.MaxValue;
        /// <summary>The smallest step of the slider. Large numbers get larger steps, except when they are even.</summary>
        public float Step = 0.01f;
        /// <summary>A smaller step for the buttons and the wheel, or 0 when they have the same one.</summary>
        public float Fine;
        public int Decimals = 2;
        /// <summary>Shows a plus in front of what is larger than 0.</summary>
        public bool Signed;
        public Func<float> Read;
        public Action<float> Write;
        /// <summary>Where Reset goes, or null when there is no such place.</summary>
        public Func<float> Usual;
        /// <summary>It is always a whole number of these, such as the pixels of a picture. Null when it can be anything.</summary>
        public Func<float> Grain;

        /// <summary>The same number in another unit.</summary>
        /// <param name="factor">What it is multiplied by.</param>
        /// <param name="ends">The same for the ends of the slider, which should be round numbers.</param>
        /// <param name="steps">The same for its steps.</param>
        /// <param name="decimals">How many more there are.</param>
        public Number In(string unit, double factor, float ends, float steps, int decimals)
        {
            Number n = (Number)MemberwiseClone();
            n.Unit = unit;
            n.From *= ends;
            n.To *= ends;
            n.Least = (float)Math.Max(float.MinValue, Least * factor);
            n.Most = (float)Math.Min(float.MaxValue, Most * factor);
            n.Step *= steps;
            n.Fine *= steps;
            n.Decimals += decimals;
            n.Read = delegate { return (float)(Read() * factor); };
            n.Write = delegate(float v) { Write((float)(v / factor)); };
            if (Usual != null) n.Usual = delegate { return (float)(Usual() * factor); };
            if (Grain != null) n.Grain = delegate { return (float)(Grain() * factor); };
            if (Reach != null) n.Reach = delegate { return (float)(Reach() * factor); };
            return n;
        }

        /// <summary>Where the slider stands, from 0 to 1.</summary>
        public float Place(float v)
        {
            float to = End;
            v = Math.Max(From, Math.Min(to, v));
            switch (Way)
            {
                case Ways.FromZero: return (Math.Sign(v) * (float)Math.Pow(Math.Abs(v) / to, 1.0 / 3.0) + 1f) / 2f;
                case Ways.Growing: return (float)(Math.Log(v / From) / Math.Log(to / From));
                default: return (v - From) / (to - From);
            }
        }

        private float End { get { return Reach == null ? To : Math.Max(From + Step, Reach()); } }

        /// <summary>The number at a place on the slider.</summary>
        public float At(float place)
        {
            place = Math.Max(0f, Math.Min(1f, place));
            float to = End;
            double v;
            switch (Way)
            {
                case Ways.FromZero: { double t = place * 2.0 - 1.0; v = t * t * t * to; break; }
                case Ways.Growing: v = From * Math.Pow(to / From, place); break;
                default: v = From + (to - From) * (double)place; break;
            }
            return Math.Max(From, Math.Min(to, Snap(v)));
        }

        /// <summary>The next step up or down. It goes on after the end of the slider.</summary>
        public float Next(float v, int direction)
        {
            double step = StepAt(Math.Abs(v));
            // From 2 down the steps are smaller than from 2 up.
            if (direction < 0 == v > 0) step = StepAt(Math.Abs(v) - Step * 0.5);
            if (Fine > 0f) step = Fine;
            double steps = v / step, near = Math.Round(steps);
            // A number between two steps goes to the nearest one on that side.
            double to = (Math.Abs(steps - near) < 0.001 ? near + direction : direction > 0 ? Math.Ceiling(steps) : Math.Floor(steps)) * step, grain = Grain == null ? 0.0 : Grain();
            if (grain <= 0.0) return Keep((float)to);
            // A step always makes a difference.
            double now = Math.Round(v / grain), then = Math.Round(to / grain);
            return Keep((float)((direction > 0 ? Math.Max(then, now + 1.0) : Math.Min(then, now - 1.0)) * grain));
        }

        public float Keep(float v) { return Math.Max(Least, Math.Min(Most, v)); }

        private float Snap(double v)
        {
            double step = StepAt(Math.Abs(v));
            return (float)(Math.Round(v / step) * step);
        }

        private double StepAt(double size)
        {
            double step = Step;
            if (Way == Ways.Even) return step;
            for (int i = 0; size >= step * 200.0 * 0.99999; i++) step *= i % 3 == 1 ? 2.5 : 2.0;
            return step;
        }

        public string Show(float v)
        {
            // Not "-0".
            string text = Math.Round(v, Decimals).ToString("F" + Decimals, CultureInfo.InvariantCulture);
            if (text.TrimStart('-', '0', '.').Length == 0) text = text.TrimStart('-');
            else if (Signed && v > 0f) text = "+" + text;
            return text + Unit;
        }

        /// <summary>The number as it is written while the player types, with all that counts in it.</summary>
        public static string Exact(float v) { return Math.Round(v, 4).ToString("0.####", CultureInfo.InvariantCulture); }
    }
}
