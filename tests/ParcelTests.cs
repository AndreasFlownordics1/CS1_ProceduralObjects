using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEngine;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>Objects in a file of their own. The part of the tests with the game lets the old mod itself read and write such files.</summary>
    internal static class ParcelTests
    {
        public static void Run(string cities)
        {
            Everything();
            foreach (string city in new string[] { "Coop-Bird", "Haneda29" }) OldCity(cities, city);
            FromTheOldMod();
            Broken();
            Numbers();
            Moving(Path.Combine(cities, "Haneda29.objects.bin"));
            Groups();
            Lines();
        }

        private static void Check(bool ok, string name) { Tests.Check(ok, name); }

        private static Parcel Again(Parcel p)
        {
            StringWriter s = new StringWriter();
            p.Write(s, delegate { return false; });
            return Parcel.Read(new StringReader(s.ToString()));
        }

        /// <summary>An object as it is after a file has held it. The old mod's form of file leaves out what does not mean anything.</summary>
        private static StoredObject Plain(StoredObject from)
        {
            StoredObject o = from.Copy();
            if (o.Tiling == 0) o.Tiling = 8;
            if (o.Form == StoredObject.OldForm) o.Form = StoredObject.OwnForm;
            if (o.Form == StoredObject.AssetForm) o.Points = null;
            if (o.Points != null && o.Scale != 0f && o.Scale != 1f) o.Points = Array.ConvertAll<float, float>(o.Points, delegate(float f) { return f * o.Scale; });
            o.Scale = 1f;
            o.HasPicture = o.HasPicture && PictureIndex.Names(o.Picture);
            if (!o.HasPicture) o.Picture = "";
            if (o.Fields != null && o.Fields.Count == 0) o.Fields = null;
            if (o.Fields != null)
                o.Fields = o.Fields.ConvertAll<StoredField>(delegate(StoredField was)
                {
                    StoredField f = was.Copy();
                    f.Color = f.Color ?? f.OldColor ?? new float[] { 1f, 1f, 1f, 1f };
                    f.OldColor = null;
                    f.Text = f.Text ?? "";
                    if (f.Kind == StoredField.Letters) { f.Width = f.Height = f.Border = 0; f.BorderColor = new float[] { 1f, 1f, 1f, 1f }; return f; }
                    if (f.Border == 0) f.BorderColor = new float[] { 1f, 1f, 1f, 1f };
                    f.Text = "";
                    f.Font = "Arial";
                    f.Size = 20;
                    f.Spacing = 2;
                    f.Style = f.Turn = 0;
                    f.ScaleX = f.ScaleY = 1f;
                    return f;
                });
            o.Modules = o.Modules == null ? new List<StoredModule>() : o.Modules.ConvertAll<StoredModule>(delegate(StoredModule m)
            {
                return new StoredModule { Names = m.Names, Values = Array.ConvertAll<string, string>(m.Values, Known), Position = o.Position, Rotation = o.Rotation };
            });
            return o;
        }

        /// <summary>The words of a number are not the same in the file, but the number is.</summary>
        private static string Known(string value)
        {
            string[] parts = (value ?? "").Split(new string[] { ", " }, StringSplitOptions.None);
            for (int i = 0; i < parts.Length; i++)
            {
                float f;
                if (float.TryParse(parts[i].Trim('(', ')'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f)) parts[i] = f.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
            }
            return string.Join(" ", parts);
        }

        /// <summary>Where two lists of objects differ, or null.</summary>
        private static string Different(List<StoredObject> stored, List<StoredObject> read)
        {
            foreach (StoredObject o in read) foreach (StoredModule m in o.Modules) m.Values = Array.ConvertAll<string, string>(m.Values, Known);
            return Tests.Different(stored.ConvertAll<StoredObject>(Plain), read, "objects");
        }

        private static void Everything()
        {
            // The last ones are nothing the old mod could have made.
            List<StoredObject> all = Tests.Everything().FindAll(delegate(StoredObject o) { return o.Asset != null && (o.Form != StoredObject.AssetForm || o.Kind == StoredObject.Prop); });
            all[5].Painted = new float[] { 0.5f, -2f, 1f / 3f };
            all[6].Glow = all[7].Follows = true;
            Parcel p = Parcel.Of("All of it", all), read = Again(p);
            string different = Different(p.Objects, read.Objects);
            Check(different == null && read.Lost == 0 && read.HasPlaces && !read.Stays && read.Name == "All of it" && read.Instead == null, "everything about many objects comes back from a file: " + different);

            all[1].Fields = new List<StoredField> { new StoredField { Kind = StoredField.Letters, Font = "Segoe UI Symbol", Text = " Gate = {71} m_text: \"\u00C5\" \U0001F68C ", Size = 7, Spacing = 0, Style = 2, Turn = 4, X = -0.1f, Y = 1e-7f, ScaleX = 0.1f, ScaleY = 5f, Color = new float[] { 0.1f, 0.2f, 0.3f, 1f }, BorderColor = new float[] { 1f, 1f, 1f, 1f } } };
            int right = 0;
            foreach (StoredObject o in all)
            {
                p = Parcel.Of("One", new StoredObject[] { o });
                read = Again(p);
                if (read.Lost == 0 && read.Name == "One" && (different = Different(p.Objects, read.Objects)) == null) right++;
            }
            Check(right == all.Count, "and of one at a time: " + right + " of " + all.Count + ", " + different);

            p.Stays = true;
            p.Instead = "12.A lamp = 3_Data";
            read = Again(p);
            Check(read.Stays && read.HasPlaces && read.Instead == p.Instead && read.Objects.Count == 1, "one that belongs to its place, and one that is used instead of an asset");
        }

        /// <summary>Every tenth object of a city, and all that have something written on them or move.</summary>
        private static void OldCity(string cities, string city)
        {
            string file = Path.Combine(cities, city + ".objects.bin");
            if (!File.Exists(file)) return;
            List<StoredObject> all = Record.ReadObjects(File.ReadAllBytes(file), new List<string>()), some = new List<StoredObject>();
            for (int i = 0; i < all.Count; i++) if (i % 10 == 0 || all[i].Fields != null || all[i].Modules != null && all[i].Modules.Count > 0) some.Add(all[i]);
            Stopwatch time = Stopwatch.StartNew();
            Parcel p = Parcel.Of(city, some);
            StringWriter s = new StringWriter();
            p.Write(s, delegate { return false; });
            double wrote = time.Elapsed.TotalMilliseconds;
            string text = s.ToString();
            time = Stopwatch.StartNew();
            Parcel read = Parcel.Read(new StringReader(text));
            double took = time.Elapsed.TotalMilliseconds;
            string different = Different(p.Objects, read.Objects);
            Check(different == null && read.Lost == 0, city + ": " + some.Count + " objects come back from a file: " + different);
            Console.WriteLine("  {0}: {1} objects in a file of {2:0.0} MB, written in {3:0} ms and read in {4:0} ms", city, some.Count, text.Length / 1048576.0, wrote, took);
        }

        /// <summary>What the old mod writes on a computer that has commas in its numbers.</summary>
        private const string OldOne = @"name = Gate sign
baseInfoType = PROP
basePrefabName = 1094334744.Square_Data
isPloppableAsphalt = False
customTexture = LOCALFOLDER/concrete2
renderDistance = 1400
renderDistLocked = True
rotation = (0,5, -0,5, 0,5, 0,5)
disableRecalculation = True
tilingFactor = 3
color = (0,25, 1, 0,5, 1)
flipFaces = True
disableCastShadows = False
normalsRecalc = Tolerance30
visibility = NightOnly
textParam: m_font:Century Gothic m_size:40 m_spacing:3 m_style:1 m_x:12,5 m_y:-3 m_scaleX:1 m_scaleY:0,75 m_rotation:4 m_fontcolor:(1, 0, 0,5, 1) m_text:Gate 71 
textParam: m_font:Arial m_size:20 m_spacing:2 m_style:0 m_x:0 m_y:0 m_scaleX:1 m_scaleY:1 m_fontcolor:RGBA(1.000, 0.500, 0.000) m_text:
colorRect: m_x:1,5 m_y:2 m_width:200 m_height:90 m_borderSize:3 m_borderColor:(0, 0, 0, 1) m_color:(1, 1, 1, 0,5)
colorRect: m_x:0 m_y:0 m_width:512 m_height:512 m_color:(0, 0, 1, 1)
VERTICES 2
vertex 0 = (-0,5, 1E-05, 0,3333333)
vertex 1 = (0,5, 12, -7,25)
";

        private static void FromTheOldMod()
        {
            foreach (string text in new string[] { OldOne, OldOne.Replace("\r", ""), "\uFEFF" + OldOne })
            {
                Parcel p = Parcel.Read(new StreamReader(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(text))));
                StoredObject o = p.Objects.Count == 1 ? p.Objects[0] : new StoredObject();
                Check(p.Name == "Gate sign" && p.Lost == 0 && !p.HasPlaces && !p.Stays && o.Asset == "1094334744.Square_Data" && o.Kind == "PROP" && o.HasPicture && o.Picture == "LOCALFOLDER/concrete2", "a file from the old mod: what it is made from");
                if (o.Fields == null || o.Fields.Count != 4 || o.Points == null) { Check(false, "a file from the old mod: its fields and points"); return; }
                Check(o.Tiling == 3 && o.FixedPicture && o.Flipped && !o.NoShadow && o.Smoothing == 3 && o.Visibility == 1 && o.RenderDistance == 1400f && o.FixedRenderDistance, "its choices");
                Check(Say(o.Rotation) == "0.5 -0.5 0.5 0.5" && Say(o.Color) == "0.25 1 0.5 1" && Say(o.Points) == "-0.5 1E-05 0.3333333 0.5 12 -7.25" && Say(o.Position) == "0 0 0", "numbers with commas");
                StoredField a = o.Fields[0], b = o.Fields[1], c = o.Fields[2], d = o.Fields[3];
                Check(a.Font == "Century Gothic" && a.Size == 40 && a.Spacing == 3 && a.Style == 1 && a.X == 12.5f && a.Y == -3f && a.ScaleY == 0.75f && a.Turn == 4 && Say(a.Color) == "1 0 0.5 1" && a.Text == "Gate 71 ", "a text, with the space at its end");
                Check(b.Turn == 0 && Say(b.Color) == "1 0.5 0 1" && b.Text == "" && b.Font == "Arial", "a text from before texts could be turned");
                Check(c.Kind == StoredField.Rectangle && c.X == 1.5f && c.Width == 200 && c.Height == 90 && c.Border == 3 && Say(c.BorderColor) == "0 0 0 1" && Say(c.Color) == "1 1 1 0.5" && d.Border == 0 && Say(d.Color) == "0 0 1 1", "two colored fields");
            }

            const string one = "baseInfoType = PROP\nbasePrefabName = a\n", rest = "rotation = (0, 0, 0, 1)\nORIGINALMODEL\n}\n";
            Parcel many = Parcel.Read(new StringReader("externaltype = selection\nname = Many\nOBJECT\n{\n" + one + "relativePosition = (0, 0, 0)\nparenting = 5;-1\n" + rest + "OBJECT\n{\n" + one + "relativePosition = (1,5, 0, -2,25)\nparenting = 9;5\n" + rest + "OBJECT\n{\n" + one + "relativePosition = (3, 0, 0)\nparenting = 7;-1\n" + rest + "OBJECT\n{\n" + one + "parenting = 8;4\n" + rest));
            List<StoredObject> all = many.Objects;
            Check(many.Name == "Many" && all.Count == 4 && !many.HasPlaces && !many.Stays && Say(all[1].Position) == "1.5 0 -2.25" && Say(all[2].Position) == "3 0 0", "many objects beside each other");
            Check(all[0].InGroup && all[0].Group == StoredObject.Root && all[1].InGroup && all[1].Group == 0 && !all[2].InGroup && !all[3].InGroup, "two of them in a group");
            Parcel map = Parcel.Read(new StringReader("externaltype = static\nname = Map\nOBJECT\n{\n" + one + "absPosition = (100, 60, 7)\n" + rest + "OBJECT\n{\n" + one + "absPosition = (110, 60,5, 7)\n" + rest));
            Check(map.Stays && map.HasPlaces && Say(map.Objects[1].Position) == "110 60.5 7", "objects that belong to their places on the map");
        }

        private static string Say(float[] v) { return v == null ? "none" : string.Join(" ", Array.ConvertAll<float, string>(v, delegate(float f) { return f.ToString(System.Globalization.CultureInfo.InvariantCulture); })); }

        private static void Broken()
        {
            Check(Parcel.Read(new StringReader("")).Objects.Count == 0 && Parcel.Head(new StringReader("")) == null, "a file the old mod never wrote anything in");
            string cut = OldOne.Substring(0, OldOne.IndexOf("m_text:Gate"));
            Parcel p = Parcel.Read(new StringReader(cut));
            Check(p.Objects.Count == 1 && p.Lost == 0 && p.Objects[0].Form == StoredObject.AssetForm && p.Objects[0].Points == null, "a file that ends too soon, as the old mod leaves one with the shape of its asset");
            p = Parcel.Read(new StringReader(OldOne.Substring(0, OldOne.IndexOf("vertex 1"))));
            Check(p.Objects.Count == 0 && p.Lost == 1, "one with only some of its points is not used");
            p = Parcel.Read(new StringReader("Some text\nthat has nothing = to do with it\n{\n}\n"));
            Check(p.Objects.Count == 0 && p.Name == null, "another kind of file");
            p = Parcel.Read(new StringReader("name = House\nbaseInfoType = BUILDING\nbasePrefabName = a\nORIGINALMODEL\n"));
            Check(p.Objects.Count == 0 && p.Lost == 1, "a building without its points");
            p = Parcel.Read(new StringReader("name = Odd\nbaseInfoType = PROP\nbasePrefabName = a\nrotation = (1, 2)\nrenderDistance = far\ncolor = red\nVERTICES 1\nvertex 5 = (1, 2, 3)\nvertex x = (1, 2, 3)\nvertex 0 = (1.5,2.5,3.5)\n"));
            Check(p.Objects.Count == 1 && Say(p.Objects[0].Rotation) == "0 0 0 1" && p.Objects[0].RenderDistance == 1400f && p.Objects[0].Color == null && Say(p.Objects[0].Points) == "1.5 2.5 3.5", "one that somebody has changed by hand");
        }

        /// <summary>The old mod reads numbers the way the computer does it, so there may be nothing in them that is not the same everywhere.</summary>
        private static void Numbers()
        {
            Check(Digits.Of(0.25f) == "25E-2" && Digits.Of(-0.700909257f) == "-700909257E-9" && Digits.Of(1.5e-7f) == "15E-8" && Digits.Of(-12.5f) == "-125E-1" && Digits.Of(1.25e20f) == "125E18" && Digits.Of(0f) == "0" && Digits.Of(1400f) == "1400" && Digits.Of(1e-5f) == "1E-05" && Digits.Of(1.5e10f) == "15E9", "numbers without a point: " + Digits.Of(1.25e20f) + " " + Digits.Of(1e-5f));
            System.Random dice = new System.Random(7);
            System.Globalization.CultureInfo[] languages = { new System.Globalization.CultureInfo("da-DK"), new System.Globalization.CultureInfo("en-US"), new System.Globalization.CultureInfo("de-CH"), new System.Globalization.CultureInfo("fr-FR") };
            int right = 0, plain = 0;
            for (int i = 0; i < 20000; i++)
            {
                byte[] bytes = new byte[4];
                dice.NextBytes(bytes);
                float f = i % 2 == 0 ? (float)(dice.NextDouble() * 4000 - 2000) : BitConverter.ToSingle(bytes, 0);
                if (float.IsNaN(f) || float.IsInfinity(f)) f = 1f / 3f;
                string s = Digits.Of(f);
                if (s.IndexOf('.') < 0 && s.IndexOf(',') < 0) plain++;
                if (Array.TrueForAll<System.Globalization.CultureInfo>(languages, delegate(System.Globalization.CultureInfo c) { return float.Parse(s, c) == f; })) right++;
            }
            Check(right == 20000 && plain == 20000, "they are read exactly in every language: " + right + ", " + plain);
        }

        /// <summary>A cabin alone in a file does not say where on the map it stood, but its movement does.</summary>
        private static void Moving(string city)
        {
            if (!File.Exists(city)) return;
            int cabins = 0, right = 0;
            foreach (StoredObject o in Record.ReadObjects(File.ReadAllBytes(city), new List<string>()))
            {
                Movement was = Movement.Of(o);
                if (was == null) continue;
                cabins++;
                StringWriter s = new StringWriter();
                Parcel.Of("Cabin", new StoredObject[] { o }).Write(s, delegate { return false; });
                string text = s.ToString();
                int at = text.IndexOf("absPosition"), end = text.IndexOf('\n', at);
                Parcel known = Parcel.Read(new StringReader(text)), alone = Parcel.Read(new StringReader(text.Remove(at, end - at + 1)));
                Movement a = Movement.Of(known.Objects[0]), b = Movement.Of(alone.Objects[0]);
                if (a != null && b != null && !alone.HasPlaces && a.Same(was) && (b.A - was.A).magnitude < 0.3f && (b.B - was.B).magnitude < 0.3f && b.Begins == was.Begins) right++;
            }
            Check(cabins == 29 && right == 29, "the cabins move the same way when they come from a file: " + right + " of " + cabins);
        }

        private static void Groups()
        {
            List<StoredObject> all = new List<StoredObject>();
            for (int i = 0; i < 6; i++) all.Add(new StoredObject { Id = 100 + i, Asset = "a", Kind = StoredObject.Prop, Form = StoredObject.AssetForm, Scale = 1f, Tiling = 8, Position = new float[] { i, 0f, 0f }, Rotation = new float[] { 0f, 0f, 0f, 1f }, Modules = new List<StoredModule>() });
            foreach (int i in new int[] { 1, 2, 4 }) { all[i].InGroup = true; all[i].Group = 104; }
            all[4].Group = StoredObject.Root;
            all[5].InGroup = all[3].InGroup = true;
            all[5].Group = 77;
            all[3].Group = StoredObject.Root;
            Parcel p = Again(Parcel.Of("Group", all));
            Check(!p.Objects[0].InGroup && p.Objects[1].Group == 4 && p.Objects[2].Group == 4 && p.Objects[4].Group == StoredObject.Root && p.Objects[4].InGroup && !p.Objects[5].InGroup && !p.Objects[3].InGroup, "a group stays together. One whose leader is not there leaves it, and so does a leader without others");
            Check(all[5].InGroup && all[1].Id == 101, "the objects in the city are not touched");
        }

        private static void Lines()
        {
            string[] one = OldOne.Replace("\r", "").Split('\n'), named = Parcel.Renamed(one, "Gate = 72"), used = Parcel.Used(named, "12.Lamp_Data");
            Check(named.Length == one.Length && named[0] == "name = Gate = 72" && named[5] == one[5], "another name, and nothing else is different");
            Check(used.Length == one.Length + 1 && Parcel.Head(new StringReader(string.Join("\n", used))).Instead == "12.Lamp_Data" && Parcel.Head(new StringReader(string.Join("\n", used))).Name == "Gate = 72", "used instead of an asset");
            Check(string.Join("\n", Parcel.Used(used, null)) == string.Join("\n", named) && Parcel.Used(Parcel.Used(used, "b"), "c").Length == used.Length, "and not any more");
            string many = "externaltype = selection\nname = A\nOBJECT\n{\nMODULE\n{\nname = B\n}\n}";
            Check(string.Join("\n", Parcel.Renamed(many.Split('\n'), "C")) == many.Replace("= A", "= C") && Parcel.Read(new StringReader(many)).Name == "A", "a value with the same name inside an object is left alone");
            Check(Parcel.FileName("Gate: 71/72?") == "Gate_ 71_72_.pobj" && Parcel.FileName(" ... ") == "Thing.pobj" && Parcel.FileName("\u00C5rhus H") == "\u00C5rhus H.pobj", "a name for the file");
        }
    }
}
