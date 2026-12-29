using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// Measures between places in the city. Two clicks make a line, and the next one begins a new line, unless the player goes on from the last
    /// place. Then there is also an angle at each place between two lines.
    /// </summary>
    public sealed class Ruler
    {
        /// <summary>Two places that are closer than this are the same, in meters.</summary>
        private const float SamePlace = 0.001f;

        private readonly List<Vector3> _clicked = new List<Vector3>();

        /// <summary>It changes whenever there is something else to show.</summary>
        public int Version { get; private set; }
        /// <summary>The places that the lines go between. The mouse is the last one as long as a line follows it.</summary>
        public readonly List<Vector3> Places = new List<Vector3>();
        /// <summary>Where the next click goes, or null when the mouse is not over the city.</summary>
        public Vector3? Mouse { get; private set; }
        /// <summary>Whether that is the corner of something.</summary>
        public bool IsCorner { get; private set; }
        /// <summary>Whether the last line still follows the mouse.</summary>
        public bool IsDrawing { get; private set; }

        /// <summary>Has to be called when the mouse is somewhere else.</summary>
        /// <param name="goOn">Whether the next click goes on from the last place, also when a line is finished.</param>
        public void Point(Vector3? place, bool corner, bool goOn)
        {
            bool draw = place != null && (_clicked.Count == 1 || goOn && _clicked.Count > 0) && Vector3.Distance(place.Value, _clicked[_clicked.Count - 1]) > SamePlace;
            if (Mouse == place && IsCorner == corner && IsDrawing == draw) return;
            Mouse = place;
            IsCorner = corner;
            IsDrawing = draw;
            Fill();
        }

        /// <summary>The player clicks where the mouse is.</summary>
        public void Click(bool goOn)
        {
            if (Mouse == null) return;
            if (_clicked.Count > 1 && !goOn) _clicked.Clear();
            if (_clicked.Count == 0 || Vector3.Distance(Mouse.Value, _clicked[_clicked.Count - 1]) > SamePlace) _clicked.Add(Mouse.Value);
            IsDrawing = false;
            Fill();
        }

        /// <summary>Takes the last place back.</summary>
        /// <returns>False when there is none.</returns>
        public bool Back()
        {
            if (_clicked.Count == 0) return false;
            _clicked.RemoveAt(_clicked.Count - 1);
            IsDrawing = false;
            Fill();
            return true;
        }

        public void Clear()
        {
            _clicked.Clear();
            IsDrawing = false;
            Fill();
        }

        private void Fill()
        {
            Places.Clear();
            Places.AddRange(_clicked);
            if (IsDrawing) Places.Add(Mouse.Value);
            Version++;
        }

        // What it shows. All lengths are in meters and all angles in degrees.

        public bool HasLine { get { return Places.Count > 1; } }
        public bool HasAngle { get { return Places.Count > 2; } }
        /// <summary>The last line, from where it begins to where it ends.</summary>
        private Vector3 Line { get { return Places[Places.Count - 1] - Places[Places.Count - 2]; } }
        public float Length { get { return Line.magnitude; } }
        /// <summary>How long it is on the map, where nothing is higher than anything else.</summary>
        public float OnMap { get { Vector3 l = Line; return new Vector2(l.x, l.z).magnitude; } }
        public float Up { get { return Line.y; } }
        /// <summary>How steep it is.</summary>
        public float Slope { get { return Mathf.Atan2(Up, OnMap) * Mathf.Rad2Deg; } }
        /// <summary>The angle between the last two lines.</summary>
        public float LastAngle { get { return Angle(Places.Count - 2); } }
        /// <summary>The angle at a place between two lines.</summary>
        public float Angle(int at)
        {
            Vector3 a = Places[at - 1] - Places[at], b = Places[at + 1] - Places[at];
            // Exact also when the lines are nearly one.
            return Mathf.Atan2(Vector3.Cross(a, b).magnitude, Vector3.Dot(a, b)) * Mathf.Rad2Deg;
        }
        /// <summary>All lines together.</summary>
        public float Whole
        {
            get
            {
                float sum = 0f;
                for (int i = 1; i < Places.Count; i++) sum += Vector3.Distance(Places[i - 1], Places[i]);
                return sum;
            }
        }
    }
}
