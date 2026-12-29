using System;
using System.IO;
using ICSharpCode.SharpZipLib.Zip.Compression;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// Reads a PNG file and makes it smaller on the way. Unity can only open pictures on the main thread, where a large one takes so long that
    /// the game stands still for a moment. This works on any thread, and never has more than two lines of the picture in memory.
    /// </summary>
    public static class Png
    {
        private static readonly byte[] Mark = { 137, 80, 78, 71, 13, 10, 26, 10 };
        private const int Grey = 0, Color = 2, Palette = 3, GreyAlpha = 4, ColorAlpha = 6;
        /// <summary>Nothing wider or higher is opened. The game could not show it either.</summary>
        private const int Largest = 32768;

        /// <summary>How large the picture in a file is, or false when it is no PNG.</summary>
        public static bool Size(string path, out int width, out int height)
        {
            width = height = 0;
            byte[] head = new byte[24];
            using (FileStream f = File.OpenRead(path)) if (f.Read(head, 0, head.Length) < head.Length) return false;
            for (int i = 0; i < Mark.Length; i++) if (head[i] != Mark[i]) return false;
            width = Number(head, 16);
            height = Number(head, 20);
            return width > 0 && height > 0;
        }

        /// <summary>The picture with neither side longer than the given one, or null when it is not a PNG that can be read here.</summary>
        public static Pixels Small(byte[] file, int side)
        {
            if (file.Length < 33) return null;
            for (int i = 0; i < Mark.Length; i++) if (file[i] != Mark[i]) return null;
            int width = Number(file, 16), height = Number(file, 20), depth = file[24], kind = file[25];
            // The seldom used way to store a picture in seven rounds is left to Unity.
            if (width <= 0 || height <= 0 || width > Largest || height > Largest || file[28] != 0) return null;
            int parts = kind == Grey || kind == Palette ? 1 : kind == GreyAlpha ? 2 : kind == Color ? 3 : kind == ColorAlpha ? 4 : 0;
            if (parts == 0 || depth != 8 && depth != 16 && (parts != 1 || depth != 1 && depth != 2 && depth != 4)) return null;

            float scale = Math.Min(1f, side / (float)Math.Max(width, height));
            Smaller small = new Smaller(width, height, Math.Max(1, (int)(width * scale + 0.5f)), Math.Max(1, (int)(height * scale + 0.5f)));
            byte[] palette = null, rgb = new byte[width * 3];
            int bytes = Math.Max(1, parts * depth / 8), length = (width * parts * depth + 7) / 8 + 1, got = 0, row = 0;
            byte[] line = new byte[length], above = new byte[length];
            Inflater inflater = new Inflater();
            for (int at = 8; at + 12 <= file.Length && row < height;)
            {
                int size = Number(file, at);
                if (size < 0 || at + 12 + (long)size > file.Length) return null;
                if (Is(file, at + 4, "PLTE")) { palette = new byte[768]; Buffer.BlockCopy(file, at + 8, palette, 0, Math.Min(768, size)); }
                else if (Is(file, at + 4, "IDAT") && size > 0)
                {
                    inflater.SetInput(file, at + 8, size);
                    while (row < height)
                    {
                        int n = inflater.Inflate(line, got, length - got);
                        if (n == 0) break;
                        got += n;
                        if (got < length) continue;
                        got = 0;
                        if (!Restore(line, above, bytes)) return null;
                        if (kind == Palette && palette == null) return null;
                        Colors(line, rgb, width, depth, kind, bytes, palette);
                        // A file begins at the top, and Unity counts from the bottom.
                        small.Add(rgb, height - 1 - row++);
                        byte[] last = above;
                        above = line;
                        line = last;
                    }
                }
                at += 12 + size;
            }
            return row == height ? small.Take() : null;
        }

        private static int Number(byte[] b, int at) { return b[at] << 24 | b[at + 1] << 16 | b[at + 2] << 8 | b[at + 3]; }

        private static bool Is(byte[] b, int at, string name)
        {
            for (int i = 0; i < 4; i++) if (b[at + i] != name[i]) return false;
            return true;
        }

        /// <summary>A line is stored as how it differs from the pixel before it and the line above. The first byte says in which way.</summary>
        private static bool Restore(byte[] line, byte[] above, int bytes)
        {
            int n = line.Length;
            switch (line[0])
            {
                case 0: return true;
                case 1:
                    for (int i = bytes + 1; i < n; i++) line[i] += line[i - bytes];
                    return true;
                case 2:
                    for (int i = 1; i < n; i++) line[i] += above[i];
                    return true;
                case 3:
                    for (int i = 1; i < n; i++) line[i] += (byte)((i > bytes ? line[i - bytes] : 0) + above[i] >> 1);
                    return true;
                case 4:
                    for (int i = 1; i <= bytes && i < n; i++) line[i] += above[i];
                    for (int i = bytes + 1; i < n; i++)
                    {
                        int a = line[i - bytes], b = above[i], c = above[i - bytes], pa = b - c, pb = a - c, pc = pa + pb;
                        if (pa < 0) pa = -pa;
                        if (pb < 0) pb = -pb;
                        if (pc < 0) pc = -pc;
                        line[i] += (byte)(pa <= pb && pa <= pc ? a : pb <= pc ? b : c);
                    }
                    return true;
                default: return false;
            }
        }

        /// <summary>Red, green and blue of each pixel in a line. How transparent it is does not matter, because no object shows it.</summary>
        private static void Colors(byte[] line, byte[] rgb, int width, int depth, int kind, int bytes, byte[] palette)
        {
            if (depth >= 8)
            {
                bool color = kind == Color || kind == ColorAlpha;
                int second = depth / 8, third = 2 * second;
                for (int x = 0, at = 1, to = 0; x < width; x++, at += bytes, to += 3)
                {
                    if (kind == Palette)
                    {
                        int p = line[at] * 3;
                        rgb[to] = palette[p]; rgb[to + 1] = palette[p + 1]; rgb[to + 2] = palette[p + 2];
                        continue;
                    }
                    rgb[to] = line[at];
                    rgb[to + 1] = line[color ? at + second : at];
                    rgb[to + 2] = line[color ? at + third : at];
                }
                return;
            }
            int most = (1 << depth) - 1;
            for (int x = 0, to = 0; x < width; x++, to += 3)
            {
                int v = line[1 + x * depth / 8] >> 8 - depth - x * depth % 8 & most;
                if (kind == Palette) { rgb[to] = palette[v * 3]; rgb[to + 1] = palette[v * 3 + 1]; rgb[to + 2] = palette[v * 3 + 2]; }
                else rgb[to] = rgb[to + 1] = rgb[to + 2] = (byte)(v * 255 / most);
            }
        }

        /// <summary>Adds up the pixels that become one.</summary>
        private sealed class Smaller
        {
            private readonly int _width, _height, _toWidth, _toHeight;
            private readonly int[] _sums, _counts, _to;

            public Smaller(int width, int height, int toWidth, int toHeight)
            {
                _width = width;
                _height = height;
                _toWidth = toWidth;
                _toHeight = toHeight;
                _sums = new int[toWidth * toHeight * 3];
                _counts = new int[toWidth * toHeight];
                _to = new int[width];
                for (int x = 0; x < width; x++) _to[x] = (int)((long)x * toWidth / width);
            }

            public void Add(byte[] rgb, int y)
            {
                // The sums would grow too large for a picture that is made more than two thousand times smaller, and nobody has one.
                int row = (int)((long)y * _toHeight / _height) * _toWidth;
                for (int x = 0, at = 0; x < _width; x++, at += 3)
                {
                    int to = row + _to[x], sum = to * 3;
                    _sums[sum] += rgb[at];
                    _sums[sum + 1] += rgb[at + 1];
                    _sums[sum + 2] += rgb[at + 2];
                    _counts[to]++;
                }
            }

            public Pixels Take()
            {
                Color32[] colors = new Color32[_counts.Length];
                for (int i = 0; i < colors.Length; i++)
                {
                    int n = Math.Max(1, _counts[i]), half = n / 2;
                    colors[i] = new Color32((byte)((_sums[i * 3] + half) / n), (byte)((_sums[i * 3 + 1] + half) / n), (byte)((_sums[i * 3 + 2] + half) / n), 255);
                }
                return new Pixels { Width = _toWidth, Height = _toHeight, Colors = colors };
            }
        }
    }
}
