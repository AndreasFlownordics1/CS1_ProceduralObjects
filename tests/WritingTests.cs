using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>Texts and colored fields in the hand: where they are on a picture, where that is on a shape, and what becomes of them.</summary>
    internal static class WritingTests
    {
        private const int Side = 256;
        private static readonly Vector2 Picture = new Vector2(Side, Side);
        private static readonly Rect All = new Rect(0f, 0f, Side, Side);
        private static Lettering _arial;

        public static void Run()
        {
            Fonts fonts = new Fonts(delegate { return new List<string>(); }, null);
            _arial = fonts.Find(Fonts.Usual);
            if (_arial == null) return;
            Boxes();
            Holds();
            Pulls();
            Turns();
            Writes();
            Cursors();
            NewOnes();
            Fits();
            Stays();
            SignsToo(fonts);
            Lines();
            Lists();
            Shapes3D();
            Small();
        }

        private static void Check(bool ok, string name) { Tests.Check(ok, name); }
        private static Lettering Font(string name) { return _arial; }

        private static StoredField Letters(string text, float x, float y, uint size, int quarters)
        {
            return new StoredField { Kind = StoredField.Letters, Text = text, Font = "Arial", Size = size, Spacing = 3, ScaleX = 1f, ScaleY = 1f, X = x, Y = y, Turn = Painter.Turned(quarters), Color = new float[] { 1f, 1f, 1f, 1f } };
        }

        private static StoredField Field(float x, float y, uint width, uint height)
        {
            return new StoredField { Kind = StoredField.Rectangle, X = x, Y = y, Width = width, Height = height, ScaleX = 1f, ScaleY = 1f, Color = new float[] { 1f, 1f, 1f, 1f } };
        }

        /// <summary>The box around everything that is painted, or nothing.</summary>
        private static Rect Painted(params StoredField[] fields)
        {
            Color32[] colors = new Color32[Side * Side];
            Painter.Paint(colors, Side, Side, new List<StoredField>(fields), Font);
            int left = Side, right = 0, top = Side, bottom = 0;
            for (int i = 0; i < colors.Length; i++)
            {
                if (colors[i].r == 0) continue;
                int x = i % Side, y = Side - 1 - i / Side;
                left = Math.Min(left, x);
                right = Math.Max(right, x + 1);
                top = Math.Min(top, y);
                bottom = Math.Max(bottom, y + 1);
            }
            return right == 0 ? new Rect() : Rect.MinMaxRect(left, top, right, bottom);
        }

        private static bool Same(Rect a, Rect b, float by) { return Math.Abs(a.xMin - b.xMin) <= by && Math.Abs(a.xMax - b.xMax) <= by && Math.Abs(a.yMin - b.yMin) <= by && Math.Abs(a.yMax - b.yMax) <= by; }
        private static bool Near(Vector2 a, Vector2 b, float by) { return Math.Abs(a.x - b.x) <= by && Math.Abs(a.y - b.y) <= by; }
        private static bool Near(Vector3 a, Vector3 b) { return (a - b).magnitude < 0.001f; }

        private static void Boxes()
        {
            StoredField f = Field(20f, 30f, 50, 12);
            Check(Same(Sheet.Box(f, Font), Painted(f), 0f), "the box of a colored field is where it is painted");
            bool inside = true, close = true;
            for (int q = 0; q < 4; q++)
            {
                // From the top of an l to the end of a g there is hardly any room left in the box.
                StoredField t = Letters("Alg", 60f, 70f, 80, q);
                Rect box = Sheet.Box(t, Font), seen = Painted(t);
                inside &= seen.xMin >= box.xMin && seen.xMax <= box.xMax && seen.yMin >= box.yMin && seen.yMax <= box.yMax;
                close &= Same(box, seen, 9f) && box.width > box.height == (q % 2 == 0);
            }
            Check(inside && close, "the box of a text is where it is painted, however it is turned");
            bool above = true, whole = true;
            for (int q = 0; q < 4; q++)
            {
                StoredField t = Letters("\u00C5lg", 60f, 70f, 80, q), plain = Letters("Alg", 60f, 70f, 80, q);
                Rect box = Sheet.Box(t, Font), seen = Painted(t), without = Painted(plain);
                // The side where the top of the letters is.
                float over = q == 0 ? box.yMin - seen.yMin : q == 1 ? seen.xMax - box.xMax : q == 2 ? seen.yMax - box.yMax : box.xMin - seen.xMin;
                above &= over > 8f && over < 20f;
                // Everything else is where it was.
                whole &= q == 0 ? seen.yMax == without.yMax : q == 1 ? seen.xMin == without.xMin : q == 2 ? seen.yMin == without.yMin : seen.xMax == without.xMax;
            }
            Check(above && whole, "the ring of a capital letter is painted above the box, however it is turned");
            Rect edge = Painted(Letters("\u00C5", 60f, 0f, 80, 0)), left = Painted(Letters("\u00C5", 0f, 60f, 80, 3));
            Check(edge.yMax < 90f && left.xMax < 90f, "at the edge of the picture it does not come in on the other side: " + edge + " " + left);
            Rect empty = Sheet.Box(Letters("", 10f, 10f, 40, 0), Font);
            Check(empty.width >= 5f && empty.height == 40f, "a text with nothing in it has room to click on");
            Check(Sheet.IsBehind(new Rect(5f, 0f, 250f, 256f), Picture) && !Sheet.IsBehind(new Rect(0f, 100f, 256f, 60f), Picture), "a field over the whole picture lies behind the others");
        }

        private static void Holds()
        {
            Vector2 near = new Vector2(8f, 8f);
            Rect box = new Rect(100f, 100f, 80f, 40f);
            Check(Sheet.HoldAt(box, new Vector2(140f, 120f), near) == Sheet.Whole, "the middle of a field is held to move it");
            Check(Sheet.HoldAt(box, new Vector2(95f, 120f), near) == Sheet.Left && Sheet.HoldAt(box, new Vector2(186f, 97f), near) == (Sheet.Right | Sheet.Top) && Sheet.HoldAt(box, new Vector2(140f, 143f), near) == Sheet.Bottom, "its sides and corners can be held from both sides");
            Check(Sheet.HoldAt(box, new Vector2(140f, 160f), near) == Sheet.Nothing && Sheet.HoldAt(box, new Vector2(80f, 120f), near) == Sheet.Nothing, "beside it there is nothing to hold");
            Check(Sheet.HoldAt(new Rect(100f, 100f, 6f, 6f), new Vector2(103f, 103f), near) == Sheet.Whole, "a tiny one can still be moved");
            List<StoredField> all = new List<StoredField> { Field(0f, 0f, 256, 256), Field(50f, 50f, 100, 100), Field(60f, 60f, 20, 2) };
            Check(Sheet.Under(all, new Vector2(200f, 200f), near, Font, all.Count) == 0 && Sheet.Under(all, new Vector2(120f, 120f), near, Font, all.Count) == 1 && Sheet.Under(all, new Vector2(70f, 65f), near, Font, all.Count) == 2, "a click finds the field on top, and a thin line too");
            Check(Sheet.Under(all, new Vector2(70f, 61f), near, Font, 2) == 1 && Sheet.Under(all, new Vector2(70f, 61f), near, Font, 1) == 0 && Sheet.Under(all, new Vector2(70f, 61f), near, Font, 0) == 2, "the next click behind it goes down one by one, and begins again at the top");
            Check(Sheet.Under(all, new Vector2(300f, 10f), near, Font, all.Count) == Sheet.Nothing && Sheet.Under(null, Vector2.zero, near, Font, 0) == Sheet.Nothing, "beside all of them there is nothing");
            // Two texts, one right below the other, on a colored field.
            all = new List<StoredField> { Field(0f, 0f, 256, 256), Letters("HH", 60f, 100f, 40, 0), Letters("HH", 60f, 60f, 40, 0) };
            Rect low = Sheet.Box(all[1], Font), high = Sheet.Box(all[2], Font);
            Check(Sheet.Under(all, new Vector2(low.xMin - 5f, low.center.y), near, Font, all.Count) == 1 && Sheet.Under(all, new Vector2(high.xMax + 5f, high.center.y), near, Font, all.Count) == 2 && Sheet.Under(all, new Vector2(low.xMin - 12f, low.center.y), near, Font, all.Count) == 0, "right before the first letter and after the last one it is still the text, and farther away the field behind it");
            Check(Sheet.Under(all, new Vector2(low.center.x, low.yMin + 2f), near, Font, all.Count) == 1 && Sheet.Under(all, new Vector2(low.center.x, high.yMax - 2f), near, Font, all.Count) == 2, "between two lines of text it is the one that the mouse is in");
            Check(Sheet.Under(all, new Vector2(low.xMin - 5f, low.center.y), near, Font, 1) == 0 && Sheet.Under(all, new Vector2(low.xMin - 5f, low.center.y), near, Font, 0) == 1, "and the next click behind it takes the field, and then the text again");
        }

        private static void Pulls()
        {
            StoredField f = Field(100f, 100f, 60, 40), g = Sheet.Pulled(f, Sheet.Right, new Vector2(15f, 99f), false, Font);
            Check(g.Width == 75 && g.Height == 40 && g.X == 100f && g.Y == 100f && f.Width == 60, "a side of a colored field goes along, and the others stay");
            g = Sheet.Pulled(f, Sheet.Left | Sheet.Top, new Vector2(-10f, 20f), false, Font);
            Check(g.X == 90f && g.Y == 120f && g.Width == 70 && g.Height == 20, "a corner takes two sides along");
            g = Sheet.Pulled(f, Sheet.Left | Sheet.Top, new Vector2(-60f, -40f), true, Font);
            Check(g.Width == 120 && g.Height == 80 && g.X == 40f && g.Y == 60f, "a colored field can keep its shape");
            g = Sheet.Pulled(f, Sheet.Left, new Vector2(500f, 0f), false, Font);
            Check(g.Width == 1 && g.X == 159f, "pulled past the other side it stops there");

            StoredField t = Letters("Gate 12", 80f, 90f, 40, 0);
            Rect was = Sheet.Box(t, Font);
            StoredField u = Sheet.Pulled(t, Sheet.Left | Sheet.Top, new Vector2(-was.width, -was.height), false, Font);
            Rect now = Sheet.Box(u, Font);
            Check(u.Size == 80 && u.ScaleX == 1f && Near(new Vector2(now.xMax, now.yMax), new Vector2(was.xMax, was.yMax), 1.5f), "a corner of a text makes the letters larger, and the corner across from it stays");
            u = Sheet.Pulled(t, Sheet.Right, new Vector2(was.width, 0f), false, Font);
            Check(u.Size == 40 && Math.Abs(u.ScaleX - 2f) < 0.001f && u.ScaleY == 1f && u.X == 80f, "a side of a text stretches the letters");
            t = Letters("Gate 12", 80f, 20f, 40, 1);
            was = Sheet.Box(t, Font);
            u = Sheet.Pulled(t, Sheet.Bottom, new Vector2(0f, was.height), false, Font);
            StoredField v = Sheet.Pulled(t, Sheet.Left, new Vector2(-was.width, 0f), false, Font);
            Check(Math.Abs(u.ScaleX - 2f) < 0.001f && u.ScaleY == 1f && u.Y == 20f && v.ScaleX == 1f && Math.Abs(v.ScaleY - 2f) < 0.001f && v.X == 40f, "that also works for a text that lies on its side");
            u = Sheet.Pulled(Letters("", 0f, 0f, 40, 0), Sheet.Right, new Vector2(1e6f, 0f), false, Font);
            Check(u.ScaleX <= Sheet.Widest && !float.IsNaN(u.ScaleX), "an empty text cannot be pulled out of the world");
        }

        private static void Turns()
        {
            StoredField f = Field(100f, 100f, 60, 40), g = f;
            StoredField t = Letters("Gate 12", 80f, 90f, 40, 0), u = t;
            Vector2 middle = Sheet.Box(f, Font).center, center = Sheet.Box(t, Font).center;
            bool stays = true;
            string turns = "";
            for (int i = 0; i < 4; i++)
            {
                g = Sheet.Turned(g, Font);
                u = Sheet.Turned(u, Font);
                turns += u.Turn;
                stays &= Near(Sheet.Box(g, Font).center, middle, 1f) && Near(Sheet.Box(u, Font).center, center, 1f) && g.Width == (i % 2 == 0 ? 40u : 60u);
            }
            Check(stays && turns == "4120", "a field is turned around its middle, with the numbers of the old mod: " + turns);
        }

        private static void Writes()
        {
            Rect[] none = new Rect[0];
            StoredField t = Letters("Gate", 20f, 30f, 40, 0), u = Sheet.Written(t, "Gate 12", none, Picture, Font);
            Check(u.X == 20f && u.Y == 30f && u.Text == "Gate 12" && t.Text == "Gate", "a text goes on from where it begins");
            t = Sheet.Centered(t, Picture / 2f, Font);
            bool middle = true;
            foreach (string s in new string[] { "Gate 1", "Gate 12", "Gate 123", "Gate 1234", "", "G", "Gate 12345" })
            {
                t = Sheet.Written(t, s, none, Picture, Font);
                middle &= Math.Abs(Sheet.Box(t, Font).center.x - Side / 2f) <= 1.5f;
            }
            Check(middle, "a text in the middle stays there while it is written");
            Rect field = new Rect(10f, 10f, 200f, 60f);
            t = Sheet.Written(Sheet.Centered(Letters("Gate", 0f, 0f, 40, 0), field.center, Font), "Gate 12", new Rect[] { field }, Picture, Font);
            Check(Near(Sheet.Box(t, Font).center, field.center, 1.5f), "and so does one in the middle of another field");
            t = Letters("Gate", 100f, 60f, 40, 3);
            Rect was = Sheet.Box(t, Font), now = Sheet.Box(Sheet.Written(t, "Gate 12", none, Picture, Font), Font);
            Check(was.yMax == now.yMax && now.yMin < was.yMin && was.xMin == now.xMin, "one that is read from below begins at the bottom");
            t = Letters("Gate", 100f, 60f, 40, 2);
            was = Sheet.Box(t, Font);
            now = Sheet.Box(Sheet.Written(t, "Gate 12", none, Picture, Font), Font);
            Check(was.xMax == now.xMax && now.xMin < was.xMin && was.yMin == now.yMin, "one that is upside down begins at the right");
        }

        /// <summary>Where the next letter goes, and which letter a click means.</summary>
        private static void Cursors()
        {
            bool ends = true, grows = true, back = true, thin = true;
            for (int q = 0; q < 4; q++)
            {
                StoredField t = Letters("Gate 12", 60f, 70f, 40, q);
                Rect box = Sheet.Box(t, Font), first = Sheet.Caret(t, 0, Font), last = Sheet.Caret(t, 7, Font);
                // Where a reader begins.
                ends &= q == 0 ? first.x == box.xMin && last.x == box.xMax : q == 1 ? first.y == box.yMin && last.y == box.yMax : q == 2 ? first.x == box.xMax && last.x == box.xMin : first.y == box.yMax && last.y == box.yMin;
                float was = -1f;
                for (int i = 0; i <= 7; i++)
                {
                    Rect c = Sheet.Caret(t, i, Font);
                    float far = (c.position - first.position).magnitude;
                    grows &= far > was;
                    was = far;
                    thin &= q % 2 == 0 ? c.width == 0f && c.height == box.height : c.height == 0f && c.width == box.width;
                    back &= Sheet.LetterAt(t, c.center, Font) == i;
                }
            }
            Check(ends && grows && thin, "the cursor goes from the beginning of a text to its end, however it is turned");
            Check(back, "a click where the cursor stands finds the same letter again");
            StoredField empty = Letters("", 10f, 10f, 40, 0);
            Check(Sheet.LetterAt(empty, new Vector2(90f, 20f), Font) == 0 && Sheet.Caret(empty, 5, Font).x == 10f, "a text with nothing in it has one place for the cursor");
        }

        private static void NewOnes()
        {
            Vector2 meters = new Vector2(0.01f, 0.01f), middle = Picture / 2f;
            StoredField f = Sheet.Fresh("Text", "Arial", Lettering.Bold, middle, Picture, meters, 0, 0.4f, Font);
            Check(f.Size == 40 && f.ScaleX == 1f && f.ScaleY == 1f && f.Spacing == 3 && f.Style == Lettering.Bold && Near(Sheet.Box(f, Font).center, middle, 1f), "a new text is as high as it was asked for, and its middle is where the player looks");
            f = Sheet.Fresh("Text", "Arial", 0, middle, Picture, new Vector2(0.04f, 0.01f), 0, 0.4f, Font);
            StoredField g = Sheet.Fresh("Text", "Arial", 0, middle, Picture, new Vector2(0.01f, 0.04f), 1, 0.4f, Font);
            Check(Math.Abs(f.ScaleX - 0.25f) < 0.001f && f.Size == 40 && Math.Abs(g.ScaleX - 0.25f) < 0.001f && g.Size == 40 && g.Turn == 4, "on a picture that is stretched its letters still have their own shape");
            f = Sheet.Fresh("Terminal 3 Departures", "Arial", 0, middle, Picture, meters, 0, 2f, Font);
            Check(Sheet.Box(f, Font).width <= Side * 0.81f && Sheet.Box(f, Font).width > Side * 0.7f, "a long one is made small enough for the picture");

            f = Sheet.Fresh("Text", "Arial", 0, middle, Picture, meters, 0, 0.4f, Font);
            Rect was = Sheet.Box(f, Font);
            StoredField below = Sheet.Beside(f, new Rect[] { was, new Rect(was.x, was.yMax, was.width, 20f) }, All, Font);
            Check(below.X == f.X && Sheet.Box(below, Font).yMin == was.yMax + 20f, "a second one goes below those that are there");
            Check(Sheet.Beside(f, new Rect[] { new Rect(0f, 0f, 256f, 256f) }, All, Font) == f, "when there is no room it lies on top of them");
            StoredField up = Sheet.Fresh("Text", "Arial", 0, middle, Picture, meters, 2, 0.4f, Font);
            was = Sheet.Box(up, Font);
            Check(Sheet.Box(Sheet.Beside(up, new Rect[] { was }, All, Font), Font).yMax == was.yMin, "below is up on the picture when the player sees it upside down");
            f = Sheet.Inside(Letters("Gate 12", 200f, -30f, 40, 0), Picture, Font);
            was = Sheet.Box(f, Font);
            Check(was.xMax == Side && was.yMin == 0f, "what hangs over the edge of the picture is moved in");
        }

        /// <summary>The same field on the picture of another object.</summary>
        private static void Fits()
        {
            Vector2 large = new Vector2(1024f, 512f), pixel = new Vector2(0.02f, 0.01f), small = new Vector2(0.01f, 0.01f);
            StoredField t = Sheet.Centered(Letters("Gate 12", 0f, 0f, 40, 0), new Vector2(64f, 128f), Font), n = Sheet.Fitted(t, Picture, large, pixel, small, Font);
            Rect a = Sheet.Box(t, Font), b = Sheet.Box(n, Font);
            Check(Math.Abs(a.width * pixel.x - b.width * small.x) < 0.03f && Math.Abs(a.height * pixel.y - b.height * small.y) < 0.02f && Near(b.center, new Vector2(256f, 256f), 2.5f), "a text on another picture is as large in the city as it was, at the same part of the picture");
            StoredField f = Field(100f, 100f, 40, 30);
            f.Border = 4;
            n = Sheet.Fitted(f, Picture, large, pixel, small, Font);
            Check(n.Width == 80 && n.Height == 30 && n.Border == 4 && f.Width == 40, "and so is a colored field");
            t = Sheet.Centered(Letters("Gate 12", 0f, 0f, 40, 1), Picture / 2f, Font);
            n = Sheet.Fitted(t, Picture, large, pixel, small, Font);
            a = Sheet.Box(t, Font);
            b = Sheet.Box(n, Font);
            Check(Math.Abs(a.width * pixel.x - b.width * small.x) < 0.03f && Math.Abs(a.height * pixel.y - b.height * small.y) < 0.03f, "also when it lies on its side");

            t = Sheet.Centered(Letters("Gate 12", 0f, 0f, 40, 0), Picture / 2f, Font);
            n = Sheet.Written(t, delegate(StoredField x) { x.Size = 60; x.Style = Lettering.Bold; }, new Rect[0], Picture, Font);
            Check(n.Size == 60 && t.Size == 40 && Near(Sheet.Box(n, Font).center, Picture / 2f, 1f), "a text in the middle that gets larger letters stays in the middle");
            List<StoredField> all = Sheet.Inserted(null, 4, f);
            Check(all.Count == 1 && Sheet.Inserted(all, 0, t)[0] == t && Sheet.Inserted(all, 1, t)[1] == t && all.Count == 1, "a new one goes to its place in the list");
        }

        /// <summary>A text that grows does not come in on the other side of the picture.</summary>
        private static void Stays()
        {
            StoredField t = Letters("Gate", 180f, 100f, 30, 0), n = Sheet.Written(t, "Gate 12", new Rect[0], Picture, Font);
            Rect a = Sheet.Box(t, Font), b = Sheet.Box(n, Font);
            Check(a.xMax <= Side && b.xMax <= Side && b.xMax > Side - 2f && b.yMin == a.yMin, "a text that reaches the edge moves away from it: " + b);
            t = Sheet.Centered(Letters("Gate", 0f, 0f, 60, 0), Picture / 2f, Font);
            n = Sheet.Written(t, "Gate 12 to 24 and 30", new Rect[0], Picture, Font);
            b = Sheet.Box(n, Font);
            Check(b.width > Side && b.xMin == 0f, "one that has no room any more begins at the edge: " + b);
            n = Sheet.Written(n, delegate(StoredField x) { x.Size = 20; }, new Rect[0], Picture, Font);
            Check(Near(Sheet.Box(n, Font).center, Picture / 2f, 1f), "and with smaller letters it is in the middle again: " + Sheet.Box(n, Font));
            for (int q = 0; q < 4; q++)
            {
                t = Letters("Gate", 4f, 4f, 40, q);
                n = Sheet.Written(t, "Gate 12", new Rect[0], Picture, Font);
                b = Sheet.Box(n, Font);
                Check(b.xMin >= 0f && b.yMin >= 0f && b.xMax <= Side && b.yMax <= Side, "turned " + q + " times it stays on the picture too: " + b);
            }
            StoredField f = Field(10f, 20f, 40, 30), g = f.Copy();
            g.Width = 80;
            Check(Sheet.Box(Sheet.Kept(f, Sheet.Around(f, delegate(StoredField x) { x.Width = 80; }, Font), Picture, Font), Font).xMin == 0f, "a field that gets wider beside the edge does not go over it");
            f.X = -5f;
            Check(Sheet.Kept(f, g, Picture, Font).X == g.X, "one that was over the edge before is left where it is");
        }

        /// <summary>Signs that are not on a keyboard. Some of them take up two places in a text.</summary>
        private static void SignsToo(Fonts fonts)
        {
            const string bus = "\U0001F68C";
            int at = 2;
            Check(Lettering.Whole("a" + bus, ref at) == "a" + bus && at == 2, "a text with a bus is whole");
            at = 2;
            Check(Lettering.Whole("a" + bus.Substring(0, 1), ref at) == "a" && at == 1, "half a bus goes away, and the cursor moves with it");
            at = 1;
            Check(Lettering.Whole("a" + bus.Substring(1) + "b", ref at) == "ab" && at == 1, "the other half too");
            Check(Lettering.Code("a" + bus, 1) == 0x1F68C && Lettering.IsInside("a" + bus, 2) && !Lettering.IsInside("a" + bus, 1) && !Lettering.IsInside("a" + bus, 3), "a bus is one letter");
            if (fonts.Signs == null) { Console.WriteLine("There is no font with signs here, so they are not tested."); return; }
            StoredField f = Letters("A" + bus + "B", 10f, 10f, 40, 0);
            Check(_arial.Has(0x1F68C, 0) && _arial.Has(0x2708, 0) && !_arial.Has(0xD83D, 0) && Painted(f).width > Painted(Letters("AB", 10f, 10f, 40, 0)).width + 20f, "it can be written with Arial");
            Check(Sheet.Caret(f, 2, Font) == Sheet.Caret(f, 1, Font) && Sheet.Caret(f, 3, Font).x > Sheet.Caret(f, 1, Font).x + 20f, "the cursor is never in the middle of it");
            bool between = true;
            for (float x = 0f; x < 120f; x += 3f) between &= Sheet.LetterAt(f, new Vector2(x, 20f), Font) != 2;
            Check(between, "and a click does not put it there");
            // As many letters as before, whatever a font has to borrow.
            Lettering own = fonts.Find("Verdana");
            List<int> pictures = Signs.In(Signs.Pictures, own, 0, fonts.Signs), arrows = Signs.In(Signs.Arrows, own, 0, fonts.Signs), numbers = Signs.In(Signs.Numbers, own, 0, fonts.Signs), letters = Signs.In(Signs.Letters, own, 0, fonts.Signs);
            Console.WriteLine("  There are " + pictures.Count + " small pictures, " + arrows.Count + " arrows, " + numbers.Count + " numbers and " + letters.Count + " letters for a text in Verdana.");
            Check(pictures[0] == 0x2708 && pictures[1] == 0x1F68C && pictures.Contains(0x1F6C4) && !pictures.Contains('!') && !pictures.Contains(0x2190), "small pictures begin with what a city needs");
            Check(arrows[0] == 0x2190 && arrows[1] == 0x2192 && arrows.Contains(0x2B05) && !arrows.Contains(0x2708), "arrows");
            Check(numbers.Contains(0x2460) && numbers.Contains(0xBD) && !numbers.Contains('1'), "numbers");
            Check(letters.Contains(0xE5) && letters.Contains(0xD8) && !letters.Contains('a') && !letters.Contains(0x3042), "letters with accents, but none that the font does not have");
            foreach (List<int> all in new List<int>[] { pictures, arrows, numbers, letters })
            {
                Dictionary<int, bool> once = new Dictionary<int, bool>();
                bool known = true;
                foreach (int c in all) { known &= !once.ContainsKey(c) && own.Knows(c, 0); once[c] = true; }
                Check(known, "each is there once, and can be written: " + all.Count);
            }
            Check(fonts.Has("Wingdings") == false || !fonts.Find("Wingdings").CanBorrow && Signs.In(Signs.Arrows, fonts.Find("Wingdings"), 0, fonts.Signs).Contains('A'), "a font of small pictures shows all that it has");
        }

        private static void Lines()
        {
            // A side that shows the upper half of the picture.
            Rect half = new Rect(0f, 0f, Picture.x, Picture.y / 2f);
            StoredField near = Field(10f, half.yMax - 30f, 20, 20), tall = Field(10f, near.Y, 20, 50), all = Field(10f, near.Y, 20, (uint)Picture.y), over = Field(10f, half.yMax - 5f, 20, 20);
            Check(Sheet.Kept(near, tall, half, Font).Y == half.yMax - 50f && Sheet.Kept(near, tall, half, Font).X == 10f, "what gets taller stays on its side of the thing");
            Check(Sheet.Kept(near, all, half, Font).Y == near.Y && Sheet.Kept(over, Field(10f, over.Y, 20, 50), half, Font).Y == over.Y, "but not when there is no room for it, or when it was not on it before");
            Vector2 line, by = Sheet.Snap(new Rect(100f, 20f, 50f, 20f), Sheet.Whole, new Rect[0], Picture, new Vector2(5f, 5f), out line);
            Check(by.x == 3f && line.x == 128f && by.y == 0f && float.IsNaN(line.y), "a field close to the middle of the picture goes there");
            by = Sheet.Snap(new Rect(33f, 77f, 50f, 20f), Sheet.Whole, new Rect[] { new Rect(30f, 100f, 90f, 40f) }, Picture, new Vector2(5f, 5f), out line);
            Check(by.x == -3f && line.x == 30f && by.y == 3f && line.y == 100f, "and to the edges of another field");
            by = Sheet.Snap(new Rect(3f, 77f, 50f, 20f), Sheet.Right, new Rect[] { new Rect(55f, 100f, 90f, 40f) }, Picture, new Vector2(5f, 5f), out line);
            Check(by.x == 2f && line.x == 55f && float.IsNaN(line.y), "only the side that is pulled counts");
        }

        private static void Lists()
        {
            StoredField a = Field(0f, 0f, 1, 1), b = Field(0f, 0f, 2, 2), c = Field(0f, 0f, 3, 3);
            List<StoredField> one = Sheet.Added(null, a), two = Sheet.Added(one, b), three = Sheet.Added(two, c);
            Check(one.Count == 1 && two.Count == 2 && three[2] == c, "a list is replaced and not changed");
            List<StoredField> up = Sheet.Reordered(three, 0, 2), down = Sheet.Reordered(three, 2, 1), over = Sheet.Reordered(three, 1, 9);
            Check(up[0] == b && up[2] == a && down[1] == c && down[2] == b && over[2] == b && three[0] == a, "a field can go up and down in it");
            Check(Sheet.Without(one, 0) == null && Sheet.Without(three, 1).Count == 2 && Sheet.With(three, 1, a)[1] == a, "without its last field an object is as if it never had any");
        }

        /// <summary>From a line in the city to the picture and back.</summary>
        private static void Shapes3D()
        {
            Patch p;
            Check(Patch.Of(new Vector3(2f, 1f, 0f), new Vector3(5f, 1f, 0f), new Vector3(2f, 3f, 0f), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), out p) && Near(p.To(new Vector2(0.5f, 2f)), new Vector3(3.5f, 5f, 0f)) && Near(p.Of(new Vector3(3.5f, 5f, 0f)), new Vector2(0.5f, 2f), 0.001f), "a place on a shape and a place on its picture lead to each other");
            Vector2 far = p.Of(new Vector3(3.5f, 5f, -7f));
            Check(Near(far, new Vector2(0.5f, 2f), 0.001f), "what is beside the shape counts as if it lay on it");
            Patch none;
            Check(!Patch.Of(Vector3.zero, Vector3.right, Vector3.up, Vector2.zero, Vector2.zero, Vector2.up, out none), "a triangle that shows a line of the picture has no places");

            // The square stands up as a plate with a front and a back, and both show the whole picture the right way round.
            Form plate = Shapes.Make(Shapes.Square);
            plate.Points = Shapes.Plate(3f, 1.5f, 0.08f);
            float at;
            bool front = Patch.Under(plate, new Vector3(1f, 1f, 9f), Vector3.back, out p, out at);
            Vector2 seen = p.At;
            Vector3 across = p.Across, up = p.Up;
            Check(!p.IsMirrored, "what is written on the front of a plate can be read there");
            Check(front && Math.Abs(at - 8.96f) < 0.01f && Near(across, new Vector3(-3f, 0f, 0f)) && Near(up, new Vector3(0f, 1.5f, 0f)), "the front of a plate shows the picture the right way round: " + across + " " + up + " " + at);
            bool back = Patch.Under(plate, new Vector3(1f, 1f, -9f), Vector3.forward, out p, out at);
            Check(back && Near(p.Across, new Vector3(3f, 0f, 0f)) && Near(p.Up, new Vector3(0f, 1.5f, 0f)) && Math.Abs(Mathf.Repeat(p.At.x, 1f) - (1f - Mathf.Repeat(seen.x, 1f))) < 0.001f, "and so does the back: " + p.Across + " " + p.Up + " " + p.At + " " + seen);
            bool shows = Patch.Showing(plate, new Vector2(0.25f, 0.5f), new Vector3(0f, 1f, 9f), Vector3.back, out p);
            Check(shows && p.Facing.z > 0.9f && Near(p.Place, new Vector3(0.75f, 0.75f, p.Place.z)), "a place on the picture is found on the side that is seen: " + p.Place);
            Vector2 meters = Patch.Meters(plate);
            Check(Near(meters, new Vector2(3f, 1.5f), 0.001f), "the picture is as wide as the plate: " + meters);
            Rect room = p.Room(plate);
            Check(Near(room.size, Vector2.one, 0.001f) && room.Contains(p.At), "a new text has all of the picture for itself: " + room);

            // A wall where the picture is repeated every two meters.
            Form wall = Shapes.Make(Shapes.Cube);
            wall.Picture = Shapes.Repeat(Shapes.Cube, wall.Points, 2);
            bool right = true;
            System.Random dice = new System.Random(5);
            for (int i = 0; i < 200; i++)
            {
                Vector3 to = new Vector3((float)dice.NextDouble() * 6f - 3f, (float)dice.NextDouble() * 6f + 1f, (float)dice.NextDouble() * 6f - 3f), from = to + new Vector3((float)dice.NextDouble() - 0.5f, (float)dice.NextDouble() - 0.5f, (float)dice.NextDouble() - 0.5f).normalized * 30f;
                right &= Patch.Under(wall, from, to - from, out p, out at) && Near(p.Place, from + (to - from) * at) && Near(p.Across.magnitude * Vector2.right + p.Up.magnitude * Vector2.up, new Vector2(2f, 2f), 0.001f);
                Vector2 met;
                right &= p.Meets(from, to - from, out met) && Near(met, p.At, 0.001f);
                Patch other;
                // The same place on the picture is on the wall many times, and the one closest to the line is the one the line meets.
                right &= Patch.Showing(wall, new Vector2(Mathf.Repeat(p.At.x, 1f), Mathf.Repeat(p.At.y, 1f)), from, to - from, out other) && Near(other.Place, p.Place) && Near(other.At, p.At, 0.001f);
            }
            Check(right, "on a wall where the picture is repeated the right one is found from everywhere");
            room = p.Room(wall);
            Check(room.width > 1f && room.height > 1f && room.Contains(p.At), "one side of it shows the picture several times: " + room);

            // Two flat halves of a pot show the same strip of the picture, and one of them the other way around. The side of it is something else.
            Form pot = new Form
            {
                Points = new Vector3[] { new Vector3(0f, 0f, 0f), new Vector3(2f, 0f, 0f), new Vector3(2f, 0f, 1f), new Vector3(0f, 0f, 1f), new Vector3(2f, 0f, 0f), new Vector3(4f, 0f, 0f), new Vector3(4f, 0f, 1f), new Vector3(2f, 0f, 1f), new Vector3(0f, -1f, 0f), new Vector3(4f, -1f, 0f), new Vector3(4f, 0f, 0f), new Vector3(0f, 0f, 0f) },
                Picture = new Vector2[] { new Vector2(0.1f, 0.2f), new Vector2(0.4f, 0.2f), new Vector2(0.4f, 0.3f), new Vector2(0.1f, 0.3f), new Vector2(0.4f, 0.2f), new Vector2(0.1f, 0.2f), new Vector2(0.1f, 0.3f), new Vector2(0.4f, 0.3f), new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 1f), new Vector2(0.5f, 1f) },
                Triangles = new int[] { 0, 2, 1, 0, 3, 2, 4, 6, 5, 4, 7, 6, 8, 10, 9, 8, 11, 10 }
            };
            Check(Patch.Under(pot, new Vector3(0.5f, 3f, 0.5f), Vector3.down, out p, out at), "the pot is seen from above");
            room = p.Room(pot);
            Check(Near(room.min, new Vector2(0.1f, 0.2f), 0.001f) && Near(room.max, new Vector2(0.4f, 0.3f), 0.001f), "a text has room on one half of the pot: " + room);
            Vector3 half = new Vector3(3f, 3f, 0.5f);
            Check(Patch.Under(pot, half, Vector3.down, out p, out at) && p.IsMirrored != Mirrored(pot, new Vector3(0.5f, 3f, 0.5f)), "the other half shows it the other way around");
            Check(Patch.Showing(pot, new Vector2(0.25f, 0.25f), half, Vector3.down, out p) && !p.IsMirrored, "a frame around a text is shown where it can be read: " + p.Place);
            Check(Patch.Readable(pot, half, Vector3.down, out p) && !p.IsMirrored && p.Facing.y > 0.9f, "a new text goes to the half where it can be read: " + p.Place);
            Check(Patch.Under(pot, new Vector3(1f, -0.5f, -3f), Vector3.forward, out p, out at) && Near(p.Room(pot).min, new Vector2(0.5f, 0.5f), 0.001f), "and on its side it is another part of the picture");
            Quaternion turn = new Quaternion(0f, 0.6f, 0f, 0.8f);
            Patch moved = p.Moved(new Vector3(10f, 20f, 30f), turn);
            Check(Near(moved.To(p.At + Vector2.one), new Vector3(10f, 20f, 30f) + turn * p.To(p.At + Vector2.one)), "a patch goes along with its object");
        }

        private static bool Mirrored(Form f, Vector3 above)
        {
            Patch p;
            float at;
            return Patch.Under(f, above, Vector3.down, out p, out at) && p.IsMirrored;
        }

        /// <summary>While a large picture is being painted on, it is shown at half its size.</summary>
        private static void Small()
        {
            List<StoredField> fields = new List<StoredField> { Field(10f, 20f, 200, 100), Letters("Gate 12", 42f, 64f, 60, 1), Letters("Älg", 100f, 130f, 100, 0) };
            fields[0].Color = new float[] { 0.1f, 0.2f, 0.6f, 0.8f };
            fields[0].Border = 6;
            fields[0].BorderColor = new float[] { 1f, 1f, 0f, 1f };
            Pixels whole = new Pixels { Width = Side, Height = Side, Colors = new Color32[Side * Side] }, half = new Pixels { Width = Side / 2, Height = Side / 2, Colors = new Color32[Side * Side / 4] };
            Painter.Paint(whole.Colors, Side, Side, fields, Font);
            Painter.Paint(half.Colors, Side / 2, Side / 2, fields.ConvertAll<StoredField>(delegate(StoredField f) { return Painter.Smaller(f, 0.5f); }), Font);
            whole = Shrink.Half(whole);
            double off = 0;
            for (int i = 0; i < half.Colors.Length; i++) off += Math.Abs(half.Colors[i].r - whole.Colors[i].r) + Math.Abs(half.Colors[i].g - whole.Colors[i].g) + Math.Abs(half.Colors[i].b - whole.Colors[i].b);
            off /= half.Colors.Length * 3;
            Check(off < 4.0, "fields on a picture of half the size look the same: " + off.ToString("0.00") + " of 255 apart");
        }
    }
}
