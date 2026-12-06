using System.Collections.Generic;
using UnityEngine;

namespace ProjectRocket.Presentation.Visual
{
    /// <summary>
    /// Menghasilkan garis outline visual di sekeliling batas tepi Tilemap menggunakan data loop dari CompositeCollider2D.
    /// Hanya menggambar kontur luar/dalam yang menghadap ruang kosong, tanpa garis sekat di dalam tilemap.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(CompositeCollider2D))]
    public class TilemapCompositeOutline : MonoBehaviour
    {
        [Header("Outline Styling")]
        [Tooltip("Material yang digunakan untuk rendering LineRenderer outline.")]
        [SerializeField] private Material lineMaterial;

        [Tooltip("Warna garis outline (default: #140A34 sesuai style StartPad dan Rocket).")]
        [SerializeField] private Color outlineColor = new Color32(20, 10, 52, 255);

        [Tooltip("Ketebalan garis outline dalam satuan world unit.")]
        [Range(0.01f, 0.2f)]
        [SerializeField] private float lineWidth = 0.08f;

        [Tooltip("Sorting layer untuk outline.")]
        [SerializeField] private string sortingLayerName = "Default";

        [Tooltip("Sorting order (harus lebih tinggi dari TilemapRenderer agar tampil di depan).")]
        [SerializeField] private int sortingOrder = 14;

        [Header("Filtering")]
        [Tooltip("Jika dicentang, batas frame layar terluar (layar 32x18) tidak akan digambar outlinenya.")]
        [SerializeField] private bool ignoreScreenBounds = true;

        [Tooltip("Ambang batas ukuran path yang dianggap sebagai batas layar terluar.")]
        [SerializeField] private Vector2 screenBoundsThreshold = new Vector2(31.5f, 17.5f);

        [Header("Corner Smoothing")]
        [Range(0, 8)]
        [SerializeField] private int cornerVertices = 2;

        private CompositeCollider2D compositeCollider;
        private readonly List<LineRenderer> activeLineRenderers = new List<LineRenderer>();

        private const string ContainerName = "_GeneratedOutlines";

        private void Awake()
        {
            if (IsPrefabDiskAsset()) return;
            compositeCollider = GetComponent<CompositeCollider2D>();
            GenerateOutlines();
        }

        private void OnEnable()
        {
            if (IsPrefabDiskAsset()) return;
            if (compositeCollider == null)
            {
                compositeCollider = GetComponent<CompositeCollider2D>();
            }
            GenerateOutlines();
        }

        private void OnDisable()
        {
            if (!Application.isPlaying)
            {
                Transform container = transform.Find(ContainerName);
                if (container != null)
                {
                    DestroyImmediate(container.gameObject);
                }
            }
        }

        private bool IsPrefabDiskAsset()
        {
#if UNITY_EDITOR
            if (UnityEditor.PrefabUtility.IsPartOfPrefabAsset(gameObject)) return true;
            if (!gameObject.scene.IsValid() || string.IsNullOrEmpty(gameObject.scene.name)) return true;
#endif
            return false;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (IsPrefabDiskAsset()) return;

            if (compositeCollider == null)
            {
                compositeCollider = GetComponent<CompositeCollider2D>();
            }

            // Jangan panggil AddComponent/Instantiate secara synchronous di OnValidate karena dilarang saat scene serialization & build
            UnityEditor.EditorApplication.delayCall -= OnEditorValidateDelayed;
            UnityEditor.EditorApplication.delayCall += OnEditorValidateDelayed;
        }

        private void OnEditorValidateDelayed()
        {
            if (this == null || IsPrefabDiskAsset()) return;
            GenerateOutlines();
        }
#endif

