using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// When the lit parts of a prop shine. Its second picture says which parts those are, and the game tells the shader how much they shine just
    /// now. Most always do, some only when it gets dark, and some go on and off.
    /// </summary>
    public sealed class Shine
    {
        /// <summary>The number the game has for a prop that shines at any time of the day.</summary>
        private const float Always = 1000f;
        /// <summary>How far on both sides of its number the light of the day has to go before it is all on or all off.</summary>
        private const float Soft = 0.01f;
        /// <summary>Props that go on at different times also blink at different times.</summary>
        private const float Apart = 3.71f;

        private readonly float _below;
        private readonly Vector4 _blink;

        /// <param name="below">It shines while the light of the day is weaker than this. That is 0 at night and 1 by day.</param>
        /// <param name="blink">When it begins to go out, is out, begins to come back and is all back, in seconds. Then it begins again. 0 when it does not blink.</param>
        public Shine(float below, Vector4 blink)
        {
            _below = below;
            _blink = blink;
        }

        /// <summary>Whether it is not the same all the time.</summary>
        public bool Changes { get { return _below < Always || _blink.w > 0f; } }

        /// <summary>How much it shines now, from 0 to 1.</summary>
        /// <param name="seconds">The game's own clock.</param>
        public float At(float day, float seconds)
        {
            if (!Changes) return 1f;
            float on = Between(_below + Soft, _below - Soft, day);
            if (_blink.w <= 0f) return on;
            float t = _below * Apart + seconds / _blink.w;
            t = (t - Mathf.Floor(t)) * _blink.w;
            return on * (1f - Between(_blink.x, _blink.y, t) * Between(_blink.w, _blink.z, t));
        }

        /// <summary>From 0 at the first number to 1 at the second, and soft at both ends.</summary>
        private static float Between(float from, float to, float at)
        {
            at = Mathf.Clamp01((at - from) / (to - from));
            return at * at * (3f - 2f * at);
        }
    }
}
