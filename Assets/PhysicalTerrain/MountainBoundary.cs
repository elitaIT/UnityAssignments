using UnityEngine;

namespace CourseScenery
{
    // Physical, closed terrain perimeter. The renderer and collider share the same mesh.
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class MountainBoundary : MonoBehaviour
    {
        [SerializeField] private Material material;
        [SerializeField] private Vector2 radius = new Vector2(230, 260);
        [SerializeField] private float height = 90;
        [SerializeField] private float containmentHeight = 2500;
        private Mesh ridge, limit;
        private GameObject surfaceObject, upperObject;
        private const HideFlags GeneratedFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;

        private const int Segments = 192;
        // Inner foot, broken foothills, crest, outer slope, outer foot.
        private static readonly float[] ProfileR = { .72f, .78f, .86f, .94f, 1f, 1.07f, 1.18f };
        private static readonly float[] ProfileH = { 0f, .09f, .30f, .63f, 1f, .51f, 0f };

        private void OnEnable()
        {
#if UNITY_EDITOR
            if (!Application.IsPlaying(gameObject))
            {
                UnityEditor.EditorApplication.delayCall += BuildEditorPreview;
                return;
            }
#endif
            BuildPerimeter();
        }

#if UNITY_EDITOR
        private void BuildEditorPreview()
        {
            if (this && isActiveAndEnabled && gameObject.scene.IsValid()
                && gameObject.scene.isLoaded && !UnityEditor.EditorUtility.IsPersistent(this))
                BuildPerimeter();
        }
#endif

        private void BuildPerimeter()
        {
            if (surfaceObject || !material) return;
            ridge = CreateRidge(out var crest);
            ridge.hideFlags = GeneratedFlags;
            surfaceObject = CreateGeneratedChild("3D mountain slopes (solid MeshCollider)");
            surfaceObject.AddComponent<MeshFilter>().sharedMesh = ridge;
            var renderer = surfaceObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            surfaceObject.AddComponent<MeshCollider>().sharedMesh = ridge;

            if (containmentHeight <= height * 1.5f) return;
            // Keep the extension exactly above the crest, not in front of the visible slopes.
            limit = CreateUpperBoundary(crest);
            limit.hideFlags = GeneratedFlags;
            upperObject = CreateGeneratedChild("Airspace limit above ridge (collider)");
            upperObject.AddComponent<MeshCollider>().sharedMesh = limit;
        }

        private GameObject CreateGeneratedChild(string label)
        {
            var child = new GameObject(label) { hideFlags = GeneratedFlags, layer = gameObject.layer };
            child.transform.SetParent(transform, false);
            return child;
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall -= BuildEditorPreview;
#endif
            DestroyGenerated(surfaceObject);
            DestroyGenerated(upperObject);
            DestroyGenerated(ridge);
            DestroyGenerated(limit);
            surfaceObject = upperObject = null;
            ridge = limit = null;
        }

        private static void DestroyGenerated(Object value)
        {
            if (!value) return;
            if (Application.isPlaying) Destroy(value);
            else DestroyImmediate(value);
        }

        private Mesh CreateRidge(out Vector3[] crest)
        {
            int rings = ProfileR.Length;
            var vertices = new Vector3[Segments * rings];
            var colors = new Color[vertices.Length];
            var triangles = new int[Segments * (rings - 1) * 6];
            crest = new Vector3[Segments];
            // Unevenly spaced summits, separated by saddles, on a closed continuous ridge.
            var grass = new Color(.26f, .34f, .19f);
            var scree = new Color(.37f, .31f, .24f);
            var darkRock = new Color(.27f, .29f, .31f);
            var paleRock = new Color(.57f, .52f, .46f);
            var summit = new Color(.82f, .85f, .83f);

            for (int i = 0; i < Segments; ++i)
            {
                float a = i * 2f * Mathf.PI / Segments;
                float angle = a * Mathf.Rad2Deg;
                float peak = SummitProfile(angle);
                float radial = 1f + .035f * Mathf.Sin(a * 5f + .30f) + .019f * Mathf.Sin(a * 11f);
                // Channels travel from crest down the slopes instead of following flat horizontal rings.
                float gully = Mathf.Sin(17f * a + .8f * Mathf.Sin(5f * a));
                float fractured = Mathf.Sin(31f * a - .7f) * .55f + Mathf.Sin(43f * a + .2f) * .45f;
                float faceTone = Mathf.SmoothStep(0f, 1f, .5f + .25f * gully + .22f * fractured);

                for (int j = 0; j < rings; ++j)
                {
                    int v = j * Segments + i;
                    float profile = ProfileH[j];
                    float erosion = Mathf.Sin(Mathf.PI * profile);
                    float h = profile * peak + erosion * (.069f * gully + .025f * fractured);
                    h = Mathf.Max(0f, h);
                    float r = (ProfileR[j] + erosion * (.020f * gully + .009f * fractured)) * radial;
                    vertices[v] = new Vector3(Mathf.Cos(a) * radius.x * r, -1.3f + h * height,
                        Mathf.Sin(a) * radius.y * r);
                    float rockLine = h + .055f * fractured;
                    Color foothill = Color.Lerp(grass, scree, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.08f, .24f, rockLine)));
                    Color rock = Color.Lerp(darkRock, paleRock, faceTone);
                    Color slope = Color.Lerp(foothill, rock, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.17f, .41f, rockLine)));
                    float cap = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.82f, .97f, rockLine + .035f * gully));
                    colors[v] = Color.Lerp(slope, summit, cap * .90f);
                    if (j == 4) crest[i] = vertices[v];
                }
            }

            int k = 0;
            for (int j = 0; j < rings - 1; ++j)
            for (int i = 0; i < Segments; ++i)
            {
                int a = j * Segments + i, b = j * Segments + (i + 1) % Segments;
                int c = a + Segments, d = b + Segments;
                triangles[k++] = a; triangles[k++] = b; triangles[k++] = c;
                triangles[k++] = b; triangles[k++] = d; triangles[k++] = c;
            }

            var mesh = new Mesh { name = "Closed mountain chain" };
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static readonly float[] PeakAngles = { 12f, 45f, 82f, 124f, 152f, 183f, 226f, 258f, 298f, 331f };
        private static readonly float[] PeakWidths = { 24f, 21f, 31f, 23f, 23f, 29f, 34f, 23f, 27f, 25f };
        private static readonly float[] PeakHeights = { .95f, .66f, 1.08f, .86f, .62f, .94f, 1.12f, .69f, 1.02f, .72f };

        private static float SummitProfile(float angle)
        {
            float h = .32f;
            for (int i = 0; i < PeakAngles.Length; ++i)
            {
                float offset = Mathf.DeltaAngle(PeakAngles[i], angle);
                float width = PeakWidths[i] * (offset < 0f ? .86f : 1.14f);
                float profile = Mathf.Clamp01(1f - Mathf.Abs(offset) / width);
                h = Mathf.Max(h, .32f + (PeakHeights[i] - .32f) * profile * (.76f + .24f * profile));
            }

            float a = angle * Mathf.Deg2Rad;
            return Mathf.Max(.29f, h + .025f * Mathf.Sin(19f * a + .4f) + .015f * Mathf.Sin(33f * a + .8f));
        }

        private Mesh CreateUpperBoundary(Vector3[] crest)
        {
            var vertices = new Vector3[Segments * 2];
            var triangles = new int[Segments * 6];
            for (int i = 0; i < Segments; ++i)
            {
                vertices[i] = crest[i] - Vector3.up * .25f;
                vertices[i + Segments] = new Vector3(crest[i].x, containmentHeight, crest[i].z);
                int j = (i + 1) % Segments, k = i * 6;
                triangles[k] = i; triangles[k + 1] = j; triangles[k + 2] = i + Segments;
                triangles[k + 3] = j; triangles[k + 4] = j + Segments; triangles[k + 5] = i + Segments;
            }
            var mesh = new Mesh { name = "Above-ridge airspace limit" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
