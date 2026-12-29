using System;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>How an object gets on the screen. It depends on what the shader of its asset asks for.</summary>
    public enum Way
    {
        /// <summary>Many of them can be one mesh.</summary>
        Joined,
        /// <summary>The same, but its shader is made for roads and moves the points along a curve.</summary>
        Surface,
        /// <summary>The shader asks where a point lies on the object itself, so every object is drawn by itself.</summary>
        Alone
    }

    /// <summary>Finds the props and buildings that objects are made from.</summary>
    public interface ICatalog
    {
        /// <summary>Null when it is not there.</summary>
        Asset Find(string name, bool building);
    }

    /// <summary>A prop or a building of the game, or one of our own two shapes.</summary>
    public sealed class Asset
    {
        /// <summary>What a surface is called. The name of its mesh is the only thing that tells it from other props.</summary>
        private const string Bridge = "ploppableasphalt-prop", Cliff = "ploppablecliffgrass", Gravel = "ploppablegravel";
        private const string Prop = "Custom/Props/Prop/Default", Fence = "Custom/Props/Prop/Fence", Boat = "Custom/Props/Prop/Floating";
        private const string House = "Custom/Buildings/Building/Default", Cliffs = "Custom/Buildings/Building/Fence", Ship = "Custom/Buildings/Building/Floating";
        /// <summary>The shaders that pull the foundation of a house down to the ground.</summary>
        private static readonly string[] Founded = { House, "Custom/Buildings/Building/AnimUV", "Custom/Buildings/Building/Basement", "Custom/Buildings/Building/WindTurbine", "Custom/Buildings/Building/Construction" };
        private const string Turning = "Custom/Props/Prop/Rotating", Waving = "Custom/Props/Prop/Flag", Swinging = "Custom/Props/Prop/TrafficLight", Mill = "Custom/Buildings/Building/WindTurbine";
        private const string BridgeShader = "Custom/Net/RoadBridge", CliffShader = "Custom/Net/Road", GravelShader = "Custom/Net/TrainBridge";

        public readonly string Name;
        public readonly bool Building, Decal;
        public readonly Way Way;
        /// <summary>One of the three kinds of surface. The city has stored their points as they are before the shader moves them.</summary>
        public readonly bool Bent;
        /// <summary>A surface that the grass of the ground shows through. The game does not leave holes in it.</summary>
        public readonly bool Grown;
        /// <summary>The game shows it on the water, however deep that is.</summary>
        public readonly bool Floats;
        /// <summary>The game shows each of its points as high above the ground below that point. So a fence goes up and down with a hill.</summary>
        public readonly bool Follows;
        /// <summary>How much higher the mesh of a cliff lies than its shape, in meters. Its place is as much lower.</summary>
        private const float High = 500f;
        private readonly bool _founded, _raised;
        /// <summary>Some of it turns, waves or swings, around places that are written in its material.</summary>
        public readonly bool Rolls;
        /// <summary>
        /// Part of it goes round as far as somebody tells it: the wings of a wind turbine, or the drum that collects garbage from the sea.
        /// </summary>
        public readonly bool Spins;
        /// <summary>Part of a building turns around a place that is written in its material.</summary>
        public readonly bool HasPivot;
        /// <summary>When its lit parts shine. Null for everything that is no prop of the game, because nobody has said which parts those are.</summary>
        public Shine Shine;
        /// <summary>What only the game itself can put in a material for it. Null for most.</summary>
        public Action<Material> Finish;
        /// <summary>The cube or the square, or null.</summary>
        public readonly string Known;
        /// <summary>It belongs to the game, so it is never changed. Null for the cube and the square.</summary>
        public readonly Mesh Mesh;
        /// <summary>Nor is this, unless it is ours.</summary>
        public readonly Material Material;
        /// <summary>The size of its own picture. Texts and fields are placed by it.</summary>
        public readonly int PictureWidth, PictureHeight;

        private readonly bool _ours;
        private Form _form;
        private bool _unknown;

        /// <param name="shader">Finds one of the game's shaders by its name.</param>
        /// <param name="asProp">Draw it as a prop, whatever its own shader is. For something made from a vehicle.</param>
        public Asset(string name, bool building, bool decal, Mesh mesh, Material material, Func<string, Shader> shader, bool asProp)
        {
            Name = name;
            Building = building;
            Decal = decal;
            Mesh = mesh;
            Material = material;
            string kind = mesh.name, wanted = material.shader.name;
            Bent = !building && !asProp && IsSurface(kind);
            Floats = wanted == Boat || wanted == Ship;
            Follows = wanted == Fence || wanted == Cliffs;
            _founded = building && Array.IndexOf(Founded, wanted) >= 0;
            Rolls = !asProp && (wanted == Turning || wanted == Waving || wanted == Swinging);
            Spins = wanted == Mill || wanted == Ship && material.GetVector("_WindAnimationB").y != 0f;
            HasPivot = Spins;
            // A surface needs one of the road shaders. The mod Ploppable Asphalt gives it that, but only some time after the city is loaded.
            Grown = Bent && kind == Cliff;
            if (Bent) wanted = kind == Bridge ? BridgeShader : kind == Cliff ? CliffShader : GravelShader;
            else wanted = asProp ? Prop : Instead(wanted);
            if (wanted != material.shader.name)
            {
                Shader other = shader(wanted);
                if (other != null) Material = Changed(material, other, Bent); else wanted = material.shader.name;
                _raised = other != null && wanted == House;
                if (_raised && Material.HasProperty("_FloorParams")) Material.SetVector("_FloorParams", Material.GetVector("_FloorParams") + new Vector4(High, High, 0f, High));
            }
            _ours = Material != material;
            Way = building || decal ? Way.Alone : wanted == Prop ? Way.Joined : wanted == BridgeShader ? Way.Surface : Way.Alone;
            Texture picture = Material.mainTexture;
            PictureWidth = picture != null ? picture.width : 64;
            PictureHeight = picture != null ? picture.height : 64;
        }

        /// <summary>
        /// The shader that shows a thing as the game does, wherever it is put. A fence and a cliff ask for the height of the ground, and without
        /// that they are nowhere to be seen. Ours get their shape from <see cref="Slope"/>.
        /// </summary>
        private static string Instead(string shader) { return shader == Fence ? Prop : shader == Cliffs ? House : shader; }

        /// <summary>
        /// The shader for houses shows the city's concrete wherever a point of the mesh is lower than its place, and on a slope a cliff is that
        /// above the ground too. So the mesh of one lies this much higher and its place this much lower. In meters, and 0 for everything else.
        /// </summary>
        public float Raised { get { return _raised && Form != null ? High : 0f; } }

        /// <param name="mesh">The name of the mesh of a prop.</param>
        public static bool IsSurface(string mesh) { return mesh == Bridge || mesh == Cliff || mesh == Gravel; }

        /// <summary>The cube or the square.</summary>
        public Asset(string known, Material material)
        {
            Name = Known = known;
            Material = material;
            _ours = true;
            _form = Shapes.Make(known);
            Way = Way.Joined;
            // The old mod had a picture of this size on them.
            PictureWidth = PictureHeight = 1024;
        }

        private static Material Changed(Material from, Shader shader, bool surface)
        {
            Material m = new Material(from) { shader = shader, name = from.name };
            if (surface && from.HasProperty("_ACIMap")) m.SetTexture("_APRMap", from.GetTexture("_ACIMap"));
            return m;
        }

        /// <summary>Whether Unity does not tell its shape. That goes for most of the game's own props.</summary>
        public bool IsClosed { get { return Known == null && !Mesh.isReadable; } }

        /// <summary>The shape as plain numbers, or null when nobody can tell them.</summary>
        public Form Form
        {
            get
            {
                if (_form != null || _unknown) return _form;
                Form f = IsClosed ? FromFile() : FromUnity();
                if (f == null) return null;
                int n = f.Points.Length;
                if (f.Normals.Length != n) f.Normals = Shaping.Even(f.Points, f.Triangles);
                if (f.Tangents.Length != n) f.Tangents = new Vector4[n];
                if (f.Picture.Length != n) f.Picture = new Vector2[n];
                return _form = f;
            }
        }

        private Form FromUnity()
        {
            Color32[] colors = Mesh.colors32;
            return new Form { Points = Mesh.vertices, Normals = Mesh.normals, Tangents = Mesh.tangents, Picture = Mesh.uv, Triangles = Mesh.triangles, Colors = colors.Length > 0 ? colors : null };
        }

        /// <summary>It is asked for again as long as the game's files have not been looked through.</summary>
        private Form FromFile()
        {
            GameShapes game = GameShapes.Running;
            if (game == null || !game.Wait(false)) return null;
            Form f = game.Of(Mesh.name, Mesh.vertexCount, Mesh.bounds);
            _unknown = f == null;
            return f;
        }

        /// <summary>The same for something that cannot be shown without it. It waits until it is known, also when that takes long.</summary>
        internal Form NeededForm
        {
            get
            {
                if (_form == null && IsClosed && GameShapes.Running != null) GameShapes.Running.Wait(true);
                return Form;
            }
        }

        private bool? _glows;
        /// <summary>What is weaker than this in the second picture comes from the way it is packed.</summary>
        private const byte Lit = 8;

        /// <summary>Whether some of it shines in the game. The blue of its second picture says so.</summary>
        public bool Glows
        {
            get
            {
                if (_glows == null)
                {
                    Texture more = Shine != null && Material.HasProperty("_ACIMap") ? Material.GetTexture("_ACIMap") : null;
                    _glows = more != null && Array.Exists(Pictures.Read(more, 256, 256, true).Colors, delegate(Color32 c) { return c.b >= Lit; });
                }
                return _glows.Value;
            }
        }

        private bool? _slopes;

        /// <summary>Whether the ground shapes it in the game: all of it, or only the foundation of a house.</summary>
        public bool Slopes { get { return Follows || (_slopes ?? (_slopes = _founded && Form != null && Array.Exists(Form.Points, Slope.IsFoot))).Value; } }

        private int? _edges;

        /// <summary>How soft its edges are, as one of the numbers in <see cref="Shaping"/>. For something whose shape has been changed.</summary>
        public int Edges { get { return (_edges ?? (_edges = Known != null || Form == null ? Shaping.Usual : Shaping.Closest(Form))).Value; } }

        private System.Collections.Generic.List<int[]> _tied;

        /// <summary>The points that go along with another one when that is pulled. The first one of each leads the others. Null when it says nothing.</summary>
        public System.Collections.Generic.List<int[]> Tied
        {
            get
            {
                if (_tied == null) _tied = Decal && Form != null ? Upright(Form.Points) : Material == null ? new System.Collections.Generic.List<int[]>() : Ties.Read(Material.name);
                return _tied.Count == 0 ? null : _tied;
            }
        }

        /// <summary>A painting is a box around the ground. The points that lie over each other are one corner of it, also when they are a hair apart.</summary>
        private static System.Collections.Generic.List<int[]> Upright(Vector3[] points)
        {
            System.Collections.Generic.List<int[]> all = new System.Collections.Generic.List<int[]>();
            bool[] had = new bool[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                if (had[i]) continue;
                System.Collections.Generic.List<int> over = new System.Collections.Generic.List<int> { i };
                for (int k = i + 1; k < points.Length; k++)
                {
                    if (had[k] || Math.Abs(points[k].x - points[i].x) > 0.001f || Math.Abs(points[k].z - points[i].z) > 0.001f) continue;
                    had[k] = true;
                    over.Add(k);
                }
                if (over.Count > 1) all.Add(over.ToArray());
            }
            return all;
        }

        private bool[] _real;
        private bool _looked;

        /// <summary>Which of its points can be seen, or null when all of them can.</summary>
        public bool[] Real
        {
            get
            {
                if (_looked || Form == null) return _real;
                _looked = true;
                return _real = _form.Real();
            }
        }

        private Vector3? _stem;

        /// <summary>
        /// The place in its box that it was made to stand with, as a part of the way across in each direction. A lamp is turned around its post
        /// and not around the middle of its arm, and the foundation below it stays in the ground. A boat lies in the water as deep as before when
        /// it is made larger, however little of it is over the water.
        /// </summary>
        public Vector3 Stem
        {
            get
            {
                if (_stem.HasValue) return _stem.Value;
                Bounds own = Sizing.Own(this);
                Vector3 stem = new Vector3(0.5f, 0f, 0.5f);
                for (int i = 0; i < 3; i++)
                {
                    if (own.size[i] < Sizing.Thinnest) continue;
                    float at = -own.min[i] / own.size[i];
                    // Some hang beside or over their place, and of others nearly everything is below the ground.
                    if (at >= 0f && at <= (i == 1 && !Floats ? 0.5f : 1f)) stem[i] = at;
                }
                _stem = stem;
                return stem;
            }
        }

        /// <summary>
        /// The game does not store how large a picture a decal from the Workshop paints. Large ones say it with colors that they have no other use
        /// for, in meters, and this first color tells so. There are mods that put it in the material when a city opens, but nobody has to have them.
        /// </summary>
        private const float SignRed = 12f, SignGreen = 34f, SignBlue = 56f;

        /// <summary>
        /// Whether decals are painted on it. The game marks the ground, the water and all that has one of its road shaders in the picture, and only
        /// paints there. Props and buildings are not marked.
        /// </summary>
        public bool TakesPaint { get { return Material.shader.name.StartsWith("Custom/Net/", StringComparison.Ordinal); } }

        /// <summary>How large the picture of a decal is that lies around its place, and how far up and down it paints. In meters.</summary>
        public Vector3 PaintSize { get { return Told("_ColorV1", "_DecalSize"); } }

        /// <summary>How often the picture is repeated over that size.</summary>
        public Vector3 PaintTimes { get { return Told("_ColorV2", "_DecalTiling"); } }

        private Vector3 Told(string color, string number)
        {
            if (Material.HasProperty("_ColorV0"))
            {
                Color sign = Material.GetColor("_ColorV0") * 255f, c = Material.GetColor(color) * 255f;
                if (Mathf.Abs(sign.r - SignRed) < 0.5f && Mathf.Abs(sign.g - SignGreen) < 0.5f && Mathf.Abs(sign.b - SignBlue) < 0.5f) return new Vector3(c.r, c.g, c.b);
            }
            return Material.GetVector(number);
        }

        /// <summary>Lets go of the numbers. They are read again when they are needed.</summary>
        public void Forget() { if (Known == null) _form = null; }

        /// <summary>Takes away what was made for it.</summary>
        public void Close() { if (_ours) Away.With(Material); }
    }
}
