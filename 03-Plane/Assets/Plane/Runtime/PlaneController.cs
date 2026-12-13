using UnityEngine;
using UnityEngine.InputSystem;

namespace UnityAssignments.Plane
{
    [DisallowMultipleComponent, RequireComponent(typeof(Rigidbody))]
    public sealed class PlaneController : MonoBehaviour
    {
        [SerializeField] private InputActionAsset controls;
        [SerializeField] private AeroSurface leftWing, rightWing, tailplane, fin;
        [SerializeField] private PlaneEngine engine;
        [SerializeField] private Vector3 centerOfMass = new Vector3(0f, -.10f, .05f);
        [SerializeField] private Vector3 bodyInertia = new Vector3(1950f, 3000f, 2690f);
        [SerializeField] private Vector3 wind;
        [SerializeField] private float elevatorDeflection = 18f;
        [SerializeField] private float aileronDeflection = 7f;
        [SerializeField] private float rudderDeflection = 11f;

        public Rigidbody Body { get; private set; }
        public float Throttle { get; private set; }
        public float AngleOfAttack => .5f * (leftWing.AngleOfAttack + rightWing.AngleOfAttack);
        public bool Stalled => leftWing.Stalled || rightWing.Stalled;
        public float Thrust => engine.CurrentThrust;
        public float LoadFactor { get; private set; } = 1f;
        private InputActionMap map;
        private InputAction pitch, roll, yaw, throttle;
        private Vector3 previousVelocity, initialPosition;
        private Quaternion initialRotation;
        private bool resetHeld;

        private void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Body.centerOfMass = centerOfMass;
            Body.inertiaTensorRotation = Quaternion.identity;
            Body.inertiaTensor = bodyInertia;
            previousVelocity = Body.linearVelocity;
            initialPosition = Body.position;
            initialRotation = Body.rotation;

            map = controls.FindActionMap("Plane", true);
            pitch = map.FindAction("Pitch", true);
            roll = map.FindAction("Roll", true);
            yaw = map.FindAction("Yaw", true);
            throttle = map.FindAction("Throttle", true);
        }

        private void OnEnable() => map?.Enable();
        private void OnDisable() => map?.Disable();


        private void Update()
        {
            bool reset = Keyboard.current != null && Keyboard.current.rKey.isPressed;
            if (reset && !resetHeld)
            {
                Body.position = initialPosition;
                Body.rotation = initialRotation;
                Body.linearVelocity = Vector3.zero;
                Body.angularVelocity = Vector3.zero;
                Body.WakeUp();
                Throttle = 0f;
                previousVelocity = Vector3.zero;
            }
            resetHeld = reset;
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Throttle = Mathf.Clamp01(Throttle + throttle.ReadValue<float>() * dt * .58f);

            // Control inputs change the surfaces' effective angle, never a body torque directly.
            float p = pitch.ReadValue<float>();
            float r = roll.ReadValue<float>();
            float y = yaw.ReadValue<float>();
            const float rho = 1.225f;
            leftWing.Simulate(Body, wind, r * aileronDeflection, rho);
            rightWing.Simulate(Body, wind, -r * aileronDeflection, rho);
            tailplane.Simulate(Body, wind, -p * elevatorDeflection, rho);
            fin.Simulate(Body, wind, y * rudderDeflection, rho);
            engine.Simulate(Body, Throttle, dt);

            Vector3 accel = (Body.linearVelocity - previousVelocity) / dt;
            float apparentLoad = Vector3.Dot(accel - Physics.gravity, Body.rotation * Vector3.up)
                / Mathf.Max(.1f, Physics.gravity.magnitude);
            LoadFactor = Mathf.Lerp(LoadFactor, apparentLoad, .14f);
            previousVelocity = Body.linearVelocity;
        }
    }
}
