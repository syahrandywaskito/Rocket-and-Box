using System.Collections.Generic;
using ProjectRocket.Core;
using UnityEngine;

namespace ProjectRocket.Gameplay
{
    /// <summary>
    /// Mengelola visual jalur kabel/kawat (LineRenderer) statis dari SwitchPad menuju Door.
    /// Mendukung pewarnaan otomatis sesuai warna SwitchPad dengan outline gelap #140A34,
    /// auto-discovery Door target, serta waypoint perantara yang dapat diedit bebas di Inspector.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(LineRenderer))]
    public class SwitchPadWire : MonoBehaviour
    {
        [Header("Door Target & Auto Discovery")]
        [Tooltip("Komponen Door yang menjadi ujung akhir kabel. Jika kosong, script otomatis mencari Door di level yang switchPad-nya merujuk ke SwitchPad ini.")]
        [SerializeField] private Door targetDoor;

        [Tooltip("Transform titik tempel spesifik pada Door (opsional). Jika kosong, menggunakan posisi tengah Door.")]
        [SerializeField] private Transform doorAttachPoint;

        [Tooltip("Offset titik awal kabel relatif terhadap posisi SwitchPad.")]
        [SerializeField] private Vector2 padAttachOffset = new Vector2(0f, -0.3f);

        [Tooltip("Offset titik akhir kabel pada target Door.")]
        [SerializeField] private Vector2 doorAttachOffset = Vector2.zero;

        [Header("Waypoints (Titik Belokan Manual)")]
        [Tooltip("Daftar titik belokan kabel di antara SwitchPad dan Door (koordinat lokal terhadap SwitchPad).")]
        [SerializeField] private List<Vector2> waypoints = new List<Vector2>();

        [Header("Visual & Styling")]
        [Tooltip("Ketebalan garis kabel (world units).")]
        [Range(0.02f, 0.5f)]
        [SerializeField] private float wireWidth = 0.22f;

        [Tooltip("Material kabel ber-outline (menggunakan shader ProjectRocket/OutlinedLine2D).")]
        [SerializeField] private Material wireMaterial;

        [Tooltip("Warna outline kabel (default: #140A34).")]
        [SerializeField] private Color outlineColor = new Color32(20, 10, 52, 255);

        [Tooltip("Rasio ketebalan border outline di tiap sisi (0.0 - 0.45).")]
        [Range(0.05f, 0.45f)]
        [SerializeField] private float outlineThickness = 0.25f;

        [Tooltip("Sorting layer untuk kabel.")]
        [SerializeField] private string sortingLayerName = "Default";

        [Tooltip("Sorting order kabel (disarankan di belakang pad/pintu agar ujung kabel tertutup rapi).")]
        [SerializeField] private int sortingOrder = 0;

        [Tooltip("Kunci posisi kabel ke anchor awal saat play mode agar kabel tidak ikut bergerak naik-turun oleh efek hover/bobbing SwitchPad.")]
        [SerializeField] private bool lockWireAnchorInPlayMode = true;

        private LineRenderer lineRenderer;
        private SwitchPad parentSwitchPad;
        private IPuzzleColorEntity colorEntity;
        private MaterialPropertyBlock propertyBlock;

        private Vector3 initialPadPosition;
        private Quaternion initialPadRotation = Quaternion.identity;
        private bool hasCachedPadTransform;

        private static readonly int ColorPropId = Shader.PropertyToID("_Color");
        private static readonly int OutlineColorPropId = Shader.PropertyToID("_OutlineColor");
        private static readonly int OutlineThicknessPropId = Shader.PropertyToID("_OutlineThickness");

        public Door TargetDoor
        {
            get => targetDoor;
            set
            {
                targetDoor = value;
                UpdateWireGeometry();
            }
        }

        public List<Vector2> Waypoints => waypoints;

        public Vector2 DoorAttachOffset
        {
            get => doorAttachOffset;
            set
            {
                doorAttachOffset = value;
                UpdateWireGeometry();
            }
        }

        public float DoorOffsetY
        {
            get => doorAttachOffset.y;
            set
            {
                doorAttachOffset.y = value;
                UpdateWireGeometry();
            }
        }

        public Vector2 PadAttachOffset
        {
            get => padAttachOffset;
            set
            {
                padAttachOffset = value;
                UpdateWireGeometry();
            }
        }

        public Vector3 GetPadBaseWorldPosition()
        {
            return (Application.isPlaying && lockWireAnchorInPlayMode && hasCachedPadTransform) 
                ? initialPadPosition 
                : transform.position;
        }

        public Vector3 GetPadAttachWorldPosition()
        {
            return GetPadBaseWorldPosition() + (Vector3)padAttachOffset;
        }

