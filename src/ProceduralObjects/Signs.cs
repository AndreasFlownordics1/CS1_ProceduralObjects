using System;
using System.Collections.Generic;
using System.Globalization;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>The letters and signs that are not on a keyboard, in groups, with those that a city needs most often first.</summary>
    public static class Signs
    {
        public const int Pictures = 0, Arrows = 1, Numbers = 2, Letters = 3;

        private const string Travel =
            "\u2708\U0001F68C\U0001F68D\U0001F695\U0001F696\U0001F697\U0001F6B2\U0001F687\U0001F686\U0001F684\U0001F68B\U0001F6A2\U0001F6B6\U0001F17F\U0001F6BB\U0001F6B9" +
            "\U0001F6BA\u267F\U0001F6BC\U0001F6BE\U0001F6AD\U0001F6AC\U0001F6C2\U0001F6C3\U0001F6C4\U0001F6C5\U0001F6AA\U0001F6AB\u26D4\u26A0\u260E\U0001F4DE" +
            "\U0001F4F6\U0001F4F7\U0001F3E7\U0001F4B3\U0001F3E5\U0001F3E8\U0001F3EA\U0001F3EC\U0001F3EB\U0001F3E6\U0001F3E4\U0001F3E2\U0001F3ED\U0001F3E0\u26FD\U0001F50C" +
            "\u26A1\u2615\U0001F374\U0001F354\U0001F355\U0001F37A\U0001F377\U0001F6C1\U0001F6BF\U0001F6B0\U0001F6AE\u267B\U0001F525\U0001F692\U0001F691\U0001F693" +
            "\U0001F512\U0001F511\U0001F514\U0001F3B5\U0001F3AD\U0001F3AC\U0001F3AB\U0001F381\u26BD\U0001F332\U0001F333\U0001F415\U0001F40E\u2693\u26F5\u26FA" +
            "\u26EA\u2600\u2601\u2602\u2744\u2605\u2606\u25CF\u25A0\u25B2\u25C6\u2665\u2713\u2714\u2715\u2716" +
            "\u00A9\u00AE\u2122\u20AC\u00A3\u00A5\u00B0\u2022\u2013\u2014\u2026";
        private const string Ways =
            "\u2190\u2192\u2191\u2193\u2196\u2197\u2198\u2199\u2194\u2195\u2B05\u27A1\u2B06\u2B07\u2B08\u2B09" +
            "\u2B0A\u2B0B\u2B0C\u2B0D\u2794\u279C\u27A4\u2799\u279D\u279E\u27A8\u21A9\u21AA\u21B0\u21B1\u21B2" +
            "\u21B3\u2934\u2935\u21BA\u21BB\u27F2\u27F3\U0001F503\U0001F504\U0001F448\U0001F449\U0001F446\U0001F447\u261A\u261B";

        /// <summary>All signs of a group that can be written with a font. A font with small pictures in place of letters has only one group.</summary>
        /// <param name="other">Has the signs that the font can borrow, or null.</param>
        public static List<int> In(int group, Lettering font, int style, Lettering other)
        {
            if (!font.CanBorrow) return font.All(style);
            Dictionary<int, bool> seen = new Dictionary<int, bool>();
            List<int> first = new List<int>(), rest = new List<int>();
            string known = group == Pictures ? Travel : group == Arrows ? Ways : "";
            for (int i = 0; i < known.Length; i++)
            {
                int c = Lettering.Code(known, i);
                if (c > char.MaxValue) i++;
                if (!seen.ContainsKey(c) && font.Knows(c, style)) { seen[c] = true; first.Add(c); }
            }
            Take(font.All(style), group, seen, rest);
            // Letters of other languages come from many fonts, and only those of this one are its own.
            if (other != null && group != Letters) Take(other.All(Lettering.Normal), group, seen, rest);
            rest.Sort();
            first.AddRange(rest);
            return first;
        }

        private static void Take(List<int> from, int group, Dictionary<int, bool> seen, List<int> to)
        {
            foreach (int c in from)
            {
                // What is on every keyboard, and places where each font has something else.
                if (c < 0x7f || c >= 0xe000 && c < 0xf900 || Of(c) != group || seen.ContainsKey(c)) continue;
                seen[c] = true;
                to.Add(c);
            }
        }

        /// <summary>The group of a sign. -1 for what cannot be seen by itself.</summary>
        public static int Of(int c)
        {
            if (In(c, 0x2190, 0x21ff) || c == 0x2794 || In(c, 0x2798, 0x27af) || In(c, 0x27b1, 0x27be) || In(c, 0x27f0, 0x27ff) || In(c, 0x2900, 0x297f) || In(c, 0x2b00, 0x2b4f) || In(c, 0x2b5a, 0x2bb9) || In(c, 0x1f800, 0x1f8ff)) return Arrows;
            if (In(c, 0x2460, 0x24ff) || In(c, 0x2776, 0x2793) || In(c, 0x1f100, 0x1f10c)) return Numbers;
            switch (CharUnicodeInfo.GetUnicodeCategory(char.ConvertFromUtf32(c), 0))
            {
                case UnicodeCategory.UppercaseLetter:
                case UnicodeCategory.LowercaseLetter:
                case UnicodeCategory.TitlecaseLetter:
                case UnicodeCategory.OtherLetter:
                case UnicodeCategory.ModifierLetter: return Letters;
                case UnicodeCategory.DecimalDigitNumber:
                case UnicodeCategory.LetterNumber:
                case UnicodeCategory.OtherNumber: return Numbers;
                case UnicodeCategory.NonSpacingMark:
                case UnicodeCategory.SpacingCombiningMark:
                case UnicodeCategory.EnclosingMark:
                case UnicodeCategory.Control:
                case UnicodeCategory.Format:
                case UnicodeCategory.SpaceSeparator:
                case UnicodeCategory.LineSeparator:
                case UnicodeCategory.ParagraphSeparator: return -1;
                default: return Pictures;
            }
        }

        private static bool In(int c, int first, int last) { return c >= first && c <= last; }
    }
}
