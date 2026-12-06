using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Presentation.Visual
{
    /// <summary>
    /// Visual presentation untuk BoxSpawnPad (sebelumnya HomePad).
    /// Mengatur modulasi warna body pad, sprite PadSymbol (warna symbol tetap putih/netral untuk buta warna),
    /// semburan api partikel cel-shaded 4-color band + cohesive outline siluet,
    /// serta efek melayang (hover bobbing) dan visual thruster push.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class BoxSpawnPadVisual : MonoBehaviour
    {
        [Header("Renderers")]
        [Tooltip("SpriteRenderer utama body BoxSpawnPad.")]
        [SerializeField] private SpriteRenderer bodyRenderer;

        [Tooltip("SpriteRenderer untuk child PadSymbol.")]
        [SerializeField] private SpriteRenderer symbolRenderer;

        [Tooltip("SpriteRenderer untuk sayap / thruster kiri.")]
        [SerializeField] private SpriteRenderer thrusterLeftRenderer;

        [Tooltip("SpriteRenderer untuk sayap / thruster kanan.")]
        [SerializeField] private SpriteRenderer thrusterRightRenderer;

        [Header("Thruster Flames")]
        [Tooltip("ParticleSystem api utama pada ThrusterLeft.")]
        [SerializeField] private ParticleSystem flameLeft;

        [Tooltip("ParticleSystem api utama pada ThrusterRight.")]
        [SerializeField] private ParticleSystem flameRight;

        [Tooltip("ParticleSystem siluet outline di belakang FlameLeft.")]
        [SerializeField] private ParticleSystem flameLeftOutline;

        [Tooltip("ParticleSystem siluet outline di belakang FlameRight.")]
        [SerializeField] private ParticleSystem flameRightOutline;

        [Header("Flame Outline Tuning")]
        [Tooltip("Warna siluet garis tepi partikel api (#140A34).")]
        [SerializeField] private Color32 flameOutlineColor = new Color32(20, 10, 52, 255);

        [Tooltip("Tambahan ketebalan ukuran partikel outline agar membungkus api utama.")]
        [SerializeField] private float flameOutlineThickness = 0.08f;

        [Header("Hover & Thruster Push")]
        [Tooltip("Apakah efek hover aktif.")]
        [SerializeField] private bool enableHover = true;

        [Tooltip("Frekuensi gerak melayang naik turun.")]
        [SerializeField] private float hoverFrequency = 2.5f;

        [Tooltip("Amplitudo naik turun dalam satuan unit dunia (tetap halus agar tidak mengganggu landing/box).")]
        [SerializeField] private float hoverAmplitude = 0.04f;

        [Tooltip("Intensitas efek push/jitter visual thruster.")]
        [SerializeField] private float thrusterPushAmount = 0.02f;

        private readonly ParticleSystem.Particle[] particleBuffer = new ParticleSystem.Particle[64];

        private IPuzzleColorEntity colorEntity;
        private Vector3 initialLocalPos;
        private Vector3 thrusterLeftInitialLocalPos;
        private Vector3 thrusterRightInitialLocalPos;
        private bool hasCachedPositions;

        private void Awake()
        {
            CacheInitialPositions();
            FindReferences();
            ApplyVisual();
        }

        private void OnEnable()
        {
            CacheInitialPositions();
            FindReferences();
            if (colorEntity != null)
            {
                colorEntity.OnColorChanged += ApplyVisual;
            }
            ApplyVisual();
        }

        private void OnDisable()
        {
            if (colorEntity != null)
            {
                colorEntity.OnColorChanged -= ApplyVisual;
            }
            ResetOffsets();
        }

        private void OnValidate()
        {
            CacheInitialPositions();
            FindReferences();
            ApplyVisual();
        }

        private void CacheInitialPositions()
        {
            if (!hasCachedPositions)
            {
                initialLocalPos = transform.localPosition;
                if (thrusterLeftRenderer != null)
                {
                    thrusterLeftInitialLocalPos = thrusterLeftRenderer.transform.localPosition;
                }
                if (thrusterRightRenderer != null)
                {
                    thrusterRightInitialLocalPos = thrusterRightRenderer.transform.localPosition;
                }
                hasCachedPositions = true;
            }
        }

        private void ResetOffsets()
        {
            if (hasCachedPositions)
            {
                transform.localPosition = initialLocalPos;
                if (thrusterLeftRenderer != null)
                {
                    thrusterLeftRenderer.transform.localPosition = thrusterLeftInitialLocalPos;
                }
                if (thrusterRightRenderer != null)
                {
                    thrusterRightRenderer.transform.localPosition = thrusterRightInitialLocalPos;
                }
            }
        }

        private void Update()
        {
            if (!Application.isPlaying || !enableHover)
            {
                return;
            }

            // Smooth floating hover (sinusoidal)
            float hoverOffset = Mathf.Sin(Time.time * hoverFrequency) * hoverAmplitude;
            transform.localPosition = initialLocalPos + new Vector3(0f, hoverOffset, 0f);

            // Subtle vertical thruster push pulsation
            float pushOffset = Mathf.Sin(Time.time * hoverFrequency * 2.5f) * thrusterPushAmount;
            if (thrusterLeftRenderer != null)
            {
                thrusterLeftRenderer.transform.localPosition = thrusterLeftInitialLocalPos + new Vector3(0f, pushOffset, 0f);
            }
            if (thrusterRightRenderer != null)
            {
                thrusterRightRenderer.transform.localPosition = thrusterRightInitialLocalPos + new Vector3(0f, pushOffset, 0f);
            }
        }

        private void LateUpdate()
        {
            SyncOutline(flameLeft, flameLeftOutline);
            SyncOutline(flameRight, flameRightOutline);
        }

        private void SyncOutline(ParticleSystem source, ParticleSystem outline)
        {
            if (source == null || outline == null)
            {
                return;
            }

            if (source.particleCount == 0)
            {
                if (outline.isPlaying || outline.particleCount > 0)
                {
                    outline.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
                return;
            }

            int activeCount = source.GetParticles(particleBuffer);
            if (activeCount > 0)
            {
                for (int i = 0; i < activeCount; i++)
                {
                    particleBuffer[i].startColor = flameOutlineColor;
                    particleBuffer[i].startSize += flameOutlineThickness;
                }

                if (!outline.isPlaying)
                {
                    outline.Play();
                }

                outline.SetParticles(particleBuffer, activeCount);
            }
            else if (outline.isPlaying || outline.particleCount > 0)
            {
                outline.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        public void FindReferences()
        {
            if (bodyRenderer == null)
            {
                bodyRenderer = GetComponent<SpriteRenderer>();
            }

            if (colorEntity == null)
            {
                colorEntity = GetComponent<IPuzzleColorEntity>();
                if (colorEntity == null)
                {
                    colorEntity = GetComponentInParent<IPuzzleColorEntity>();
                }
            }

            if (symbolRenderer == null)
            {
                var symbolObj = transform.Find("PadSymbol");
                if (symbolObj != null)
                {
                    symbolRenderer = symbolObj.GetComponent<SpriteRenderer>();
                }
            }

            if (thrusterLeftRenderer == null)
            {
                var tLeft = transform.Find("ThrusterLeft");
                if (tLeft != null)
                {
                    thrusterLeftRenderer = tLeft.GetComponent<SpriteRenderer>();
                }
            }

            if (thrusterRightRenderer == null)
            {
                var tRight = transform.Find("ThrusterRight");
                if (tRight != null)
                {
                    thrusterRightRenderer = tRight.GetComponent<SpriteRenderer>();
                }
            }

            var tLeftTr = transform.Find("ThrusterLeft");
            if (tLeftTr != null)
            {
                var fl = tLeftTr.Find("FlameLeft");
                if (fl != null) flameLeft = fl.GetComponent<ParticleSystem>();
                var flo = tLeftTr.Find("FlameLeftOutline");
                if (flo != null) flameLeftOutline = flo.GetComponent<ParticleSystem>();
            }

            var tRightTr = transform.Find("ThrusterRight");
            if (tRightTr != null)
            {
                var fr = tRightTr.Find("FlameRight");
                if (fr != null) flameRight = fr.GetComponent<ParticleSystem>();
                var fro = tRightTr.Find("FlameRightOutline");
                if (fro != null) flameRightOutline = fro.GetComponent<ParticleSystem>();
            }
        }

        /// <summary>
        /// Menerapkan warna dan simbol secara menyeluruh sesuai data AcceptedColor dari BoxSpawnPad.
        /// </summary>
        public void ApplyVisual()
        {
            FindReferences();

            if (colorEntity == null)
            {
                return;
            }

            Color padColor = colorEntity.GetCurrentModulateColor();
            Sprite symbolSprite = colorEntity.GetCurrentSymbolSprite();

            // 1. Modulasi warna body pad
            if (bodyRenderer != null)
            {
                bodyRenderer.color = padColor;
            }

            // 2. Sprite simbol aksesibilitas - TIDAK DIMODULASI (tetap putih murni 100% untuk antisipasi buta warna)
            if (symbolRenderer != null)
            {
                if (symbolSprite != null)
                {
                    symbolRenderer.sprite = symbolSprite;
                }
                symbolRenderer.color = Color.white;
            }

            // 3. Modulasi cel-shaded 4 color bands pada partikel api thruster
            ApplyCelShadedGradient(flameLeft, padColor);
            ApplyCelShadedGradient(flameRight, padColor);
        }

        /// <summary>
        /// Menerapkan cel-shaded color gradient dengan warna akhir (penutup)
        /// adalah warna tipe pad itu sendiri (Red: #FF2E8A, Green: #3CFFAE, Blue: #759CEA, Orange: #FFB49E).
        /// Gradient: Kuning cerah (#FFE066) -> Orange (#F48C2A) -> Pad Color
        /// </summary>
        private void ApplyCelShadedGradient(ParticleSystem ps, Color padColor)
        {
            if (ps == null)
            {
                return;
            }

            if (Application.isPlaying && !ps.isPlaying)
            {
                ps.Play();
            }

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;

            // Transisi cel-shaded flat:
            // Key 0: Kuning cerah (#FFE066)
            // Key 1: Orange hangat (#F48C2A)
            // Key 2: Warna pad tipe puzzle sebagai penutup akhir semburan api
            SharedGradientColorKeys[0] = new GradientColorKey(SharedYellowColor, 0.25f);
            SharedGradientColorKeys[1] = new GradientColorKey(SharedOrangeColor, 0.55f);
            SharedGradientColorKeys[2] = new GradientColorKey(padColor, 1.0f);

            SharedFlameGradient.mode = GradientMode.Fixed;
            SharedFlameGradient.SetKeys(SharedGradientColorKeys, SharedFlameAlphaKeys);

            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(SharedFlameGradient);
        }

        private static readonly Color SharedYellowColor = new Color(1f, 0.8784314f, 0.4f, 1f);
        private static readonly Color SharedOrangeColor = new Color(0.95686275f, 0.54901963f, 0.16470589f, 1f);
        private static readonly Gradient SharedFlameGradient = new Gradient();
        private static readonly GradientColorKey[] SharedGradientColorKeys = new GradientColorKey[3];
        private static readonly GradientAlphaKey[] SharedFlameAlphaKeys =
        {
            new GradientAlphaKey(1.0f, 0.0f),
            new GradientAlphaKey(1.0f, 0.98f),
            new GradientAlphaKey(0.0f, 1.0f)
        };
    }
}
