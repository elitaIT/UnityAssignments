using System;
using System.Collections.Generic;
using System.Linq;
using SimulationCourse;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class DroneSmoke
{
    private const string ActiveKey = "Practicum.DroneSmoke.Active";
    private const string IndexKey = "Practicum.DroneSmoke.Index";
    private static readonly string[] Scenes = { "DroneManual", "DroneAutoLevel", "DroneGateCourse" };
    private static Keyboard keyboard;
    private static IEnumerator<float> steps;
    private static float continueAt;
    private static double wallDeadline;
    private static int expectedPhysicsSteps; private static bool phaseStarted;

    static DroneSmoke()
    {
        if (!SessionState.GetBool(ActiveKey, false)) return;
        Hook();
        if (EditorApplication.isPlaying) EditorApplication.delayCall += StartPhase;
    }

    private static void Hook()
    {
        EditorApplication.playModeStateChanged -= StateChanged;
        EditorApplication.playModeStateChanged += StateChanged;
        EditorApplication.update -= RecoverStartup;
        EditorApplication.update += RecoverStartup;
    }

    public static void Run()
    {
        SessionState.SetBool(ActiveKey, true);
        SessionState.SetInt(IndexKey, 0);
        Hook();
        OpenCurrent();
    }

    private static void OpenCurrent()
    {
        int i = SessionState.GetInt(IndexKey, 0);
        EditorSceneManager.OpenScene("Assets/Practices/02-DroneGateCourse/Scenes/" + Scenes[i] + ".unity");
        EditorApplication.EnterPlaymode();
    }

    private static void StateChanged(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(ActiveKey, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
            EditorApplication.delayCall += StartPhase;
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            int next = SessionState.GetInt(IndexKey, 0) + 1;
            if (next == Scenes.Length)
            {
                SessionState.SetBool(ActiveKey, false);
                Debug.Log("DRONE_SMOKE_ALL_PASS");
                EditorApplication.Exit(0);
            }
            else
            {
                SessionState.SetInt(IndexKey, next);
                EditorApplication.delayCall += OpenCurrent;
            }
        }
    }

    private static void RecoverStartup()
    {
        if (SessionState.GetBool(ActiveKey, false) && EditorApplication.isPlaying && !phaseStarted)
            StartPhase();
    }

    private static void StartPhase()
    {
        if (!EditorApplication.isPlaying || phaseStarted) return; phaseStarted = true;
        try
        {
            keyboard = InputSystem.AddDevice<Keyboard>();
            keyboard.MakeCurrent();
            Time.timeScale = 1.6f;
            Application.targetFrameRate = 100;
            var body = GameObject.Find("Drone").GetComponent<Rigidbody>();
            steps = FullScene(body);
            continueAt = Time.time + 0.15f;
            wallDeadline = EditorApplication.timeSinceStartup + 48;
            expectedPhysicsSteps = 0;
            EditorApplication.update += Tick;
        }
        catch (Exception ex) { Fail(ex); }
    }

    private static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > wallDeadline)
                throw new TimeoutException("Play Mode smoke timeout.");
            if (Time.time < continueAt) return;
            if (!steps.MoveNext())
            {
                string name = SceneManager.GetActiveScene().name;
                Debug.Log("DRONE_SMOKE_PASS " + name + " assertions=" + expectedPhysicsSteps);
                EditorApplication.update -= Tick;
                InputSystem.RemoveDevice(keyboard);
                steps = null;
                Time.timeScale = 1f;
                EditorApplication.ExitPlaymode();
                return;
            }
            continueAt = Time.time + steps.Current;
        }
        catch (Exception ex) { Fail(ex); }
    }

    private static void Fail(Exception e)
    {
        EditorApplication.update -= Tick;
        SessionState.SetBool(ActiveKey, false);
        Debug.LogError("DRONE_SMOKE_FAIL " + e);
        EditorApplication.Exit(1);
    }

    private static void Assert(bool condition, string message)
    {
        expectedPhysicsSteps++;
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Keys(params Key[] keys)
    {
        keyboard.MakeCurrent();
        InputState.Change(keyboard, new KeyboardState(keys), InputUpdateType.Dynamic);
    }

    private static void Pose(Rigidbody rb, Vector3 position, Vector3 velocity)
    {
        rb.position = position;
        rb.rotation = Quaternion.identity;
        rb.linearVelocity = velocity;
        rb.angularVelocity = Vector3.zero;
        rb.WakeUp();
    }

    private static float Tilt(Rigidbody rb) => Vector3.Angle(rb.rotation * Vector3.up, Vector3.up);

    private static IEnumerator<float> FullScene(Rigidbody rb)
    {
        var steps = SceneManager.GetActiveScene().name == "DroneGateCourse" ? Course(rb) : Flight(rb);
        while (steps.MoveNext()) yield return steps.Current;

        var boxes = rb.GetComponentsInChildren<BoxCollider>();
        Assert(boxes.Length == 3 && boxes.Count(box => box.transform == rb.transform) == 1,
            "Expected a body box and 2 landing rails");
        var rails = boxes.Where(box => box.transform != rb.transform).ToArray();
        Assert(rails.All(box => box.attachedRigidbody == rb && !box.isTrigger &&
            Mathf.Abs(box.transform.localPosition.y - box.size.y * 0.5f + .3231f) < .001f),
            "Landing rail collider placement or attachment incorrect");
        Assert(Physics.Raycast(new Vector3(.85f,5f,0), Vector3.down, out var ground, 12f,
            ~0, QueryTriggerInteraction.Ignore), "Landing test: no ground surface");
        Pose(rb, new Vector3(0, ground.point.y + .63f, 0), Vector3.zero);
        Keys(Key.LeftCtrl); yield return .72f;
        float clearance = rb.position.y - ground.point.y;
        Assert(Mathf.Abs(clearance - .3231f) < .035f && Tilt(rb) < 4f && Mathf.Abs(rb.linearVelocity.y) < .35f,
            "Landing did not settle on feet: clearance=" + clearance + " tilt=" + Tilt(rb) + " vy=" + rb.linearVelocity.y);
        Keys(Key.Space); yield return .27f;
        Assert(rb.position.y - ground.point.y > .39f && rb.linearVelocity.y > .75f, "Takeoff after landing failed");
        Keys();
        Debug.Log("DRONE_LANDING_FEET_PASS clearance=" + clearance);
    }

    private static IEnumerator<float> Flight(Rigidbody rb)
    {
        bool stable = rb.TryGetComponent<DroneAutoLevel>(out _);
        Assert(stable == (SceneManager.GetActiveScene().name == "DroneAutoLevel"), "Wrong component set");
        Assert(UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Length == 1, "Expected one rigidbody");
        Assert(rb.mass == 1f && rb.angularDamping == 1f && rb.useGravity && !rb.isKinematic
            && rb.constraints == RigidbodyConstraints.None && rb.interpolation == RigidbodyInterpolation.Interpolate, "Rigid body settings mismatch");
        Keys(); yield return .55f;
        Assert(Mathf.Abs(rb.position.y - 2f) < .02f && Tilt(rb) < .1f, "Hover failed");
        Keys(Key.Space); yield return .32f;
        Assert(rb.linearVelocity.y > 1f && rb.position.y > 2.12f, "Space did not climb; vy=" + rb.linearVelocity.y + " y=" + rb.position.y + " thrust=" + rb.GetComponent<DroneLift>().CurrentThrust + " device=" + keyboard.enabled + " key=" + keyboard.spaceKey.isPressed);
        Keys(); yield return .08f;
        Pose(rb, new Vector3(0, 3f, 0), Vector3.zero);
        Keys(Key.LeftCtrl); yield return .26f;
        Assert(rb.linearVelocity.y < -1f && rb.position.y < 2.95f, "Ctrl did not descend");
        Keys(); yield return .08f;
        Pose(rb, new Vector3(0, 4f, 0), Vector3.zero);
        Keys(Key.W); yield return .36f;
        Assert((rb.rotation * Vector3.forward).y < -.08f && rb.linearVelocity.z > .1f, "W did not pitch forward");
        Keys(); yield return stable ? 4.1f : .7f;
        Assert(stable ? Tilt(rb) < 3f : Tilt(rb) > 10f, "Wrong leveling behavior after W");
        Assert(rb.position.z > .2f && rb.position.y < 3.995f, "Tilt did not move forward and lose altitude");
        Debug.Log("DRONE_W_RELEASE stable=" + stable + " tilt=" + Tilt(rb) + " pos=" + rb.position);
        Pose(rb, new Vector3(0, 3f, 0), Vector3.zero);
        Keys(Key.S); yield return .28f;
        Assert((rb.rotation * Vector3.forward).y > .08f, "S did not pitch back");
        Keys(); yield return .08f;
        Pose(rb, new Vector3(0, 3f, 0), Vector3.zero);
        Keys(Key.A); yield return .33f;
        Assert((rb.rotation * Vector3.up).x < -.07f && rb.linearVelocity.x < -.08f, "A did not roll left");
        Keys(); yield return stable ? 4.1f : .6f;
        Assert(stable ? Tilt(rb) < 3f : Tilt(rb) > 10f, "Wrong leveling behavior after A");
        Pose(rb, new Vector3(0, 3f, 0), Vector3.zero);
        Keys(Key.D); yield return .30f;
        Assert((rb.rotation * Vector3.up).x > .075f, "D did not roll right");
        Keys(); yield return .08f;
        Pose(rb, new Vector3(0, 2f, 0), Vector3.zero);
        Keys(Key.Q); yield return .43f;
        Assert((rb.rotation * Vector3.forward).x < -.08f && Tilt(rb) < 1f, "Q yaw blocked");
        Keys(); yield return .08f;
        Pose(rb, new Vector3(0, 2f, 0), Vector3.zero);
        Keys(Key.E); yield return .43f;
        Assert((rb.rotation * Vector3.forward).x > .08f && Tilt(rb) < 1f, "E yaw blocked");
        Keys(); yield return .08f;
    }

    private static IEnumerator<float> Course(Rigidbody rb)
    {
        var course = UnityEngine.Object.FindFirstObjectByType<GateCourse>();
        var gates = course.GetComponentsInChildren<Gate>().OrderBy(g => g.Index).ToArray();
        Assert(gates.Length == 5 && gates.Select(g => g.transform.position.y).Distinct().Count() == 5, "Course geometry not as specified");
        Assert(gates.All(g => g.GetComponent<BoxCollider>().isTrigger && g.GetComponentsInChildren<Collider>().Length == 5), "Gate bars/triggers missing");
        var level = rb.GetComponent<DroneAutoLevel>();
        Assert(level && level.enabled, "Course auto level must default on");
        Keys(Key.Tab); yield return .15f;
        Assert(!level.enabled, "Tab did not disable assistance");
        Keys(); yield return .07f;
        Keys(Key.Tab); yield return .15f;
        Assert(level.enabled, "Tab did not re-enable assistance");
        Keys(); yield return .07f;

        Vector3 next = gates[1].transform.position;
        Pose(rb, next - Vector3.forward * 1.3f, Vector3.forward * 4f);
        yield return .68f;
        Assert(course.Passed == 0, "Out-of-order gate scored");
        Vector3 first = gates[0].transform.position;
        Pose(rb, first + Vector3.forward * 1.3f, -Vector3.forward * 4f);
        yield return .68f;
        Assert(course.Passed == 0, "Backward pass scored");

        Pose(rb, first - Vector3.forward * 1.3f + Vector3.right * 2.40f, Vector3.forward * 4f);
        yield return .72f;
        Assert(course.Passed == 0 && rb.linearVelocity.z < 3.5f, "Side contact not rejected or not detected");

        Keys(Key.R); yield return .18f;
        Assert(Vector3.Distance(rb.position, new Vector3(0,2,0)) < .03f && course.Passed == 0, "R did not reset");
        Keys(); yield return .07f;

        Pose(rb, new Vector3(0,2.7f,4f), Vector3.forward * 7f);
        yield return 2.0f;
        Assert(course.Passed == 1 && course.Elapsed > 0f, "First forward flight did not score");
        yield return 8.3f;
        Assert(course.Passed == 5 && course.Finished && course.Elapsed > 6f, "Continuous flight through all five failed: " + course.Passed);
        float elapsed = course.Elapsed;
        yield return .40f;
        Assert(Mathf.Abs(course.Elapsed - elapsed) < .0001f, "Timer did not stop");
        Debug.Log("DRONE_COURSE_TIME " + elapsed);

        Keys(Key.R); yield return .16f;
        Keys(); yield return .08f;
        Assert(course.Passed == 0 && Vector3.Distance(rb.position, new Vector3(0,2,0)) < .03f, "Second course run did not reset");
        var controls = new List<Key>(2);
        float started = Time.time;
        while (!course.Finished && Time.time - started < 24f)
        {
            controls.Clear();
            float speedDemand = 6.1f - rb.linearVelocity.z;
            float pitch = -Mathf.Asin(Mathf.Clamp((rb.rotation * Vector3.forward).y, -1f, 1f));
            float targetPitch = Mathf.Clamp(speedDemand * .14f, -.3f, .43f);
            if (pitch < targetPitch - .045f) controls.Add(Key.W);
            if (pitch > targetPitch + .045f) controls.Add(Key.S);

            float climbDemand = (2.7f - rb.position.y) * 1.9f - rb.linearVelocity.y;
            if (climbDemand > .20f) controls.Add(Key.Space);
            if (climbDemand < -.20f) controls.Add(Key.LeftCtrl);
            Keys(controls.ToArray());
            yield return .08f;
        }
        Keys();
        Assert(course.Finished && course.Passed == 5,
            "Keyboard-only flight failed: " + course.Passed + " position=" + rb.position);
        Debug.Log("DRONE_COURSE_KEYBOARD_5_OF_5 time=" + course.Elapsed);

    }
}
