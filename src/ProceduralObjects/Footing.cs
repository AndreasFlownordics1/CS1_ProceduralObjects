using System;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>
    /// What something stands on, wherever it is put. For most things that is the ground, and for a boat the water. A house stands as high as the
    /// highest ground below it, as the game puts it, and its foundation reaches down to the rest. One that has been made without anything is for
    /// the ground.
    /// </summary>
    public struct Footing
    {
        /// <summary>What is higher above it than this hangs on something or in the air. In meters.</summary>
        public const float Hangs = 0.5f;
        /// <summary>After so many meters the height a house had on a hill does not count any more.</summary>
        private const float Forgotten = 10f;

        private readonly bool _floats, _house;
        private readonly Vector3 _middle, _side, _front;
        private Vector3 _start;
        private float _off;

        public Footing(bool floats) : this() { _floats = floats; }

        /// <summary>For a house with a foundation.</summary>
        /// <param name="middle">From its foot to the middle of its box, the way it is turned.</param>
        /// <param name="side">From there to one side of the box, and to the front of it.</param>
        public Footing(Vector3 middle, Vector3 side, Vector3 front) : this()
        {
            _house = true;
            _middle = middle;
            _side = side;
            _front = front;
        }

        /// <summary>
        /// The same for something that is there now and will be moved. On a hill, the game puts many houses as high as the road in front of them, so
        /// part of the hill can be above their floor. Such a house begins at its own height, and some meters farther on it stands like any other.
        /// </summary>
        public Footing From(Vector3 foot)
        {
            if (!_house) return this;
            float low, high;
            Reach(foot, out low, out high);
            Footing f = this;
            f._start = foot;
            f._off = Mathf.Clamp(foot.y - high, low - high, Math.Min(high - low, Slope.HouseOnGround));
            return f;
        }

        /// <summary>How high a foot has to be at this place.</summary>
        public float At(Vector3 foot)
        {
            if (_floats) return Ground.Water(foot);
            if (!_house) return Ground.Height(foot);
            float low, high;
            Reach(foot, out low, out high);
            return high + _off * Math.Max(0f, 1f - new Vector2(foot.x - _start.x, foot.z - _start.z).magnitude / Forgotten);
        }

        /// <summary>Between which heights the ground is below a house.</summary>
        private void Reach(Vector3 foot, out float low, out float high)
        {
            low = high = Ground.Height(foot);
            for (int i = -2; i <= 2; i++)
                for (int j = -2; j <= 2; j++)
                {
                    float h = Ground.Height(foot + _middle + _side * (i / 2f) + _front * (j / 2f));
                    low = Math.Min(low, h);
                    high = Math.Max(high, h);
                }
        }

        /// <summary>Whether something with its foot here stands on it.</summary>
        public bool Holds(Vector3 foot) { return Math.Abs(foot.y - At(foot)) < Hangs; }

        /// <summary>Where the foot goes when something is put down at a place that was found.</summary>
        /// <param name="above">How high it hung over the ground before. On a roof it stands, as something does that is dragged there.</param>
        public Vector3 Put(Vector3 found, float above)
        {
            if (found.y - (_floats ? Ground.Water(found) : Ground.Height(found)) >= Hangs) return found;
            return new Vector3(found.x, Math.Max(found.y, At(found)) + above, found.z);
        }
    }
}
