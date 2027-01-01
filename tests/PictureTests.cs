using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using UnityEngine;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>Pictures, and what is written and painted on them.</summary>
    internal static class PictureTests
    {
        public static void Run(string root)
        {
            Together();
            Finding();
            Filling();
            Letters();
            OtherFonts();
            Writing();
            TheirFonts();
            TheirLetters();
            TheOldArial(Path.Combine(root, "old/mod/ArialFont/arial.pofont"), Path.Combine(root, "old/cities/Haneda29.objects.bin"));
            Sizes();
            SmallCopies();
        }

        private static void Check(bool ok, string name) { Tests.Check(ok, name); }

        // Small copies of the files

        private static void SmallCopies()
        {
            foreach (System.Drawing.Imaging.PixelFormat format in new System.Drawing.Imaging.PixelFormat[] { System.Drawing.Imaging.PixelFormat.Format24bppRgb, System.Drawing.Imaging.PixelFormat.Format32bppArgb, System.Drawing.Imaging.PixelFormat.Format8bppIndexed, System.Drawing.Imaging.PixelFormat.Format4bppIndexed, System.Drawing.Imaging.PixelFormat.Format1bppIndexed })
                foreach (int[] size in new int[][] { new int[] { 200, 120 }, new int[] { 37, 211 }, new int[] { 9, 5 } })
                    using (Bitmap large = new Bitmap(size[0], size[1]))
                    {
                        System.Random random = new System.Random(size[0]);
                        for (int y = 0; y < size[1]; y++) for (int x = 0; x < size[0]; x++) large.SetPixel(x, y, System.Drawing.Color.FromArgb(x * 255 / size[0], y * 255 / size[1], x > y ? random.Next(256) : 40));
                        using (Bitmap picture = large.Clone(new Rectangle(0, 0, size[0], size[1]), format))
                        using (MemoryStream file = new MemoryStream())
                        {
                            picture.Save(file, System.Drawing.Imaging.ImageFormat.Png);
                            Pixels small = Png.Small(file.ToArray(), 64);
                            Check(small != null && Worst(picture, small) <= 1, format + " of " + size[0] + " by " + size[1] + " becomes small" + (small == null ? "" : ", off by " + Worst(picture, small)));
                        }
                    }
            Check(Png.Small(new byte[] { 255, 216, 255, 224, 0, 16 }, 64) == null && Png.Small(new byte[100], 64) == null, "what is no PNG is left to Unity");
        }

        /// <summary>How far the small copy is from the average of the pixels it stands for.</summary>
        private static int Worst(Bitmap large, Pixels small)
        {
            int worst = 0;
            long[] sums = new long[small.Colors.Length * 3];
            int[] counts = new int[small.Colors.Length];
            for (int y = 0; y < large.Height; y++)
                for (int x = 0; x < large.Width; x++)
                {
                    System.Drawing.Color c = large.GetPixel(x, y);
                    int to = (large.Height - 1 - y) * small.Height / large.Height * small.Width + x * small.Width / large.Width;
                    sums[to * 3] += c.R; sums[to * 3 + 1] += c.G; sums[to * 3 + 2] += c.B;
                    counts[to]++;
                }
            for (int i = 0; i < counts.Length; i++)
            {
                Color32 c = small.Colors[i];
                worst = Math.Max(worst, (int)Math.Max(Math.Abs(sums[i * 3] / counts[i] - c.r), Math.Max(Math.Abs(sums[i * 3 + 1] / counts[i] - c.g), Math.Abs(sums[i * 3 + 2] / counts[i] - c.b))));
            }
            return worst;
        }

        // Small pictures of things

        private static Pixels Plain(byte r, byte g, byte b, byte a) { return new Pixels { Width = 1, Height = 1, Colors = new Color32[] { new Color32(r, g, b, a) } }; }

        /// <summary>How many pixels have more of one color than of the two others, for red, green and blue.</summary>
        private static int[] Colored(Pixels p)
        {
            int[] many = new int[3];
            foreach (Color32 c in p.Colors)
                if (c.a < 128) continue;
                else if (c.r > c.g * 2 && c.r > c.b * 2) many[0]++;
                else if (c.g > c.r * 2 && c.g > c.b * 2) many[1]++;
                else if (c.b > c.r * 2 && c.b > c.g * 2) many[2]++;
            return many;
        }

        private static void Together()
        {
            Form cube = Shapes.Make(Shapes.Cube);
            Figure red = new Figure { Form = cube, Picture = Plain(255, 40, 40, 255) }, blue = new Figure { Form = cube, Picture = Plain(40, 40, 255, 255), At = new Vector3(20f, 0f, 0f) };
            int[] alone = Colored(Portrait.Of(new Figure[] { red }, 60)), both = Colored(Portrait.Of(new Figure[] { red, blue }, 60));
            Check(alone[0] > 1500 && alone[1] == 0 && alone[2] == 0, "a small picture of one thing fills most of the square: " + alone[0]);
            Check(both[0] > 200 && both[2] > 200 && both[0] < alone[0] / 2 && Math.Abs(both[0] - both[2]) < both[0] / 2, "two things stand beside each other: " + both[0] + ", " + both[2]);
            Vector3 far = new Vector3(8000f, 300f, -8000f);
            Pixels here = Portrait.Of(new Figure[] { red, blue }, 60), there;
            red.At += far;
            blue.At += far;
            there = Portrait.Of(new Figure[] { red, blue }, 60);
            Check(Array.TrueForAll(Colored(there), delegate(int n) { return Array.IndexOf(both, n) >= 0; }) && here.Colors.Length == there.Colors.Length, "it does not matter where on the map they stand");

            // A decal lies on a floor, and only the half that is painted hides it.
            Form floor = new Form { Points = new Vector3[] { new Vector3(-5f, 0f, -5f), new Vector3(5f, 0f, -5f), new Vector3(5f, 0f, 5f), new Vector3(-5f, 0f, 5f) }, Triangles = new int[] { 0, 1, 2, 0, 2, 3 }, Normals = new Vector3[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }, Picture = new Vector2[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) } };
            Pixels half = new Pixels { Width = 2, Height = 1, Colors = new Color32[] { new Color32(40, 255, 40, 255), new Color32(40, 255, 40, 0) } };
            Figure ground = new Figure { Form = floor, Picture = Plain(255, 40, 40, 255), Thin = true }, decal = new Figure { Form = floor, Picture = half, Thin = true, Nearer = 0.4f };
            int[] painted = Colored(Portrait.Of(new Figure[] { decal, ground }, 60));
            Check(painted[0] > 300 && painted[1] > 300 && Math.Abs(painted[0] - painted[1]) < painted[0] / 5, "a decal is seen on a floor, and the floor through its holes: " + painted[0] + ", " + painted[1]);
            Check(Portrait.Of(new Figure[] { new Figure { Form = new Form { Points = new Vector3[0], Triangles = new int[0], Normals = new Vector3[0], Picture = new Vector2[0] }, Picture = half } }, 60) == null, "something without a shape has no picture");
        }

        // Finding them

        private static void Finding()
        {
            string home = Path.Combine(Path.GetTempPath(), "CS1_ProceduralObjects tests");
            if (Directory.Exists(home)) Directory.Delete(home, true);
            try
            {
                Put(home, "Textures/Beton.png");
                Put(home, "Textures/walls/Red brick.png");
                Put(home, "Textures/walls/Beton.png");
                Put(home, "Textures/notes.txt");
                Put(home, "Fonts/mine/My.pofont");
                Put(home, "111/pack/ProceduralObjectsTextures.cfg", "name = Signs", "exit", "", "gone", "sub/way out");
                Put(home, "111/pack/exit.png");
                Put(home, "111/pack/sub/way out.png");
                Put(home, "222/My ProceduralObjectsTextures.cfg", "name = Beton pack", "Beton");
                Put(home, "222/Beton.png");
                Put(home, "222/deep/er/Theirs.pofont");
                PictureIndex index = new PictureIndex(new string[] { Path.Combine(home, "Textures"), Path.Combine(home, "older") }, Path.Combine(home, "Fonts"), new string[] { Path.Combine(home, "111"), Path.Combine(home, "222"), Path.Combine(home, "not there") });
                Check(index.Pictures.Count == 6 && index.Fonts.Count == 2 && index.Problems.Count == 1, "all pictures and fonts are found, and the one that is only in the list is told");
                Check(Ends(index, "LOCALFOLDER/Red brick", "walls", "Red brick.png"), "a picture of the player's own");
                Check(Ends(index, "Signs/exit", "pack", "exit.png") && Ends(index, "Signs/sub/way out", "sub", "way out.png"), "pictures from a pack");
                Check(Ends(index, "Beton pack/Beton", "222", "Beton.png"), "the same name in a pack");
                Check(Ends(index, "localfolder/BETON", "", "Beton.png"), "large and small letters do not matter to Windows");
                Check(index.Find("LOCALFOLDER/Slab") == null && index.Find("null") == null && index.Find("") == null && index.Find(null) == null && index.Find("Signs/gone") == null, "what is not there");
                Check(Ends(index, @"C:\Users\Someone\AppData\Local\Colossal Order\Cities_Skylines\ModConfig\ProceduralObjects\Red brick.png", "walls", "Red brick.png"), "a whole path from a very old city");
                Check(Ends(index, "/home/x/Cities_Skylines/ModConfig/ProceduralObjects/exit.png", "pack", "exit.png"), "and one from another kind of computer");
                Check(index.Find(@"D:\pictures\exit.png") == null, "a path from somewhere else");
            }
            finally { if (Directory.Exists(home)) Directory.Delete(home, true); }
        }

        private static void Put(string home, string file, params string[] lines)
        {
            string path = Path.Combine(home, file);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllLines(path, lines);
        }

        private static bool Ends(PictureIndex index, string name, string folder, string file)
        {
            PictureFile f = index.Find(name);
            return f != null && Path.GetFileName(f.Path) == file && (folder == "" || Path.GetFileName(Path.GetDirectoryName(f.Path)) == folder);
        }

        // Painting

        private static Color32[] White(int width, int height)
        {
            Color32[] c = new Color32[width * height];
            for (int i = 0; i < c.Length; i++) c[i] = new Color32(255, 255, 255, 90);
            return c;
        }

        private static StoredField Rectangle(float x, float y, uint width, uint height, float r, float g, float b, float a)
        {
            return new StoredField { Kind = StoredField.Rectangle, X = x, Y = y, Width = width, Height = height, Color = new float[] { r, g, b, a }, ScaleX = 1f, ScaleY = 1f };
        }

        private static List<StoredField> List(params StoredField[] fields) { return new List<StoredField>(fields); }
        private static Lettering NoFont(string name) { return null; }

        /// <summary>A pixel counted from the upper left corner, as the player sees it.</summary>
        private static Color32 At(Color32[] c, int width, int height, int x, int y) { return c[(height - 1 - y) * width + x]; }
        private static bool Is(Color32 c, int r, int g, int b) { return c.r == r && c.g == g && c.b == b && c.a == 255; }
        private static bool Untouched(Color32 c) { return c.r == 255 && c.g == 255 && c.b == 255 && c.a == 90; }

        private static void Filling()
        {
            const int W = 40, H = 30;
            Color32[] c = White(W, H);
            Painter.Paint(c, W, H, List(Rectangle(5, 3, 10, 6, 1f, 0f, 0f, 1f)), NoFont);
            Check(Is(At(c, W, H, 5, 3), 255, 0, 0) && Is(At(c, W, H, 14, 8), 255, 0, 0) && Untouched(At(c, W, H, 4, 3)) && Untouched(At(c, W, H, 15, 8)) && Untouched(At(c, W, H, 5, 2)) && Untouched(At(c, W, H, 5, 9)), "a rectangle covers its pixels and no others");

            c = White(W, H);
            Painter.Paint(c, W, H, List(Rectangle(0, 0, W, H, 0f, 0f, 1f, 1f), Rectangle(0, 0, W, H, 1f, 1f, 1f, 0.5f)), NoFont);
            Check(Is(At(c, W, H, 20, 20), 128, 128, 255), "a half see-through one on top of another");

            StoredField framed = Rectangle(2, 2, 20, 12, 0f, 1f, 0f, 1f);
            framed.Border = 3;
            framed.BorderColor = new float[] { 0f, 0f, 0f, 1f };
            c = White(W, H);
            Painter.Paint(c, W, H, List(framed), NoFont);
            Check(Is(At(c, W, H, 2, 2), 0, 0, 0) && Is(At(c, W, H, 4, 4), 0, 0, 0) && Is(At(c, W, H, 5, 5), 0, 255, 0) && Is(At(c, W, H, 21, 13), 0, 0, 0) && Is(At(c, W, H, 18, 10), 0, 255, 0), "a border inside the rectangle");

            // Many fields in Haneda29 begin above or to the left of their picture.
            c = White(W, H);
            Painter.Paint(c, W, H, List(Rectangle(-4, -5, 10, 10, 1f, 0f, 0f, 1f)), NoFont);
            Check(Is(At(c, W, H, 0, 0), 255, 0, 0) && Is(At(c, W, H, 5, 4), 255, 0, 0) && Untouched(At(c, W, H, 6, 0)) && Untouched(At(c, W, H, 0, 5)), "a rectangle that begins outside the picture");
            c = White(W, H);
            Painter.Paint(c, W, H, List(Rectangle(35, 25, 1000, 1000, 1f, 0f, 0f, 1f), Rectangle(500, 500, 10, 10, 0f, 0f, 0f, 1f), Rectangle(5, 5, 0, 0, 0f, 0f, 0f, 1f)), NoFont);
            Check(Is(At(c, W, H, 39, 29), 255, 0, 0) && Untouched(At(c, W, H, 34, 29)), "a rectangle that is larger than the picture");
            Check(!Painter.Any(null) && !Painter.Any(List(new StoredField { Kind = StoredField.Letters, Text = "" })) && Painter.Any(List(framed)), "whether there is anything to paint");

            System.Random dice = new System.Random(3);
            int wrong = 0;
            for (int n = 0; n < 2000; n++)
            {
                StoredField f = Rectangle(dice.Next(-60, 60), dice.Next(-60, 60), (uint)dice.Next(90), (uint)dice.Next(90), 0.2f, 0.9f, 0.4f, dice.Next(3) / 2f);
                f.Border = (uint)Math.Max(0, dice.Next(-20, 40));
                f.BorderColor = dice.Next(4) == 0 ? null : new float[] { 0.7f, 0f, 1f, 1f };
                c = White(W, H);
                for (int i = 0; i < c.Length; i++) c[i].r = (byte)i;
                Color32[] slow = (Color32[])c.Clone();
                Painter.Paint(c, W, H, List(f), NoFont);
                Slowly(slow, W, H, f);
                for (int i = 0; i < c.Length; i++) if (c[i].r != slow[i].r || c[i].g != slow[i].g || c[i].b != slow[i].b || c[i].a != slow[i].a) { wrong++; break; }
            }
            Check(wrong == 0, "any rectangle covers the same pixels as when each of them is asked");
        }

        /// <summary>The rule for a rectangle, one pixel at a time.</summary>
        private static void Slowly(Color32[] c, int width, int height, StoredField f)
        {
            for (int j = 0; j < f.Height; j++)
                for (int i = 0; i < f.Width; i++)
                {
                    int x = (int)f.X + i, y = height - (int)f.Y - (int)f.Height + j;
                    if (y < 0 || x >= width) continue;
                    bool edge = f.Border > 0 && (i < f.Border || j < f.Border || i >= f.Width - (long)f.Border || j >= f.Height - (long)f.Border);
                    float[] over = edge && f.BorderColor != null ? f.BorderColor : f.Color;
                    int at = y % height * width + (x % width + width) % width;
                    float[] under = { c[at].r, c[at].g, c[at].b };
                    for (int k = 0; k < 3; k++) under[k] = (float)Math.Floor(under[k] + (over[k] * 255f - under[k]) * f.Color[3] + 0.5f);
                    c[at] = new Color32((byte)under[0], (byte)under[1], (byte)under[2], 255);
                }
        }

        // Letters

        private static Lettering _arial;
        private static Lettering Arial()
        {
            if (_arial == null) _arial = new Fonts(delegate { return new List<string>(); }, null).Find("a font nobody has");
            return _arial;
        }

        private static void Letters()
        {
            string file = Environment.GetEnvironmentVariable("WINDIR") + "/Fonts/arial.ttf";
            if (!File.Exists(file)) { Console.WriteLine("No Arial here, so the letters are not tested."); return; }
            TrueType t = new TrueType(file, 0);
            Check(t.Units == 2048 && t.Step('A') == 1366 && t.Step('i') == 455 && t.Has('Å') && !t.Has('\uE123'), "Arial from Windows");
            // The letter l is a plain rectangle, so the amount of ink is known. An o has a hole, and an å is made of two parts.
            TrueType.Stroke[] l = t.Letter('l');
            float low = float.MaxValue, high = float.MinValue, bottom = float.MaxValue, top = float.MinValue;
            foreach (TrueType.Stroke s in l) { s.Reach(ref low, ref high); bottom = Math.Min(bottom, Math.Min(s.Y0, s.Y2)); top = Math.Max(top, Math.Max(s.Y0, s.Y2)); }
            foreach (float size in new float[] { 7.3f, 50f, 333.3f })
            {
                float scale = size / t.Units, expected = (high - low) * (top - bottom) * scale * scale;
                Check(Math.Abs(Sum(t, 'l', size) / expected - 1f) < 0.001f, "the letter l has the right amount of ink at size " + size);
            }
            Check(Sum(t, 'o', 100f) < 0.75f * Disc(t, 'o', 100f) && Sum(t, 'å', 100f) > Sum(t, 'a', 100f) * 1.05f, "letters with holes and accents");
            Check(Math.Abs(Sum(t, 'g', 200f) / Sum(t, 'g', 50f) - 16f) < 0.02f, "a letter four times as large has sixteen times the ink");
        }

        /// <summary>All other fonts of the computer.</summary>
        private static void OtherFonts()
        {
            Dictionary<string, Installed.Family> all = Installed.All;
            Console.WriteLine("  " + Installed.Files + " font files were looked through in " + Installed.Took + " ms, and there are " + all.Count + " fonts.");
            if (!all.ContainsKey("Verdana") || !all.ContainsKey("Wingdings") || !all.ContainsKey("Segoe UI Symbol")) { Console.WriteLine("The usual fonts of Windows are not here, so they are not tested."); return; }
            Fonts fonts = new Fonts(delegate { return new List<string>(); }, null);
            Check(fonts.Has("verdana") && !fonts.Has("a font nobody has") && fonts.Find("a font nobody has") == fonts.Find("Arial") && fonts.Names().Contains("Verdana") && fonts.Names().Contains("Arial"), "a font of the computer is found by its name");
            Lettering verdana = fonts.Find("Verdana"), arial = fonts.Find("Arial"), signs = fonts.Find("Wingdings"), pictures = fonts.Find("Segoe UI Symbol");
            Check(verdana.HasStyle(Lettering.Bold) && verdana.HasStyle(Lettering.Italic) && !signs.HasStyle(Lettering.Bold) && signs.HasStyle(Lettering.Normal), "it has the styles that Windows has for it");
            bool same = true, bold = true;
            foreach (string name in new string[] { "Verdana", "Times New Roman", "Segoe UI", "Impact", "Consolas" })
            {
                if (!fonts.Has(name)) continue;
                int[] a = Inked("HEH", fonts.Find(name), 0), b = Inked("HEH", arial, 0);
                same &= Math.Abs(a[1] - b[1]) <= 1 && Math.Abs(a[3] - b[3]) <= 1;
                if (fonts.Find(name).HasStyle(Lettering.Bold)) bold &= fonts.Find(name).Length("Gate", Lettering.Bold, 3) != fonts.Find(name).Length("Gate", 0, 3) || name == "Consolas";
            }
            Check(same, "capital letters are as high in every font");
            Check(bold, "bold letters have a width of their own");
            // The one who drew a font for programs gave all letters the same room.
            Lettering even = fonts.Has("Consolas") ? fonts.Find("Consolas") : null;
            Check(even == null || Math.Abs(even.Length("iiiiiiiiiii", 0, 3) - even.Length("i", 0, 3) - even.Length("WWWWWWWWWWW", 0, 3) + even.Length("W", 0, 3)) <= 2, "letters stand as far from each other as in other programs");
            Check(verdana.Length("Gate", 0, 6) == verdana.Length("Gate", 0, 3) + 12, "more room between them is added to that");
            Check(signs.Has('A', 0) && signs.All(0).Contains('A') && pictures.Has('\u2708', 0) && pictures.All(0).Contains('\u2708') && pictures.All(0).Count > 1000 && arial.All(0).Contains('\u00E6'), "signs are found, such as a plane: " + pictures.All(0).Count);
            char lent = '\u2192';
            Lettering plain = fonts.Has("Bahnschrift") ? fonts.Find("Bahnschrift") : null;
            Check(plain == null || plain.Has(lent, 0) && Inked("" + lent, plain, 0)[2] > 0, "a letter that a font does not have is taken from Arial");
            int broken = 0;
            System.Diagnostics.Stopwatch time = System.Diagnostics.Stopwatch.StartNew();
            foreach (string name in all.Keys)
            {
                try { if (fonts.Find(name).Write("Gate 12", 0, 3, 40, 1f, 1f) == null) broken++; }
                catch (Exception e) { broken++; Console.WriteLine("  " + name + ": " + e.Message); }
            }
            Console.WriteLine("  A text in each of them takes " + (time.Elapsed.TotalMilliseconds / all.Count).ToString("0.0") + " ms.");
            Check(broken == 0 && fonts.Problems.Count == 0, "every font can be used: " + broken + " of " + all.Count + " cannot " + string.Join(", ", fonts.Problems.ToArray()));
        }

        /// <summary>The box around the ink of a text.</summary>
        private static int[] Inked(string text, Lettering font, int style)
        {
            const int W = 1024, H = 256;
            Color32[] c = White(W, H);
            StoredField f = Words(text, 100, 60, 100);
            f.Style = style;
            Painter.Paint(c, W, H, List(f), delegate { return font; });
            return Box(c, W, H);
        }

        private static float Sum(TrueType t, char c, float size)
        {
            Ink ink = new Ink((int)(size * 2f) + 4, (int)(size * 2f) + 4);
            ink.Draw(t.Letter(c), size / t.Units, size / t.Units, size * 0.4f + 0.3f, size * 0.5f + 0.4f);
            float sum = 0f;
            foreach (float f in ink.Take()) sum += f;
            return sum;
        }

        private static float Disc(TrueType t, char c, float size)
        {
            float low = float.MaxValue, high = float.MinValue;
            foreach (TrueType.Stroke s in t.Letter(c)) s.Reach(ref low, ref high);
            float wide = (high - low) * size / t.Units;
            return wide * wide * 0.785f;
        }

        private static StoredField Words(string text, float x, float y, uint size)
        {
            return new StoredField { Kind = StoredField.Letters, Text = text, Font = "Arial", X = x, Y = y, Size = size, Spacing = 3, ScaleX = 1f, ScaleY = 1f, Color = new float[] { 0f, 0f, 0f, 1f } };
        }

        /// <summary>The box around everything that is not white: left, top, right and bottom, counted from the upper left corner.</summary>
        private static int[] Box(Color32[] c, int width, int height)
        {
            int[] box = { int.MaxValue, int.MaxValue, -1, -1 };
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    if (At(c, width, height, x, y).r > 200) continue;
                    box[0] = Math.Min(box[0], x);
                    box[1] = Math.Min(box[1], y);
                    box[2] = Math.Max(box[2], x);
                    box[3] = Math.Max(box[3], y);
                }
            return box;
        }

        private static bool About(int[] box, int left, int top, int right, int bottom) { return Math.Abs(box[0] - left) < 3 && Math.Abs(box[1] - top) < 3 && Math.Abs(box[2] - right) < 3 && Math.Abs(box[3] - bottom) < 3; }

        private static void Writing()
        {
            if (Arial() == null) return;
            Func<string, Lettering> font = delegate { return Arial(); };
            const int W = 512, H = 256;
            // An I of size 100: 5 of 50 pixels wide, from 2 to 39 of them below its top.
            Color32[] c = White(W, H);
            Painter.Paint(c, W, H, List(Words("I", 100, 50, 100)), font);
            Check(About(Box(c, W, H), 100, 54, 109, 127), "a letter stands where it is put");
            StoredField wide = Words("I", 100, 50, 100);
            wide.ScaleX = 3f;
            wide.ScaleY = 0.5f;
            c = White(W, H);
            Painter.Paint(c, W, H, List(wide), font);
            Check(About(Box(c, W, H), 100, 52, 129, 88), "a letter that is made wider and lower");
            for (byte turn = 1; turn <= 4; turn++)
            {
                StoredField t = Words("I", 100, 50, 100);
                t.Turn = turn;
                c = White(W, H);
                Painter.Paint(c, W, H, List(t), font);
                int quarters = Painter.Quarters(turn);
                int[] box = Box(c, W, H);
                // Its box is 16 by 100 pixels, as the space after the letter belongs to it.
                bool ok = quarters == 0 ? About(box, 100, 54, 109, 127) : quarters == 1 ? About(box, 122, 50, 195, 59) : quarters == 2 ? About(box, 106, 72, 115, 145) : About(box, 104, 56, 177, 65);
                Check(ok, "a letter turned " + quarters + " times: " + box[0] + " " + box[1] + " " + box[2] + " " + box[3]);
            }
            Check(Arial().Length("A B", 0, 3) == Arial().Length("A", 0, 3) + 17 + Arial().Length("B", 0, 3), "a space is 17 wide");
            Check(Arial().Length("AV", 0, 3) < Arial().Length("A", 0, 3) + Arial().Length("V", 0, 3) - 5 && Arial().Length("HH", 0, 3) > 2 * 29, "A and V stand closer than two H");
            Check(Arial().Write("", 0, 3, 50, 1f, 1f) == null && Arial().Write("A", 0, 3, 0, 1f, 1f) == null && Arial().Write("A", 0, 3, 4000000000, 100f, 100f) == null, "texts with nothing to see, or far too much");
            Check(Arial().Write("Ærø Å", 1, 3, 50, 1f, 1f).Width > 100, "Danish letters");
            c = White(W, H);
            Painter.Paint(c, W, H, List(Words("Taxi", -20, -10, 60), Words("Way", 480, 230, 60)), font);
            Check(Box(c, W, H)[2] == W - 1 || Box(c, W, H)[2] > 480, "texts that begin or end outside the picture");
        }

        /// <summary>A small font in the old mod's own form: three letters of 10 pixels.</summary>
        private static void TheirFonts()
        {
            string[] lines = { "name = Small one", "normal = small", "italic = smalli", "bold = smallb", "spaceWidth = 6", "defaultSpacing = 1", "charSize = 10", "characters = 41;42;0645", "krngNormalBold(0,1) = 2", "krngItalic(1,0) = -1", "ArabicCharacters(0645;41;42;41)", "something new = 5" };
            PictureFont f = new PictureFont("C:/fonts/small.pofont", lines);
            List<string> asked = new List<string>();
            bool loaded = f.Load(delegate(string path)
            {
                asked.Add(Path.GetFileName(path));
                Pixels p = new Pixels { Width = 118, Height = 10, Colors = new Color32[1180] };
                // A: from 2 to 5. B: from 0 to 9, to the very edge. The third is empty.
                for (int y = 0; y < 10; y++)
                {
                    for (int x = 2; x < 6; x++) p.Colors[y * 118 + x] = new Color32(200, 0, 0, 255);
                    for (int x = 12; x < 22; x++) p.Colors[y * 118 + x] = new Color32(0, 200, 0, 255);
                }
                return p;
            });
            Check(loaded && f.Name == "Small one" && asked.Count == 3 && asked[0] == "small.png", "a font made by somebody for the old mod");
            Check(f.Width('A', 0) == 4 && f.Width('B', 0) == 10 && f.Space == 6 && f.Spacing == 1, "its letters are cut out by their columns");
            Check(f.Length("AB", 0, 1) == 4 + 1 + 10 + 1 - 2 && f.Length("AB", 1, 1) == 14 && f.Length("BA", 2, 1) == 17 && f.Length("A?B", 0, 1) == 5 + 6 + 11, "distances from the file, and a letter it does not have");
            Check(f.Shape("\u0645", 0) == '\u0645' && f.Shape("\u0645 A\u0645", 3) == 'A', "Arabic letters change with their neighbors");
            Stamp s = f.Write("A", 0, 1, 20, 1f, 1f);
            Check(s.Width == 10 && s.Height == 20 && s.Covered[5 * 10 + 3] > 0.9f && s.Covered[5 * 10 + 9] == 0f, "it is made larger for a larger text");
            s = f.Write("BB", 0, 1, 5, 1f, 1f);
            Check(s.Width == 11 && s.Height == 5 && s.Covered[2 * 11 + 2] > 0.9f, "and smaller");
            f = new PictureFont("C:/fonts/small.pofont", new string[] { "name = Colors", "normal = c", "charSize = 10", "characters = 41;42", "disableColorOverwriting = true" });
            f.Load(delegate { Pixels p = new Pixels { Width = 118, Height = 10, Colors = new Color32[1180] }; for (int i = 0; i < 1180; i++) if (i % 118 < 5) p.Colors[i] = new Color32(10, 20, 30, 255); return p; });
            s = f.Write("A", 1, 2, 10, 1f, 1f);
            Check(s.Colors != null && s.Colors[s.Width + 1].g == 20, "a font with colors of its own");
            bool refused = false;
            try { new PictureFont("x", new string[] { "nothing = here" }); } catch (InvalidDataException) { refused = true; }
            Check(refused, "a file that is no font");
        }

        /// <summary>How close letters can stand: H, O, A, V, T, a dot and two that are joined, on squares of 40 pixels.</summary>
        private static void TheirLetters()
        {
            List<string> lines = new List<string> { "name = Shapes", "normal = shapes", "spaceWidth = 6", "defaultSpacing = 3", "charSize = 40", "characters = 48;4F;41;56;54;2E;0645;0646", "ArabicCharacters(0645;0646;0645;0646)", "krngNormal(0,1) = 7", "", "something new = 5", "" };
            PictureFont f = new PictureFont("C:/fonts/shapes.pofont", lines.ToArray());
            // How far in from the left each letter begins in a row, and how far in from the right it ends.
            Func<int, int, float>[] sides =
            {
                delegate(int c, int y) { return 0f; }, delegate(int c, int y) { return 12f - Mathf.Sqrt(144f - (y - 12) * (y - 12)); }, delegate(int c, int y) { return y / 2f; }, delegate(int c, int y) { return (24 - y) / 2f; },
                delegate(int c, int y) { return y > 20 ? 0f : 10f; }, delegate(int c, int y) { return y < 4 ? 0f : 99f; }, delegate(int c, int y) { return 5f; }, delegate(int c, int y) { return 5f; }
            };
            Func<string, Pixels> picture = delegate(string path)
            {
                if (!path.EndsWith("shapes.png")) return null;
                Pixels p = new Pixels { Width = 418, Height = 40, Colors = new Color32[418 * 40] };
                for (int c = 0; c < 8; c++)
                    for (int y = 0; y <= 24; y++)
                    {
                        float wide = c == 5 ? 5f : 24f, side = sides[c](c, y);
                        for (int x = 0; x < wide; x++) if (x >= Mathf.Floor(side) && x < wide - Mathf.Floor(side)) p.Colors[y * 418 + c * 42 + 4 + x] = new Color32(0, 0, 0, 255);
                    }
                return p;
            };
            f.Load(picture);
            int pairs;
            List<string> made = f.Fit(lines, out pairs);
            Check(made[9] == "" && made[8] == "something new = 5" && !made.Contains("krngNormal(0,1) = 7") && pairs > 0 && PictureFont.PairsIn(made) == pairs && made.Count == 10 + pairs, "the distances go to the end of the file of a font, and the other lines stay: " + pairs);
            f = new PictureFont("C:/fonts/shapes.pofont", made.ToArray());
            f.Load(picture);
            string said = "";
            foreach (string two in new string[] { "HH", "HO", "OO", "AV", "VA", "TA", "AA", "T.", "\u0645\u0646", "\u0646A" }) said += two + " " + f.Closer(two[0], two[1], 0) + " ";
            Check(f.Closer('H', 'H', 0) == 0 && f.Closer('H', 'O', 0) == 0 && f.Closer('O', 'O', 0) == 0 && f.Closer('A', 'A', 0) == 0, "straight and round letters stay where they are: " + said);
            Check(f.Closer('A', 'V', 0) >= 7 && f.Closer('A', 'V', 0) == f.Closer('V', 'A', 0) && f.Closer('T', 'A', 0) >= 5, "A and V stand closer, and T and A");
            Check(f.Closer('T', '.', 0) == 2, "a dot moves in under a T, but not so far that the next letter runs into it");
            Check(f.Closer('\u0645', '\u0646', 0) == 0 && f.Closer('\u0646', 'A', 0) == 0, "joined letters stay together");
            Check(f.Closer('A', 'V', 1) == f.Closer('A', 'V', 0) && f.Closer('A', 'V', 2) == f.Closer('A', 'V', 0), "a font with one style has the same distances when a text is bold");
            // No two letters may lie over each other.
            bool free = true;
            foreach (int a in f.All(0)) foreach (int b in f.All(0)) free &= f.Closer(a, b, 0) <= Math.Min(f.Width(a, 0), f.Width(b, 0)) / 2f;
            Check(free, "and never by more than half a letter");
        }

        /// <summary>Our Arial against the one the old mod came with, on the signs of a real city. Neither is in git.</summary>
        private static void TheOldArial(string font, string city)
        {
            if (!File.Exists(font) || !File.Exists(city) || Arial() == null) { Console.WriteLine("The old Arial is not here, so ours is not compared with it."); return; }
            PictureFont old = new PictureFont(font, File.ReadAllLines(font));
            old.Load(Read);
            int texts = 0, far = 0;
            float worst = 0f;
            Dictionary<string, bool> seen = new Dictionary<string, bool>();
            foreach (StoredObject o in Record.ReadObjects(File.ReadAllBytes(city), new List<string>()))
            {
                if (o.Fields == null) continue;
                foreach (StoredField f in o.Fields)
                {
                    if (f.Kind != StoredField.Letters || f.Font != "Arial" || string.IsNullOrEmpty(f.Text) || seen.ContainsKey(f.Text + f.Style)) continue;
                    seen[f.Text + f.Style] = true;
                    texts++;
                    float off = Math.Abs(old.Length(f.Text, f.Style, (int)f.Spacing) / (float)Arial().Length(f.Text, f.Style, (int)f.Spacing) - 1f);
                    worst = Math.Max(worst, off);
                    if (off > 0.03f) far++;
                }
            }
            Check(texts > 50 && far == 0, "texts in Arial are as long as before: " + far + " of " + texts + " are not, the worst by " + worst);
            int widths = 0;
            foreach (char c in "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789") for (int s = 0; s < 3; s++) if (old.Width(c, s) != Arial().Width(c, s)) widths++;
            Check(widths == 0, "every letter gets the room it had");
            // The distances that its maker worked out, and those that ours finds in the same pictures.
            int pairs;
            System.Diagnostics.Stopwatch time = System.Diagnostics.Stopwatch.StartNew();
            PictureFont ours = new PictureFont(font, old.Fit(File.ReadAllLines(font), out pairs).ToArray());
            long took = time.ElapsedMilliseconds;
            ours.Load(Read);
            float apart = 0f;
            int counted = 0;
            string some = "";
            const string capitals = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            foreach (char a in capitals) foreach (char b in capitals) { apart += Math.Abs(ours.Closer(a, b, 0) - Math.Max(0f, old.Closer(a, b, 0))); counted++; }
            foreach (string two in new string[] { "AV", "AT", "LT", "To", "OO", "HH", "Ty", "LY", "rn", "11", "74", "P." }) some += two + " " + old.Closer(two[0], two[1], 0) + "/" + ours.Closer(two[0], two[1], 0) + " ";
            Console.WriteLine("Theirs and ours: " + some + "On average " + (apart / counted).ToString("0.00") + " pixels apart. " + pairs + " pairs in " + took + " ms.");
            Check(apart / counted < 0.6f, "letters stand about as close as the maker of a font wants them: " + apart / counted);
        }

        private static Pixels Read(string path)
        {
            using (Bitmap b = new Bitmap(path))
            {
                Pixels p = new Pixels { Width = b.Width, Height = b.Height, Colors = new Color32[b.Width * b.Height] };
                for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++) { System.Drawing.Color c = b.GetPixel(x, b.Height - 1 - y); p.Colors[y * b.Width + x] = new Color32(c.R, c.G, c.B, c.A); }
                return p;
            }
        }

        private static void Sizes()
        {
            Pixels p = new Pixels { Width = 6, Height = 4, Colors = new Color32[24] };
            for (int i = 0; i < 24; i++) p.Colors[i] = new Color32((byte)(i % 6 * 20), (byte)(i / 6 * 20), 0, 255);
            Pixels half = Shrink.Half(p);
            Check(half.Width == 3 && half.Height == 2 && half.Colors[4].r == 50 && half.Colors[4].g == 50 && half.Colors[0].r == 10, "half the size");
            Pixels larger = Shrink.To(p, 8, 4);
            Check(larger.Width == 8 && larger.Colors[0].r == 0 && larger.Colors[7].r == 100 && larger.Colors[3].r > 40 && larger.Colors[3].r < 50, "a size the graphics card can pack");
            Pixels line = Shrink.Half(new Pixels { Width = 1, Height = 2, Colors = new Color32[] { new Color32(0, 0, 0, 0), new Color32(100, 0, 0, 0) } });
            Check(line.Width == 1 && line.Height == 1 && line.Colors[0].r == 50, "a picture of one column");
            Check(Shrink.Side(1024) == 1024 && Shrink.Side(1100) == 1024 && Shrink.Side(1400) == 2048 && Shrink.Side(768) == 1024 && Shrink.Side(500) == 512 && Shrink.Side(600) == 512 && Shrink.Side(16) == 16, "sides that can be halved all the way");
            Lettering none = null;
            Check(Painter.Reach(List(Rectangle(10, 20, 700, 300, 0, 0, 0, 1)), delegate { return none; }) == 1024 && Painter.Reach(List(Rectangle(0, 0, 512, 512, 0, 0, 0, 1)), delegate { return none; }) == 512, "the size of a picture that is not here");
        }
    }
}
