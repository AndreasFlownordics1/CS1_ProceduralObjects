using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// The shapes that Unity does not tell. Of most of the game's own props it only keeps what the graphics card needs, but the numbers are in the
    /// files that the game came with. They are read there when somebody asks for them. Nothing is ever written in those files.
    /// </summary>
    public sealed class GameShapes
    {
        /// <summary>How the files are laid out, and the kind of thing a shape is, in the Unity that the game is made with.</summary>
        private const int Layout = 17, Kind = 43;
        private const string Files = "sharedassets*.assets";
        /// <summary>Goes up when the list of what is where is written in another way.</summary>
        private const int ListVersion = 1;
        /// <summary>The longest that somebody waits for the list. It has to be made once for each version of the game, which takes about a second.</summary>
        private const int Patience = 3000;

        /// <summary>Those of the game that is running. Null where there is no game, as in some of our tests.</summary>
        public static GameShapes Running;

        /// <summary>Where one of them is, and what it can be known by.</summary>
        internal sealed class Place
        {
            public int File, Length, Points, Corners;
            public long At;
            public string Name;
            public Vector3 Middle, Half;
            /// <summary>Unity tells this one, so nobody has to look for it here.</summary>
            public bool Told;
        }

        private readonly string _folder, _list;
        private readonly Action<string> _tell;
        private readonly object _door = new object();
        private Thread _thread;
        private bool _waited;
        private string[] _files;
        private Dictionary<string, List<Place>> _places;

        /// <param name="folder">The game's own files.</param>
        /// <param name="list">A file of ours that remembers what is where.</param>
        /// <param name="tell">Is told what has been done, and what went wrong.</param>
        public GameShapes(string folder, string list, Action<string> tell)
        {
            _folder = folder;
            _list = list;
            _tell = tell;
        }

        /// <summary>Whether it is known what there is, so that nobody has to wait.</summary>
        public bool IsReady { get { lock (_door) return _places != null; } }

        /// <summary>How many there are.</summary>
        public int Count
        {
            get
            {
                int n = 0;
                lock (_door) if (_places != null) foreach (KeyValuePair<string, List<Place>> p in _places) n += p.Value.Count;
                return n;
            }
        }

        /// <summary>All of them. For the tests.</summary>
        internal List<Place> All
        {
            get
            {
                List<Place> all = new List<Place>();
                lock (_door) if (_places != null) foreach (KeyValuePair<string, List<Place>> p in _places) all.AddRange(p.Value);
                return all;
            }
        }

        /// <summary>Finds out what there is, beside the game. Can be called as often as one likes.</summary>
        public void Soon()
        {
            lock (_door)
            {
                if (_thread != null) return;
                _thread = new Thread(Look) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal, Name = "CS1_ProceduralObjects, the game's shapes" };
                _thread.Start();
            }
        }

        /// <summary>Waits until it is known what there is.</summary>
        /// <param name="always">However long it takes. Otherwise only for a moment, and only once.</param>
        public bool Wait(bool always)
        {
            Soon();
            lock (_door)
            {
                if (_places == null && always) while (_places == null) Monitor.Wait(_door);
                else if (_places == null && !_waited)
                {
                    _waited = true;
                    DateTime end = DateTime.UtcNow.AddMilliseconds(Patience);
                    while (_places == null)
                    {
                        int left = (int)(end - DateTime.UtcNow).TotalMilliseconds;
                        if (left <= 0) break;
                        Monitor.Wait(_door, left);
                    }
                }
                return _places != null;
            }
        }

        /// <summary>The shape that has this name and size, or null when there is none.</summary>
        /// <param name="points">How many points it has.</param>
        public Form Of(string name, int points, Bounds box)
        {
            if (!Wait(false)) return null;
            List<Place> all;
            if (!_places.TryGetValue(name, out all)) return null;
            foreach (Place p in all)
            {
                if (p.Points != points || !Near(p.Middle, box.center, p.Half) || !Near(p.Half, box.extents, p.Half)) continue;
                try { return Read(p); }
                catch (Exception e) { _tell("The shape " + name + " cannot be read from the game's files. " + e.GetType().Name + ": " + e.Message); }
            }
            return null;
        }

        private static bool Near(Vector3 a, Vector3 b, Vector3 size)
        {
            float off = 1e-4f * (1f + size.x + size.y + size.z);
            return Math.Abs(a.x - b.x) < off && Math.Abs(a.y - b.y) < off && Math.Abs(a.z - b.z) < off;
        }

        // What is where

        private void Look()
        {
            System.Diagnostics.Stopwatch time = System.Diagnostics.Stopwatch.StartNew();
            string[] files = new string[0];
            List<Place> all = null;
            bool known = false;
            try
            {
                files = Directory.GetFiles(_folder, Files);
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                long[] stamp = Stamp(files);
                all = Remembered(files, stamp);
                known = all != null;
                if (!known)
                {
                    all = new List<Place>();
                    for (int i = 0; i < files.Length; i++) Search(files, i, all);
                    Remember(files, stamp, all);
                }
            }
            catch (Exception e) { _tell("The game's own files cannot be looked through. " + e.GetType().Name + ": " + e.Message); }
            Dictionary<string, List<Place>> places = new Dictionary<string, List<Place>>();
            if (all != null)
                foreach (Place p in all)
                {
                    List<Place> same;
                    if (!places.TryGetValue(p.Name, out same)) places[p.Name] = same = new List<Place>();
                    same.Add(p);
                }
            if (!known && all != null) _tell("Found " + all.Count + " shapes in " + files.Length + " files of the game in " + time.ElapsedMilliseconds + " ms. They are remembered until the game changes.");
            lock (_door)
            {
                _files = files;
                _places = places;
                Monitor.PulseAll(_door);
            }
        }

        /// <summary>How large each file is and when it was written, one after the other.</summary>
        private static long[] Stamp(string[] files)
        {
            long[] all = new long[files.Length * 2];
            for (int i = 0; i < files.Length; i++)
            {
                FileInfo f = new FileInfo(files[i]);
                all[i * 2] = f.Length;
                all[i * 2 + 1] = f.LastWriteTimeUtc.Ticks;
            }
            return all;
        }

        /// <summary>What was found the last time. Null when the game has changed since then.</summary>
        private List<Place> Remembered(string[] files, long[] stamp)
        {
            if (_list == null || !File.Exists(_list)) return null;
            try
            {
                using (BinaryReader r = new BinaryReader(new MemoryStream(File.ReadAllBytes(_list)), Encoding.UTF8))
                {
                    if (r.ReadInt32() != ListVersion || r.ReadInt32() != files.Length) return null;
                    for (int i = 0; i < files.Length; i++) if (r.ReadString() != Path.GetFileName(files[i]) || r.ReadInt64() != stamp[i * 2] || r.ReadInt64() != stamp[i * 2 + 1]) return null;
                    List<Place> all = new List<Place>();
                    for (int n = r.ReadInt32(); n > 0; n--)
                    {
                        Place p = new Place { File = r.ReadInt32(), At = r.ReadInt64(), Length = r.ReadInt32(), Name = r.ReadString(), Points = r.ReadInt32(), Corners = r.ReadInt32(), Middle = Vector(r), Half = Vector(r) };
                        if (p.File < 0 || p.File >= files.Length) return null;
                        all.Add(p);
                    }
                    // The number at the end tells that nothing is missing.
                    return r.ReadInt32() == all.Count ? all : null;
                }
            }
            catch (Exception) { return null; }
        }

        private void Remember(string[] files, long[] stamp, List<Place> all)
        {
            if (_list == null) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_list));
                using (BinaryWriter w = new BinaryWriter(new FileStream(_list, FileMode.Create, FileAccess.Write), Encoding.UTF8))
                {
                    w.Write(ListVersion);
                    w.Write(files.Length);
                    for (int i = 0; i < files.Length; i++)
                    {
                        w.Write(Path.GetFileName(files[i]));
                        w.Write(stamp[i * 2]);
                        w.Write(stamp[i * 2 + 1]);
                    }
                    w.Write(all.Count);
                    foreach (Place p in all)
                    {
                        w.Write(p.File);
                        w.Write(p.At);
                        w.Write(p.Length);
                        w.Write(p.Name);
                        w.Write(p.Points);
                        w.Write(p.Corners);
                        for (int i = 0; i < 3; i++) w.Write(p.Middle[i]);
                        for (int i = 0; i < 3; i++) w.Write(p.Half[i]);
                    }
                    w.Write(all.Count);
                }
            }
            catch (Exception e) { _tell("What was found in the game's files cannot be remembered. " + e.GetType().Name + ": " + e.Message); }
        }

        // The game's files

        /// <summary>Finds the shapes in one file that Unity does not tell. A file that is laid out in another way has none.</summary>
        private void Search(string[] files, int number, List<Place> all)
        {
            // The names and the first numbers of a shape fit in this.
            byte[] bytes = new byte[1024];
            using (FileStream s = Open(files[number], bytes.Length))
            {
                if (!Fill(s, 0, bytes, 20)) return;
                // The numbers in front are written the other way around than all others.
                int size = Back(bytes, 0), data = Back(bytes, 12);
                if (Back(bytes, 8) != Layout || bytes[16] != 0 || size <= 0 || data <= 0 || size > s.Length) return;
                byte[] table = new byte[size];
                if (!Fill(s, 20, table, size)) return;
                List<Place> here = new List<Place>();
                BinaryReader r = new BinaryReader(new MemoryStream(table), Encoding.UTF8);
                while (r.ReadByte() != 0) { }
                r.ReadInt32();
                // The game is built without telling how each kind of thing is laid out.
                if (r.ReadByte() != 0) return;
                int[] kinds = new int[r.ReadInt32()];
                for (int i = 0; i < kinds.Length; i++)
                {
                    kinds[i] = r.ReadInt32();
                    // The scripts of the game have one more number than the rest.
                    r.BaseStream.Position += 3 + (kinds[i] == 114 ? 32 : 16);
                }
                for (int left = r.ReadInt32(); left > 0; left--)
                {
                    Even(r);
                    r.ReadInt64();
                    long at = data + (long)r.ReadUInt32();
                    int length = r.ReadInt32(), kind = r.ReadInt32();
                    if (kinds[kind] == Kind && length > 0) here.Add(new Place { File = number, At = at, Length = length });
                }
                foreach (Place p in here)
                {
                    int n = Math.Min(p.Length, bytes.Length);
                    if (!Fill(s, p.At, bytes, n)) continue;
                    BinaryReader one = new BinaryReader(new MemoryStream(bytes, 0, n), Encoding.UTF8);
                    try { if (Begin(one, p) && !p.Told) all.Add(p); }
                    // It has a very long name, or more parts than fit. Those of the game's props have one part.
                    catch (EndOfStreamException) { }
                }
            }
        }

        private static FileStream Open(string file, int buffer) { return new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, buffer); }

        private static bool Fill(FileStream s, long at, byte[] into, int count)
        {
            s.Position = at;
            for (int had = 0; had < count;)
            {
                int n = s.Read(into, had, count - had);
                if (n <= 0) return false;
                had += n;
            }
            return true;
        }

        private static int Back(byte[] b, int at) { return b[at] << 24 | b[at + 1] << 16 | b[at + 2] << 8 | b[at + 3]; }

        /// <summary>Reads the beginning of a shape, up to the numbers of its triangles.</summary>
        /// <returns>False when it is one that is made in a way that props are not.</returns>
        private static bool Begin(BinaryReader r, Place p)
        {
            int n = r.ReadInt32();
            if (n < 0 || n > r.BaseStream.Length) return false;
            string name = Encoding.UTF8.GetString(r.ReadBytes(n));
            Even(r);
            if (r.ReadInt32() != 1) return false;
            // Its only part: where it begins, how many corners its triangles have, that they are triangles, and which points belong to it.
            int first = r.ReadInt32(), corners = r.ReadInt32(), triangles = r.ReadInt32(), from = r.ReadInt32(), points = r.ReadInt32();
            Vector3 middle = Vector(r), half = Vector(r);
            if (first != 0 || triangles != 0 || from != 0 || corners <= 0 || corners % 3 != 0 || points <= 0) return false;
            // Shapes that change into each other, and bones.
            for (int i = 0; i < 6; i++) if (r.ReadInt32() != 0) return false;
            r.ReadInt32();
            if (r.ReadByte() != 0) return false;
            p.Told = r.ReadByte() != 0;
            r.ReadBytes(2);
            p.Name = name;
            p.Points = points;
            p.Corners = corners;
            p.Middle = middle;
            p.Half = half;
            return true;
        }

        private static void Even(BinaryReader r) { r.BaseStream.Position = r.BaseStream.Position + 3 & ~3L; }
        private static Vector3 Vector(BinaryReader r) { return new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); }

        /// <summary>Which numbers a point can have, by their place in the list of a shape.</summary>
        private const int Position = 0, Normal = 1, Paint = 2, Picture = 3, Tangent = 7;

        /// <summary>Reads one whole shape.</summary>
        internal Form Read(Place p)
        {
            byte[] bytes = new byte[p.Length];
            using (FileStream s = Open(_files[p.File], 4096)) if (!Fill(s, p.At, bytes, bytes.Length)) throw new EndOfStreamException();
            Place found = new Place();
            Form f = Read(bytes, found);
            if (found.Name != p.Name || found.Points != p.Points || found.Corners != p.Corners) throw new InvalidDataException("There is something else in its place.");
            return f;
        }

        /// <param name="p">Is told what it is.</param>
        internal static Form Read(byte[] bytes, Place p)
        {
            BinaryReader r = new BinaryReader(new MemoryStream(bytes), Encoding.UTF8);
            if (!Begin(r, p)) throw new InvalidDataException("It is not the shape of one thing.");
            if (r.ReadInt32() != p.Corners * 2) throw new InvalidDataException("Its triangles are written in another way.");
            int[] triangles = new int[p.Corners];
            for (int i = 0; i < triangles.Length; i++)
            {
                triangles[i] = r.ReadUInt16();
                if (triangles[i] >= p.Points) throw new InvalidDataException("A triangle has a point that is not there.");
            }
            Even(r);
            // Bones, and which numbers there are.
            if (r.ReadInt32() != 0) throw new InvalidDataException("It has bones.");
            r.ReadInt32();
            if (r.ReadInt32() != p.Points) throw new InvalidDataException("It has another number of points.");
            byte[] ways = r.ReadBytes(r.ReadInt32() * 4);
            int size = r.ReadInt32(), start = (int)r.BaseStream.Position, step = 0;
            if (ways.Length != 32) throw new InvalidDataException("Its points are written in another way.");
            for (int i = 0; i < 8; i++)
            {
                if (ways[i * 4 + 3] == 0) continue;
                if (ways[i * 4] != 0) throw new InvalidDataException("Its points are written in more than one place.");
                step += Wide(ways[i * 4 + 2], ways[i * 4 + 3]);
            }
            if (step * p.Points > size || start + size > bytes.Length) throw new EndOfStreamException();
            Form f = new Form { Triangles = triangles };
            Vector4[] some = Numbers(bytes, start, step, p.Points, ways, Position, 3);
            if (some == null) throw new InvalidDataException("It has no points.");
            f.Points = Array.ConvertAll<Vector4, Vector3>(some, Short);
            foreach (Vector3 v in f.Points) if (!(Math.Abs(v.x) < 1e6f && Math.Abs(v.y) < 1e6f && Math.Abs(v.z) < 1e6f)) throw new InvalidDataException("It has a point that is nowhere.");
            some = Numbers(bytes, start, step, p.Points, ways, Normal, 3);
            f.Normals = some == null ? new Vector3[0] : Array.ConvertAll<Vector4, Vector3>(some, Short);
            f.Tangents = Numbers(bytes, start, step, p.Points, ways, Tangent, 4) ?? new Vector4[0];
            some = Numbers(bytes, start, step, p.Points, ways, Picture, 2);
            f.Picture = some == null ? new Vector2[0] : Array.ConvertAll<Vector4, Vector2>(some, delegate(Vector4 v) { return new Vector2(v.x, v.y); });
            if (ways[Paint * 4 + 3] != 0 && ways[Paint * 4 + 2] == 2)
            {
                f.Colors = new Color32[p.Points];
                for (int i = 0, at = start + ways[Paint * 4 + 1]; i < f.Colors.Length; i++, at += step) f.Colors[i] = new Color32(bytes[at], bytes[at + 1], bytes[at + 2], bytes[at + 3]);
            }
            return f;
        }

        private static Vector3 Short(Vector4 v) { return new Vector3(v.x, v.y, v.z); }

        /// <summary>How many bytes something of a point takes.</summary>
        /// <param name="way">0 for whole numbers after the point, 1 for those of half the size, 2 for a color, 3 for a small number.</param>
        private static int Wide(int way, int count)
        {
            if (way > 3) throw new InvalidDataException("Its points are written in another way.");
            return way == 2 ? 4 : way == 0 ? 4 * count : way == 1 ? 2 * count : count;
        }

        /// <summary>One thing of all points, or null when they do not have it.</summary>
        private static Vector4[] Numbers(byte[] bytes, int start, int step, int points, byte[] ways, int which, int wanted)
        {
            int from = ways[which * 4 + 1], way = ways[which * 4 + 2], count = ways[which * 4 + 3];
            if (count == 0) return null;
            if (way > 1 || count < wanted) throw new InvalidDataException("Its points are written in another way.");
            Vector4[] all = new Vector4[points];
            for (int i = 0; i < points; i++)
            {
                int at = start + i * step + from;
                Vector4 v = new Vector4();
                for (int k = 0; k < wanted; k++) v[k] = way == 0 ? BitConverter.ToSingle(bytes, at + 4 * k) : Half(BitConverter.ToUInt16(bytes, at + 2 * k));
                all[i] = v;
            }
            return all;
        }

        /// <summary>A number that is stored in two bytes.</summary>
        internal static float Half(int bits)
        {
            int power = bits >> 10 & 31, rest = bits & 1023;
            double number = power == 0 ? rest / 16777216.0 : (1.0 + rest / 1024.0) * Math.Pow(2.0, power - 15);
            return (float)((bits & 32768) != 0 ? -number : number);
        }
    }
}
