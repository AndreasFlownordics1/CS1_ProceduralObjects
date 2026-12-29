using ColossalFramework.UI;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// The picture of an object in the panel, with its texts and colored fields on it. The player clicks them, drags them to their places and
    /// pulls their sides, and can look at a part of the picture more closely.
    /// </summary>
    public sealed class Canvas
    {
        private enum Work
        {
            None,
            /// <summary>The button is down, and the mouse has not moved enough to be a drag.</summary>
            Press,
            /// <summary>A field is dragged or pulled.</summary>
            Field,
            /// <summary>The picture is moved, because only a part of it is shown.</summary>
            View
        }

        /// <summary>In units of the interface.</summary>
        private const float Near = 8f, Still = 3f, ToLine = 5f, Square = 7f, Thin = 1.5f;
        private const float ZoomStep = 1.25f, MostZoom = 16f, Lowest = 90f, Tallest = 190f, TallestNow = 110f;
        /// <summary>The room around the picture, so that the squares at its edges can be reached.</summary>
        private const float Around = 7f;
        /// <summary>In seconds.</summary>
        private const float TwoClicks = 0.35f, Blink = 0.45f;
        /// <summary>The longest side of a copy of an asset's own picture, in pixels.</summary>
        private const int CopySide = 1024;
        /// <summary>The corners and sides, all the way around.</summary>
        internal static readonly int[] Holds = { Sheet.Left | Sheet.Top, Sheet.Top, Sheet.Right | Sheet.Top, Sheet.Right, Sheet.Right | Sheet.Bottom, Sheet.Bottom, Sheet.Left | Sheet.Bottom, Sheet.Left };

        private readonly UiKit _kit;
        private readonly Studio _studio;
        private readonly UIPanel _area;
        private readonly UISlicedSprite _ground;
        private readonly UITextureSprite _picture;
        private readonly UISlicedSprite[] _chosen, _pointed, _squares = new UISlicedSprite[8];
        private readonly UISlicedSprite _across, _up, _caret, _below;
        private readonly UIButton _all;
        private readonly float _wide;
        private float _high;

        // Which part of the picture is seen
        private StoredObject _of;
        private float _zoom = 1f;
        /// <summary>What is in the middle, as a part of the picture from its upper left corner.</summary>
        private Vector2 _middle = Half;
        /// <summary>Where all of the picture lies, in units. A part of it can be outside.</summary>
        private Rect _shown;
        private static readonly Vector2 Half = new Vector2(0.5f, 0.5f);

        // The asset's own picture
        private Texture _copied;
        private Texture2D _copy;

        // The mouse
        private Work _work;
        private bool _over;
        /// <summary>What is below the mouse has to be found, also when the mouse does not move.</summary>
        private bool _find;
        private Vector2 _mouse, _from;
        private int _hit = Sheet.Nothing, _hold;
        private float _clickedAt = -10f;
        private Vector2 _clicked;
        private int _seen = -1;

        /// <summary>The help for what the mouse is at has changed.</summary>
        public System.Action Pointed;

        /// <param name="wide">The room for it, in units.</param>
        public Canvas(UiKit kit, UIComponent parent, float wide, Studio studio)
        {
            _kit = kit;
            _studio = studio;
            _wide = wide;
            _high = Tallest;
            _area = kit.Area(parent, 0, 0, wide, _high);
            _area.clipChildren = true;
            _ground = kit.Shape(_area, UiKit.Box, UiKit.Raise, 0, 0, wide, _high);
            _picture = kit.Image(_area, null, 0, 0, wide, _high);
            _across = kit.Shape(_area, UiKit.Bar, UiKit.Accent, 0, 0, 1, 1);
            _up = kit.Shape(_area, UiKit.Bar, UiKit.Accent, 0, 0, 1, 1);
            _pointed = Sides(UiKit.Light);
            _chosen = Sides(UiKit.Accent);
            _caret = kit.Shape(_area, UiKit.Bar, UiKit.Accent, 0, 0, 1, 1);
            for (int i = 0; i < _squares.Length; i++)
            {
                _squares[i] = kit.Shape(_area, UiKit.Bar, UiKit.Ground, 0, 0, Square + 2f, Square + 2f);
                kit.Shape(_squares[i], UiKit.Bar, UiKit.Light, 1f, 1f, Square, Square);
            }
            _below = kit.Shape(_area, UiKit.Box, UiKit.Ground, wide - 28, 4, UiKit.IconSize, UiKit.IconSize);
            _all = kit.IconButton(_area, UiKit.Reset, wide - 28, 4, ShowAll);
            // The button lies on the picture, and what is done with it has nothing to do with what is below.
            _area.eventMouseDown += delegate(UIComponent c, UIMouseEventParameter e) { if (e.source != _area) return; e.Use(); if (Input.GetMouseButton(0)) Press(); };
            _area.eventMouseWheel += delegate(UIComponent c, UIMouseEventParameter e) { e.Use(); Zoom(e.wheelDelta > 0f ? ZoomStep : 1f / ZoomStep); };
            _area.eventMouseEnter += delegate { _over = _find = true; };
            _area.eventMouseLeave += delegate { _over = false; if (_work == Work.None) Point(Sheet.Nothing, Sheet.Whole); };
        }

        private Pen Pen { get { return _studio.Pen; } }
        private Editor E { get { return _studio.Editor; } }

        /// <summary>The button that shows all of the picture again.</summary>
        public UIButton All { get { return _all; } }
        /// <summary>Whether the mouse is on it.</summary>
        public bool IsOver { get { return _over || _work == Work.Field; } }
        public bool IsBusy { get { return _work != Work.None; } }

        /// <summary>What a click or a drag would do now, or null when there is nothing special.</summary>
        public string Help
        {
            get
            {
                if (_hit < 0 || E.Main == null || E.Main.Fields == null || _hit >= E.Main.Fields.Count) return null;
                if (_hold != Sheet.Whole) return Text.PullText;
                return Pen.IsBehind(E.Main, _hit) ? Text.ClickBehind : E.Main.Fields[_hit].Kind == StoredField.Rectangle ? Text.ClickField : Text.ClickText;
            }
        }

        /// <summary>How high it is, in units, so that the picture has room from side to side.</summary>
        /// <param name="small">There is much else to show now.</param>
        public float Need(bool small)
        {
            Vector2 meters = Meters;
            return Mathf.Round(Mathf.Clamp((_wide - 2f * Around) * meters.y / meters.x + 2f * Around, Lowest, small ? TallestNow : Tallest));
        }

        private Vector2 Meters { get { Vector2 p = Pen.Picture, m = Pen.Pixel; return new Vector2(Mathf.Max(1e-4f, p.x * m.x), Mathf.Max(1e-4f, p.y * m.y)); } }

        // Showing

        /// <summary>Shows the picture as it is now.</summary>
        /// <param name="high">What <see cref="Need"/> has asked for.</param>
        public void Show(float high)
        {
            if (_of != E.Main) { _of = E.Main; _zoom = 1f; _middle = Half; _hit = Sheet.Nothing; }
            if (high != _high)
            {
                _high = high;
                _kit.Put(_area, 0, 0, _wide, high);
                _kit.Put(_ground, 0, 0, _wide, high);
            }
            _picture.texture = Texture();
            UiKit.Paint(_picture, Panel.To(_studio.ColorOf(_of)));
            _find = true;
            Lay();
        }

        /// <summary>The game's windows look at how transparent a picture is, and the city does not. So an asset's own picture is copied without that.</summary>
        private Texture Texture()
        {
            Texture now = _studio.Drawing.PictureOf(_of);
            Asset asset = _studio.Drawing.AssetOf(_of);
            if (now == null || asset == null || now != asset.Material.mainTexture) return now;
            if (_copied == now && _copy != null) return _copy;
            float part = Mathf.Min(1f, CopySide / (float)Mathf.Max(now.width, now.height));
            Pixels p = Pictures.Read(now, Mathf.Max(1, Mathf.RoundToInt(now.width * part)), Mathf.Max(1, Mathf.RoundToInt(now.height * part)));
            Close();
            _copied = now;
            _copy = new Texture2D(p.Width, p.Height, TextureFormat.RGB24, false) { name = "CS1_ProceduralObjects" };
            _copy.SetPixels32(p.Colors);
            _copy.Apply(false, true);
            return _copy;
        }

        /// <summary>It is not on the screen any more, so a button that is let go of means nothing.</summary>
        public void Rest() { _work = Work.None; _over = false; }

        public void Close()
        {
            Away.With(_copy);
            _copy = null;
            _copied = null;
        }

        /// <summary>Puts everything in its place.</summary>
        private void Lay()
        {
            Vector2 size = Fit * _zoom, corner = Vector2.zero;
            for (int i = 0; i < 2; i++)
            {
                float room = i == 0 ? _wide : _high;
                bool fits = size[i] <= room - 2f * Around;
                corner[i] = fits ? (room - size[i]) / 2f : Mathf.Clamp(room / 2f - _middle[i] * size[i], room - Around - size[i], Around);
                _middle[i] = fits ? 0.5f : (room / 2f - corner[i]) / size[i];
            }
            _shown = new Rect(corner, size);
            _kit.Put(_picture, corner.x, corner.y, size.x, size.y);
            _all.isVisible = _below.isVisible = _zoom > 1f;
            _seen = Pen.Version;
            LayFields();
        }

        /// <summary>How large all of the picture is when it just fits.</summary>
        private Vector2 Fit { get { Vector2 m = Meters; return m * Mathf.Min((_wide - 2f * Around) / m.x, (_high - 2f * Around) / m.y); } }

        private void LayFields()
        {
            bool any = Pen.Now >= 0;
            Rect box = any ? OnArea(Pen.Box) : new Rect();
            Frame(_chosen, any, box);
            bool other = _hit >= 0 && _hit != Pen.Now && _of.Fields != null && _hit < _of.Fields.Count;
            Frame(_pointed, other, other ? OnArea(Sheet.Box(_of.Fields[_hit], Pen.Font)) : new Rect());
            for (int i = 0; i < _squares.Length; i++)
            {
                // Those on the sides need room between the corners.
                bool room = i % 2 == 0 ? box.width > 14f && box.height > 8f : (i % 4 == 1 ? box.width : box.height) > 44f;
                if (_squares[i].isVisible = any && room) Put(_squares[i], new Vector2(box.x + box.width * Sheet.PlaceOf(Holds[i]).x, box.y + box.height * Sheet.PlaceOf(Holds[i]).y), Square + 2f);
            }
            Vector2 line = Pen.IsHeld ? Pen.Line : new Vector2(float.NaN, float.NaN), at = OnArea(line);
            if (_across.isVisible = !float.IsNaN(line.x)) _kit.Put(_across, at.x - 0.5f, _shown.y, 1f, _shown.height);
            if (_up.isVisible = !float.IsNaN(line.y)) _kit.Put(_up, _shown.x, at.y - 0.5f, _shown.width, 1f);
            ShowCaret();
        }

        private void Put(UIComponent c, Vector2 middle, float size) { _kit.Put(c, middle.x - size / 2f, middle.y - size / 2f, size, size); }

        /// <summary>Where the next letter goes, while the player writes. It blinks.</summary>
        private void ShowCaret()
        {
            int letter = _studio.Panel == null ? -1 : _studio.Panel.Letter;
            bool on = letter >= 0 && Pen.IsText && Mathf.Repeat(Time.realtimeSinceStartup - _studio.Panel.LetterSince, 2f * Blink) < Blink;
            if (_caret.isVisible != on) _caret.isVisible = on;
            if (!on) return;
            Rect at = OnArea(Sheet.Caret(Pen.Field, letter, Pen.Font));
            _kit.Put(_caret, at.x - (at.width < at.height ? 0.75f : 0f), at.y - (at.width < at.height ? 0f : 0.75f), Mathf.Max(Thin, at.width), Mathf.Max(Thin, at.height));
        }

        private UISlicedSprite[] Sides(Color32 color)
        {
            UISlicedSprite[] all = new UISlicedSprite[8];
            // A dark line around it, so that it can be seen on every picture.
            for (int i = 0; i < 8; i++) all[i] = _kit.Shape(_area, UiKit.Bar, i < 4 ? UiKit.Ground : color, 0, 0, 1, 1);
            return all;
        }

        private void Frame(UISlicedSprite[] sides, bool seen, Rect r)
        {
            foreach (UISlicedSprite s in sides) if (s.isVisible != seen) s.isVisible = seen;
            if (!seen) return;
            for (int i = 0; i < 2; i++)
            {
                float t = i == 0 ? Thin + 1f : Thin, a = t / 2f;
                _kit.Put(sides[i * 4], r.x - a, r.y - a, r.width + t, t);
                _kit.Put(sides[i * 4 + 1], r.x - a, r.yMax - a, r.width + t, t);
                _kit.Put(sides[i * 4 + 2], r.x - a, r.y - a, t, r.height + t);
                _kit.Put(sides[i * 4 + 3], r.xMax - a, r.y - a, t, r.height + t);
            }
        }

        // From the picture to the panel and back

        private Vector2 OnArea(Vector2 at) { Vector2 p = Pen.Picture; return new Vector2(_shown.x + at.x / p.x * _shown.width, _shown.y + at.y / p.y * _shown.height); }

        private Rect OnArea(Rect r)
        {
            Vector2 a = OnArea(r.min), b = OnArea(r.max);
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        private Vector2 OnPicture(Vector2 at) { Vector2 p = Pen.Picture; return new Vector2((at.x - _shown.x) / _shown.width * p.x, (at.y - _shown.y) / _shown.height * p.y); }

        /// <summary>How many pixels of the picture this many units are.</summary>
        private Vector2 Pixels(float units) { Vector2 p = Pen.Picture; return new Vector2(units / _shown.width * p.x, units / _shown.height * p.y); }

        // Looking more closely

        private void ShowAll()
        {
            _zoom = 1f;
            Lay();
        }

        /// <summary>What is below the mouse stays there.</summary>
        private void Zoom(float by)
        {
            Vector2 m = _kit.MouseIn(_area), at = new Vector2((m.x - _shown.x) / _shown.width, (m.y - _shown.y) / _shown.height);
            _zoom = Mathf.Clamp(_zoom * by, 1f, MostZoom);
            Vector2 size = Fit * _zoom;
            for (int i = 0; i < 2; i++) _middle[i] = at[i] + ((i == 0 ? _wide : _high) / 2f - m[i]) / size[i];
            Lay();
        }

        // The mouse

        /// <summary>Every frame while it can be seen.</summary>
        public void Tick()
        {
            if (_of == null || _of != E.Main) { _work = Work.None; return; }
            if (_seen != Pen.Version) Lay();
            Vector2 m = _kit.MouseIn(_area);
            bool left = Input.GetMouseButton(0), moved = m != _mouse;
            if (_work == Work.Press)
            {
                if (!left) { _work = Work.None; Click(); }
                else if ((m - _from).magnitude >= Still)
                {
                    _work = _hit >= 0 && _hit == Pen.Now ? Work.Field : Work.View;
                    if (_work == Work.Field) Pen.Take(_hold, OnPicture(_from), Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl));
                    _mouse = _from;
                }
            }
            if (_work == Work.Field)
            {
                // Escape has put it back.
                if (!Pen.IsHeld) _work = Work.None;
                else if (!left) { Pen.Drop(); _work = Work.None; LayFields(); }
                else
                {
                    bool freely = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt), straight = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                    if (moved || freely != _freely || straight != _straight) Pen.Drag(OnPicture(m), freely ? Vector2.zero : Pixels(ToLine), straight);
                    _freely = freely;
                    _straight = straight;
                }
            }
            else if (_work == Work.View)
            {
                if (!left) _work = Work.None;
                else if (moved) { _middle -= new Vector2((m.x - _mouse.x) / _shown.width, (m.y - _mouse.y) / _shown.height); Lay(); }
            }
            else if (_work == Work.None && _over && (moved || _find)) { _find = false; Find(m); }
            _mouse = m;
            ShowCaret();
        }

        private bool _freely, _straight;

        private void Find(Vector2 m)
        {
            int hold, i = Pen.Find(_of, OnPicture(m), Pixels(Near), out hold);
            Point(i, hold);
        }

        private void Point(int i, int hold)
        {
            if (i == _hit && hold == _hold) return;
            _hit = i;
            _hold = hold;
            if (_of != null && _of == E.Main) LayFields();
            if (Pointed != null) Pointed();
        }

        private void Press()
        {
            if (_of == null || _of != E.Main) return;
            // What was being written is finished. Without a letter in it the text goes away, so this comes first.
            _studio.Panel.StopWriting();
            _from = _mouse = _kit.MouseIn(_area);
            Find(_from);
            _work = Work.Press;
            if (_hit >= 0 && !Pen.IsBehind(_of, _hit)) Pen.Choose(_hit);
        }

        private void Click()
        {
            Vector2 at = OnPicture(_from);
            bool twice = Time.realtimeSinceStartup - _clickedAt < TwoClicks && (_from - _clicked).magnitude < Still * 2f;
            _clickedAt = twice ? -10f : Time.realtimeSinceStartup;
            _clicked = _from;
            if (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt)) { Pen.Choose(Pen.Below(_of, at, Pixels(Near))); return; }
            if (twice && (_hit < 0 || Pen.IsBehind(_of, _hit) || !Pen.IsText && Sheet.IsBehind(Pen.Box, Pen.Picture))) { _studio.NewText(at); return; }
            Pen.Choose(_hit);
            if (Pen.IsText) _studio.Panel.Write(Sheet.LetterAt(Pen.Field, at, Pen.Font));
        }
    }
}
