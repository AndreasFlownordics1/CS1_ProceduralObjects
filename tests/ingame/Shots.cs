using System;
using System.IO;
using UnityEngine;

namespace CS1ProceduralObjects.InGame
{
    /// <summary>One picture of the screen: whole, and small enough to compare quickly.</summary>
    internal sealed class Shot
    {
        public Texture2D Full;
        public Color32[] Small;

        public void Forget()
        {
            if (Full != null) UnityEngine.Object.Destroy(Full);
            Full = null;
            Small = null;
        }
    }

    /// <summary>Makes small copies of pictures, compares them and saves them.</summary>
    internal sealed class Shots
    {
        private const int Wide = 1920, CropWide = 1280, CropTall = 720;
        /// <summary>From here on two pixels count as different, out of 255. The game's own film grain stays below it.</summary>
        private const int Limit = 24;

        private readonly string _folder;
        private Texture2D _small;
        private RenderTexture _shrink;
        private int _tall;

        public Shots(string folder) { _folder = folder; }

        public int Count { get; private set; }

        public Shot Of(Texture2D full)
        {
            int wide = Mathf.Min(Wide, full.width), tall = wide * full.height / full.width;
            if (_small == null || _small.width != wide || _small.height != tall)
            {
                Close();
                _tall = tall;
                _small = new Texture2D(wide, tall, TextureFormat.RGB24, false);
                _shrink = new RenderTexture(wide, tall, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            }
            RenderTexture before = RenderTexture.active;
            Graphics.Blit(full, _shrink);
            RenderTexture.active = _shrink;
            _small.ReadPixels(new Rect(0, 0, wide, tall), 0, 0, false);
            _small.Apply(false);
            RenderTexture.active = before;
            return new Shot { Full = full, Small = _small.GetPixels32() };
        }

        public void Close()
        {
            if (_small != null) UnityEngine.Object.Destroy(_small);
            if (_shrink != null) { _shrink.Release(); UnityEngine.Object.Destroy(_shrink); }
            _small = null;
            _shrink = null;
        }

        /// <summary>The part of the picture that differs, in percent. Something that also differs between two pictures of the same does not count.</summary>
        /// <param name="b2">A second picture of the same as <paramref name="b"/>, or null.</param>
        public static float Different(Color32[] a, Color32[] b, Color32[] b2)
        {
            int n = 0;
            for (int i = 0; i < a.Length; i++) if (Far(a[i], b[i]) > Limit && (b2 == null || Far(a[i], b2[i]) > Limit)) n++;
            return 100f * n / a.Length;
        }

        /// <summary>How much two pictures differ on average, also by what is too little to count.</summary>
        public static float Change(Color32[] a, Color32[] b)
        {
            long sum = 0;
            for (int i = 0; i < a.Length; i++) sum += Far(a[i], b[i]);
            return (float)((double)sum / a.Length);
        }

        private static int Far(Color32 p, Color32 q) { return Math.Max(Math.Abs(p.r - q.r), Math.Max(Math.Abs(p.g - q.g), Math.Abs(p.b - q.b))); }

        public void Save(Shot shot, string name) { Save(shot.Small, name); }

        private void Save(Color32[] pixels, string name)
        {
            _small.SetPixels32(pixels);
            _small.Apply(false);
            Write(_small, name);
        }

        /// <summary>What differs, eight times as strong.</summary>
        public void SaveDifference(Shot a, Shot b, string name)
        {
            Color32[] d = new Color32[a.Small.Length];
            for (int i = 0; i < d.Length; i++) d[i] = new Color32(Strong(a.Small[i].r - b.Small[i].r), Strong(a.Small[i].g - b.Small[i].g), Strong(a.Small[i].b - b.Small[i].b), 255);
            Save(d, name);
        }

        private static byte Strong(int d) { return (byte)Math.Min(255, Math.Abs(d) * 8); }

        /// <summary>Where two pictures differ most, as a part of the width and the height. The middle when they are the same.</summary>
        public Vector2 Worst(Color32[] a, Color32[] b)
        {
            const int Block = 40;
            int across = _small.width / Block, up = _tall / Block, most = 0;
            Vector2 worst = new Vector2(0.5f, 0.5f);
            for (int y = 0; y < up; y++) for (int x = 0; x < across; x++)
            {
                int n = 0;
                for (int j = 0; j < Block; j++) for (int i = 0; i < Block; i++) { int at = (y * Block + j) * _small.width + x * Block + i; if (Far(a[at], b[at]) > Limit) n++; }
                if (n <= most) continue;
                most = n;
                worst = new Vector2((x + 0.5f) / across, (y + 0.5f) / up);
            }
            return worst;
        }

        /// <summary>A part of the picture, pixel by pixel.</summary>
        public void SaveCrop(Shot shot, Vector2 around, string name)
        {
            Texture2D whole = shot.Full;
            int wide = Mathf.Min(CropWide, whole.width), tall = Mathf.Min(CropTall, whole.height);
            SavePart(shot, new Rect(Mathf.Clamp(Mathf.RoundToInt(around.x * whole.width) - wide / 2, 0, whole.width - wide), Mathf.Clamp(Mathf.RoundToInt(around.y * whole.height) - tall / 2, 0, whole.height - tall), wide, tall), name);
        }

        /// <param name="where">In pixels, counted from below.</param>
        public void SavePart(Shot shot, Rect where, string name)
        {
            Texture2D whole = shot.Full;
            int left = Mathf.Clamp(Mathf.RoundToInt(where.x), 0, whole.width - 1), low = Mathf.Clamp(Mathf.RoundToInt(where.y), 0, whole.height - 1);
            int wide = Mathf.Clamp(Mathf.RoundToInt(where.width), 1, whole.width - left), tall = Mathf.Clamp(Mathf.RoundToInt(where.height), 1, whole.height - low);
            Texture2D part = new Texture2D(wide, tall, TextureFormat.RGB24, false);
            part.SetPixels(whole.GetPixels(left, low, wide, tall));
            Write(part, name);
            UnityEngine.Object.Destroy(part);
        }

        private void Write(Texture2D t, string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '-');
            File.WriteAllBytes(Path.Combine(_folder, name + ".jpg"), t.EncodeToJPG(92));
            Count++;
        }
    }
}
