using UnityEngine;

namespace SimulationCourse
{
    [DisallowMultipleComponent, RequireComponent(typeof(BoxCollider))]
    public sealed class Gate : MonoBehaviour
    {
        [SerializeField] private Renderer[] frame;
        [SerializeField] private float halfWidth = 2.5f;
        [SerializeField] private float halfHeight = 2f;

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private GateCourse course;
        private BoxCollider opening;
        private MaterialPropertyBlock block;
        private bool enteredFromFront, struck;
        private int lastContactFixedTick = int.MinValue;
        public int Index { get; private set; }

        public void Bind(GateCourse owner, int index)
        {
            course = owner;
            Index = index;
            opening = GetComponent<BoxCollider>();
            opening.isTrigger = true;
        }

        public void SetColor(Color color)
        {
            block ??= new MaterialPropertyBlock();
            block.SetColor(ColorId, color);
            foreach (var renderer in frame) renderer.SetPropertyBlock(block);
        }

        private static int FixedTick => Mathf.RoundToInt(Time.fixedTime / Time.fixedDeltaTime);
        public void RegisterContact()
        {
            lastContactFixedTick = FixedTick;
            if (enteredFromFront) struck = true;
        }

        public void ResetAttempt()
        {
            enteredFromFront = false;
            struck = false;
            lastContactFixedTick = int.MinValue;
        }

        // Score one pass per vehicle using the original root box. The two visual
        // landing rails are physical colliders and still register bar contact.
        private bool IsScoringCollider(Collider other)
        {
            Rigidbody vehicle = other.attachedRigidbody;
            return course != null && course.IsVehicle(vehicle) && other.transform == vehicle.transform;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsScoringCollider(other)) return;
            var vehicle = other.attachedRigidbody;
            enteredFromFront = transform.InverseTransformPoint(vehicle.position).z < 0f;
            struck = lastContactFixedTick == FixedTick;
        }

        private void OnTriggerExit(Collider other)
        {
            if (!IsScoringCollider(other)) return;
            var vehicle = other.attachedRigidbody;
            var collider = other as BoxCollider;
            Vector3 localCenter = transform.InverseTransformPoint(other.bounds.center);
            bool forward = Vector3.Dot(vehicle.linearVelocity, transform.forward) > 0f;
            float rightExtent = collider ? ExtentOn(collider, transform.right) : 0.3f;
            float upExtent = collider ? ExtentOn(collider, transform.up) : 0.3f;
            float forwardExtent = collider ? ExtentOn(collider, transform.forward) : 0.3f;
            bool clearedBack = localCenter.z + 0.045f >= opening.size.z * 0.5f + forwardExtent;
            bool inside = Mathf.Abs(localCenter.x) + rightExtent <= halfWidth + 0.005f &&
                          Mathf.Abs(localCenter.y) + upExtent <= halfHeight + 0.005f;
            bool score = enteredFromFront && !struck && forward && clearedBack && inside;
            enteredFromFront = false;
            struck = false;
            if (score) course.OnCleanPass(this);
        }

        private static float ExtentOn(BoxCollider box, Vector3 direction)
        {
            var t = box.transform;
            var h = box.size * 0.5f;
            return Mathf.Abs(Vector3.Dot(t.TransformVector(Vector3.right * h.x), direction)) +
                   Mathf.Abs(Vector3.Dot(t.TransformVector(Vector3.up * h.y), direction)) +
                   Mathf.Abs(Vector3.Dot(t.TransformVector(Vector3.forward * h.z), direction));
        }
    }
}
