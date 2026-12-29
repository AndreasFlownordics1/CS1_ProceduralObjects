using System;
using System.Globalization;

namespace CS1ProceduralObjects
{
    /// <summary>What a number measures.</summary>
    public enum Measure { None, Length, Angle }

    /// <summary>Writes and reads lengths and angles in the units the player has chosen. Everything is still kept in meters and degrees.</summary>
    public static class Units
    {
        public const int Meters = 0, Feet = 1, Yards = 2;
        private const double Radian = 180.0 / Math.PI;
        private static readonly string[] Names = { " m", " ft", " yd" };
        /// <summary>How long one of each is, in meters.</summary>
        private static readonly double[] Long = { 1.0, 0.3048, 0.9144 };
        /// <summary>A slider that goes to 20 meters goes to 60 feet, and not to 65.62.</summary>
        private static readonly float[] Round = { 1f, 3f, 1f };

        private static int _length;
        private static bool _radians;

        /// <summary>Has to be called when the player has chosen other units. What is on the screen has to be made anew after that.</summary>
        public static void Use(Settings s)
        {
            _length = s.Lengths;
            _radians = s.Radians;
        }

        // Writing

        public static string Length(float meters) { return Write(meters / Long[_length], "0.00") + Names[_length]; }
        /// <summary>The same with a plus or a minus.</summary>
        public static string Moved(float meters) { return Write(meters / Long[_length], "+0.00;-0.00;0.00") + Names[_length]; }
        /// <summary>For something far away, without decimals.</summary>
        public static string Far(float meters) { return Write(meters / Long[_length], "#,0") + Names[_length]; }
        /// <summary>The three sides of a box.</summary>
        public static string Size(float x, float y, float z) { return Side(x) + " x " + Side(y) + " x " + Side(z) + Names[_length]; }
        /// <summary>The two sides of something flat.</summary>
        public static string Size(float x, float z) { return Side(x) + " x " + Side(z) + Names[_length]; }
        /// <summary>An area in square meters.</summary>
        public static string Area(float meters)
        {
            double v = meters / Long[_length] / Long[_length];
            return Write(v, v < 100.0 ? "0.0" : "#,0") + Names[_length] + "\u00B2";
        }

        public static string Turned(float degrees) { return _radians ? Write(degrees / Radian, "+0.000;-0.000;0.000") + " rad" : Write(degrees, "+0.0;-0.0;0.0") + "\u00B0"; }

        /// <summary>The same for an angle that has no direction.</summary>
        public static string Angle(float degrees) { return _radians ? Write(degrees / Radian, "0.000") + " rad" : Write(degrees, "0.0") + "\u00B0"; }

        private static string Side(float meters)
        {
            double v = meters / Long[_length];
            return Write(v, v < 10.0 ? "0.##" : "0.#");
        }

        private static string Write(double v, string how) { return v.ToString(how, CultureInfo.InvariantCulture); }

        // Sliders

        /// <summary>The same number with its slider in the units of the player.</summary>
        public static Number In(Number n)
        {
            if (n.Measure == Measure.Length) return n.In(Names[_length], 1.0 / Long[_length], Round[_length], 1f, 0);
            if (n.Measure == Measure.Angle) return _radians ? n.In(" rad", 1.0 / Radian, (float)(1.0 / Radian), 0.01f, 2) : n.In("\u00B0", 1.0, 1f, 1f, 0);
            return n;
        }

        // Reading

        /// <summary>
        /// Reads what the player has typed, with a point or a comma. A length or an angle can have a unit of its own, such as 3 ft while everything
        /// else is in meters.
        /// </summary>
        public static bool TryRead(string text, Measure measure, out float v)
        {
            v = 0f;
            if (text == null) return false;
            text = text.Trim().ToLowerInvariant().Replace(',', '.').TrimStart('+');
            int end = text.Length;
            while (end > 0 && (text[end - 1] < '0' || text[end - 1] > '9') && text[end - 1] != '.') end--;
            double unit = UnitOf(text.Substring(end).Trim(), measure), read;
            if (double.IsNaN(unit) || !double.TryParse(text.Substring(0, end), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out read)) return false;
            v = (float)(read * unit);
            return !float.IsNaN(v) && !float.IsInfinity(v);
        }

        /// <summary>What a number with this unit is multiplied by, or NaN when it has nothing to do with this.</summary>
        private static double UnitOf(string unit, Measure measure)
        {
            if (unit.Length == 0) return 1.0;
            if (measure == Measure.None) return unit == "%" || unit == "m" || unit == "s" ? 1.0 : double.NaN;
            if (measure == Measure.Angle) return unit == "\u00B0" || unit.StartsWith("deg") ? _radians ? 1.0 / Radian : 1.0 : unit.StartsWith("rad") ? _radians ? 1.0 : Radian : double.NaN;
            double meters;
            switch (unit)
            {
                case "m": meters = 1.0; break;
                case "cm": meters = 0.01; break;
                case "mm": meters = 0.001; break;
                case "km": meters = 1000.0; break;
                case "ft": case "'": case "feet": case "foot": meters = Long[Feet]; break;
                case "in": case "\"": case "inch": case "inches": meters = Long[Feet] / 12.0; break;
                case "yd": case "yard": case "yards": meters = Long[Yards]; break;
                default: return double.NaN;
            }
            return meters / Long[_length];
        }
    }
}
