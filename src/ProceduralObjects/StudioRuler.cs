using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>Measuring in the city, and what can be counted in it.</summary>
    public sealed partial class Studio
    {
        /// <summary>How close to a corner the mouse has to be, in units of the interface.</summary>
        private const float CornerNear = 10f;
        /// <summary>No more corners than this are looked at, to see whether something hides them.</summary>
        private const int MostCorners = 5;

        /// <summary>What the player measures with. Null when nothing is being measured.</summary>
        public Ruler Ruler { get { return _handles.Ruler; } }

        /// <summary>The next clicks in the city measure, and choose nothing.</summary>
        public void StartMeasuring()
        {
            _hand.Stop();
            Editor.Choose();
            _handles.Ruler = new Ruler();
            _panel.Refresh();
        }

        public void StopMeasuring()
        {
            _hand.Stop();
            _handles.Ruler = null;
            _panel.Refresh();
        }

        private readonly List<Vector3> _corners = new List<Vector3>();

        /// <summary>Where a line meets the city, for the ruler: in a corner beside the mouse, or on whatever is there.</summary>
        /// <param name="corner">Whether a corner will do. Afterwards it is whether one was found.</param>
        /// <returns>Null when the line goes into the sky.</returns>
        public Vector3? PlaceOf(Ray line, ref bool corner)
        {
            Vector3 at, near = Vector3.zero;
            Vector3? found = Meets(line, null, null, false, false, out at) ? at : (Vector3?)null;
            corner = corner && Corner(line, null, found, CornerNear * _overlay.Scale * _overlay.PerPixel, null, null, MostCorners, out near);
            return corner ? near : found;
        }

        /// <summary>The corner that is seen closest to a line, and that nothing hides. The line has just been sent into the city.</summary>
        /// <param name="own">What of the game is in the hand and hides nothing, or null when nothing is in the hand.</param>
        /// <param name="at">Where the line has met something, or null when it goes into the sky.</param>
        /// <param name="wide">How far beside the line it can be, for each meter that it is away.</param>
        /// <param name="but">Objects of ours that are left out, or null.</param>
        /// <param name="counts">Which places count, or null when all do.</param>
        /// <param name="most">How many are looked at, to see whether something hides them.</param>
        private bool Corner(Ray line, IList<Standing> own, Vector3? at, float wide, Predicate<StoredObject> but, Predicate<Vector3> counts, int most, out Vector3 corner)
        {
            corner = Vector3.zero;
            _corners.Clear();
            Found.Corners(line, at, wide, _corners);
            Drawing.Corners(line, at, at == null ? Sky : Vector3.Distance(line.origin, at.Value) * 1.1f + 5f, wide, but, _corners);
            if (counts != null) _corners.RemoveAll(delegate(Vector3 p) { return !counts(p); });
            // The one that is seen closest to the mouse comes first.
            _corners.Sort(delegate(Vector3 a, Vector3 b) { return Vector3.Angle(a - line.origin, line.direction).CompareTo(Vector3.Angle(b - line.origin, line.direction)); });
            Vector3 last = line.origin;
            for (int i = 0, tried = 0; i < _corners.Count && tried < most; i++)
            {
                Vector3 p = _corners[i], hit;
                // Many triangles share a corner.
                if ((p - last).sqrMagnitude < 1e-6f) continue;
                last = p;
                tried++;
                float away = Vector3.Distance(line.origin, p);
                if (Meets(new Ray(line.origin, (p - line.origin) / away), own, null, false, false, out hit) && Vector3.Distance(line.origin, hit) < away * 0.998f - 0.05f) continue;
                corner = p;
                return true;
            }
            return false;
        }

        /// <summary>How far it is between the middles of two things that are chosen, in meters.</summary>
        public float Between { get { return Vector3.Distance(BoxOf(Editor.Chosen[0]).Middle, BoxOf(Editor.Chosen[1]).Middle); } }

        // Numbers

        /// <summary>What can be counted among the objects of the city.</summary>
        public sealed class Numbers
        {
            /// <summary>How many there are of each <see cref="Sort"/>.</summary>
            public readonly int[] Sorts = new int[Settings.SortCount];
            public int Groups;
            /// <summary>Those whose points are not where the asset has them.</summary>
            public int Reshaped;
            /// <summary>Those that move by themselves. Others in their groups may go along.</summary>
            public int Moving;
        }

        public Numbers CountAll()
        {
            Numbers n = new Numbers();
            HashSet<int> groups = new HashSet<int>();
            foreach (StoredObject o in _record.Objects)
            {
                n.Sorts[(int)SortOf(o)]++;
                if (o.Points != null) n.Reshaped++;
                if (Movement.Of(o) != null) n.Moving++;
                if (o.InGroup) groups.Add(o.Group == StoredObject.Root ? o.Id : o.Group);
            }
            n.Groups = groups.Count;
            return n;
        }

        /// <summary>Chooses all objects of a kind that can be seen.</summary>
        public void ChooseSort(Sort sort)
        {
            List<StoredObject> all = _record.Objects.FindAll(delegate(StoredObject o) { return SortOf(o) == sort && Drawing.AssetOf(o) != null && !IsHidden(o.Layer); });
            if (all.Count == 0) Say(Text.NoneSeen); else Editor.Choose(all);
        }
    }
}
