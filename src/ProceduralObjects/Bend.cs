using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// A surface is a prop with a road shader, and that shader puts its points along a curve that the game has set from 20 m in front of it to
    /// 20 m behind. The points in a city are the ones before that. This is where the player sees them.
    /// </summary>
    public static class Bend
    {
        /// <summary>No point can be seen farther away than this in z. It is where the curve turns back.</summary>
        public const float Farthest = 25.98f;

        public static Vector3 Point(Vector3 p) { return new Vector3(p.x, p.y, p.z * (0.0025f * p.z * p.z - 2.25f)); }

        /// <summary>The opposite: where a point has to be stored to be seen here. Only for z between plus and minus <see cref="Farthest"/>.</summary>
        public static Vector3 Back(Vector3 seen)
        {
            float z = seen.z / -2.25f;
            for (int i = 0; i < 12; i++) z -= (z * (0.0025f * z * z - 2.25f) - seen.z) / (0.0075f * z * z - 2.25f);
            return new Vector3(seen.x, seen.y, z);
        }

        /// <summary>The place on the picture along the road.</summary>
        /// <param name="follow">How much of the curve it follows, from the green in the color of the point. The rest is the asset's own.</param>
        public static float Picture(float z, float own, float follow)
        {
            float t = z * 0.05f + 0.5f, s = 1f - t;
            return own + (3f * s * s * t * 0.5f + 3f * s * t * t * 1.5f + t * t * t * 2f - own) * follow;
        }
    }
}
