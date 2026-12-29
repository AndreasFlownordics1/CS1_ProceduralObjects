using System;
using System.Collections.Generic;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// One sheet for all the small pictures in the panel. The game keeps something for every sheet it has ever shown, so there is only this one.
    /// It has a place for each picture that can be on the screen, and what is drawn there changes.
    /// </summary>
    public sealed class Cells
    {
        private const int Gap = 2, Across = 8, BandHigh = 3;
        private const string Name = "cell ";

        private sealed class Cell
        {
            public int Left, Top, Wide, High;
            public Pixels Shows;
        }

        private readonly UiKit _kit;
        private readonly List<Cell> _cells = new List<Cell>();
        private readonly Texture2D _sheet;
        private readonly int _side, _rows;
        private readonly Color32[] _empty;
        private bool _drawn;

        public readonly UITextureAtlas Atlas;

        /// <param name="most">How many places there are.</param>
        /// <param name="side">The longest side of a picture on the screen, in units.</param>
        public Cells(UiKit kit, Material like, int most, float side)
        {
            _kit = kit;
            _side = Mathf.CeilToInt(side * kit.Scale) + 1;
            _rows = (most + Across - 1) / Across;
            _sheet = kit.Own(new Texture2D(Across * (_side + Gap), _rows * (_side + Gap), TextureFormat.ARGB32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp });
            _sheet.SetPixels32(new Color32[_sheet.width * _sheet.height]);
            _sheet.Apply(false);
            _empty = new Color32[_side * _side];
            Material m = kit.Own(new Material(like));
            m.mainTexture = _sheet;
            Atlas = kit.Own(ScriptableObject.CreateInstance<UITextureAtlas>());
            Atlas.name = "CS1_ProceduralObjects pictures";
            Atlas.material = m;
        }

        /// <summary>A place for a small picture in a window. <see cref="Show"/> draws in it.</summary>
        /// <param name="number">Counts from 0. Somebody else's place can be taken over when it is not on the screen any more.</param>
        public UISprite Sprite(UIComponent parent, int number, float x, float y, float w, float h)
        {
            UISprite s = UiKit.Add<UISprite>(parent);
            s.isInteractive = false;
            _kit.Put(s, x, y, w, h);
            while (_cells.Count <= number)
            {
                int i = _cells.Count;
                _cells.Add(new Cell { Left = i % Across * (_side + Gap), Top = i / Across * (_side + Gap) });
            }
            // As many pixels on the sheet as on the screen, so nothing is blurred.
            Cell c = _cells[number];
            c.Wide = Mathf.Min(_side, Mathf.RoundToInt(s.width));
            c.High = Mathf.Min(_side, Mathf.RoundToInt(s.height));
            c.Shows = null;
            UITextureAtlas.SpriteInfo old = Atlas[Name + number];
            if (old != null) Atlas.Remove(old.name);
            Atlas.AddSprite(new UITextureAtlas.SpriteInfo { name = Name + number, texture = _sheet, region = new Rect(c.Left / (float)_sheet.width, c.Top / (float)_sheet.height, c.Wide / (float)_sheet.width, c.High / (float)_sheet.height), border = new RectOffset() });
            s.atlas = Atlas;
            s.spriteName = Name + number;
            return s;
        }

        /// <summary>Draws a picture as large as there is room for. It can be seen after the next <see cref="Tick"/>.</summary>
        /// <param name="round">How round its corners are, in units.</param>
        public void Show(int number, Pixels p, float round)
        {
            Cell c = _cells[number];
            if (c.Shows == p) return;
            c.Shows = p;
            _drawn = true;
            _sheet.SetPixels32(c.Left, c.Top, _side, _side, _empty);
            if (p == null) return;
            float scale = Mathf.Min(c.Wide / (float)p.Width, c.High / (float)p.Height);
            int wide = Mathf.Max(1, Mathf.RoundToInt(p.Width * scale)), high = Mathf.Max(1, Mathf.RoundToInt(p.Height * scale));
            while (p.Width >= wide * 2 && p.Height >= high * 2) p = Shrink.Half(p);
            if (p.Width != wide || p.Height != high) p = Shrink.To(p, wide, high);
            else p = new Pixels { Width = wide, Height = high, Colors = (Color32[])p.Colors.Clone() };
            float radius = Mathf.Min(round * _kit.Scale, Mathf.Min(wide, high) / 2f);
            Soften(p, radius);
            _sheet.SetPixels32(c.Left + (c.Wide - wide) / 2, c.Top + (c.High - high) / 2, wide, high, p.Colors);
        }

        /// <summary>A place for a band that goes from one color to the next. It can be much longer than the other pictures.</summary>
        public UISprite Band(UIComponent parent, int number, float x, float y, float w, float h)
        {
            UISprite s = Sprite(parent, number, x, y, w, h);
            Cell c = _cells[number];
            // The colors at the ends must not be mixed with the empty room around them.
            Atlas[s.spriteName].region = new Rect((c.Left + 0.5f) / _sheet.width, (c.Top + 1f) / _sheet.height, (_side - 1f) / _sheet.width, 1f / _sheet.height);
            return s;
        }

        /// <param name="color">The color at a place in the band, from 0 to 1.</param>
        public void ShowBand(int number, Func<float, Color32> color)
        {
            Cell c = _cells[number];
            Color32[] colors = new Color32[_side * BandHigh];
            for (int i = 0; i < colors.Length; i++) colors[i] = i < _side ? color(i / (_side - 1f)) : colors[i - _side];
            _sheet.SetPixels32(c.Left, c.Top, _side, BandHigh, colors);
            _drawn = true;
        }

        /// <summary>Makes the four corners round.</summary>
        private static void Soften(Pixels p, float radius)
        {
            int reach = Mathf.CeilToInt(radius);
            for (int y = 0; y < reach; y++)
                for (int x = 0; x < reach; x++)
                {
                    float dx = radius - x - 0.5f, dy = radius - y - 0.5f, inside = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    if (inside >= 1f) continue;
                    Fade(p, x, y, inside);
                    Fade(p, p.Width - 1 - x, y, inside);
                    Fade(p, x, p.Height - 1 - y, inside);
                    Fade(p, p.Width - 1 - x, p.Height - 1 - y, inside);
                }
        }

        private static void Fade(Pixels p, int x, int y, float inside)
        {
            int at = y * p.Width + x;
            Color32 c = p.Colors[at];
            c.a = (byte)(c.a * inside);
            p.Colors[at] = c;
        }

        /// <summary>Once in a frame, so many new pictures are sent to the graphics card together.</summary>
        public void Tick()
        {
            if (!_drawn) return;
            _drawn = false;
            _sheet.Apply(false);
        }
    }
}
