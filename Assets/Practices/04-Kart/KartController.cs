using UnityEngine;
using UnityEngine.InputSystem;
public enum KartLesson { Final, Chassis, Tires, Engine, SuspensionAero }

[RequireComponent(typeof(Rigidbody))]
public sealed class KartController : MonoBehaviour
{
    public KartConfig config;
    public InputActionAsset controls;
    public Transform[] wheelPoints=new Transform[4], steered=new Transform[2], wheelMeshes=new Transform[4];
    public LayerMask roadLayer=1<<0;
    [Header("Optional course labs (F2 in Play Mode)")]
    [SerializeField] KartLesson startLesson = KartLesson.Final;
    [Min(0)] public float lessonConstantTorque = 40f;
    public KartSuspension suspension = new KartSuspension();
    public KartAero aero = new KartAero();
    readonly float[] staticLoads = new float[4];
    readonly Transform[] suspensionPoints = new Transform[4];
    Transform rearWing;
    BoxCollider support;
    Vector3 supportCenter;
    GameObject teachingBump;
    public KartLesson Lesson {get; private set;}
    public bool AntiRoll {get; private set;} = true;
    public bool GroundEffectEnabled {get; private set;} = true;
    public float StaticLoad(int i) => staticLoads[i];
    public float DisplayTorque => Lesson==KartLesson.Tires ? LessonTorque : engine.Torque;
    public float LessonTorque {get; private set;}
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
    InputActionMap lessonInput;
    bool cycleRequested, antiRollRequested, groundRequested, wingRequested, dragRequested;
    bool lastCycle, lastAntiRoll, lastGround, lastWing, lastDrag;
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
        support=GetComponent<BoxCollider>(); if(support!=null) supportCenter=support.center;
        suspension ??= new KartSuspension();
        aero ??= new KartAero();
        lessonInput=new InputActionMap("Kart lessons");
        // Preserve button edges until MonoBehaviour.Update consumes them. Input events
        // may be processed after the previous Unity frame (e.g. virtual devices).
        lessonInput.AddAction("CycleLesson", InputActionType.Button, "<Keyboard>/f2").performed += _ => cycleRequested=true;
        lessonInput.AddAction("AntiRoll", InputActionType.Button, "<Keyboard>/f3").performed += _ => antiRollRequested=true;
        lessonInput.AddAction("GroundEffect", InputActionType.Button, "<Keyboard>/f4").performed += _ => groundRequested=true;
        lessonInput.AddAction("WingAngle", InputActionType.Button, "<Keyboard>/f5").performed += _ => wingRequested=true;
        lessonInput.AddAction("DragArea", InputActionType.Button, "<Keyboard>/f6").performed += _ => dragRequested=true;
        engine.Reset(config);
    }
    void Start()
    {
        if(startLesson!=KartLesson.Final) SelectLesson(startLesson);
    }
    void OnEnable(){map?.Enable(); lessonInput?.Enable();}
    void OnDisable(){map?.Disable(); lessonInput?.Disable();}
    void OnDestroy()
    {
        lessonInput?.Dispose();
        if(teachingBump!=null) Destroy(teachingBump);
    }
    void Update()
    {
        if(reset.WasPressedThisFrame()) ResetKart();
        if(settings.WasPressedThisFrame()) SettingsVisible=!SettingsVisible;
        // The event latch handles a press-and-release between two frames. Sampling
        // held state also accepts injected keyboard state in a headless test.
        var keyboard=Keyboard.current;
        bool cycle=RisingEdge(keyboard?.f2Key.isPressed==true,ref lastCycle);
        bool antiRoll=RisingEdge(keyboard?.f3Key.isPressed==true,ref lastAntiRoll);
        bool ground=RisingEdge(keyboard?.f4Key.isPressed==true,ref lastGround);
        bool wing=RisingEdge(keyboard?.f5Key.isPressed==true,ref lastWing);
        bool drag=RisingEdge(keyboard?.f6Key.isPressed==true,ref lastDrag);
        if(cycleRequested||cycle) SelectLesson((KartLesson)(((int)Lesson+1)%5));
        if(Lesson==KartLesson.SuspensionAero)
        {
            if(antiRollRequested||antiRoll) SetAntiRoll(!AntiRoll);
            if(groundRequested||ground) SetGroundEffect(!GroundEffectEnabled);
            if(wingRequested||wing) aero.wingAngleDeg=aero.wingAngleDeg<14 ? 15 : aero.wingAngleDeg<29 ? 30 : 0;
            if(dragRequested||drag) aero.frontalArea=aero.frontalArea<.5f ? .9f : aero.frontalArea<1.6f ? 3f : 0;
        }
        cycleRequested=antiRollRequested=groundRequested=wingRequested=dragRequested=false;
        wheelRoll += ForwardSpeed/Mathf.Max(.01f,config.wheelRadius)*Mathf.Rad2Deg*Time.deltaTime;
        foreach(var w in wheelMeshes) w.localRotation=Quaternion.Euler(wheelRoll,0,90);
    }
    static bool RisingEdge(bool pressed,ref bool previous)
    {
        bool edge=pressed&&!previous;
        previous=pressed;
        return edge;
    }
    public void SetAntiRoll(bool enabled) => AntiRoll=enabled;
    public void SetGroundEffect(bool enabled) => GroundEffectEnabled=enabled;

    public void SelectLesson(KartLesson lesson)
    {
        Lesson=lesson;
        bool useSuspension=lesson==KartLesson.SuspensionAero;
        if(useSuspension && rearWing==null) BuildTeachingObjects();
        if(teachingBump!=null) teachingBump.SetActive(useSuspension);
        // Keep a safety floor for the body, but let the springs carry it in the appendix.
        if(support!=null) support.center=supportCenter + (useSuspension ? Vector3.up*.10f : Vector3.zero);
        if(!useSuspension)
            foreach(var wheel in wheelMeshes) wheel.localPosition=Vector3.zero;
        ResetKart();
    }
    void BuildTeachingObjects()
    {
        string[] names={"FL_SuspensionPoint","FR_SuspensionPoint","RL_SuspensionPoint","RR_SuspensionPoint"};
        for(int i=0;i<4;i++)
        {
            var point=new GameObject(names[i]).transform; point.SetParent(transform,false);
            var position=wheelPoints[i].localPosition; position.y=-.01f;
            point.localPosition=position; suspensionPoints[i]=point;
        }
        rearWing=new GameObject("RearWing").transform; rearWing.SetParent(transform,false);
        rearWing.localPosition=new Vector3(0,.20f,-1.02f);
        teachingBump=new GameObject("Teaching bump - right wheel");
        teachingBump.transform.position=new Vector3(.665f,0,9);
        BumpPiece(new Vector3(0,.031f,-.5f),new Vector3(.52f,.06f,1f),-5f);
        BumpPiece(new Vector3(0,.077f,.35f),new Vector3(.52f,.055f,.75f),0);
        BumpPiece(new Vector3(0,.031f,1.20f),new Vector3(.52f,.06f,1f),5f);
    }
    void BumpPiece(Vector3 position,Vector3 scale,float tilt)
    {
        var piece=GameObject.CreatePrimitive(PrimitiveType.Cube);
        piece.transform.SetParent(teachingBump.transform,false);
        piece.transform.localPosition=position;
        piece.transform.localScale=scale;
        piece.transform.localRotation=Quaternion.Euler(tilt,0,0);
        if(support!=null) piece.GetComponent<Collider>().sharedMaterial=support.sharedMaterial;
        var block=new MaterialPropertyBlock();
        block.SetColor("_Color",new Color(1f,.68f,.18f));
        piece.GetComponent<Renderer>().SetPropertyBlock(block);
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
        bool useSuspension=Lesson==KartLesson.SuspensionAero;
        Handbrake=handbrake && (Lesson==KartLesson.Final || useSuspension);
        SteerAngle=Mathf.MoveTowards(SteerAngle,steering*config.maxSteerAngle,160f*dt);
        foreach(var wheel in steered) wheel.localRotation=Quaternion.Euler(0,SteerAngle,0);
        float forward=ForwardSpeed;
        float drive;
        if(Lesson==KartLesson.Chassis) { LessonTorque=0; drive=0; }
        else if(Lesson==KartLesson.Tires)
        {
            LessonTorque=lessonConstantTorque*gas;
            drive=LessonTorque*config.gearRatio*.9f/config.wheelRadius;
        }
        else { drive=engine.Step(config,gas,forward,dt); }
        if(useSuspension) suspension.Step(Body,suspensionPoints,wheelMeshes,config.wheelRadius,roadLayer,AntiRoll);
        RearLongitudinal=0;FrontLateral=0;AllGrounded=true;
        float gravity=Physics.gravity.magnitude;
        for(int i=0;i<4;i++)
        {
            bool front=i<2;
            Transform tire=wheelPoints[i];
            float normal=Body.mass*gravity*(front?config.frontWeight:1-config.frontWeight)*.5f;
            staticLoads[i]=normal;
            RaycastHit hit;
            bool grounded=useSuspension
                ? suspension.TryContact(i,out hit)
                : Physics.Raycast(tire.position+transform.up*.15f,-transform.up,out hit,.48f,roadLayer,QueryTriggerInteraction.Ignore);
            if(!grounded) { AllGrounded=false;sideSlip[i]=0;continue; }
            if(Lesson==KartLesson.Chassis) { sideSlip[i]=0; continue; }
            Vector3 direction=front ? Quaternion.AngleAxis(SteerAngle,transform.up)*transform.forward : transform.forward;
            direction=Vector3.ProjectOnPlane(direction,hit.normal).normalized;
            Vector3 right=Vector3.Cross(hit.normal,direction);
            Vector3 contact=useSuspension ? hit.point : tire.position;
            Vector3 velocity=Body.GetPointVelocity(contact);
            float longitudinal=Vector3.Dot(velocity,direction), lateral=Vector3.Dot(velocity,right);
            sideSlip[i]=lateral;
            // The appendix intentionally retains the static tire loads in the friction circle.
            float mu=config.friction*(!front&&Handbrake?config.rearHandbrakeGrip:1);
            float tireLimit=mu*normal;
            float requiredStopForce=Mathf.Abs(longitudinal)*Body.mass*.25f/dt;
            float braking=Mathf.Min(requiredStopForce,brake*config.brakeForce*.25f);
            float rolling=Mathf.Min(Mathf.Max(0,requiredStopForce-braking),normal*(config.rollingResistance+(!front&&Handbrake?.28f:0)));
            float longitudinalForce=(front?0:drive*.5f)-Mathf.Sign(longitudinal)*(braking+rolling);
            float lateralForce=-(front?config.frontStiffness:config.rearStiffness)*lateral;
            Vector2 force=Vector2.ClampMagnitude(new Vector2(longitudinalForce,lateralForce),tireLimit);
            Body.AddForceAtPosition(direction*force.x+right*force.y,contact,ForceMode.Force);
            if(front) FrontLateral+=force.y; else RearLongitudinal+=force.x;
        }
        if(useSuspension) aero.Step(Body,rearWing,roadLayer,GroundEffectEnabled);
        else if(Lesson==KartLesson.Final || Lesson==KartLesson.Engine)
            Body.AddForce(-Vector3.ProjectOnPlane(Body.linearVelocity,transform.up)*Speed*config.aeroDrag,ForceMode.Force);
    }
}
