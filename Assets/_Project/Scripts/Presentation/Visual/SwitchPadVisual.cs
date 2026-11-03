using ProjectRocket.Core;
using ProjectRocket.Data;
using TMPro;
using UnityEngine;

namespace ProjectRocket.Presentation.Visual
{
    /// <summary>
    /// Visual untuk entitas SwitchPad: merespons pemilihan warna (Red, Green, Blue, Orange, Any)
    /// dengan memperbarui warna modulasi body pad, sprite DropZone, simbol aksesibilitas,
    /// semburan api thruster, serta efek melayang (hover bobbing) naik-turun halus (PRD 3.2, 10.2).
    /// </summary>
    [ExecuteAlways]
    public class SwitchPadVisual : MonoBehaviour
    {
        [Header("Renderers")]

        [Tooltip("SpriteRenderer utama body SwitchPad.")]
        [SerializeField] private SpriteRenderer padRenderer;

        [Tooltip("SpriteRenderer untuk dropzone overlay SwitchPad.")]
        [SerializeField] private SpriteRenderer dropZoneRenderer;

        [Tooltip("SpriteRenderer untuk simbol aksesibilitas child PadSymbol.")]
        [SerializeField] private SpriteRenderer symbolRenderer;

        [Tooltip("SpriteRenderer indikator sakelar (opsional).")]
        [SerializeField] private SpriteRenderer indicatorRenderer;

        [Tooltip("Komponen teks counter jumlah box.")]
        [SerializeField] private TextMeshPro counterText;

        [Header("DropZone Sprites")]

        [SerializeField] private Sprite dropZoneRed;
        [SerializeField] private Sprite dropZoneGreen;
        [SerializeField] private Sprite dropZoneBlue;
        [SerializeField] private Sprite dropZoneOrange;
        [SerializeField] private Sprite dropZoneAny;

        [Header("Thruster Renderers & Flames (Optional)")]

        [Tooltip("SpriteRenderer untuk sayap / thruster kiri.")]
        [SerializeField] private SpriteRenderer thrusterLeftRenderer;

        [Tooltip("SpriteRenderer untuk sayap / thruster kanan.")]
        [SerializeField] private SpriteRenderer thrusterRightRenderer;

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
        private Vector3 initialLocalPos;
        private Vector3 thrusterLeftInitialLocalPos;
        private Vector3 thrusterRightInitialLocalPos;
        private bool hasCachedPositions;

        private ISwitchStateProvider stateProvider;
        private IPuzzleColorEntity colorEntity;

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
            if (stateProvider != null)
            {
                stateProvider.OnSwitchStateChanged += HandleSwitchStateChanged;
                stateProvider.OnCountChanged += HandleCountChanged;
                if (Application.isPlaying)
                {
                    ApplyStateImmediate(stateProvider.IsActive);
                }
            }

            if (colorEntity != null)
            {
                colorEntity.OnColorChanged += ApplyVisual;
            }

            ApplyVisual();
        }

