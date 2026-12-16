using UnityEngine;

public sealed class FlyingTarget : MonoBehaviour
{
    TargetSpawner owner;
    Rigidbody body;
    Collider targetCollider;
    Renderer shell;
    float endTime;
    bool finished;
    public float Mass => body.mass;

    public void Setup(TargetSpawner source,Vector3 direction,float mass,float ttl)
    {
        owner=source;
        body=GetComponent<Rigidbody>();
        targetCollider=GetComponent<Collider>();
        shell=GetComponent<Renderer>();
        body.mass=mass;
        body.useGravity=false;
        body.linearDamping=0;
        body.constraints=RigidbodyConstraints.FreezePositionY|RigidbodyConstraints.FreezePositionZ|RigidbodyConstraints.FreezeRotation;
        body.linearVelocity=direction;
        endTime=Time.time+ttl;
    }

    void Update()
    {
        if(!finished && (Time.time>=endTime || Mathf.Abs(transform.position.x)>12f)) Destroy(gameObject);
    }

    public void Pop()
    {
        if(finished) return;
        finished=true;
        targetCollider.enabled=false;
        body.linearVelocity=Vector3.zero;
        var properties=new MaterialPropertyBlock();
        properties.SetColor("_Color",new Color(.25f,.95f,.48f));
        shell.SetPropertyBlock(properties);
        owner.RegisterHit();
        Destroy(gameObject,.28f);
    }
}

