using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace CS1ProceduralObjects
{
    /// <summary>The part of a city's own file where mods keep their data, each under a name.</summary>
    public interface IStorage
    {
        string[] Names();
        byte[] Load(string name);
        void Save(string name, byte[] data);
        void Erase(string name);
    }

    /// <summary>
    /// The objects and layers of one city, and the only place that writes them to its file. It writes only when everything in there has been
    /// read and something was changed. Otherwise what is stored stays there untouched, so nothing can get lost in a city that is only opened
    /// and saved. The game saves on another thread than the one that shows the city, so whoever changes something here locks it first.
    /// </summary>
    public sealed class CityRecord
    {
        public const string ObjectsName = "ProceduralObjectsDataKey", LayersName = "ProceduralObjectsLayerData";
        /// <summary>For what only our mod knows. The old mod counts everything that has its own name in it, so this has to be a different one.</summary>
        public const string OwnName = "CS1_ProceduralObjects";
        /// <summary>The old mod puts no more bytes than this under one name, and the rest under the same name with 1, 2 and so on.</summary>
        internal const int PartSize = 16711679;
        /// <summary>What an older version of this mod does not know gets a higher number, but only when there is some of it in the city.</summary>
        private const int Version = 1, WithPainted = 2, WithGlow = 3, WithSlopes = 4;

        public readonly List<StoredObject> Objects = new List<StoredObject>();
        public readonly List<StoredLayer> Layers = new List<StoredLayer>();
        /// <summary>Why nothing can be changed in this city, or null when all is well. The words are for the log.</summary>
        public string Problem { get; private set; }
        /// <summary>The problem is in only a part of it. The rest can be shown.</summary>
        public bool PartlyRead { get; private set; }
        /// <summary>Something here is different from what is stored in the city.</summary>
        public bool Changed { get; private set; }

        /// <summary>
        /// How objects are saved that the player only sees another way for a moment, to find out what a button would do. Null the rest of the time.
        /// </summary>
        internal Dictionary<StoredObject, StoredObject> Meant;

        /// <summary>What is stored now was written by the old mod, so there is no copy of it yet.</summary>
        private bool _others;
        private bool _hasLayers;

        /// <summary>Reads what a city holds. It never fails, but there can be a <see cref="Problem"/>.</summary>
        public static CityRecord Load(IStorage city)
        {
            CityRecord r = new CityRecord();
            List<string> unknown = new List<string>();
            try
            {
                byte[] objects = Join(city), layers = city.Load(LayersName), own = city.Load(OwnName);
                if (objects != null) r.Objects.AddRange(Record.ReadObjects(objects, unknown));
                if (layers != null) r.Layers.AddRange(Record.ReadLayers(layers, unknown));
                r._hasLayers = layers != null;
                r._others = (objects != null || layers != null) && !r.ReadOwn(own, objects, layers);
            }
            catch (Exception e)
            {
                r.Objects.Clear();
                r.Layers.Clear();
                r.Problem = e.GetType().Name + ": " + e.Message;
                return r;
            }
            r.PartlyRead = unknown.Count > 0;
            if (r.PartlyRead) r.Problem = "There is something new in it: " + string.Join(", ", unknown.ToArray());
            return r;
        }

        /// <summary>Has to be called by everyone who has changed something in here.</summary>
        public void Touch()
        {
            if (Problem != null) throw new InvalidOperationException("Nothing can be changed in this city.");
            Changed = true;
        }

        /// <summary>From now on nothing is written and nothing can be changed. What is stored in the city stays there.</summary>
        public void Stop(string why) { if (Problem == null) Problem = why; }

        /// <summary>
        /// A number for a new object. It is one that no object has, also none that cannot be shown, and that no group points to. In a group
        /// the objects point to each other by number.
        /// </summary>
        public int NewId()
        {
            int highest = 0;
            foreach (StoredObject o in Objects) highest = Math.Max(highest, Math.Max(o.Id, o.Group));
            if (highest < int.MaxValue) return highest + 1;
            Dictionary<int, bool> taken = new Dictionary<int, bool>();
            foreach (StoredObject o in Objects) taken[o.Id] = taken[o.Group] = true;
            int free = 1;
            while (taken.ContainsKey(free)) free++;
            return free;
        }

        /// <summary>Puts what has been changed in the city's file.</summary>
        /// <param name="copy">Keeps what the old mod has stored before it is written over. It gets the objects and the layers.</param>
        /// <returns>False when there was nothing to write.</returns>
        public bool Save(IStorage city, Action<byte[], byte[]> copy)
        {
            if (Problem != null || !Changed) return false;
            // Everything that can fail comes before the first change in the city's file.
            StoredObject meant;
            List<StoredObject> all = Meant == null ? Objects : Objects.ConvertAll<StoredObject>(delegate(StoredObject o) { return Meant.TryGetValue(o, out meant) ? meant : o; });
            byte[] objects = Record.WriteObjects(all), layers = _hasLayers || Layers.Count > 0 ? Record.WriteLayers(Layers) : null;
            if (_others) copy(Join(city), city.Load(LayersName));
            int parts = 0;
            for (int at = 0; at < objects.Length; at += PartSize)
            {
                byte[] part = new byte[Math.Min(PartSize, objects.Length - at)];
                Buffer.BlockCopy(objects, at, part, 0, part.Length);
                city.Save(Name(parts++), part);
            }
            foreach (string name in city.Names()) if (Part(name) >= parts) city.Erase(name);
            if (layers != null) city.Save(LayersName, layers);
            city.Save(OwnName, Own(all, objects, layers));
            _hasLayers = layers != null;
            _others = Changed = false;
            return true;
        }

        // The names the old mod stores under

        private static string Name(int part) { return part == 0 ? ObjectsName : ObjectsName + part.ToString(CultureInfo.InvariantCulture); }

        /// <summary>Which part of the objects is stored under a name, or -1.</summary>
        private static int Part(string name)
        {
            if (!name.StartsWith(ObjectsName, StringComparison.Ordinal)) return -1;
            if (name.Length == ObjectsName.Length) return 0;
            int part;
            return int.TryParse(name.Substring(ObjectsName.Length), NumberStyles.None, CultureInfo.InvariantCulture, out part) && Name(part) == name ? part : -1;
        }

        /// <summary>All parts of the objects as one, or null when the city has none.</summary>
        internal static byte[] Join(IStorage city)
        {
            int parts = 0;
            foreach (string name in city.Names()) if (Part(name) >= 0) parts++;
            if (parts == 0) return null;
            byte[][] all = new byte[parts][];
            int length = 0;
            for (int i = 0; i < parts; i++)
            {
                all[i] = city.Load(Name(i));
                if (all[i] == null) throw new InvalidDataException("Part " + i + " of " + parts + " is missing.");
                length += all[i].Length;
            }
            if (parts == 1) return all[0];
            byte[] joined = new byte[length];
            for (int i = 0, at = 0; i < parts; at += all[i++].Length) Buffer.BlockCopy(all[i], 0, joined, at, all[i].Length);
            return joined;
        }

        // What only ours knows: the version of this data, what we wrote last, and what the old mod has no place for. It may have changed the city since.

        private static byte[] Own(List<StoredObject> all, byte[] objects, byte[] layers)
        {
            List<int> painted = new List<int>(), glow = new List<int>(), slopes = new List<int>();
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Painted != null) painted.Add(i);
                if (all[i].Glow) glow.Add(i);
                if (all[i].Follows) slopes.Add(i);
            }
            int version = slopes.Count > 0 ? WithSlopes : glow.Count > 0 ? WithGlow : painted.Count > 0 ? WithPainted : Version;
            MemoryStream s = new MemoryStream();
            BinaryWriter to = new BinaryWriter(s);
            to.Write(version);
            to.Write(Sum(objects));
            to.Write(Sum(layers));
            if (version < WithPainted) return s.ToArray();
            to.Write(painted.Count);
            foreach (int i in painted)
            {
                to.Write(i);
                to.Write(all[i].Id);
                foreach (float f in all[i].Painted) to.Write(f);
            }
            if (version >= WithGlow) Write(to, all, glow);
            if (version >= WithSlopes) Write(to, all, slopes);
            return s.ToArray();
        }

        /// <summary>Which objects have something that is only there or not there.</summary>
        private static void Write(BinaryWriter to, List<StoredObject> all, List<int> which)
        {
            to.Write(which.Count);
            foreach (int i in which)
            {
                to.Write(i);
                to.Write(all[i].Id);
            }
        }

        private void Read(BinaryReader from, Action<StoredObject> with)
        {
            for (int left = from.ReadInt32(); left > 0; left--)
            {
                int at = from.ReadInt32(), id = from.ReadInt32();
                StoredObject o = Meet(at, id);
                if (o != null) with(o);
            }
        }

        /// <returns>Whether we were the last to write the objects and layers.</returns>
        private bool ReadOwn(byte[] own, byte[] objects, byte[] layers)
        {
            if (own == null) return false;
            BinaryReader from = new BinaryReader(new MemoryStream(own));
            int version = from.ReadInt32();
            if (version < Version || version > WithSlopes) throw new InvalidDataException("It was saved by a newer version of this mod, " + version + ".");
            bool ours = from.ReadUInt64() == Sum(objects);
            ours &= from.ReadUInt64() == Sum(layers);
            if (version == Version) return ours;
            for (int left = from.ReadInt32(); left > 0; left--)
            {
                int at = from.ReadInt32(), id = from.ReadInt32();
                float[] painted = { from.ReadSingle(), from.ReadSingle(), from.ReadSingle() };
                foreach (float f in painted) if (f == 0f || float.IsNaN(f) || float.IsInfinity(f)) throw new InvalidDataException("The picture of object " + id + " has no size.");
                StoredObject o = Meet(at, id);
                if (o != null) o.Painted = painted;
            }
            if (version >= WithGlow) Read(from, delegate(StoredObject o) { o.Glow = true; });
            if (version >= WithSlopes) Read(from, delegate(StoredObject o) { o.Follows = true; });
            return ours;
        }

        /// <summary>The object that stood in a place in the list. The old mod can have taken some out since, and then the rest stand in other places.</summary>
        private StoredObject Meet(int at, int id)
        {
            return at >= 0 && at < Objects.Count && Objects[at].Id == id ? Objects[at] : Objects.Find(delegate(StoredObject o) { return o.Id == id; });
        }

        /// <summary>A quick number that is different for different bytes.</summary>
        private static ulong Sum(byte[] data)
        {
            if (data == null) return 0;
            ulong sum = (ulong)data.Length * 11400714819323198485UL;
            int at = 0;
            for (; at + 8 <= data.Length; at += 8) sum = (sum ^ BitConverter.ToUInt64(data, at)) * 1099511628211UL + (sum >> 29);
            for (; at < data.Length; at++) sum = (sum ^ data[at]) * 1099511628211UL + (sum >> 29);
            return sum;
        }
    }
}
