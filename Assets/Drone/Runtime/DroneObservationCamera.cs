using UnityEngine;

namespace SimulationCourse
{
    public sealed class DroneObservationCamera : MonoBehaviour
    {
        [SerializeField] private Transform subject;
        [SerializeField] private bool courseView;
        private Vector3 velocity;

        private void LateUpdate()
        {
            if (!subject) return;
            Vector3 focus = subject.position;
            Vector3 offset = courseView ? new Vector3(0f, 2.8f, -7.5f) : new Vector3(4.5f, 3.2f, -6.5f);
            transform.position = Vector3.SmoothDamp(transform.position, focus + offset, ref velocity, 0.14f);
            transform.LookAt(focus + (courseView ? new Vector3(0f, 0.3f, 5f) : Vector3.zero));
        }
    }
}
