using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityAssignments.Plane;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class PlaneSceneBuilder
{
    internal const string ScenePath = "Assets/Practices/03-Plane/Scenes/Kukuruznik.unity";
    private const string MaterialRoot = "Assets/Practices/03-Plane/Plane/Materials";
    private static Material grass, runway, white, yellow, red, ivory, blue, charcoal, glass, cyan;
    private static PhysicsMaterial lowFriction;

    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Practices/03-Plane/Scenes")) AssetDatabase.CreateFolder("Assets/Practices/03-Plane", "Scenes");
        if (!AssetDatabase.IsValidFolder(MaterialRoot)) AssetDatabase.CreateFolder("Assets/Practices/03-Plane/Plane", "Materials");
        grass = Mat("Field", "657D51");
        runway = Mat("Runway", "394750");
        white = Mat("Runway white", "FEF4D6");
        yellow = Mat("Safety stripes", "F2B84A");
        red = Mat("Paint red", "C14D49", .30f);
        ivory = Mat("Canvas ivory", "EEE1BA", .19f);
        blue = Mat("Deep petrol", "253D4D", .26f);
        charcoal = Mat("Rubber", "1D2527");
        glass = Mat("Canopy blue glass", "618AA3", .60f);
        cyan = Mat("Distance posts", "84BED2");
        MakeFriction();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateAirfield();
        var body = CreateAircraft();
        SetupCamera(body);
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.18f;
        sun.color = new Color(1f, .94f, .78f);
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(43f, -26f, 0f);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.57f,.65f,.73f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(.69f,.78f,.83f);
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = .0010f;
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("Scene save failed");
        const string lessonPath = "Assets/Practices/03-Plane/Scenes/PlaneGlideLesson.unity";
        EditorBuildSettings.scenes = AssetDatabase.LoadAssetAtPath<SceneAsset>(lessonPath)
            ? new [] {new EditorBuildSettingsScene(ScenePath, true), new EditorBuildSettingsScene(lessonPath, true)}
            : new [] {new EditorBuildSettingsScene(ScenePath, true)};
        AssetDatabase.SaveAssets();
        Debug.Log("PLANE_BUILD_OK");
    }

    private static Material Mat(string name, string hex, float gloss = .08f)
    {
        string path = MaterialRoot + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, path); }
        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        m.color = c; m.SetFloat("_Glossiness", gloss); EditorUtility.SetDirty(m);
        return m;
    }

    private static void MakeFriction()
    {
        string path = MaterialRoot + "/Runway-low-friction.physicMaterial";
        lowFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
        if (!lowFriction)
        {
            lowFriction = new PhysicsMaterial("Low friction");
            AssetDatabase.CreateAsset(lowFriction, path);
        }
        lowFriction.dynamicFriction = .025f;
        lowFriction.staticFriction = .025f;
        lowFriction.bounciness = 0f;
        lowFriction.frictionCombine = PhysicsMaterialCombine.Minimum;
        EditorUtility.SetDirty(lowFriction);
    }

    private static GameObject Shape(string name, PrimitiveType shape, Transform parent, Vector3 pos, Vector3 scale,
        Material mat, bool collision = false)
    {
        var g = GameObject.CreatePrimitive(shape);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        var col = g.GetComponent<Collider>();
        if (collision) col.sharedMaterial = lowFriction;
        else Object.DestroyImmediate(col);
        return g;
    }

    private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collision=false)
        => Shape(name, PrimitiveType.Cube, parent, pos, scale, mat, collision);

    private static Transform Pivot(string name, Transform parent, Vector3 pos)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }

    private static void Strap(string name, Transform parent, Vector3 a, Vector3 b, float thickness, Material mat)
    {
        var o = Box(name,parent,(a+b)*.5f,new Vector3(thickness,thickness,(b-a).magnitude),mat);
        o.transform.localRotation = Quaternion.LookRotation(b-a);
    }

    private static void CreateAirfield()
    {
        Transform airport = new GameObject("Training airfield").transform;
        Box("Meadow",airport,new Vector3(0,-.52f,260),new Vector3(4200,1,4200),grass,true);
        Box("Runway asphalt",airport,new Vector3(0,-.075f,300),new Vector3(28,.15f,660),runway,true);
        for (int i=0;i<36;i++)
            Box("Centreline",airport,new Vector3(0,.01f,-13+i*17),new Vector3(.26f,.015f,6f),white);
        foreach (float x in new[]{-12.6f,12.6f})
            Box("Runway edge",airport,new Vector3(x,.01f,290),new Vector3(.14f,.02f,625),white);
        for (int i=0;i<8;i++)
            Box("Threshold mark",airport,new Vector3(-9.8f+i*2.8f,.015f,-10),new Vector3(1.05f,.015f,4f),white);
        Box("Hold short",airport,new Vector3(0,.02f,-3.3f),new Vector3(25,.015f,.25f),yellow);
        for(int i=1;i<=12;i++)
            foreach(float side in new[]{-1f, 1f})
                Box("Distance board "+(i*50),airport,new Vector3(side*15.3f,.50f,i*50),new Vector3(.18f,1f,1.4f),cyan);
        for (int i=0;i<10;i++)
        {
            float x=38+((i*71)%98); float z=24+i*45;
            Box("Hangar", airport, new Vector3(x,1.5f,z),new Vector3(11,3,7),ivory);
            Box("Hangar roof", airport, new Vector3(x,3.16f,z),new Vector3(11.5f,.32f,7.5f),blue);
        }
        for (int i=0;i<14;i++)
        {
            float x=-35f-((i*83)%115); float z=-17f+i*44f;
            Shape("Field cypress",PrimitiveType.Capsule,airport,new Vector3(x,2.4f,z),new Vector3(2f,2.4f,2f),grass);
        }
    }

    private static PlaneController CreateAircraft()
    {
        Transform plane = new GameObject("Kukuruznik").transform;
        plane.position = new Vector3(0,.91f,0);
        var body = plane.gameObject.AddComponent<Rigidbody>();
        body.mass = 500f;
        body.linearDamping = .025f;
        body.angularDamping = .085f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        var hull = plane.gameObject.AddComponent<BoxCollider>();
        hull.center = new Vector3(0,.035f,.1f);
        hull.size = new Vector3(.79f,.67f,4.65f);
        hull.sharedMaterial = lowFriction;
        Shape("Forward fuselage",PrimitiveType.Sphere,plane,new Vector3(0,.04f,.78f),new Vector3(.93f,.73f,3.44f),ivory);
        Shape("Tail boom",PrimitiveType.Sphere,plane,new Vector3(0,.12f,-1.96f),new Vector3(.56f,.48f,3.78f),ivory);
        Shape("Engine cowl",PrimitiveType.Cylinder,plane,new Vector3(0,.045f,2.02f),new Vector3(.78f,.35f,.78f),red)
            .transform.localRotation = Quaternion.Euler(90f,0f,0f);
        Shape("Cabin",PrimitiveType.Sphere,plane,new Vector3(0,.49f,-.27f),new Vector3(.84f,.72f,1.42f),glass);
        Box("Canopy frame",plane,new Vector3(0,.75f,-.25f),new Vector3(.58f,.064f,.96f),blue);
        Shape("Propeller spinner",PrimitiveType.Sphere,plane,new Vector3(0,.045f,2.55f),new Vector3(.27f,.27f,.33f),red);
        Transform propeller = Pivot("Propeller pivot",plane,new Vector3(0,.045f,2.49f));
        Box("Propeller blade",propeller,Vector3.zero,new Vector3(.098f,1.70f,.055f),charcoal);
        Box("Blade tip",propeller,new Vector3(0,.79f,0),new Vector3(.10f,.13f,.06f),yellow);
        Box("Blade tip",propeller,new Vector3(0,-.79f,0),new Vector3(.10f,.13f,.06f),yellow);

        for (int side=-1;side<=1;side+=2)
        {
            float x=side*2.48f;
            Box("Upper fabric wing",plane,new Vector3(x,.79f,.34f),new Vector3(4.77f,.13f,1.52f),ivory);
            Box("Lower fabric wing",plane,new Vector3(x,-.06f,.53f),new Vector3(4.55f,.13f,1.35f),ivory);
            Box("Wing tip red",plane,new Vector3(side*4.73f,.80f,.34f),new Vector3(.27f,.14f,1.52f),red);
            Box("Wing tip red",plane,new Vector3(side*4.62f,-.057f,.53f),new Vector3(.24f,.14f,1.35f),red);
            Strap("Interplane strut",plane,new Vector3(side*2.95f,-.08f,.2f),
                new Vector3(side*3.1f,.77f,.2f),.078f,blue);
            Strap("Interplane strut",plane,new Vector3(side*2.95f,-.08f,.98f),
                new Vector3(side*3.1f,.77f,-.25f),.052f,blue);
            Strap("Cabane",plane,new Vector3(side*.28f,.22f,.93f),
                new Vector3(side*.91f,.76f,.91f),.075f,blue);
            Strap("Gear leg",plane,new Vector3(side*.32f,-.12f,.1f),new Vector3(side*1.07f,-.55f,-.44f),.08f,blue);
            Wheel(plane,new Vector3(side*1.08f,-.55f,-.44f),.35f,"Main wheel");
        }
        Strap("Nose gear leg",plane,new Vector3(0,-.20f,1.38f),new Vector3(0,-.62f,1.65f),.07f,blue);
        Wheel(plane,new Vector3(0,-.62f,1.65f),.28f,"Nose wheel");

        Box("Horizontal tail",plane,new Vector3(0,.19f,-3.55f),new Vector3(3.21f,.11f,.88f),ivory);
        var keel = Box("Vertical tail",plane,new Vector3(0,.62f,-3.52f),new Vector3(.105f,1.02f,.87f),red);
        keel.transform.localRotation = Quaternion.Euler(19f,0f,0f);
        var l = Surface(plane,"Aero | port wing",new Vector3(-2.10f,.30f,.38f),Quaternion.identity,8.75f,5.25f,-3.25f,.0f,.024f,.074f);
        var r = Surface(plane,"Aero | starboard wing",new Vector3(2.10f,.30f,.38f),Quaternion.identity,8.75f,5.25f,-3.25f,.0f,.024f,.074f);
        var tail = Surface(plane,"Aero | elevator",new Vector3(0,.19f,-3.65f),Quaternion.identity,3.55f,4.55f,0f,.8f,.027f,.08f);
        var fin = Surface(plane,"Aero | rudder",new Vector3(0,.68f,-3.62f),Quaternion.Euler(0,0,90),1.46f,4.4f,0f,0f,.025f,.09f);

        ControlModel(plane,l,"Port aileron",new Vector3(-2.85f,.79f,-.45f),new Vector3(2.2f,.09f,.33f));
        ControlModel(plane,r,"Starboard aileron",new Vector3(2.85f,.79f,-.45f),new Vector3(2.2f,.09f,.33f));
        ControlModel(plane,tail,"Elevator flap",new Vector3(0,.19f,-4.04f),new Vector3(2.94f,.09f,.29f));
        ControlModel(plane,fin,"Rudder flap",new Vector3(0,.65f,-3.94f),new Vector3(.61f,.084f,.23f),Quaternion.Euler(0,0,90));

        var engine = plane.gameObject.AddComponent<PlaneEngine>();
        SetReference(engine,"propeller",propeller);
        var controller = plane.gameObject.AddComponent<PlaneController>();
        InputActionAsset controls=AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Practices/03-Plane/Plane/PlaneControls.inputactions");
        if (!controls || controls.FindActionMap("Plane")==null) throw new InvalidOperationException("Input asset missing");
        SetReference(controller,"controls",controls);
        SetReference(controller,"leftWing",l); SetReference(controller,"rightWing",r);
        SetReference(controller,"tailplane",tail); SetReference(controller,"fin",fin);
        SetReference(controller,"engine",engine);
        return controller;
    }

    private static void Wheel(Transform plane, Vector3 pos,float radius,string name)
    {
        var t=Pivot(name,plane,pos);
        var c=t.gameObject.AddComponent<SphereCollider>();
        c.radius=radius; c.sharedMaterial=lowFriction;
        Shape("Tyre",PrimitiveType.Cylinder,t,Vector3.zero,new Vector3(radius*2f,.106f,radius*2f),charcoal)
            .transform.localRotation=Quaternion.Euler(0,0,90);
        Shape("Hub",PrimitiveType.Cylinder,t,Vector3.zero,new Vector3(radius,.124f,radius),ivory)
            .transform.localRotation=Quaternion.Euler(0,0,90);
    }

    private static AeroSurface Surface(Transform p,string name,Vector3 position,Quaternion rotation,float area,
        float slope,float zero,float incidence,float cd0,float k)
    {
        var t=Pivot(name,p,position);t.localRotation=rotation;
        var surface=t.gameObject.AddComponent<AeroSurface>();
        var s=new SerializedObject(surface);
        s.FindProperty("area").floatValue=area;
        s.FindProperty("liftSlope").floatValue=slope;
        s.FindProperty("zeroLiftAngle").floatValue=zero;
        s.FindProperty("incidence").floatValue=incidence;
        s.FindProperty("profileDrag").floatValue=cd0;
        s.FindProperty("inducedDrag").floatValue=k;
        s.ApplyModifiedPropertiesWithoutUndo();
        return surface;
    }

    private static void ControlModel(Transform plane,AeroSurface surface,string name,Vector3 pos,Vector3 size,
        Quaternion? turn=null)
    {
        var hinge=Pivot(name,plane,pos);
        hinge.localRotation=turn??Quaternion.identity;
        var visual=Pivot("Pivot",hinge,Vector3.zero);
        Box("Trailing edge panel",visual,new Vector3(0,0,-size.z*.27f),size,red);
        SetReference(surface,"controlVisual",visual);
    }

    private static void SetupCamera(PlaneController aircraft)
    {
        Transform cockpit=Pivot("Cockpit eye",aircraft.transform,new Vector3(0,.80f,.17f));
        var cameraRoot=new GameObject("Follow Camera"){tag="MainCamera"};
        var camera=cameraRoot.AddComponent<Camera>();
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=new Color(.69f,.78f,.83f);
        camera.farClipPlane=2800f;
        camera.fieldOfView=58f;
        cameraRoot.AddComponent<AudioListener>();
        cameraRoot.transform.position=aircraft.transform.position+new Vector3(0,3.2f,-8.3f);
        cameraRoot.transform.LookAt(aircraft.transform.position+Vector3.forward*2.4f);
        var hud=new GameObject("Flight monitor").AddComponent<PlaneHud>();
        SetReference(hud,"plane",aircraft);
        SetReference(hud,"followCamera",cameraRoot.transform);
        SetReference(hud,"cockpit",cockpit);
    }

    private static void SetReference(Object component,string name,Object target)
    {
        var s=new SerializedObject(component);
        s.FindProperty(name).objectReferenceValue=target;
        s.ApplyModifiedPropertiesWithoutUndo();
    }
}
