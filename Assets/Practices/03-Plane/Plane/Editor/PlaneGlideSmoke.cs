using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityAssignments.Plane;

[InitializeOnLoad]
public static class PlaneGlideSmoke
{
    private const string Active = "UnityAssignments.Plane.GlideSmoke";
    private static PlaneController plane;
    private static double deadline;
    private static float bankMax, pitchMax, startAltitude, startSpeed;
    private static bool initialized, segmentChecked, touched;
    private static float previousDescent, reboundMax, touchTime;

    static PlaneGlideSmoke() { EditorApplication.update += Check; }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Practices/03-Plane/Scenes/PlaneGlideLesson.unity");
        SessionState.SetBool(Active, true);
        EditorApplication.EnterPlaymode();
    }

    private static void Check()
    {
        if (!SessionState.GetBool(Active, false) || !EditorApplication.isPlaying) return;

        if (!initialized)
        {
            initialized = true;
            plane = Object.FindFirstObjectByType<PlaneController>();
            if (!plane || !plane.IsGlideLesson || !plane.Body ||
                plane.GetComponentsInChildren<AeroSurface>().Length != 4 ||
                plane.GetComponentsInChildren<Collider>().Length != 8)
            {
                Done(false, "Scene must start with one controller, one active body, and four surfaces.");
                return;
            }

            startAltitude = plane.Body.position.y;
            startSpeed = plane.Body.linearVelocity.magnitude;
            if (Mathf.Abs(startAltitude - 300f) > 2f || Mathf.Abs(startSpeed - 45f) > 1.5f)
            {
                Done(false, $"Unexpected start: {startAltitude:0.00} m, {startSpeed:0.00} m/s.");
                return;
            }

            Time.timeScale = 3f;
            deadline = EditorApplication.timeSinceStartup + 40d;
        }
        if (EditorApplication.timeSinceStartup > deadline)
        {
            Done(false, "Timed out before 15 simulation seconds.");
            return;
        }

        Rigidbody body = plane.Body;
        Vector3 e = body.rotation.eulerAngles;
        if (!segmentChecked)
        {
            bankMax = Mathf.Max(bankMax, Mathf.Abs(Mathf.DeltaAngle(0f, e.z)));
            pitchMax = Mathf.Max(pitchMax, Mathf.Abs(Mathf.DeltaAngle(0f, e.x)));
            if (plane.Thrust != 0f || plane.Throttle != 0f || bankMax >= 60f || pitchMax >= 45f || body.position.y <= 1f)
            {
                Done(false, "Unexpected thrust or attitude in the first 15 seconds.");
                return;
            }
            if (plane.GlideElapsed < 15f) return;
            if (!(body.position.y < startAltitude - 3f && body.linearVelocity.magnitude < startSpeed - 1f))
            {
                Done(false, "The passive approach did not lose height and speed.");
                return;
            }
            segmentChecked = true;
        }

        if (!touched)
        {
            var wheels = body.GetComponentsInChildren<SphereCollider>();
            foreach (var wheel in wheels)
            {
                Vector3 center = wheel.transform.TransformPoint(wheel.center);
                var hits = Physics.RaycastAll(center, Vector3.down, wheel.radius+.075f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (System.Array.Exists(hits, h => h.rigidbody != body))
                {
                    if (Mathf.Max(-previousDescent, -body.linearVelocity.y) > 3.2f)
                    {
                        Done(false, $"Touchdown too abrupt, vertical speed {previousDescent:0.00} m/s.");
                        return;
                    }
                    touched = true;
                    touchTime = Time.time;
                    Debug.Log($"PLANE_GLIDE_TOUCHDOWN {previousDescent:0.00} m/s");
                    break;
                }
            }
            previousDescent = body.linearVelocity.y;
            return;
        }

        reboundMax = Mathf.Max(reboundMax, body.linearVelocity.y);
        if (Time.time - touchTime < 2f) return;
        Done(reboundMax < 2.5f && plane.Thrust == 0f, $"Touchdown at {touchTime:0.0}s, rebound velocity {reboundMax:0.00} m/s, no thrust.");
    }

    private static void Done(bool passed, string message)
    {
        SessionState.SetBool(Active, false);
        if (passed) Debug.Log("PLANE_GLIDE_PASS " + message);
        else Debug.LogError("PLANE_GLIDE_FAIL " + message);
        EditorApplication.Exit(passed ? 0 : 1);
    }
}
