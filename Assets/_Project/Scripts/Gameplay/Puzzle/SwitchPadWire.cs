using System.Collections;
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

        [Header("Data Signal Transmission")]
        [Tooltip("Kecepatan partikel data merambat di sepanjang kabel (unit/detik).")]
        [SerializeField] private float signalSpeed = 6.8f;

        [Tooltip("Durasi minimal perambatan data (detik) agar visual selalu terbaca jelas.")]
        [SerializeField] private float minSignalDuration = 0.45f;

        [Tooltip("Durasi maksimal perambatan data (detik) agar pemain tidak menunggu terlalu lama.")]
        [SerializeField] private float maxSignalDuration = 0.95f;

        [Tooltip("Ukuran visual bulatan partikel data di kabel.")]
        [SerializeField] private float signalParticleSize = 0.35f;

        [Tooltip("Sprite untuk bulatan partikel data pulse (default: CircleParticle).")]
        [SerializeField] private Sprite signalPulseSprite;

        [Tooltip("Material partikel spark untuk percikan saat transmisi & tiba di pintu.")]
        [SerializeField] private Material signalParticleMaterial;

        private Coroutine transmitCoroutine;
        private GameObject activeSignalRunner;
        private bool isTransmitting;

        private static Material sharedTrailMaterial;
        private static Sprite cachedFallbackPulseSprite;
        private static readonly AnimationCurve SharedSparkSizeCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
        private static readonly ParticleSystem.Burst[] SharedArrivalBurst = { new ParticleSystem.Burst(0f, 14) };
        private static readonly ParticleSystem.Burst[] SharedArrivalCoreBurst = { new ParticleSystem.Burst(0f, 8) };
        private static readonly WaitForSeconds CachedArrivalPause = new WaitForSeconds(0.06f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            sharedTrailMaterial = null;
            cachedFallbackPulseSprite = null;
        }

        private static Material GetSharedTrailMaterial()
        {
            if (sharedTrailMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader != null)
                {
                    sharedTrailMaterial = new Material(shader);
                }
            }
            return sharedTrailMaterial;
        }

        private Sprite GetPulseSprite()
        {
            if (signalPulseSprite != null) return signalPulseSprite;
            if (cachedFallbackPulseSprite == null)
            {
                cachedFallbackPulseSprite = Resources.Load<Sprite>("UI/Skin/Knob.psd");
            }
            return cachedFallbackPulseSprite;
        }

        public bool IsTransmitting => isTransmitting;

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
            ResetSignal();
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

#if UNITY_EDITOR
            if (signalPulseSprite == null)
            {
                signalPulseSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Rocket/CircleParticle.png");
            }

            if (signalParticleMaterial == null)
            {
                signalParticleMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_RocketSparkParticle.mat");
            }
