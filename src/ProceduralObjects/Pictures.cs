using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// The pictures on objects: the player's own, the ones from the Workshop, and any of these or of the game's own with texts and colored
    /// fields on it. A picture is only opened when an object shows it, is there once for all that show the same, and goes away with the last
    /// of them. Only one with something painted on it waits a little, because an undo may ask for it again.
    /// </summary>
    public sealed class Pictures
    {
        /// <summary>Below this a picture is too small to be worth packing.</summary>
        private const int Small = 16;
        /// <summary>What the pictures that wait may take up on the graphics card.</summary>
        private const long MostLeft = 64L << 20;

        private readonly Func<PictureIndex> _index;
        private readonly Fonts _fonts;
        private readonly Dictionary<string, PictureFile> _files = new Dictionary<string, PictureFile>();
        private readonly Dictionary<string, Shared> _all = new Dictionary<string, Shared>();
        /// <summary>Pictures to paint on. The same one is often used for many signs, so they stay until <see cref="Rest"/>.</summary>
        private readonly Dictionary<string, Pixels> _under = new Dictionary<string, Pixels>();
        /// <summary>How far the fields reach on each picture that is not on this computer.</summary>
        private readonly Dictionary<string, int> _reach = new Dictionary<string, int>();
        /// <summary>How large the pictures are that somebody has asked about.</summary>
        private readonly Dictionary<string, Vector2> _sizes = new Dictionary<string, Vector2>();

        private sealed class Shared { public Texture2D Texture; public int Users; public long Bytes; }

        /// <summary>The names of those that wait, the oldest first.</summary>
        private readonly List<string> _left = new List<string>();
        private long _leftBytes;

        /// <summary>What went wrong, for the log. Each line is there once.</summary>
        public readonly List<string> Problems = new List<string>();

        /// <param name="index">Knows where the pictures are. It is only asked when an object has one.</param>
        public Pictures(Func<PictureIndex> index)
        {
            _index = index;
            _fonts = new Fonts(delegate { return _index().Fonts; }, Open);
            Largest = 2048;
        }

        public Fonts Fonts { get { return _fonts; } }
        /// <summary>A picture that is wider or higher than this is made smaller. It is a power of two.</summary>
        public int Largest { get; set; }
        /// <summary>How many are shown.</summary>
        public int Count { get { return _all.Count - _left.Count; } }
        /// <summary>What those take up on the graphics card.</summary>
        public long Bytes { get { long sum = 0; foreach (Shared s in _all.Values) sum += s.Bytes; return sum - _leftBytes; } }

        /// <summary>The picture an object asks for, or null when it asks for none or it is not on this computer.</summary>
        public PictureFile File(StoredObject o)
        {
            if (!o.HasPicture || !PictureIndex.Names(o.Picture)) return null;
            PictureFile file;
            if (!_files.TryGetValue(o.Picture, out file)) _files[o.Picture] = file = _index().Find(o.Picture);
            return file;
        }

        /// <summary>
        /// Looks at how far texts and fields reach on pictures that are not here. They were placed by the size of the picture, and this is all
        /// that is left of it.
        /// </summary>
        public void Learn(List<StoredObject> objects)
        {
            foreach (StoredObject o in objects)
            {
                if (!o.HasPicture || !Painter.Any(o.Fields) || !PictureIndex.Names(o.Picture) || File(o) != null) continue;
                int reach;
                _reach.TryGetValue(o.Picture, out reach);
                _reach[o.Picture] = Math.Max(reach, Painter.Reach(o.Fields, _fonts.Find));
            }
        }

        /// <summary>A name for what an object shows, the same for all that show the same. Null when it is only the asset's own picture.</summary>
        public string Name(StoredObject o, Asset asset)
        {
            PictureFile file = File(o);
            // The old mod did not write on surfaces, and a city can still have fields there from before an object was one.
            if (asset.Bent || !Painter.Any(o.Fields)) return file == null ? null : file.Path;
            StringBuilder s = new StringBuilder(Under(o, asset, file));
            foreach (StoredField f in o.Fields)
            {
                s.Append('\n').Append(f.Kind).Append(' ').Append(Number(f.X)).Append(Number(f.Y));
                if (f.Kind == StoredField.Rectangle) s.Append(f.Width).Append(' ').Append(f.Height).Append(' ').Append(f.Border).Append(' ');
                else s.Append(Number(f.ScaleX)).Append(Number(f.ScaleY)).Append(f.Size).Append(' ').Append(f.Spacing).Append(' ').Append(f.Style).Append(' ').Append(f.Turn).Append(' ').Append(f.Font).Append('\r').Append(f.Text).Append('\r');
                Append(s, f.Color);
                if (f.Kind == StoredField.Rectangle && f.Border > 0) Append(s, f.BorderColor);
            }
            return s.ToString();
        }

        private static string Number(float f) { return f.ToString("R", CultureInfo.InvariantCulture) + " "; }
        private static void Append(StringBuilder s, float[] color) { if (color != null) foreach (float f in color) s.Append(Number(f)); s.Append('|'); }

        /// <summary>The name of what is painted on.</summary>
        private string Under(StoredObject o, Asset asset, PictureFile file)
        {
            if (file != null) return file.Path;
            int reach = Reach(o);
            return asset.Name + (asset.Building ? " B" : " P") + (reach > 0 ? " " + reach : "");
        }

        private int Reach(StoredObject o)
        {
            int reach;
            return o.HasPicture && o.Picture != null && _reach.TryGetValue(o.Picture, out reach) ? reach : 0;
        }

        /// <summary>The size of the picture that the texts and fields of an object are placed on, in pixels. It can be larger than what is shown.</summary>
        public Vector2 SizeOf(StoredObject o, Asset asset)
        {
            PictureFile file = File(o);
            string under = Under(o, asset, file);
            Vector2 size;
            if (_sizes.TryGetValue(under, out size)) return size;
            if (file == null)
            {
                int reach = Reach(o);
                size = reach > 0 ? new Vector2(reach, reach) : new Vector2(asset.PictureWidth, asset.PictureHeight);
            }
            else
            {
                int width = 0, height = 0;
                bool known = false;
                try { known = Png.Size(file.Path, out width, out height); }
                catch (IOException) { }
                Pixels p = known ? null : Below(o, asset, file);
                size = known ? new Vector2(width, height) : new Vector2(p.Width, p.Height);
            }
            return _sizes[under] = size;
        }

        /// <summary>The picture with a name from <see cref="Name"/>. Whoever gets it says so with <see cref="Leave"/> when it is not needed any more.</summary>
        /// <returns>Null when it cannot be read.</returns>
        public Texture Get(string name, StoredObject o, Asset asset)
        {
            Shared shared;
            if (!_all.TryGetValue(name, out shared))
            {
                shared = new Shared();
                try
                {
                    Pixels p = Make(o, asset);
                    if (p != null) shared.Texture = Pack(p, out shared.Bytes);
                }
                catch (Exception e) { Problem(asset.Name + ", " + o.Picture + ": " + e); }
                _all[name] = shared;
            }
            if (shared.Users++ == 0 && _left.Remove(name)) _leftBytes -= shared.Bytes;
            return shared.Texture;
        }

        public void Leave(string name)
        {
            Shared shared;
            if (name == null || !_all.TryGetValue(name, out shared) || --shared.Users > 0) return;
            // A file is opened again in no time, and the player may have changed it since. To paint a sign takes longer.
            if (name.IndexOf('\n') < 0 || shared.Texture == null) { Drop(name); return; }
            _left.Add(name);
            _leftBytes += shared.Bytes;
            while (_leftBytes > MostLeft) Drop(_left[0]);
        }

        private void Drop(string name)
        {
            Shared shared = _all[name];
            if (_left.Remove(name)) _leftBytes -= shared.Bytes;
            Away.With(shared.Texture);
            _all.Remove(name);
        }

        /// <summary>Lets go of the pictures that wait.</summary>
        public void DropLeft() { while (_left.Count > 0) Drop(_left[_left.Count - 1]); }

        /// <summary>Lets go of what is only needed to make pictures. Call it when a round of them is finished.</summary>
        public void Rest()
        {
            _under.Clear();
            _fonts.Forget();
        }

        public void Close()
        {
            foreach (Shared s in _all.Values) Away.With(s.Texture);
            _all.Clear();
            _left.Clear();
            _leftBytes = 0;
            _files.Clear();
            _sizes.Clear();
            Rest();
        }

        private void Problem(string text)
        {
            if (Problems.Contains(text)) return;
            Problems.Add(text);
            Log.Write("A picture could not be shown. " + text);
        }

        // Making them

        private Pixels Make(StoredObject o, Asset asset)
        {
            PictureFile file = File(o);
            bool painted = !asset.Bent && Painter.Any(o.Fields);
            if (!painted) return Open(file.Path);
            Pixels p = Below(o, asset, file);
            p = new Pixels { Width = p.Width, Height = p.Height, Colors = (Color32[])p.Colors.Clone() };
            Painter.Paint(p.Colors, p.Width, p.Height, o.Fields, _fonts.Find);
            return p;
        }

        /// <summary>The picture on an object as it is before it is made smaller and packed. It has its texts and fields, but not its color.</summary>
        internal Pixels Whole(StoredObject o, Asset asset)
        {
            Pixels p = Name(o, asset) == null ? null : Make(o, asset);
            return p ?? Read(asset.Material.mainTexture, asset.PictureWidth, asset.PictureHeight);
        }

        /// <summary>What the texts and fields of an object are painted on.</summary>
        private Pixels Below(StoredObject o, Asset asset, PictureFile file)
        {
            string under = Under(o, asset, file);
            Pixels p;
            if (_under.TryGetValue(under, out p)) return p;
            int reach = Reach(o);
            p = file != null ? Open(file.Path) : null;
            if (p == null) p = Read(asset.Material.mainTexture, reach > 0 ? reach : asset.PictureWidth, reach > 0 ? reach : asset.PictureHeight);
            return _under[under] = p;
        }

        /// <summary>Reads a file, or gives null when it is no picture.</summary>
        private Pixels Open(string path)
        {
            Texture2D t = new Texture2D(2, 2, TextureFormat.ARGB32, false);
            try
            {
                if (System.IO.File.Exists(path) && t.LoadImage(System.IO.File.ReadAllBytes(path))) return new Pixels { Width = t.width, Height = t.height, Colors = t.GetPixels32() };
                Problem(path + (System.IO.File.Exists(path) ? " is not a picture." : " is not there."));
                return null;
            }
            finally { Away.With(t); }
        }

        /// <summary>Gets the pixels of a picture that is on the graphics card, in another size if need be.</summary>
        internal static Pixels Read(Texture from, int width, int height) { return Read(from, width, height, false); }

        /// <param name="numbers">It is no picture to look at. What it holds are numbers for a shader, and they are given as the shader gets them.</param>
        internal static Pixels Read(Texture from, int width, int height, bool numbers)
        {
            RenderTexture before = RenderTexture.active, target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, numbers ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB);
            Graphics.Blit(from != null ? from : Texture2D.whiteTexture, target);
            RenderTexture.active = target;
            Texture2D t = new Texture2D(width, height, TextureFormat.ARGB32, false);
            t.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(target);
            Pixels p = new Pixels { Width = width, Height = height, Colors = t.GetPixels32() };
            Away.With(t);
            return p;
        }

        /// <summary>
        /// Puts a picture on the graphics card, packed to half a byte for each pixel and with smaller copies for the distance. None of the game's
        /// shaders looks at how transparent it is, so that is left out.
        /// </summary>
        private Texture2D Pack(Pixels p, out long bytes)
        {
            while (p.Width > Largest || p.Height > Largest) p = Shrink.Half(p);
            bool pack = p.Width >= Small && p.Height >= Small;
            int width = pack ? Shrink.Side(p.Width) : p.Width, height = pack ? Shrink.Side(p.Height) : p.Height;
            if (width != p.Width || height != p.Height) p = Shrink.To(p, width, height);
            Texture2D t = new Texture2D(p.Width, p.Height, TextureFormat.RGB24, true) { name = "CS1_ProceduralObjects", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            t.SetPixels32(p.Colors);
            t.Apply(true);
            if (pack) t.Compress(true);
            t.Apply(false, true);
            bytes = (long)p.Width * p.Height * (pack ? 2 : 16) / 3;
            return t;
        }

        // Writing on them

        /// <summary>Paints the picture of an object that somebody is writing on. It takes a few milliseconds, where a finished one takes a hundred times as long.</summary>
        internal void Paint(Draft d, StoredObject o, Asset asset)
        {
            try
            {
                PictureFile file = File(o);
                string under = Under(o, asset, file);
                if (d.Under != under) d.Begin(under, Below(o, asset, file));
                d.Paint(o.Fields, _fonts.Find);
            }
            catch (Exception e) { Problem(asset.Name + ", " + o.Picture + ": " + e); }
        }
    }

    /// <summary>
    /// The picture of an object while somebody writes on it. The same one is painted anew with every letter, and it is packed like all others only
    /// when the writing is over.
    /// </summary>
    internal sealed class Draft
    {
        /// <summary>The longer side is never longer, because it would take too long to paint. What the player sees of it on the screen is smaller than that.</summary>
        private const int Largest = 1024;

        /// <summary>What it is painted on.</summary>
        public string Under { get; private set; }
        /// <summary>What the object shows. Null when it has never been painted.</summary>
        public RenderTexture Picture { get; private set; }

        private Pixels _below;
        /// <summary>How large it is, as a part of the picture that the places are counted on.</summary>
        private float _part;
        private Texture2D _page;
        /// <summary>All of it, and only the first fields. Those that lie below the one that is changed do not have to be painted again.</summary>
        private Color32[] _colors, _lower;
        private int _painted;
        private readonly List<StoredField> _fields = new List<StoredField>();
        private readonly List<Letters> _letters = new List<Letters>();

        private sealed class Letters { public StoredField Of; public Stamp Stamp; public bool Used; }

        public void Begin(string under, Pixels below)
        {
            float width = below.Width;
            while (below.Width > Largest || below.Height > Largest) below = Shrink.Half(below);
            Under = under;
            _part = below.Width / width;
            _fields.Clear();
            _painted = 0;
            _letters.Clear();
            if (_below == null || _below.Width != below.Width || _below.Height != below.Height)
            {
                Close();
                _page = new Texture2D(below.Width, below.Height, TextureFormat.RGBA32, false) { name = "CS1_ProceduralObjects" };
                // The graphics card makes the smaller copies for the distance itself.
                Picture = new RenderTexture(below.Width, below.Height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                {
                    name = "CS1_ProceduralObjects", useMipMap = true, autoGenerateMips = true, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8
                };
                _colors = new Color32[below.Colors.Length];
                _lower = new Color32[below.Colors.Length];
            }
            _below = below;
            // The city does not look at how transparent a picture is, but the panel does.
            if (Array.Exists(below.Colors, delegate(Color32 c) { return c.a != 255; })) _below = new Pixels { Width = below.Width, Height = below.Height, Colors = Array.ConvertAll<Color32, Color32>(below.Colors, delegate(Color32 c) { return new Color32(c.r, c.g, c.b, 255); }) };
            Array.Copy(_below.Colors, _lower, _lower.Length);
        }

        /// <param name="fields">Can be null.</param>
        public void Paint(List<StoredField> fields, Func<string, Lettering> font)
        {
            int count = fields == null ? 0 : fields.Count, same = 0;
            while (same < count && same < _fields.Count && ReferenceEquals(fields[same], _fields[same])) same++;
            if (same < _painted)
            {
                Array.Copy(_below.Colors, _lower, _lower.Length);
                _painted = 0;
            }
            foreach (Letters l in _letters) l.Used = false;
            for (; _painted < same; _painted++) Put(_lower, fields[_painted], font);
            Array.Copy(_lower, _colors, _colors.Length);
            for (int i = same; i < count; i++) Put(_colors, fields[i], font);
            _letters.RemoveAll(delegate(Letters l) { return !l.Used; });
            _fields.Clear();
            if (fields != null) _fields.AddRange(fields);
            _page.SetPixels32(_colors);
            _page.Apply(false);
            RenderTexture before = RenderTexture.active;
            Graphics.Blit(_page, Picture);
            RenderTexture.active = before;
        }

        private void Put(Color32[] to, StoredField f, Func<string, Lettering> font)
        {
            StoredField small = _part < 1f ? Painter.Smaller(f, _part) : f;
            if (f.Kind == StoredField.Rectangle) { Painter.Fill(to, _below.Width, _below.Height, small); return; }
            // The letters are the same when a text is only moved or gets another color.
            Letters l = _letters.Find(delegate(Letters n) { return IsWrittenLike(n.Of, f); });
            if (l == null) _letters.Add(l = new Letters { Of = f, Stamp = Painter.Letters(small, font) });
            l.Used = true;
            Painter.Put(to, _below.Width, _below.Height, small, l.Stamp);
        }

        private static bool IsWrittenLike(StoredField a, StoredField b)
        {
            return a.Text == b.Text && a.Font == b.Font && a.Size == b.Size && a.Style == b.Style && a.Spacing == b.Spacing && a.Turn == b.Turn && a.ScaleX == b.ScaleX && a.ScaleY == b.ScaleY;
        }

        public void Close()
        {
            Away.With(_page);
            Away.With(Picture);
            _page = null;
            Picture = null;
        }
    }
}
