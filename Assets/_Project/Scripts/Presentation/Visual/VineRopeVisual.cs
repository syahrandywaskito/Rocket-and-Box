using System.Collections.Generic;
using UnityEngine;

namespace ProjectRocket.Presentation.Visual
{
    /// <summary>
    /// Menyimulasikan visual sulur tanaman menggunakan LineRenderer dan integrasi Verlet
    /// dengan arsitektur fisika tali multi-partikel identik dengan RopeVisual.
    /// Sulur terikat di langit-langit (ceiling anchor) dan menjuntai ke bawah.
    /// Interaksi bersifat 100% kosmetik (one-way): sulur merespons roket/kargo yang melintas
    /// dengan melengkung elastis melingkari objek, namun roket sama sekali TIDAK dihambat,
    /// diperlambat, atau dipengaruhi lintasannya.
    /// Mendukung penskalaan transform (lossyScale) secara dinamis.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(LineRenderer))]
    public class VineRopeVisual : MonoBehaviour
    {
        [Header("Vine Configuration")]
        [Tooltip("Jumlah segmen partikel tali (semakin banyak semakin mulus lengkungannya).")]
        [Range(8, 32)]
        [SerializeField] private int pointCount = 20;

        [Tooltip("Panjang dasar sulur menggantung (sebelum dikali transform.lossyScale.y).")]
        [SerializeField] private float vineLength = 9.04f;

        [Tooltip("Lebar dasar sulur di pangkal atas (sebelum dikali transform.lossyScale.x).")]
        [SerializeField] private float startWidth = 1.34f;

        [Tooltip("Lebar dasar sulur di ujung bawah (sebelum dikali transform.lossyScale.x).")]
        [SerializeField] private float endWidth = 1.15f;

        [Tooltip("Offset titik anchor relatif terhadap posisi lokal GameObject (sebelum dikali transform.lossyScale).")]
        [SerializeField] private Vector2 ceilingAnchorOffset = new Vector2(0f, 4.52f);

        [Header("Verlet Physics Tuning")]
        [Tooltip("Gaya gravitasi penarik tali ke bawah.")]
        [SerializeField] private float gravity = 9.81f;

        [Tooltip("Peredaman kecepatan per frame (0.90 - 0.98).")]
        [Range(0.85f, 0.99f)]
        [SerializeField] private float damping = 0.96f;

        [Tooltip("Jumlah iterasi penyelesaian constraint jarak per frame.")]
        [Range(2, 10)]
        [SerializeField] private int constraintIterations = 4;

        [Header("Rocket Interaction (Cosmetic Only)")]
        [Tooltip("Radius dorongan partikel tali saat roket menyenggol sulur (sebelum diskala).")]
        [SerializeField] private float pushRadius = 1.15f;

        [Tooltip("Pengali transfer kecepatan roket ke partikel tali (hanya menggerakkan sulur).")]
        [SerializeField] private float velocityTransferMultiplier = 0.6f;

        [Tooltip("Layer objek yang memicu respons gerak sulur (mis. Layer Rocket = 6, Box = 11).")]
        [SerializeField] private LayerMask interactableLayers = ~0;

        [Header("Ambient Wind Sway")]
        [Tooltip("Kecepatan ayunan angin alami.")]
        [SerializeField] private float windSpeed = 2.0f;

        [Tooltip("Kekuatan ayunan angin alami.")]
        [SerializeField] private float windAmplitude = 0.28f;

        [Header("Rendering")]
        [Tooltip("Sorting layer untuk sulur LineRenderer.")]
        [SerializeField] private string sortingLayerName = "Default";

        [Tooltip("Sorting order sulur (Tilemap = 0, Tilemap Outline = 5, sulur = 6 agar di depan outline).")]
        [SerializeField] private int sortingOrder = 6;

        [Tooltip("Warna dan transparansi garis LineRenderer (default: alpha 0 / transparan).")]
        [SerializeField] private Color lineColor = new Color(1f, 1f, 1f, 0f);

