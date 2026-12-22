using System;

namespace SaatClock
{
    /// <summary>
    /// Motion curve of a mechanical flip-clock leaf. The flap accelerates as gravity pulls it
    /// over the hinge, decelerates while it lands on the lower half, and finally settles with a
    /// tiny rebound - the "click" of a real mechanism.
    /// </summary>
    internal static class FlipMotion
    {
        /// <summary>Base duration of one flip at 100 % speed.</summary>
        public const double BaseDurationMs = 560.0;

        private const float FallPortion = 0.80f;
        private const float ReboundDegrees = 5.5f;

        public static double DurationMs(int speedPercent)
        {
            if (speedPercent < 50) speedPercent = 50;
            return BaseDurationMs * 100.0 / speedPercent;
        }

        /// <summary>Maps normalised time (0..1) to the flap angle in degrees (0..180).</summary>
        public static float Angle(float u)
        {
            if (u <= 0f) return 0f;
            if (u >= 1f) return 180f;

            if (u < FallPortion)
            {
                float s = u / FallPortion;
                float smooth = s * s * (3f - 2f * s);   // ease in/out
                float gravity = s * s;                   // ease in only
                float f = 0.55f * smooth + 0.45f * gravity;
                return 180f * f;
            }

            // Landing rebound: the leaf bounces a few degrees up and settles back down.
            float v = (u - FallPortion) / (1f - FallPortion);
            float rebound = (float)Math.Sin(Math.PI * v) * (1f - v) * ReboundDegrees;
            return 180f - rebound;
        }
    }
}
