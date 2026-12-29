using System;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>Where a line meets something that has a height everywhere, such as the ground or the water.</summary>
    public static class Relief
    {
        /// <summary>In meters.</summary>
        private const float Farthest = 6000f;
        private const int MostSteps = 400;

        /// <summary>The first place that a line from above meets.</summary>
        /// <returns>False when it goes into the sky.</returns>
        public static bool Meet(Ray line, Func<Vector3, float> height, out Vector3 at)
        {
            float far = 0f, before = 0f;
            for (int i = 0; i < MostSteps && far < Farthest; i++)
            {
                Vector3 p = line.GetPoint(far);
                float over = p.y - height(p);
                if (over <= 0f) { at = On(line, height, Between(line, height, before, far, true)); return true; }
                before = far;
                // No hill in the game is so steep that this would step over it.
                far += Mathf.Max(Mathf.Max(1f, far * 0.01f), over * 0.5f);
            }
            at = line.origin;
            return false;
        }

        /// <summary>The place on a line that is closest to one that is known, whatever hides it, and also when the line comes from below.</summary>
        /// <param name="far">How far along the line the known place is, in meters, and afterwards the one that was found.</param>
        /// <returns>False when there is none.</returns>
        public static bool Near(Ray line, Func<Vector3, float> height, ref float far, out Vector3 at)
        {
            bool over = IsOver(line, height, far);
            float up = far, down = far;
            for (float step = 0.1f; up < Farthest; step *= 1.25f)
            {
                float next = up + step;
                if (IsOver(line, height, next) != over) { at = On(line, height, far = Between(line, height, up, next, over)); return true; }
                up = next;
                if (down <= 0f) continue;
                next = Mathf.Max(0f, down - step);
                if (IsOver(line, height, next) != over) { at = On(line, height, far = Between(line, height, down, next, over)); return true; }
                down = next;
            }
            at = line.origin;
            return false;
        }

        private static bool IsOver(Ray line, Func<Vector3, float> height, float far)
        {
            Vector3 p = line.GetPoint(far);
            return p.y > height(p);
        }

        /// <summary>Where the line goes through. Each time half of what is left is ruled out.</summary>
        /// <param name="over">Whether it is above at the first of the two places. At the second it is the other way around.</param>
        private static float Between(Ray line, Func<Vector3, float> height, float from, float to, bool over)
        {
            for (int k = 0; k < 20; k++)
            {
                float middle = (from + to) / 2f;
                if (IsOver(line, height, middle) == over) from = middle; else to = middle;
            }
            return to;
        }

        private static Vector3 On(Ray line, Func<Vector3, float> height, float far)
        {
            Vector3 p = line.GetPoint(far);
            p.y = height(p);
            return p;
        }
    }
}
