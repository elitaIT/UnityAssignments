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
        EditorSceneManager.OpenScene("Assets/KartLab.unity");SessionState.SetBool(KeyName,true);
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
        Finish(stick&&padBrake,"keyboard, gamepad, drive, braking and drift checks");
    }
    void Finish(bool pass,string message)
    {
        Debug.Log("KART TEST "+(pass?"PASS":"FAIL")+": "+message);
        if(keyboard!=null) InputSystem.RemoveDevice(keyboard);KartSmoke.Finish(pass?0:1);
    }
    void Log(string text,string stack,LogType t){if(t==LogType.Exception)KartSmoke.Finish(1);}
}
