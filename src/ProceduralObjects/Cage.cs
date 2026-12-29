using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// A box around things. When its corners are pulled, everything inside follows: what is close to a corner goes nearly as far as the corner
    /// does, and what is far from it hardly moves.
    /// </summary>
    public sealed class Cage
    {
        /// <summary>In meters. A cage around something flat still has a front and a back, or nothing in it could follow them.</summary>
        private const float Least = 0.01f;
        /// <summary>A cage that is thinner than this is pulled like a sheet of paper. In meters, and as a part of its longest side.</summary>
        private const float Thin = 0.05f, ThinPart = 0.02f;

        /// <summary>The triangles between the eight corners, which are counted like those of the cube: 1 for x, 2 for y and 4 for z.</summary>
        public static readonly int[] Triangles =
        {
            0, 4, 6, 6, 2, 0, 1, 3, 7, 7, 5, 1, 0, 1, 5, 5, 4, 0, 2, 6, 7, 7, 3, 2, 0, 2, 3, 3, 1, 0, 4, 5, 7, 7, 6, 4
        };

        private readonly Vector3 _low, _size;
        private readonly Vector3[] _to;

        /// <param name="around">What it was made around.</param>
        /// <param name="to">Where its corners are now.</param>
        public Cage(Bounds around, Vector3[] to)
        {
            Bounds b = Room(around);
            _low = b.min;
            _size = b.size;
            _to = to;
        }

        private static Bounds Room(Bounds b)
        {
            Vector3 size = b.size;
            b.size = new Vector3(Mathf.Max(Least, size.x), Mathf.Max(Least, size.y), Mathf.Max(Least, size.z));
            return b;
        }

        /// <summary>The corners of a cage that nobody has pulled.</summary>
        public static Vector3[] Around(Bounds b)
        {
            b = Room(b);
            Vector3[] corners = new Vector3[8];
            for (int i = 0; i < 8; i++) corners[i] = new Vector3((i & 1) != 0 ? b.max.x : b.min.x, (i & 2) != 0 ? b.max.y : b.min.y, (i & 4) != 0 ? b.max.z : b.min.z);
            return corners;
        }

        /// <summary>The corners that go together, because the cage is so thin there that nobody can tell them apart. Null when there are none.</summary>
        public static List<int[]> Tied(Bounds b)
        {
            Vector3 size = Room(b).size;
            float thin = Mathf.Max(Thin, ThinPart * Mathf.Max(size.x, Mathf.Max(size.y, size.z)));
            int together = 0;
            for (int axis = 0; axis < 3; axis++) if (size[axis] <= thin) together |= 1 << axis;
            // Something tiny is thin in all directions, and it still has eight corners.
            if (together == 0 || together == 7) return null;
            List<int[]> tied = new List<int[]>();
            for (int i = 0; i < 8; i++)
            {
                if ((i & together) != 0) continue;
                List<int> all = new List<int>();
                for (int k = 0; k < 8; k++) if ((k & ~together) == i) all.Add(k);
                tied.Add(all.ToArray());
            }
            return tied;
        }

        /// <summary>
        /// Where a place goes that may lie outside the cage. It goes along with the nearest place inside, because farther out everything would be
        /// thrown far away.
        /// </summary>
        public Vector3 Near(Vector3 p)
        {
            Vector3 inside = Vector3.Max(_low, Vector3.Min(_low + _size, p));
            return Map(inside) + p - inside;
        }

        /// <summary>Where a place in the cage goes.</summary>
        public Vector3 Map(Vector3 p)
        {
            float x = (p.x - _low.x) / _size.x, y = (p.y - _low.y) / _size.y, z = (p.z - _low.z) / _size.z;
            Vector3 low = Along(Along(_to[0], _to[1], x), Along(_to[2], _to[3], x), y), high = Along(Along(_to[4], _to[5], x), Along(_to[6], _to[7], x), y);
            return Along(low, high, z);
        }

        /// <summary>Unity's own one ends at the corners, and something can stick out a little.</summary>
        private static Vector3 Along(Vector3 a, Vector3 b, float t) { return a + (b - a) * t; }
    }
}