        public Vector3 GetDoorBaseWorldPosition()
        {
            if (doorAttachPoint != null) return doorAttachPoint.position;
            if (targetDoor != null) return targetDoor.transform.position;
            return transform.position + new Vector3(1.5f, -1.0f, 0f);
        }

        public Vector3 GetDoorAttachWorldPosition()
        {
            return GetDoorBaseWorldPosition() + (Vector3)doorAttachOffset;
        }

        public Vector3 GetWaypointWorldPosition(int index)
        {
            if (waypoints == null || index < 0 || index >= waypoints.Count) return Vector3.zero;
            return GetPadBaseWorldPosition() + (Vector3)waypoints[index];
        }

        public void SetWaypointWorldPosition(int index, Vector3 worldPos)
        {
            if (waypoints == null || index < 0 || index >= waypoints.Count) return;
            Vector3 basePos = GetPadBaseWorldPosition();
            waypoints[index] = new Vector2(worldPos.x - basePos.x, worldPos.y - basePos.y);
            UpdateWireGeometry();
        }

        public void AddWaypoint(Vector2 offset)
        {
            if (waypoints == null) waypoints = new List<Vector2>();
            waypoints.Add(offset);
            UpdateWireGeometry();
        }

        public void InsertWaypoint(int index, Vector2 offset)
        {
            if (waypoints == null) waypoints = new List<Vector2>();
            index = Mathf.Clamp(index, 0, waypoints.Count);
            waypoints.Insert(index, offset);
            UpdateWireGeometry();
        }

        public void RemoveWaypoint(int index)
        {
            if (waypoints == null || index < 0 || index >= waypoints.Count) return;
            waypoints.RemoveAt(index);
            UpdateWireGeometry();
        }

        public void ClearWaypoints()
        {
            if (waypoints != null)
            {
                waypoints.Clear();
                UpdateWireGeometry();
            }
        }

        private void Awake()
        {
            CacheInitialTransform();
            FindReferences();
            UpdateWireColor();
            UpdateWireGeometry();
        }

        private void CacheInitialTransform()
        {
            if (!hasCachedPadTransform)
            {
                initialPadPosition = transform.position;
                initialPadRotation = transform.rotation;
                hasCachedPadTransform = true;
            }
        }

        private void OnEnable()
        {
            CacheInitialTransform();
            FindReferences();

            if (colorEntity != null)
            {
                colorEntity.OnColorChanged += HandleColorChanged;
            }

            UpdateWireColor();
            UpdateWireGeometry();
        }

        private void OnDisable()
        {
            if (colorEntity != null)
            {
                colorEntity.OnColorChanged -= HandleColorChanged;
            }
        }

        private void Start()
        {
            CacheInitialTransform();
            UpdateWireColor();
            UpdateWireGeometry();
        }

        private void LateUpdate()
        {
            // Di editor, perbarui jika desainer memindahkan objek di Scene View.
            // Di play mode, jika lockWireAnchorInPlayMode aktif, kabel tetap statis dan tidak di-update oleh gerakan hover pad.
            if (!Application.isPlaying)
            {
                if (transform.hasChanged || (targetDoor != null && targetDoor.transform.hasChanged))
                {
                    UpdateWireGeometry();
                    if (transform.hasChanged) transform.hasChanged = false;
                    if (targetDoor != null && targetDoor.transform.hasChanged) targetDoor.transform.hasChanged = false;
                }
            }
            else if (!lockWireAnchorInPlayMode)
            {
                if (transform.hasChanged || (targetDoor != null && targetDoor.transform.hasChanged))
                {
                    UpdateWireGeometry();
                    if (transform.hasChanged) transform.hasChanged = false;
                    if (targetDoor != null && targetDoor.transform.hasChanged) targetDoor.transform.hasChanged = false;
                }
            }
        }

        private void OnValidate()
        {
            FindReferences();
            UpdateWireColor();
            UpdateWireGeometry();
        }

        private void FindReferences()
        {
            if (lineRenderer == null)
            {
                lineRenderer = GetComponent<LineRenderer>();
            }

            if (parentSwitchPad == null)
            {
                parentSwitchPad = GetComponent<SwitchPad>() ?? GetComponentInParent<SwitchPad>();
            }

            if (colorEntity == null)
            {
                colorEntity = GetComponent<IPuzzleColorEntity>() ?? GetComponentInParent<IPuzzleColorEntity>();
            }

            // Auto-discovery Door target jika belum di-assign
            if (targetDoor == null && parentSwitchPad != null)
            {
                FindMatchingDoor();
            }

            // Setup line renderer defaults
            if (lineRenderer != null)
            {
                lineRenderer.useWorldSpace = true;
                lineRenderer.textureMode = LineTextureMode.Stretch;
                lineRenderer.sortingLayerName = sortingLayerName;
                lineRenderer.sortingOrder = sortingOrder;
                lineRenderer.startWidth = wireWidth;
                lineRenderer.endWidth = wireWidth;
                lineRenderer.numCornerVertices = 3;
                lineRenderer.numCapVertices = 2;

                if (wireMaterial != null && (lineRenderer.sharedMaterial == null || lineRenderer.sharedMaterial != wireMaterial))
                {
                    lineRenderer.sharedMaterial = wireMaterial;
                }
            }
        }

