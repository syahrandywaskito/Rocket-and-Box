using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Presentation.Visual
{
    /// <summary>
    /// Menyimulasikan tali gantung kargo Box menggunakan integrasi Verlet dan merendernya via LineRenderer (PRD A-40 s/d A-43, ARCHITECTURE 7.4).
    /// Tanpa Rigidbody atau collider fisik, tidak memengaruhi gameplay physics, dan bebas alokasi GC per frame.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class RopeVisual : MonoBehaviour
    {
        [Header("Configuration")]

        /// <summary>Konfigurasi parameter visual dan simulasi tali.</summary>
        [Tooltip("Asset konfigurasi tali.")]
        [SerializeField] private RopeConfig config;

        [Header("Event Channels")]

        /// <summary>Event channel saat kargo Box mulai dikaitkan.</summary>
        [Tooltip("Channel penyiaran box terhubung.")]
        [SerializeField] private RopeAnchorsEventChannel onBoxGrabbedChannel;

        /// <summary>Event channel saat kargo Box dilepaskan.</summary>
        [Tooltip("Channel penyiaran box dilepas.")]
        [SerializeField] private VoidEventChannel onBoxReleasedChannel;

        private struct Particle
        {
            public Vector2 CurrentPosition;
            public Vector2 PreviousPosition;
        }

        private enum RopeState
        {
            Hidden,
            Attached,
            Retracting
        }

        private LineRenderer lineRenderer;
        private Transform startAnchor;
        private Transform endAnchor;

        private Particle[] particles;
        private Vector3[] linePositions;
        private Vector2[] retractStartPositions;

        private RopeState currentState = RopeState.Hidden;
        private float retractTimer;
        private int cachedPointCount;

        private void Awake()
        {
            lineRenderer = GetComponent<LineRenderer>();
            InitializeSimulationBuffers();
            ApplyVisualProperties();
            lineRenderer.enabled = false;
        }

        private void OnEnable()
        {
            if (onBoxGrabbedChannel != null)
            {
                onBoxGrabbedChannel.OnEventRaised += HandleBoxGrabbed;
            }

            if (onBoxReleasedChannel != null)
            {
                onBoxReleasedChannel.OnEventRaised += HandleBoxReleased;
            }
        }

        private void OnDisable()
        {
            if (onBoxGrabbedChannel != null)
            {
                onBoxGrabbedChannel.OnEventRaised -= HandleBoxGrabbed;
            }

            if (onBoxReleasedChannel != null)
            {
                onBoxReleasedChannel.OnEventRaised -= HandleBoxReleased;
            }

            ResetRope();
        }

        /// <summary>
        /// Menginisialisasi buffer array partikel dan posisi line renderer sekali saat awal.
        /// </summary>
        private void InitializeSimulationBuffers()
        {
            cachedPointCount = config != null ? config.PointCount : 8;
            particles = new Particle[cachedPointCount];
            linePositions = new Vector3[cachedPointCount];
            retractStartPositions = new Vector2[cachedPointCount];

            lineRenderer.positionCount = cachedPointCount;
        }

        /// <summary>
        /// Menerapkan warna dan lebar dari RopeConfig pada LineRenderer.
        /// </summary>
        private void ApplyVisualProperties()
        {
            if (config == null)
            {
                return;
            }

            float w = config.Width;
            lineRenderer.startWidth = w;
            lineRenderer.endWidth = w;

            Color c = config.RopeColor;
            lineRenderer.startColor = c;
            lineRenderer.endColor = c;
        }

        private void LateUpdate()
        {
            if (currentState == RopeState.Hidden)
            {
                return;
            }

            if (currentState == RopeState.Attached)
            {
                SimulateAttachedRope();
            }
            else if (currentState == RopeState.Retracting)
            {
                SimulateRetraction();
            }
        }

        /// <summary>
        /// Menyimulasikan tali aktif yang terhubung antara roket dan kargo.
        /// </summary>
        private void SimulateAttachedRope()
        {
            if (startAnchor == null || endAnchor == null)
            {
                ResetRope();
                return;
            }

            Vector2 anchorStart = GetRocketAnchorPosition();
            Vector2 anchorEnd = endAnchor.position;

            float distance = Vector2.Distance(anchorStart, anchorEnd);
            float slack = config != null ? config.SlackFactor : 1.05f;
            float totalTargetLength = distance * slack;
            float targetSegmentLength = totalTargetLength / (cachedPointCount - 1);

            float dt = Time.deltaTime;
            float dtSqr = dt * dt;
            float gravity = config != null ? config.Gravity : 9.81f;
            Vector2 gravityStep = new Vector2(0f, -gravity * dtSqr);
            float damping = config != null ? config.Damping : 0.95f;

            // 1. Verlet Integration per partikel
            for (int i = 0; i < cachedPointCount; i++)
            {
                if (i == 0 || i == cachedPointCount - 1)
                {
                    continue; // Ujung tali terkunci ke anchor
                }

                Vector2 current = particles[i].CurrentPosition;
                Vector2 prev = particles[i].PreviousPosition;
                Vector2 velocity = (current - prev) * damping;

                particles[i].CurrentPosition = current + velocity + gravityStep;
                particles[i].PreviousPosition = current;
            }

            // 2. Kunci ujung awal dan akhir ke anchor
            particles[0].CurrentPosition = anchorStart;
            particles[0].PreviousPosition = anchorStart;

            particles[cachedPointCount - 1].CurrentPosition = anchorEnd;
            particles[cachedPointCount - 1].PreviousPosition = anchorEnd;

            // 3. Iterasi Constraint Jarak
            int iterations = config != null ? config.IterationCount : 3;
            for (int iter = 0; iter < iterations; iter++)
            {
                // Jaga ujung tetap pada anchor
                particles[0].CurrentPosition = anchorStart;
                particles[cachedPointCount - 1].CurrentPosition = anchorEnd;

                for (int i = 0; i < cachedPointCount - 1; i++)
                {
                    Vector2 delta = particles[i + 1].CurrentPosition - particles[i].CurrentPosition;
                    float currentDist = delta.magnitude;

                    if (currentDist > 0.0001f)
                    {
                        float difference = (currentDist - targetSegmentLength) / currentDist;
                        Vector2 correction = delta * (0.5f * difference);

                        if (i == 0)
                        {
                            particles[i + 1].CurrentPosition -= correction * 2f;
                        }
                        else if (i + 1 == cachedPointCount - 1)
                        {
                            particles[i].CurrentPosition += correction * 2f;
                        }
                        else
                        {
                            particles[i].CurrentPosition += correction;
                            particles[i + 1].CurrentPosition -= correction;
                        }
                    }
                }
            }

            // 4. Salin ke LineRenderer buffer (tanpa alokasi)
            for (int i = 0; i < cachedPointCount; i++)
            {
                linePositions[i].x = particles[i].CurrentPosition.x;
                linePositions[i].y = particles[i].CurrentPosition.y;
                linePositions[i].z = 0f;
            }

            lineRenderer.SetPositions(linePositions);
        }

        /// <summary>
        /// Menyimulasikan animasi penarikan tali kembali ke roket saat kargo dilepas.
        /// </summary>
        private void SimulateRetraction()
        {
            if (startAnchor == null)
            {
                ResetRope();
                return;
            }

            retractTimer += Time.deltaTime;
            float duration = config != null ? config.RetractDurationSeconds : 0.15f;
            float progress = Mathf.Clamp01(retractTimer / duration);

            Vector2 targetPos = GetRocketAnchorPosition();

            for (int i = 0; i < cachedPointCount; i++)
            {
                // Interpolasi posisi partikel dari titik lepas menuju titik roket
                Vector2 current = Vector2.Lerp(retractStartPositions[i], targetPos, progress);
                linePositions[i].x = current.x;
                linePositions[i].y = current.y;
                linePositions[i].z = 0f;
            }

            lineRenderer.SetPositions(linePositions);

            if (progress >= 1.0f)
            {
                ResetRope();
            }
        }

        private Vector2 GetRocketAnchorPosition()
        {
            if (startAnchor == null)
            {
                return Vector2.zero;
            }

            Vector2 offset = config != null ? config.LocalRocketOffset : Vector2.zero;
            return (Vector2)startAnchor.position + offset;
        }

        private void HandleBoxGrabbed(RopeAnchors anchors)
        {
            startAnchor = anchors.GrabPoint;
            endAnchor = anchors.BoxHookPoint;

            if (startAnchor == null || endAnchor == null)
            {
                return;
            }

            Vector2 pStart = GetRocketAnchorPosition();
            Vector2 pEnd = endAnchor.position;

            // Inisialisasi posisi partikel sepanjang garis lurus
            for (int i = 0; i < cachedPointCount; i++)
            {
                float t = (float)i / (cachedPointCount - 1);
                Vector2 pos = Vector2.Lerp(pStart, pEnd, t);
                particles[i].CurrentPosition = pos;
                particles[i].PreviousPosition = pos;
                linePositions[i] = new Vector3(pos.x, pos.y, 0f);
            }

            lineRenderer.enabled = true;
            lineRenderer.SetPositions(linePositions);
            currentState = RopeState.Attached;
        }

        private void HandleBoxReleased()
        {
            if (currentState != RopeState.Attached)
            {
                return;
            }

            currentState = RopeState.Retracting;
            retractTimer = 0f;

            // Simpan posisi awal pelepasan untuk interpolasi
            for (int i = 0; i < cachedPointCount; i++)
            {
                retractStartPositions[i] = particles[i].CurrentPosition;
            }
        }

        private void ResetRope()
        {
            currentState = RopeState.Hidden;
            startAnchor = null;
            endAnchor = null;

            if (lineRenderer != null)
            {
                lineRenderer.enabled = false;
            }
        }
    }
}
