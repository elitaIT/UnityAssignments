using UnityEngine;

namespace UnityAssignments.Plane
{
    // One finite wing, tailplane or fin. X is span, Y is the positive lift normal, Z is chord.
    public sealed class AeroSurface : MonoBehaviour
    {
        [SerializeField, Min(.01f)] private float area = 8.5f;
        [SerializeField, Min(.01f)] private float liftSlope = 5.2f;
        [SerializeField] private float zeroLiftAngle = -3f;
        [SerializeField, Range(5f, 35f)] private float stallAngle = 15f;
        [SerializeField, Min(0f)] private float profileDrag = .022f;
        [SerializeField, Min(0f)] private float inducedDrag = .073f;
        [SerializeField] private float incidence;
        [SerializeField] private Transform controlVisual;

        public float AngleOfAttack { get; private set; }
        public bool Stalled { get; private set; }

        public Vector3 Simulate(Rigidbody body, Vector3 wind, float deflection, float density, bool useLessonCoefficients = false)
        {
            Vector3 position = transform.position;
            Vector3 airspeed = body.GetPointVelocity(position) - wind;
            Vector3 span = transform.right;
            Vector3 chordFlow = Vector3.ProjectOnPlane(airspeed, span);
            if (chordFlow.sqrMagnitude < .04f)
            {
                AngleOfAttack = 0f;
                Stalled = false;
                return Vector3.zero;
            }

            float forward = Vector3.Dot(chordFlow, transform.forward);
            float normal = Vector3.Dot(chordFlow, transform.up);
            float angle = useLessonCoefficients
                ? AeroMath.AngleOfAttack(new Vector3(0f, normal, forward))
                : Mathf.Atan2(-normal, forward);
            AngleOfAttack = angle * Mathf.Rad2Deg + incidence + deflection;
            float relativeAlpha = Mathf.DeltaAngle(zeroLiftAngle, AngleOfAttack);
            Stalled = Mathf.Abs(relativeAlpha) > stallAngle;
            float cl, cd;
            if (useLessonCoefficients)
            {
                float alpha = relativeAlpha * Mathf.Deg2Rad;
                cl = AeroMath.LiftCoefficient(alpha, liftSlope, stallAngle * Mathf.Deg2Rad, out float depth);
                cd = AeroMath.DragCoefficient(profileDrag, inducedDrag, cl, alpha, depth);
            }
            else
            {
                Coefficients(relativeAlpha, out cl, out cd);
            }

            Vector3 aerodynamicUp = Vector3.Cross(chordFlow.normalized, span).normalized;
            float pressureArea = useLessonCoefficients
                ? AeroMath.DynamicPressure(chordFlow.magnitude) * (density / AeroMath.AirDensity) * area
                : .5f * density * chordFlow.sqrMagnitude * area;
            float dragMagnitude = useLessonCoefficients
                ? cd * AeroMath.DynamicPressure(airspeed.magnitude) * (density / AeroMath.AirDensity) * area
                : cd * .5f * density * airspeed.sqrMagnitude * area;
            Vector3 lift = aerodynamicUp * (cl * pressureArea);
            Vector3 drag = -airspeed.normalized * dragMagnitude;
            body.AddForceAtPosition(lift + drag, position, ForceMode.Force);

            if (controlVisual)
                controlVisual.localRotation = Quaternion.Euler(deflection, 0f, 0f);
            return lift + drag;
        }

        public void Coefficients(float effectiveDegrees, out float cl, out float cd)
        {
            float absolute = Mathf.Abs(effectiveDegrees);
            float peak = liftSlope * stallAngle * Mathf.Deg2Rad;
            float fullyStalled = Mathf.Clamp01((absolute - stallAngle) / 25f);
            float postStallLift = Mathf.Lerp(peak, .24f * peak, fullyStalled) *
                Mathf.Clamp01((90f - absolute) / 35f);
            cl = absolute <= stallAngle
                ? liftSlope * effectiveDegrees * Mathf.Deg2Rad
                : Mathf.Sign(effectiveDegrees) * postStallLift;
            cd = profileDrag + inducedDrag * cl * cl + 1.12f * Mathf.Pow(Mathf.Sin(absolute * Mathf.Deg2Rad), 2f)
                + .42f * fullyStalled;
        }
    }
}
