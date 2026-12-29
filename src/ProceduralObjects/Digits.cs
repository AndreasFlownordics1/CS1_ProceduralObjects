using System.Globalization;

namespace CS1ProceduralObjects
{
    /// <summary>Numbers in words that the old mod reads too.</summary>
    internal static class Digits
    {
        /// <summary>
        /// The old mod reads numbers the way the computer writes them. Where they have a comma in them, as on a Danish one, it takes the point in 0.25
        /// for one that stands between thousands, and reads 25. This writes 25E-2 instead, which is the same everywhere. No digit is lost.
        /// </summary>
        public static string Of(float v)
        {
            string s = v.ToString("R", CultureInfo.InvariantCulture);
            int point = s.IndexOf('.');
            if (point < 0) return s;
            int e = s.IndexOf('E'), end = e < 0 ? s.Length : e, by = (e < 0 ? 0 : int.Parse(s.Substring(e + 1), CultureInfo.InvariantCulture)) - (end - point - 1);
            string digits = (s.Substring(0, point) + s.Substring(point + 1, end - point - 1)).TrimStart('-').TrimStart('0');
            return (v < 0f ? "-" : "") + digits + (by == 0 ? "" : "E" + by.ToString(CultureInfo.InvariantCulture));
        }
    }
}
