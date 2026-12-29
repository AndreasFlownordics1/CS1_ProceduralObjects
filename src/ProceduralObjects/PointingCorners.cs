using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>Finding corners to measure from and to draw to. It has to know how high the ground is, and only the game can tell that.</summary>
    public sealed partial class Drawing
    {
        /// <summary>Finds the corners of all objects that can be seen now and lie close to a line.</summary>
        /// <param name="ground">Where the line has met something, or null.</param>
        /// <param name="far">Nothing farther away is looked at, in meters.</param>
        /// <param name="wide">How far beside the line a corner can be, for each meter that it is away.</param>
        /// <param name="but">Those that are left out, or null.</param>
        public void Corners(Ray line, Vector3? ground, float far, float wide, Predicate<StoredObject> but, List<Vector3> found)
        {
            Vector3 from = line.origin, way = line.direction;
            foreach (Shown s in _objects.Values)
            {
                if (s.Reach == 0f || s.Held || s.Ride != null) Measure(s);
                float x = s.Middle.x - from.x, y = s.Middle.y - from.y, z = s.Middle.z - from.z, along = x * way.x + y * way.y + z * way.z, reach = s.Reach + wide * (along + s.Reach);
                if (along < -s.Reach || along - s.Reach > far || x * x + y * y + z * z - along * along > reach * reach || !IsSeen(s) || but != null && but(s.Object)) continue;
                Vector3 at;
                Quaternion turn;
                Seen(s, out at, out turn);
                Corners(Met(s), at, turn, 1f, line, ground, wide, found);
            }
        }

        /// <summary>
        /// The same for one shape. The walls of a house go on below the ground, so where a corner of them comes out of the ground is a corner too.
        /// </summary>
        public static void Corners(Form form, Vector3 place, Quaternion turn, float scale, Ray line, Vector3? ground, float wide, List<Vector3> found)
        {
            Quaternion back = Quaternion.Inverse(turn);
            Vector3 from = back * (line.origin - place) / scale, way = back * line.direction, foot = Vector3.zero;
            // Seen from the side, what is close on the screen is farther away on the ground.
            float reach = -1f;
            if (ground != null && Mathf.Abs((turn * Vector3.up).y) > 0.999f)
            {
                foot = back * (ground.Value - place) / scale;
                reach = Vector3.Distance(line.origin, ground.Value) * wide * 3f / scale;
            }
            foreach (Vector3 p in form.Points)
            {
                float x = p.x - from.x, y = p.y - from.y, z = p.z - from.z, along = x * way.x + y * way.y + z * way.z, beside = wide * along;
                if (along > 0f && x * x + y * y + z * z - along * along < beside * beside) found.Add(place + turn * (p * scale));
                if (Mathf.Abs(p.x - foot.x) > reach || Mathf.Abs(p.z - foot.z) > reach) continue;
                Vector3 at = place + turn * (p * scale);
                float high = Ground.Height(at);
                if (at.y >= high) continue;
                at.y = high;
                Vector3 to = at - line.origin;
                along = Vector3.Dot(to, line.direction);
                if (along > 0f && to.sqrMagnitude - along * along < wide * wide * along * along) found.Add(at);
            }
        }
    }
}
