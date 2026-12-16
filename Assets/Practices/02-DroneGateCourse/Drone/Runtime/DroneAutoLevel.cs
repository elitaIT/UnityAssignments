using UnityEngine;

namespace SimulationCourse
{
    [DisallowMultipleComponent, RequireComponent(typeof(Rigidbody))]
    public sealed class DroneAutoLevel : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float returnGain = 8f;
        [SerializeField, Min(0f)] private float dampingGain = 3f;
        private Rigidbody body;

        private void Awake() => body = GetComponent<Rigidbody>();

        private void FixedUpdate()
        {
            Vector3 up = body.rotation * Vector3.up;
            if (Vector3.Dot(up, Vector3.up) <= 0f) return;
            Quaternion error = Quaternion.Normalize(Quaternion.FromToRotation(up, Vector3.up));
            error.ToAngleAxis(out float degrees, out Vector3 axis);
            if (degrees > 180f) degrees -= 360f;
            Vector3 tiltVelocity = Vector3.ProjectOnPlane(body.angularVelocity, up);
            Vector3 correction = axis * (degrees * Mathf.Deg2Rad * returnGain) - tiltVelocity * dampingGain;
            body.AddTorque(correction, ForceMode.Acceleration);
        }
    }
}
