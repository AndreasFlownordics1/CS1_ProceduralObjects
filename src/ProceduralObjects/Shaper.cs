using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>What the player takes hold of on the page Size.</summary>
    public enum Grasp
    {
        Whole, Corners,
        /// <summary>A box around everything that is chosen. What is in it follows its corners.</summary>
        Cage
    }

    /// <summary>
    /// The corners, edges and sides that can be pulled, and which of them are chosen. They belong to the thing itself, or to a cage around
    /// everything that is chosen. Places are counted from the thing or from the cage and in its own directions, except where it says that they
    /// are places in the city.
    /// </summary>
    public sealed partial class Shaper
    {
        private readonly Studio _studio;
        private Page _tool = Page.Move;
        private int _seen = -1;

        public Shaper(Studio studio) { _studio = studio; }

        private Editor E { get { return _studio.Editor; } }

        /// <summary>What the player wants to take hold of. Where that cannot be done, the thing is taken whole.</summary>
        public Grasp Grasp { get; private set; }

        /// <summary>What the handles do with the corners that are chosen: <see cref="Page.Move"/>, <see cref="Page.Turn"/> or <see cref="Page.Size"/>.</summary>
        public Page Tool
        {
            // One corner alone can only be moved.
            get { return Count < 2 ? Page.Move : _tool; }
            set
            {
                if (_tool == value) return;
                Settle();
                _tool = value;
                Version++;
            }
        }

        /// <summary>The corners, edges and sides, or null when things are taken whole.</summary>
        public Solid Solid { get; private set; }
        /// <summary>Where it stands in the city, and the way it is turned.</summary>
        public Vector3 At { get; private set; }
        public Quaternion Facing { get; private set; }
        /// <summary>Which of the corners are chosen, and how many that is.</summary>
        public bool[] Which { get; private set; }
        public int Count { get; private set; }
        /// <summary>Goes up each time something here is another than before.</summary>
        public int Version { get; private set; }

        public bool IsOn { get { return Solid != null; } }
        public bool IsCage { get { return Solid != null && _frame != null; } }
        /// <summary>Every corner is chosen, so a move is one of the whole thing.</summary>
        public bool IsAll { get { return Count > 0 && Count == Which.Length; } }
        /// <summary>It is painted on the ground, so its corners only go along the ground.</summary>
        public bool IsFlat { get { return Solid != null && _frame == null && _asset.Decal; } }

        public Vector3 InCity(Vector3 own) { return At + Facing * own; }
        public Vector3 Own(Vector3 inCity) { return Quaternion.Inverse(Facing) * (inCity - At); }

        /// <summary>Whether what is chosen can be taken like this.</summary>
        public bool Can(Grasp g)
        {
            StoredObject main = E.Main;
            if (g == Grasp.Whole) return true;
            if (main == null || E.IsFixed || !_studio.Settings.Has(Function.Shape)) return false;
            if (E.Chosen.Count > 1) return g == Grasp.Cage;
            Asset asset = _studio.Drawing.AssetOf(main);
            return asset != null && asset.Form != null && Sizing.Can(main, asset) && (g == Grasp.Corners || !asset.Decal);
        }

        public void Take(Grasp g)
        {
            if (Grasp == g) return;
            E.End();
            Grasp = g;
            Drop();
            _seen = -1;
            Look();
        }

        // Finding the corners

        /// <summary>Finds the corners of what is chosen now. It is called in every frame, and does nothing as long as everything is as it was.</summary>
        public void Look()
        {
            if (Grasp != Grasp.Whole && (_studio.Panel.Page != Page.Size || !_studio.Settings.Has(Function.Shape))) Take(Grasp.Whole);
            if (_step != null && !E.IsDoing(_step)) Finish();
            if (_seen == E.Version) return;
            _seen = E.Version;
            // A change that is going on has put them where they are.
            if (_step != null) return;
            _ours = _kept;
            _kept = false;
            if (!_ours) _turned = Vector3.zero;
            Grasp now = Can(Grasp) ? Grasp : Grasp.Whole;
            if (now == Grasp.Whole) Drop();
            else if (now == Grasp.Cage) LookAtCage();
            else LookAtThing();
        }

        /// <summary>Ends the change that is going on. Afterwards there can be other corners, edges and sides than before.</summary>
        public void Settle()
        {
            E.End();
            Look();
        }

        private void Drop()
        {
            if (Solid != null) Version++;
            Solid = null;
            Which = null;
            Count = 0;
            _of = null;
            _asset = null;
            _loose = null;
            _frame = null;
            _states.Clear();
            _sides.Clear();
        }

        /// <summary>The one thing whose own corners they are. Null for a cage.</summary>
        private StoredObject _of;
        private Asset _asset;
        /// <summary>All its points as a city stores them.</summary>
        private Vector3[] _stored;
        /// <summary>How it was when its corners were found. When it is another way now, somebody else has changed it.</summary>
        private StoredObject _like;
        /// <summary>Numbers that keep points in the same place apart, after the player has loosened them.</summary>
        private int[] _loose;
        /// <summary>The corners have been pulled, so other sides can be flat than before.</summary>
        private bool _again;
        /// <summary>Our own change is finished, and it is still there. Afterwards it is whether that was the last thing that happened.</summary>
        private bool _kept, _ours;

        private void LookAtThing()
        {
            StoredObject o = E.Main;
            _frame = null;
            At = Editor.At(o);
            Facing = Editor.Facing(o);
            Version++;
            bool same = _of == o;
            if (same && !_again && IsLike(o) && IsThere(o)) return;
            _again = false;
            // What the player has loosened belongs together again when that change is taken back.
            if (!_ours && same && !IsLike(o)) _loose = null;
            Asset asset = _studio.Drawing.AssetOf(o);
            Form now = _studio.Drawing.FormOf(o);
            if (now == null || now.Points.Length == 0) { Drop(); return; }
            int n = now.Points.Length;
            if (!same || _loose != null && _loose.Length != n) _loose = null;
            _of = o;
            _like = o.Copy();
            _asset = asset;
            _stored = now.Points;
            Vector3[] seen = Seen(now.Points), made = asset.Form.Points.Length == n ? Seen(asset, asset.Form.Points) : null;
            bool[] real = asset.Real != null && asset.Real.Length == n ? asset.Real : null;
            List<int[]> tied = asset.Known != null ? Shapes.Tied(asset.Known, now.Points) : asset.Tied;
            int[] loose = _loose;
            if (tied != null && loose != null) tied = tied.FindAll(delegate(int[] group) { return Array.TrueForAll(group, delegate(int p) { return p < 0 || p >= n || loose[p] == 0; }); });
            Show(new Solid(made, seen, Fronts(asset, seen, now), real, loose, tied), same);
        }

        /// <summary>Whether a thing has the shape that its corners were found in.</summary>
        private bool IsLike(StoredObject o) { return _like.Points == o.Points && _like.Painted == o.Painted && _like.Form == o.Form && _like.Scale == o.Scale && _like.Flipped == o.Flipped; }

        /// <summary>Whether it stands where its corners were found. That only means something when the ground shapes it.</summary>
        private bool IsThere(StoredObject o) { return _like.Follows == o.Follows && (!o.Follows || _like.Position == o.Position && _like.Rotation == o.Rotation); }

        /// <summary>What the ground does to the one thing where it stands now. To everything else it does nothing.</summary>
        private Slope Hill { get { return _of == null ? new Slope() : _studio.Drawing.SlopeOf(_of); } }

        /// <summary>Where the player sees points of the one thing that are stored like this, on the ground where it stands now.</summary>
        private Vector3[] Seen(Vector3[] stored) { return Hill.Rise(Seen(_asset, stored)); }

        /// <summary>Where the player sees points on flat ground that are stored like this.</summary>
        internal static Vector3[] Seen(Asset asset, Vector3[] stored)
        {
            if (asset.Bent) return Array.ConvertAll<Vector3, Vector3>(stored, Bend.Point);
            return asset.Decal ? Array.ConvertAll<Vector3, Vector3>(stored, delegate(Vector3 p) { return new Vector3(p.x, 0f, p.z); }) : stored;
        }

        /// <summary>How a point has to be stored to be seen in another place.</summary>
        /// <param name="was">How it was stored before.</param>
        /// <param name="most">Half the size of the picture of a decal. There is nothing to see outside it.</param>
        internal static Vector3 Stored(Asset asset, Vector3 seen, Vector3 was, Vector3 most)
        {
            if (asset.Bent) return Bend.Back(new Vector3(seen.x, seen.y, Mathf.Clamp(seen.z, -Bend.Farthest, Bend.Farthest)));
            return asset.Decal ? new Vector3(Mathf.Clamp(seen.x, -most.x, most.x), was.y, Mathf.Clamp(seen.z, -most.z, most.z)) : seen;
        }

        /// <summary>The triangles with their fronts to where they can be seen from. A painting is seen from above, however its box was made.</summary>
        private static int[] Fronts(Asset asset, Vector3[] seen, Form f)
        {
            if (!asset.Decal) return f.Triangles;
            for (int t = 0; t < f.Triangles.Length; t += 3)
            {
                Vector3 a = seen[f.Triangles[t]];
                if (Vector3.Cross(seen[f.Triangles[t + 1]] - a, seen[f.Triangles[t + 2]] - a).y > 0f) return f.Triangles;
            }
            int[] turned = (int[])f.Triangles.Clone();
            for (int t = 0; t < turned.Length; t += 3)
            {
                turned[t] = f.Triangles[t + 1];
                turned[t + 1] = f.Triangles[t];
            }
            return turned;
        }

        /// <param name="keep">What was chosen before is still chosen. There can be more or fewer corners now.</param>
        private void Show(Solid s, bool keep)
        {
            bool[] which = new bool[s.Corners.Length];
            List<int> sides = new List<int>();
            if (keep && Solid != null && Solid.Points.Length == s.Points.Length)
            {
                for (int i = 0; i < s.Points.Length; i++)
                    if (s.CornerOf[i] != Solid.None && Solid.CornerOf[i] != Solid.None && Which[Solid.CornerOf[i]]) which[s.CornerOf[i]] = true;
                foreach (int side in _sides)
                {
                    int t = Solid.Sides[side].Triangles[0], now = t < s.SideOf.Length ? s.SideOf[t] : Solid.None;
                    if (now != Solid.None && !sides.Contains(now)) sides.Add(now);
                }
            }
            Solid = s;
            Which = which;
            _sides = sides;
            Count = Tidy.Count(which);
            _sides.RemoveAll(IsLost);
            Version++;
        }

        // Choosing

        /// <summary>The sides that the player has clicked. Two sides can have the same corners.</summary>
        private List<int> _sides = new List<int>();

        private bool IsLost(int side) { return !Has(Hold.Side, side); }

        /// <summary>Whether all corners of something are chosen.</summary>
        public bool Has(Hold what, int number)
        {
            if (what == Hold.Nothing) return false;
            if (what == Hold.Corner) return Which[number];
            foreach (int corner in Solid.Of(what, number)) if (!Which[corner]) return false;
            return true;
        }

        /// <param name="more">What is chosen already stays chosen, and what is chosen here already is let go.</param>
        public void Choose(Hold what, int number, bool more)
        {
            bool had = more && Has(what, number);
            if (!more) Clear();
            foreach (int corner in Solid.Of(what, number)) Which[corner] = !had;
            if (what == Hold.Side && !had && !_sides.Contains(number)) _sides.Add(number);
            _sides.RemoveAll(IsLost);
            Chosen();
        }

        /// <param name="inside">Gets places in the city.</param>
        public void ChooseWithin(Predicate<Vector3> inside, bool more)
        {
            Settle();
            if (Solid == null) return;
            if (!more) Clear();
            for (int i = 0; i < Which.Length; i++) if (inside(InCity(Solid.Corners[i]))) Which[i] = true;
            Chosen();
        }

        public void ChooseAll()
        {
            Settle();
            if (Solid == null) return;
            for (int i = 0; i < Which.Length; i++) Which[i] = true;
            Chosen();
        }

        public void ChooseOthers()
        {
            Settle();
            if (Solid == null) return;
            for (int i = 0; i < Which.Length; i++) Which[i] = !Which[i];
            _sides.Clear();
            Chosen();
        }

        public void LetGo()
        {
            Settle();
            if (Solid == null) return;
            Clear();
            Chosen();
        }

        private void Clear()
        {
            Array.Clear(Which, 0, Which.Length);
            _sides.Clear();
        }

        private void Chosen()
        {
            Count = Tidy.Count(Which);
            Version++;
            _first = InCity(Middle);
            _turned = Vector3.zero;
        }

        /// <summary>What is chosen, when that is one corner, one edge or one side and nothing else.</summary>
        public Hold What { get { Measure(); return _what; } }

        private Hold FindWhat()
        {
            if (Count < 2) return Count == 0 ? Hold.Nothing : Hold.Corner;
            if (_sides.Count == 1 && Solid.Sides[_sides[0]].Corners.Length == Count) return Hold.Side;
            for (int i = 0; i < Solid.Edges.Length; i++) if (Solid.Edges[i].Corners.Length == Count && Has(Hold.Edge, i)) return Hold.Edge;
            for (int i = 0; i < Solid.Sides.Length; i++) if (Solid.Sides[i].Corners.Length == Count && Has(Hold.Side, i)) return Hold.Side;
            return Hold.Nothing;
        }

        // Where the chosen ones are

        private int _measured = -1;
        private Vector3 _middle;
        private Bounds _box, _all;
        private Hold _what;

        private void Measure()
        {
            if (_measured == Version) return;
            _measured = Version;
            _middle = Tidy.Middle(Solid.Corners, Which);
            _box = Tidy.Box(Solid.Corners, Which);
            _all = Tidy.Box(Solid.Corners, Array.ConvertAll<bool, bool>(Which, delegate(bool one) { return true; }));
            _what = FindWhat();
        }

        /// <summary>The middle of all that are chosen, and the box around them.</summary>
        public Vector3 Middle { get { Measure(); return _middle; } }
        public Bounds Box { get { Measure(); return _box; } }
        /// <summary>The box around all corners, also those that are not chosen.</summary>
        public Bounds Whole { get { Measure(); return _all; } }
    }
}
