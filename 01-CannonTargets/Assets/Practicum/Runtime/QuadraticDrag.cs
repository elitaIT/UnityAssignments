using System;
using UnityEngine;

// Forces for Unity's fictional physics exercise.
[RequireComponent(typeof(Rigidbody),typeof(SphereCollider))]
public sealed class QuadraticDrag : MonoBehaviour
{
    [SerializeField, Min(.001f)] float mass = 1f;
    [SerializeField, Min(.03f)] float radius = .25f;
    public float Mass => mass;
    public float Radius => radius;
    public event Action<Vector3> Impacted;
    public const float Lifetime = 8f;
    public const int ProjectileLayer = 2;
    Rigidbody body;
    Vector3 wind;
    bool flying;
    bool airResistance;

    void Awake() { body=GetComponent<Rigidbody>(); }

    public void SetPhysicalParams(float newMass,float newRadius)
    {
        mass=Mathf.Max(.001f,newMass);
        radius=Mathf.Max(.03f,newRadius);
        transform.localScale=Vector3.one*(2f*radius);
        body.mass=mass;
    }

    public static Vector3 DragAcceleration(Vector3 velocity,float mass,float radius,Vector3 wind)
    {
        var relative=velocity-wind;
        return -(.5f*1.225f*.47f*Mathf.PI*radius*radius/mass)*relative.magnitude*relative;
    }

    public static bool Trace(Vector3 from,Vector3 to,float radius,out RaycastHit hit)
    {
        var d=to-from;
        return Physics.SphereCast(from,radius,d.normalized,out hit,d.magnitude,
            ~(1<<ProjectileLayer),QueryTriggerInteraction.Ignore);
    }

    public void Launch(Vector3 velocity,Vector3 windVelocity,bool withAirResistance=true)
    {
        wind=windVelocity;
        airResistance=withAirResistance;
        Physics.IgnoreLayerCollision(ProjectileLayer,ProjectileLayer,true);
        body.linearDamping=0;
        body.useGravity=true;
        body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        body.linearVelocity=velocity;
        flying=true;
        Destroy(gameObject,Lifetime);
    }

    void FixedUpdate()
    {
        if(flying && airResistance) body.AddForce(DragAcceleration(body.linearVelocity,mass,radius,wind),ForceMode.Acceleration);
    }

    void OnCollisionEnter(Collision collision)
    {
        if(!flying) return;
        flying=false;
        Impacted?.Invoke(body.position);
        if(collision.collider.TryGetComponent<FlyingTarget>(out var target)) target.Pop();
        Destroy(gameObject);
    }
}

