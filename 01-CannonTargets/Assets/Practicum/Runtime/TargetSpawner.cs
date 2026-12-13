using System.Collections.Generic;
using UnityEngine;

public sealed class TargetSpawner : MonoBehaviour
{
    const int TargetLayer=8;
    [SerializeField] Material targetMaterial;
    [SerializeField] FlyingTarget targetPrefab;
    [SerializeField, Min(1)] int maximumTargets=5;
    [SerializeField, Min(.1f)] float spawnInterval=.9f;
    readonly List<FlyingTarget> active=new List<FlyingTarget>();
    float nextSpawn;
    public int Score { get; private set; }
    public void SetMaterial(Material value) => targetMaterial=value;
    public void RegisterHit() => Score++;

    void Awake() { Physics.IgnoreLayerCollision(TargetLayer,TargetLayer,true); }

    void Update()
    {
        active.RemoveAll(t=>t==null);
        if(Time.time<nextSpawn || active.Count>=maximumTargets) return;
        nextSpawn=Time.time+spawnInterval;
        float side=Random.value<.5f ? -1f : 1f;
        float mass=Random.Range(.5f,2f);
        float radius=Random.Range(.35f,.68f);
        var position=new Vector3(side*10.5f,Random.Range(1.3f,4.2f),Random.Range(1f,9f));
        FlyingTarget behavior;
        if(targetPrefab) behavior=Instantiate(targetPrefab,position,Quaternion.identity);
        else
        {
            var sphere=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.AddComponent<Rigidbody>();
            behavior=sphere.AddComponent<FlyingTarget>();
            behavior.transform.position=position;
        }
        behavior.name="Flying target";
        behavior.gameObject.layer=TargetLayer;
        behavior.transform.localScale=Vector3.one*(2f*radius);
        behavior.GetComponent<Renderer>().sharedMaterial=targetMaterial;
        behavior.Setup(this,Vector3.right*(-side*Random.Range(1.7f,3.6f)),mass,14f);
        active.Add(behavior);
    }
}

