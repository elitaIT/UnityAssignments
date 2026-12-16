using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class PracticumSmoke
{
    const string Active="Practicum.PhysicsAudit";
    const string Error=Active+".Error";
    static double transitionTime, firedAt;
    static int sceneIndex, shotIndex;
    static bool initialised, targetChecked, waiting;
    static float maxError;
    static readonly Vector2[] Cases={new Vector2(.64f,.18f),new Vector2(1.2f,.31f),new Vector2(1.95f,.48f)};
    static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static PracticumSmoke() {
        EditorApplication.update+=Tick;
        Application.logMessageReceived+=CheckLog;
    }
    public static void Run() {
        EditorSceneManager.OpenScene("Assets/Practices/01-CannonTargets/Scenes/01-CannonTargets.unity");
        SessionState.SetString(Error,"");
        SessionState.SetBool(Active,true);
        EditorApplication.EnterPlaymode();
    }
    static void CheckLog(string text,string stack,LogType kind) {
        if(SessionState.GetBool(Active,false) && !stack.Contains("UnityEditor.Search.SearchInit.IndexationOnStartup") &&
            (kind==LogType.Error || kind==LogType.Exception || kind==LogType.Assert))
            SessionState.SetString(Error,text);
    }
    static void Need(bool condition,string message) { if(!condition) throw new Exception(message); }
    static T Find<T>() where T:Object => Object.FindFirstObjectByType<T>();
    static void Tick()
    {
        if(!SessionState.GetBool(Active,false) || !EditorApplication.isPlaying) return;
        try {
            var now=EditorApplication.timeSinceStartup;
            if(transitionTime==0) transitionTime=now;
            var error=SessionState.GetString(Error,"");
            Need(error.Length==0,error);
            if(waiting) { Need(now-firedAt < 9,"No collision"); return; }
            var spawner=Find<TargetSpawner>();
            var cannon=Find<CannonController>();
            if(!cannon) return;
            if(!initialised) {
                if(spawner) { typeof(TargetSpawner).GetField("spawnInterval",Flags).SetValue(spawner,.08f); typeof(TargetSpawner).GetField("nextSpawn",Flags).SetValue(spawner,Time.time); }
                initialised=true;
            }
            if(now-transitionTime<.75) return;
            if(!targetChecked && sceneIndex==0) {
                Need(spawner!=null,"Missing targets"); if(Time.timeSinceLevelLoad<1.10f) return;
                var samples=Object.FindObjectsByType<FlyingTarget>(FindObjectsSortMode.None);
                Need(samples.Length==5,"Wrong target limit: "+samples.Length);
                var target=samples[0];
                var body=target.GetComponent<Rigidbody>();
                Need(!body.useGravity && !body.isKinematic && Mathf.Abs(body.linearVelocity.x)>.1f,"Target is not moving horizontally by Rigidbody");
                Need(target.GetComponent<SphereCollider>().radius*target.transform.lossyScale.x>.2f,"Wrong target collider");
                target.Pop(); target.Pop();
                Need(spawner.Score==1,"Duplicate hit score");
                spawner.enabled=false;
                foreach(var sample in samples) Object.Destroy(sample.gameObject);
                targetChecked=true;
                transitionTime=now-.65;
                return;
            }
            if(shotIndex==Cases.Length) {
                Debug.Log($"PRACTICUM SCENE {sceneIndex+1} WORST ERROR {maxError:F3}");
                if(sceneIndex==0) {
                    Debug.Log("ASSIGNMENT_01_PLAYMODE_PASS");
                    sceneIndex=1; shotIndex=0; maxError=0; initialised=false; transitionTime=0;
                    SceneManager.LoadScene("02-Ballistics");
                } else {
                    SessionState.SetBool(Active,false);
                    Debug.Log("BALLISTICS_LESSON_PLAYMODE_PASS");
                    EditorApplication.Exit(0);
                }
                return;
            }
            var config=Cases[shotIndex];
            typeof(CannonController).GetField("nextMass",Flags).SetValue(cannon,config.x);
            typeof(CannonController).GetField("nextRadius",Flags).SetValue(cannon,config.y);
            if(sceneIndex==0) {
                cannon.SetFlightControls(25f+shotIndex*6f,12f+shotIndex);
                Need(Find<TrajectoryRenderer>().Wind.sqrMagnitude>0,"No wind in first scene");
            }
            if(sceneIndex==1) {
                cannon.SetLessonAirResistance(true);
                var withAir=cannon.PredictNextShot();
                cannon.SetLessonAirResistance(false);
                var vacuum=cannon.PredictNextShot();
                Need(Vector3.Distance(withAir,vacuum)>.01f,"Vacuum toggle does not change the preview");
                cannon.SetLessonAirResistance(shotIndex!=0);
            }
            var endpoint=cannon.PredictNextShot();
            var sphere=cannon.Fire();
            Need(sphere.GetComponent<Rigidbody>().useGravity,"No active projectile body");
            Need(Mathf.Approximately(sphere.Mass,config.x)&&Mathf.Approximately(sphere.Radius,config.y),"Mass/radius drift");
            Need(Find<LineRenderer>().positionCount>4,"Preview is missing");
            if(sceneIndex==0) Need(cannon.transform.Find("Muzzle").GetComponentInChildren<ParticleSystem>().isPlaying,"Missing visual effect");
            firedAt=now; waiting=true;
            int currentScene=sceneIndex, currentShot=shotIndex;
            sphere.Impacted+=actual=>{
                var delta=Vector3.Distance(actual,endpoint);
                maxError=Mathf.Max(maxError,delta);
                if(delta>1f) SessionState.SetString(Error,$"Scene {currentScene+1}, shot {currentShot+1}: error {delta:F3} > 1.");
                Debug.Log($"PRACTICUM DISTANCE scene={currentScene+1} shot={currentShot+1} error={delta:F3}");
                shotIndex++; waiting=false;
                transitionTime=EditorApplication.timeSinceStartup-.60;
            };
        } catch(Exception e) {
            SessionState.SetBool(Active,false);
            Debug.LogError("PRACTICUM FAILED: "+e.Message);
            EditorApplication.Exit(1);
        }
    }
}



