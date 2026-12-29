using System;
using System.Diagnostics;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// Rows of a list with letters in other fonts than that of the panel. A font has to be read before it can be seen, so only a few rows are
    /// drawn in one frame, and a row is empty until then.
    /// </summary>
    public sealed class Strips
    {
        /// <summary>How long it may take in one frame, in milliseconds.</summary>
        private const long Most = 4;

        private sealed class Strip
        {
            public UITextureSprite Sprite;
            public Texture2D Texture;
            public string Shows;
            public bool Waits;
        }

        private readonly Strip[] _all;
        private readonly Color32[] _pixels;
        private readonly int _wide, _high;
        private readonly float _scale;
        private readonly Action<int> _draw;
        private readonly Stopwatch _time = new Stopwatch();

        /// <param name="x">Where the first row begins, in units.</param>
        /// <param name="w">The size of one row.</param>
        /// <param name="draw">Calls <see cref="Write"/> for everything in a row.</param>
        public Strips(UiKit kit, UIComponent parent, int rows, float x, float y, float w, float h, Action<int> draw)
        {
            _draw = draw;
            _scale = kit.Scale;
            _wide = Mathf.Max(1, Mathf.RoundToInt(w * _scale));
            _high = Mathf.Max(1, Mathf.RoundToInt(h * _scale));
            _pixels = new Color32[_wide * _high];
            _all = new Strip[rows];
            for (int i = 0; i < rows; i++)
            {
                Texture2D t = kit.Own(new Texture2D(_wide, _high, TextureFormat.ARGB32, false) { name = "CS1_ProceduralObjects", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp });
                _all[i] = new Strip { Texture = t, Sprite = kit.Image(parent, t, x, y + i * h, w, h) };
                _all[i].Sprite.isVisible = false;
            }
        }

        /// <summary>Whether all rows show what they should.</summary>
        public bool IsReady { get { foreach (Strip s in _all) if (s.Waits) return false; return true; } }

        /// <summary>Tells what a row shows. It is drawn again when that is something else than before.</summary>
        /// <param name="what">A name for it, or null for nothing.</param>
        public void Show(int row, string what)
        {
            Strip s = _all[row];
            if (s.Shows == what) return;
            s.Shows = what;
            s.Waits = what != null;
            s.Sprite.isVisible = false;
        }

        public void Tick()
        {
            if (IsReady || !_all[0].Sprite.parent.isVisible) return;
            _time.Reset();
            _time.Start();
            for (int i = 0; i < _all.Length && _time.ElapsedMilliseconds < Most; i++)
            {
                Strip s = _all[i];
                if (!s.Waits) continue;
                s.Waits = false;
                for (int k = 0; k < _pixels.Length; k++) _pixels[k] = new Color32(255, 255, 255, 0);
                _draw(i);
                s.Texture.SetPixels32(_pixels);
                s.Texture.Apply(false);
                s.Sprite.isVisible = true;
            }
        }

        /// <summary>Writes in the row that is drawn now.</summary>
        /// <param name="high">From one line of the text to the next, in units.</param>
        /// <param name="from">Where it begins.</param>
        /// <param name="room">A text that is wider than this is cut off, and a single sign is made smaller.</param>
        public void Write(Lettering font, string text, int style, float high, float from, float room, bool sign)
        {
            int size = Mathf.Max(1, Mathf.RoundToInt(high * _scale)), left = Mathf.RoundToInt(from * _scale), wide = Mathf.RoundToInt(room * _scale);
            Stamp s = font == null || text.Length == 0 ? null : font.Write(text, style, sign ? 0 : font.Spacing, (uint)size, 1f, 1f);
            if (s == null) return;
            if (sign && s.Width > wide)
            {
                size = Mathf.Max(1, size * wide / s.Width);
                s = font.Write(text, style, 0, (uint)size, 1f, 1f);
                if (s == null) return;
            }
            if (sign) left += (wide - s.Width) / 2;
            int low = (_high - size) / 2 - s.Bottom;
            for (int y = Math.Max(0, -low); y < s.Height && low + y < _high; y++)
                for (int x = Math.Max(0, -left); x < s.Width && left + x < _wide && (sign || x < wide); x++)
                {
                    float covered = s.Covered[y * s.Width + x];
                    if (covered <= 0f) continue;
                    Color32 c = s.Colors == null ? new Color32(255, 255, 255, 0) : s.Colors[y * s.Width + x];
                    int at = (low + y) * _wide + left + x;
                    c.a = (byte)Math.Max(_pixels[at].a, Mathf.RoundToInt(Mathf.Clamp01(covered) * 255f));
                    _pixels[at] = c;
                }
        }
    }
}
