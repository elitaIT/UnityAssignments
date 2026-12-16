using System;
using System.IO;
using System.Reflection;
using SimulationCourse;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class RotationsSmoke
{
    const string KeyName="Rotations.Smoke";
    static double start;
    static RotationsSmoke() { EditorApplication.update+=Check; }
    public static void Run()
    {
        EditorSceneManager.OpenScene(RotationsSceneBuilder.ScenePath);
        SessionState.SetBool(KeyName,true);
        EditorApplication.EnterPlaymode();
    }
    static void Need(bool condition,string message)
    {
        if(!condition) throw new Exception(message);
    }

    static void Check()
    {
        if(!SessionState.GetBool(KeyName,false) || !EditorApplication.isPlaying) return;
        if(start==0) start=EditorApplication.timeSinceStartup;
        if(EditorApplication.timeSinceStartup-start<.40) return;
        SessionState.SetBool(KeyName,false);
        try {
            var c=Object.FindFirstObjectByType<GimbalComparison>();
            Need(c && c.enabled,"Comparison component disabled");
            Need(GameObject.Find("LeftRoot/YawPivot/PitchPivot/RollPivot/Arrow")!=null,"Missing nested Euler pivots");
            Need(GameObject.Find("RightArrow").transform.parent==null,"Quaternion arrow must stand alone");
            Need(Object.FindFirstObjectByType<Rigidbody>()==null,"Rotations should run without rigidbodies");
            Need(Mathf.Approximately(c.Pitch,0) && Quaternion.Angle(c.LeftRotation,c.RightRotation)<.1f,"Initial reset mismatch");
            c.RotateBy(38,0);
            Need(Quaternion.Angle(c.LeftRotation,c.RightRotation)<.1f,"Yaw at zero pitch must match");
            c.ResetToPitch(0); c.RotateBy(0,38);
            Need(Quaternion.Angle(c.LeftRotation,c.RightRotation)<.1f,"Roll at zero pitch must match");
            c.ResetToPitch(90);
            Need(c.LeftAxisDot<-.999f && Mathf.Abs(c.RightAxisDot)<.0001f,"Axes should coincide only on the left");
            var b=c.LeftRotation;
            c.RotateBy(38,0); var ly=c.LeftRotation*Quaternion.Inverse(b); var ry=c.RightRotation;
            c.ResetToPitch(90); c.RotateBy(0,38);
            var lr=c.LeftRotation*Quaternion.Inverse(b);
            Need(Quaternion.Angle(Quaternion.Inverse(ly),lr)<.1f,"Same line: opposite directions");
            Need(Quaternion.Angle(ry,c.RightRotation)>30f,"Right should be different");
            c.ResetToPitch(0);
            c.RotateBy(30,0); c.RotateBy(0,30);
            var yawFirst=c.RightRotation;
            c.ResetToPitch(0);
            c.RotateBy(0,30); c.RotateBy(30,0);
            Need(Quaternion.Angle(yawFirst,c.RightRotation)>10f,"Rotation order should change result");
            for(int i=0;i<6000;i++) c.RotateBy(.2f,-.35f);
            Need(Mathf.Abs(Quaternion.Dot(c.Orientation,c.Orientation)-1f)<.0001f,"Quaternion drifted");

            var keyboard=InputSystem.AddDevice<Keyboard>();
            try {
                var update=typeof(GimbalComparison).GetMethod("Update",BindingFlags.Instance|BindingFlags.NonPublic);
                void Apply(params Key[] keys) {
                    keyboard.MakeCurrent();
                    InputState.Change(keyboard,new KeyboardState(keys));
                    update.Invoke(c,null);
                }
                Apply(Key.Digit2);
                Need(Mathf.Approximately(c.Pitch,90),"Keyboard 2 failed");
                Apply(); Apply(Key.Digit1);
                Need(Mathf.Approximately(c.Pitch,0),"Keyboard 1 failed");
                var baseline=c.LeftRotation;
                Apply(); Apply(Key.E);
                var yawDelta=c.LeftRotation*Quaternion.Inverse(baseline);
                Need(yawDelta.y>0,"E must increment yaw");
                Apply(); Apply(Key.Q);
                Need(Quaternion.Angle(c.LeftRotation,baseline) < .15f,"Q must reverse yaw");
                Apply(); Apply(Key.C);
                var rollDelta=c.LeftRotation*Quaternion.Inverse(baseline);
                Need(rollDelta.z>0,"C must increment roll");
                Apply(); Apply(Key.Z);
                Need(Quaternion.Angle(c.LeftRotation,baseline)<.15f,"Z must reverse roll");
            } finally { InputSystem.RemoveDevice(keyboard); }
            c.ResetToPitch(90);
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null) Capture();
            Debug.Log($"ROTATIONS PASS: keys 1/2 Q/E Z/C; pitch 90 axis dot left={c.LeftAxisDot:F3}, right={c.RightAxisDot:F3}; normalization and rotation order verified");
            EditorApplication.Exit(0);
        } catch(Exception e) {
            Debug.LogError("ROTATIONS FAIL: "+e);
            EditorApplication.Exit(1);
        }
    }

    static void Capture()
    {
        var camera=Camera.main;
        var rt=new RenderTexture(1280,720,24);
        var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
        var previous=RenderTexture.active;
        camera.targetTexture=rt; camera.Render();
        RenderTexture.active=rt;
        image.ReadPixels(new Rect(0,0,1280,720),0,0);
        File.WriteAllBytes(Path.Combine(Path.GetTempPath(),"UnityPracticum-Rotations.png"),image.EncodeToPNG());
        RenderTexture.active=previous; camera.targetTexture=null; rt.Release();
        Object.DestroyImmediate(rt); Object.DestroyImmediate(image);
    }
}
