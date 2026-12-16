using UnityEngine;
[System.Serializable]
public sealed class KartEngine
{
    public float Rpm {get; private set;}
    public float Torque {get; private set;}
    public float Throttle {get; private set;}
    public void Reset(KartConfig c) { Rpm=c.idleRpm; Torque=0; Throttle=0; }
    public float Step(KartConfig c,float demand,float wheelSpeed,float dt)
    {
        Throttle=Mathf.MoveTowards(Throttle,Mathf.Clamp01(demand),4f*dt);
        float wheelFloor=Mathf.Abs(wheelSpeed)/c.wheelRadius*c.gearRatio*60f/(2f*Mathf.PI);
        float minimum=Mathf.Min(c.maxRpm,Mathf.Max(c.idleRpm,wheelFloor));
        float limiter=Mathf.Clamp01((c.maxRpm-Mathf.Max(Rpm,minimum))/(c.maxRpm*.06f));
        float indicated=Mathf.Max(0,c.torqueCurve.Evaluate(Rpm))*Throttle*limiter;
        // T = I * alpha. Coupled clutch/load resists speed above the shaft speed.
        float slipRate=(Rpm-minimum)*(2f*Mathf.PI/60f);
        float parasitic=1.3f+Mathf.Max(0,slipRate)*2.1f;
        Rpm=Mathf.Clamp(Rpm+(indicated-parasitic)/c.flywheelInertia*dt*60f/(2f*Mathf.PI),minimum,c.maxRpm);
        limiter=Mathf.Clamp01((c.maxRpm-Rpm)/(c.maxRpm*.06f));
        Torque=Mathf.Max(0,c.torqueCurve.Evaluate(Rpm))*Throttle*limiter;
        return Torque*c.gearRatio*.9f/c.wheelRadius;
    }
}
