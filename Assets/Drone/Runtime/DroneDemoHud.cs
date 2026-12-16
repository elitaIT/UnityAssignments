using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class DroneDemoHud : MonoBehaviour
    {
        [SerializeField] private string sceneTitle;
        [SerializeField] private GateCourse course;
        private Rigidbody body;
        private DroneLift lift;
        private DroneAutoLevel level;
        private Vector3 start;
        private Quaternion initialRotation;
        private bool resetHeld, toggleHeld;
        private GUIStyle titleStyle, dataStyle, helperStyle;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            lift = GetComponent<DroneLift>();
            level = GetComponent<DroneAutoLevel>();
            start = body.position;
            initialRotation = body.rotation;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                resetHeld = toggleHeld = false;
                return;
            }
            bool reset = keyboard.rKey.isPressed;
            bool toggle = keyboard.tabKey.isPressed;
            if (reset && !resetHeld)
            {
                body.position = start;
                body.rotation = initialRotation;
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.WakeUp();
                if (course) course.ResetCourse();
            }
            if (course && level && toggle && !toggleHeld) level.enabled = !level.enabled;
            resetHeld = reset;
            toggleHeld = toggle;
        }

        private void OnCollisionEnter(Collision hit) => ReportGateContact(hit);
        private void OnCollisionStay(Collision hit) => ReportGateContact(hit);

        private void ReportGateContact(Collision hit)
        {
            if (!course) return;
            var gate = hit.collider.GetComponentInParent<Gate>();
            if (gate) gate.RegisterContact();
        }

        private void OnGUI()
        {
            titleStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 23, fontStyle = FontStyle.Bold };
            dataStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
            helperStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
            titleStyle.normal.textColor = new Color(0.49f, 0.89f, 1f);
            dataStyle.normal.textColor = Color.white;
            helperStyle.normal.textColor = new Color(0.76f, 0.84f, 0.9f);
            float width = Mathf.Min(Screen.width - 30f, 490f);
            float height = course ? 169f : 139f;
            var panel = new Rect(15f, 15f, width, height);
            GUI.color = new Color(0.025f, 0.07f, 0.11f, 0.92f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(30, 22, width - 25, 30), sceneTitle, titleStyle);
            GUI.Label(new Rect(30, 57, width - 25, 24),
                $"Y {body.position.y:0.00} m   |   Tilt {Vector3.Angle(transform.up, Vector3.up):0.0}°   |   Speed {body.linearVelocity.magnitude:0.0} m/s", dataStyle);
            GUI.Label(new Rect(30, 80, width - 25, 24),
                $"Thrust {lift.CurrentThrust:0.0} m/s²   |   Auto-level: {(level && level.enabled ? "ON" : "OFF")}", dataStyle);
            if (course)
                GUI.Label(new Rect(30, 104, width - 25, 24),
                    $"Gates {course.Passed}/{course.Total}    |    {course.Elapsed:0.0} s    {(course.Finished ? "   COURSE COMPLETE" : "")}", dataStyle);
            GUI.Label(new Rect(30, course ? 132 : 104, width - 25, 48),
                "W/S pitch   A/D roll   Q/E yaw   Space/Ctrl thrust\nR reset" + (course ? "   Tab toggle auto-level   Yellow = next gate" : ""), helperStyle);
        }
    }
}
