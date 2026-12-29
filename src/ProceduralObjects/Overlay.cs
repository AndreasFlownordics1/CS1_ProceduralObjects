using System;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// Draws lines and simple shapes over the city, in pixels of the screen. They are never hidden behind anything, and they stay sharp, because
    /// the game's own effects on its picture have been made before.
    /// </summary>
    public sealed class Overlay : MonoBehaviour
    {
        private const string Shader = "Hidden/Internal-Colored";
        /// <summary>A dark line around everything, so it can be seen on any ground.</summary>
        private static readonly Color32 Rim = new Color32(18, 18, 18, 150);
        private const float RimWide = 1.4f;

        private Camera _camera, _city;
        private Material _ink;
        private Action<Overlay> _paint;
        private Matrix4x4 _seen;
        private Vector3 _from, _ahead;
        private float _near, _width, _height;

        /// <summary>How many pixels a unit of the interface is.</summary>
        public float Scale { get; set; }
        /// <summary>How many meters a pixel covers one meter in front of the camera.</summary>
        public float PerPixel { get { return 2f / (_city.projectionMatrix.m11 * _city.pixelHeight); } }

        /// <param name="paint">Draws everything. It is called once in every frame.</param>
        public static Overlay On(Camera city, Action<Overlay> paint)
        {
            GameObject g = new GameObject("CS1_ProceduralObjects_Overlay");
            Camera camera = g.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Nothing;
            camera.cullingMask = 0;
            camera.useOcclusionCulling = false;
            camera.allowHDR = camera.allowMSAA = false;
            camera.renderingPath = RenderingPath.Forward;
            Overlay o = g.AddComponent<Overlay>();
            o._camera = camera;
            o._city = city;
            o._paint = paint;
            o.Scale = 1f;
            o.Follow();
            return o;
        }

        public bool IsOn { get { return _camera.enabled; } set { _camera.enabled = value; } }

        /// <summary>Has to be called every frame after the camera of the city has moved.</summary>
        public void Follow()
        {
            if (_camera.rect != _city.rect) _camera.rect = _city.rect;
            if (_camera.targetTexture != _city.targetTexture) _camera.targetTexture = _city.targetTexture;
            Look();
            // After the city and before the interface.
            float depth = _city.depth + 0.5f;
            if (_camera.depth != depth) _camera.depth = depth;
        }

        public void Close()
        {
            Away.With(_ink);
            if (this != null) Destroy(gameObject);
        }

        private void OnPostRender()
        {
            if (_paint == null || _city == null) return;
            if (_ink == null)
            {
                _ink = new Material(UnityEngine.Shader.Find(Shader)) { hideFlags = HideFlags.HideAndDontSave };
                _ink.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _ink.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                _ink.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
                _ink.SetInt("_ZWrite", 0);
                _ink.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
            }
            Look();
            _ink.SetPass(0);
            GL.PushMatrix();
            GL.LoadPixelMatrix(0f, _width, 0f, _height);
            GL.Begin(GL.TRIANGLES);
            try { _paint(this); }
            finally
            {
                GL.End();
                GL.PopMatrix();
            }
        }

        /// <summary>Where the city is seen from.</summary>
        public Vector3 Eye { get { return _from; } }
        /// <summary>Goes up each time the city is seen from another place, or on a screen of another size.</summary>
        public int Version { get; private set; }

        private void Look()
        {
            float width = _city.pixelWidth, height = _city.pixelHeight;
            Matrix4x4 seen = _city.projectionMatrix * _city.worldToCameraMatrix;
            bool same = width == _width && height == _height;
            for (int i = 0; same && i < 16; i++) same = seen[i] == _seen[i];
            if (!same) Version++;
            _width = width;
            _height = height;
            _seen = seen;
            Transform t = _city.transform;
            _from = t.position;
            _ahead = t.forward;
            _near = _city.nearClipPlane;
        }

        // Where things are on the screen

        /// <summary>How far in front of the camera something is. Below 0 is behind it.</summary>
        public float Depth(Vector3 p) { return (p.x - _from.x) * _ahead.x + (p.y - _from.y) * _ahead.y + (p.z - _from.z) * _ahead.z; }

        /// <summary>The pixel a place in the city is seen at. Only right for what is in front of the camera.</summary>
        public Vector2 At(Vector3 p)
        {
            Vector4 v = _seen * new Vector4(p.x, p.y, p.z, 1f);
            return new Vector2((v.x / v.w * 0.5f + 0.5f) * _width, (v.y / v.w * 0.5f + 0.5f) * _height);
        }

        /// <summary>Where on the screen a place in the city is seen.</summary>
        /// <returns>False when it is behind the camera or outside the screen.</returns>
        public bool Sees(Vector3 p, out Vector2 pixel)
        {
            pixel = Vector2.zero;
            if (Depth(p) <= _near) return false;
            Vector2 at = At(p);
            if (at.x < 0f || at.y < 0f || at.x > _width || at.y > _height) return false;
            Rect r = _city.pixelRect;
            pixel = new Vector2(at.x + r.x, at.y + r.y);
            return true;
        }

        /// <summary>Where on the screen the part of a line is that is in front of the camera.</summary>
        /// <returns>False when all of it is behind.</returns>
        public bool Sees(Vector3 a, Vector3 b, out Vector2 from, out Vector2 to)
        {
            from = to = Vector2.zero;
            if (!Cut(ref a, ref b)) return false;
            from = At(a);
            to = At(b);
            return true;
        }

        /// <summary>The mouse, counted from the corner of the city and not of the screen. The game's bar at the bottom lies below the city.</summary>
        public Vector2 Mouse(Vector3 screen) { Rect r = _city.pixelRect; return new Vector2(screen.x - r.x, screen.y - r.y); }

        /// <summary>The part of a line that is in front of the camera.</summary>
        /// <returns>False when all of it is behind.</returns>
        private bool Cut(ref Vector3 a, ref Vector3 b)
        {
            float da = Depth(a) - _near, db = Depth(b) - _near;
            if (da <= 0f && db <= 0f) return false;
            if (da <= 0f) a = Vector3.Lerp(a, b, -da / (db - da) + 0.0001f);
            else if (db <= 0f) b = Vector3.Lerp(b, a, -db / (da - db) + 0.0001f);
            return true;
        }

        // Shapes

        /// <summary>A line in the city.</summary>
        /// <param name="wide">In units of the interface.</param>
        public void Line(Vector3 a, Vector3 b, float wide, Color32 color, bool rim)
        {
            if (!Cut(ref a, ref b)) return;
            Line(At(a), At(b), wide, color, rim);
        }

        public void Line(Vector2 a, Vector2 b, float wide, Color32 color, bool rim)
        {
            if (rim) Stroke(a, b, wide * Scale / 2f + RimWide * Scale, Around(color));
            Stroke(a, b, wide * Scale / 2f, color);
        }

        /// <summary>The rim around a color. It fades with it.</summary>
        private static Color32 Around(Color32 color)
        {
            Color32 rim = Rim;
            rim.a = (byte)(rim.a * color.a / 255);
            return rim;
        }

        private static void Stroke(Vector2 a, Vector2 b, float half, Color32 color)
        {
            Vector2 way = b - a;
            float length = way.magnitude;
            if (length < 0.01f) return;
            way /= length;
            // A line that is thinner than a pixel is a pixel wide and weaker.
            if (half < 0.5f) { color.a = (byte)(color.a * half * 2f); half = 0.5f; }
            Vector2 side = new Vector2(-way.y, way.x), inner = side * (half - 0.5f), outer = side * (half + 0.5f);
            Color full = ((Color)color).linear, none = new Color(full.r, full.g, full.b, 0f);
            Four(a + outer, none, b + outer, none, b + inner, full, a + inner, full);
            Four(a + inner, full, b + inner, full, b - inner, full, a - inner, full);
            Four(a - inner, full, b - inner, full, b - outer, none, a - outer, none);
        }

        private readonly Vector3[] _cut = new Vector3[4];

        /// <summary>A triangle in the city. Its edges are not made soft, because several of them lie side by side.</summary>
        public void Face(Vector3 a, Vector3 b, Vector3 c, Color32 color)
        {
            float da = Depth(a) - _near, db = Depth(b) - _near, dc = Depth(c) - _near;
            if (da <= 0f && db <= 0f && dc <= 0f) return;
            Color ink = ((Color)color).linear;
            if (da > 0f && db > 0f && dc > 0f) { Three(At(a), ink, At(b), ink, At(c), ink); return; }
            // What is behind the camera is cut away, and that leaves three or four corners.
            int n = 0;
            Cut(a, da, b, db, ref n);
            Cut(b, db, c, dc, ref n);
            Cut(c, dc, a, da, ref n);
            for (int i = 2; i < n; i++) Three(At(_cut[0]), ink, At(_cut[i - 1]), ink, At(_cut[i]), ink);
        }

        private void Cut(Vector3 from, float deep, Vector3 to, float next, ref int n)
        {
            if (deep > 0f) _cut[n++] = from;
            if (deep > 0f != next > 0f) _cut[n++] = Vector3.Lerp(from, to, deep / (deep - next));
        }

        /// <summary>A color as it is drawn, for what is drawn very many times.</summary>
        public static Color Ink(Color32 color) { return ((Color)color).linear; }
        /// <summary>The same for the rim around it.</summary>
        public static Color RimInk(Color32 color) { return ((Color)Around(color)).linear; }

        /// <summary>A small square in whole pixels. It takes much less time than <see cref="Fill(Vector2[], Color32, bool)"/>.</summary>
        /// <param name="half">Half its size in pixels.</param>
        public void Mark(Vector2 at, float half, Color ink, Color rim)
        {
            float size = Mathf.Max(2f, Mathf.Round(half * 2f)), x = Mathf.Round(at.x - size / 2f), y = Mathf.Round(at.y - size / 2f), more = Mathf.Max(1f, Mathf.Round(RimWide * Scale));
            Square(x - more, y - more, size + 2f * more, rim);
            Square(x, y, size, ink);
        }

        private static void Square(float x, float y, float size, Color ink) { Four(new Vector2(x, y), ink, new Vector2(x + size, y), ink, new Vector2(x + size, y + size), ink, new Vector2(x, y + size), ink); }

        /// <summary>A shape without dents, given by its corners in turn.</summary>
        public void Fill(Vector2[] corners, Color32 color, bool rim)
        {
            if (rim) Fill(corners, RimWide * Scale, Around(color));
            Fill(corners, 0f, color);
        }

        /// <param name="more">How much larger it is made on all sides, in pixels.</param>
        private static void Fill(Vector2[] corners, float more, Color32 color)
        {
            Color full = ((Color)color).linear, none = new Color(full.r, full.g, full.b, 0f);
            Vector2 middle = Vector2.zero;
            foreach (Vector2 c in corners) middle += c;
            middle /= corners.Length;
            int n = corners.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = corners[i], b = corners[(i + 1) % n], before = corners[(i + n - 1) % n], after = corners[(i + 2) % n];
                Vector2 insideA = Out(before, a, b, middle, more - 0.5f), insideB = Out(a, b, after, middle, more - 0.5f), outsideA = Out(before, a, b, middle, more + 0.5f), outsideB = Out(a, b, after, middle, more + 0.5f);
                Three(middle, full, insideA, full, insideB, full);
                Four(insideA, full, insideB, full, outsideB, none, outsideA, none);
            }
        }

        /// <summary>A corner moved so that both its edges lie farther out.</summary>
        private static Vector2 Out(Vector2 before, Vector2 at, Vector2 after, Vector2 middle, float by)
        {
            Vector2 a = Side(before, at, middle), b = Side(at, after, middle), both = a + b;
            float length = both.sqrMagnitude;
            return length < 0.15f ? at + a * by : at + both * (2f * by / length);
        }

        /// <summary>The direction away from the middle, straight out from an edge.</summary>
        private static Vector2 Side(Vector2 from, Vector2 to, Vector2 middle)
        {
            Vector2 way = (to - from).normalized, side = new Vector2(-way.y, way.x);
            return Vector2.Dot(side, from - middle) < 0f ? -side : side;
        }

        private static void Three(Vector2 a, Color ca, Vector2 b, Color cb, Vector2 c, Color cc)
        {
            GL.Color(ca); GL.Vertex3(a.x, a.y, 0f);
            GL.Color(cb); GL.Vertex3(b.x, b.y, 0f);
            GL.Color(cc); GL.Vertex3(c.x, c.y, 0f);
        }

        private static void Four(Vector2 a, Color ca, Vector2 b, Color cb, Vector2 c, Color cc, Vector2 d, Color cd)
        {
            Three(a, ca, b, cb, c, cc);
            Three(a, ca, c, cc, d, cd);
        }
    }
}
