using UnityEngine;

namespace UnityAssignments.Plane
{
    /// <summary>Course reference equations. All angles passed to and returned by this class are in radians.</summary>
    public static class AeroMath
    {
        public const float AirDensity = 1.225f;
        private const float StallTransition = 10f * Mathf.Deg2Rad;
        private const float FullStallFade = 60f * Mathf.Deg2Rad;

        public static float AngleOfAttack(Vector3 localVelocity) => Mathf.Atan2(-localVelocity.y, localVelocity.z);

        public static float DynamicPressure(float speed) => .5f * AirDensity * speed * speed;

        public static float LiftCoefficient(float alpha, float slope, float stallAngle, out float stallDepth)
        {
            float absolute = Mathf.Abs(alpha);
            stallDepth = Mathf.Clamp01((absolute - stallAngle) / StallTransition);
            if (absolute <= stallAngle) return slope * alpha;

            float peak = slope * stallAngle;
            float fade = 1f - Mathf.Clamp01((absolute - stallAngle - StallTransition) / FullStallFade);
            return Mathf.Sign(alpha) * Mathf.Lerp(peak, .4f * peak, stallDepth) * fade;
        }

        public static float DragCoefficient(float cd0, float k, float cl, float alpha, float stallDepth)
        {
            float sine = Mathf.Sin(alpha);
            return cd0 + k * cl * cl + 1.2f * sine * sine * stallDepth;
        }
    }
}
