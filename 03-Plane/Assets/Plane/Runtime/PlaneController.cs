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

        [SerializeField] private bool glideLesson;
        [SerializeField, Min(0f)] private float glideStartSpeed = 45f;

        public bool IsGlideLesson => glideLesson;
        public float GlideElapsed => glideLesson ? Time.time - glideStartTime : 0f;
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
        private float glideStartTime;
        private readonly RaycastHit[] groundHits = new RaycastHit[12];

        private void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Body.centerOfMass = centerOfMass;
            Body.inertiaTensorRotation = Quaternion.identity;
            Body.inertiaTensor = bodyInertia;
            initialPosition = Body.position;
            initialRotation = Body.rotation;
            if (glideLesson)
            {
                Body.linearVelocity = initialRotation * Vector3.forward * glideStartSpeed;
                glideStartTime = Time.time;
            }
            previousVelocity = Body.linearVelocity;

            if (glideLesson) return;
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
                Body.linearVelocity = glideLesson
                    ? initialRotation * Vector3.forward * glideStartSpeed
                    : Vector3.zero;
                Body.angularVelocity = Vector3.zero;
                Body.WakeUp();
                Throttle = 0f;
                previousVelocity = Body.linearVelocity;
                glideStartTime = Time.time;
            }
            resetHeld = reset;
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            const float rho = 1.225f;
            if (glideLesson)
            {
                // The four reference surfaces remain passive during the lesson.
                Vector3 aeroForce = leftWing.Simulate(Body, wind, 0f, rho, true)
                                  + rightWing.Simulate(Body, wind, 0f, rho, true)
                                  + tailplane.Simulate(Body, wind, 0f, rho, true)
                                  + fin.Simulate(Body, wind, 0f, rho, true);
                EaseGlideTouchdown(aeroForce);
            }
            else
            {
                Throttle = Mathf.Clamp01(Throttle + throttle.ReadValue<float>() * dt * .58f);

                // Primary controls still change the surfaces' effective angle.
                // Held rudder also asks the training assist to sustain a gentle turn.
                float p = pitch.ReadValue<float>();
                float r = roll.ReadValue<float>();
                float y = yaw.ReadValue<float>();
                leftWing.Simulate(Body, wind, r * aileronDeflection, rho);
                rightWing.Simulate(Body, wind, -r * aileronDeflection, rho);
                tailplane.Simulate(Body, wind, -p * elevatorDeflection, rho);
                fin.Simulate(Body, wind, y * rudderDeflection, rho);
                engine.Simulate(Body, Throttle, dt);
                SustainRudderTurn(y);
            }

            Vector3 accel = (Body.linearVelocity - previousVelocity) / dt;
            float apparentLoad = Vector3.Dot(accel - Physics.gravity, Body.rotation * Vector3.up)
                / Mathf.Max(.1f, Physics.gravity.magnitude);
            LoadFactor = Mathf.Lerp(LoadFactor, apparentLoad, .14f);
            previousVelocity = Body.linearVelocity;
        }
        private void SustainRudderTurn(float command)
        {
            if (Mathf.Abs(command) < .02f) return;
            Vector3 levelVelocity = Vector3.ProjectOnPlane(Body.linearVelocity, Vector3.up);
            float speed = levelVelocity.magnitude;
            float authority = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6f, 20f, speed));
            if (authority <= 0f) return;

            const float maxYawRate = .24f; // 13.75 degrees/second
            float targetRate = command * maxYawRate;
            float currentRate = Vector3.Dot(Body.angularVelocity, Vector3.up);
            float correction = Mathf.Clamp(6f * (targetRate - currentRate), -1.6f, 1.6f);
            Body.AddTorque(Vector3.up * (authority * correction), ForceMode.Acceleration);

            // Curve the velocity as well as turning the fuselage; no speed boost.
            Vector3 lateral = Vector3.Cross(Vector3.up, levelVelocity / speed);
            Body.AddForce(lateral * (authority * Mathf.Clamp(targetRate * speed, -3f, 3f)),
                ForceMode.Acceleration);
        }

        private void EaseGlideTouchdown(Vector3 aeroForce)
        {
            const float approachHeight = 16f;
            const float wheelHeight = .91f;
            const float touchdownSpeed = .85f;
            const float flareDeceleration = 1.0f;
            Vector3 up = Vector3.up;
            int count = Physics.RaycastNonAlloc(Body.position + up * .3f, -up, groundHits,
                approachHeight + wheelHeight + .3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float clearance = float.PositiveInfinity;
            for (int i = 0; i < count; ++i)
            {
                RaycastHit hit = groundHits[i];
                if (hit.rigidbody == Body || Vector3.Dot(hit.normal, up) < .92f) continue;
                clearance = Mathf.Min(clearance, hit.distance - .3f - wheelHeight);
            }
            if (clearance >= approachHeight) return;
            float descent = Vector3.Dot(Body.linearVelocity, up);
            if (descent > .2f || Body.linearVelocity.sqrMagnitude < 64f) return;

            // Gently converge on a stopping-distance flare profile near the terrain.
            float envelope = Mathf.Sqrt(touchdownSpeed * touchdownSpeed +
                2f * flareDeceleration * Mathf.Max(0f, clearance));
            float blend = Mathf.SmoothStep(0f, 1f, 1f - clearance / approachHeight);
            float targetAccel = Mathf.Clamp(3.2f * (-envelope - descent), 0f, 5f);
            float naturalAccel = Vector3.Dot(aeroForce / Body.mass + Physics.gravity, up);
            float flare = Mathf.Clamp(targetAccel - naturalAccel, 0f, 13f);
            // Yield back to gravity/contact as the wheels take the load.
            float wheelBlend = Mathf.SmoothStep(.35f, 1f, Mathf.InverseLerp(-.12f, .34f, clearance));
            if (descent < -envelope)
                Body.AddForce(up * (blend * wheelBlend * flare), ForceMode.Acceleration);

            Vector3 forward = Vector3.ProjectOnPlane(Body.rotation * Vector3.forward, up).normalized;
            if (forward.sqrMagnitude < .01f) return;
            Vector3 targetForward = (forward + .07f * up).normalized;
            Vector3 targetUp = Vector3.ProjectOnPlane(up, targetForward).normalized;
            Vector3 leveling = Vector3.Cross(Body.rotation * Vector3.up, targetUp);
            Vector3 horizontalSpin = Vector3.ProjectOnPlane(Body.angularVelocity, up);
            Vector3 assist = Vector3.ClampMagnitude(3.8f * leveling - 2.4f * horizontalSpin, 1.35f);
            Body.AddTorque(assist * blend, ForceMode.Acceleration);
        }
    }
}