#endif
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
                doors = Object.FindObjectsByType<Door>(FindObjectsInactive.Include);
            }

            foreach (Door door in doors)
            {
                if (door == null) continue;

                // Cek apakah door ini terhubung ke parentSwitchPad
                if (door.SwitchPad == parentSwitchPad)
                {
                    targetDoor = door;
                    break;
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

        /// <summary>
        /// Mentransmisikan partikel sinyal data di sepanjang jalur kabel LineRenderer menuju Door.
        /// Saat partikel tiba di ujung Door, callback onArrivedAtDoor dipanggil (memicu terbukanya pintu).
        /// </summary>
        /// <param name="onArrivedAtDoor">Aksi yang dipanggil saat sinyal data sampai di terminal pintu.</param>
        public void TransmitSignal(System.Action onArrivedAtDoor)
        {
            if (!Application.isPlaying || targetDoor == null)
            {
                onArrivedAtDoor?.Invoke();
                return;
            }

            if (transmitCoroutine != null)
            {
                StopCoroutine(transmitCoroutine);
            }

            transmitCoroutine = StartCoroutine(TransmitSignalRoutine(onArrivedAtDoor));
        }

        private IEnumerator TransmitSignalRoutine(System.Action onArrivedAtDoor)
        {
            isTransmitting = true;

            List<Vector3> points = new List<Vector3>();
            points.Add(GetPadAttachWorldPosition());
            if (waypoints != null)
            {
                for (int i = 0; i < waypoints.Count; i++)
                {
                    points.Add(GetWaypointWorldPosition(i));
                }
            }
            points.Add(GetDoorAttachWorldPosition());

            if (points.Count < 2)
            {
                isTransmitting = false;
                transmitCoroutine = null;
                onArrivedAtDoor?.Invoke();
                yield break;
            }

            float totalDist = 0f;
            for (int i = 0; i < points.Count - 1; i++)
            {
                totalDist += Vector3.Distance(points[i], points[i + 1]);
            }

            float duration = Mathf.Clamp(totalDist / Mathf.Max(1f, signalSpeed), minSignalDuration, maxSignalDuration);

            Color coreColor = (lineRenderer != null) ? lineRenderer.startColor : Color.white;
            Color32 celOutlineColor = new Color32(20, 10, 52, 255);

            // Buat objek visual runner partikel data yang meluncur di kabel
            activeSignalRunner = new GameObject("WireSignalRunner");
            activeSignalRunner.transform.position = points[0];

            Material trailMat = GetSharedTrailMaterial();
            Sprite pulseSprite = GetPulseSprite();

            // 1. Trail Renderer Outline Gelap (#140A34) - Cel Shaded Ribbon
            GameObject outlineTrailObj = new GameObject("TrailOutline");
            outlineTrailObj.transform.SetParent(activeSignalRunner.transform, false);
            TrailRenderer trailOutline = outlineTrailObj.AddComponent<TrailRenderer>();
            trailOutline.time = 0.18f;
            trailOutline.startWidth = signalParticleSize * 1.55f;
            trailOutline.endWidth = 0.05f;
            if (trailMat != null) trailOutline.sharedMaterial = trailMat;
            trailOutline.startColor = celOutlineColor;
            trailOutline.endColor = celOutlineColor;
            trailOutline.sortingLayerName = sortingLayerName;
            trailOutline.sortingOrder = sortingOrder + 2;

            // 2. Trail Renderer Inti Berwarna Pad (Cel Shaded Ribbon)
            TrailRenderer trailCore = activeSignalRunner.AddComponent<TrailRenderer>();
            trailCore.time = 0.15f;
            trailCore.startWidth = signalParticleSize * 0.95f;
            trailCore.endWidth = 0.02f;
            if (trailMat != null) trailCore.sharedMaterial = trailMat;
            trailCore.startColor = coreColor;
            trailCore.endColor = coreColor;
            trailCore.sortingLayerName = sortingLayerName;
            trailCore.sortingOrder = sortingOrder + 3;

            // 3. Bulatan Outline Cel Luar (#140A34)
            GameObject outlineBeadObj = new GameObject("CelOutline");
            outlineBeadObj.transform.SetParent(activeSignalRunner.transform, false);
            SpriteRenderer outlineSr = outlineBeadObj.AddComponent<SpriteRenderer>();
            outlineSr.sprite = pulseSprite;
            outlineSr.color = celOutlineColor;
            outlineSr.sortingLayerName = sortingLayerName;
            outlineSr.sortingOrder = sortingOrder + 4;
            outlineBeadObj.transform.localScale = Vector3.one * (signalParticleSize * 1.45f);

            // 4. Bulatan Inti Cel Solid Berwarna
            GameObject coreBeadObj = new GameObject("CelCore");
            coreBeadObj.transform.SetParent(activeSignalRunner.transform, false);
            SpriteRenderer coreSr = coreBeadObj.AddComponent<SpriteRenderer>();
            coreSr.sprite = pulseSprite;
            coreSr.color = coreColor;
            coreSr.sortingLayerName = sortingLayerName;
            coreSr.sortingOrder = sortingOrder + 5;
            coreBeadObj.transform.localScale = Vector3.one * signalParticleSize;

            // 5. Specular Highlight Putih Kartun (Cel Highlight)
            GameObject specObj = new GameObject("CelHighlight");
            specObj.transform.SetParent(activeSignalRunner.transform, false);
            SpriteRenderer specSr = specObj.AddComponent<SpriteRenderer>();
            specSr.sprite = pulseSprite;
            specSr.color = Color.white;
            specSr.sortingLayerName = sortingLayerName;
            specSr.sortingOrder = sortingOrder + 6;
            specObj.transform.localPosition = new Vector3(0.04f, 0.04f, -0.01f);
            specObj.transform.localScale = Vector3.one * (signalParticleSize * 0.38f);

            // 6. Emitter percikan spark elektrik cel-shaded di sepanjang kabel
            ParticleSystem sparkPs = activeSignalRunner.AddComponent<ParticleSystem>();
            ParticleSystemRenderer sparkPsr = activeSignalRunner.GetComponent<ParticleSystemRenderer>();
            sparkPsr.sortingLayerName = sortingLayerName;
            sparkPsr.sortingOrder = sortingOrder + 7;
            if (signalParticleMaterial != null)
            {
                sparkPsr.sharedMaterial = signalParticleMaterial;
            }

            var sparkMain = sparkPs.main;
            sparkMain.simulationSpace = ParticleSystemSimulationSpace.World;
            sparkMain.startColor = new ParticleSystem.MinMaxGradient(coreColor, Color.white);
            sparkMain.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.8f);
            sparkMain.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
            sparkMain.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.30f);
            sparkMain.loop = true;

            var sparkEmission = sparkPs.emission;
            sparkEmission.rateOverTime = 0;
            sparkEmission.rateOverDistance = 18;

            var sparkShape = sparkPs.shape;
            sparkShape.shapeType = ParticleSystemShapeType.Circle;
            sparkShape.radius = 0.06f;

            var sparkSizeOverLifetime = sparkPs.sizeOverLifetime;
            sparkSizeOverLifetime.enabled = true;
            sparkSizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, SharedSparkSizeCurve);

            sparkPs.Play();

            float elapsed = 0f;
            float initialStartWidth = (lineRenderer != null) ? lineRenderer.startWidth : wireWidth;
            float initialEndWidth = (lineRenderer != null) ? lineRenderer.endWidth : wireWidth;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                Vector3 currentPos = SamplePolyline(points, totalDist, t);
                if (activeSignalRunner != null)
                {
                    activeSignalRunner.transform.position = currentPos;
                }

                // Efek denyut ketebalan kabel saat sinyal energi data melintas
                if (lineRenderer != null)
                {
                    float widthPulse = 1f + (0.35f * Mathf.Sin(t * Mathf.PI));
                    lineRenderer.startWidth = initialStartWidth * widthPulse;
                    lineRenderer.endWidth = initialEndWidth * widthPulse;
                }

                yield return null;
            }

            if (lineRenderer != null)
            {
                lineRenderer.startWidth = initialStartWidth;
                lineRenderer.endWidth = initialEndWidth;
            }

            Vector3 arrivalPos = points[points.Count - 1];
            if (activeSignalRunner != null)
            {
                activeSignalRunner.transform.position = arrivalPos;
            }

            // Letupan percikan spark cel-shaded ber-outline tiba di terminal Door
            SpawnArrivalSparkBurst(arrivalPos, coreColor);

            // Jeda mikro agar letupan terlihat mantap sebelum pintu terbuka
            yield return CachedArrivalPause;

            if (activeSignalRunner != null)
            {
                Destroy(activeSignalRunner);
                activeSignalRunner = null;
            }

            isTransmitting = false;
            transmitCoroutine = null;

            onArrivedAtDoor?.Invoke();
        }

        private Vector3 SamplePolyline(List<Vector3> points, float totalDist, float t)
        {
            if (points == null || points.Count == 0) return Vector3.zero;
            if (points.Count == 1 || totalDist <= 0.0001f) return points[0];

            float targetDist = t * totalDist;
            float accumulated = 0f;

            for (int i = 0; i < points.Count - 1; i++)
            {
                float segDist = Vector3.Distance(points[i], points[i + 1]);
                if (accumulated + segDist >= targetDist)
                {
                    float segT = (segDist > 0.0001f) ? (targetDist - accumulated) / segDist : 0f;
                    return Vector3.Lerp(points[i], points[i + 1], segT);
                }
                accumulated += segDist;
            }

            return points[points.Count - 1];
        }

        private void SpawnArrivalSparkBurst(Vector3 pos, Color color)
        {
            GameObject burstObj = new GameObject("WireArrivalBurst");
            burstObj.transform.position = pos;

            Color32 celOutlineColor = new Color32(20, 10, 52, 255);

            // 1. Siluet outline partikel spark (#140A34) - Cel Shaded Outline
            GameObject outlineSparksObj = new GameObject("WireArrivalOutlineSparks");
            outlineSparksObj.transform.SetParent(burstObj.transform, false);

            ParticleSystem outlinePs = outlineSparksObj.AddComponent<ParticleSystem>();
            ParticleSystemRenderer outlinePsr = outlineSparksObj.GetComponent<ParticleSystemRenderer>();
            outlinePsr.sortingLayerName = sortingLayerName;
            outlinePsr.sortingOrder = sortingOrder + 14;
            if (signalParticleMaterial != null)
            {
                outlinePsr.sharedMaterial = signalParticleMaterial;
            }

            var outlineMain = outlinePs.main;
            outlineMain.startColor = (Color)celOutlineColor;
            outlineMain.startSpeed = new ParticleSystem.MinMaxCurve(3.8f, 6.4f);
            outlineMain.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.34f);
            outlineMain.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.38f);
            outlineMain.loop = false;
            outlineMain.playOnAwake = false;

            var outlineEmission = outlinePs.emission;
            outlineEmission.rateOverTime = 0;
            outlineEmission.SetBursts(SharedArrivalBurst);

            var outlineShape = outlinePs.shape;
            outlineShape.shapeType = ParticleSystemShapeType.Circle;
            outlineShape.radius = 0.08f;

            var outlineSizeOverLifetime = outlinePs.sizeOverLifetime;
            outlineSizeOverLifetime.enabled = true;
            outlineSizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, SharedSparkSizeCurve);

            // 2. Percikan spark inti cel-shaded berwarna solid pad
            ParticleSystem ps = burstObj.AddComponent<ParticleSystem>();
            ParticleSystemRenderer psr = burstObj.GetComponent<ParticleSystemRenderer>();
            psr.sortingLayerName = sortingLayerName;
            psr.sortingOrder = sortingOrder + 15;
            if (signalParticleMaterial != null)
            {
                psr.sharedMaterial = signalParticleMaterial;
            }

            var main = ps.main;
            main.startColor = color;
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.8f, 6.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.24f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.38f);
            main.loop = false;
            main.playOnAwake = false;

            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(SharedArrivalBurst);

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.08f;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, SharedSparkSizeCurve);

            // 3. Percikan spark inti putih terang (cel highlight)
            GameObject coreObj = new GameObject("WireArrivalCoreSparks");
            coreObj.transform.SetParent(burstObj.transform, false);

            ParticleSystem corePs = coreObj.AddComponent<ParticleSystem>();
            ParticleSystemRenderer corePsr = coreObj.GetComponent<ParticleSystemRenderer>();
            corePsr.sortingLayerName = sortingLayerName;
            corePsr.sortingOrder = sortingOrder + 16;
            if (signalParticleMaterial != null)
            {
                corePsr.sharedMaterial = signalParticleMaterial;
            }

            var coreMain = corePs.main;
            coreMain.startColor = Color.white;
            coreMain.startSpeed = new ParticleSystem.MinMaxCurve(4.8f, 7.5f);
            coreMain.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            coreMain.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.28f);
            coreMain.loop = false;
            coreMain.playOnAwake = false;

            var coreEmission = corePs.emission;
            coreEmission.rateOverTime = 0;
            coreEmission.SetBursts(SharedArrivalCoreBurst);

            var coreShape = corePs.shape;
            coreShape.shapeType = ParticleSystemShapeType.Circle;
            coreShape.radius = 0.05f;

            var coreSizeOverLifetime = corePs.sizeOverLifetime;
            coreSizeOverLifetime.enabled = true;
            coreSizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, SharedSparkSizeCurve);

            outlinePs.Play();
            ps.Play();
            corePs.Play();

            Destroy(burstObj, 0.8f);
        }

        /// <summary>
        /// Menghentikan dan mereset transmisi sinyal data (misal saat restart level).
        /// </summary>
        public void ResetSignal()
        {
            if (transmitCoroutine != null)
            {
                StopCoroutine(transmitCoroutine);
                transmitCoroutine = null;
            }

            if (activeSignalRunner != null)
            {
                Destroy(activeSignalRunner);
                activeSignalRunner = null;
            }

            if (lineRenderer != null)
            {
                lineRenderer.startWidth = wireWidth;
                lineRenderer.endWidth = wireWidth;
            }

            isTransmitting = false;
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
