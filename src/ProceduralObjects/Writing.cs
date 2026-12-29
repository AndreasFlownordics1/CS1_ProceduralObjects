using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// Shows what the player writes on an object while it is being written. The picture of that one object is painted anew each time, and nothing
    /// else has to be made. All others get their pictures when the writing is over.
    /// </summary>
    public sealed partial class Drawing
    {
        private StoredObject _written;
        /// <summary>Its picture is a draft now. That begins with the first change.</summary>
        private bool _drafted;
        /// <summary>How it looked before that. When everything is taken back, that picture does not have to be made again.</summary>
        private Look _before;
        /// <summary>Those that have something new written on them and do not show it yet.</summary>
        private readonly Dictionary<StoredObject, bool> _later = new Dictionary<StoredObject, bool>();

        /// <summary>The object that is written on now, or null.</summary>
        public StoredObject Written
        {
            get { return _written; }
            set
            {
                if (_written == value) return;
                StoredObject was = _written;
                bool drafted = _drafted;
                _written = value;
                _drafted = false;
                if (!drafted) return;
                Again(was);
                if (_before != null) _looks.Leave(_before);
                _before = null;
            }
        }

        public Fonts Fonts { get { return _looks.Pictures.Fonts; } }

        /// <summary>Has to be told when nothing but the texts and colored fields of an object are different.</summary>
        public void Write(StoredObject o)
        {
            Shown s;
            if (o != _written || !_objects.TryGetValue(o, out s)) { _later[o] = true; return; }
            if (_drafted) { _looks.Write(s.Look, o, s.Asset); return; }
            _drafted = true;
            _before = s.Look;
            _looks.Use(_before);
            Change(o);
        }

        /// <summary>Shows what has been written on all others.</summary>
        public void Finish()
        {
            if (_later.Count == 0) return;
            List<StoredObject> all = new List<StoredObject>(_later.Keys);
            _later.Clear();
            foreach (StoredObject o in all) Again(o);
        }

        // Its picture

        /// <summary>The picture an object shows now, or null when it is not shown.</summary>
        public Texture PictureOf(StoredObject o)
        {
            Shown s;
            return _objects.TryGetValue(o, out s) ? s.Look.Material.mainTexture : null;
        }

        /// <summary>The size of the picture that its texts and fields are placed on, in pixels. Nothing when it is not shown.</summary>
        public Vector2 SheetOf(StoredObject o)
        {
            Shown s;
            return _objects.TryGetValue(o, out s) ? _looks.Pictures.SizeOf(o, s.Asset) : Vector2.zero;
        }

        /// <summary>Whether something can be written on an object. The game bends surfaces, and their picture with them.</summary>
        public static bool CanWrite(Asset asset) { return asset != null && !asset.Bent; }

        // Where it is on the object

        private static readonly Form NoPaper = new Form { Points = new Vector3[0], Triangles = new int[0], Picture = new Vector2[0] };

        /// <summary>The shape of an object with its picture on it. There is nothing in it when the game keeps that to itself.</summary>
        private Form Paper(Shown s)
        {
            if (s.Paper != null) return s.Paper;
            if (s.Asset.Form == null || !CanWrite(s.Asset)) return s.Paper = NoPaper;
            Form f = s.Asset.Decal ? Floor(s) : Here(s);
            return s.Paper = f == null || f.Picture == null || f.Picture.Length != f.Points.Length ? NoPaper : f.Seen(s.Asset.Real);
        }

        /// <summary>The same, for somebody who wants to know whether it is still the one it was. Null when the object is not shown.</summary>
        public Form PaperOf(StoredObject o)
        {
            Shown s;
            return _objects.TryGetValue(o, out s) ? Paper(s) : null;
        }

        /// <summary>The part of an object that a line meets.</summary>
        /// <param name="patch">In the object's own directions. <see cref="Stand"/> tells where that is in the city.</param>
        /// <returns>False when it shows no picture there.</returns>
        public bool Meets(StoredObject o, Ray line, out Patch patch)
        {
            patch = new Patch();
            float far;
            Form paper = PaperOf(o);
            if (paper == null || paper.Triangles.Length == 0) return false;
            line = Own(o, line);
            return Patch.Under(paper, line.origin, line.direction, out patch, out far);
        }

        /// <summary>The part of an object that can be written on, as close as can be to a line. It is the one the line meets, unless that shows its picture the other way around.</summary>
        public bool Readable(StoredObject o, Ray line, out Patch patch)
        {
            bool met = Meets(o, line, out patch);
            if (met && !patch.IsMirrored) return true;
            Form paper = PaperOf(o);
            if (paper == null || paper.Triangles.Length == 0) return false;
            line = Own(o, line);
            Patch other;
            if (!Patch.Readable(paper, line.origin, line.direction, out other)) return met;
            patch = other;
            return true;
        }

        /// <summary>The part of an object that shows a place on its picture, as close as can be to a line and on a side that is seen.</summary>
        /// <param name="at">From 0 to 1, from the left and from the bottom.</param>
        public bool Finds(StoredObject o, Vector2 at, Ray line, out Patch patch)
        {
            patch = new Patch();
            Form paper = PaperOf(o);
            if (paper == null || paper.Triangles.Length == 0) return false;
            line = Own(o, line);
            return Patch.Showing(paper, at, line.origin, line.direction, out patch);
        }

        /// <summary>How much of its picture an object shows on the same side as a part of it, as in <see cref="Patch.Room"/>.</summary>
        public Rect Room(StoredObject o, Patch patch) { return patch.Room(PaperOf(o) ?? NoPaper); }

        /// <summary>The line is moved to where an object keeps its points, and not the other way around.</summary>
        private Ray Own(StoredObject o, Ray line)
        {
            Vector3 at;
            Quaternion turn;
            Find(o, out at, out turn);
            Quaternion back = Quaternion.Inverse(turn);
            return new Ray(back * (line.origin - at), back * line.direction);
        }

        /// <summary>Where a part of an object is in the city now.</summary>
        public Patch Stand(StoredObject o, Patch patch)
        {
            Vector3 at;
            Quaternion turn;
            Find(o, out at, out turn);
            return patch.Moved(at, turn);
        }

        /// <summary>How many meters the whole picture of an object covers, from side to side and from top to bottom.</summary>
        public Vector2 MetersOf(StoredObject o)
        {
            Shown s;
            if (!_objects.TryGetValue(o, out s)) return Vector2.one;
            Form paper = Paper(s);
            if (s.Meters == Vector2.zero) s.Meters = Patch.Meters(paper);
            // Nobody knows how the picture lies on it, so it is taken as if it covered one side.
            Vector3 size = s.Meters.x > 0f && s.Meters.y > 0f ? Vector3.zero : BoxOf(o).size;
            if (size != Vector3.zero) s.Meters = new Vector2(Mathf.Max(0.1f, Mathf.Max(size.x, size.z)), Mathf.Max(0.1f, size.y));
            return s.Meters;
        }
    }
}
