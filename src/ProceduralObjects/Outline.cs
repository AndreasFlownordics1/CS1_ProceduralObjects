using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>The corners the player has clicked while drawing an outline, and the one that follows the mouse.</summary>
    public sealed class Outline
    {
        /// <summary>Two places that are closer than this are the same, in meters.</summary>
        private const float SamePlace = 0.02f;

        private readonly List<Vector3> _clicked = new List<Vector3>();
        /// <summary>Which of them are at a corner of something else.</summary>
        private readonly List<bool> _joined = new List<bool>();

        public Outline(int most) { Most = most; }

        /// <summary>No more corners than this can be drawn.</summary>
        public readonly int Most;
        /// <summary>It changes whenever there is something else to show.</summary>
        public int Version { get; private set; }
        public IList<Vector3> Clicked { get { return _clicked; } }
        /// <summary>Where the next corner goes, or null when the mouse is not over the city.</summary>
        public Vector3? Mouse { get; private set; }
        /// <summary>Whether that is the corner of something else.</summary>
        public bool IsCorner { get; private set; }
        /// <summary>Whether the mouse is at the first corner, and a click there finishes it.</summary>
        public bool Closes { get; private set; }
        /// <summary>Whether there is enough to make a shape from.</summary>
        public bool IsWhole { get { return _clicked.Count > 2; } }

        /// <summary>Has to be called when the mouse is somewhere else.</summary>
        public void Point(Vector3? place, bool corner, bool closes)
        {
            closes &= IsWhole;
            if (Mouse == place && IsCorner == corner && Closes == closes) return;
            Mouse = place;
            IsCorner = corner;
            Closes = closes;
            Version++;
        }

        /// <summary>The player clicks where the mouse is.</summary>
        /// <returns>True when it is finished.</returns>
        public bool Click()
        {
            if (Closes) return true;
            if (Mouse == null || IsLast || _clicked.Count == Most) return false;
            _clicked.Add(Mouse.Value);
            _joined.Add(IsCorner);
            Version++;
            return _clicked.Count == Most;
        }

        /// <summary>Whether the mouse is where the last corner is.</summary>
        public bool IsLast { get { return Mouse != null && _clicked.Count > 0 && Vector3.Distance(Mouse.Value, _clicked[_clicked.Count - 1]) < SamePlace; } }

        /// <summary>Takes the last corner back.</summary>
        /// <returns>False when there is none.</returns>
        public bool Back()
        {
            if (_clicked.Count == 0) return false;
            _clicked.RemoveAt(_clicked.Count - 1);
            _joined.RemoveAt(_joined.Count - 1);
            Closes &= IsWhole;
            Version++;
            return true;
        }

        /// <summary>Whether one of all corners is at a corner of something else.</summary>
        public bool IsJoined(int number) { return number < _joined.Count ? _joined[number] : IsCorner; }

        /// <summary>All corners, and the mouse as the last one.</summary>
        public List<Vector3> Corners
        {
            get
            {
                List<Vector3> all = new List<Vector3>(_clicked);
                if (Mouse != null && !Closes && !IsLast && all.Count < Most) all.Add(Mouse.Value);
                return all;
            }
        }
    }
}
