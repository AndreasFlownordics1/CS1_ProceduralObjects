using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// Shows the objects of a city. What looks the same and stands close together is joined to one mesh, because the game spends most of its time
    /// on the number of things and not on their points. Everything is given to Unity once and then stays there, so a frame costs nearly nothing
    /// when nobody changes anything.
    /// </summary>
    public sealed partial class Drawing
    {
        /// <summary>The side of a square of land in which objects are joined, in meters. The game uses the same for its own.</summary>
        private const float Square = 384f;
        /// <summary>Unity 5.6 cannot count further in one mesh.</summary>
        private const int MostPoints = 65000;
        /// <summary>An object with more points than this is drawn by itself. Joining it saves little and takes long to do again.</summary>
        private const int Large = 4000;
        /// <summary>A point of a surface that faces further down than this belongs to its lower side.</summary>
        private const float Lower = -0.5f;
        /// <summary>From here on an object can be seen from everywhere.</summary>
        public const float Always = 16001f;
        /// <summary>Objects are only joined when they are seen from about as far away, in meters.</summary>
        private static readonly float[] Steps = { 500f, 1000f, 2000f, 4000f, 8000f, 16000f };

        private readonly ICatalog _catalog;
        private readonly Looks _looks;
        private readonly GameObject _root = new GameObject("CS1_ProceduralObjects");
        /// <summary>What the player has chosen hangs here, so all of it can be moved at once.</summary>
        private readonly Transform _hand = new GameObject("Hand").transform;
        private readonly Dictionary<StoredObject, Shown> _objects = new Dictionary<StoredObject, Shown>();
        private readonly Dictionary<Place, Piece> _joined = new Dictionary<Place, Piece>();
        private readonly List<Piece> _waiting = new List<Piece>();
        private readonly Dictionary<string, Shared> _meshes = new Dictionary<string, Shared>();
        private readonly Dictionary<uint, bool> _hidden = new Dictionary<uint, bool>();
        /// <summary>The objects in the hand. Some of them may not be shown.</summary>
        private readonly Dictionary<StoredObject, bool> _held = new Dictionary<StoredObject, bool>();
        /// <summary>Objects that are not shown, because they stand for something of the game that is still in the city.</summary>
        private readonly Dictionary<StoredObject, bool> _guests = new Dictionary<StoredObject, bool>();

        /// <summary>What <see cref="Watch"/> goes through each frame. The two arrays belong together.</summary>
        private Sight[] _sights = new Sight[256];
        private Renderer[] _renderers = new Renderer[256];
        private readonly Stack<int> _free = new Stack<int>();
        private int _count;

        public Drawing(ICatalog catalog, Pictures pictures)
        {
            _catalog = catalog;
            _looks = new Looks(pictures);
            _hand.parent = _root.transform;
            Far = 1f;
        }

        /// <summary>What the objects are made from.</summary>
        public ICatalog Catalog { get { return _catalog; } }
        /// <summary>All render distances are multiplied by it.</summary>
        public float Far { get; set; }
        /// <summary>What is taken in the hand from now on is not joined with others, so each object can be moved by itself in no time.</summary>
        public bool Loose { get; set; }
        public int Shows { get { return _objects.Count; } }
        public int Meshes { get { return _count - _free.Count; } }
        public int Looks { get { return _looks.Count; } }
        /// <summary>The objects that cannot be shown although their asset is here, and why. For the log.</summary>
        public readonly List<string> Problems = new List<string>();

        // What there is to see

        /// <summary>Takes an object in. It can be seen after the next <see cref="Build"/>.</summary>
        /// <returns>False when its asset is not here, or when there is something wrong with it.</returns>
        public bool Add(StoredObject o)
        {
            Shown shown;
            bool joins;
            try
            {
                Asset asset = _catalog.Find(o.Asset, o.Kind == StoredObject.Building);
                if (asset == null) return false;
                if (!Sound(o.Position, 3) || !Sound(o.Rotation, 4)) return Refuse(o, "it stands nowhere");
                if ((o.Form != StoredObject.AssetForm || o.Flipped) && asset.NeededForm == null) return Refuse(o, "its asset keeps its shape to itself");
                shown = new Shown { Object = o, Asset = asset, Held = _held.ContainsKey(o), At = o.Position, Turned = o.Rotation };
                joins = Joins(shown);
                shown.Look = _drafted && o == _written ? _looks.Draft(o, asset) : _looks.Of(o, asset);
            }
            catch (Exception e) { return Refuse(o, e.GetType().Name + ": " + e.Message); }
            _objects.Add(o, shown);
            shown.Ride = RideOf(o);
            bool guest = _guests.ContainsKey(o), carried = !guest && CanCarry(shown);
            if (joins && !guest && !carried && !(shown.Held && Loose)) Join(shown);
            else Wait(shown.Piece = new Piece { Alone = true, Held = shown.Held, Guest = guest, Ride = shown.Ride }, shown);
            Enlist(shown, carried);
            return true;
        }

        /// <summary>
        /// Takes an object in without showing it, because the game shows what it stands for. Everything else can be asked about it. It is shown
        /// from <see cref="Reveal"/> on.
        /// </summary>
        public bool AddGuest(StoredObject o)
        {
            _guests[o] = true;
            if (Add(o)) return true;
            _guests.Remove(o);
            return false;
        }

        public void Reveal(StoredObject o) { if (_guests.Remove(o)) Change(o); }

        private bool Refuse(StoredObject o, string why)
        {
            Problems.Add("Object " + o.Id + ", " + o.Asset + ": " + why);
            return false;
        }

        private static bool Sound(float[] numbers, int count)
        {
            if (numbers == null || numbers.Length != count) return false;
            foreach (float f in numbers) if (float.IsNaN(f) || float.IsInfinity(f)) return false;
            return true;
        }

        /// <summary>The shape of an object, or null when it cannot be made. One bad object must not take the others with it.</summary>
        private Form Safe(Shown s)
        {
            try { return Shape(s); }
            catch (Exception e)
            {
                Refuse(s.Object, e.GetType().Name + ": " + e.Message);
                return null;
            }
        }

        /// <summary>Whether an object looks the same in a mesh with others.</summary>
        private static bool Joins(Shown s)
        {
            if (s.Asset.Way == Way.Alone || s.Asset.Form == null || s.Asset.Form.Points.Length > Large) return false;
            if (s.Asset.Way != Way.Surface) return true;
            StoredObject o = s.Object;
            if (o.Color != null && o.Color[3] < 1f) return false;
            // The road shader has another picture for the lower side, and takes it by how a point faces on the object itself. In a mesh with
            // others that is how it faces in the world. The two are only different for surfaces that are tipped over.
            Quaternion turn = Turn(o);
            if ((turn * Vector3.up).y > 0.9999f) return true;
            foreach (Vector3 n in Shape(s).Normals) if (n.y >= Lower != (turn * new Vector3(-n.x, n.y, -n.z)).y >= Lower) return false;
            return true;
        }

        private void Join(Shown shown)
        {
            StoredObject o = shown.Object;
            // In the hand everything can be seen from everywhere, at any time.
            Place place = new Place(shown.Look, o, shown.Held ? -1 : Step(o.RenderDistance), shown.Ride);
            Piece piece;
            if (!_joined.TryGetValue(place, out piece)) _joined[place] = piece = new Piece { Place = place, Held = shown.Held, Ride = shown.Ride };
            Wait(shown.Piece = piece, shown);
        }

        private void Wait(Piece piece, Shown shown)
        {
            piece.Objects.Add(shown);
            _looks.Use(shown.Look);
            Wait(piece);
        }

        private void Wait(Piece piece)
        {
            if (piece.Waiting) return;
            piece.Waiting = true;
            _waiting.Add(piece);
        }

        /// <summary>Takes an object away after the next <see cref="Build"/>.</summary>
        public void Remove(StoredObject o)
        {
            _guests.Remove(o);
            Take(o);
            EndRide(o);
        }

        private void EndRide(StoredObject o)
        {
            Ride ride;
            if (_rides.TryGetValue(o, out ride)) End(ride);
        }

        private void Take(StoredObject o)
        {
            Shown shown;
            if (!_objects.TryGetValue(o, out shown)) return;
            _objects.Remove(o);
            Dismiss(shown);
            shown.Piece.Objects.Remove(shown);
            Wait(shown.Piece);
            shown.Piece.Left.Add(shown.Look);
        }

        /// <summary>Has to be told when something in an object is different. It can be seen after the next <see cref="Build"/>.</summary>
        public void Change(StoredObject o)
        {
            Take(o);
            if (!Add(o)) EndRide(o);
        }

        /// <summary>
        /// The same when an object only stands in another place, is turned another way, or moves by itself in another way. In the hand, what is
        /// shown by itself can be seen there at once.
        /// </summary>
        public void Move(StoredObject o)
        {
            Shown s;
            if (!_objects.TryGetValue(o, out s) || s.Ride != RideOf(o)) { Change(o); return; }
            if (ReferenceEquals(s.At, o.Position) && ReferenceEquals(s.Turned, o.Rotation)) return;
            if (!s.Held || !s.Piece.Alone || !Sound(o.Position, 3) || !Sound(o.Rotation, 4)) { Change(o); return; }
            s.At = o.Position;
            s.Turned = o.Rotation;
            foreach (int i in s.Piece.Sights)
            {
                Transform t = _renderers[i].transform;
                t.localPosition = s.Ride == null ? Where(s) : Where(s) - s.Ride.Origin;
                t.localRotation = Turn(o);
            }
            Reshape(s);
            Sail(s.Piece.Boat);
        }

        /// <summary>
        /// Takes objects in the hand, and puts down what was there before. They leave the meshes they share with others, so they can be changed
        /// without making those again each time.
        /// </summary>
        public void Hold(IEnumerable<StoredObject> objects)
        {
            Carry(Vector3.zero, Quaternion.identity);
            List<StoredObject> down = new List<StoredObject>(_held.Keys);
            _held.Clear();
            foreach (StoredObject o in objects) _held[o] = true;
            foreach (StoredObject o in down) if (!_held.ContainsKey(o)) Again(o);
            foreach (StoredObject o in _held.Keys)
            {
                Shown s;
                if (_objects.TryGetValue(o, out s) && !s.Held) Change(o);
            }
        }

        private void Again(StoredObject o) { if (_objects.ContainsKey(o)) Change(o); }

        /// <summary>
        /// Shows everything in the hand moved and turned, counted from where it was built. That takes no time, however much it is. The objects have
        /// to be told first where they are now. When they are let go, they have to be changed and this set back to nothing.
        /// </summary>
        public void Carry(Vector3 move, Quaternion turn)
        {
            _hand.localPosition = move;
            _hand.localRotation = turn;
            foreach (Shown s in _carried) Reshape(s);
            Sail();
        }

        /// <summary>Makes the meshes that are waiting.</summary>
        /// <param name="milliseconds">How long it may take. At least one is made each time.</param>
        /// <returns>False when some are left for the next time.</returns>
        public bool Build(float milliseconds)
        {
            if (_regroup.Count > 0) Regroup();
            if (_waiting.Count == 0) { Sweep(); return true; }
            System.Diagnostics.Stopwatch time = System.Diagnostics.Stopwatch.StartNew();
            while (_waiting.Count > 0)
            {
                Piece piece = _waiting[_waiting.Count - 1];
                _waiting.RemoveAt(_waiting.Count - 1);
                Build(piece);
                if (time.Elapsed.TotalMilliseconds > milliseconds) break;
            }
            if (_waiting.Count > 0) return false;
            Sweep();
            return true;
        }

        /// <summary>Makes the meshes in the hand at once. They have to be where the objects are now before they can be carried away from there.</summary>
        public void BuildHand()
        {
            if (_regroup.Count > 0) Regroup();
            foreach (Piece p in _waiting) if (p.Held) Build(p);
            _waiting.RemoveAll(delegate(Piece p) { return !p.Waiting; });
        }

        private void Build(Piece piece)
        {
            piece.Waiting = false;
            Clear(piece);
            if (piece.Objects.Count == 0) { if (!piece.Alone) _joined.Remove(piece.Place); }
            else if (!piece.Alone) Make(piece);
            else if (!piece.Guest) MakeAlone(piece, piece.Objects[0]);
            foreach (Look look in piece.Left) _looks.Leave(look);
            piece.Left.Clear();
        }

        public void Hide(uint layer, bool hidden)
        {
            if (hidden) _hidden[layer] = true; else _hidden.Remove(layer);
            foreach (Shown s in _objects.Values)
                if (s.Object.Layer == layer && !s.Held) foreach (int i in s.Piece.Sights) _sights[i].Hidden = hidden;
        }

        /// <summary>Has to be called each frame too. It lets signs and lamps shine as those of the game do.</summary>
        /// <param name="day">How light it is, from 0 at night to 1 by day.</param>
        /// <param name="seconds">What the game's clock shows.</param>
        public void Light(float day, float seconds) { _looks.Light(day, seconds); }

        /// <summary>Has to be called each frame. It turns on what can be seen from here at this time of the day.</summary>
        public void Watch(Vector3 from, bool night)
        {
            WatchGround();
            WatchWater();
            float far = Far * Far;
            for (int i = 0; i < _count; i++)
            {
                Sight s = _sights[i];
                bool see = s.Used && !s.Hidden && (s.When == 0 || s.When == 1 == night);
                if (see && s.Limit < float.MaxValue)
                {
                    float x = Math.Max(Math.Abs(from.x - s.Middle.x) - s.Reach.x, 0f), y = Math.Max(Math.Abs(from.y - s.Middle.y) - s.Reach.y, 0f), z = Math.Max(Math.Abs(from.z - s.Middle.z) - s.Reach.z, 0f);
                    see = x * x + y * y + z * z <= s.Limit * far;
                }
                if (see && s.Ride != null) for (Ride r = s.Ride; r != null; r = r.In) r.Seen = true;
                if (see == s.On) continue;
                _sights[i].On = see;
                if (s.Used) _renderers[i].enabled = see;
            }
        }

        public void Close()
        {
            foreach (Shown s in _objects.Values) Clear(s.Piece);
            _looks.Close();
            Away.With(_root);
        }

        // Meshes

        private void Clear(Piece piece)
        {
            foreach (int i in piece.Sights)
            {
                Away.With(_renderers[i].gameObject);
                _renderers[i] = null;
                _sights[i] = new Sight();
                _free.Push(i);
            }
            piece.Sights.Clear();
            if (piece.Boat != null) _boats.Remove(piece.Boat);
            piece.Boat = null;
            foreach (Mesh m in piece.Meshes) Away.With(m);
            piece.Meshes.Clear();
            if (piece.Shared == null) return;
            if (--piece.Shared.Users == 0)
            {
                _meshes.Remove(piece.Shared.Key);
                Away.With(piece.Shared.Mesh);
            }
            piece.Shared = null;
        }

        /// <summary>Many objects as one mesh, or as a few when they have too many points.</summary>
        private void Make(Piece piece)
        {
            bool surface = piece.Objects[0].Asset.Way == Way.Surface;
            Vector3 middle = piece.Place.Middle;
            Joint joint = new Joint();
            float limit = 0f;
            foreach (Shown s in piece.Objects)
            {
                Form f = Here(s);
                if (f == null) continue;
                Remember(s);
                if (joint.Points.Count + f.Points.Length > MostPoints) limit = Finish(piece, joint, middle, limit);
                joint.Add(f, Turn(s.Object), Position(s.Object) - middle, surface);
                limit = Math.Max(limit, s.Object.RenderDistance);
            }
            Finish(piece, joint, middle, limit);
        }

        private float Finish(Piece piece, Joint joint, Vector3 middle, float limit)
        {
            Mesh mesh = joint.Take();
            if (mesh == null) return 0f;
            piece.Meshes.Add(mesh);
            Bounds box = mesh.bounds;
            Show(piece, piece.Objects[0], mesh, middle, Quaternion.identity, middle + box.center, box.extents, limit);
            return 0f;
        }

        private void MakeAlone(Piece piece, Shown s)
        {
            StoredObject o = s.Object;
            Mesh sloping = Sloping(piece, s), mesh = sloping ?? s.Asset.Mesh;
            // The asset's own mesh is used when it is the same.
            if (sloping != null) { }
            else if (mesh == null || o.Flipped || o.Form != StoredObject.AssetForm || s.Asset.Bent || s.Asset.Raised > 0f)
            {
                if (s.Asset.Form != null)
                {
                    string key = Key(s);
                    Shared shared;
                    if (!_meshes.TryGetValue(key, out shared))
                    {
                        Form f = Safe(s);
                        if (f == null) return;
                        _meshes[key] = shared = new Shared { Key = key, Mesh = Own(s, f, true) };
                    }
                    shared.Users++;
                    piece.Shared = shared;
                    mesh = shared.Mesh;
                }
            }
            Show(piece, s, mesh, Where(s), Turn(o), Position(o), Vector3.zero, o.RenderDistance);
        }

        /// <summary>Where the mesh of something belongs that is shown by itself.</summary>
        private static Vector3 Where(Shown s) { return Position(s.Object) - Turn(s.Object) * new Vector3(0f, s.Asset.Raised, 0f); }

        /// <summary>The points of its mesh, for the points of its shape.</summary>
        private static Vector3[] Raise(Asset asset, Vector3[] points)
        {
            float by = asset.Raised;
            if (by == 0f) return points;
            Vector3[] all = new Vector3[points.Length];
            for (int i = 0; i < all.Length; i++) all[i] = new Vector3(points[i].x, points[i].y + by, points[i].z);
            return all;
        }

        private static Form Shape(Shown s)
        {
            Form of = Shaping.Of(s.Object, s.Asset.Form, s.Asset.Known, !s.Asset.Bent);
            return of ?? Refit.To(s.Asset.Form, Shaping.Points(s.Object));
        }

        /// <param name="closed">Nobody changes it any more, so Unity does not have to keep a copy of it.</param>
        private static Mesh Own(Shown s, Form f, bool closed)
        {
            if (s.Asset.Way == Way.Surface)
            {
                Joint one = new Joint();
                one.Add(f, Quaternion.identity, Vector3.zero, true);
                return one.Take() ?? new Mesh();
            }
            // Nothing can be changed in a copy of a mesh that Unity does not tell.
            bool whole = s.Asset.Known != null || s.Asset.IsClosed;
            Mesh m = whole ? new Mesh() : UnityEngine.Object.Instantiate(s.Asset.Mesh);
            m.name = s.Asset.Name;
            m.triangles = new int[0];
            m.vertices = Raise(s.Asset, f.Points);
            m.normals = f.Normals;
            if (whole) m.tangents = f.Tangents;
            // The picture on a foundation goes along when that is made longer.
            if (whole || f.Picture != s.Asset.Form.Picture) m.uv = f.Picture;
            // The colors of the points say which parts of a wind turbine turn, and where the water of a fountain runs.
            if (whole && f.Colors != null) m.colors32 = f.Colors;
            m.subMeshCount = 1;
            m.triangles = f.Triangles;
            m.RecalculateBounds();
            if (s.Asset.Bent)
            {
                Bounds seen = new Bounds(Bend.Point(f.Points[0]), Vector3.zero);
                foreach (Vector3 p in f.Points) seen.Encapsulate(Bend.Point(p));
                m.bounds = seen;
            }
            if (closed) m.UploadMeshData(true); else m.MarkDynamic();
            return m;
        }

        /// <summary>The same for all objects that can have the same mesh.</summary>
        private static string Key(Shown s)
        {
            StoredObject o = s.Object;
            ulong sum = 14695981039346656037UL;
            if (o.Form != StoredObject.AssetForm && o.Points != null) foreach (float f in o.Points) sum = (sum ^ (uint)f.GetHashCode()) * 1099511628211UL + (sum >> 31);
            return s.Asset.Name + (s.Asset.Building ? " B " : " P ") + sum.ToString("x") + " " + o.Form + " " + o.Scale + " " + o.Flipped + " " + o.Smoothing + (s.Asset.Known != null ? " " + o.Tiling + " " + o.FixedPicture : "");
        }

        private void Show(Piece piece, Shown s, Mesh mesh, Vector3 position, Quaternion rotation, Vector3 middle, Vector3 reach, float limit)
        {
            GameObject g = new GameObject(s.Asset.Name);
            Ride ride = piece.Ride;
            g.transform.parent = ride != null ? In(ride, piece.Held) : piece.Held ? _hand : _root.transform;
            g.transform.localPosition = ride == null ? position : position - ride.Origin;
            g.transform.localRotation = rotation;
            if (ride != null) Cover(ride, ref middle, ref reach);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = s.Look.Material;
            r.shadowCastingMode = s.Object.NoShadow ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            // Mods that smooth edges over several pictures need to know how things move. The city itself only moves with the camera.
            r.motionVectorGenerationMode = ride == null ? MotionVectorGenerationMode.Camera : MotionVectorGenerationMode.Object;
            Tell(piece, s, r);
            r.enabled = false;
            int i = _free.Count > 0 ? _free.Pop() : _count++;
            if (i == _sights.Length)
            {
                Array.Resize(ref _sights, i * 2);
                Array.Resize(ref _renderers, i * 2);
            }
            _sights[i] = piece.Held ? new Sight { Used = true, Limit = float.MaxValue, Ride = ride } :
                new Sight { Used = true, Ride = ride, Middle = middle, Reach = reach, Limit = limit >= Always ? float.MaxValue : limit * limit, When = s.Object.Visibility, Hidden = _hidden.ContainsKey(s.Object.Layer) };
            _renderers[i] = r;
            piece.Sights.Add(i);
        }

        private static Vector3 Position(StoredObject o) { return new Vector3(o.Position[0], o.Position[1], o.Position[2]); }
        private static Quaternion Turn(StoredObject o) { return new Quaternion(o.Rotation[0], o.Rotation[1], o.Rotation[2], o.Rotation[3]); }

        private static int Step(float distance)
        {
            for (int i = 0; i < Steps.Length; i++) if (distance <= Steps[i]) return i;
            return Steps.Length;
        }

        /// <summary>One object and what shows it.</summary>
        private sealed class Shown
        {
            public StoredObject Object;
            public Asset Asset;
            public Look Look;
            public Piece Piece;
            public bool Held;
            /// <summary>Its shape, while the player points at things. Otherwise null.</summary>
            public Form Form;
            /// <summary>The same with the places of its picture, while the player writes on it. Otherwise null.</summary>
            public Form Paper;
            /// <summary>How many meters its whole picture covers, across and up. Nothing when nobody has asked.</summary>
            public Vector2 Meters;
            /// <summary>The middle of its shape on the map and how far it reaches from there. Nothing when it has not been looked at.</summary>
            public Vector3 Middle;
            public float Reach;
            /// <summary>The box around it in its own directions, when it has been measured.</summary>
            public Bounds Box;
            public bool Measured;
            /// <summary>The place and turn it was built with.</summary>
            public float[] At, Turned;
            /// <summary>Its number among those that the ground shapes, counted from 1, and how high the ground was when it was built. 0 and null for all others.</summary>
            public int Sloping;
            public float[] Heights;
            /// <summary>For something in the hand: its shape on flat ground, and the place and turn it was shaped for last.</summary>
            public Form Straight;
            public float[] Stood, Faced;
            /// <summary>What it moves with, or null.</summary>
            public Ride Ride;
        }

        /// <summary>One or a few meshes that show the same objects.</summary>
        private sealed class Piece
        {
            public Place Place;
            public bool Alone, Waiting, Held, Guest;
            public readonly List<Shown> Objects = new List<Shown>();
            public readonly List<Mesh> Meshes = new List<Mesh>();
            /// <summary>Its places in the two arrays.</summary>
            public readonly List<int> Sights = new List<int>();
            public Shared Shared;
            public Ride Ride;
            public Boat Boat;
            /// <summary>The looks of objects that have been taken away.</summary>
            public readonly List<Look> Left = new List<Look>();
        }

        private sealed class Shared { public string Key; public Mesh Mesh; public int Users; }

        /// <summary>From where a mesh can be seen, and when.</summary>
        private struct Sight
        {
            public Vector3 Middle, Reach;
            /// <summary>The distance, multiplied by itself.</summary>
            public float Limit;
            /// <summary>0 always, 1 at night, 2 by day.</summary>
            public int When;
            public bool Used, Hidden, On;
            public Ride Ride;
        }

        /// <summary>What objects need to have in common to be one mesh.</summary>
        private struct Place : IEquatable<Place>
        {
            private readonly Look _look;
            private readonly int _x, _z, _step, _when;
            private readonly uint _layer;
            private readonly bool _noShadow;
            private readonly Ride _ride;

            public Place(Look look, StoredObject o, int step, Ride ride)
            {
                _look = look;
                _ride = ride;
                _x = (int)Math.Floor(o.Position[0] / Square);
                _z = (int)Math.Floor(o.Position[2] / Square);
                _step = step;
                _when = o.Visibility;
                _layer = o.Layer;
                _noShadow = o.NoShadow;
            }

            public Vector3 Middle { get { return new Vector3((_x + 0.5f) * Square, 0f, (_z + 0.5f) * Square); } }

            public bool Equals(Place p) { return _look == p._look && _x == p._x && _z == p._z && _step == p._step && _when == p._when && _layer == p._layer && _noShadow == p._noShadow && _ride == p._ride; }
            public override bool Equals(object other) { return other is Place && Equals((Place)other); }
            public override int GetHashCode() { return ((((_look.GetHashCode() * 397 ^ _x) * 397 ^ _z) * 397 ^ _step) * 397 ^ (int)_layer) * 397 ^ _when * 2 + (_noShadow ? 1 : 0); }
        }
    }
}