        private void OnDisable()
        {
            if (stateProvider != null)
            {
                stateProvider.OnSwitchStateChanged -= HandleSwitchStateChanged;
                stateProvider.OnCountChanged -= HandleCountChanged;
            }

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

            // Smooth floating hover naik-turun halus (sinusoidal) seperti di BoxSpawnPad
            float hoverOffset = Mathf.Sin(Time.time * hoverFrequency) * hoverAmplitude;
            transform.localPosition = initialLocalPos + new Vector3(0f, hoverOffset, 0f);

            // Efek vertical thruster push pulsation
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
            if (padRenderer == null)
            {
                padRenderer = GetComponent<SpriteRenderer>();
                if (padRenderer == null)
                {
                    padRenderer = GetComponentInChildren<SpriteRenderer>();
                }
            }

            if (dropZoneRenderer == null)
            {
                Transform dropZoneTr = transform.Find("DropZone");
                if (dropZoneTr != null)
                {
                    dropZoneRenderer = dropZoneTr.GetComponent<SpriteRenderer>();
                }
            }

            if (symbolRenderer == null)
            {
                Transform symbolTr = transform.Find("PadSymbol");
                if (symbolTr != null)
                {
                    symbolRenderer = symbolTr.GetComponent<SpriteRenderer>();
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

            if (colorEntity == null)
            {
                colorEntity = GetComponent<IPuzzleColorEntity>();
                if (colorEntity == null)
                {
                    colorEntity = GetComponentInParent<IPuzzleColorEntity>();
                }
            }

            if (stateProvider == null)
            {
                stateProvider = GetComponentInParent<ISwitchStateProvider>();
                if (stateProvider == null)
                {
                    stateProvider = GetComponent<ISwitchStateProvider>();
                }
            }

            if (counterText == null)
            {
                counterText = GetComponentInChildren<TextMeshPro>(true);
            }

#if UNITY_EDITOR
            LoadDropZoneSpritesIfMissing();
#endif
        }

#if UNITY_EDITOR
        private void LoadDropZoneSpritesIfMissing()
        {
            if (dropZoneRed == null)
                dropZoneRed = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/LevelComponent/Switch Pad/DropZone_Red.png");
            if (dropZoneGreen == null)
                dropZoneGreen = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/LevelComponent/Switch Pad/DropZone_Green.png");
            if (dropZoneBlue == null)
                dropZoneBlue = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/LevelComponent/Switch Pad/DropZone_Blue.png");
            if (dropZoneOrange == null)
                dropZoneOrange = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/LevelComponent/Switch Pad/DropZone_Orange.png");
            if (dropZoneAny == null)
                dropZoneAny = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/LevelComponent/Switch Pad/DropZone_Any 1.png");
        }
#endif

        /// <summary>
        /// Mengambil sprite DropZone yang sesuai dengan BoxColorType.
        /// </summary>
        public Sprite GetDropZoneSprite(BoxColorType type)
        {
            switch (type)
            {
                case BoxColorType.Red:
                    return dropZoneRed;
                case BoxColorType.Green:
                    return dropZoneGreen;
                case BoxColorType.Blue:
                    return dropZoneBlue;
                case BoxColorType.Orange:
                    return dropZoneOrange;
                case BoxColorType.Any:
                    return dropZoneAny;
                default:
                    return dropZoneAny;
            }
        }

        /// <summary>
        /// Menerapkan warna dan visual DropZone & simbol secara menyeluruh.
        /// </summary>
        public void ApplyVisual()
        {
            FindReferences();

            BoxColorType colorType = BoxColorType.Red;
            Color padColor = BoxColorDefinition.GetDefaultColor(BoxColorType.Red);
            Sprite symbolSprite = null;

            if (colorEntity != null)
            {
                colorType = colorEntity.ColorType;
                padColor = colorEntity.GetCurrentModulateColor();
                symbolSprite = colorEntity.GetCurrentSymbolSprite();
            }

            // 1. Modulasi warna body SwitchPad
            if (padRenderer != null)
            {
                padRenderer.color = padColor;
            }

            // 2. Terapkan sprite DropZone sesuai warna
            if (dropZoneRenderer != null)
            {
                Sprite targetDropZone = GetDropZoneSprite(colorType);
                if (targetDropZone != null)
                {
                    dropZoneRenderer.sprite = targetDropZone;
                }
            }

            // 3. Terapkan simbol aksesibilitas (disembunyikan untuk Any)
            if (symbolRenderer != null)
            {
                if (colorType == BoxColorType.Any || symbolSprite == null)
                {
                    symbolRenderer.gameObject.SetActive(false);
                }
                else
                {
                    symbolRenderer.gameObject.SetActive(true);
                    symbolRenderer.sprite = symbolSprite;
                    symbolRenderer.color = Color.white;
                }
            }

            // 4. Modulasi partikel api thruster jika ada
            ApplyCelShadedGradient(flameLeft, padColor);
            ApplyCelShadedGradient(flameRight, padColor);

            // 5. Perbarui status indikator & counter
            if (stateProvider != null)
            {
                UpdateCounterDisplay(stateProvider.CurrentCount, stateProvider.RequiredCount);
                if (Application.isPlaying)
                {
                    ApplyStateImmediate(stateProvider.IsActive);
                }
            }
        }

        /// <summary>
        /// Menerapkan cel-shaded color gradient pada semburan api thruster.
        /// </summary>
        private void ApplyCelShadedGradient(ParticleSystem ps, Color padColor)
        {
            if (ps == null)
            {
                return;
            }

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;

            Color yellow = new Color(1f, 0.8784314f, 0.4f, 1f);
            Color orange = new Color(0.95686275f, 0.54901963f, 0.16470589f, 1f);

            Gradient grad = new Gradient();
            grad.mode = GradientMode.Fixed;
            grad.SetKeys(
                new GradientColorKey[] {
                    new GradientColorKey(yellow, 0.25f),
                    new GradientColorKey(orange, 0.55f),
                    new GradientColorKey(padColor, 1.0f)
                },
                new GradientAlphaKey[] {
                    new GradientAlphaKey(1.0f, 0.0f),
                    new GradientAlphaKey(1.0f, 0.98f),
                    new GradientAlphaKey(0.0f, 1.0f)
                }
            );

            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(grad);
        }

        private void HandleSwitchStateChanged(bool isActive)
        {
            ApplyStateImmediate(isActive);
        }

        private void HandleCountChanged(int current, int required)
        {
            UpdateCounterDisplay(current, required);
        }

        private void UpdateCounterDisplay(int current, int required)
        {
            if (counterText == null)
            {
                return;
            }

            if (required > 1)
            {
                counterText.gameObject.SetActive(true);
                counterText.text = $"{current}/{required}";
                counterText.color = current >= required ? Color.white : new Color(1f, 1f, 1f, 0.85f);
            }
            else
            {
                counterText.gameObject.SetActive(false);
            }
        }

        private void ApplyStateImmediate(bool isActive)
        {
            if (indicatorRenderer != null)
            {
                indicatorRenderer.color = isActive ? Color.green : Color.white;
            }
        }
    }
}
