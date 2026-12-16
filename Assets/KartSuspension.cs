using System;
using UnityEngine;

/// <summary>Four independent spring/dampers and one anti-roll pair per axle.</summary>
[Serializable]
public sealed class KartSuspension
{
    [Min(.05f)] public float restLength = .18f;
    [Min(1000f)] public float spring = 13500f;
    [Min(0f)] public float damper = 1350f;
    [Min(0f)] public float frontAntiRoll = 7200f;
    [Min(0f)] public float rearAntiRoll = 5200f;

    readonly bool[] contact = new bool[4];
    readonly float[] compression = new float[4];
    readonly float[] load = new float[4];
    readonly RaycastHit[] hits = new RaycastHit[4];

    public float Compression(int i) => compression[i];
    public float SpringLoad(int i) => load[i];
    public bool TryContact(int i, out RaycastHit hit)
    {
        hit = hits[i];
        return contact[i];
    }

    public static float SpringForce(float stiffness, float damping, float compression, float normalVelocity)
        => Mathf.Max(0f, stiffness * compression - damping * normalVelocity);

    public static float AntiRollForce(float stiffness, float leftCompression, float rightCompression)
        => stiffness * (leftCompression - rightCompression);

    public void Step(Rigidbody body, Transform[] points, Transform[] wheelMeshes, float radius,
                     LayerMask road, bool antiRoll)
    {
        for (int i = 0; i < 4; i++)
        {
            Transform point = points[i];
            contact[i] = Physics.Raycast(point.position, -point.up, out hits[i],
                restLength + radius, road, QueryTriggerInteraction.Ignore);
            if (contact[i])
            {
                compression[i] = Mathf.Clamp(restLength + radius - hits[i].distance, 0f, restLength);
                float normalVelocity = Vector3.Dot(body.GetPointVelocity(point.position), hits[i].normal);
                load[i] = SpringForce(spring, damper, compression[i], normalVelocity);
            }
            else
            {
                compression[i] = 0;
                load[i] = 0;
            }

            // In this project the pivot is 0.145m above the unloaded visual wheel center.
            var wheel = wheelMeshes[i];
            Vector3 position = wheel.localPosition;
            position.y = .145f - restLength + compression[i];
            wheel.localPosition = position;
        }

        if (antiRoll)
        {
            ApplyAxle(0, frontAntiRoll);
            ApplyAxle(2, rearAntiRoll);
        }

        for (int i = 0; i < 4; i++)
            if (contact[i])
                body.AddForceAtPosition(hits[i].normal * load[i], points[i].position, ForceMode.Force);
    }

    void ApplyAxle(int left, float stiffness)
    {
        int right = left + 1;
        if (!contact[left] || !contact[right]) return;
        float force = AntiRollForce(stiffness, compression[left], compression[right]);
        // Equal/opposite transfer; never pull a wheel toward the road.
        force = Mathf.Clamp(force, -load[left], load[right]);
        load[left] += force;
        load[right] -= force;
    }
}