        private struct Particle
        {
            public Vector2 CurrentPosition;
            public Vector2 PreviousPosition;
        }

        private LineRenderer lineRenderer;
        private Particle[] particles;
        private Vector3[] linePositions;
        private CapsuleCollider2D triggerCollider;
        private float lastCachedLossyScaleX = float.NaN;
        private float lastCachedLossyScaleY = float.NaN;

        private readonly List<Rigidbody2D> activeBodies = new List<Rigidbody2D>();

        // Properti terskala otomatis sesuai transform.lossyScale
        public float ScaleX => Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.x));
        public float ScaleY => Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.y));
        public float EffectiveLength => vineLength * ScaleY;
        public float EffectiveStartWidth => startWidth * ScaleX;
        public float EffectiveEndWidth => endWidth * ScaleX;
        public float EffectivePushRadius => pushRadius * Mathf.Max(ScaleX, ScaleY);

        public Vector2 EffectiveAnchor
        {
            get
            {
                // Ceiling anchor dalam world space mengikuti posisi, rotasi, dan skala objek
                return (Vector2)transform.TransformPoint(ceilingAnchorOffset);
            }
        }

        private void Awake()
        {
            Initialize();
        }

        private void OnEnable()
        {
            Initialize();
        }

        private void OnValidate()
        {
            if (lineRenderer == null)
            {
                lineRenderer = GetComponent<LineRenderer>();
            }

            if (lineRenderer != null)
            {
                lineRenderer.startWidth = EffectiveStartWidth;
                lineRenderer.endWidth = EffectiveEndWidth;
                lineRenderer.sortingLayerName = sortingLayerName;
                lineRenderer.sortingOrder = sortingOrder;
                ApplyLineColors();
            }

            if (triggerCollider == null)
            {
                triggerCollider = GetComponent<CapsuleCollider2D>();
            }
            if (triggerCollider != null)
            {
                ConfigureTriggerCollider();
            }
        }

        private void Initialize()
        {
            if (lineRenderer == null)
            {
                lineRenderer = GetComponent<LineRenderer>();
            }

            UpdateTriggerCollider();
            ConfigureLineRenderer();
            InitializeParticles();
        }

        private void UpdateTriggerCollider()
        {
            triggerCollider = GetComponent<CapsuleCollider2D>();
            if (triggerCollider == null)
            {
                triggerCollider = gameObject.AddComponent<CapsuleCollider2D>();
            }
            ConfigureTriggerCollider();
        }

        private void ConfigureTriggerCollider()
        {
            // PENTING: Collider sulur WAJIB berupa trigger sensor agar tidak ada tabrakan fisik/hambatan ke roket
            triggerCollider.isTrigger = true;
            triggerCollider.direction = CapsuleDirection2D.Vertical;
            // Collider ukuran lokal (Unity otomatis mengalikannya dengan lossyScale objek)
            triggerCollider.size = new Vector2(startWidth * 1.5f, vineLength);
            triggerCollider.offset = new Vector2(ceilingAnchorOffset.x, ceilingAnchorOffset.y - (vineLength * 0.5f));
        }

        private void ConfigureLineRenderer()
        {
            lineRenderer.useWorldSpace = true;
            lineRenderer.textureMode = LineTextureMode.Stretch;
            lineRenderer.startWidth = EffectiveStartWidth;
            lineRenderer.endWidth = EffectiveEndWidth;
            lineRenderer.sortingLayerName = sortingLayerName;
            lineRenderer.sortingOrder = sortingOrder;
            ApplyLineColors();
            lineRenderer.numCornerVertices = 4;
            lineRenderer.numCapVertices = 2;
            lineRenderer.positionCount = pointCount;
        }

        private Gradient cachedGradient;
        private readonly GradientColorKey[] cachedColorKeys = new GradientColorKey[2];
        private readonly GradientAlphaKey[] cachedAlphaKeys = new GradientAlphaKey[2];

        private void ApplyLineColors()
        {
            if (lineRenderer == null) return;

            lineRenderer.startColor = lineColor;
            lineRenderer.endColor = lineColor;

            if (cachedGradient == null) cachedGradient = new Gradient();
            cachedColorKeys[0] = new GradientColorKey(lineColor, 0.0f);
            cachedColorKeys[1] = new GradientColorKey(lineColor, 1.0f);
            cachedAlphaKeys[0] = new GradientAlphaKey(lineColor.a, 0.0f);
            cachedAlphaKeys[1] = new GradientAlphaKey(lineColor.a, 1.0f);
            cachedGradient.SetKeys(cachedColorKeys, cachedAlphaKeys);
            lineRenderer.colorGradient = cachedGradient;
        }

        private void InitializeParticles()
        {
            particles = new Particle[pointCount];
            linePositions = new Vector3[pointCount];
            float segLen = EffectiveLength / (pointCount - 1);

            Vector2 anchor = EffectiveAnchor;
            for (int i = 0; i < pointCount; i++)
            {
                Vector2 pos = anchor + new Vector2(0f, -i * segLen);
                particles[i].CurrentPosition = pos;
                particles[i].PreviousPosition = pos;
                linePositions[i] = new Vector3(pos.x, pos.y, -0.02f);
            }

            lineRenderer.positionCount = pointCount;
            lineRenderer.startWidth = EffectiveStartWidth;
            lineRenderer.endWidth = EffectiveEndWidth;
            lineRenderer.SetPositions(linePositions);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            AddInteractingBody(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            AddInteractingBody(other);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            RemoveInteractingBody(other);
        }

        private void AddInteractingBody(Collider2D col)
        {
            if (col == null) return;
            int mask = 1 << col.gameObject.layer;
            if ((interactableLayers.value & mask) != 0 && col.attachedRigidbody != null)
            {
                if (!activeBodies.Contains(col.attachedRigidbody))
                {
                    activeBodies.Add(col.attachedRigidbody);
                }
            }
        }

        private void RemoveInteractingBody(Collider2D col)
        {
            if (col != null && col.attachedRigidbody != null)
            {
                activeBodies.Remove(col.attachedRigidbody);
            }
        }

        private void LateUpdate()
        {
            if (Application.isPlaying && lineRenderer != null && !lineRenderer.isVisible)
            {
                return;
            }

            if (particles == null || particles.Length != pointCount)
            {
                InitializeParticles();
            }

            float dt = Application.isPlaying ? Time.deltaTime : 0.016f;
            dt = Mathf.Min(dt, 0.033f); // Clamp stabilitas integrasi

            // Perbarui lebar garis hanya jika skala berubah
            Vector3 lossy = transform.lossyScale;
            if (!Mathf.Approximately(lossy.x, lastCachedLossyScaleX) || !Mathf.Approximately(lossy.y, lastCachedLossyScaleY))
            {
                lastCachedLossyScaleX = lossy.x;
                lastCachedLossyScaleY = lossy.y;
                lineRenderer.startWidth = EffectiveStartWidth;
                lineRenderer.endWidth = EffectiveEndWidth;
            }

            SimulateVerlet(dt);
            ApplyConstraints();
            ApplyInteractions(dt);
            UpdateLineRenderer();
        }

        private void SimulateVerlet(float dt)
        {
            Vector2 anchor = EffectiveAnchor;
            Vector2 gravityStep = new Vector2(0f, -gravity * dt * dt);
            float time = Application.isPlaying ? Time.time : 0f;

            for (int i = 0; i < pointCount; i++)
            {
                if (i == 0)
                {
                    // Titik pangkal atas selalu terkunci di ceiling anchor
                    particles[0].CurrentPosition = anchor;
                    particles[0].PreviousPosition = anchor;
                    continue;
                }

                Vector2 current = particles[i].CurrentPosition;
                Vector2 prev = particles[i].PreviousPosition;
                Vector2 velocity = (current - prev) * damping;

                // Ayunan angin ambient alami (proporsional terhadap skala)
                float fraction = (float)i / (pointCount - 1);
                float windPhase = time * windSpeed + i * 0.25f + transform.position.x * 0.5f;
                float windForce = Mathf.Sin(windPhase) * (windAmplitude * ScaleX) * fraction * fraction;
                Vector2 windStep = new Vector2(windForce * dt, 0f);

                particles[i].CurrentPosition = current + velocity + gravityStep + windStep;
                particles[i].PreviousPosition = current;
            }
        }

        private void ApplyConstraints()
        {
            Vector2 anchor = EffectiveAnchor;
            float segLen = EffectiveLength / (pointCount - 1);

            for (int iter = 0; iter < constraintIterations; iter++)
            {
                // Kunci anchor atas
                particles[0].CurrentPosition = anchor;

                for (int i = 0; i < pointCount - 1; i++)
                {
                    Vector2 delta = particles[i + 1].CurrentPosition - particles[i].CurrentPosition;
                    float dist = delta.magnitude;

                    if (dist > 0.0001f)
                    {
                        float difference = (dist - segLen) / dist;
                        Vector2 correction = delta * (0.5f * difference);

                        if (i == 0)
                        {
                            particles[i + 1].CurrentPosition -= correction * 2f;
                        }
                        else
                        {
                            particles[i].CurrentPosition += correction;
                            particles[i + 1].CurrentPosition -= correction;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Menerapkan interaksi SATU ARAH (one-way cosmetic interaction).
        /// Gerakan roket/kargo mendorong partikel sulur ke luar,
        /// tetapi roket SAMA SEKALI TIDAK diberi gaya perlawanan/perlambatan apa pun.
        /// </summary>
        private void ApplyInteractions(float dt)
        {
            if (activeBodies.Count == 0)
            {
                return;
            }

            float currentPushRadius = EffectivePushRadius;

            for (int b = activeBodies.Count - 1; b >= 0; b--)
            {
                Rigidbody2D body = activeBodies[b];
                if (body == null || !body.gameObject.activeInHierarchy)
                {
                    activeBodies.RemoveAt(b);
                    continue;
                }

                Vector2 bodyPos = body.position;
                Vector2 bodyVel = body.linearVelocity;

                for (int i = 1; i < pointCount; i++)
                {
                    Vector2 particlePos = particles[i].CurrentPosition;
                    float dist = Vector2.Distance(particlePos, bodyPos);

                    if (dist < currentPushRadius)
                    {
                        Vector2 pushDir = (particlePos - bodyPos).normalized;
                        if (pushDir.sqrMagnitude < 0.001f)
                        {
                            pushDir = (bodyVel.sqrMagnitude > 0.01f) ? bodyVel.normalized : Vector2.right;
                        }

                        // Dorong partikel tali menjauhi roket
                        particles[i].CurrentPosition = bodyPos + pushDir * currentPushRadius;

                        // Berikan transfer momentum elastis HANYA ke partikel sulur
                        particles[i].PreviousPosition = particles[i].CurrentPosition - (bodyVel * dt * velocityTransferMultiplier);
                    }
                }
            }
        }

        private void UpdateLineRenderer()
        {
            for (int i = 0; i < pointCount; i++)
            {
                linePositions[i].x = particles[i].CurrentPosition.x;
                linePositions[i].y = particles[i].CurrentPosition.y;
                linePositions[i].z = -0.02f;
            }

            lineRenderer.SetPositions(linePositions);
        }

        private void OnDrawGizmosSelected()
        {
            Vector2 anchor = EffectiveAnchor;
            float len = EffectiveLength;

            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(anchor, 0.1f * ScaleX);
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(anchor, anchor + new Vector2(0f, -len));
            Gizmos.DrawWireSphere(anchor + new Vector2(0f, -len), 0.08f * ScaleX);
        }
    }
}
