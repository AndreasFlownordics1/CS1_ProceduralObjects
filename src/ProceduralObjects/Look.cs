using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>A material that all objects share that look the same.</summary>
    public sealed class Look
    {
        public Material Material;
        /// <summary>How many meshes use it now.</summary>
        internal int Users;
        internal string Key, Picture;
        /// <summary>Its picture while somebody writes on it, otherwise null.</summary>
        internal Draft Draft;
        /// <summary>When it shines, for one that does not always do that. Otherwise null.</summary>
        internal Shine Shine;
        /// <summary>How much it shines just now.</summary>
        internal float Light;
    }

    /// <summary>All the different looks in a city. Each one is there once, and no longer than somebody uses it.</summary>
    public sealed class Looks
    {
        /// <summary>
        /// The road shader puts a mesh along a curve between two lines. This one is straight and so long that all of a joined mesh lies on it,
        /// so nothing is moved.
        /// </summary>
        private const float Reach = 512f;
        /// <summary>A decal gets thinner with the distance, and this says how fast. It is the number the old mod had.</summary>
        private const float Fade = 2.6f;
        /// <summary>How far the wings of a wind turbine and the like go in a second, as the game counts it when they work as well as they can. Its clock begins again after a minute, so this is a whole number for each of them.</summary>
        private const float Wind = 6f / 60f;

        private readonly Pictures _pictures;
        private readonly Dictionary<string, Look> _all = new Dictionary<string, Look>();
        /// <summary>Those that go on and off.</summary>
        private readonly List<Look> _blink = new List<Look>();
        private readonly List<Look> _mills = new List<Look>();
        private float _day = 1f, _seconds;

        public Looks(Pictures pictures) { _pictures = pictures; }

        public int Count { get { return _all.Count; } }
        public Pictures Pictures { get { return _pictures; } }

        /// <summary>The look of an object. Whoever uses it says so with <see cref="Use"/>, and <see cref="Leave"/> afterwards.</summary>
        public Look Of(StoredObject o, Asset asset)
        {
            string picture = _pictures.Name(o, asset), key = Key(o, asset, picture);
            Look look;
            if (_all.TryGetValue(key, out look)) return look;
            return New(new Look { Material = Make(o, asset, picture == null ? null : _pictures.Get(picture, o, asset)), Key = key, Picture = picture }, o, asset);
        }

        /// <summary>The look of the object that somebody is writing on. It is its own, and <see cref="Write"/> can paint its picture anew.</summary>
        public Look Draft(StoredObject o, Asset asset)
        {
            string key = Key(o, asset, "\n" + o.Id);
            Look look;
            if (!_all.TryGetValue(key, out look)) look = New(new Look { Material = Make(o, asset, null), Key = key, Draft = new Draft() }, o, asset);
            Write(look, o, asset);
            return look;
        }

        private Look New(Look look, StoredObject o, Asset asset)
        {
            _all[look.Key] = look;
            if (asset.Spins)
            {
                _mills.Add(look);
                Spin(look);
            }
            if (asset.Shine == null) return look;
            if (o.Glow && asset.Shine.Changes) { look.Shine = asset.Shine; _blink.Add(look); }
            Light(look, !o.Glow ? 0f : asset.Shine.At(_day, _seconds));
            return look;
        }

        /// <summary>
        /// The game says this for each prop it draws: where its color is on a map of all colors, which is only used for views with information, and
        /// how much it shines.
        /// </summary>
        private static void Light(Look look, float much)
        {
            look.Light = much;
            look.Material.SetVector("_ObjectIndex", new Vector4(0.5f / 512f, 0.5f / 256f, much, 0f));
        }

        private void Spin(Look mill) { mill.Material.SetVector("_ObjectIndex", new Vector4(0.5f / 512f, 0.5f / 256f, 1f, _seconds * Wind % 1f)); }

        /// <summary>Has to be told each frame how light it is, from 0 at night to 1 by day, and what the game's clock shows in seconds.</summary>
        public void Light(float day, float seconds)
        {
            bool stands = seconds == _seconds;
            _day = day;
            _seconds = seconds;
            if (!stands) for (int i = 0; i < _mills.Count; i++) Spin(_mills[i]);
            for (int i = 0; i < _blink.Count; i++)
            {
                float much = _blink[i].Shine.At(day, seconds);
                if (much != _blink[i].Light) Light(_blink[i], much);
            }
        }

        public void Write(Look look, StoredObject o, Asset asset)
        {
            _pictures.Paint(look.Draft, o, asset);
            if (look.Draft.Picture != null) look.Material.mainTexture = look.Draft.Picture;
        }

        private static Material Make(StoredObject o, Asset asset, Texture own)
        {
            Material m = new Material(asset.Material) { name = asset.Name };
            if (own != null) m.mainTexture = own;
            if (o.Color != null) m.color = new Color(o.Color[0], o.Color[1], o.Color[2], o.Color[3]);
            else if (asset.Bent) m.color = Color.gray;
            else if (asset.Building && m.HasProperty("_Color"))
            {
                // Without it the city's own colors count, and those are for buildings that have a number. It also says that there is power for the lights.
                Color c = m.color;
                c.a = 1f;
                m.color = c;
            }
            if (asset.Way == Way.Surface)
            {
                m.SetMatrix("_LeftMatrix", Straight(-Reach));
                m.SetMatrix("_RightMatrix", Straight(Reach));
                m.SetVector("_MeshScale", new Vector4(0.5f / Reach, 0.5f / Reach, 1f, 1f));
            }
            if (asset.Decal) Paint(m, o, asset);
            if (asset.Rolls) Roll(m, o, asset);
            if (asset.HasPivot) Lift(m, o, asset);
            if (asset.Finish != null) asset.Finish(m);
            return m;
        }

        /// <summary>The places that something turns around go along when it is made larger. The game itself tells the shader of a wheel all four at once.</summary>
        private static void Roll(Material m, StoredObject o, Asset asset)
        {
            Vector3 times, plus;
            Shaping.Stretched(o, asset.Form, out times, out plus);
            // In a mirror everything turns the other way.
            float side = times.x * times.y * times.z < 0f ? -1f : 1f;
            Vector4[] places = new Vector4[Rolling.Length], ways = new Vector4[Rolling.Length];
            for (int i = 0; i < places.Length; i++)
            {
                Vector4 at = m.GetVector(Rolling[i]), way = m.GetVector(RollingWay[i]);
                places[i] = new Vector4(at.x * times.x + plus.x, at.y * times.y + plus.y, at.z * times.z + plus.z, at.w);
                ways[i] = new Vector4(way.x * Mathf.Sign(times.x) * side, way.y * Mathf.Sign(times.y) * side, way.z * Mathf.Sign(times.z) * side, way.w);
                m.SetVector(Rolling[i], places[i]);
                m.SetVector(RollingWay[i], ways[i]);
            }
            m.SetVectorArray("_RollLocation", places);
            m.SetVectorArray("_RollParams", ways);
        }

        /// <summary>The place that something turns around goes along too.</summary>
        private static void Lift(Material m, StoredObject o, Asset asset)
        {
            Vector3 times, plus;
            Shaping.Stretched(o, asset.Form, out times, out plus);
            Vector4 at = m.GetVector("_WindAnimation");
            m.SetVector("_WindAnimation", new Vector4(at.x * times.x + plus.x, at.y * times.y + plus.y, at.z * times.z + plus.z, at.w));
        }

        private static readonly string[] Rolling = { "_RollLocation0", "_RollLocation1", "_RollLocation2", "_RollLocation3" }, RollingWay = { "_RollParams0", "_RollParams1", "_RollParams2", "_RollParams3" };

        private static void Paint(Material m, StoredObject o, Asset asset)
        {
            m.SetFloat("_FadeDistanceFactor", Fade / (o.RenderDistance * o.RenderDistance));
            Vector3 times = asset.PaintTimes;
            // The picture goes on for ever, so counted the other way it is mirrored.
            if (o.Painted != null) for (int i = 0; i < 3; i++) if (o.Painted[i] < 0f) times[i] = -times[i];
            m.SetVector("_DecalSize", Sizing.Picture(o, asset));
            m.SetVector("_DecalTiling", times);
        }

        public void Use(Look look) { look.Users++; }

        public void Leave(Look look)
        {
            if (--look.Users > 0) return;
            _all.Remove(look.Key);
            Close(look);
        }

        private void Close(Look look)
        {
            if (look.Shine != null) _blink.Remove(look);
            _mills.Remove(look);
            _pictures.Leave(look.Picture);
            if (look.Draft != null) look.Draft.Close();
            Away.With(look.Material);
        }

        public void Close()
        {
            foreach (Look look in _all.Values) Close(look);
            _all.Clear();
        }

        private static string Key(StoredObject o, Asset asset, string picture)
        {
            StringBuilder s = new StringBuilder(asset.Name).Append(asset.Building ? "\nB" : "\nP").Append(picture).Append('\n');
            if (o.Color != null) foreach (float f in o.Color) s.Append(f.ToString("R", CultureInfo.InvariantCulture)).Append(' ');
            if (asset.Decal) s.Append(o.RenderDistance.ToString("R", CultureInfo.InvariantCulture));
            if (asset.Decal && o.Painted != null) foreach (float f in o.Painted) s.Append(' ').Append(f.ToString("R", CultureInfo.InvariantCulture));
            if (o.Glow && asset.Shine != null) s.Append("\nlit");
            if ((asset.Rolls || asset.HasPivot) && o.Form != StoredObject.AssetForm)
            {
                Vector3 times, plus;
                Shaping.Stretched(o, asset.Form, out times, out plus);
                for (int i = 0; i < 6; i++) s.Append(i == 0 ? '\n' : ' ').Append((i < 3 ? times[i] : plus[i - 3]).ToString("R", CultureInfo.InvariantCulture));
            }
            return s.ToString();
        }

        /// <summary>One side of the curve, with its points evenly along a straight line.</summary>
        private static Matrix4x4 Straight(float x)
        {
            Matrix4x4 m = new Matrix4x4();
            for (int i = 0; i < 4; i++) m.SetColumn(i, new Vector4(x, 0f, (i - 1.5f) / 1.5f * Reach, 0f));
            return m;
        }
    }
}
