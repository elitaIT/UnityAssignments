using UnityEngine;
public sealed class KartCamera : MonoBehaviour
{
    public Transform target;
    Vector3 velocity;
    void LateUpdate()
    {
        if(!target)return;
        Vector3 flat=Vector3.ProjectOnPlane(target.forward,Vector3.up).normalized;
        Vector3 wanted=target.position-flat*6.8f+Vector3.up*3.7f;
        transform.position=Vector3.SmoothDamp(transform.position,wanted,ref velocity,.12f);
        Vector3 ahead=target.position+flat*2.7f+Vector3.up*.35f;
        transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(ahead-transform.position),1-Mathf.Exp(-9*Time.deltaTime));
    }
}
