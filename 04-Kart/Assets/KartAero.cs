using System;
using UnityEngine;

/// <summary>Optional teaching model; the graded scene uses its original drag instead.</summary>
[Serializable]
public sealed class KartAero
{
    [Min(0)] public float airDensity = 1.225f;
    [Min(0)] public float dragCoefficient = .9f;
    [Min(0)] public float frontalArea = .9f;
    [Min(0)] public float wingArea = 1.15f;
    [Min(0)] public float liftSlopePerDegree = .05f;
    [Range(0,30)] public float wingAngleDeg = 15f;
    [Min(0)] public float wingDragRatio = .15f;
    [Min(0)] public float groundEffectStrength = 28f;
    [Min(.05f)] public float minimumClearance = .12f;

    public float Drag { get; private set; }
    public float Wing { get; private set; }
    public float GroundEffect { get; private set; }
    public float RideHeight { get; private set; }

    public static float DynamicPressure(float density, float speed) => .5f * density * speed * speed;
    public static float GroundForce(float strength, float height, float minimumHeight)
        => strength / Mathf.Max(height, minimumHeight);

    public void Step(Rigidbody body, Transform rearWing, LayerMask road, bool useGroundEffect)
    {
        Vector3 velocity = body.linearVelocity;
        float pressure = DynamicPressure(airDensity, velocity.magnitude);
        Wing = pressure * liftSlopePerDegree * wingAngleDeg * wingArea;
        Drag = pressure * dragCoefficient * frontalArea + Wing * wingDragRatio;
        body.AddForce(-velocity.normalized * Drag, ForceMode.Force);
        body.AddForceAtPosition(-body.transform.up * Wing, rearWing.position, ForceMode.Force);
        Vector3 up = body.transform.up;
        Vector3 origin = body.position + up * .30f;
        GroundEffect = 0;
        RideHeight = -1;
        if (Physics.Raycast(origin, -up, out var hit, 1.3f, road, QueryTriggerInteraction.Ignore))
        {
            // Chassis underside is 0.20m below the root; subtract ray start offset too.
            RideHeight = Mathf.Max(0, hit.distance - .50f);
            if (useGroundEffect)
            {
                GroundEffect = GroundForce(groundEffectStrength, RideHeight, minimumClearance);
                body.AddForce(-up * GroundEffect, ForceMode.Force);
            }
        }
    }
}
