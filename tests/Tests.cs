using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>The mod's own logic, without Unity and the game.</summary>
    internal static class Tests
    {
        private static int _failed, _passed;
        private static readonly Random Dice = new Random(5);

        internal static void Check(bool ok, string name)
        {
            if (ok) _passed++; else { _failed++; Console.WriteLine("FAILED: " + name); }
        }

        private static int Main(string[] args)
        {
            if (args[0] == "names") { Names(args[1], args[2]); return 0; }
            Stopwatch time = Stopwatch.StartNew();
            EveryField();
            Storing();
            Unreadable();
            Numbers();
            Copies();
            OldCities(args[0], args[1]);
            ShapeTests.Run(args[2]);
            PictureTests.Run(args[2]);
            ListTests.Run(args[0]);
            LogicTests.Run();
            MovementTests.Run(args[0]);
            WritingTests.Run();
            CornerTests.Run();
            LayingTests.Run();
            ContourTests.Run();
            ParcelTests.Run(args[0]);
            KeptTests.Run();
            ModelTests.Run(args[0]);
            SharingTests.Run();
            TiesTests.Run();
            WorkerTests.Run();
            GameShapesTests.Run(args.Length > 3 ? args[3] : null);
            Console.WriteLine("{0} checks passed, {1} failed, {2} ms", _passed, _failed, time.ElapsedMilliseconds);
            return _failed == 0 ? 0 : 1;
        }

        /// <summary>Writes what a city's objects are made from, for the bench.</summary>
        private static void Names(string objects, string file)
        {
            SortedDictionary<string, bool> all = new SortedDictionary<string, bool>(StringComparer.Ordinal);
            foreach (StoredObject o in Record.ReadObjects(File.ReadAllBytes(objects), new List<string>())) all[o.Kind + "\t" + o.Asset] = true;
            File.WriteAllLines(file, new List<string>(all.Keys).ToArray());
        }

        // What the tests work with

        /// <summary>A city's file, as far as mods can see it.</summary>
        private sealed class Storage : IStorage
        {
            public readonly Dictionary<string, byte[]> All = new Dictionary<string, byte[]>();
            public int Writes;
            public string[] Names() { return new List<string>(All.Keys).ToArray(); }
            public byte[] Load(string name) { byte[] d; return All.TryGetValue(name, out d) ? d : null; }
            public void Save(string name, byte[] data) { All[name] = data; Writes++; }
            public void Erase(string name) { All.Remove(name); Writes++; }
        }

        private static float[] Some(int count)
        {
            float[] numbers = new float[count];
            for (int i = 0; i < count; i++) numbers[i] = (float)(Dice.NextDouble() * 200 - 100);
            return numbers;
        }

        private static StoredObject Object(int id)
        {
            StoredObject o = new StoredObject();
            o.Id = id;
            o.Asset = "1234." + Dice.Next(4) + "_Data";
            o.Kind = Dice.Next(3) == 0 ? StoredObject.Building : StoredObject.Prop;
            o.Picture = "";
            o.Form = StoredObject.AssetForm;
            o.Scale = 1;
            o.Tiling = 8;
            o.RenderDistance = 1400;
            o.Position = Some(3);
            o.Rotation = Some(4);
            o.Color = Some(4);
            o.Smoothing = 1;
            o.Modules = new List<StoredModule>();
            return o;
        }

        private static StoredField Field(string text)
        {
            StoredField f = new StoredField();
            f.Text = text;
            f.Kind = text == "" ? StoredField.Rectangle : StoredField.Letters;
            f.Font = "Arial";
            f.Size = 40;
            f.Spacing = 2;
            f.Width = 200;
            f.Height = 90;
            f.Border = 3;
            f.Turn = 1;
            f.Style = 3;
            f.X = 1.5f;
            f.Y = -7;
            f.ScaleX = 0.5f;
            f.ScaleY = 2;
            f.Color = Some(4);
            f.BorderColor = Some(4);
            return f;
        }

        private static StoredModule Module(int pairs)
        {
            StoredModule m = new StoredModule();
            m.Names = new string[pairs];
            m.Values = new string[pairs];
            for (int i = 0; i < pairs; i++) { m.Names[i] = "name " + i; m.Values[i] = i % 7 == 6 ? null : "værdi " + i * i; }
            return m;
        }

        /// <summary>Objects with everything the old mod can store, also things that are not in any city here.</summary>
        internal static List<StoredObject> Everything()
        {
            List<StoredObject> all = new List<StoredObject>();
            for (int i = 0; i < 40; i++) all.Add(Object(i * 3));
            StoredObject o = all[3];
            o.Form = StoredObject.OwnForm;
            o.Points = Some(24 * 3);
            o.Flipped = o.NoShadow = o.FixedPicture = o.FixedRenderDistance = true;
            o.Visibility = 2;
            o.Smoothing = 4;
            o.Layer = 4000000000;
            o.Color = null;
            o.HasPicture = true;
            o.Picture = "LOCALFOLDER/Træ 樹";
            all[4].InGroup = all[5].InGroup = true;
            all[4].Group = StoredObject.Root;
            all[5].Group = all[4].Id;
            all[6].Form = StoredObject.OldForm;
            all[6].Points = new float[0];
            all[7].Fields = new List<StoredField>();
            all[8].Fields = new List<StoredField>(new StoredField[] { Field("Gate 71") });
            all[9].Fields = new List<StoredField>(new StoredField[] { Field(""), Field("A"), Field(null) });
            all[9].Fields[1].OldColor = Some(4);
            all[9].Fields[2].Color = all[9].Fields[2].BorderColor = null;
            all[10].Fields = new List<StoredField>();
            for (int i = 0; i < 300; i++) all[10].Fields.Add(Field("number " + i));
            all[11].Modules = null;
            foreach (int pairs in new int[] { 11, 0, 1, 40, 2000 }) all[12].Modules.Add(Module(pairs));
            all[13].Asset = all[13].Kind = all[13].Picture = null;
            all[14].Picture = new string('x', 20000);
            all[15].Points = Some(3);
            return all;
        }

        /// <summary>Where two things differ, or null when they hold the same.</summary>
        internal static string Different(object a, object b, string name)
        {
            if (a == null || b == null) return a == b ? null : name;
            if (a is string || a.GetType().IsPrimitive) return a.Equals(b) ? null : name + ", " + a + " and " + b;
            IList list = a as IList;
            if (list != null)
            {
                IList other = (IList)b;
                if (list.Count != other.Count) return name + " has " + list.Count + " and " + other.Count;
                for (int i = 0; i < list.Count; i++)
                {
                    string d = Different(list[i], other[i], name + "[" + i + "]");
                    if (d != null) return d;
                }
                return null;
            }
            foreach (FieldInfo f in a.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
            {
                string d = Different(f.GetValue(a), f.GetValue(b), name + "." + f.Name);
                if (d != null) return d;
            }
            return null;
        }

        // The record of a city

        private static void EveryField()
        {
            List<string> unknown = new List<string>();
            List<StoredObject> all = Everything();
            string different = Different(all, Record.ReadObjects(Record.WriteObjects(all), unknown), "objects");
            Check(different == null && unknown.Count == 0, "every field of an object comes back: " + different);
            all.Clear();
            Check(Record.ReadObjects(Record.WriteObjects(all), unknown).Count == 0, "no objects at all");

            List<StoredLayer> layers = new List<StoredLayer>();
            for (uint i = 0; i < 3; i++) layers.Add(new StoredLayer { Id = i * 1000000000, Name = i == 1 ? null : "Layer " + i, Hidden = i == 2 });
            different = Different(layers, Record.ReadLayers(Record.WriteLayers(layers), unknown), "layers");
            Check(different == null && unknown.Count == 0, "every field of a layer comes back: " + different);
        }

        private static byte[] Joined(Storage s) { return CityRecord.Join(s); }

        private static void NoCopy(byte[] objects, byte[] layers) { throw new InvalidOperationException("There was nothing to copy."); }

        private static void Storing()
        {
            // A city without objects
            Storage city = new Storage();
            city.All["Another mod"] = new byte[] { 1, 2, 3 };
            CityRecord r = CityRecord.Load(city);
            Check(r.Problem == null && r.Objects.Count == 0 && !r.Save(city, NoCopy) && city.Writes == 0, "nothing is written in a city without objects");
            r.Objects.Add(Object(r.NewId()));
            r.Touch();
            Check(r.Save(city, NoCopy) && CityRecord.Load(city).Objects.Count == 1, "the first object is saved, and there is nothing to copy first");
            int writes = city.Writes;
            Check(!r.Save(city, NoCopy) && city.Writes == writes, "nothing is written when nothing has changed since");
            r.Touch();
            Check(r.Save(city, NoCopy), "what ours wrote is not copied");
            r = CityRecord.Load(city);
            r.Touch();
            Check(r.Save(city, NoCopy), "also not after opening the city again");

            // A city from the old mod
            List<StoredObject> all = Everything();
            byte[] objects = Record.WriteObjects(all), layers = Record.WriteLayers(new StoredLayer[] { new StoredLayer { Id = 7, Name = "Signs" } });
            city = new Storage();
            city.All[CityRecord.ObjectsName] = objects;
            city.All[CityRecord.LayersName] = layers;
            r = CityRecord.Load(city);
            Check(r.Problem == null && r.Layers.Count == 1 && Different(all, r.Objects, "objects") == null, "a city from the old mod is read");
            Check(!r.Save(city, NoCopy) && city.Writes == 0 && city.All[CityRecord.ObjectsName] == objects, "and left alone when nothing is changed in it");
            r.Objects[2].Position = new float[] { 1, 2, 3 };
            r.Touch();
            bool failed = false;
            try { r.Save(city, delegate { throw new IOException("The disk is full."); }); }
            catch (IOException) { failed = true; }
            Check(failed && city.Writes == 0 && r.Changed, "nothing is written when the old data cannot be copied first");
            byte[] copied = null, copiedLayers = null;
            Check(r.Save(city, delegate(byte[] o, byte[] l) { copied = o; copiedLayers = l; }) && copied == objects && copiedLayers == layers, "the old data is copied before the first save");
            all[2].Position = r.Objects[2].Position;
            CityRecord again = CityRecord.Load(city);
            Check(Different(all, again.Objects, "objects") == null && again.Layers[0].Name == "Signs", "only what was changed is different");

            // The old mod has had the city in between.
            city.All[CityRecord.ObjectsName] = objects;
            r = CityRecord.Load(city);
            r.Touch();
            copied = null;
            r.Save(city, delegate(byte[] o, byte[] l) { copied = o; });
            Check(copied == objects, "what the old mod saves after ours is copied again");

            // What the old mod has no place for
            r = CityRecord.Load(city);
            byte[] plain = city.All[CityRecord.OwnName];
            r.Objects[1].Painted = new float[] { -2f, 1f, 0.5f };
            r.Touch();
            r.Save(city, NoCopy);
            again = CityRecord.Load(city);
            Check(Different(r.Objects, again.Objects, "objects") == null && again.Objects[1].Painted[0] == -2f && again.Objects[1].Painted[2] == 0.5f && again.Objects[0].Painted == null, "the size of a painted picture comes back");
            Check(again.Objects[1].LooksLike(r.Objects[1]) && Convert.ToBase64String(city.All[CityRecord.ObjectsName]) == Convert.ToBase64String(Record.WriteObjects(r.Objects)), "and what the old mod reads knows nothing of it");
            int number = again.Objects[1].Id;
            again.Objects.RemoveAt(0);
            city.All[CityRecord.ObjectsName] = Record.WriteObjects(again.Objects);
            again = CityRecord.Load(city);
            Check(again.Problem == null && again.Objects[0].Id == number && again.Objects[0].Painted != null && again.Objects[1].Painted == null, "it is found again when the old mod has taken another object out");
            again.Objects[0].Painted = null;
            again.Touch();
            again.Save(city, delegate { });
            Check(city.All[CityRecord.OwnName].Length == plain.Length, "without any of it our data is as it was before there was such a thing");

            // Which signs shine is also ours alone.
            Check(BitConverter.ToInt32(plain, 0) == 1, "a version of the mod from before that can still read a city without it");
            again.Objects[0].Glow = again.Objects[3].Glow = true;
            again.Objects[2].Painted = new float[] { 1f, 2f, 3f };
            again.Touch();
            again.Save(city, NoCopy);
            r = CityRecord.Load(city);
            Check(BitConverter.ToInt32(city.All[CityRecord.OwnName], 0) == 3 && Different(again.Objects, r.Objects, "objects") == null && r.Objects[3].Glow && !r.Objects[2].Glow && r.Objects[2].Painted[1] == 2f, "the signs that shine still do after the city was closed");
            number = r.Objects[3].Id;
            r.Objects.RemoveAt(1);
            city.All[CityRecord.ObjectsName] = Record.WriteObjects(r.Objects);
            r = CityRecord.Load(city);
            Check(r.Objects[2].Id == number && r.Objects[2].Glow && r.Objects[0].Glow && !r.Objects[1].Glow && r.Objects[1].Painted != null, "also when the old mod has taken another object out");
            r.Objects[1].Painted = null;
            r.Touch();
            r.Save(city, delegate { });
            Check(CityRecord.Load(city).Objects[2].Glow, "and without a painted picture among them");

            // Nor does the old mod know what the ground shapes.
            r.Objects[1].Follows = r.Objects[2].Follows = true;
            r.Touch();
            r.Save(city, NoCopy);
            again = CityRecord.Load(city);
            Check(BitConverter.ToInt32(city.All[CityRecord.OwnName], 0) == 4 && Different(again.Objects, r.Objects, "objects") == null && again.Objects[1].Follows && !again.Objects[1].Glow && again.Objects[2].Follows && again.Objects[2].Glow && !again.Objects[0].Follows, "what follows the ground still does after the city was closed");
            foreach (StoredObject o in again.Objects) o.Glow = false;
            again.Touch();
            again.Save(city, NoCopy);
            r = CityRecord.Load(city);
            Check(r.Objects[1].Follows && r.Objects[2].Follows && r.Objects.TrueForAll(delegate(StoredObject o) { return !o.Glow; }), "also when nothing shines");
            byte[] newer = (byte[])city.All[CityRecord.OwnName].Clone();
            newer[0] = 5;
            city.All[CityRecord.OwnName] = newer;
            r = CityRecord.Load(city);
            Check(r.Problem != null && r.Objects.Count == 0, "what a newer version has stored is left alone");

            // More than fits under one name
            city = new Storage();
            r = CityRecord.Load(city);
            for (int i = 0; i < 40; i++)
            {
                StoredObject o = Object(i);
                o.Form = StoredObject.OwnForm;
                o.Points = Some(24000 * 3);
                r.Objects.Add(o);
            }
            r.Touch();
            r.Save(city, NoCopy);
            Check(city.All.Count == 3 && city.All[CityRecord.ObjectsName].Length == CityRecord.PartSize && city.All.ContainsKey(CityRecord.ObjectsName + "1"), "a large record is divided the way the old mod does it");
            again = CityRecord.Load(city);
            Check(Different(r.Objects, again.Objects, "objects") == null, "and comes back whole");
            again.Objects.RemoveRange(1, 39);
            again.Touch();
            again.Save(city, NoCopy);
            Check(!city.All.ContainsKey(CityRecord.ObjectsName + "1") && CityRecord.Load(city).Objects.Count == 1, "parts that are not used any more are gone. The old mod counts them");
        }

        /// <summary>What cannot be read stays in the city.</summary>
        private static void Unreadable()
        {
            byte[] good = Record.WriteObjects(Everything());
            Storage city = new Storage();
            byte[] half = new byte[good.Length / 2];
            Array.Copy(good, half, half.Length);
            Dictionary<string, byte[]> bad = new Dictionary<string, byte[]>();
            bad["half of it"] = half;
            bad["nothing"] = new byte[0];
            bad["something else"] = Encoding.UTF8.GetBytes("This is not a record of objects at all.");
            foreach (KeyValuePair<string, byte[]> b in bad)
            {
                city.All[CityRecord.ObjectsName] = b.Value;
                city.Writes = 0;
                CityRecord r = CityRecord.Load(city);
                bool refused = false;
                try { r.Touch(); }
                catch (InvalidOperationException) { refused = true; }
                Check(r.Problem != null && !r.PartlyRead && r.Objects.Count == 0 && refused, b.Key + ": the city has a problem and nothing can be changed");
                Check(!r.Save(city, NoCopy) && city.Writes == 0 && city.All[CityRecord.ObjectsName] == b.Value, b.Key + ": it stays in the city as it is");
            }

            // A part is missing.
            city = new Storage();
            city.All[CityRecord.ObjectsName] = good;
            city.All[CityRecord.ObjectsName + "2"] = good;
            Check(CityRecord.Load(city).Problem != null, "a city with a missing part has a problem");

            // The layers
            city = new Storage();
            city.All[CityRecord.ObjectsName] = good;
            city.All[CityRecord.LayersName] = half;
            Check(CityRecord.Load(city).Problem != null, "a city whose layers cannot be read has a problem");

            // A newer version of ours
            city.All.Remove(CityRecord.LayersName);
            city.All[CityRecord.OwnName] = BitConverter.GetBytes(99);
            Check(CityRecord.Load(city).Problem != null, "a city from a newer version of ours has a problem");

            // Something new in it
            foreach (string name in new string[] { "flipFaces", "m_fontName", "HashSize" })
            {
                byte[] newer = (byte[])good.Clone();
                int at = Find(newer, name);
                newer[at + name.Length - 1]++;
                city = new Storage();
                city.All[CityRecord.ObjectsName] = newer;
                CityRecord r = CityRecord.Load(city);
                Check(r.Problem != null && r.PartlyRead && r.Objects.Count == 40 && !r.Save(city, NoCopy), "a field like " + name + " that is not known is noticed, and the rest is read");
            }

            // Damage of all kinds must not stop the game or fill the memory.
            Stopwatch time = Stopwatch.StartNew();
            int problems = 0;
            for (int i = 0; i < 3000; i++)
            {
                byte[] damaged = (byte[])good.Clone();
                for (int k = Dice.Next(1, 4); k > 0; k--) damaged[Dice.Next(damaged.Length)] = (byte)Dice.Next(256);
                city = new Storage();
                city.All[CityRecord.ObjectsName] = damaged;
                if (CityRecord.Load(city).Problem != null) problems++;
            }
            Check(problems > 100 && time.ElapsedMilliseconds < 60000, "damaged records are taken care of");
        }

        private static int Find(byte[] data, string text)
        {
            byte[] t = Encoding.UTF8.GetBytes(text);
            for (int i = 0; ; i++)
            {
                int k = 0;
                while (k < t.Length && data[i + k] == t[k]) k++;
                if (k == t.Length) return i;
            }
        }

        private static void Numbers()
        {
            CityRecord r = CityRecord.Load(new Storage());
            Check(r.NewId() == 1, "the first number");
            r.Objects.Add(Object(17));
            r.Objects.Add(Object(5));
            Check(r.NewId() == 18, "a new object gets a number that no other has");
            r.Objects[1].InGroup = true;
            r.Objects[1].Group = 40;
            Check(r.NewId() == 41, "nor one that a group points to, though the object is gone");
            r.Objects.Add(Object(int.MaxValue));
            Check(r.NewId() == 1, "the numbers can run out at the top");
        }

        private static void Copies()
        {
            string folder = Path.Combine(Path.GetTempPath(), "CS1_ProceduralObjects test " + Process.GetCurrentProcess().Id);
            DateTime now = new DateTime(2026, 12, 24, 13, 5, 9);
            try
            {
                string path = Backup.Write(folder, "A/B: \"C\"?", now, new byte[] { 1, 2 }, new byte[] { 3 });
                Check(Path.GetFileName(path) == "A_B_ _C__ 2026-12-24 13.05.09.objects.bin", "the name of a copy: " + Path.GetFileName(path));
                Check(File.ReadAllBytes(path).Length == 2 && File.ReadAllBytes(path.Replace(".objects.", ".layers.")).Length == 1, "both files are there");
                string second = Backup.Write(folder, "A/B: \"C\"?", now, new byte[] { 4, 5, 6 }, null);
                Check(second != path && File.ReadAllBytes(path).Length == 2 && File.ReadAllBytes(second).Length == 3, "a copy never replaces another");
                Check(Path.GetFileName(Backup.Write(folder, " ... ", now, new byte[1], null)).StartsWith("City 2026"), "a city without a name");
                Check(Directory.GetFiles(folder, "*.part").Length == 0, "nothing half written is left");
            }
            finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
        }

        /// <summary>The cities on this computer: reading and writing them again gives the same bytes.</summary>
        private static void OldCities(string folder, string written)
        {
            if (!Directory.Exists(folder)) { Console.WriteLine("The old cities are not here, so they were not tried."); return; }
            Directory.CreateDirectory(written);
            foreach (string file in Directory.GetFiles(folder, "*.objects.bin"))
            {
                string city = Path.GetFileName(file).Replace(".objects.bin", "");
                byte[] data = File.ReadAllBytes(file);
                List<string> unknown = new List<string>();
                Stopwatch time = Stopwatch.StartNew();
                List<StoredObject> objects = Record.ReadObjects(data, unknown);
                double reading = time.Elapsed.TotalMilliseconds;
                Check(unknown.Count == 0, city + " holds nothing unknown, but there is " + string.Join(", ", unknown.ToArray()));
                time = Stopwatch.StartNew();
                byte[] ours = Record.WriteObjects(objects);
                double writing = time.Elapsed.TotalMilliseconds;
                Console.WriteLine("{0}: {1} objects, read in {2:0} ms, written in {3:0} ms", city, objects.Count, reading, writing);
                string different = Different(objects, Record.ReadObjects(ours, unknown), "objects");
                Check(different == null, city + " comes back whole: " + different);
                // This one was saved by an older version, with the fields in another order.
                if (city != "Coop-Bird") Same(data, new RecordWriter(true).Objects(objects), city);
                byte[] layers = File.ReadAllBytes(file.Replace(".objects.", ".layers."));
                byte[] ourLayers = Record.WriteLayers(Record.ReadLayers(layers, unknown));
                Same(layers, ourLayers, "the layers of " + city);
                // research\probe\record\record.ps1 lets the old mod's own file read these.
                File.WriteAllBytes(Path.Combine(written, Path.GetFileName(file)), ours);
                File.WriteAllBytes(Path.Combine(written, city + ".layers.bin"), ourLayers);
            }
        }

        private static void Same(byte[] a, byte[] b, string name)
        {
            int n = Math.Min(a.Length, b.Length), at = 0;
            while (at < n && a[at] == b[at]) at++;
            Check(at == a.Length && at == b.Length, string.Format("{0} is written like the old mod wrote it: {1} and {2} bytes, the first {3} are the same", name, a.Length, b.Length, at));
        }
    }
}
