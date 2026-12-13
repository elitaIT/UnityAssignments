using UnityEngine;

namespace UnityAssignments.Plane
{
    public sealed class PlaneEngine : MonoBehaviour
    {
        [SerializeField, Range(2000f, 5000f)] private float maximumThrust = 4250f;
        [SerializeField, Min(1f)] private float zeroThrustSpeed = 78f;
        [SerializeField, Min(.05f)] private float response = .50f;
        [SerializeField] private Transform propeller;

        public float CurrentThrust { get; private set; }
        public float ActualThrottle { get; private set; }

        public void Simulate(Rigidbody body, float throttle, float dt)
        {
            ActualThrottle += (throttle - ActualThrottle) * (1f - Mathf.Exp(-dt / response));
            float speed = Mathf.Max(0f, Vector3.Dot(body.linearVelocity, transform.forward));
            CurrentThrust = maximumThrust * ActualThrottle * Mathf.Clamp01(1f - speed / zeroThrustSpeed);
            body.AddForce(transform.forward * CurrentThrust, ForceMode.Force);
        }

        private void Update()
        {
            if (propeller)
                propeller.Rotate(Vector3.forward, (220f + 2000f * ActualThrottle) * Time.deltaTime, Space.Self);
        }
    }
}
