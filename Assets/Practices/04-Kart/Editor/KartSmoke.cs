using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Collections;
using UnityEngine.SceneManagement;
[InitializeOnLoad]
public static class KartSmoke
{
    const string KeyName="KartSmokeActive";
    [InitializeOnLoadMethod] static void Setup()
    {
        if(SessionState.GetBool(KeyName,false)&&EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.playModeStateChanged-=Changed;EditorApplication.playModeStateChanged+=Changed;
        }
    }
    static void Changed(PlayModeStateChange s)
    {
        if(s==PlayModeStateChange.EnteredPlayMode)
        {
            var o=new GameObject("Test Driver");
            o.AddComponent<KartSmokeDriver>();
        }
    }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Practices/04-Kart/KartLab.unity");SessionState.SetBool(KeyName,true);
        EditorApplication.playModeStateChanged-=Changed;EditorApplication.playModeStateChanged+=Changed;
        EditorApplication.delayCall += () => EditorApplication.isPlaying=true;
    }
    public static void Finish(int code){SessionState.EraseBool(KeyName);EditorApplication.Exit(code);}
}
public sealed class KartSmokeDriver:MonoBehaviour
{
    Keyboard keyboard;
    IEnumerator Set(params Key[] keys)
    {
        keyboard.MakeCurrent(); InputState.Change(keyboard,new KeyboardState(keys),InputUpdateType.Dynamic);
        yield return null;
    }
    IEnumerator Start()
    {
        Application.logMessageReceived+=Log;
        var k=FindFirstObjectByType<KartController>();keyboard=InputSystem.AddDevice<Keyboard>();
        Time.timeScale=8f;
        yield return new WaitForSeconds(.5f);
        if(k==null||k.Engine.Rpm<800||!k.AllGrounded){Finish(false,"initial contacts/configuration invalid");yield break;}
        yield return Set(Key.W);yield return new WaitForSeconds(12f);
        float speed=k.Speed,rpm=k.Engine.Rpm, torque=k.Engine.Torque;
        Debug.Log($"KART TEST: full throttle 12s speed={speed:F2} m/s rpm={rpm:F0} torque={torque:F1} Nm roll={k.transform.eulerAngles.z:F2}");
        if(speed<=12||speed>=25||rpm<=4000||rpm>k.config.maxRpm+1){Finish(false,"straight acceleration out of bounds");yield break;}
        yield return Set(Key.S);yield return new WaitForSeconds(4f);
        Debug.Log($"KART TEST: full braking 4s speed={k.Speed:F2} m/s longitudinal={k.ForwardSpeed:F2}");
        if(k.Speed>=1||k.ForwardSpeed<-.1f){Finish(false,"braking did not stop without reverse");yield break;}
        k.ResetKart();yield return Set(Key.W);yield return new WaitForSeconds(5);
        var start=k.transform.rotation; yield return Set(Key.W,Key.D);yield return new WaitForSeconds(1.5f);
        float angle=Quaternion.Angle(start,k.transform.rotation);
        Debug.Log($"KART TEST: turning angle={angle:F1} deg speed={k.Speed:F2} m/s");
        if(angle<15){Finish(false,"turn under 15deg");yield break;}
        k.ResetKart();yield return Set(Key.W);yield return new WaitForSeconds(5);
        yield return Set(Key.D);yield return new WaitForSeconds(.65f);
        float clean=(Mathf.Abs(k.LateralSpeeds[2])+Mathf.Abs(k.LateralSpeeds[3]))*.5f;
        k.ResetKart();yield return Set(Key.W);yield return new WaitForSeconds(5);
        yield return Set(Key.D,Key.Space);yield return new WaitForSeconds(.65f);
        float drift=(Mathf.Abs(k.LateralSpeeds[2])+Mathf.Abs(k.LateralSpeeds[3]))*.5f;
        Debug.Log($"KART TEST: rear lateral no hb={clean:F2}, with hb={drift:F2} m/s, registered handbrake={k.Handbrake}");
        if(!k.Handbrake || drift<=clean+1.5f){Finish(false,"handbrake slip test");yield break;}
        yield return Set();
        k.ResetKart();
        var gamepad=InputSystem.AddDevice<Gamepad>();
        InputState.Change(gamepad,new GamepadState{leftStick=new Vector2(.42f,.75f)},InputUpdateType.Dynamic);
        yield return new WaitForSeconds(.65f);
        bool stick=k.Engine.Throttle>.2f&&k.SteerAngle>5f;
        InputState.Change(gamepad,new GamepadState().WithButton(GamepadButton.South),InputUpdateType.Dynamic);
        yield return new WaitForSeconds(.10f);
        bool padBrake=k.Handbrake;
        InputSystem.RemoveDevice(gamepad);
        Debug.Log($"KART TEST: gamepad steering/throttle={stick} handbrake={padBrake}");
        if(!stick||!padBrake){Finish(false,"gamepad controls");yield break;}

        // Key dispatch probe and deterministic lesson/physics checks are distinct:
        // a headless input problem must not hide a failure in the simulation.
        yield return Set(Key.F2);yield return null;
        bool f2=k.Lesson==KartLesson.Chassis;
        Debug.Log($"KART LESSON TEST: F2 held={keyboard.f2Key.isPressed}, mode={k.Lesson}, switched={f2}");
        yield return Set();
        k.SelectLesson(KartLesson.Chassis);
        yield return new WaitForSeconds(.10f);
        float weight=k.StaticLoad(0)+k.StaticLoad(1)+k.StaticLoad(2)+k.StaticLoad(3);
        float expectedWeight=k.Body.mass*Physics.gravity.magnitude;
        bool loadBalance=k.Lesson==KartLesson.Chassis&&Mathf.Abs(weight-expectedWeight)<=1f;
        Debug.Log($"KART LESSON TEST: static load sum={weight:F2} N expected={expectedWeight:F2} N");

        k.SelectLesson(KartLesson.Tires);yield return Set(Key.W);yield return new WaitForSeconds(.45f);
        bool tires=k.Lesson==KartLesson.Tires&&Mathf.Abs(k.LessonTorque-k.lessonConstantTorque)<=.1f&&k.Speed>0;
        Debug.Log($"KART LESSON TEST: tire stage={k.Lesson}, torque={k.LessonTorque:F2}/{k.lessonConstantTorque:F2} Nm, speed={k.Speed:F2}");
        k.SelectLesson(KartLesson.Engine);yield return new WaitForSeconds(.45f);
        bool rpmLesson=k.Lesson==KartLesson.Engine&&k.Engine.Throttle>.2f&&k.Engine.Rpm>k.config.idleRpm;
        Debug.Log($"KART LESSON TEST: engine stage={k.Lesson}, rpm={k.Engine.Rpm:F2} idle={k.config.idleRpm:F2}");

        yield return Set();k.SelectLesson(KartLesson.SuspensionAero);yield return new WaitForSeconds(1.0f);
        bool springs=k.Lesson==KartLesson.SuspensionAero && k.AllGrounded;
        for(int i=0;i<4;i++) springs &= k.suspension.SpringLoad(i)>100f && k.suspension.Compression(i)>.01f;
        Debug.Log($"KART LESSON TEST: contacts={k.AllGrounded} force FL/FR/RL/RR={k.suspension.SpringLoad(0):F1}/{k.suspension.SpringLoad(1):F1}/{k.suspension.SpringLoad(2):F1}/{k.suspension.SpringLoad(3):F1} N");
        bool equations=KartSuspension.SpringForce(1000,100,.10f,-.2f)>110
            && KartSuspension.AntiRollForce(1000,.10f,.03f)>65
            && Mathf.Approximately(KartAero.DynamicPressure(1.225f,20f),4*KartAero.DynamicPressure(1.225f,10f))
            && KartAero.GroundForce(20,.10f,.05f)>KartAero.GroundForce(20,.30f,.05f);
        yield return Set(Key.F3,Key.F4);yield return null;
        bool toggleKeys=!k.AntiRoll&&!k.GroundEffectEnabled;
        yield return Set();k.SetAntiRoll(false);k.SetGroundEffect(false);yield return new WaitForSeconds(.10f);
        bool simulationSwitches=!k.AntiRoll&&!k.GroundEffectEnabled&&Mathf.Approximately(k.aero.GroundEffect,0);
        yield return Set(Key.W);yield return new WaitForSeconds(1f);
        bool aero=k.aero.Drag>1 && k.aero.Wing>1 && k.aero.RideHeight>0;
        Debug.Log($"KART LESSON TEST: drag={k.aero.Drag:F2}, wing={k.aero.Wing:F2}, rideHeight={k.aero.RideHeight:F2}");
        yield return Set();
        k.SelectLesson(KartLesson.Final);
        bool returns=k.Lesson==KartLesson.Final;
        bool deterministic=loadBalance&&tires&&rpmLesson&&springs&&equations&&simulationSwitches&&aero&&returns;
        Debug.Log($"KART LESSON TEST: load={loadBalance} tires={tires} rpm={rpmLesson} springs={springs} equations={equations} switches={simulationSwitches} aero={aero} final={returns}; input F2={f2} F3/F4={toggleKeys}");
        Finish(deterministic&&f2&&toggleKeys,"graded path plus optional labs and simulated hotkeys");
    }
    void Finish(bool pass,string message)
    {
        Debug.Log("KART TEST "+(pass?"PASS":"FAIL")+": "+message);
        if(keyboard!=null) InputSystem.RemoveDevice(keyboard);KartSmoke.Finish(pass?0:1);
    }
    void Log(string text,string stack,LogType t){if(t==LogType.Exception)KartSmoke.Finish(1);}
}
