using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    [DisallowMultipleComponent, RequireComponent(typeof(Rigidbody))]
    public sealed class DroneManualAttitude : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float pitchAcceleration = 4f;
        [SerializeField, Min(0f)] private float rollAcceleration = 4f;
        [SerializeField, Min(0f)] private float yawAcceleration = 2f;
        private Rigidbody body;

        private void Awake() => body = GetComponent<Rigidbody>();

        private void FixedUpdate()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            float pitch = (keys.wKey.isPressed ? 1f : 0f) - (keys.sKey.isPressed ? 1f : 0f);
            float roll = (keys.aKey.isPressed ? 1f : 0f) - (keys.dKey.isPressed ? 1f : 0f);
            float yaw = (keys.eKey.isPressed ? 1f : 0f) - (keys.qKey.isPressed ? 1f : 0f);
            body.AddRelativeTorque(new Vector3(pitch * pitchAcceleration, yaw * yawAcceleration,
                roll * rollAcceleration), ForceMode.Acceleration);
        }
    }
}
