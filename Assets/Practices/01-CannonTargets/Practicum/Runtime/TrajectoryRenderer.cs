using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public sealed class TrajectoryRenderer : MonoBehaviour
{
    readonly Vector3[] positions=new Vector3[401];
    public Vector3 Wind { get; set; }
    public bool AirResistance { get; set; } = true;
    LineRenderer line;

    void Awake() { line=GetComponent<LineRenderer>(); }

    public Vector3 Draw(Vector3 position,Vector3 velocity,float mass,float radius)
    {
        float dt=Time.fixedDeltaTime;
        int count=1;
        positions[0]=position;
        Physics.SyncTransforms();
        for(int i=1;i<positions.Length;++i)
        {
            velocity+=(Physics.gravity+(AirResistance ? QuadraticDrag.DragAcceleration(velocity,mass,radius,Wind) : Vector3.zero))*dt;
            var step=velocity*dt;
            var next=position+step;
            if(QuadraticDrag.Trace(position,next,radius,out var hit))
            {
                positions[count++]=position+step.normalized*hit.distance;
                break;
            }
            positions[count++]=next;
            position=next;
        }
        line.positionCount=count;
        line.SetPositions(positions);
        return positions[count-1];
    }
}

