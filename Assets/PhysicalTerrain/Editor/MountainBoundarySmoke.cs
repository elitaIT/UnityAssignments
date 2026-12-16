using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CourseScenery
{
    internal static class MountainBoundarySmoke
    {
        [MenuItem("Tools/Course/Verify physical mountain perimeter", true)]
        private static bool CanVerify() => !EditorApplication.isCompiling;

        [MenuItem("Tools/Course/Verify physical mountain perimeter")]
        private static void Verify()
        {
            var boundary = Object.FindFirstObjectByType<MountainBoundary>();
            if (!boundary)
            {
                Debug.LogError("Mountain boundary is missing from the active scene.");
                return;
            }
            var filter = boundary.GetComponentInChildren<MeshFilter>();
            var ridge = filter ? filter.GetComponent<MeshCollider>() : null;
            if (!ridge || !filter || !ridge.sharedMesh || ridge.sharedMesh != filter.sharedMesh)
            {
                Debug.LogError("Visible ridge and collision mesh do not match.", boundary);
                return;
            }
            var upper = boundary.GetComponentsInChildren<MeshCollider>().FirstOrDefault(c => c != ridge);
            int checks = 0, missed = 0;
            Vector3 center = boundary.transform.position;
            float range = ridge.bounds.extents.magnitude * 1.4f;
            float high = upper ? Mathf.Min(upper.bounds.max.y - 1, ridge.bounds.max.y + 5) : 0;
            Physics.SyncTransforms();
            for (int i = 0; i < 360; i++)
            {
                float radians = i * Mathf.Deg2Rad;
                Vector3 direction = new Vector3(Mathf.Cos(radians), 0, Mathf.Sin(radians));
                checks++;
                if (!ridge.Raycast(new Ray(center + Vector3.up * 2, direction), out _, range)) missed++;
                if (!upper) continue;
                checks++;
                if (!upper.Raycast(new Ray(center + Vector3.up * high, direction), out _, range)) missed++;
            }
            string result = $"Mountain boundary: {checks - missed}/{checks} perimeter rays hit an actual collider.";
            if (missed == 0) Debug.Log(result, boundary);
            else Debug.LogError(result, boundary);
        }
    }
}