        /// <summary>
        /// Mencari Door di scene / level yang switchPad referensinya mengarah ke SwitchPad ini.
        /// </summary>
        public void FindMatchingDoor()
        {
            if (parentSwitchPad == null) return;

            // Cari di level parent jika ada
            Door[] doors = null;
            Transform root = transform.root;
            if (root != null)
            {
                doors = root.GetComponentsInChildren<Door>(true);
            }

            if (doors == null || doors.Length == 0)
            {
                doors = Object.FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            }

            foreach (Door door in doors)
            {
                if (door == null) continue;

                // Cek apakah door ini terhubung ke parentSwitchPad
                var switchPadField = typeof(Door).GetField("switchPad", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (switchPadField != null)
                {
                    SwitchPad linkedPad = switchPadField.GetValue(door) as SwitchPad;
                    if (linkedPad == parentSwitchPad)
                    {
                        targetDoor = door;
                        break;
                    }
                }
            }
        }

        private void HandleColorChanged()
        {
            UpdateWireColor();
        }

        /// <summary>
        /// Memperbarui warna tengah kawat sesuai warna SwitchPad dan warna outline ke #140A34.
        /// </summary>
        public void UpdateWireColor()
        {
            if (lineRenderer == null)
            {
                lineRenderer = GetComponent<LineRenderer>();
                if (lineRenderer == null) return;
            }

            Color padColor = Color.white;
            if (colorEntity != null)
            {
                padColor = colorEntity.GetCurrentModulateColor();
            }
            else if (parentSwitchPad != null)
            {
                padColor = parentSwitchPad.GetCurrentModulateColor();
            }
            else
            {
                SwitchPad pad = GetComponent<SwitchPad>() ?? GetComponentInParent<SwitchPad>();
                if (pad != null) padColor = pad.GetCurrentModulateColor();
            }

            // Set warna vertex LineRenderer - langsung bereaksi di Scene View dan Game View
            lineRenderer.startColor = padColor;
            lineRenderer.endColor = padColor;

            if (propertyBlock == null)
            {
                propertyBlock = new MaterialPropertyBlock();
            }

            lineRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(OutlineColorPropId, outlineColor);
            propertyBlock.SetFloat(OutlineThicknessPropId, outlineThickness);
            lineRenderer.SetPropertyBlock(propertyBlock);
        }

        /// <summary>
        /// Memperbarui titik-titik posisi LineRenderer dari SwitchPad -> Waypoints -> Door.
        /// </summary>
        public void UpdateWireGeometry()
        {
            if (lineRenderer == null)
            {
                lineRenderer = GetComponent<LineRenderer>();
                if (lineRenderer == null) return;
            }

            Vector3 startPos = GetPadAttachWorldPosition();
            Vector3 endPos = GetDoorAttachWorldPosition();

            int waypointCount = waypoints != null ? waypoints.Count : 0;
            int totalPoints = 2 + waypointCount;

            lineRenderer.positionCount = totalPoints;
            lineRenderer.SetPosition(0, startPos);

            if (waypoints != null)
            {
                for (int i = 0; i < waypointCount; i++)
                {
                    // Waypoint dalam world coordinates presisi 1:1 tanpa pengaruh localScale
                    Vector3 worldPoint = GetWaypointWorldPosition(i);
                    lineRenderer.SetPosition(i + 1, worldPoint);
                }
            }

            lineRenderer.SetPosition(totalPoints - 1, endPos);
        }

        private void OnDrawGizmosSelected()
        {
            // Visualisasi titik waypoint dan garis di editor saat objek dipilih
            Gizmos.color = Color.cyan;
            Vector3 startPos = GetPadAttachWorldPosition();
            Gizmos.DrawWireSphere(startPos, 0.08f);

            Vector3 prev = startPos;
            if (waypoints != null)
            {
                for (int i = 0; i < waypoints.Count; i++)
                {
                    Vector3 pt = GetWaypointWorldPosition(i);
                    Gizmos.DrawWireSphere(pt, 0.06f);
                    Gizmos.DrawLine(prev, pt);
                    prev = pt;
                }
            }

            Vector3 endPos = GetDoorAttachWorldPosition();
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(endPos, 0.08f);
            Gizmos.DrawLine(prev, endPos);
        }
    }
}
