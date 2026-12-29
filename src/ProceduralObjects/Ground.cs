using System;
using ColossalFramework;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>How high the ground is. The tests have ground of their own.</summary>
    public static class Ground
    {
        /// <summary>
        /// The game knows a height for every fourth meter and draws the ground straight between them. Its shaders do the same for fences and cliffs.
        /// It can also tell heights that are rounded, but on a hill nobody sees the ground there.
        /// </summary>
        public static Func<Vector3, float> Height = delegate(Vector3 at) { return Singleton<TerrainManager>.exists ? Singleton<TerrainManager>.instance.SampleDetailHeight(at) : 0f; };

        /// <summary>How high the water stands. Where there is none it is the height of the ground. The game lets its boats float there.</summary>
        public static Func<Vector3, float> Water = delegate(Vector3 at) { return Singleton<TerrainManager>.exists ? Singleton<TerrainManager>.instance.SampleRawHeightWithWater(at, false, 0f) : 0f; };

        /// <summary>The place on the ground that a line meets.</summary>
        /// <returns>False when it goes into the sky.</returns>
        public static bool Hit(Ray line, out Vector3 at) { return Relief.Meet(line, Height, out at); }
    }
}
