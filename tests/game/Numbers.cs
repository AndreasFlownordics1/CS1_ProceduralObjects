using System;
using UnityEngine;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>The turns that Unity works out in its native part. The three angles come out in the same order and with the same corners cut.</summary>
    internal static class Numbers
    {
        /// <summary>Unity 5.6 takes something that is tipped over this far, about a tenth of a degree from 90, for something that stands straight up or down. This is half the sine of it.</summary>
        private const float Upright = 0.499999f;

        /// <returns>False when it is nothing that is worked out here.</returns>
        public static bool Work(string what, object[] a)
        {
            switch (what)
            {
                case "Quaternion.INTERNAL_CALL_AngleAxis": a[4] = Around((Vector3)a[3], (float)a[2] * Mathf.Deg2Rad); return true;
                case "Quaternion.INTERNAL_CALL_Internal_FromEulerRad": a[3] = From((Vector3)a[2]); return true;
                case "Quaternion.INTERNAL_CALL_Internal_ToEulerRad": a[3] = Angles((Quaternion)a[2]); return true;
                case "Quaternion.INTERNAL_CALL_Inverse":
                    Quaternion q = (Quaternion)a[2];
                    a[3] = new Quaternion(-q.x, -q.y, -q.z, q.w);
                    return true;
                case "Matrix4x4.INTERNAL_CALL_TRS": a[5] = Place((Vector3)a[2], (Quaternion)a[3], (Vector3)a[4]); return true;
            }
            return false;
        }

        internal static Quaternion Around(Vector3 axis, float angle)
        {
            axis = axis.normalized * (float)Math.Sin(angle / 2f);
            return new Quaternion(axis.x, axis.y, axis.z, (float)Math.Cos(angle / 2f));
        }

        internal static Quaternion From(Vector3 angles) { return Around(Vector3.up, angles.y) * Around(Vector3.right, angles.x) * Around(Vector3.forward, angles.z); }

        internal static Vector3 Angles(Quaternion q)
        {
            // Mono counts with more digits than Unity does, until it is told to round.
            float xx = (float)(q.x * q.x), yy = (float)(q.y * q.y), zz = (float)(q.z * q.z), ww = (float)(q.w * q.w), xy = (float)(q.x * q.y), xz = (float)(q.x * q.z), yz = (float)(q.y * q.z), xw = (float)(q.x * q.w), yw = (float)(q.y * q.w), zw = (float)(q.z * q.w);
            float half = (float)(xw - yz), x = Mathf.Asin(Mathf.Clamp(2f * half, -1f, 1f));
            if (Mathf.Abs(half) < Upright) return new Vector3(x, Mathf.Atan2(2f * (xz + yw), zz - xx - yy + ww), Mathf.Atan2(2f * (xy + zw), yy - zz - xx + ww));
            // Then turning around the two other lines comes to the same, and only one of them is kept.
            return new Vector3(x, Mathf.Atan2((xy + zw) * (yz + xw) + half * (xy - zw), half * (yz + xw) - (xy + zw) * (xy - zw)), 0f);
        }

        internal static Matrix4x4 Place(Vector3 at, Quaternion turn, Vector3 size)
        {
            Vector3 x = turn * Vector3.right * size.x, y = turn * Vector3.up * size.y, z = turn * Vector3.forward * size.z;
            Matrix4x4 m = Matrix4x4.identity;
            m.m00 = x.x; m.m10 = x.y; m.m20 = x.z;
            m.m01 = y.x; m.m11 = y.y; m.m21 = y.z;
            m.m02 = z.x; m.m12 = z.y; m.m22 = z.z;
            m.m03 = at.x; m.m13 = at.y; m.m23 = at.z;
            return m;
        }
    }
}
