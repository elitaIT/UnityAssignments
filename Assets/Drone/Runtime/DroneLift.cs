using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    [DisallowMultipleComponent, RequireComponent(typeof(Rigidbody))]
    public sealed class DroneLift : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float climbAcceleration = 7f;
        private Rigidbody body;
        public float CurrentThrust { get; private set; }

        private void Awake() => body = GetComponent<Rigidbody>();

        private void FixedUpdate()
        {
            var keys = Keyboard.current;
            float throttle = keys == null ? 0f :
                (keys.spaceKey.isPressed ? 1f : 0f) - (keys.leftCtrlKey.isPressed ? 1f : 0f);
            CurrentThrust = Mathf.Max(0f, -Physics.gravity.y + throttle * climbAcceleration);
            body.AddRelativeForce(Vector3.up * CurrentThrust, ForceMode.Acceleration);
        }
    }
}
