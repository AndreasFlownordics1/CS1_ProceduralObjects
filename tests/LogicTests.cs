using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>What the panel is built on: how an object is copied and compared, numbers, colors, and what is remembered.</summary>
    internal static class LogicTests
    {
        public static void Run()
        {
            Copying();
            Sliders();
            Grains();
            Shades();
            Remembered();
            Measuring();
        }

        private static void Check(bool ok, string name) { Tests.Check(ok, name); }

        private static void Measuring()
        {
            Ruler r = new Ruler();
            r.Click(false);
            Check(r.Places.Count == 0 && !r.Back(), "nothing is measured outside the city");
            r.Point(new Vector3(1f, 2f, 3f), false, false);
            Check(r.Places.Count == 0 && r.Mouse != null, "the mouse shows where a line can begin");
            r.Click(false);
            r.Point(new Vector3(1f, 2f, 3.0005f), false, false);
            Check(r.Places.Count == 1 && !r.IsDrawing, "a line does not begin before the mouse has moved");
            r.Point(new Vector3(4f, 6f, 3f), false, false);
            int version = r.Version;
            r.Point(new Vector3(4f, 6f, 3f), false, false);
            Check(r.IsDrawing && r.Length == 5f && r.OnMap == 3f && r.Up == 4f && Math.Abs(r.Slope - 53.1301f) < 0.001f && r.Version == version, "the line follows the mouse");
            r.Click(false);
            r.Point(new Vector3(9f, 9f, 9f), true, false);
            Check(r.Places.Count == 2 && !r.IsDrawing && r.Length == 5f && r.IsCorner, "two clicks end it");
            r.Point(new Vector3(4f, 6f, 8f), false, true);
            Check(r.IsDrawing && r.HasAngle && Math.Abs(r.LastAngle - 90f) < 0.001f && r.Whole == 10f && r.Length == 5f, "it can go on");
            r.Point(null, false, true);
            Check(!r.IsDrawing && r.Length == 5f && !r.HasAngle, "over the panel only what was clicked counts");
            r.Point(new Vector3(-2f, -2f, 3f), false, true);
            Check(r.LastAngle < 0.05f, "back along the same line there is no angle");
            r.Point(new Vector3(7f, 10f, 3f), false, true);
            r.Click(true);
            Check(r.Places.Count == 3 && r.LastAngle > 179.95f && r.Whole == 10f, "and straight on it is half a turn");
            r.Point(new Vector3(0f, 0f, 0f), false, false);
            r.Click(false);
            Check(r.Places.Count == 1 && r.Back() && !r.Back(), "the next line begins alone, and can be taken back");
        }

        /// <summary>Undo is built on these. A field that is forgotten in one of them would be lost, or not be taken back.</summary>
        private static void Copying()
        {
            // A place, a group or what another mod has stored cannot be seen on the object.
            List<string> unseen = new List<string>(new string[] { "Id", "Position", "Rotation", "InGroup", "Group", "Modules" });
            foreach (FieldInfo f in typeof(StoredObject).GetFields(BindingFlags.Instance | BindingFlags.Public))
            {
                StoredObject a = new StoredObject { Asset = "a", Kind = StoredObject.Prop, Picture = "", Position = new float[3], Rotation = new float[4] }, b = a.Copy();
                Check(a.Same(b) && a.LooksLike(b), "a copy is the same");
                f.SetValue(b, Another(f.FieldType, f.GetValue(a)));
                Check(!a.Same(b) && !b.Same(a), f.Name + " counts when two objects are compared");
                Check(a.LooksLike(b) == unseen.Contains(f.Name), f.Name + " counts for how it looks, or does not");
                StoredObject c = b.Copy();
                Check(Equals(f.GetValue(c), f.GetValue(b)) && c.Same(b), f.Name + " is copied");
                a.Take(b);
                Check(Equals(f.GetValue(a), f.GetValue(b)) && a.Same(b), f.Name + " is taken over");
            }
        }

        private static object Another(Type t, object was)
        {
            if (t == typeof(string)) return was + "x";
            if (t == typeof(bool)) return !(bool)was;
            if (t == typeof(int)) return (int)was + 1;
            if (t == typeof(uint)) return (uint)was + 1u;
            if (t == typeof(byte)) return (byte)((byte)was + 1);
            if (t == typeof(float)) return (float)was + 0.001f;
            if (t == typeof(float[])) return new float[] { 1f, 2f, 3f, 4f };
            if (t == typeof(List<StoredField>)) return new List<StoredField>();
            if (t == typeof(List<StoredModule>)) return new List<StoredModule>();
            throw new Exception("The test does not know " + t + ".");
        }

        private static void Sliders()
        {
            Number even = new Number { From = 0f, To = 10f, Step = 0.5f }, both = new Number { Way = Number.Ways.FromZero, From = -50f, To = 50f, Unit = " m", Signed = true },
                growing = new Number { Way = Number.Ways.Growing, From = 0.1f, To = 100f, Step = 0.01f, Least = 0.02f, Most = 5000f };
            foreach (Number n in new Number[] { even, both, growing })
            {
                Check(Math.Abs(n.At(0f) - n.From) < 0.001f && Math.Abs(n.At(1f) - n.To) < 0.001f, n.Way + ": the ends are the ends");
                float last = float.MinValue;
                bool up = true, back = true;
                for (int i = 0; i <= 200; i++)
                {
                    float v = n.At(i / 200f);
                    up &= v >= last;
                    // A step can be longer than what the slider has moved.
                    back &= Math.Abs(n.Place(v) - i / 200f) < 0.06f;
                    last = v;
                }
                Check(up, n.Way + ": it never goes back");
                Check(back, n.Way + ": the slider stands where the number is");
            }
            Check(both.At(0.5f) == 0f, "0 is in the middle when it goes both ways");
            Check(even.Next(1f, 1) == 1.5f && even.Next(1.2f, 1) == 1.5f && even.Next(1.2f, -1) == 1f, "a step goes to the next round number");
            float x = 5f;
            for (int i = 0; i < 40; i++) x = growing.Next(x, 1);
            for (int i = 0; i < 40; i++) x = growing.Next(x, -1);
            Check(Math.Abs(x - 5f) < 0.0001f, "as many steps down as up lead back: " + x);
            Check(growing.Next(100f, 1) > 100f && growing.Keep(9000f) == 5000f, "it goes on after the end of the slider, but not for ever");
            Check(both.Show(1.234f) == "+1.23 m" && both.Show(-0.001f) == "0.00 m" && both.Show(-2f) == "-2.00 m", "numbers are written as a player would: " + both.Show(-0.001f));
            foreach (KeyValuePair<string, float> typed in new Dictionary<string, float> { { "1,5", 1.5f }, { " 2.25 m", 2.25f }, { "+3", 3f }, { "-4.5\u00B0", -4.5f }, { "50%", 50f } })
            {
                float v;
                Measure measure = typed.Key.EndsWith("m") ? Measure.Length : typed.Key.EndsWith("\u00B0") ? Measure.Angle : Measure.None;
                Check(Units.TryRead(typed.Key, measure, out v) && v == typed.Value, "\"" + typed.Key + "\" can be typed");
            }
            foreach (string wrong in new string[] { null, "", "m", "1.2.3", "abc", "NaN", "1e5" }) { float v; Check(!Units.TryRead(wrong, Measure.Length, out v), "\"" + wrong + "\" is not a number"); }
            float feet;
            Check(Units.TryRead("10 ft", Measure.Length, out feet) && Math.Abs(feet - 3.048f) < 1e-4f, "feet can be typed while the panel shows meters: " + feet);
        }

        /// <summary>The size of a text is a whole number of pixels, and the end of a slider can be the edge of a picture.</summary>
        private static void Grains()
        {
            float now = 0.5f, pixel = 0.037f, edge = 3f;
            Number n = new Number { Way = Number.Ways.Growing, From = 0.05f, To = 20f, Least = 0.001f, Most = 2000f, Step = 0.01f, Read = delegate { return now; }, Write = delegate(float v) { now = (float)Math.Round(v / pixel) * pixel; }, Grain = delegate { return pixel; } };
            bool up = true, down = true;
            for (int k = 0; k < 40; k++) { float was = now; n.Write(n.Next(n.Read(), 1)); up &= now > was; }
            float top = now;
            for (int k = 0; k < 200 && now > pixel * 1.5f; k++) { float was = now; n.Write(n.Next(n.Read(), -1)); down &= now < was; }
            Check(up && down && top > 1f && now >= pixel * 0.99f, "a step up or down always makes a difference, also when a pixel is larger than the step: " + top + " " + now);
            Number place = new Number { From = 0f, To = 100f, Step = 0.01f, Reach = delegate { return edge; } };
            Check(place.Place(3f) == 1f && place.At(1f) == 3f && Math.Abs(place.At(0.5f) - 1.5f) < 0.006f && place.Place(99f) == 1f, "a slider ends where the picture does");
            edge = 0f;
            Check(place.Place(0f) == 0f && !float.IsNaN(place.Place(5f)) && place.At(1f) <= 0.011f, "also when there is hardly any room");
            edge = 3f;
            Number feet = place.In(" ft", 1.0 / 0.3048, 1f, 1f, 0);
            Check(feet.Place(3f / 0.3048f) == 1f && Math.Abs(feet.At(1f) - 9.84f) < 0.01f, "and it ends at the same place when it is counted in feet: " + feet.At(1f));
        }

        private static void Shades()
        {
            Check(Shade.Read("#8a5C2e") == 0x8A5C2E && Shade.Read(" 85B ") == 0x8855BB && Shade.Write(0x00FF0A) == "00FF0A", "colors are read and written");
            foreach (string wrong in new string[] { null, "", "12345", "GGGGGG", "#1234567" }) Check(Shade.Read(wrong) == Shade.None, "\"" + wrong + "\" is not a color");
            bool same = true;
            for (int c = 0; c <= 0xFFFFFF; c += 4099)
            {
                float h = 0.3f, s = 0.4f, v;
                Shade.ToHue(c, ref h, ref s, out v);
                same &= Shade.FromHue(h, s, v) == c;
                same &= Shade.Of(Shade.Stored(c, 1f)) == c;
            }
            Check(same, "a color comes back from the sliders and from the city as it was");
            Check(Shade.Mix(0xFF0000, 0x0000FF, 0f) == 0xFF0000 && Shade.Mix(0xFF0000, 0x0000FF, 1f) == 0x0000FF && Shade.Mix(0xFF0000, 0x0000FF, 0.5f) == 0x800080, "half of two colors: " + Shade.Write(Shade.Mix(0xFF0000, 0x0000FF, 0.5f)));
            Check(Shade.Mix(0x102030, 0x405060, -2f) == 0x102030 && Shade.Mix(0x102030, 0x405060, 7f) == 0x405060, "a mix does not go beyond the two colors");
        }

        private static void Remembered()
        {
            string path = Path.Combine(Path.GetTempPath(), "cs1-procedural-objects-test.xml");
            List<string> log = new List<string>();
            foreach (string old in new string[] { path, path + ".new", path + ".bad" }) if (File.Exists(old)) File.Delete(old);
            Settings s = Settings.Load(path, log.Add);
            Check(log.Count == 0 && new Keys(s)[Command.Open].ToString() == "Ctrl+P" && new Keys(s)[Command.Make].ToString() == "Shift+P" && s.Has(Function.Row) && s.ShowButton && s.ForOthers, "without a file everything is as in the beginning");
            // Everything gets another value, and all of it must come back.
            FieldInfo[] all = typeof(Settings).GetFields(BindingFlags.Instance | BindingFlags.Public);
            s.Far = 2f; s.LargestPicture = 4096; s.Lengths = 1; s.AskFrom = 10; s.NewFar = 500; s.ArrowSize = 1.5f; s.ArrowStrength = 0.5f; s.Skip = 5; s.Follow = Settings.Nothing; s.Source = 2;
            Keys.Set(s, Command.Open, Press.Read("Ctrl+G"));
            Keys.Set(s, Command.Undo, new Press());
            s.Turn(Function.Row, false);
            s.Use(0x112233);
            s.Use(0x445566);
            s.See("Haneda", "12 things");
            foreach (FieldInfo f in all) if (f.FieldType == typeof(bool)) f.SetValue(s, !(bool)f.GetValue(s));
            s.PanelX = 1.5f; s.PanelY = 2.5f; s.ButtonX = 3.5f; s.ButtonY = 4.5f;
            s.Save(path);
            Settings t = Settings.Load(path, log.Add);
            foreach (FieldInfo f in all) if (!f.FieldType.IsArray) Check(Equals(f.GetValue(s), f.GetValue(t)), f.Name + " is remembered");
            Check(t.Recent.Length == 2 && t.Recent[0] == 0x445566 && t.See("Haneda", "12 things") && !t.See("Haneda", "13 things") && !t.See("Oslo", "12 things"), "and so are colors and lists");
            Keys keys = new Keys(t);
            Check(keys[Command.Open].ToString() == "Ctrl+G" && keys[Command.Undo].IsNone && keys[Command.Redo].ToString() == "Ctrl+Y", "and the keys");
            Check(keys[Command.Group].IsNone && keys.Find(Press.Read("Ctrl+G")) == Command.Open, "a key only does one thing");
            Check(!t.Has(Function.Row) && t.Has(Function.Move), "and what is turned off");
            for (int i = 0; i < 30; i++) t.Use(i);
            Check(t.Recent.Length == Settings.MostRecent && t.Recent[0] == 29, "only the latest colors are kept");

            File.WriteAllText(path, "<Settings><Far>900</Far><LargestPicture>77</LargestPicture><Keys><KeyOf Does=\"Open\" Key=\"Q+Q\"/></Keys><Skip>4096</Skip><Follow>9</Follow><Source>-3</Source><PanelX>NaN</PanelX><HasPosition>true</HasPosition><Recent><int>-5</int></Recent></Settings>");
            t = Settings.Load(path, log.Add);
            Check(log.Count == 0 && t.Far == Settings.FurthestFar && t.LargestPicture == 512 && new Keys(t)[Command.Open].ToString() == "Ctrl+P" && new Keys(t)[Command.Make].ToString() == "Shift+P" && t.Skip == 0 && t.Follow == 0 && t.Source == 0 && !t.HasPosition && t.Recent.Length == 0, "a file written by hand is put right");
            File.WriteAllText(path, "<Settings><Far>");
            t = Settings.Load(path, log.Add);
            Check(log.Count == 1 && t.Far == 1f && File.Exists(path + ".bad"), "a damaged one is kept, and everything is as in the beginning");
            foreach (string old in new string[] { path, path + ".new", path + ".bad" }) if (File.Exists(old)) File.Delete(old);
        }
    }
}
