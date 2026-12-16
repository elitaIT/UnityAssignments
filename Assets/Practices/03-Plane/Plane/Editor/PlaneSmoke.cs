using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityAssignments.Plane;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class PlaneSmoke
{
    private const string Active = "UnityAssignments.Plane.Smoke";
    private static IEnumerator<float> steps;
    private static Keyboard keyboard;
    private static float continueAt;
    private static double wallDeadline;
    private static int assertions;


    static PlaneSmoke() { EditorApplication.update += Boot; }

    private static void Boot()
    {
        if(!SessionState.GetBool(Active,false)||!EditorApplication.isPlaying||steps!=null) return;
        try { Start(); } catch(Exception e) { Done("PLANE_SMOKE_FAIL " + e,1); }
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene(PlaneSceneBuilder.ScenePath);
        SessionState.SetBool(Active,true);
        EditorApplication.EnterPlaymode();
    }
    private static void Start()
    {
        if(!EditorApplication.isPlaying || steps!=null) return;
        Debug.Log("PLANE_SMOKE_STARTED"); keyboard=InputSystem.AddDevice<Keyboard>();
        keyboard.MakeCurrent();
        Time.timeScale=2.8f;
        Application.targetFrameRate=100;
        steps=Verify();
        continueAt=Time.time+.2f;
        wallDeadline=EditorApplication.timeSinceStartup+65;
        new GameObject("Plane Play Mode test runner").AddComponent<PlaneSmokeDriver>();
    }

    internal static void Tick()
    {
        try
        {
            if(EditorApplication.timeSinceStartup > wallDeadline) throw new TimeoutException("Play Mode timeout");
            if(Time.time < continueAt) return;
            if(!steps.MoveNext())
            {
                Done("PLANE_SMOKE_PASS "+assertions+" checks",0);
                return;
            }
            continueAt=Time.time+steps.Current;
        }
        catch(Exception e) { Done("PLANE_SMOKE_FAIL "+e,1); }
    }

    private static void Done(string message,int code)
    {
        SessionState.SetBool(Active,false);

        if(keyboard!=null) InputSystem.RemoveDevice(keyboard);
        if(code==0) Debug.Log(message); else Debug.LogError(message);
        EditorApplication.Exit(code);
    }

    private static void Need(bool condition,string message)
    {
        assertions++;
        if(!condition) throw new InvalidOperationException(message);
    }

    private static void Keys(params Key[] keys)
    {
        keyboard.MakeCurrent();
        InputState.Change(keyboard,new KeyboardState(keys),InputUpdateType.Dynamic);
    }

    private static string StateLine(Rigidbody b,PlaneController plane)
        => $"position={b.position} velocity={b.linearVelocity} euler={b.rotation.eulerAngles} AoA={plane.AngleOfAttack:F1} stall={plane.Stalled} power={plane.Throttle:F2} thrust={plane.Thrust:F0}";
    private static float Pitch(Rigidbody b) => -Mathf.DeltaAngle(0f,b.rotation.eulerAngles.x);
    private static float Roll(Rigidbody b) => Mathf.Abs(Mathf.DeltaAngle(0f,b.rotation.eulerAngles.z));
    private static float Heading(Rigidbody b) => Mathf.Abs(Mathf.DeltaAngle(0f,b.rotation.eulerAngles.y));

    private static IEnumerator<float> Verify()
    {
        var plane=Object.FindFirstObjectByType<PlaneController>();
        Need(plane && Object.FindFirstObjectByType<PlaneHud>() && Object.FindFirstObjectByType<PlaneEngine>(),"Required modules missing");
        var b=plane.Body;
        Need(b.mass==500f && b.linearDamping>=.02f && b.angularDamping<=.2f &&
            b.interpolation==RigidbodyInterpolation.Interpolate && b.collisionDetectionMode==CollisionDetectionMode.ContinuousDynamic,"Rigidbody setup");
        Need(b.inertiaTensor.x>1000&&b.centerOfMass.y<0f,"Explicit center of mass/inertia");
        var surfaces=plane.GetComponentsInChildren<AeroSurface>();
        Need(surfaces.Length==4,"Expected four surfaces");
        foreach(var surf in surfaces)
        {
            surf.Coefficients(15f,out float liftPeak,out float dragPeak);
            surf.Coefficients(30f,out float liftStalled,out float dragStalled);
            Need(liftStalled<liftPeak && dragStalled>dragPeak,"Wrong post-stall coefficients");
        }
        var colliders = b.GetComponentsInChildren<Collider>();
        Need(colliders.Length==8 && colliders.Count(c=>c.name.EndsWith("fabric wing") && c is BoxCollider)==4,
            "Expected four physical wing boxes plus fuselage and three wheels");

        Keys(Key.LeftShift);
        var map=AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Practices/03-Plane/Plane/PlaneControls.inputactions").FindActionMap("Plane");
        var throttleAction=map.FindAction("Throttle");
        Debug.Log($"PLANE_INPUT keyboard={keyboard.leftShiftKey.isPressed} map={map.enabled} action={throttleAction.ReadValue<float>()} controls={string.Join(",",throttleAction.controls.Select(c=>c.path))}");
        yield return .12f;
        Debug.Log($"PLANE_INPUT_KEY keyboard={keyboard.leftShiftKey.isPressed} action={throttleAction.ReadValue<float>()}");
        float start=Time.time;
        while(b.linearVelocity.z<26f && Time.time-start<14f) yield return .12f;
        Debug.Log("PLANE_GROUND "+StateLine(b,plane));
        Need(plane.Throttle>.95f && plane.Thrust>2000f,"Throttle/action not active");
        Need(b.linearVelocity.z>24f && b.position.y<1.6f && Mathf.Abs(b.position.x)<1.8f &&
            Heading(b)<5f,"Ground roll failed or wandered: "+StateLine(b,plane));

        Vector3 runwayPoint=b.position;
        Keys(Key.S);
        yield return .35f;
        Debug.Log("PLANE_PULL "+StateLine(b,plane));
        Need(Pitch(b)>4f,"Elevator did not raise nose: "+StateLine(b,plane));
        Keys();
        yield return 2.8f;
        Debug.Log("PLANE_CLIMB "+StateLine(b,plane));
        Need(b.position.y>runwayPoint.y+1.5f&&b.linearVelocity.y>.35f,
            "No sustained runway takeoff: "+StateLine(b,plane));
        float firstHeight=b.position.y;
        yield return 3.0f;
        Debug.Log("PLANE_NEUTRAL "+StateLine(b,plane));
        Need(b.position.y>firstHeight+.5f && Roll(b)<12f && Mathf.Abs(Pitch(b))<38f,
            "Unstable hands-off climb: "+StateLine(b,plane));
        Need(plane.LoadFactor>.45f && plane.LoadFactor<1.85f,"Hands-off load factor not reasonable");

        Keys(Key.D); yield return .37f;
        Need(Mathf.DeltaAngle(0f,b.rotation.eulerAngles.z)<-3f,"Aileron did not bank right");
        Keys(Key.A); yield return .68f;
        Need(Mathf.DeltaAngle(0f,b.rotation.eulerAngles.z)>-12f,"Opposite aileron did not counter bank");
        Keys(Key.E); yield return .35f;
        Need(b.angularVelocity.y>.018f,"Rudder did not yaw right");
        Keys(); yield return .10f;

        // A held key must still turn after the initial rudder impulse.
        b.position = new Vector3(0, 130, 120);
        b.rotation = Quaternion.identity;
        b.linearVelocity = Vector3.forward * 32f;
        b.angularVelocity = Vector3.zero;
        Keys(Key.E);
        yield return 1f;
        float heading1 = b.rotation.eulerAngles.y;
        yield return 2f;
        float rightChange = Mathf.DeltaAngle(heading1,b.rotation.eulerAngles.y);
        Need(rightChange > 5f,"Holding E stopped turning: "+rightChange);
        b.position = new Vector3(0, 130, 120);
        b.rotation = Quaternion.identity;
        b.linearVelocity = Vector3.forward * 32f;
        b.angularVelocity = Vector3.zero;
        Keys(Key.Q);
        yield return 1f;
        heading1 = b.rotation.eulerAngles.y;
        yield return 2f;
        float leftChange = Mathf.DeltaAngle(heading1,b.rotation.eulerAngles.y);
        Need(leftChange < -5f,"Holding Q stopped turning: "+leftChange);
        Debug.Log($"PLANE_SUSTAINED_YAW E={rightChange:0.00}, Q={leftChange:0.00} degrees after initial second");
        Keys();

        // Separate, repeatable high-altitude stall demo to leave room for recovery.
        Keys(Key.LeftCtrl); yield return 2.0f;
        b.position=new Vector3(0,160,150);
        b.rotation=Quaternion.Euler(-23f,0f,0f);
        b.linearVelocity=new Vector3(0f,0f,15f);
        b.angularVelocity=Vector3.zero;
        Keys(Key.S); yield return .17f;
        Debug.Log("PLANE_STALL "+StateLine(b,plane));
        Need(plane.Stalled,"Expected the wing to stall: "+StateLine(b,plane));
        Keys(); yield return .43f;
        Need(b.linearVelocity.y<-.3f,"A stalled plane should lose height");
        Keys(Key.W,Key.LeftShift); yield return .53f;
        Keys(Key.LeftShift); yield return 3.1f;
        Debug.Log("PLANE_RECOVERY "+StateLine(b,plane));

        Need(!plane.Stalled&&b.linearVelocity.magnitude>23f&&b.position.y>75f,
            "The aircraft did not recover attached flow: "+StateLine(b,plane));

        // Pull out gently to keep angle of attack below the stall threshold.
        float pullOutDeadline=Time.time+5.0f;
        while(b.linearVelocity.y<-.8f && Time.time<pullOutDeadline)
        {
            float pitchSpeed=b.angularVelocity.x;
            if(plane.AngleOfAttack<7f && pitchSpeed>-.65f)
                Keys(Key.S,Key.LeftShift);
            else if(plane.AngleOfAttack>10.9f || pitchSpeed < -1.05f)
                Keys(Key.W,Key.LeftShift);
            else Keys(Key.LeftShift);
            yield return .07f;
        }
        Debug.Log("PLANE_PULL_OUT "+StateLine(b,plane));
        Need(!plane.Stalled&&b.linearVelocity.y>=-.8f&&b.position.y>45f,
            "Could not safely finish the pull-out: "+StateLine(b,plane));
        Keys(); yield return .08f;
        Keys(Key.R); yield return .32f;
        Need(b.position.magnitude<1.35f&&b.linearVelocity.magnitude<2f&&plane.Throttle==0f,"Reset failed");
        Keys(); yield return .08f;
        Transform view=Camera.main.transform;
        Keys(Key.C); yield return .22f;
        Need(Vector3.Distance(view.position,plane.transform.Find("Cockpit eye").position)<.18f,"Cockpit switch failed");
    }
}

public sealed class PlaneSmokeDriver : MonoBehaviour
{
    private void Update() => PlaneSmoke.Tick();
}
