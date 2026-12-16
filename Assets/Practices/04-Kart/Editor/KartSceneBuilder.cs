using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using System.IO;
public static class KartSceneBuilder
{
    static Material Mat(string name, Color c, float metal=0, float smooth=.25f)
    {
        Material m=new Material(Shader.Find("Standard"));m.name=name;m.color=c;m.SetFloat("_Metallic",metal);m.SetFloat("_Glossiness",smooth);
        AssetDatabase.CreateAsset(m,"Assets/Practices/04-Kart/Art/"+name+".mat");return m;
    }
    static GameObject Shape(PrimitiveType type,string name,Vector3 position,Vector3 size,Material material,Transform parent=null,bool collider=false)
    {
        GameObject o=GameObject.CreatePrimitive(type);o.name=name;
        if(parent)o.transform.SetParent(parent,false);
        o.transform.localPosition=position;o.transform.localScale=size;
        o.GetComponent<Renderer>().sharedMaterial=material;
        if(!collider)Object.DestroyImmediate(o.GetComponent<Collider>());
        return o;
    }
    static GameObject Box(string n,Vector3 p,Vector3 s,Material m,Transform t=null,bool collider=false)
    =>Shape(PrimitiveType.Cube,n,p,s,m,t,collider);
    static Transform Node(string name,Transform parent,Vector3 local)
    {
        Transform t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=local;return t;
    }
    static InputActionAsset Input()
    {
        var a=ScriptableObject.CreateInstance<InputActionAsset>();
        var map=new InputActionMap("Kart");a.AddActionMap(map);
        var move=map.AddAction("Move",InputActionType.Value,expectedControlLayout:"Vector2");
        move.AddCompositeBinding("2DVector(mode=1)").With("Up","<Keyboard>/w").With("Down","<Keyboard>/s").With("Left","<Keyboard>/a").With("Right","<Keyboard>/d");
        move.AddBinding("<Gamepad>/leftStick");
        var hb=map.AddAction("Handbrake",InputActionType.Button);hb.AddBinding("<Keyboard>/space");hb.AddBinding("<Gamepad>/buttonSouth");
        map.AddAction("Reset",InputActionType.Button,"<Keyboard>/r");
        map.AddAction("Settings",InputActionType.Button,"<Keyboard>/f1");
        File.WriteAllText("Assets/Practices/04-Kart/Kart.inputactions",a.ToJson());
        Object.DestroyImmediate(a);AssetDatabase.ImportAsset("Assets/Practices/04-Kart/Kart.inputactions",ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Practices/04-Kart/Kart.inputactions");
    }
    public static void Build()
    {
        if(File.Exists("Assets/Practices/04-Kart/KartLab.unity"))throw new System.Exception("Scene exists; will not overwrite.");
        Directory.CreateDirectory("Assets/Practices/04-Kart/Art");AssetDatabase.Refresh();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var asphalt=Mat("Asphalt",new Color(.19f,.24f,.28f));
        var track=Mat("Track",new Color(.095f,.125f,.14f));
        var grass=Mat("Field",new Color(.26f,.36f,.25f));
        var white=Mat("Markings",new Color(.78f,.87f,.88f));
        var black=Mat("Rubber",new Color(.04f,.05f,.06f));
        var seat=Mat("Seat",new Color(.12f,.16f,.19f));
        var metal=Mat("Alloy",new Color(.54f,.6f,.63f),.65f,.4f);
        var mint=Mat("Mint",new Color(.20f,.75f,.49f),.3f,.6f);
        var orange=Mat("Signal",new Color(.95f,.34f,.09f),.18f);
        var groundMat=new PhysicsMaterial("Chassis support – zero friction"){staticFriction=0,dynamicFriction=0,frictionCombine=PhysicsMaterialCombine.Minimum,bounciness=0};
        AssetDatabase.CreateAsset(groundMat,"Assets/Practices/04-Kart/Art/Frictionless.physicMaterial");
        var cfg=ScriptableObject.CreateInstance<KartConfig>();
        AssetDatabase.CreateAsset(cfg,"Assets/Practices/04-Kart/KartSettings.asset");
        var input=Input();
        if(input==null)throw new System.Exception("Missing Input System input action asset");
        var road=Box("Physical road",new Vector3(0,-.25f,80),new Vector3(260,.5f,420),asphalt,null,true);
        road.GetComponent<Collider>().sharedMaterial=groundMat;
        Box("Tarmac straight",new Vector3(0,.002f,84),new Vector3(17,.004f,237),track);
        Box("West drift pad",new Vector3(-37,.003f,27),new Vector3(56,.006f,76),track);
        Box("East drift pad",new Vector3(37,.003f,27),new Vector3(56,.006f,76),track);
        foreach(float x in new[]{-8.5f,8.5f})
            Box("Course edge",new Vector3(x,.006f,84),new Vector3(.10f,.006f,237),white);
        for(int i=1;i<=27;i++)
            Box("Centre mark",new Vector3(0,.007f,i*7),new Vector3(.11f,.007f,3.8f),white);
        for(int i=0;i<16;i++)
            for(int j=0;j<2;j++)
                Box("Start line",new Vector3(i*.65f-4.9f,.008f,3+j*.65f),new Vector3(.642f,.007f,.642f),(i+j)%2==0?white:black);
        foreach(float x in new[]{-11f,11f})
        {
            for(int j=0;j<13;j++)
            {
                float z=70+j*8;
                Box("Distance board",new Vector3(x,.7f,z),new Vector3(.28f,1.4f,.37f),j%2==0?orange:white);
            }
        }
        foreach(float x in new[]{-75f,75f})
            Box("Field apron",new Vector3(x,.003f,95),new Vector3(26,.006f,230),grass);
        foreach(float x in new[]{-17f,17f})
            for(int j=0;j<6;j++)
            {
                float z=14+j*7;
                Shape(PrimitiveType.Cylinder,"Cone base",new Vector3(x,.028f,z),new Vector3(.5f,.024f,.5f),black);
                Shape(PrimitiveType.Cylinder,"Orange bollard",new Vector3(x,.25f,z),new Vector3(.19f,.22f,.19f),orange);
                Shape(PrimitiveType.Cylinder,"White reflector",new Vector3(x,.33f,z),new Vector3(.196f,.035f,.196f),white);
            }
        var kart=new GameObject("Kart rigidbody");kart.layer=2;
        kart.transform.position=new Vector3(0,.405f,0);
        var body=kart.AddComponent<Rigidbody>();body.mass=cfg.mass;body.interpolation=RigidbodyInterpolation.Interpolate;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;body.linearDamping=0;body.angularDamping=.28f;
        var support=kart.AddComponent<BoxCollider>();support.center=new Vector3(0,-.22f,0);support.size=new Vector3(1.46f,.36f,2.1f);support.sharedMaterial=groundMat;
        var c=kart.AddComponent<KartController>();c.config=cfg;c.controls=input;
        Transform k=kart.transform;
        Box("Floor pan",new Vector3(0,-.14f,0),new Vector3(1.16f,.155f,1.65f),metal,k);
        Box("Front nose",new Vector3(0,-.06f,.79f),new Vector3(.72f,.22f,.58f),mint,k);
        Box("Nose stripe",new Vector3(0,.054f,.8f),new Vector3(.09f,.012f,.51f),white,k);
        foreach(float x in new[]{-.52f,.52f})
        {
            Box("Side pod",new Vector3(x,-.045f,.03f),new Vector3(.16f,.21f,1.04f),mint,k);
            Box("Tubing",new Vector3(x*.88f,-.044f,.2f),new Vector3(.06f,.12f,1.46f),metal,k);
        }
        Box("Seat base",new Vector3(0,-.035f,-.14f),new Vector3(.48f,.14f,.48f),seat,k);
        Box("Seat back",new Vector3(0,.19f,-.34f),new Vector3(.48f,.45f,.13f),seat,k).transform.localRotation=Quaternion.Euler(-14,0,0);
        Box("Engine",new Vector3(.30f,.065f,-.69f),new Vector3(.27f,.26f,.35f),metal,k);
        Box("Engine hood",new Vector3(.30f,.21f,-.69f),new Vector3(.3f,.07f,.38f),orange,k);
        Box("Rear spoiler",new Vector3(0,.164f,-1.02f),new Vector3(1.17f,.11f,.23f),mint,k);
        Box("Steering column",new Vector3(0,.106f,.41f),new Vector3(.053f,.38f,.053f),metal,k).transform.localRotation=Quaternion.Euler(27,0,0);
        var steeringWheel=Shape(PrimitiveType.Cylinder,"Steering wheel",new Vector3(0,.3f,.46f),new Vector3(.30f,.032f,.30f),black,k);
        steeringWheel.transform.localRotation=Quaternion.Euler(55,0,0);
        for(int i=0;i<4;i++)
        {
            bool front=i<2; float x=i%2==0?-.665f:.665f, z=front?.82f:-.83f;
            c.wheelPoints[i]=Node("Tire contact "+i,k,new Vector3(x,-.385f,z));
            Transform w=Node(i==0?"FL steer":i==1?"FR steer":i==2?"RL": "RR",k,new Vector3(x,-.155f,z));
            if(front)c.steered[i]=w;
            Transform spin=Node("Spin",w,Vector3.zero);c.wheelMeshes[i]=spin;
            Shape(PrimitiveType.Cylinder,"Tire",Vector3.zero,new Vector3(.47f,.095f,.47f),black,spin);
            Shape(PrimitiveType.Cylinder,"Rim",Vector3.zero,new Vector3(.27f,.102f,.27f),metal,spin);
            Shape(PrimitiveType.Cylinder,"Hub",Vector3.zero,new Vector3(.10f,.11f,.10f),orange,spin);
        }
        var cam=new GameObject("Follow Camera");cam.tag="MainCamera";
        var cc=cam.AddComponent<Camera>();cc.fieldOfView=55;cc.farClipPlane=380;cc.clearFlags=CameraClearFlags.SolidColor;cc.backgroundColor=new Color(.40f,.60f,.70f);
        cam.transform.position=new Vector3(0,4.1f,-6.8f);cam.transform.LookAt(new Vector3(0,.72f,2.7f));cam.AddComponent<AudioListener>();cam.AddComponent<KartCamera>().target=k;
        new GameObject("Kart telemetry").AddComponent<KartHud>().kart=c;
        var sun=new GameObject("Afternoon sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.5f;sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(47,-32,0);
        RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.55f,.61f,.67f);
        RenderSettings.fog=true;RenderSettings.fogColor=new Color(.40f,.60f,.70f);RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.0036f;
        EditorSceneManager.SaveScene(scene,"Assets/Practices/04-Kart/KartLab.unity");
        // Scene list is maintained in the unified project Build Profiles.
        AssetDatabase.SaveAssets();
    }
}