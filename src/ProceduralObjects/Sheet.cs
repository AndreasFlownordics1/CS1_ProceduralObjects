using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// Where the texts and colored fields of an object are on its picture, and what becomes of them when the player drags them. Places are in
    /// pixels of the picture from its upper left corner, the way a city stores them. A field or a list of them is replaced and never changed,
    /// because several objects can have the same one.
    /// </summary>
    public static class Sheet
    {
        /// <summary>What is held of a field: all of it, a side, or two sides that meet in a corner.</summary>
        public const int Whole = 0, Left = 1, Right = 2, Top = 4, Bottom = 8;
        public const int Nothing = -1;
        /// <summary>The largest text, in pixels from line to line, and how far letters can be stretched.</summary>
        public const int Largest = 2000;
        public const float Narrowest = 0.02f, Widest = 50f;
        /// <summary>A field that covers as much as this of a picture lies behind everything else.</summary>
        private const float Covers = 0.9f;

        /// <summary>The box of a field on the picture. A text with nothing to see in it still has room for the player to write.</summary>
        public static Rect Box(StoredField f, Func<string, Lettering> font)
        {
            if (f.Kind == StoredField.Rectangle) return new Rect((int)f.X, (int)f.Y, f.Width, f.Height);
            int width = 0, height = (int)(f.Size * f.ScaleY);
            Lettering l = font(f.Font);
            if (l != null && !string.IsNullOrEmpty(f.Text)) l.Measure(f.Text, f.Style, (int)f.Spacing, f.Size, f.ScaleX, f.ScaleY, out width, out height);
            if (width <= 0) width = Math.Max(2, (int)(f.Size * f.ScaleX / 4f));
            height = Math.Max(1, height);
            return Painter.Quarters(f.Turn) % 2 == 1 ? new Rect((int)f.X, (int)f.Y, height, width) : new Rect((int)f.X, (int)f.Y, width, height);
        }

        /// <summary>Where the next letter of a text goes, as a line from the bottom of the letters to their top. It is a box without a width.</summary>
        /// <param name="letters">How many letters come before it.</param>
        public static Rect Caret(StoredField f, int letters, Func<string, Lettering> font)
        {
            Rect b = Box(f, font);
            Lettering l = font(f.Font);
            string text = f.Text ?? "";
            int whole = l == null ? 0 : l.Length(text, f.Style, (int)f.Spacing);
            letters = Math.Max(0, Math.Min(text.Length, letters));
            if (Lettering.IsInside(text, letters)) letters--;
            float part = whole <= 0 ? 0f : Clamp(l.Length(text, letters, f.Style, (int)f.Spacing) / (float)whole, 0f, 1f);
            switch (Painter.Quarters(f.Turn))
            {
                case 1: return new Rect(b.x, b.y + b.height * part, b.width, 0f);
                case 2: return new Rect(b.xMax - b.width * part, b.y, 0f, b.height);
                case 3: return new Rect(b.x, b.yMax - b.height * part, b.width, 0f);
                default: return new Rect(b.x + b.width * part, b.y, 0f, b.height);
            }
        }

        /// <summary>The letter that the cursor goes before when the player clicks at a place in a text.</summary>
        public static int LetterAt(StoredField f, Vector2 at, Func<string, Lettering> font)
        {
            bool lies = Painter.Quarters(f.Turn) % 2 != 0;
            int best = 0;
            float near = float.MaxValue;
            for (int i = 0; i <= (f.Text ?? "").Length; i++)
            {
                Rect c = Caret(f, i, font);
                float far = Math.Abs(lies ? at.y - c.y : at.x - c.x);
                if (far >= near) continue;
                near = far;
                best = i;
            }
            return best;
        }

        /// <summary>Whether it is so large that the player means the whole picture with it, and only a click is for the field.</summary>
        public static bool IsBehind(Rect box, Vector2 picture) { return box.width >= picture.x * Covers && box.height >= picture.y * Covers; }

        // Pointing

        /// <summary>
        /// The field at a place, or <see cref="Nothing"/>. The last one in the list lies on top. A place right before the first letter of a text or
        /// after the last one also means the text, and not the colored field behind it.
        /// </summary>
        /// <param name="below">Only fields below this one in the list. After the lowest it begins again from the top.</param>
        public static int Under(IList<StoredField> fields, Vector2 at, Vector2 near, Func<string, Lettering> font, int below)
        {
            if (fields == null) return Nothing;
            int beside = Nothing;
            for (int k = 0; k < fields.Count; k++)
            {
                int i = ((below - 1 - k) % fields.Count + fields.Count) % fields.Count;
                Rect b = Box(fields[i], font);
                // Something thin is hard to hit.
                float x = Math.Max(0f, near.x - b.width / 2f), y = Math.Max(0f, near.y - b.height / 2f);
                bool text = fields[i].Kind != StoredField.Rectangle;
                if (IsIn(b, at, x, y)) return text || beside < 0 ? i : beside;
                if (text && beside < 0 && IsIn(b, at, near.x, near.y)) beside = i;
            }
            return beside;
        }

        private static bool IsIn(Rect b, Vector2 at, float x, float y) { return at.x >= b.xMin - x && at.x <= b.xMax + x && at.y >= b.yMin - y && at.y <= b.yMax + y; }

        /// <summary>What is held of a box at a place, or <see cref="Nothing"/> when that is beside it.</summary>
        /// <param name="near">How close to a side counts as the side, across and up. Inside a small box it is less, so that it can still be moved.</param>
        public static int HoldAt(Rect box, Vector2 at, Vector2 near)
        {
            int across = Side(at.x, box.xMin, box.xMax, near.x), up = Side(at.y, box.yMin, box.yMax, near.y);
            return across < 0 || up < 0 ? Nothing : (across == 1 ? Left : across == 2 ? Right : 0) | (up == 1 ? Top : up == 2 ? Bottom : 0);
        }

        private static int Side(float at, float from, float to, float near)
        {
            if (at < from - near || at > to + near) return -1;
            float inside = Math.Min(near, (to - from) / 4f);
            return at <= from + inside ? 1 : at >= to - inside ? 2 : 0;
        }

        /// <summary>Where a side or a corner can be taken, as a part of the way across the box.</summary>
        public static Vector2 PlaceOf(int hold) { return new Vector2((hold & Left) != 0 ? 0f : (hold & Right) != 0 ? 1f : 0.5f, (hold & Top) != 0 ? 0f : (hold & Bottom) != 0 ? 1f : 0.5f); }

        // A new one

        /// <summary>A new text never covers more than this part of the picture from side to side.</summary>
        private const float Longest = 0.8f;

        /// <summary>A new text with its middle at a place. Its letters have the shape that the font gives them, however the picture is stretched.</summary>
        /// <param name="space">How large the part of the picture is that it has room on.</param>
        /// <param name="meters">How much a pixel of the picture covers, across and up.</param>
        /// <param name="quarters">How often it is turned to the right, so that it can be read from where the player is.</param>
        /// <param name="high">From the bottom of its letters to the top, in meters.</param>
        public static StoredField Fresh(string text, string name, int style, Vector2 at, Vector2 space, Vector2 meters, int quarters, float high, Func<string, Lettering> font)
        {
            bool lies = quarters % 2 != 0;
            float along = lies ? meters.y : meters.x, up = lies ? meters.x : meters.y, room = (lies ? space.y : space.x) * Longest;
            Lettering l = font(name);
            StoredField f = new StoredField
            {
                Kind = StoredField.Letters, Text = text, Font = name, Style = style, Spacing = l == null ? 2u : (uint)l.Spacing, Turn = Painter.Turned(quarters),
                ScaleX = along > 0f && up > 0f ? Clamp(up / along, Narrowest, Widest) : 1f, ScaleY = 1f, Size = (uint)Clamp(up > 0f ? Mathf.Round(high / up) : space.y / 4f, 1f, Largest)
            };
            Rect b = Box(f, font);
            float length = lies ? b.height : b.width;
            if (length > room) f.Size = (uint)Math.Max(1f, f.Size * room / length);
            return Centered(f, at, font);
        }

        /// <summary>A place below the other texts, when there is one where something new should go.</summary>
        /// <param name="others">The boxes of the other texts.</param>
        /// <param name="room">The part of the picture that it stays on.</param>
        public static StoredField Beside(StoredField f, IList<Rect> others, Rect room, Func<string, Lettering> font)
        {
            Rect box = Box(f, font);
            int along = Painter.Quarters(f.Turn), way = along % 2 == 0 ? 1 : 0;
            // Down for somebody who reads it.
            float sign = along == 0 || along == 3 ? 1f : -1f;
            Vector2 by = Vector2.zero;
            for (int i = 0; i <= others.Count; i++)
            {
                Rect now = new Rect(box.position + by, box.size);
                int hit = Nothing;
                for (int k = 0; k < others.Count; k++) if (now.Overlaps(others[k])) hit = k;
                if (hit < 0) return Moved(f, by);
                by[way] = sign > 0f ? others[hit].max[way] - box.min[way] : others[hit].min[way] - box.max[way];
                if (box.min[way] + by[way] < room.min[way] || box.max[way] + by[way] > room.max[way]) break;
            }
            // Everything is full, so it lies on top of the others.
            return f;
        }

        // Changing one

        public static StoredField Moved(StoredField f, Vector2 by)
        {
            StoredField n = f.Copy();
            n.X = Mathf.Round(f.X + by.x);
            n.Y = Mathf.Round(f.Y + by.y);
            return n;
        }

        /// <summary>Puts the middle of a field somewhere.</summary>
        public static StoredField Centered(StoredField f, Vector2 middle, Func<string, Lettering> font)
        {
            Rect b = Box(f, font);
            StoredField n = f.Copy();
            n.X = Mathf.Round(middle.x - b.width / 2f);
            n.Y = Mathf.Round(middle.y - b.height / 2f);
            return n;
        }

        /// <summary>Changes a field in a way that can make it larger or smaller, and lets its middle stay where it is.</summary>
        public static StoredField Around(StoredField f, Action<StoredField> change, Func<string, Lettering> font)
        {
            StoredField n = f.Copy();
            change(n);
            return Centered(n, Box(f, font).center, font);
        }

        /// <summary>Writes something else in a text.</summary>
        public static StoredField Written(StoredField f, string text, IList<Rect> others, Vector2 picture, Func<string, Lettering> font) { return Written(f, delegate(StoredField n) { n.Text = text; }, others, picture, font); }

        /// <summary>
        /// Changes a text in a way that can make it longer or taller. It goes on from where it begins, but one that lies in the middle of the
        /// picture or of another field stays in the middle. Its line stays where it is.
        /// </summary>
        /// <param name="others">The boxes of the other fields.</param>
        public static StoredField Written(StoredField f, Action<StoredField> change, IList<Rect> others, Vector2 picture, Func<string, Lettering> font)
        {
            StoredField n = f.Copy();
            change(n);
            Rect was = Box(f, font), now = Box(n, font);
            int turns = Painter.Quarters(f.Turn), along = turns % 2;
            float at = was.min[along], longer = now.size[along] - was.size[along];
            // A text that is turned twice begins at its right end, and one that is turned three times at the bottom.
            if (turns >= 2) at -= longer;
            for (int i = others.Count; i >= 0; i--)
            {
                Rect of = i == 0 ? new Rect(0f, 0f, picture.x, picture.y) : others[i - 1];
                if (IsInMiddle(was, of, along) || i == 0 && Fills(was, picture, along)) at = Mathf.Round(of.center[along] - now.size[along] / 2f);
            }
            float up = was.size[1 - along] == now.size[1 - along] ? was.min[1 - along] : Mathf.Round(was.center[1 - along] - now.size[1 - along] / 2f);
            n.X = along == 0 ? at : up;
            n.Y = along == 0 ? up : at;
            return Kept(f, n, picture, font);
        }

        /// <summary>The same field on another picture. It is as large in meters as it was, and its middle is at the same part of the picture.</summary>
        /// <param name="pixel">How many meters a pixel of the picture covers, across and up.</param>
        public static StoredField Fitted(StoredField f, Vector2 fromPicture, Vector2 toPicture, Vector2 fromPixel, Vector2 toPixel, Func<string, Lettering> font)
        {
            float x = fromPixel.x / toPixel.x, y = fromPixel.y / toPixel.y;
            bool lies = Painter.Quarters(f.Turn) % 2 != 0;
            float along = lies ? y : x, up = lies ? x : y;
            StoredField n = f.Copy();
            if (f.Kind == StoredField.Rectangle)
            {
                n.Width = (uint)Math.Max(1f, Mathf.Round(f.Width * x));
                n.Height = (uint)Math.Max(1f, Mathf.Round(f.Height * y));
                n.Border = f.Border == 0 ? 0 : (uint)Math.Max(1f, Mathf.Round(f.Border * Math.Min(x, y)));
            }
            else
            {
                n.Size = (uint)Clamp(Mathf.Round(f.Size * up), 1f, Largest);
                n.ScaleX = Clamp(f.ScaleX * along / up, Narrowest, Widest);
            }
            Vector2 middle = Box(f, font).center;
            return Centered(n, new Vector2(middle.x / fromPicture.x * toPicture.x, middle.y / fromPicture.y * toPicture.y), font);
        }

        /// <summary>
        /// A field that was on the picture as a whole is still on it with another size. When there is no room for it any more, it begins at the
        /// edge, because what is before that would come in on the other side.
        /// </summary>
        public static StoredField Kept(StoredField was, StoredField now, Vector2 picture, Func<string, Lettering> font)
        {
            Rect a = Box(was, font), b = Box(now, font);
            Vector2 by = Vector2.zero;
            for (int i = 0; i < 2; i++)
                if (a.min[i] >= 0f && a.max[i] <= picture[i] || Fills(a, picture, i))
                    by[i] = b.min[i] < 0f ? -b.min[i] : b.max[i] > picture[i] ? Mathf.Max(picture[i] - b.max[i], -b.min[i]) : 0f;
            return Moved(now, by);
        }

        /// <summary>
        /// A field that was on one side of a thing as a whole is still on it with another size, when there is room for it. On the next side there can
        /// be the same picture the other way around.
        /// </summary>
        /// <param name="side">The part of the picture that is on that side.</param>
        public static StoredField Kept(StoredField was, StoredField now, Rect side, Func<string, Lettering> font)
        {
            Rect a = Box(was, font), b = Box(now, font);
            Vector2 by = Vector2.zero;
            for (int i = 0; i < 2; i++)
                if (a.min[i] >= side.min[i] && a.max[i] <= side.max[i] && b.size[i] <= side.size[i])
                    by[i] = b.min[i] < side.min[i] ? side.min[i] - b.min[i] : b.max[i] > side.max[i] ? side.max[i] - b.max[i] : 0f;
            return Moved(now, by);
        }

        /// <summary>Whether a box reaches from one side of the picture to the other.</summary>
        private static bool Fills(Rect box, Vector2 picture, int way) { return box.min[way] <= 0f && box.max[way] >= picture[way]; }

        /// <summary>Moves a field no more than it has to, so that all of it is on the picture when there is room for it.</summary>
        public static StoredField Inside(StoredField f, Vector2 picture, Func<string, Lettering> font) { return Inside(f, new Rect(Vector2.zero, picture), font); }

        /// <summary>The same for a part of the picture.</summary>
        public static StoredField Inside(StoredField f, Rect room, Func<string, Lettering> font)
        {
            Rect b = Box(f, font);
            Vector2 by = Vector2.zero;
            for (int i = 0; i < 2; i++) if (b.size[i] <= room.size[i]) by[i] = b.min[i] < room.min[i] ? room.min[i] - b.min[i] : b.max[i] > room.max[i] ? room.max[i] - b.max[i] : 0f;
            return Moved(f, by);
        }

        /// <summary>Whether a box lies on another one, and in the middle of it one way.</summary>
        /// <param name="way">0 for across and 1 for up.</param>
        private static bool IsInMiddle(Rect box, Rect of, int way)
        {
            return box.xMin < of.xMax && box.xMax > of.xMin && box.yMin < of.yMax && box.yMax > of.yMin && Math.Abs(box.center[way] - of.center[way]) <= 1f;
        }

        /// <summary>Turns a field a quarter to the right around its middle.</summary>
        public static StoredField Turned(StoredField f, Func<string, Lettering> font)
        {
            return Around(f, delegate(StoredField n)
            {
                if (f.Kind == StoredField.Rectangle) { n.Width = f.Height; n.Height = f.Width; }
                else n.Turn = Painter.Turned(Painter.Quarters(f.Turn) + 1);
            }, font);
        }

        /// <summary>Pulls a side or a corner. What is across from it stays where it is. The letters of a text keep their shape when a corner is pulled.</summary>
        /// <param name="by">How far it has been pulled.</param>
        /// <param name="keep">A colored field keeps its shape too.</param>
        public static StoredField Pulled(StoredField f, int hold, Vector2 by, bool keep, Func<string, Lettering> font)
        {
            bool sideways = (hold & (Left | Right)) != 0, upright = (hold & (Top | Bottom)) != 0, text = f.Kind != StoredField.Rectangle;
            Rect was = Box(f, font);
            float wide = Math.Max(1f, was.width), high = Math.Max(1f, was.height);
            float w = Math.Max(1f, wide + ((hold & Left) != 0 ? -by.x : sideways ? by.x : 0f)), h = Math.Max(1f, high + ((hold & Top) != 0 ? -by.y : upright ? by.y : 0f));
            if (sideways && upright && (text || keep))
            {
                // Along the line from corner to corner.
                float grown = (w * wide + h * high) / (wide * wide + high * high);
                w = wide * grown;
                h = high * grown;
            }
            StoredField n = f.Copy();
            if (!text)
            {
                n.Width = (uint)Math.Max(1f, Mathf.Round(w));
                n.Height = (uint)Math.Max(1f, Mathf.Round(h));
            }
            else if (sideways && upright) n.Size = (uint)Clamp(Mathf.Round(f.Size * h / high), 1f, Largest);
            else
            {
                float grown = sideways ? w / wide : h / high;
                // The letters of a text that lies on its side get wider when it is pulled up or down.
                if (sideways == (Painter.Quarters(f.Turn) % 2 == 0)) n.ScaleX = Clamp(f.ScaleX * grown, Narrowest, Widest);
                else n.ScaleY = Clamp(f.ScaleY * grown, Narrowest, Widest);
            }
            Rect now = Box(n, font);
            if ((hold & Left) != 0) n.X = was.xMax - now.width;
            if ((hold & Top) != 0) n.Y = was.yMax - now.height;
            return n;
        }

        private static float Clamp(float v, float least, float most) { return v < least ? least : v > most ? most : v; }

        // Lining up

        /// <summary>
        /// How far something has to go to line up with the edges or the middle of the picture or of another field, when it is close to that.
        /// </summary>
        /// <param name="hold">The sides that are pulled. When the whole box is moved, its edges and its middle count.</param>
        /// <param name="line">Where the line is that it lies on now, across and up. Not a number when there is none.</param>
        public static Vector2 Snap(Rect box, int hold, IList<Rect> others, Vector2 picture, Vector2 near, out Vector2 line)
        {
            line = new Vector2(float.NaN, float.NaN);
            Vector2 by = Vector2.zero;
            float x = near.x, y = near.y;
            for (int i = -1; i < others.Count; i++)
            {
                Rect r = i < 0 ? new Rect(0f, 0f, picture.x, picture.y) : others[i];
                for (int k = 0; k < 3; k++)
                {
                    float toX = r.xMin + r.width * k / 2f, toY = r.yMin + r.height * k / 2f;
                    for (int m = 0; m < 3; m++)
                    {
                        if (Counts(hold, m, Left, Right)) Closer(toX, box.xMin + box.width * m / 2f, ref x, ref by.x, ref line.x);
                        if (Counts(hold, m, Top, Bottom)) Closer(toY, box.yMin + box.height * m / 2f, ref y, ref by.y, ref line.y);
                    }
                }
            }
            return by;
        }

        /// <param name="which">0 for the first side, 1 for the middle and 2 for the other side.</param>
        private static bool Counts(int hold, int which, int first, int last) { return hold == Whole || which == 0 && (hold & first) != 0 || which == 2 && (hold & last) != 0; }

        private static void Closer(float to, float at, ref float least, ref float by, ref float line)
        {
            float far = Math.Abs(to - at);
            // The first of two that are equally close is the picture's own.
            if (far > least || far == least && !float.IsNaN(line)) return;
            least = far;
            by = to - at;
            line = to;
        }

        // Changing the list

        public static List<StoredField> With(IList<StoredField> fields, int i, StoredField f)
        {
            List<StoredField> all = new List<StoredField>(fields);
            all[i] = f;
            return all;
        }

        /// <summary>Puts one more on top of all others.</summary>
        public static List<StoredField> Added(IList<StoredField> fields, StoredField f)
        {
            List<StoredField> all = fields == null ? new List<StoredField>() : new List<StoredField>(fields);
            all.Add(f);
            return all;
        }

        /// <summary>Puts one more right below the one with this number.</summary>
        public static List<StoredField> Inserted(IList<StoredField> fields, int at, StoredField f)
        {
            List<StoredField> all = fields == null ? new List<StoredField>() : new List<StoredField>(fields);
            all.Insert(Math.Max(0, Math.Min(all.Count, at)), f);
            return all;
        }

        /// <returns>Null when nothing is left, as for an object that never had any.</returns>
        public static List<StoredField> Without(IList<StoredField> fields, int i)
        {
            List<StoredField> all = new List<StoredField>(fields);
            all.RemoveAt(i);
            return all.Count == 0 ? null : all;
        }

        /// <summary>Puts a field at another place in the list. What is further on lies above.</summary>
        public static List<StoredField> Reordered(IList<StoredField> fields, int from, int to)
        {
            List<StoredField> all = new List<StoredField>(fields);
            StoredField f = all[from];
            all.RemoveAt(from);
            all.Insert(Math.Max(0, Math.Min(all.Count, to)), f);
            return all;
        }
    }
}
