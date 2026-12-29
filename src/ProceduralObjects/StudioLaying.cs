using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>What something is laid on.</summary>
    public enum Against { Nothing, Below, Above, Behind }

    /// <summary>Shapes what is chosen after the ground below it, a roof above it, or a wall behind it.</summary>
    public sealed partial class Studio
    {
        /// <summary>It stands on the step it was made in, so the sliders can go on with it for as long as nothing else has happened.</summary>
        public sealed class Laid
        {
            public Against On;
            /// <summary>How much of the way it goes, and how much of its thickness is left. Both from 0 to 1.</summary>
            public float Much = 1f, Thick = 1f;
            /// <summary>How far before what stops it, in meters.</summary>
            public float Gap { get { return Own ?? Usual; } set { if (value == Usual) Own = null; else Own = value; } }
            /// <summary>The gap that the player has chosen, or null. Then each thing has the one that suits it.</summary>
            internal float? Own;
            internal bool OnRoofs;
            internal StoredObject[] Of;
            internal Dictionary<StoredObject, LaidPart> Parts;
            /// <summary>How thick it is. A sheet without any thickness cannot be made thinner.</summary>
            public float Meters { get; internal set; }
            /// <summary>How many corners the one with the fewest has.</summary>
            public int Corners { get; internal set; }
            /// <summary>How far what it lies on comes through it between the corners, in meters.</summary>
            public float Through
            {
                get
                {
                    float most = 0f;
                    foreach (KeyValuePair<Laying, float[]> one in Spots) most = Math.Max(most, one.Key.Through(one.Value, BeforeIt, Much, Thick, GapOf(one.Key)));
                    return most;
                }
            }
            internal List<KeyValuePair<Laying, float[]>> Spots;
            internal float Usual;
            internal Laid Copy() { return (Laid)MemberwiseClone(); }
            internal float GapOf(Laying one) { return Own ?? GapFor(one); }
            internal static float GapFor(Laying one) { return one.IsOpen ? SheetGap : 0f; }
        }

        /// <summary>One object of what is laid down together. A group is one thing.</summary>
        internal sealed class LaidPart
        {
            public Laying With;
            public int Number;
            public Vector3 Middle;
            public Asset Asset;
            /// <summary>All points as they were stored, and the corner that each belongs to. Null when the game keeps the shape to itself.</summary>
            public Vector3[] Stored;
            public int[] CornerOf;
            /// <summary>How far its place is from where it was when those points were stored, in its own directions.</summary>
            public Vector3 Shift;
            /// <summary>Its points after it has been laid down. It is known by them later.</summary>
            public float[] Key;
        }

        /// <summary>How something was before it was laid down.</summary>
        private sealed class Unbent
        {
            public Asset Asset;
            public float Scale;
            public bool Flipped;
            public Vector3[] Stored;
            public Vector3 Shift;
            /// <summary>The same for everything that was laid down as one thing, and how many that was.</summary>
            public object Lot;
            public int Count;
        }

        /// <summary>
        /// By the points it has now. When it is moved and laid down once more, it begins with the shape it had before the first time. Otherwise it
        /// would be bent twice.
        /// </summary>
        private readonly Dictionary<float[], Unbent> _unbent = new Dictionary<float[], Unbent>();
        /// <summary>How many numbers there are in all of them, and how many there can be before they are forgotten.</summary>
        private int _unbentNumbers;
        private const int MostUnbent = 3000000;

        /// <summary>Lines begin this far before the first corner, so that they also find a wall that something stands in a little. In meters.</summary>
        private const float BeforeIt = 1f;
        /// <summary>Nothing farther away is looked at, in meters.</summary>
        private const float FarthestSide = 200f;
        /// <summary>A sheet lies this far above the ground, so that the ground does not come through it. In meters.</summary>
        private const float SheetGap = 0.05f;
        /// <summary>With more lines than this only the ground is looked at.</summary>
        private const int MostSideLines = 20000;

        private bool _onRoofs = true;

        /// <summary>Whether roads, buildings and other things count as the ground for what is put or laid on it.</summary>
        public bool OnRoofs
        {
            get { return _onRoofs; }
            set
            {
                _onRoofs = value;
                Laid l = LaidNow;
                if (l != null && l.On == Against.Below && l.OnRoofs != value) LayOn(Against.Below, l);
            }
        }

        /// <summary>What the last step did, if it was that and nothing else has happened since. Otherwise null.</summary>
        public Laid LaidNow
        {
            get
            {
                Laid l = Editor.Mark as Laid;
                return l != null && AreChosen(l.Of) ? l : null;
            }
        }

        /// <summary>Whether something is chosen that can be laid on something else. A decal does that by itself.</summary>
        public bool CanLay
        {
            get
            {
                if (Editor.IsFixed) return false;
                foreach (StoredObject o in Editor.Chosen)
                {
                    Asset asset = AssetOf(o);
                    if (asset != null && !asset.Decal && asset.Form != null) return true;
                }
                return false;
            }
        }

        /// <summary>Lays what is chosen on something, or takes it back.</summary>
        public void LayOn(Against side)
        {
            LayOn(side, LaidNow);
        }

        private void LayOn(Against side, Laid was)
        {
            Laid now = new Laid { On = side, OnRoofs = OnRoofs, Of = new List<StoredObject>(Editor.Chosen).ToArray() };
            if (was != null)
            {
                now.Much = was.Much;
                now.Thick = was.Thick;
                now.Own = was.Own;
                Editor.Withdraw();
                Measure();
            }
            if (side == Against.Nothing) return;
            Vector3 way = side == Against.Below ? Vector3.down : side == Against.Above ? Vector3.up : ToWall();
            if (!FindLaid(now, way)) { Say(Text.LayNothing[(int)side]); return; }
            Lay(now);
            Editor.End();
        }

        /// <summary>Changes how it is laid down, and shows it at once.</summary>
        public void ChangeLaid(Action<Laid> change)
        {
            Laid was = LaidNow;
            if (was == null) return;
            Laid now = was.Copy();
            change(now);
            if (!Editor.IsBusy) Editor.Withdraw();
            Lay(now);
        }

        /// <summary>The way to a wall: the direction of the arrows that goes away from the player the most, and not up or down.</summary>
        private Vector3 ToWall()
        {
            Transform eye = Camera.main.transform;
            Vector3 look = Flat(_middle - eye.position), best = Vector3.forward;
            if (look.sqrMagnitude < 1f) look = Flat(eye.forward + eye.up);
            float most = 0f;
            for (int i = 0; i < 3; i++)
            {
                Vector3 way = Axes * Handles.Way(i);
                float along = Vector3.Dot(way, look.normalized);
                if (Mathf.Abs(way.y) > 0.7f || Mathf.Abs(along) <= Mathf.Abs(most)) continue;
                most = along;
                best = way * Mathf.Sign(along);
            }
            return best;
        }

        /// <summary>Finds out what stops each corner.</summary>
        /// <returns>False when nothing stops any of them.</returns>
        private bool FindLaid(Laid l, Vector3 way)
        {
            l.Parts = new Dictionary<StoredObject, LaidPart>();
            l.Spots = new List<KeyValuePair<Laying, float[]>>();
            l.Corners = int.MaxValue;
            List<KeyValuePair<Laying, Vector3>> all = new List<KeyValuePair<Laying, Vector3>>();
            int lines = 0;
            foreach (Unit u in Units())
            {
                Laying with = new Laying(way);
                int parts = 0;
                Vector3 back;
                bool unbent = CanUnbend(u.Objects, way, out back);
                foreach (StoredObject o in u.Objects)
                {
                    Asset asset = AssetOf(o);
                    if (asset == null || asset.Decal) continue;
                    Form f = Drawing.FormOf(o);
                    Vector3 at = Editor.At(o) - u.At;
                    LaidPart part = new LaidPart { With = with, Number = parts++, Middle = u.At, Asset = asset };
                    l.Parts[o] = part;
                    if (f == null || f.Points.Length == 0)
                    {
                        // It cannot be bent, but it goes along.
                        with.Add(new Vector3[] { FootOf(o) - u.At, FootOf(o) - u.At + Vector3.up }, new int[0], null);
                        continue;
                    }
                    Quaternion turn = Editor.Facing(o);
                    part.Stored = f.Points;
                    if (unbent)
                    {
                        Unbent before = _unbent[o.Points];
                        part.Stored = before.Stored;
                        part.Shift = before.Shift - Quaternion.Inverse(turn) * back;
                    }
                    Vector3[] corners = Laying.Corners(Array.ConvertAll<Vector3, Vector3>(Shaper.Seen(asset, part.Stored), delegate(Vector3 p) { return at + turn * (p - part.Shift); }), f.Triangles, out part.CornerOf);
                    float[] layers = Layers(asset, f.Points.Length, Vector3.Dot(turn * Vector3.up, way), corners.Length, part.CornerOf);
                    l.Corners = Math.Min(l.Corners, corners.Length);
                    int[] triangles = Array.ConvertAll<int, int>(f.Triangles, delegate(int p) { return part.CornerOf[p]; });
                    with.Add(corners, triangles, layers);
                }
                if (parts == 0) continue;
                all.Add(new KeyValuePair<Laying, Vector3>(with, u.At));
                lines += with.Lines;
                l.Meters = Math.Max(l.Meters, with.Thick);
                // The one that was chosen last is the one the panel is about.
                l.Usual = Laid.GapFor(with);
            }
            List<Standing> own = Invited;
            bool everything = (l.OnRoofs || l.On != Against.Below) && lines <= MostSideLines, any = false;
            if (everything) Drawing.Narrow(_handles.All.Middle, way, FarthestSide, _handles.All.Half.magnitude + BeforeIt);
            foreach (KeyValuePair<Laying, Vector3> one in all)
            {
                float[] far = new float[one.Key.Lines];
                for (int i = 0; i < far.Length; i++) far[i] = Stop(one.Value + one.Key.From(i, BeforeIt), way, everything, own);
                if (!one.Key.Meet(far, BeforeIt)) continue;
                any = true;
                // A lamp that stands in the middle of a floor is no reason to tell the player that the ground comes through it.
                float[] spots = new float[one.Key.Spots];
                for (int i = 0; i < spots.Length; i++) spots[i] = Stop(one.Value + one.Key.FromSpot(i, BeforeIt), way, everything && l.On != Against.Below, own);
                l.Spots.Add(new KeyValuePair<Laying, float[]>(one.Key, spots));
            }
            Drawing.Widen();
            return any;
        }

        /// <summary>Whether all of some things were laid down together before, and have only been moved since then.</summary>
        /// <param name="back">How much farther back they begin than they were, so that they do not begin behind what is to stop them.</param>
        private bool CanUnbend(ICollection<StoredObject> of, Vector3 way, out Vector3 back)
        {
            back = Vector3.zero;
            object lot = null;
            int parts = 0, count = 0;
            float now = float.MaxValue, then = float.MaxValue;
            foreach (StoredObject o in of)
            {
                Asset asset = AssetOf(o);
                if (asset == null || asset.Decal) continue;
                Unbent u;
                Form f = Drawing.FormOf(o);
                if (o.Points == null || f == null || !_unbent.TryGetValue(o.Points, out u) || u.Asset != asset || u.Stored.Length != f.Points.Length || u.Scale != o.Scale || u.Flipped != o.Flipped) return false;
                if (parts++ > 0 && u.Lot != lot) return false;
                lot = u.Lot;
                count = u.Count;
                Quaternion turn = Editor.Facing(o);
                float at = Vector3.Dot(Editor.At(o), way);
                Vector3 to = Quaternion.Inverse(turn) * way;
                foreach (Vector3 p in Shaper.Seen(asset, f.Points)) now = Math.Min(now, at + Vector3.Dot(p, to));
                foreach (Vector3 p in Shaper.Seen(asset, u.Stored)) then = Math.Min(then, at + Vector3.Dot(p - u.Shift, to));
            }
            if (parts == 0 || count != parts) return false;
            if (then > now) back = way * (now - then);
            return true;
        }

        /// <summary>
        /// Some markings have a few layers that lie a centimeter over each other. This is how far each corner is before the last of them, as the
        /// asset was made.
        /// </summary>
        /// <param name="along">How much its own way up goes along the way it is laid down, from -1 to 1.</param>
        /// <returns>Null when it is not flat, or when it stands on its edge.</returns>
        private static float[] Layers(Asset asset, int points, float along, int corners, int[] cornerOf)
        {
            if (asset.Form.Points.Length != points || Mathf.Abs(along) < 0.5f) return null;
            Vector3[] made = Shaper.Seen(asset, asset.Form.Points);
            float low = float.MaxValue, high = float.MinValue;
            for (int i = 0; i < made.Length; i++)
            {
                if (cornerOf[i] < 0) continue;
                low = Math.Min(low, made[i].y);
                high = Math.Max(high, made[i].y);
            }
            if (high - low > FlatThing) return null;
            float[] before = new float[corners];
            for (int i = 0; i < made.Length; i++) if (cornerOf[i] >= 0) before[cornerOf[i]] = along < 0f ? made[i].y - low : high - made[i].y;
            return before;
        }

        /// <summary>An asset that is no higher than this was made to lie flat on something, in meters.</summary>
        private const float FlatThing = 0.2f;

        /// <summary>How far away something stops a line, or not a number when nothing does.</summary>
        /// <param name="everything">Whether roads, buildings and other things count, and not only the ground. What is chosen never does.</param>
        /// <param name="own">What of the game is chosen.</param>
        private float Stop(Vector3 from, Vector3 way, bool everything, List<Standing> own)
        {
            float far = FarthestSide, ground = far;
            Ray line = new Ray(from, way);
            Vector3 at;
            if (way == Vector3.down)
            {
                far = ground = from.y - Ground.Height(from);
                // It is inside a hill.
                if (far <= 0f) return far;
            }
            else if (way.y < 0.9f && Ground.Hit(line, out at)) far = ground = Math.Min(far, Vector3.Distance(from, at));
            if (everything)
            {
                Drawing.Under(line, ref far, delegate(StoredObject o) { return !AssetOf(o).Decal && !Editor.IsChosen(o); });
                far = Found.Stops(line, far, own, null, false);
            }
            return far < FarthestSide || way == Vector3.down ? far : float.NaN;
        }

        private void Lay(Laid l)
        {
            Editor.Do(Text.StepLay, delegate(StoredObject o)
            {
                LaidPart part;
                if (!l.Parts.TryGetValue(o, out part)) return;
                Vector3[] to = part.With.To(part.Number, l.Much, l.Thick, l.GapOf(part.With));
                if (part.Stored == null)
                {
                    Vector3 foot = part.Middle + to[0] - FootOf(o);
                    o.Position = new float[] { o.Position[0] + foot.x, o.Position[1] + foot.y, o.Position[2] + foot.z };
                    return;
                }
                Vector3 at = part.Middle - Editor.At(o);
                Quaternion back = Quaternion.Inverse(Editor.Facing(o));
                Vector3[] stored = (Vector3[])part.Stored.Clone();
                for (int i = 0; i < stored.Length; i++) if (part.CornerOf[i] >= 0) stored[i] = Shaper.Stored(part.Asset, back * (at + to[part.CornerOf[i]]), stored[i], Vector3.zero);
                Sizing.Shape(o, part.Asset, stored);
                // It has the shape of what it lies on now, and would get that of the ground once more.
                o.Follows = false;
                Vector3 by = PutInMiddle(o, part.Asset);
                Remember(o, part, by);
            });
            Editor.Mark = l;
        }

        /// <param name="by">How far its place has just been moved, in its own directions.</param>
        private void Remember(StoredObject o, LaidPart part, Vector3 by)
        {
            if (part.Key != null && _unbent.Remove(part.Key)) _unbentNumbers -= part.Key.Length;
            part.Key = o.Points;
            if (o.Points == null) return;
            if (_unbentNumbers + o.Points.Length > MostUnbent) { _unbent.Clear(); _unbentNumbers = 0; }
            if (!_unbent.ContainsKey(o.Points)) _unbentNumbers += o.Points.Length;
            _unbent[o.Points] = new Unbent { Asset = part.Asset, Scale = o.Scale, Flipped = o.Flipped, Stored = part.Stored, Shift = part.Shift + by, Lot = part.With.Lot, Count = part.With.Count };
        }

        /// <summary>Puts the place that something is stored with back to where it stands.</summary>
        /// <returns>How far it has been moved, in its own directions.</returns>
        private Vector3 PutInMiddle(StoredObject o, Asset asset)
        {
            Slope hill = Drawing.SlopeOf(o);
            Vector3 by = Sizing.Center(o, asset);
            if (by == Vector3.zero) return by;
            Movement.Each(o, delegate(Movement m) { return m.Shifted(by); });
            // The ground is another there, and the thing goes up and down with it.
            Vector3 at = Editor.At(o) + Editor.Facing(o) * hill.Rise(by);
            o.Position = new float[] { at.x, at.y, at.z };
            return by;
        }

        /// <summary>How high above the ground a place is.</summary>
        private Converter<Vector3, float> Heights
        {
            get
            {
                if (!OnRoofs) return delegate(Vector3 p) { return p.y - Ground.Height(p); };
                List<Standing> own = Invited;
                return delegate(Vector3 p) { return Stop(p + Vector3.up * RoofAbove, Vector3.down, true, own) - RoofAbove; };
            }
        }
    }
}
