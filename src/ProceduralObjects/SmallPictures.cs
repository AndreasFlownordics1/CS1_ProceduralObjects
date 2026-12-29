using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// Small copies of all pictures, to choose from. They are made on a thread of their own while the game goes on, and kept in a folder, so
    /// that a large picture is only opened once.
    /// </summary>
    public sealed class SmallPictures
    {
        /// <summary>The longest side, in pixels.</summary>
        public const int Side = 128;
        /// <summary>How many are kept in memory. Each takes 64 KB.</summary>
        private const int Most = 200;
        /// <summary>Goes up when the files look different.</summary>
        private const byte Version = 1;

        private sealed class Small
        {
            public PictureFile File;
            /// <summary>Null until it is ready, and also when it cannot be read.</summary>
            public Pixels Pixels;
            public bool Ready;
            public int Used;
        }

        private readonly string _folder;
        private readonly object _door = new object();
        private readonly Dictionary<string, Small> _all = new Dictionary<string, Small>();
        /// <summary>What is still to be made. The last one is made first, because it is what the player looks at now.</summary>
        private readonly List<Small> _waiting = new List<Small>();
        /// <summary>What only Unity can open.</summary>
        private readonly List<Small> _strange = new List<Small>();
        private Thread _thread;
        private bool _closed;
        private int _ready, _seen, _clock;

        /// <param name="folder">Where the small copies are kept. It is made when it is not there.</param>
        public SmallPictures(string folder) { _folder = folder; }

        /// <summary>The small copy, or null when it is not ready. Then it is made as soon as possible.</summary>
        public Pixels Of(PictureFile file)
        {
            lock (_door)
            {
                Small s;
                if (_all.TryGetValue(file.Path, out s))
                {
                    s.Used = ++_clock;
                    if (!s.Ready && _waiting.Count > 0 && _waiting[_waiting.Count - 1] != s && _waiting.Remove(s)) _waiting.Add(s);
                    return s.Pixels;
                }
                _all[file.Path] = s = new Small { File = file, Used = ++_clock };
                _waiting.Add(s);
                if (_thread == null)
                {
                    _thread = new Thread(Work) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal, Name = "CS1_ProceduralObjects small pictures" };
                    _thread.Start();
                }
                return null;
            }
        }

        /// <summary>Has to be called now and then on the main thread. True when there are new ones since the last time.</summary>
        public bool Tick()
        {
            Small strange = null;
            lock (_door)
                if (_strange.Count > 0)
                {
                    strange = _strange[_strange.Count - 1];
                    _strange.RemoveAt(_strange.Count - 1);
                }
            if (strange != null) Finish(strange, ByUnity(strange.File.Path), true);
            if (_ready == _seen) return false;
            _seen = _ready;
            return true;
        }

        public void Close()
        {
            lock (_door)
            {
                _closed = true;
                _waiting.Clear();
                _strange.Clear();
                _all.Clear();
            }
        }

        private void Work()
        {
            while (true)
            {
                Small s;
                lock (_door)
                {
                    if (_closed || _waiting.Count == 0) { _thread = null; return; }
                    s = _waiting[_waiting.Count - 1];
                    _waiting.RemoveAt(_waiting.Count - 1);
                }
                try
                {
                    string kept = Kept(s.File.Path);
                    Pixels p = Read(kept);
                    if (p != null) { Finish(s, p, false); continue; }
                    p = Png.Small(File.ReadAllBytes(s.File.Path), Side);
                    if (p != null) { Finish(s, p, true); continue; }
                    lock (_door) _strange.Add(s);
                }
                catch (Exception e)
                {
                    Log.Write("There is no small copy of " + s.File.Path + ". " + e.GetType().Name + ": " + e.Message);
                    Finish(s, null, false);
                }
            }
        }

        private void Finish(Small s, Pixels p, bool keep)
        {
            // The game does not look at how clear a picture is either, so what is under the clear parts is seen in the city too.
            if (p != null) for (int i = 0; i < p.Colors.Length; i++) p.Colors[i].a = 255;
            lock (_door)
            {
                s.Pixels = p;
                s.Ready = true;
                _ready++;
                if (_all.Count > Most) ForgetOld();
            }
            if (!keep || p == null) return;
            try { Write(Kept(s.File.Path), p); }
            catch (Exception e) { Log.Write("A small copy could not be kept. " + e.Message); }
        }

        /// <summary>A quarter goes at a time, so this is not needed again at once.</summary>
        private void ForgetOld()
        {
            List<Small> old = new List<Small>();
            foreach (Small s in _all.Values) if (s.Ready) old.Add(s);
            old.Sort(delegate(Small a, Small b) { return a.Used.CompareTo(b.Used); });
            for (int i = 0; i < old.Count && i < Most / 4; i++) _all.Remove(old[i].File.Path);
        }

        // The folder

        private string Kept(string path) { return Path.Combine(_folder, NameOf(path) + ".small"); }

        /// <summary>A name for a small copy of a file. It changes with the file, so a new version of it gets a new copy.</summary>
        internal static string NameOf(string path)
        {
            FileInfo f = new FileInfo(path);
            ulong sum = 14695981039346656037UL;
            foreach (byte b in Encoding.UTF8.GetBytes(path.ToLowerInvariant() + "|" + f.Length + "|" + f.LastWriteTimeUtc.Ticks)) sum = (sum ^ b) * 1099511628211UL;
            return sum.ToString("x16");
        }

        private static Pixels Read(string file)
        {
            if (!File.Exists(file)) return null;
            byte[] b = File.ReadAllBytes(file);
            if (b.Length < 5 || b[0] != Version) return null;
            int width = b[1] | b[2] << 8, height = b[3] | b[4] << 8;
            if (width == 0 || height == 0 || b.Length != 5 + width * height * 2) return null;
            Color32[] colors = new Color32[width * height];
            for (int i = 0, at = 5; i < colors.Length; i++, at += 2)
            {
                int c = b[at] | b[at + 1] << 8, red = c >> 11, green = c >> 5 & 63, blue = c & 31;
                colors[i] = new Color32((byte)(red << 3 | red >> 2), (byte)(green << 2 | green >> 4), (byte)(blue << 3 | blue >> 2), 255);
            }
            return new Pixels { Width = width, Height = height, Colors = colors };
        }

        /// <summary>Two bytes for each pixel, which nobody can tell from three at this size.</summary>
        private static void Write(string file, Pixels p)
        {
            byte[] b = new byte[5 + p.Colors.Length * 2];
            b[0] = Version;
            b[1] = (byte)p.Width; b[2] = (byte)(p.Width >> 8);
            b[3] = (byte)p.Height; b[4] = (byte)(p.Height >> 8);
            for (int i = 0, at = 5; i < p.Colors.Length; i++, at += 2)
            {
                Color32 c = p.Colors[i];
                int v = c.r >> 3 << 11 | c.g >> 2 << 5 | c.b >> 3;
                b[at] = (byte)v;
                b[at + 1] = (byte)(v >> 8);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllBytes(file, b);
        }

        private static Pixels ByUnity(string path)
        {
            Texture2D t = new Texture2D(2, 2, TextureFormat.ARGB32, false);
            try
            {
                if (!t.LoadImage(File.ReadAllBytes(path))) return null;
                Pixels p = new Pixels { Width = t.width, Height = t.height, Colors = t.GetPixels32() };
                while (p.Width > Side || p.Height > Side) p = Shrink.Half(p);
                return p;
            }
            catch (IOException) { return null; }
            finally { Away.With(t); }
        }
    }
}
