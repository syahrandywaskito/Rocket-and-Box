using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Presentation.Visual
{
    /// <summary>
    /// Visual presentation untuk BoxSpawnPad (sebelumnya HomePad).
    /// Mengatur modulasi warna body pad, sprite dan warna PadSymbol, modulasi warna thruster flame particles,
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
        [Tooltip("ParticleSystem pada ThrusterLeft.")]
        [SerializeField] private ParticleSystem flameLeft;

        [Tooltip("ParticleSystem pada ThrusterRight.")]
        [SerializeField] private ParticleSystem flameRight;

        [Header("Hover & Thruster Push")]
        [Tooltip("Apakah efek hover aktif.")]
        [SerializeField] private bool enableHover = true;

        [Tooltip("Frekuensi gerak melayang naik turun.")]
        [SerializeField] private float hoverFrequency = 2.5f;

        [Tooltip("Amplitudo naik turun dalam satuan unit dunia (tetap halus agar tidak mengganggu landing/box).")]
        [SerializeField] private float hoverAmplitude = 0.04f;

        [Tooltip("Intensitas efek push/jitter visual thruster.")]
        [SerializeField] private float thrusterPushAmount = 0.02f;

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
                    if (flameLeft == null)
                    {
                        flameLeft = tLeft.GetComponentInChildren<ParticleSystem>();
                    }
                }
            }

            if (thrusterRightRenderer == null)
            {
                var tRight = transform.Find("ThrusterRight");
                if (tRight != null)
                {
                    thrusterRightRenderer = tRight.GetComponent<SpriteRenderer>();
                    if (flameRight == null)
                    {
                        flameRight = tRight.GetComponentInChildren<ParticleSystem>();
                    }
                }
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

            // 1. Modulasi warna body
            if (bodyRenderer != null)
            {
                bodyRenderer.color = padColor;
            }

            // 2. Modulasi warna & sprite simbol
            if (symbolRenderer != null)
            {
                if (symbolSprite != null)
                {
                    symbolRenderer.sprite = symbolSprite;
                }
                symbolRenderer.color = padColor;
            }

            // 3. Modulasi warna partikel thruster flame
            ApplyFlameColor(flameLeft, padColor);
            ApplyFlameColor(flameRight, padColor);
        }

        private void ApplyFlameColor(ParticleSystem ps, Color color)
        {
            if (ps == null)
            {
                return;
            }

            var main = ps.main;
            main.startColor = color;
        }
    }
}
