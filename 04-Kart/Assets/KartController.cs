using UnityEngine;
using UnityEngine.InputSystem;
[RequireComponent(typeof(Rigidbody))]
public sealed class KartController : MonoBehaviour
{
    public KartConfig config;
    public InputActionAsset controls;
    public Transform[] wheelPoints=new Transform[4], steered=new Transform[2], wheelMeshes=new Transform[4];
    public LayerMask roadLayer=1<<0;
    readonly float[] sideSlip=new float[4];
    readonly KartEngine engine=new KartEngine();
    public Rigidbody Body {get;private set;}
    public KartEngine Engine=>engine;
    public float ForwardSpeed=>Vector3.Dot(Body.linearVelocity,transform.forward);
    public float Speed=>Vector3.ProjectOnPlane(Body.linearVelocity,Vector3.up).magnitude;
    public float RearLongitudinal {get;private set;}
    public float FrontLateral {get;private set;}
    public float SteerAngle {get;private set;}
    public float[] LateralSpeeds=>sideSlip;
    public bool Handbrake {get;private set;}
    public bool AllGrounded {get;private set;}
    InputActionMap map;
    InputAction move, drift, reset, settings;
    Vector3 start;
    Quaternion startRotation;
    float wheelRoll;
    public bool SettingsVisible {get;private set;}
    private void Awake()
    {
        Body=GetComponent<Rigidbody>(); config=Instantiate(config); Body.mass=config.mass;
        Body.centerOfMass=new Vector3(0,-.17f,.015f);
        Body.inertiaTensor=new Vector3(83,210,90); Body.inertiaTensorRotation=Quaternion.identity;
        start=Body.position; startRotation=Body.rotation;
        map=controls.FindActionMap("Kart",true); move=map.FindAction("Move",true);
        drift=map.FindAction("Handbrake",true); reset=map.FindAction("Reset",true); settings=map.FindAction("Settings",true);
        engine.Reset(config);
    }
    void OnEnable(){map?.Enable();}
    void OnDisable(){map?.Disable();}
    void Update()
    {
        if(reset.WasPressedThisFrame()) ResetKart();
        if(settings.WasPressedThisFrame()) SettingsVisible=!SettingsVisible;
        wheelRoll += ForwardSpeed/Mathf.Max(.01f,config.wheelRadius)*Mathf.Rad2Deg*Time.deltaTime;
        foreach(var w in wheelMeshes) w.localRotation=Quaternion.Euler(wheelRoll,0,90);
    }
    public void ResetKart()
    {
        Body.position=start; Body.rotation=startRotation; Body.linearVelocity=Vector3.zero; Body.angularVelocity=Vector3.zero;
        Body.WakeUp(); engine.Reset(config); SteerAngle=0; wheelRoll=0;
    }
    public void FixedUpdate()
    {
        Vector2 input=move.ReadValue<Vector2>();
        Simulate(Mathf.Clamp(input.x,-1,1),Mathf.Clamp01(input.y),Mathf.Clamp01(-input.y),drift.IsPressed(),Time.fixedDeltaTime);
    }
    public void Simulate(float steering,float gas,float brake,bool handbrake,float dt)
    {
        if(!Mathf.Approximately(Body.mass,config.mass)) Body.mass=config.mass;
        Handbrake=handbrake;
        SteerAngle=Mathf.MoveTowards(SteerAngle,steering*config.maxSteerAngle,160f*dt);
        foreach(var wheel in steered) wheel.localRotation=Quaternion.Euler(0,SteerAngle,0);
        float forward=ForwardSpeed;
        float drive=engine.Step(config,gas,forward,dt);
        RearLongitudinal=0;FrontLateral=0;AllGrounded=true;
        float gravity=Physics.gravity.magnitude;
        for(int i=0;i<4;i++)
        {
            bool front=i<2;
            Transform tire=wheelPoints[i];
            if(!Physics.Raycast(tire.position+transform.up*.15f,-transform.up,out var hit,.48f,roadLayer,QueryTriggerInteraction.Ignore))
            { AllGrounded=false;sideSlip[i]=0;continue; }
            Vector3 direction=front ? Quaternion.AngleAxis(SteerAngle,transform.up)*transform.forward : transform.forward;
            direction=Vector3.ProjectOnPlane(direction,hit.normal).normalized;
            Vector3 right=Vector3.Cross(hit.normal,direction);
            Vector3 velocity=Body.GetPointVelocity(tire.position);
            float longitudinal=Vector3.Dot(velocity,direction), lateral=Vector3.Dot(velocity,right);
            sideSlip[i]=lateral;
            float normal=Body.mass*gravity*(front?config.frontWeight:1-config.frontWeight)*.5f;
            float mu=config.friction*(!front&&handbrake?config.rearHandbrakeGrip:1);
            float tireLimit=mu*normal;
            float requiredStopForce=Mathf.Abs(longitudinal)*Body.mass*.25f/dt;
            float braking=Mathf.Min(requiredStopForce,brake*config.brakeForce*.25f);
            float rolling=Mathf.Min(Mathf.Max(0,requiredStopForce-braking),normal*(config.rollingResistance+(!front&&handbrake?.28f:0)));
            float longitudinalForce=(front?0:drive*.5f)-Mathf.Sign(longitudinal)*(braking+rolling);
            float lateralForce=-(front?config.frontStiffness:config.rearStiffness)*lateral;
            Vector2 force=Vector2.ClampMagnitude(new Vector2(longitudinalForce,lateralForce),tireLimit);
            Body.AddForceAtPosition(direction*force.x+right*force.y,tire.position,ForceMode.Force);
            if(front) FrontLateral+=force.y; else RearLongitudinal+=force.x;
        }
        Body.AddForce(-Vector3.ProjectOnPlane(Body.linearVelocity,transform.up)*Speed*config.aeroDrag,ForceMode.Force);
    }
}
