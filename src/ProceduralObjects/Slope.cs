using System;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// How the ground shapes a thing that stands on it, as in the game's own shaders. A fence, a hedge or a cliff goes up and down with the ground
    /// below each of its points, and the foundation of a house reaches down to the lowest place under it. This is only about what is seen. A city
    /// stores the shape for flat ground, so the thing fits any other hill it is moved to. One that has been made without anything changes nothing.
    /// </summary>
    public struct Slope
    {
        /// <summary>Nobody sees less than this, in meters.</summary>
        public const float Least = 0.02f;
        /// <summary>What is higher above the ground than this stands on something else, and that has another shape than the ground. In meters.</summary>
        private const float OnGround = 0.5f;
        /// <summary>The same for a house. It is counted from the highest ground below it.</summary>
        public const float HouseOnGround = 2f;
        /// <summary>The foundation of a house was made to reach this far down, and how exactly. In meters.</summary>
        private const float Foot = -1f, FootOff = 0.04f;
        /// <summary>The foundation of a house that leans is not below it. 1 is upright.</summary>
        public const float Upright = 0.999f;

        private readonly Vector3 _at, _up;
        private readonly Quaternion _turn;
        private readonly Func<Vector3, float> _ground;
        private readonly float _here;
        private readonly bool _stands;

        /// <param name="at">Where the thing stands in the city.</param>
        /// <param name="ground">How high the ground is at a place.</param>
        public Slope(Vector3 at, Quaternion turn, Func<Vector3, float> ground)
        {
            _at = at;
            _turn = turn;
            _ground = ground;
            _up = Movement.Undo(turn) * Vector3.up;
            _here = ground(at);
            _stands = at.y - _here < OnGround;
        }

        /// <summary>How much higher a point of the thing is than on flat ground. The point is in the thing's own directions, and the answer too.</summary>
        public Vector3 Rise(Vector3 point) { return _stands ? _up * (_ground(_at + _turn * point) - _here) : Vector3.zero; }

        /// <summary>Where points are seen that are stored like this, also when nobody can see a difference.</summary>
        public Vector3[] Rise(Vector3[] points)
        {
            if (!_stands) return points;
            Vector3[] seen = new Vector3[points.Length];
            for (int i = 0; i < seen.Length; i++) seen[i] = points[i] + Rise(points[i]);
            return seen;
        }

        /// <summary>The other way around: how a point has to be stored to be seen there. It only goes straight up or down, so the ground is the same.</summary>
        public Vector3 Flat(Vector3 seen) { return seen - Rise(seen); }

        /// <summary>Points that go up and down with the ground.</summary>
        /// <param name="scale">How large the game shows it. An object of ours has its size in its points, so for that it is 1.</param>
        /// <returns>The same ones when nobody can see a difference.</returns>
        public Vector3[] Follow(Vector3[] points, float scale)
        {
            if (!_stands) return points;
            Vector3[] here = new Vector3[points.Length];
            float most = 0f;
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 p = points[i];
                float rise = _ground(_at + _turn * (p * scale)) - _here;
                most = Math.Max(most, Math.Abs(rise));
                // The shader makes a small fence nearly as high as a large one.
                p.y *= 2f - scale;
                here[i] = p + _up * rise;
            }
            return most < Least && scale == 1f ? points : here;
        }

        public Form Follow(Form f, float scale)
        {
            Vector3[] points = Follow(f.Points, scale);
            if (ReferenceEquals(points, f.Points)) return f;
            Form here = f.Copy();
            here.Points = points;
            return here;
        }

        /// <summary>Whether a point belongs to the foundation of a house.</summary>
        /// <param name="made">Where the asset has it.</param>
        public static bool IsFoot(Vector3 made) { return Math.Abs(made.y - Foot) <= FootOff; }

        /// <summary>A house whose foundation reaches the ground everywhere.</summary>
        /// <param name="made">The shape of its asset. It has the same points in other places.</param>
        /// <returns>The same shape when there is no gap below it, or when it does not stand on the ground at all.</returns>
        public Form Found(Form f, Form made)
        {
            if (f.Points.Length != made.Points.Length || (_turn * Vector3.up).y < Upright) return f;
            float low = float.MaxValue, high = float.MinValue;
            bool gap = false;
            for (int i = 0; i < f.Points.Length; i++)
            {
                if (!IsFoot(made.Points[i])) continue;
                Vector3 p = _at + _turn * f.Points[i];
                float ground = _ground(p);
                gap |= p.y > ground + Least;
                low = Math.Min(low, ground);
                high = Math.Max(high, ground);
            }
            if (!gap || _at.y - high > HouseOnGround) return f;
            // The game goes one meter farther down than the lowest place, so there is no gap between the corners either.
            float deep = -(float)Math.Ceiling(_at.y - low) - 1f;
            Form here = f.Copy();
            here.Points = (Vector3[])f.Points.Clone();
            if (f.Picture != null) here.Picture = (Vector2[])f.Picture.Clone();
            for (int i = 0; i < here.Points.Length; i++)
            {
                float was = here.Points[i].y;
                if (!IsFoot(made.Points[i]) || was >= 0f || was <= deep) continue;
                // The color of a point says how much it goes along. The picture is repeated and not made longer.
                float times = made.Colors == null ? deep / was : 1f + (deep / was - 1f) * made.Colors[i].a / 255f;
                here.Points[i].y = was * times;
                if (here.Picture != null) here.Picture[i].y *= times;
            }
            return here;
        }

        /// <summary>How much higher the corners of a box are, when what is in it goes up and down with the ground. They are counted as in <see cref="Handles.Box"/>.</summary>
        public void Corners(Bounds box, out Vector4 low, out Vector4 high)
        {
            low = high = Vector4.zero;
            if (!_stands) return;
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = box.center + new Vector3((i & 1) != 0 ? box.extents.x : -box.extents.x, -box.extents.y, (i & 2) != 0 ? box.extents.z : -box.extents.z);
                low[i] = _ground(_at + _turn * p) - _here;
                high[i] = _ground(_at + _turn * (p + Vector3.up * box.size.y)) - _here;
            }
        }

        // Whether the ground is another than it was

        /// <summary>How many places below a thing are looked at to find that out.</summary>
        public const int Places = 10;

        /// <summary>One of them. The first is where the thing stands, and the others are spread over its box.</summary>
        public static Vector3 Place(int i, Bounds box, Vector3 at, Quaternion turn)
        {
            return i == 0 ? at : at + turn * (box.center + new Vector3(((i - 1) % 3 - 1) * box.extents.x, 0f, ((i - 1) / 3 - 1) * box.extents.z));
        }
    }
}
