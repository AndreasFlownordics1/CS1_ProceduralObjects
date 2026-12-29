using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>
    /// Everything the player can take from: what was kept in this city or another one, and what came from the Workshop. The files are found and read
    /// on a thread of their own, and one is only read when somebody looks at it.
    /// </summary>
    public sealed class Shelf
    {
        /// <summary>The side of a small picture, in pixels.</summary>
        private const int Side = 100;
        /// <summary>How long everything here may take in a frame, in milliseconds.</summary>
        private const float Time = 4f;
        /// <summary>Goes up when the files with small pictures look different.</summary>
        private const byte Drawn = 1;

        /// <summary>One thing on its way to be known.</summary>
        private sealed class Job
        {
            public Kept Thing;
            public Parcel Parcel;
            /// <summary>The small picture that was made another time, or null.</summary>
            public Pixels Small;
            public int Opened;
            public Drawing.Posing Posing;
        }

        private readonly Func<Drawing> _drawing;
        private readonly string _folder;
        private readonly Worker _worker = new Worker("CS1_ProceduralObjects things", Log.Write);
        private readonly object _door = new object();
        /// <summary>What the thread has done since the last time somebody asked.</summary>
        private List<Kept> _found;
        private List<string> _foundBroken;
        private readonly List<Job> _read = new List<Job>(), _drawn = new List<Job>();
        private readonly Dictionary<Kept, bool> _asked = new Dictionary<Kept, bool>();
        private Drawing _shows;
        private bool _looks, _again;

        /// <summary>All of them, by name. The player's own come first.</summary>
        public List<Kept> All { get; private set; }
        /// <summary>Files with nothing in them that can be used.</summary>
        public List<string> Broken { get; private set; }
        /// <summary>False until the player's own have been found.</summary>
        public bool IsReady { get; private set; }
        /// <summary>Another number when something here is new.</summary>
        public int Version { get; private set; }

        /// <param name="drawing">What shows the objects of the city now, or null.</param>
        /// <param name="folder">Where the small pictures are kept.</param>
        public Shelf(Func<Drawing> drawing, string folder)
        {
            _drawing = drawing;
            _folder = folder;
            All = new List<Kept>();
            Broken = new List<string>();
        }

        // Finding them

        private static string[] Own { get { return new string[] { Library.Things, Library.OldThings }; } }

        /// <summary>Begins to look for the files. What is new is there after a <see cref="Tick"/>.</summary>
        public void Look()
        {
            // The ones from the Workshop are found together with the pictures. That takes longer, so the player's own are shown first.
            Library.Look();
            _looks = true;
            _again = !Library.IsReady;
            string[] own = Own, others = _again ? new string[0] : Library.Index.Parcels.ToArray();
            _worker.Do(delegate
            {
                List<string> broken = new List<string>();
                List<Kept> found = Kept.Find(own, others, broken);
                lock (_door)
                {
                    _found = found;
                    _foundBroken = broken;
                }
            });
        }

        private void Take(List<Kept> found, List<string> broken)
        {
            // What is known about a file still counts when it has not been changed.
            for (int i = 0; i < found.Count; i++)
            {
                Kept known = All.Find(found[i].Same);
                if (known != null) found[i] = known;
            }
            foreach (string file in broken) if (!Broken.Contains(file)) Log.Write("Nothing in " + Path.GetFileName(file) + " can be used.");
            All = found;
            Broken = broken;
            IsReady = true;
            Version++;
        }

        /// <summary>Something that was kept just now.</summary>
        public void Add(Kept k)
        {
            All.RemoveAll(delegate(Kept old) { return old.Path == k.Path; });
            All.Add(k);
            All.Sort(Kept.Order);
            Newest = k;
            Version++;
            Look();
        }

        /// <summary>What was kept last, until somebody has shown it. Then it is null.</summary>
        public Kept Newest;

        /// <summary>One of the player's own by its name, or null.</summary>
        public Kept Named(string name) { return All.Find(delegate(Kept k) { return k.IsOwn && string.Equals(k.Name, name, StringComparison.CurrentCultureIgnoreCase); }); }

        /// <summary>What is used each time the player makes something of an asset, or null.</summary>
        public Kept InsteadOf(string asset)
        {
            // The panel may not have been open in this city yet, and reading the first lines of the files takes no time.
            if (!IsReady)
            {
                List<string> broken = new List<string>();
                Take(Kept.Find(Own, Library.IsReady ? Library.Index.Parcels.ToArray() : new string[0], broken), broken);
            }
            return All.Find(delegate(Kept k) { return k.Instead == asset; });
        }

        // Getting to know them

        /// <summary>Somebody looks at one of them, so it is read as soon as possible.</summary>
        public void See(Kept k)
        {
            if (k.IsRead || _asked.ContainsKey(k)) return;
            _asked[k] = true;
            _worker.Do(delegate
            {
                Job job = new Job { Thing = k };
                try
                {
                    job.Parcel = k.Read();
                    job.Small = ReadSmall(SmallOf(k));
                }
                catch (IOException e)
                {
                    Log.Write(Path.GetFileName(k.Path) + " cannot be read. " + e.Message);
                    job.Parcel = new Parcel();
                }
                lock (_door) _read.Add(job);
            });
        }

        /// <summary>Has to be called in every frame while the panel is open. <see cref="Version"/> goes up when something is new.</summary>
        public void Tick()
        {
            List<Kept> found;
            List<string> broken;
            Job job = null, drawn = null;
            lock (_door)
            {
                found = _found;
                broken = _foundBroken;
                _found = null;
                if (_read.Count > 0) job = _read[0];
                if (_drawn.Count > 0) { drawn = _drawn[0]; _drawn.RemoveAt(0); }
            }
            if (found != null) Take(found, broken);
            if (!_looks || _again && Library.IsReady) Look();
            if (drawn != null)
            {
                drawn.Thing.Picture = drawn.Small;
                Version++;
            }
            if (job != null && Library.IsReady && _drawing() != null && Go(job)) lock (_door) _read.Remove(job);
        }

        /// <returns>True when there is no more to do for it here.</returns>
        private bool Go(Job job)
        {
            Drawing drawing = _drawing();
            if (_shows != drawing)
            {
                // Everything in the city has been shown anew, and what was used of the old one is gone.
                lock (_door) foreach (Job j in _read) j.Posing = null;
                _shows = drawing;
            }
            Stopwatch time = Stopwatch.StartNew();
            List<StoredObject> objects = job.Parcel.Objects;
            // Something that nothing in the city is made of has to be opened first.
            while (job.Opened < objects.Count)
            {
                drawing.Find(objects[job.Opened++]);
                if (time.Elapsed.TotalMilliseconds >= Time) return false;
            }
            Kept k = job.Thing;
            if (!k.IsRead)
            {
                k.Count = objects.Count;
                k.HasPlaces = job.Parcel.HasPlaces;
                k.Stays = job.Parcel.Stays;
                k.Leader = job.Parcel.Leader;
                k.Missing = Lacks(objects);
                k.IsRead = true;
                _asked.Remove(k);
                Version++;
            }
            bool whole = k.Missing.Things.Count == 0;
            if (whole && job.Small != null) { k.Picture = job.Small; return true; }
            if (job.Posing == null) job.Posing = new Drawing.Posing(drawing, objects);
            if (!job.Posing.Go(Time - (float)time.Elapsed.TotalMilliseconds)) return false;
            job.Posing.Close();
            List<Figure> figures = job.Posing.Figures;
            job.Parcel = null;
            if (figures.Count == 0) return true;
            _worker.Do(delegate
            {
                job.Small = Portrait.Of(figures, Side);
                lock (_door) _drawn.Add(job);
                if (whole && job.Small != null) WriteSmall(SmallOf(k), job.Small);
            });
            return true;
        }

        /// <summary>What these objects need that is not here.</summary>
        public Missing Lacks(List<StoredObject> objects)
        {
            Drawing drawing = _drawing();
            return Missing.In(objects, drawing.CanShow, delegate(string p) { return Library.Index.Find(p) != null; }, drawing.Fonts.Has);
        }

        /// <summary>The player may have added pictures or packages, so everything is looked at again.</summary>
        public void Forget()
        {
            _worker.Forget();
            lock (_door)
            {
                _found = null;
                foreach (Job j in _read) if (j.Posing != null && _shows == _drawing()) j.Posing.Close();
                _read.Clear();
                _drawn.Clear();
            }
            _asked.Clear();
            foreach (Kept k in All) { k.IsRead = false; k.Picture = null; }
            Version++;
            Look();
        }

        public void Close() { _worker.Close(); }

        // Small pictures

        private string SmallOf(Kept k) { return Path.Combine(_folder, SmallPictures.NameOf(k.Path) + ".thing"); }

        private static Pixels ReadSmall(string file)
        {
            if (!File.Exists(file)) return null;
            byte[] b = File.ReadAllBytes(file);
            if (b.Length != 1 + Side * Side * 4 || b[0] != Drawn) return null;
            Color32[] colors = new Color32[Side * Side];
            for (int i = 0, at = 1; i < colors.Length; i++, at += 4) colors[i] = new Color32(b[at], b[at + 1], b[at + 2], b[at + 3]);
            return new Pixels { Width = Side, Height = Side, Colors = colors };
        }

        private static void WriteSmall(string file, Pixels p)
        {
            byte[] b = new byte[1 + p.Colors.Length * 4];
            b[0] = Drawn;
            for (int i = 0, at = 1; i < p.Colors.Length; i++, at += 4) { Color32 c = p.Colors[i]; b[at] = c.r; b[at + 1] = c.g; b[at + 2] = c.b; b[at + 3] = c.a; }
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllBytes(file, b);
        }
    }
}
