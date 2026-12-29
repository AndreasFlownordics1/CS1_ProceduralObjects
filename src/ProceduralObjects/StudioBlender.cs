using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>
    /// Taking shapes out to a file that Blender and other 3D programs can read, and bringing them back. One thing is written in its own
    /// directions, and several the way they stand together. As long as the player has chosen what was taken out, the file is read again each time
    /// the other program writes it.
    /// </summary>
    public sealed partial class Studio
    {
        /// <summary>More points than this are too much for one file.</summary>
        private const int MostOut = 250000;
        /// <summary>How often the file is looked at, in seconds.</summary>
        private const float LookEvery = 0.7f;

        /// <summary>What was taken out last.</summary>
        private sealed class Out
        {
            public string Path;
            public List<StoredObject> Of;
            /// <summary>When the file was written that is known, and when the one was that is there now.</summary>
            public DateTime Known, Seen;
        }

        private Out _out;
        private float _nextLook;
        /// <summary>Pictures that are still to be written. One takes a while, so there is one in each frame.</summary>
        private readonly Queue<Action> _painting = new Queue<Action>();

        /// <summary>Whether there is something chosen whose shape can be written to a file.</summary>
        public bool CanTakeOut { get { return Settings.Has(Function.Blender) && Editor.Main != null && !Editor.IsFixed && Editor.Chosen.Count <= MostOut && HasForm(Editor.Main); } }

        private bool HasForm(StoredObject o)
        {
            Asset asset = Drawing.AssetOf(o);
            return asset != null && asset.Form != null;
        }

        /// <summary>The file for what is chosen. It has the same name each time, so that it is found again.</summary>
        public string ShapeFile
        {
            get
            {
                StoredObject lead = Leader(Editor.Chosen);
                string name = NameOf(lead) + " " + lead.Id;
                if (Editor.Chosen.Count > 1) name = string.Format(Text.WithMore, name, Editor.Chosen.Count - 1);
                return Path.Combine(Library.Shapes, Wavefront.Plain(name + " " + City.Name) + Wavefront.End);
            }
        }

        /// <summary>The one that all others are written along. It does not matter in which order they were chosen.</summary>
        private static StoredObject Leader(ICollection<StoredObject> all)
        {
            StoredObject first = null;
            foreach (StoredObject o in all)
            {
                bool leads = o.InGroup && o.Group == StoredObject.Root, led = first != null && first.InGroup && first.Group == StoredObject.Root;
                if (first == null || leads && !led || leads == led && o.Id < first.Id) first = o;
            }
            return first;
        }

        /// <summary>What is chosen, as other programs get it.</summary>
        /// <param name="paint">Tells the name of the picture on an object. Null when nobody needs it.</param>
        private List<KeyValuePair<StoredObject, Model>> Models(Converter<StoredObject, string> paint)
        {
            List<StoredObject> all = new List<StoredObject>(Editor.Chosen);
            all.RemoveAll(delegate(StoredObject o) { return !HasForm(o); });
            all.Sort(delegate(StoredObject a, StoredObject b) { return a.Id.CompareTo(b.Id); });
            List<KeyValuePair<StoredObject, Model>> models = new List<KeyValuePair<StoredObject, Model>>();
            int points = 0;
            foreach (StoredObject o in all)
            {
                Predicate<int> counts;
                Form f = Drawing.SeenForm(o, out counts);
                if (f == null || (points += f.Points.Length) > MostOut) continue;
                if (all.Count > 1)
                {
                    Vector3 at;
                    Quaternion turn;
                    Frame(o, out at, out turn);
                    f = f.Copy();
                    f.Points = Array.ConvertAll<Vector3, Vector3>(f.Points, delegate(Vector3 p) { return at + turn * p; });
                    f.Normals = Array.ConvertAll<Vector3, Vector3>(f.Normals, delegate(Vector3 n) { return turn * n; });
                }
                models.Add(new KeyValuePair<StoredObject, Model>(o, new Model(o.Id + "_" + Wavefront.Plain(NameOf(o)), paint == null ? null : paint(o), f, counts)));
            }
            return points > MostOut ? null : models;
        }

        /// <summary>Where one of several things stands in the file.</summary>
        private void Frame(StoredObject o, out Vector3 at, out Quaternion turn)
        {
            StoredObject lead = Leader(Editor.Chosen);
            Quaternion back = Quaternion.Inverse(Heading(Editor.Facing(lead)));
            at = back * (Editor.At(o) - Editor.At(lead));
            turn = back * Editor.Facing(o);
        }

        // Out

        public void TakeShapeOut()
        {
            if (!CanTakeOut) return;
            Editor.End();
            string path = ShapeFile;
            bool asks = false;
            if (!Try(delegate { if (File.Exists(path)) using (StreamReader from = new StreamReader(path)) asks = !Wavefront.IsUntouched(from); })) return;
            if (!asks) { TakeShapeOut(path); return; }
            _controller.Ask(string.Format(Text.ShapeAsk, Path.GetFileName(path)), Text.KeepYes, delegate { if (CanTakeOut && ShapeFile == path) TakeShapeOut(path); });
        }

        private void TakeShapeOut(string path)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            Dictionary<string, Wavefront.Paint> paints = new Dictionary<string, Wavefront.Paint>();
            Dictionary<Wavefront.Paint, StoredObject> on = new Dictionary<Wavefront.Paint, StoredObject>();
            List<KeyValuePair<StoredObject, Model>> models = Models(delegate(StoredObject o)
            {
                string look = Drawing.LookOf(o);
                Wavefront.Paint p;
                if (!paints.TryGetValue(look, out p))
                {
                    string own = paints.Count == 0 ? name : name + "_" + (paints.Count + 1);
                    paints[look] = p = new Wavefront.Paint { Name = own, File = own + ".png", IsClear = Drawing.HasHoles(o) };
                    on[p] = o;
                }
                return p.Name;
            });
            if (models == null) { Say(Text.ShapeTooMuch); return; }
            string paintFile = name + Wavefront.PaintEnd;
            if (!Try(delegate
            {
                Directory.CreateDirectory(Library.Shapes);
                using (StreamWriter to = new StreamWriter(Path.Combine(Library.Shapes, paintFile))) Wavefront.Write(to, paints.Values);
                using (StreamWriter to = new StreamWriter(path)) Wavefront.Write(to, paintFile, models.ConvertAll<Model>(delegate(KeyValuePair<StoredObject, Model> m) { return m.Value; }));
            })) return;
            _painting.Clear();
            foreach (KeyValuePair<Wavefront.Paint, StoredObject> p in on)
            {
                string file = Path.Combine(Library.Shapes, p.Key.File);
                StoredObject o = p.Value;
                _painting.Enqueue(delegate { WritePaint(file, o); });
            }
            DateTime now = File.GetLastWriteTimeUtc(path);
            _out = new Out { Path = path, Of = new List<StoredObject>(Editor.Chosen), Known = now, Seen = now };
            Say(string.Format(Text.ShapeWentOut, Path.GetFileName(path)));
            _panel.Refresh();
        }

        private void WritePaint(string file, StoredObject o)
        {
            Pixels p = Drawing.PaintOf(o);
            if (p == null) return;
            bool clear = Array.Exists(p.Colors, delegate(Color32 c) { return c.a != 255; });
            Texture2D t = new Texture2D(p.Width, p.Height, clear ? TextureFormat.RGBA32 : TextureFormat.RGB24, false);
            t.SetPixels32(p.Colors);
            Try(delegate { File.WriteAllBytes(file, t.EncodeToPNG()); });
            Away.With(t);
        }

        // Back

        public void BringShapeBack()
        {
            if (!CanTakeOut) return;
            Editor.End();
            string path = ShapeFile;
            List<Wavefront.Body> bodies = null;
            if (!Try(delegate
            {
                using (StreamReader from = new StreamReader(path))
                    try { bodies = Wavefront.Read(from); }
                    catch (FormatException e) { Log.Write(path + " cannot be read. " + e.Message); }
            })) return;
            // What is there now is known, also when nothing can be done with it.
            if (_out != null && _out.Path == path) _out.Known = _out.Seen = File.GetLastWriteTimeUtc(path);
            if (bodies == null || bodies.Count == 0) Say(string.Format(Text.ShapeBroken, Path.GetFileName(path)));
            else BringBack(bodies, Path.GetFileName(path));
        }

        private void BringBack(List<Wavefront.Body> bodies, string file)
        {
            List<KeyValuePair<StoredObject, Model>> models = Models(null);
            if (models == null) { Say(Text.ShapeTooMuch); return; }
            Dictionary<StoredObject, Vector3[]> all = new Dictionary<StoredObject, Vector3[]>();
            Model other = null;
            Wavefront.Body its = null;
            int others = 0;
            foreach (KeyValuePair<StoredObject, Model> m in models)
            {
                Wavefront.Body b = Of(m.Key, bodies, models.Count == 1);
                // The other program has taken it out of the file, and that says nothing about the city.
                if (b == null) continue;
                Vector3[] seen = m.Value.In(b), stored = seen == null ? null : Stored(m.Key, m.Value.Form.Points, seen, models.Count > 1);
                if (seen == null) { others++; other = m.Value; its = b; }
                else if (stored != null) all[m.Key] = stored;
            }
            if (all.Count > 0)
            {
                Editor.Do(Text.StepShape, all.Keys, delegate(StoredObject o) { Sizing.Shape(o, Drawing.AssetOf(o), all[o]); });
                Editor.End();
            }
            if (others == 1) Say(string.Format(Text.ShapeOther, Counted(other.Corners.Count), Counted(other.Triangles.Count), Counted(its.Corners.Count), Counted(its.Faces.Count)));
            else if (others > 0) Say(string.Format(Text.ShapeOthers, Counted(others)));
            else Say(string.Format(all.Count > 0 ? Text.ShapeCameBack : Text.ShapeSame, file));
        }

        private static string Counted(int n) { return n.ToString("N0", System.Globalization.CultureInfo.InvariantCulture); }

        /// <summary>The shape in a file that belongs to an object. Its name begins with the number of the object.</summary>
        private static Wavefront.Body Of(StoredObject o, List<Wavefront.Body> bodies, bool alone)
        {
            if (alone && bodies.Count == 1) return bodies[0];
            string number = o.Id.ToString();
            return bodies.Find(delegate(Wavefront.Body b) { return b.Name.StartsWith(number, StringComparison.Ordinal) && (b.Name.Length == number.Length || !char.IsDigit(b.Name[number.Length])); });
        }

        /// <summary>The points of an object as a city stores them, when they are to be seen in other places. Null when none of them has been moved.</summary>
        private Vector3[] Stored(StoredObject o, Vector3[] was, Vector3[] now, bool framed)
        {
            Asset asset = Drawing.AssetOf(o);
            Vector3[] stored = null;
            Vector3 at = Vector3.zero, most = asset.Decal ? Sizing.Picture(o, asset) / 2f : Vector3.zero;
            Quaternion back = Quaternion.identity;
            if (framed)
            {
                Frame(o, out at, out back);
                back = Quaternion.Inverse(back);
            }
            for (int i = 0; i < now.Length; i++)
            {
                if (now[i] == was[i]) continue;
                if (stored == null) stored = (Vector3[])Drawing.FormOf(o).Points.Clone();
                stored[i] = Shaper.Stored(asset, back * (now[i] - at), stored[i], most);
            }
            return stored;
        }

        // Every frame

        /// <summary>Writes the pictures that are left, and looks whether another program has written the file.</summary>
        private void TickOut()
        {
            if (_painting.Count > 0) _painting.Dequeue()();
            if (_out == null || Time.realtimeSinceStartup < _nextLook) return;
            _nextLook = Time.realtimeSinceStartup + LookEvery;
            if (Editor.IsBusy || !IsOut || !File.Exists(_out.Path)) return;
            DateTime now = File.GetLastWriteTimeUtc(_out.Path);
            if (now == _out.Known) return;
            // It could still be writing.
            bool still = now == _out.Seen && IsFree(_out.Path);
            _out.Seen = now;
            if (still) BringShapeBack();
        }

        /// <summary>Whether what was taken out last is what is chosen now.</summary>
        private bool IsOut
        {
            get
            {
                if (_out == null || !Settings.Has(Function.Blender) || Editor.Chosen.Count != _out.Of.Count) return false;
                foreach (StoredObject o in _out.Of) if (!Editor.IsChosen(o)) return false;
                return true;
            }
        }

        private static bool IsFree(string path)
        {
            try { using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None)) return true; }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        /// <summary>Writes all pictures that are left at once, before the city is closed.</summary>
        private void FinishOut()
        {
            while (_painting.Count > 0) _painting.Dequeue()();
        }
    }
}
