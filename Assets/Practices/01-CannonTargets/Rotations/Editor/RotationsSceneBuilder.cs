using System;
using System.Linq;
using SimulationCourse;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

public static class RotationsSceneBuilder
{
    const string Dir="Assets/Practices/01-CannonTargets/Rotations";
    public const string ScenePath="Assets/Practices/01-CannonTargets/Scenes/Rotations.unity";

    static Material Surface(string name,Color color,string shader="Standard")
    {
        string path=Dir+"/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m) return m;
        m=new Material(Shader.Find(shader));
        m.color=color;
        AssetDatabase.CreateAsset(m,path);
        return m;
    }

    static Transform Child(Transform parent,string name,Vector3 position)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false); t.localPosition=position;
        return t;
    }

    static GameObject Box(Transform parent,string name,Vector3 position,Vector3 dimensions,Material mat)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name=name;
        go.transform.SetParent(parent,false);
        go.transform.localPosition=position;
        go.transform.localScale=dimensions;
        go.GetComponent<MeshRenderer>().sharedMaterial=mat;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static void Arrow(Transform origin,Material body,Material nose,Material flag)
    {
        Box(origin,"Arrow shaft +Z",new Vector3(0,0,.24f),new Vector3(.105f,.105f,1.52f),body);
        var point=Box(origin,"Arrow head",new Vector3(0,0,1.06f),new Vector3(.24f,.24f,.28f),nose);
        point.transform.localRotation=Quaternion.Euler(0,45,0);
        Box(origin,"Roll marker +X",new Vector3(.34f,0,-.17f),new Vector3(.71f,.12f,.25f),flag);
        Box(origin,"Marker cap",new Vector3(.70f,0,-.17f),new Vector3(.09f,.14f,.29f),nose);
    }

    static LineRenderer Line(Transform node,Material material,Color color,float width,bool world)
    {
        var line=node.gameObject.AddComponent<LineRenderer>();
        line.sharedMaterial=material;
        line.useWorldSpace=world;
        line.startColor=line.endColor=color;
        line.startWidth=line.endWidth=width;
        line.numCapVertices=4;
        line.shadowCastingMode=ShadowCastingMode.Off;
        line.receiveShadows=false;
        return line;
    }

    static void Ring(Transform root,string label,Material lineMat,Color color,Vector3 a,Vector3 b,float radius)
    {
        var line=Line(Child(root,label,Vector3.zero),lineMat,color,.022f,false);
        const int steps=80;
        line.loop=true; line.positionCount=steps;
        var positions=new Vector3[steps];
        for(int i=0;i<steps;i++) {
            float t=2*Mathf.PI*i/steps;
            positions[i]=radius*(Mathf.Cos(t)*a+Mathf.Sin(t)*b);
        }
        line.SetPositions(positions);
    }

    [MenuItem("Practicum/Create Rotations scene")]
    public static void Build()
    {
        if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)) throw new InvalidOperationException("Rotations scene already exists.");
        if(!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets","Rotations");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var body=Surface("Porcelain",new Color(.78f,.89f,1f));
        var tip=Surface("Pale cyan",new Color(.12f,.88f,.95f));
        var flag=Surface("Amber marker",new Color(1f,.57f,.09f));
        var stage=Surface("Slate",new Color(.11f,.17f,.23f));
        var baseTrim=Surface("Stand edge",new Color(.17f,.33f,.40f));
        var background=Surface("Background",new Color(.055f,.08f,.12f));
        var lines=Surface("Axis lines",Color.white,"Sprites/Default");
        var set=Child(null,"Studio",Vector3.zero);
        Box(set,"Studio ground",new Vector3(0,-.25f,0),new Vector3(15,.15f,12),background);
        var posLeft=new Vector3(-2.2f,1.95f,0);
        var posRight=new Vector3(2.2f,1.95f,0);
        foreach(var x in new[]{posLeft.x,posRight.x})
        {
            Box(set,"Display plinth",new Vector3(x,.13f,0),new Vector3(3.60f,.47f,3.55f),stage);
            Box(set,"Plinth trim",new Vector3(x,.388f,0),new Vector3(3.59f,.044f,3.51f),baseTrim);
            Box(set,"Central pedestal",new Vector3(x,.63f,0),new Vector3(.33f,.46f,.33f),stage);
        }
        var left=Child(null,"LeftRoot",posLeft);
        var yaw=Child(left,"YawPivot",Vector3.zero);
        var pitch=Child(yaw,"PitchPivot",Vector3.zero);
        var roll=Child(pitch,"RollPivot",Vector3.zero);
        Arrow(Child(roll,"Arrow",Vector3.zero),body,tip,flag);
        var right=Child(null,"RightArrow",posRight);
        Arrow(right,body,tip,flag);
        Ring(yaw,"Yaw ring / Y",lines,new Color(.90f,.32f,.38f,.76f),Vector3.right,Vector3.forward,1.47f);
        Ring(pitch,"Pitch ring / X",lines,new Color(.93f,.62f,.25f,.76f),Vector3.up,Vector3.forward,1.32f);
        Ring(roll,"Roll ring / Z",lines,new Color(.24f,.66f,1f,.76f),Vector3.right,Vector3.up,1.18f);
        var controller=new GameObject("Comparison").AddComponent<GimbalComparison>();
        var overlay=Child(controller.transform,"World axes",Vector3.zero);
        var axisMaterial=Surface("Axis overlay",Color.white,"Practicum/AxisOverlay");
        var ly=Line(Child(overlay,"Euler yaw",Vector3.zero),axisMaterial,Color.red,.05f,true);
        var lr=Line(Child(overlay,"Euler roll",Vector3.zero),axisMaterial,Color.blue,.05f,true);
        var ry=Line(Child(overlay,"Quaternion yaw",Vector3.zero),axisMaterial,Color.red,.05f,true);
        var rr=Line(Child(overlay,"Quaternion roll",Vector3.zero),axisMaterial,Color.blue,.05f,true);
        controller.Wire(yaw,pitch,roll,right,ly,lr,ry,rr);
        var camera=new GameObject("Main Camera").AddComponent<Camera>();
        camera.tag="MainCamera";
        camera.transform.position=new Vector3(3.5f,4.0f,-9.6f);
        camera.transform.LookAt(new Vector3(0,1.85f,0));
        camera.orthographic=true;
        camera.orthographicSize=3.12f;
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=new Color(.035f,.055f,.08f);
        camera.gameObject.AddComponent<AudioListener>();
        var light=new GameObject("Soft key").AddComponent<Light>();
        light.type=LightType.Directional;
        light.transform.rotation=Quaternion.Euler(39,-35,0);
        light.intensity=1.36f;
        RenderSettings.ambientLight=new Color(.53f,.62f,.72f);
        EditorSceneManager.SaveScene(scene,ScenePath);
        var list=EditorBuildSettings.scenes.ToList();
        if(!list.Any(o=>o.path==ScenePath)) list.Add(new EditorBuildSettingsScene(ScenePath,true));
        EditorBuildSettings.scenes=list.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("ROTATIONS SCENE READY");
    }

    public static void MakeAxesVisible()
    {
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var axes=GameObject.Find("Comparison/World axes");
        if(!axes) throw new InvalidOperationException("Missing overlay axes");
        var material=Surface("Axis overlay",Color.white,"Practicum/AxisOverlay");
        foreach(var line in axes.GetComponentsInChildren<LineRenderer>()) line.sharedMaterial=material;
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("ROTATIONS AXES VISIBLE");
    }

}
