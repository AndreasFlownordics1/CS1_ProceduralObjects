using System.Collections;
using CS1ProceduralObjects.Testing;
using UnityEngine;

namespace Bench
{
    /// <summary>The tests that run without Unity work out turns themselves. Here they are compared with the real ones.</summary>
    public class NumbersTest : PlayTest
    {
        private readonly System.Random _dice = new System.Random(5);

        private float Any(float from, float to) { return from + (float)_dice.NextDouble() * (to - from); }

        /// <summary>In degrees.</summary>
        private static float Apart(Quaternion a, Quaternion b)
        {
            Quaternion q = a * new Quaternion(-b.x, -b.y, -b.z, b.w);
            return 2f * Mathf.Rad2Deg * Mathf.Atan2(new Vector3(q.x, q.y, q.z).magnitude, Mathf.Abs(q.w));
        }

        protected override IEnumerator Play()
        {
            float around = 0f, from = 0f, back = 0f, place = 0f;
            int corners = 0, cut = 0;
            for (int i = 0; i < 200000; i++)
            {
                // One in three stands nearly straight up or down, where the angles are cut.
                float x = i % 3 == 0 ? (i % 2 == 0 ? 90f : -90f) + Any(-0.4f, 0.4f) : Any(-180f, 180f);
                Vector3 a = new Vector3(x, Any(-180f, 180f), Any(-180f, 180f)), axis = new Vector3(Any(-1f, 1f), Any(-1f, 1f), Any(-1f, 1f));
                Quaternion real = Quaternion.Euler(a);
                around = Mathf.Max(around, Apart(Quaternion.AngleAxis(a.y, axis), Numbers.Around(axis, a.y * Mathf.Deg2Rad)));
                from = Mathf.Max(from, Apart(real, Numbers.From(a * Mathf.Deg2Rad)));
                Vector3 one = real.eulerAngles, other = Numbers.Angles(real) * Mathf.Rad2Deg;
                // The same turn can be written with other angles, so it is the turn that is compared, and also which angles are cut.
                back = Mathf.Max(back, Apart(Quaternion.Euler(one), Quaternion.Euler(other)));
                if (one.z == 0f) cut++;
                if (one.z == 0f != (other.z == 0f)) corners++;
                Matrix4x4 m = Matrix4x4.TRS(axis * 1000f, real, new Vector3(1f, 2f, 3f)), n = Numbers.Place(axis * 1000f, real, new Vector3(1f, 2f, 3f));
                for (int k = 0; k < 16; k++) place = Mathf.Max(place, Mathf.Abs(m[k] - n[k]));
            }
            Note("At most " + around + ", " + from + " and " + back + " degrees apart, " + place + " in a place. " + cut + " corners are cut, and " + corners + " of them in only one of the two ways.");
            Check(around < 0.02f, "a turn around a line is the same: " + around);
            Check(from < 0.02f, "a turn made of three angles is the same: " + from);
            // Now and then a turn lies so close to where they are cut that the last bit decides.
            Check(back < 0.25f && cut > 5000 && corners < cut / 50, "the three angles of a turn are the same: " + back + ", " + corners + " of " + cut);
            Check(place < 0.001f, "a place is the same: " + place);
            yield return null;
        }
    }
}