        /// <summary>
        /// Menghasilkan atau memperbarui LineRenderer untuk setiap loop path di CompositeCollider2D.
        /// </summary>
        [ContextMenu("Regenerate Outlines")]
        public void GenerateOutlines()
        {
            if (IsPrefabDiskAsset() || compositeCollider == null)
            {
                return;
            }

            Transform container = transform.Find(ContainerName);
            if (container == null)
            {
                GameObject containerGo = new GameObject(ContainerName);
                containerGo.hideFlags = HideFlags.DontSaveInEditor;

                try
                {
                    containerGo.transform.SetParent(transform, false);
                }
                catch
                {
                    if (Application.isPlaying) Destroy(containerGo);
                    else DestroyImmediate(containerGo);
                    return;
                }

                if (containerGo.transform.parent != transform)
                {
                    if (Application.isPlaying) Destroy(containerGo);
                    else DestroyImmediate(containerGo);
                    return;
                }

                containerGo.transform.localPosition = Vector3.zero;
                containerGo.transform.localRotation = Quaternion.identity;
                containerGo.transform.localScale = Vector3.one;
                container = containerGo.transform;
            }

            activeLineRenderers.Clear();
            int childCount = container.childCount;
            for (int c = 0; c < childCount; c++)
            {
                LineRenderer lr = container.GetChild(c).GetComponent<LineRenderer>();
                if (lr != null)
                {
                    activeLineRenderers.Add(lr);
                }
            }

            int pathCount = compositeCollider.pathCount;
            int validPathIndex = 0;

            for (int i = 0; i < pathCount; i++)
            {
                int pointCount = compositeCollider.GetPathPointCount(i);
                if (pointCount < 3)
                {
                    continue;
                }

                Vector2[] pathPoints = new Vector2[pointCount];
                compositeCollider.GetPath(i, pathPoints);

                // Periksa apakah path ini adalah batas layar terluar (outer frame)
                if (ignoreScreenBounds && IsOuterScreenBoundary(pathPoints))
                {
                    continue;
                }

                LineRenderer lineRenderer = GetOrCreateLineRenderer(container, validPathIndex);
                ConfigureLineRenderer(lineRenderer, pathPoints);
                validPathIndex++;
            }

            // Nonaktifkan LineRenderer yang berlebih
            for (int j = validPathIndex; j < activeLineRenderers.Count; j++)
            {
                if (activeLineRenderers[j] != null)
                {
                    activeLineRenderers[j].gameObject.SetActive(false);
                }
            }
        }

        private bool IsOuterScreenBoundary(Vector2[] points)
        {
            float minX = float.MaxValue, maxX = float.MinValue;
            float minY = float.MaxValue, maxY = float.MinValue;

            for (int i = 0; i < points.Length; i++)
            {
                if (points[i].x < minX) minX = points[i].x;
                if (points[i].x > maxX) maxX = points[i].x;
                if (points[i].y < minY) minY = points[i].y;
                if (points[i].y > maxY) maxY = points[i].y;
            }

            float width = maxX - minX;
            float height = maxY - minY;

            return width >= screenBoundsThreshold.x && height >= screenBoundsThreshold.y;
        }

        private LineRenderer GetOrCreateLineRenderer(Transform container, int index)
        {
            if (index < activeLineRenderers.Count && activeLineRenderers[index] != null)
            {
                activeLineRenderers[index].gameObject.SetActive(true);
                return activeLineRenderers[index];
            }

            GameObject lineGo = new GameObject($"Outline_{index}");
            lineGo.transform.SetParent(container, false);
            lineGo.transform.localPosition = Vector3.zero;
            lineGo.transform.localRotation = Quaternion.identity;
            lineGo.transform.localScale = Vector3.one;
            lineGo.hideFlags = HideFlags.DontSaveInEditor;

            LineRenderer newLr = lineGo.AddComponent<LineRenderer>();
            activeLineRenderers.Add(newLr);
            return newLr;
        }

        private void ConfigureLineRenderer(LineRenderer line, Vector2[] points)
        {
            line.useWorldSpace = false;
            line.loop = true;
            line.startWidth = lineWidth;
            line.endWidth = lineWidth;
            line.numCornerVertices = cornerVertices;
            line.numCapVertices = 0;
            line.sortingLayerName = sortingLayerName;
            line.sortingOrder = sortingOrder;

            if (lineMaterial != null)
            {
                line.sharedMaterial = lineMaterial;
            }

            line.startColor = outlineColor;
            line.endColor = outlineColor;

            Vector3[] positions = new Vector3[points.Length];
            for (int p = 0; p < points.Length; p++)
            {
                // Sedikit di depan Tilemap (Z = -0.01) agar tidak z-fighting
                positions[p] = new Vector3(points[p].x, points[p].y, -0.01f);
            }

            line.positionCount = positions.Length;
            line.SetPositions(positions);
        }
    }
}
