using UnityEngine;
[CreateAssetMenu(menuName="Karting/Kart Configuration")]
public sealed class KartConfig : ScriptableObject
{
    [Min(1)] public float mass=220, frontStiffness=380, rearStiffness=470, brakeForce=4000;
    [Range(.05f,.95f)] public float frontWeight=.53f;
    [Range(.1f,2)] public float friction=1.15f;
    [Min(0)] public float rollingResistance=.025f, aeroDrag=.11f;
    [Range(0,40)] public float maxSteerAngle=28;
    [Range(.03f,1)] public float rearHandbrakeGrip=.11f;
    [Min(1)] public float idleRpm=1000, maxRpm=6500, gearRatio=9.8f;
    [Min(.01f)] public float flywheelInertia=.22f, wheelRadius=.235f;
    public AnimationCurve torqueCurve = new AnimationCurve(
        new Keyframe(900,19),new Keyframe(2200,30),new Keyframe(3800,38),
        new Keyframe(5000,36),new Keyframe(5800,32),new Keyframe(6250,28),new Keyframe(6600,22));
}
