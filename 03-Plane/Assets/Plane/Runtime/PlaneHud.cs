using UnityEngine;
using UnityEngine.InputSystem;

namespace UnityAssignments.Plane
{
    public sealed class PlaneHud : MonoBehaviour
    {
        [SerializeField] private PlaneController plane;
        [SerializeField] private Transform followCamera, cockpit;
        private GUIStyle title, row, notes, alert;
        private bool inside, cameraKey;
        private Vector3 cameraVelocity;

        private void LateUpdate()
        {
            if (!plane || !followCamera) return;
            bool key = Keyboard.current != null && Keyboard.current.cKey.isPressed;
            if (key && !cameraKey) { inside = !inside; cameraVelocity = Vector3.zero; }
            cameraKey = key;
            Transform airframe = plane.transform;
            if (inside && cockpit)
            {
                followCamera.SetPositionAndRotation(cockpit.position, cockpit.rotation);
                return;
            }
            Vector3 forward = airframe.forward;
            Vector3 heading = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            if (heading.sqrMagnitude < .1f) heading = Vector3.forward;
            Vector3 next = airframe.position - heading * 8.3f + Vector3.up * 3.2f;
            followCamera.position = Vector3.SmoothDamp(followCamera.position, next, ref cameraVelocity, .18f);
            followCamera.LookAt(airframe.position + forward * 2.4f);
        }

        private void OnGUI()
        {
            if (!plane || !plane.Body) return;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 23, fontStyle = FontStyle.Bold };
                row = new GUIStyle(GUI.skin.label) { fontSize = 16 };
                notes = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
                alert = new GUIStyle(title);
                title.normal.textColor = new Color(.53f, .88f, 1f);
                row.normal.textColor = Color.white;
                notes.normal.textColor = new Color(.77f, .84f, .9f);
                alert.normal.textColor = new Color(1f, .46f, .30f);
            }
            float w = Mathf.Min(Screen.width - 30f, 480f);
            GUI.color = new Color(.028f, .065f, .102f, .94f);
            GUI.DrawTexture(new Rect(15f, 15f, w, 221f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(29, 22, w - 24, 31), plane.IsGlideLesson ? $"GLIDE LESSON / {plane.GlideElapsed:0.0}s" : "03 / KUKURUZNIK", title);
            Vector3 v = plane.Body.linearVelocity;
            Vector3 e = plane.Body.rotation.eulerAngles;
            GUI.Label(new Rect(29, 57, w - 22, 23), $"Speed {v.magnitude:0.0} m/s  /  {v.magnitude * 3.6f:0} km/h   ·   AoA {plane.AngleOfAttack:+0.0;-0.0;0.0}°", row);
            GUI.Label(new Rect(29, 80, w - 22, 23), $"Thrust {plane.Thrust / 1000f:0.00} kN  ·  Lever {plane.Throttle:P0}  ·  V/S {v.y:+0.0;-0.0;0.0} m/s", row);
            GUI.Label(new Rect(29, 103, w - 22, 23), $"Bank {Mathf.DeltaAngle(0f, e.z):+0.0;-0.0;0.0}°  ·  Pitch {-Mathf.DeltaAngle(0f, e.x):+0.0;-0.0;0.0}°  ·  Heading {e.y:000}°", row);
            GUI.Label(new Rect(29, 126, w - 22, 24), $"Load {plane.LoadFactor:+0.00;-0.00;0.00} g   ·   Altitude {plane.Body.position.y:0.0} m", row);
            if (plane.Stalled && plane.Body.position.y > 4f)
                GUI.Label(new Rect(29, 151, w - 22, 32), "STALL  /  LOWER NOSE + POWER", alert);
            string hints = plane.IsGlideLesson
                ? "No pilot input or thrust · Start: 45 m/s at 300 m\nWatch altitude, speed, bank and pitch · C camera · R reset"
                : "W / S pitch down / up   ·   A / D bank   ·   Q / E yaw\nShift / Ctrl throttle   ·   C camera   ·   R reset";
            GUI.Label(new Rect(29, 183, w - 22, 51), hints, notes);
        }
    }
}
