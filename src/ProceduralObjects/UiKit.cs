using System;
using System.Collections.Generic;
using System.Text;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// Colors, shapes and small builders for the window. Places and sizes are given in units of 1/1080 of the screen height, like the
    /// game's own interface, but drawn in whole screen pixels. That keeps text and lines sharp on large screens.
    /// </summary>
    public class UiKit
    {
        // The same look as CS1_Visuals. The game keeps few steps of dark colors, so red, green and blue must be equal there or they drift
        // apart. The accent marks only what the player has chosen.
        public static readonly Color32 Ground = Grey(29), Raise = Grey(46), Chosen = Grey(64), Line = Grey(70), Faint = Grey(116), Soft = Grey(170);
        public static readonly Color32 Light = new Color32(237, 235, 231, 255);
        public static readonly Color32 Accent = new Color32(217, 183, 124, 255);

        public const string Box = "box", Thin = "thin", Thick = "thick", Corner = "corner", Sheet = "sheet", Shadow = "shadow", Dot = "dot", Bar = "bar", Slim = "slim";
        public const string SwitchOn = "switch on", SwitchOff = "switch off", Close = "close", Less = "less", More = "more", Before = "before", Next = "next", Up = "up", Down = "down", Logo = "logo";
        public const string Undo = "undo", Redo = "redo", Reset = "reset", Search = "search", Copy = "copy", Delete = "delete", Eye = "eye", NoEye = "no eye";
        public const string MoveIcon = "move", TurnIcon = "turn", SizeIcon = "size", PictureIcon = "picture", ColorIcon = "color", TextIcon = "text", OthersIcon = "others";
        /// <summary>Larger drawings of what the player can make.</summary>
        public const string Wall = "wall", Floor = "floor", Cube = "cube", Sign = "sign";
        public const float IconSize = 24, LargeIcon = 44, ShadowSize = 26, SwitchWidth = 28, SwitchHeight = 16, SlimWidth = 4;
        /// <summary>The game places text this many screen pixels too high to look centered, on every screen.</summary>
        public const int TextDrop = 2;

        public readonly UITextureAtlas Atlas;
        /// <summary>The small pictures in the panel: 30 to choose from, one on the card and some to spare. The button that opens it has none.</summary>
        public Cells Cells { get { return _cells ?? (_cells = new Cells(this, UIView.GetAView().defaultAtlas.material, 40, 64f)); } }
        private Cells _cells;
        /// <summary>Screen pixels for each unit.</summary>
        public readonly float Scale;
        private readonly float _screen;
        private static UIView _view;
        private readonly UIFont _regular, _bold;
        private readonly List<UnityEngine.Object> _owned = new List<UnityEngine.Object>();
        private readonly List<Sketch> _sketches = new List<Sketch>();
        private static UiKit _shared;

        private static Color32 Grey(byte v) { return new Color32(v, v, v, 255); }

        /// <summary>How much of a pixel a shape covers, from 0 to 1. y grows downwards.</summary>
        private delegate float Cover(float x, float y);

        private class Sketch
        {
            public string Name;
            public int Wide, High, Border;
            public Cover Cover;
        }

        /// <summary>
        /// The one that all windows use. The game keeps a few materials for every sheet of pictures it has ever shown, so a new sheet for each
        /// window would fill the memory little by little.
        /// </summary>
        public static UiKit Shared
        {
            get
            {
                if (_shared == null || _shared.Outdated || _shared.Atlas == null) { Forget(); _shared = new UiKit(); }
                return _shared;
            }
        }

        /// <summary>No window is open any more.</summary>
        public static void Forget()
        {
            if (_shared != null) foreach (UnityEngine.Object o in _shared._owned) if (o != null) UnityEngine.Object.Destroy(o);
            _shared = null;
        }

        private UiKit()
        {
            UIView view = UIView.GetAView();
            Scale = _screen = ScreenScale;
            _regular = Find("OpenSans-Regular", view.defaultFont);
            _bold = Find("OpenSans-Semibold", view.defaultFont);
            DrawShapes();
            Atlas = Pack(view.defaultAtlas.material);
        }

        /// <summary>True when the player has picked another resolution. Then everything has to be built again.</summary>
        public bool Outdated { get { return _screen != ScreenScale; } }

        /// <summary>Screen pixels for each unit of the game's own interface.</summary>
        public static float ScreenScale
        {
            get
            {
                // The game looks through a list for it, and this is asked for in every frame.
                if (_view == null) _view = UIView.GetAView();
                return Mathf.Clamp(_view.uiCamera.pixelHeight / (float)_view.fixedHeight, 0.5f, 4f);
            }
        }

        /// <summary>The size of the whole screen in pixels.</summary>
        public static Vector2 ScreenSize
        {
            get
            {
                if (_view == null) _view = UIView.GetAView();
                return new Vector2(_view.uiCamera.pixelWidth, _view.uiCamera.pixelHeight);
            }
        }

        private static UIFont Find(string name, UIFont other)
        {
            foreach (UIFont f in Resources.FindObjectsOfTypeAll<UIFont>()) if (f.name == name && f.isValid) return f;
            return other;
        }

        /// <summary>Takes something away together with the windows.</summary>
        internal T Own<T>(T o) where T : UnityEngine.Object { _owned.Add(o); return o; }

        // Shapes. All are white and get their color from the control.

        private void DrawShapes()
        {
            float round = 4f * Scale, thin = Mathf.Max(1f, Mathf.Round(Scale * 0.75f)), thick = Mathf.Max(2f, Mathf.Round(Scale * 1.5f));
            int edge = Mathf.CeilToInt(round) + 1, all = 2 * edge + 2;
            Stretchy(Box, all, edge, delegate(float x, float y) { return Inside(Rounded(x, y, all, round)); });
            Stretchy(Thin, all, edge, delegate(float x, float y) { return Ring(Rounded(x, y, all, round), thin); });
            Stretchy(Thick, all, edge, delegate(float x, float y) { return Ring(Rounded(x, y, all, round), thick); });
            // Covers the square corners of a picture, so that it looks round.
            Stretchy(Corner, all, edge, delegate(float x, float y) { return 1f - Inside(Rounded(x, y, all, round)); });
            int sheet = Mathf.CeilToInt(7f * Scale) + 1, whole = 2 * sheet + 2;
            Stretchy(Sheet, whole, sheet, delegate(float x, float y) { return Inside(Rounded(x, y, whole, 7f * Scale)); });
            float soft = ShadowSize * Scale;
            int far = Mathf.CeilToInt(soft * 1.4f), wide = 2 * far + 2;
            Stretchy(Shadow, wide, far, delegate(float x, float y)
            {
                float near = Mathf.Clamp01(-Rounded(x, y, wide, soft * 1.2f) / soft);
                return near * near * (3f - 2f * near);
            });
            Add(Bar, 8, 8, 0, delegate { return 1f; });
            int dot = Mathf.CeilToInt(16f * Scale);
            Add(Dot, dot, dot, 0, delegate(float x, float y) { return Inside(Rounded(x, y, dot, dot / 2f)); });

            // A bar with round ends, for scrolling.
            int slim = Mathf.RoundToInt(SlimWidth * Scale);
            Add(Slim, slim, slim + 2, slim / 2, delegate(float x, float y) { return Inside(Round(x, y, slim / 2f, Mathf.Clamp(y, slim / 2f, slim / 2f + 2f), slim / 2f)); });

            // Icons, in lines on a grid of 24 by 24.
            Icon(Close, 7.5f, 7.5f, 16.5f, 16.5f, 16.5f, 7.5f, 7.5f, 16.5f);
            Icon(Less, 7.5f, 12, 16.5f, 12);
            Icon(More, 7.5f, 12, 16.5f, 12, 12, 7.5f, 12, 16.5f);
            Icon(Before, 13.5f, 7.5f, 9, 12, 9, 12, 13.5f, 16.5f);
            Icon(Next, 10.5f, 7.5f, 15, 12, 15, 12, 10.5f, 16.5f);
            Icon(Up, 7.5f, 14, 12, 9.5f, 12, 9.5f, 16.5f, 14);
            Icon(Down, 7.5f, 10, 12, 14.5f, 12, 14.5f, 16.5f, 10);
            Icon(Undo, delegate(float x, float y) { return Arc(x, y, 14.5f, 14f, 4f, -90f, 90f); }, 5.5f, 10, 14.5f, 10, 14.5f, 18, 10, 18, 5.5f, 10, 9, 6.5f, 5.5f, 10, 9, 13.5f);
            Icon(Redo, delegate(float x, float y) { return Arc(x, y, 9.5f, 14f, 4f, 90f, 270f); }, 18.5f, 10, 9.5f, 10, 9.5f, 18, 14, 18, 18.5f, 10, 15, 6.5f, 18.5f, 10, 15, 13.5f);
            Icon(Reset, delegate(float x, float y) { return Arc(x, y, 12f, 12.5f, 5f, -90f, 180f); }, 12, 7.5f, 9.5f, 7.5f, 9.5f, 7.5f, 12, 5, 9.5f, 7.5f, 12, 10);
            Icon(Search, delegate(float x, float y) { return Arc(x, y, 10.8f, 10.8f, 4.3f, -180f, 180f); }, 14, 14, 17.5f, 17.5f);
            Icon(Copy, 9.5f, 9.5f, 18.5f, 9.5f, 18.5f, 9.5f, 18.5f, 18.5f, 18.5f, 18.5f, 9.5f, 18.5f, 9.5f, 18.5f, 9.5f, 9.5f, 14.5f, 9.5f, 14.5f, 5.5f, 14.5f, 5.5f, 5.5f, 5.5f, 5.5f, 5.5f, 5.5f, 14.5f, 5.5f, 14.5f, 9.5f, 14.5f);
            Icon(Delete, 5.5f, 7.5f, 18.5f, 7.5f, 9.5f, 7.5f, 9.5f, 5, 9.5f, 5, 14.5f, 5, 14.5f, 5, 14.5f, 7.5f, 7, 7.5f, 7.8f, 19, 7.8f, 19, 16.2f, 19, 16.2f, 19, 17, 7.5f, 10.4f, 10.5f, 10.4f, 16, 13.6f, 10.5f, 13.6f, 16);
            Cover eye = delegate(float x, float y) { return Mathf.Min(Mathf.Min(Arc(x, y, 12f, 16.8f, 9.2f, -148.5f, -31.5f), Arc(x, y, 12f, 7.2f, 9.2f, 31.5f, 148.5f)), Arc(x, y, 12f, 12f, 2.2f, -180f, 180f)); };
            Icon(Eye, eye);
            Icon(NoEye, eye, 6, 18, 18, 6);
            // What can be done with an object.
            Icon(MoveIcon, 12, 4, 12, 20, 4, 12, 20, 12, 12, 4, 9.7f, 6.3f, 12, 4, 14.3f, 6.3f, 12, 20, 9.7f, 17.7f, 12, 20, 14.3f, 17.7f, 4, 12, 6.3f, 9.7f, 4, 12, 6.3f, 14.3f, 20, 12, 17.7f, 9.7f, 20, 12, 17.7f, 14.3f);
            Icon(TurnIcon, delegate(float x, float y) { return Arc(x, y, 12f, 12.5f, 6.8f, -20f, 235f); }, 18.4f, 10.2f, 19.9f, 6.6f, 18.4f, 10.2f, 14.8f, 9.4f);
            Icon(SizeIcon, 5, 12, 5, 19, 5, 19, 12, 19, 12, 19, 12, 12, 12, 12, 5, 12, 12.5f, 5, 19, 5, 19, 5, 19, 11.5f, 19, 5, 14, 10);
            Icon(PictureIcon, delegate(float x, float y) { return Arc(x, y, 9f, 9.6f, 1.5f, -180f, 180f); }, 4.5f, 5.5f, 19.5f, 5.5f, 19.5f, 5.5f, 19.5f, 18.5f, 19.5f, 18.5f, 4.5f, 18.5f, 4.5f, 18.5f, 4.5f, 5.5f, 4.5f, 16.5f, 9, 13, 9, 13, 11.5f, 15, 11.5f, 15, 15.5f, 10.5f, 15.5f, 10.5f, 19.5f, 14.5f);
            Icon(ColorIcon, delegate(float x, float y) { return Arc(x, y, 12f, 14.2f, 5.1f, -31.4f, 211.4f); }, 12, 4.4f, 16.35f, 11.54f, 12, 4.4f, 7.65f, 11.54f);
            Icon(TextIcon, 5.5f, 5.5f, 18.5f, 5.5f, 5.5f, 5.5f, 5.5f, 8, 18.5f, 5.5f, 18.5f, 8, 12, 5.5f, 12, 18.5f, 9.5f, 18.5f, 14.5f, 18.5f);
            Icon(OthersIcon, delegate(float x, float y) { return Mathf.Min(Round(x, y, 6f, 12f, 0.9f), Mathf.Min(Round(x, y, 12f, 12f, 0.9f), Round(x, y, 18f, 12f, 0.9f))); });
            // A cube.
            Icon(Logo, 12f, 3.5f, 19.5f, 7.75f, 19.5f, 7.75f, 19.5f, 16.25f, 19.5f, 16.25f, 12f, 20.5f, 12f, 20.5f, 4.5f, 16.25f, 4.5f, 16.25f, 4.5f, 7.75f, 4.5f, 7.75f, 12f, 3.5f,
                4.5f, 7.75f, 12f, 12f, 12f, 12f, 19.5f, 7.75f, 12f, 12f, 12f, 20.5f);

            Icon(Wall, LargeIcon, null, 6, 25, 33, 38, 33, 38, 33, 20, 33, 20, 6, 7, 6, 7, 6, 25, 33, 38, 38, 35.5f, 38, 35.5f, 38, 17.5f, 38, 17.5f, 33, 20, 6, 7, 11, 4.5f, 11, 4.5f, 38, 17.5f,
                6, 13, 33, 26, 6, 19, 33, 32, 15, 11.3f, 15, 17.3f, 24, 15.7f, 24, 21.7f, 11, 15.4f, 11, 21.4f, 20, 19.7f, 20, 25.7f, 28.5f, 23.8f, 28.5f, 29.8f, 15, 23.3f, 15, 29.3f, 24, 27.7f, 24, 33.7f);
            Icon(Floor, LargeIcon, null, 22, 10, 41, 20, 41, 20, 22, 30, 22, 30, 3, 20, 3, 20, 22, 10, 3, 20, 3, 23.5f, 3, 23.5f, 22, 33.5f, 22, 33.5f, 41, 23.5f, 41, 23.5f, 41, 20, 22, 30, 22, 33.5f, 12.5f, 15, 31.5f, 25, 31.5f, 15, 12.5f, 25);
            Icon(Cube, LargeIcon, null, 22, 5, 36.5f, 12.5f, 36.5f, 12.5f, 36.5f, 30, 36.5f, 30, 22, 38, 22, 38, 7.5f, 30, 7.5f, 30, 7.5f, 12.5f, 7.5f, 12.5f, 22, 5, 7.5f, 12.5f, 22, 20.5f, 22, 20.5f, 36.5f, 12.5f, 22, 20.5f, 22, 38);
            Icon(Sign, LargeIcon, null, 5, 7, 39, 7, 39, 7, 39, 25, 39, 25, 5, 25, 5, 25, 5, 7, 11, 13, 33, 13, 11, 19, 25, 19, 13, 25, 13, 39, 31, 25, 31, 39);

            // A switch, off with a ring and on with a full shape. The dot is cut out of the full one.
            int sw = Mathf.RoundToInt(SwitchWidth * Scale), sh = Mathf.RoundToInt(SwitchHeight * Scale);
            Add(SwitchOff, sw, sh, 0, delegate(float x, float y) { return Mathf.Max(Ring(Capsule(x, y, sw, sh), 1.25f * Scale), Inside(Round(x, y, sh / 2f, sh / 2f, 4.2f * Scale))); });
            Add(SwitchOn, sw, sh, 0, delegate(float x, float y) { return Mathf.Min(Inside(Capsule(x, y, sw, sh)), 1f - Inside(Round(x, y, sw - sh / 2f, sh / 2f, 5.2f * Scale))); });
        }

        private void Stretchy(string name, int size, int border, Cover cover) { Add(name, size, size, border, cover); }

        private void Add(string name, int wide, int high, int border, Cover cover)
        {
            _sketches.Add(new Sketch { Name = name, Wide = wide, High = high, Border = border, Cover = cover });
        }

        private void Icon(string name, params float[] lines) { Icon(name, null, lines); }

        private void Icon(string name, Cover bend, params float[] lines) { Icon(name, IconSize, bend, lines); }

        /// <param name="bend">Distance to a curved part, or null.</param>
        /// <param name="lines">Start x, start y, end x and end y of each line.</param>
        private void Icon(string name, float side, Cover bend, params float[] lines)
        {
            int size = Mathf.RoundToInt(side * Scale);
            Add(name, size, size, 0, delegate(float px, float py)
            {
                float x = px * side / size, y = py * side / size, near = bend == null ? 99f : bend(x, y);
                for (int i = 0; i < lines.Length; i += 4) near = Mathf.Min(near, ToLine(x, y, lines[i], lines[i + 1], lines[i + 2], lines[i + 3]));
                return Mathf.Clamp01((0.75f - near) * Scale + 0.5f);
            });
        }

        /// <summary>Distance to the edge of a square with round corners. Below 0 is inside.</summary>
        private static float Rounded(float x, float y, float size, float radius)
        {
            float dx = Mathf.Abs(x - size / 2f) - size / 2f + radius, dy = Mathf.Abs(y - size / 2f) - size / 2f + radius;
            float ax = Mathf.Max(dx, 0f), ay = Mathf.Max(dy, 0f);
            return Mathf.Sqrt(ax * ax + ay * ay) + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;
        }

        /// <summary>Distance to the edge of a circle.</summary>
        private static float Round(float x, float y, float cx, float cy, float radius) { return Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - radius; }

        /// <summary>Distance to the edge of a lying shape with half circles at both ends.</summary>
        private static float Capsule(float x, float y, float w, float h) { return Round(x, y, Mathf.Clamp(x, h / 2f, w - h / 2f), h / 2f, h / 2f); }

        /// <summary>Distance to a part of a circle. Angles are in degrees, clockwise from the right.</summary>
        private static float Arc(float x, float y, float cx, float cy, float radius, float from, float to)
        {
            x -= cx; y -= cy;
            float middle = (from + to) / 2f, off = Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(y, x) * Mathf.Rad2Deg, middle));
            if (off <= (to - from) / 2f) return Mathf.Abs(Mathf.Sqrt(x * x + y * y) - radius);
            float a = from * Mathf.Deg2Rad, b = to * Mathf.Deg2Rad;
            float ax = x - radius * Mathf.Cos(a), ay = y - radius * Mathf.Sin(a), bx = x - radius * Mathf.Cos(b), by = y - radius * Mathf.Sin(b);
            return Mathf.Sqrt(Mathf.Min(ax * ax + ay * ay, bx * bx + by * by));
        }

        private static float Inside(float distance) { return Mathf.Clamp01(0.5f - distance); }

        private static float Ring(float distance, float width) { return Inside(distance) - Inside(distance + width); }

        private static float ToLine(float x, float y, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay, t = Mathf.Clamp01(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy));
            dx = x - ax - t * dx; dy = y - ay - t * dy;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>Puts all drawings side by side in one texture.</summary>
        private UITextureAtlas Pack(Material like)
        {
            const int gap = 2;
            int wide = gap, high = 0;
            foreach (Sketch d in _sketches) { wide += d.Wide + gap; high = Mathf.Max(high, d.High); }
            Color32[] pixels = new Color32[wide * high];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 0);
            Texture2D t = Own(new Texture2D(wide, high, TextureFormat.ARGB32, false));
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode = TextureWrapMode.Clamp;
            UITextureAtlas atlas = Own(ScriptableObject.CreateInstance<UITextureAtlas>());
            atlas.name = "CS1_ProceduralObjects";
            Material m = Own(new Material(like));
            m.mainTexture = t;
            atlas.material = m;
            int left = gap;
            foreach (Sketch d in _sketches)
            {
                for (int y = 0; y < d.High; y++)
                    for (int x = 0; x < d.Wide; x++)
                        pixels[(d.High - 1 - y) * wide + left + x] = new Color32(255, 255, 255, (byte)(d.Cover(x + 0.5f, y + 0.5f) * 255f + 0.5f));
                // The plain bar is stretched a lot, so its edges must not touch the empty pixels next to it.
                float inset = d.Name == Bar ? 2f : 0f;
                Rect place = new Rect((left + inset) / wide, inset / high, (d.Wide - 2f * inset) / wide, (d.High - 2f * inset) / high);
                atlas.AddSprite(new UITextureAtlas.SpriteInfo { name = d.Name, texture = t, region = place, border = new RectOffset(d.Border, d.Border, d.Border, d.Border) });
                left += d.Wide + gap;
            }
            t.SetPixels32(pixels);
            t.Apply(false);
            _sketches.Clear();
            return atlas;
        }

        // Builders

        /// <summary>A part of the interface with nothing around it. Everything inside is drawn in screen pixels.</summary>
        public T Root<T>(string name, float w, float h) where T : UIComponent
        {
            T c = UIView.GetAView().AddUIComponent(typeof(T)) as T;
            c.name = name;
            c.transform.localScale = new Vector3(1f / _screen, 1f / _screen, 1f);
            c.size = new Vector2(Mathf.Round(w * Scale), Mathf.Round(h * Scale));
            return c;
        }

        public static T Add<T>(UIComponent parent) where T : UIComponent
        {
            T c = parent.AddUIComponent<T>();
            // Unity lets a new part keep its size on the screen, so it has to be told to follow the scale of the root.
            c.transform.localScale = Vector3.one;
            return c;
        }

        /// <summary>Places a part inside another. Both edges are rounded, so neighbours never leave a gap.</summary>
        public void Put(UIComponent c, float x, float y, float w, float h)
        {
            float left = Mathf.Round(x * Scale), top = Mathf.Round(y * Scale);
            c.size = new Vector2(Mathf.Round((x + w) * Scale) - left, Mathf.Round((y + h) * Scale) - top);
            c.relativePosition = new Vector3(left, top);
        }

        /// <summary>Moves something with nothing around it, but never out of the screen.</summary>
        public void Move(UIComponent root, Vector2 at, Vector2 screen)
        {
            float x = Mathf.Clamp(at.x, 0, Mathf.Max(0, screen.x - root.width / _screen)), y = Mathf.Clamp(at.y, 0, Mathf.Max(0, screen.y - root.height / _screen));
            root.relativePosition = new Vector3(x, y);
            Settle(root);
        }

        /// <summary>
        /// Moves something with nothing around it to the nearest whole pixel, or every line in it would be blurred. When the game runs in a
        /// window, its interface is often a little wider than the screen, and then the edge that places are counted from is between two pixels.
        /// So this is measured on the screen. It is done again in every frame, because the game puts everything back on its own units when the
        /// screen gets another size.
        /// </summary>
        public static void Settle(UIComponent root)
        {
            if (_view == null) _view = UIView.GetAView();
            Camera camera = _view.uiCamera;
            Vector3 now = camera.WorldToScreenPoint(root.GetCorners()[0]), to = new Vector3(Mathf.Round(now.x), Mathf.Round(now.y), now.z);
            if (Mathf.Abs(to.x - now.x) + Mathf.Abs(to.y - now.y) < 0.02f) return;
            root.transform.position += camera.ScreenToWorldPoint(to) - camera.ScreenToWorldPoint(now);
        }

        /// <summary>Where the mouse is, in units from the upper left corner of a part. It can be beside it.</summary>
        public Vector2 MouseIn(UIComponent c)
        {
            if (_view == null) _view = UIView.GetAView();
            Vector3[] corners = c.GetCorners();
            Vector3 from = _view.uiCamera.WorldToScreenPoint(corners[0]), to = _view.uiCamera.WorldToScreenPoint(corners[2]), m = Input.mousePosition;
            return new Vector2((m.x - from.x) / (to.x - from.x) * c.width, (m.y - from.y) / (to.y - from.y) * c.height) / Scale;
        }

        public UIPanel Area(UIComponent parent, float x, float y, float w, float h)
        {
            UIPanel p = Add<UIPanel>(parent);
            Put(p, x, y, w, h);
            return p;
        }

        public UISlicedSprite Shape(UIComponent parent, string sprite, Color32 color, float x, float y, float w, float h)
        {
            UISlicedSprite s = Add<UISlicedSprite>(parent);
            s.atlas = Atlas;
            // Before the size, because a sprite with borders cannot be smaller than them.
            s.spriteName = sprite;
            Paint(s, color);
            s.isInteractive = false;
            Put(s, x, y, w, h);
            return s;
        }

        /// <summary>What is turned off keeps its colors and is only dimmed. The game would draw it white.</summary>
        public static void Paint(UIComponent c, Color32 color) { c.color = c.disabledColor = color; }

        /// <summary>A line one screen pixel wide, or two on the largest screens.</summary>
        public UISlicedSprite Rule(UIComponent parent, float x, float y, float w)
        {
            UISlicedSprite s = Shape(parent, Bar, Line, x, y, w, 1f);
            s.height = Mathf.Max(1f, Mathf.Round(Scale * 0.6f));
            return s;
        }

        /// <param name="size">Height of the letters' line in units, 16 for the game's normal text.</param>
        public UILabel Label(UIComponent parent, string text, float size, bool bold, Color32 color, float x, float y, float w, float h, UIHorizontalAlignment align)
        {
            UILabel l = Add<UILabel>(parent);
            l.autoSize = false;
            l.font = bold ? _bold : _regular;
            // More than one line fits only in a tall label.
            bool lines = h > 2f * size;
            l.textScale = lines ? ForLines(size) : TextScale(size);
            l.wordWrap = lines;
            l.textColor = color;
            l.textAlignment = align;
            l.verticalAlignment = lines ? UIVerticalAlignment.Top : UIVerticalAlignment.Middle;
            l.text = Airy(text);
            l.isInteractive = false;
            PutText(l, x, y, w, h);
            return l;
        }

        /// <summary>
        /// The game sets a letter right beside the ink of the one before it. A 1 is so narrow that hardly anything is left of the space after it, and
        /// "1 object" would look like one word. So it gets a second one.
        /// </summary>
        public static string Airy(string text)
        {
            int first = text == null ? -1 : text.IndexOf("1 ", StringComparison.Ordinal);
            if (first < 0) return text;
            StringBuilder done = new StringBuilder(text);
            for (int i = text.Length - 3; i >= first; i--) if (text[i] == '1' && text[i + 1] == ' ' && text[i + 2] != ' ') done.Insert(i + 1, ' ');
            return done.ToString();
        }

        /// <summary>Gives a label another place or size.</summary>
        public void PutText(UILabel l, float x, float y, float w, float h)
        {
            Put(l, x, y, w, h);
            l.relativePosition += new Vector3(0, TextDrop);
        }

        /// <summary>How the game is told the size of a text. It rounds the letters up to whole pixels, and in a small window that is so much that a line would not have room.</summary>
        private float TextScale(float size) { return (Scale < 1f ? Mathf.Round(size * Scale) : size * Scale) / 16f; }

        /// <summary>How the game is told the size of a text over several lines. Every line starts on a whole screen pixel, or some of them would be blurred.</summary>
        private float ForLines(float size)
        {
            float scale = TextScale(size);
            UIDynamicFont font = _regular as UIDynamicFont;
            return font == null || font.baseline * scale < 1f ? scale : Mathf.Floor(font.baseline * scale + 0.01f) / font.baseline;
        }

        /// <summary>How wide a line of text is, in units.</summary>
        public float Measure(string text, float size, bool bold)
        {
            using (UIFontRenderer r = (bold ? _bold : _regular).ObtainRenderer())
            {
                r.maxSize = new Vector2(4096, 4096);
                r.pixelRatio = 1f;
                r.textScale = TextScale(size);
                return r.MeasureString(Airy(text)).x / Scale;
            }
        }

        /// <summary>How high a text is when it is broken over several lines, in units.</summary>
        public float MeasureHigh(string text, float size, float w)
        {
            // A renderer remembers the lines of the first text it has measured, so each text needs its own.
            using (UIFontRenderer r = _regular.ObtainRenderer())
            {
                r.maxSize = new Vector2(Mathf.Round(w * Scale), 4096);
                r.wordWrap = true;
                r.multiLine = true;
                r.pixelRatio = 1f;
                r.textScale = ForLines(size);
                return r.MeasureString(Airy(text)).y / Scale;
            }
        }

        /// <summary>
        /// Gives a word that is wider than a line places where it can be broken, such as the way to a file. The game only breaks a text where
        /// it has spaces, and the rest of the word would not be seen.
        /// </summary>
        public string Breakable(string text, float size, float width)
        {
            StringBuilder done = new StringBuilder();
            int start = 0;
            foreach (char c in text)
            {
                done.Append(c);
                if (char.IsWhiteSpace(c)) { start = done.Length; continue; }
                if (done.Length - start < 20) continue;
                string word = done.ToString(start, done.Length - start);
                if (Measure(word, size, false) <= width) continue;
                int at = word.LastIndexOfAny(new char[] { '\\', '/' }, word.Length - 2);
                if (at < 0) at = word.Length - 2;
                done.Insert(start + at + 1, ' ');
                start += at + 2;
            }
            return done.ToString();
        }

        /// <summary>Breaks a text into lines that are no wider than this, where it has spaces.</summary>
        public List<string> Break(string text, float size, float width)
        {
            List<string> lines = new List<string>();
            string line = "";
            foreach (string word in text.Split(' '))
            {
                string longer = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && Measure(longer, size, false) > width) { lines.Add(line); line = word; }
                else line = longer;
            }
            lines.Add(line);
            return lines;
        }

        /// <summary>Shortens a text that is too wide, such as the name of something from the Workshop.</summary>
        public string Fit(string text, float size, bool bold, float width) { return Fit(text, delegate(string t) { return Measure(t, size, bold) <= width; }); }

        /// <summary>Shortens a text that needs more lines than there is room for.</summary>
        public string FitBox(string text, float size, float w, float h) { return Fit(text, delegate(string t) { return MeasureHigh(t, size, w) <= h; }); }

        private static string Fit(string text, Predicate<string> fits)
        {
            // Something as long as this never fits, and it would take long to measure.
            if (text.Length > 400) text = text.Substring(0, 400) + " ";
            text = Airy(text);
            if (fits(text)) return text;
            int good = 0, tooLong = text.Length;
            while (tooLong - good > 1)
            {
                int middle = (good + tooLong) / 2;
                if (fits(Shorten(text, middle))) good = middle; else tooLong = middle;
            }
            return Shorten(text, good);
        }

        private static string Shorten(string text, int length) { return text.Substring(0, length).TrimEnd(' ', ',') + "..."; }

        /// <summary>A button with text and no background until it is pointed at.</summary>
        public UIButton Button(UIComponent parent, string text, float size, float x, float y, float w, float h, Action click)
        {
            UIButton b = Add<UIButton>(parent);
            Style(b, text, size);
            Put(b, x, y, w, h);
            OnClick(b, click);
            Choose(b, false);
            return b;
        }

        /// <summary>A button with a thin frame, for what the player can do.</summary>
        public UIButton Framed(UIComponent parent, string text, float size, float x, float y, float w, float h, Action click)
        {
            UIButton b = Button(parent, text, size, x, y, w, h, click);
            Shape(b, Thin, Line, 0, 0, w, h);
            Ink(b, Light);
            return b;
        }

        /// <summary>Gives a button a dark background, so it can be seen on something that is chosen.</summary>
        public static void Fill(UIButton b)
        {
            b.normalBgSprite = b.focusedBgSprite = b.disabledBgSprite = Box;
            b.color = b.focusedColor = b.disabledColor = Ground;
        }

        /// <summary>Gives a button with a frame another place or size.</summary>
        public void PutFramed(UIButton b, float x, float y, float w, float h)
        {
            Put(b, x, y, w, h);
            foreach (UIComponent frame in b.components) Put(frame, 0, 0, w, h);
        }

        /// <summary>A field to write in. What is in it counts when the player presses Enter or clicks somewhere else.</summary>
        /// <param name="left">Room before the text.</param>
        /// <param name="edge">The frame around it.</param>
        public UITextField Field(UIComponent parent, float size, float x, float y, float w, float h, float left, out UISlicedSprite edge) { return Field<UITextField>(parent, size, x, y, w, h, left, out edge); }

        public T Field<T>(UIComponent parent, float size, float x, float y, float w, float h, float left, out UISlicedSprite edge) where T : UITextField
        {
            UISlicedSprite frame = edge = Shape(parent, Thin, Line, x, y, w, h);
            T f = Add<T>(parent);
            f.atlas = Atlas;
            f.font = _regular;
            f.textScale = TextScale(size);
            f.textColor = Light;
            f.disabledTextColor = Faint;
            f.normalBgSprite = f.hoveredBgSprite = f.focusedBgSprite = f.disabledBgSprite = "";
            f.horizontalAlignment = UIHorizontalAlignment.Left;
            f.builtinKeyNavigation = true;
            f.isInteractive = true;
            f.readOnly = false;
            f.submitOnFocusLost = true;
            f.selectionSprite = Bar;
            // The game draws this one without its transparency, and lighter than all other colors. On the screen it is a dark gold.
            f.selectionBackgroundColor = new Color32(35, 25, 12, 255);
            f.cursorWidth = Mathf.Max(1, Mathf.RoundToInt(Scale));
            f.cursorBlinkTime = 0.45f;
            f.maxLength = 60;
            Put(f, x, y, w, h);
            // The game writes from the top of the field, and has no way to center the text.
            int above = Mathf.RoundToInt((h - size * 1.36f) / 2f * Scale);
            f.padding = new RectOffset(Mathf.RoundToInt(left * Scale), Mathf.RoundToInt(6f * Scale), above + 2 * TextDrop, Mathf.Max(0, above - 2 * TextDrop));
            f.eventEnterFocus += delegate { frame.color = Accent; };
            f.eventLeaveFocus += delegate { frame.color = Line; };
            return f;
        }

        /// <summary>A picture that is not one of the kit's own.</summary>
        public UITextureSprite Image(UIComponent parent, Texture texture, float x, float y, float w, float h)
        {
            UITextureSprite s = Add<UITextureSprite>(parent);
            s.texture = texture;
            s.isInteractive = false;
            Put(s, x, y, w, h);
            return s;
        }

        public void Style(UIButton b, string text, float size)
        {
            b.atlas = Atlas;
            b.font = _regular;
            b.text = Airy(text);
            b.textScale = TextScale(size);
            b.textHorizontalAlignment = UIHorizontalAlignment.Center;
            b.textVerticalAlignment = UIVerticalAlignment.Middle;
            Inset(b, 0, 0);
        }

        /// <summary>Keeps the text of a button away from its sides.</summary>
        public void Inset(UIButton b, float left, float right)
        {
            // Half of the space above moves centered text down.
            b.textPadding = new RectOffset(Mathf.RoundToInt(left * Scale), Mathf.RoundToInt(right * Scale), 2 * TextDrop, 0);
        }

        public UIButton IconButton(UIComponent parent, string icon, float x, float y, Action click)
        {
            UIButton b = Button(parent, "", 12, x, y, IconSize, IconSize, click);
            ShowIcon(b, icon);
            Tint(b, Soft);
            return b;
        }

        public static void ShowIcon(UIButton b, string icon)
        {
            b.normalBgSprite = b.hoveredBgSprite = b.pressedBgSprite = b.focusedBgSprite = b.disabledBgSprite = "";
            b.normalFgSprite = b.hoveredFgSprite = b.pressedFgSprite = b.focusedFgSprite = b.disabledFgSprite = icon;
            b.foregroundSpriteMode = UIForegroundSpriteMode.Stretch;
        }

        public static void Tint(UIButton b, Color32 rest)
        {
            b.color = b.focusedColor = b.disabledColor = rest;
            b.hoveredColor = b.pressedColor = Light;
        }

        public static void OnClick(UIComponent c, Action click)
        {
            if (click == null) return;
            MouseEventHandler handler = delegate(UIComponent x, UIMouseEventParameter e) { e.Use(); click(); };
            c.eventClick += handler;
            // The game reports a quick second click only as a double click.
            c.eventDoubleClick += handler;
        }

        /// <summary>The game has clicks for the left button only.</summary>
        public static void OnRightClick(UIComponent c, Action click)
        {
            // A button keeps every other mouse button to itself, unless it is told to pass it on.
            UIButton b = c as UIButton;
            if (b != null) b.buttonsMask |= UIMouseButton.Right;
            c.eventMouseDown += delegate(UIComponent x, UIMouseEventParameter e) { if ((e.buttons & UIMouseButton.Right) != 0) { e.Use(); click(); } };
        }

        /// <summary>Only text, like a link.</summary>
        public static void Plain(UIButton b, Color32 rest)
        {
            ShowIcon(b, "");
            Ink(b, rest);
        }

        /// <summary>One of several choices. Quiet until it is chosen or pointed at.</summary>
        public static void Choose(UIButton b, bool chosen)
        {
            b.normalBgSprite = b.focusedBgSprite = chosen ? Box : "";
            b.hoveredBgSprite = b.pressedBgSprite = Box;
            b.disabledBgSprite = "";
            b.color = b.focusedColor = b.disabledColor = Chosen;
            b.hoveredColor = b.pressedColor = chosen ? Chosen : Raise;
            Ink(b, chosen ? Light : Soft);
            b.disabledTextColor = b.textColor;
        }

        public static void Ink(UIButton b, Color32 rest)
        {
            b.textColor = b.focusedTextColor = rest;
            b.hoveredTextColor = b.pressedTextColor = Light;
            b.disabledTextColor = Faint;
        }
    }
}
