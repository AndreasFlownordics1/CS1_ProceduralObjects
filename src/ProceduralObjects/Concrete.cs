using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// What the cube and the square look like without a picture, or while theirs is missing: plain light concrete that repeats without a seam.
    /// It is made here, so there is no file that can be missing.
    /// </summary>
    public static class Concrete
    {
        public const int Side = 256;
        private const string PropShader = "Custom/Props/Prop/Default";

        public static Material Make(System.Func<string, Shader> shader)
        {
            Texture2D t = new Texture2D(Side, Side, TextureFormat.RGB24, true) { name = "CS1_ProceduralObjects concrete", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            t.SetPixels32(Colors());
            t.Apply(true);
            t.Compress(true);
            t.Apply(false, true);
            return new Material(shader(PropShader)) { name = t.name, mainTexture = t };
        }

        /// <summary>Clouds in four sizes and a fine grain on top.</summary>
        private static Color32[] Colors()
        {
            System.Random random = new System.Random(1974);
            float[] light = new float[Side * Side];
            float strong = 5f;
            for (int cells = 4; cells <= 32; cells *= 2, strong *= 0.7f)
            {
                float[] at = new float[cells * cells];
                for (int i = 0; i < at.Length; i++) at[i] = (float)random.NextDouble() * 2f - 1f;
                for (int y = 0; y < Side; y++)
                    for (int x = 0; x < Side; x++)
                    {
                        float fx = (float)x * cells / Side, fy = (float)y * cells / Side;
                        int x0 = (int)fx, y0 = (int)fy, x1 = (x0 + 1) % cells, y1 = (y0 + 1) % cells;
                        fx = Soft(fx - x0);
                        fy = Soft(fy - y0);
                        light[y * Side + x] += strong * ((at[y0 * cells + x0] * (1f - fx) + at[y0 * cells + x1] * fx) * (1f - fy) + (at[y1 * cells + x0] * (1f - fx) + at[y1 * cells + x1] * fx) * fy);
                    }
            }
            Color32[] colors = new Color32[light.Length];
            for (int i = 0; i < colors.Length; i++)
            {
                float v = light[i] + (float)random.NextDouble() * 6f - 3f;
                colors[i] = new Color32((byte)(182f + v), (byte)(180f + v), (byte)(175f + v), 255);
            }
            return colors;
        }

        private static float Soft(float t) { return t * t * (3f - 2f * t); }
    }
}
