using System.Collections;
using System.Collections.Generic;
using ProjectRocket.Core;
using ProjectRocket.Data;
using TMPro;
using UnityEngine;

namespace ProjectRocket.Presentation.Visual
{
    /// <summary>
    /// Visual untuk entitas SwitchPad: merespons pemilihan warna (Red, Green, Blue, Orange, Any)
    /// dengan memperbarui warna modulasi body pad, sprite DropZone, simbol aksesibilitas,
    /// semburan api thruster, indikator Cue grid (Empty/Fill) di atas pad, serta efek melayang (hover bobbing) halus (PRD 3.2, 10.2).
    /// </summary>
    [ExecuteAlways]
    public class SwitchPadVisual : MonoBehaviour
    {
        [System.Serializable]
        public struct CueSpritePair
        {
            [Tooltip("Sprite indikator saat belum ada box yang masuk.")]
            public Sprite empty;

            [Tooltip("Sprite indikator saat box sudah masuk/diserap.")]
            public Sprite fill;
        }

        [Header("Renderers")]

        [Tooltip("SpriteRenderer utama body SwitchPad.")]
        [SerializeField] private SpriteRenderer padRenderer;

        [Tooltip("SpriteRenderer untuk dropzone overlay SwitchPad.")]
        [SerializeField] private SpriteRenderer dropZoneRenderer;

        [Tooltip("SpriteRenderer untuk simbol aksesibilitas child PadSymbol.")]
        [SerializeField] private SpriteRenderer symbolRenderer;

        [Tooltip("SpriteRenderer indikator sakelar (opsional).")]
        [SerializeField] private SpriteRenderer indicatorRenderer;

        [Tooltip("Komponen teks counter jumlah box (disembunyikan saat menggunakan visual Cue).")]
        [SerializeField] private TextMeshPro counterText;

        [Header("DropZone Sprites")]

        [SerializeField] private Sprite dropZoneRed;
        [SerializeField] private Sprite dropZoneGreen;
        [SerializeField] private Sprite dropZoneBlue;
        [SerializeField] private Sprite dropZoneOrange;
        [SerializeField] private Sprite dropZoneAny;

        [Header("Cue Sprites")]

        [Tooltip("Pasangan sprite Cue untuk tipe warna Merah.")]
        [SerializeField] private CueSpritePair cueRed;

        [Tooltip("Pasangan sprite Cue untuk tipe warna Hijau.")]
        [SerializeField] private CueSpritePair cueGreen;

        [Tooltip("Pasangan sprite Cue untuk tipe warna Biru.")]
        [SerializeField] private CueSpritePair cueBlue;

        [Tooltip("Pasangan sprite Cue untuk tipe warna Orange.")]
        [SerializeField] private CueSpritePair cueOrange;

        [Header("Cue Layout & Positioning")]

        [Tooltip("Transform penampung (container) sprite cue di atas SwitchPad.")]
        [SerializeField] private Transform cueContainer;

        [Tooltip("Offset lokal posisi Cue relatif terhadap SwitchPad root (di atas pad).")]
        [SerializeField] private Vector2 cueOffset = new Vector2(0f, 3.4f);

        [Tooltip("Jarak horizontal antar Cue.")]
        [SerializeField] private float cueSpacingX = 1.8f;

        [Tooltip("Jarak vertikal antar baris Cue jika lebih dari satu baris.")]
        [SerializeField] private float cueSpacingY = 1.8f;

        [Tooltip("Jumlah kolom maksimal per baris sebelum membuat baris baru di atasnya.")]
        [SerializeField] private int maxColumnsPerRow = 4;

        [Tooltip("Ukuran skala visual tiap sprite cue.")]
        [SerializeField] private float cueScale = 1.45f;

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

        [Tooltip("Amplitudo naik turun dalam satuan unit dunia.")]
        [SerializeField] private float hoverAmplitude = 0.04f;

        [Tooltip("Intensitas efek push/jitter visual thruster.")]
        [SerializeField] private float thrusterPushAmount = 0.02f;

        [Header("Box Absorption Particle")]
        [Tooltip("Material partikel spark letupan saat box diserap.")]
        [SerializeField] private Material sparkParticleMaterial;

        private readonly ParticleSystem.Particle[] particleBuffer = new ParticleSystem.Particle[64];
        private readonly List<SpriteRenderer> activeCueRenderers = new List<SpriteRenderer>();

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
                stateProvider.OnBoxAbsorbed += HandleBoxAbsorbed;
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
                stateProvider.OnBoxAbsorbed -= HandleBoxAbsorbed;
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

            if (cueContainer == null)
            {
                Transform existing = transform.Find("CueGrid");
                if (existing != null)
                {
                    cueContainer = existing;
                }
            }

#if UNITY_EDITOR
            if (sparkParticleMaterial == null)
            {
                sparkParticleMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_RocketSparkParticle.mat");
            }
            LoadDropZoneSpritesIfMissing();
            LoadCueSpritesIfMissing();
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

        private void LoadCueSpritesIfMissing()
        {
            if (cueRed.empty == null)
                cueRed.empty = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/LevelComponent/Switch Pad/CueRed_Empty.png");
            if (cueRed.fill == null)
                cueRed.fill = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/LevelComponent/Switch Pad/CueRed_Fill.png");

            if (cueGreen.empty == null)
                cueGreen.empty = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/LevelComponent/Switch Pad/CueGreen_Empty.png");
            if (cueGreen.fill == null)
                cueGreen.fill = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/LevelComponent/Switch Pad/CueGreen_Fill.png");

            if (cueBlue.empty == null)
                cueBlue.empty = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/LevelComponent/Switch Pad/CueBlue_Empty.png");
            if (cueBlue.fill == null)
                cueBlue.fill = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/LevelComponent/Switch Pad/CueBlue_Fill.png");

            if (cueOrange.empty == null)
                cueOrange.empty = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/LevelComponent/Switch Pad/CueOrange_Empty.png");
            if (cueOrange.fill == null)
                cueOrange.fill = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/LevelComponent/Switch Pad/CueOrange_Fill.png");
        }
#endif

        /// <summary>
        /// Mengambil pasangan sprite Cue (Empty & Fill) yang sesuai dengan tipe warna.
        /// </summary>
        public CueSpritePair GetCuePair(BoxColorType type)
        {
            switch (type)
            {
                case BoxColorType.Red:
                    return cueRed;
                case BoxColorType.Green:
                    return cueGreen;
                case BoxColorType.Blue:
                    return cueBlue;
                case BoxColorType.Orange:
                    return cueOrange;
                default:
                    return default;
            }
        }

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
        /// Menerapkan warna dan visual DropZone, simbol, serta Cue grid secara menyeluruh.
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

            // 5. Perbarui status Cue indikator (menggantikan text counter)
            int current = stateProvider != null ? stateProvider.CurrentCount : 0;
            int required = stateProvider != null ? stateProvider.RequiredCount : 1;
            UpdateCueDisplay(current, required);

            if (stateProvider != null && Application.isPlaying)
            {
                ApplyStateImmediate(stateProvider.IsActive);
            }
        }

        /// <summary>
        /// Memperbarui tata letak dan sprite Cue grid (Empty / Fill) di atas SwitchPad.
        /// </summary>
        /// <param name="current">Jumlah box yang sudah masuk.</param>
        /// <param name="required">Jumlah box yang dibutuhkan.</param>
        public void UpdateCueDisplay(int current, int required)
        {
            if (counterText != null)
            {
                counterText.gameObject.SetActive(false);
            }

            BoxColorType colorType = colorEntity != null ? colorEntity.ColorType : BoxColorType.Red;
            if (colorType == BoxColorType.Any)
            {
                ClearCueRenderers();
                return;
            }

            CueSpritePair pair = GetCuePair(colorType);
            if (pair.empty == null && pair.fill == null)
            {
                return;
            }

            EnsureCueContainer();
            EnsureCueRendererCount(required);

            int rows = Mathf.CeilToInt((float)required / maxColumnsPerRow);

            for (int i = 0; i < required; i++)
            {
                if (i >= activeCueRenderers.Count) break;
                SpriteRenderer sr = activeCueRenderers[i];
                if (sr == null) continue;

                int row = i / maxColumnsPerRow;
                int col = i % maxColumnsPerRow;
                int itemsInThisRow = Mathf.Min(maxColumnsPerRow, required - row * maxColumnsPerRow);
                float rowStartX = -(itemsInThisRow - 1) * cueSpacingX * 0.5f;

                float posX = rowStartX + col * cueSpacingX;
                float posY = cueOffset.y + (rows - 1 - row) * cueSpacingY;

                sr.transform.localPosition = new Vector3(posX, posY, -0.1f);
                sr.transform.localScale = Vector3.one * cueScale;

                bool isFilled = i < current;
                Sprite targetSprite = isFilled ? pair.fill : pair.empty;

                // Animasi juice pop jika baru berubah menjadi filled saat Play Mode
                if (Application.isPlaying && isFilled && sr.sprite == pair.empty)
                {
                    StartCoroutine(AnimateCueFillPop(sr.transform));
                }

                sr.sprite = targetSprite;
                sr.color = Color.white;
                sr.sortingLayerName = "Default";
                sr.sortingOrder = 7;
                sr.gameObject.SetActive(true);
            }
        }

        private IEnumerator AnimateCueFillPop(Transform cueTr)
        {
            if (cueTr == null) yield break;

            float duration = 0.22f;
            float elapsed = 0f;
            Vector3 baseScale = Vector3.one * cueScale;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float scaleMultiplier = t < 0.4f
                    ? Mathf.Lerp(1.0f, 1.35f, t / 0.4f)
                    : Mathf.Lerp(1.35f, 1.0f, (t - 0.4f) / 0.6f);

                if (cueTr != null)
                {
                    cueTr.localScale = baseScale * scaleMultiplier;
                }
                yield return null;
            }

            if (cueTr != null)
            {
                cueTr.localScale = baseScale;
            }
        }

        private void EnsureCueContainer()
        {
            if (cueContainer == null)
            {
                Transform existing = transform.Find("CueGrid");
                if (existing == null)
                {
                    GameObject newGo = new GameObject("CueGrid");
                    newGo.transform.SetParent(transform, false);
                    newGo.transform.localPosition = new Vector3(cueOffset.x, 0f, -0.1f);
                    newGo.transform.localScale = Vector3.one;
                    existing = newGo.transform;
                }
                cueContainer = existing;
            }
        }

        private void EnsureCueRendererCount(int count)
        {
            if (cueContainer == null) return;

            activeCueRenderers.Clear();
            for (int i = 0; i < cueContainer.childCount; i++)
            {
                Transform child = cueContainer.GetChild(i);
                SpriteRenderer sr = child.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    activeCueRenderers.Add(sr);
                }
            }

            while (activeCueRenderers.Count < count)
            {
                int index = activeCueRenderers.Count;
                GameObject cueGo = new GameObject($"Cue_{index}");
                cueGo.transform.SetParent(cueContainer, false);
                SpriteRenderer sr = cueGo.AddComponent<SpriteRenderer>();
                activeCueRenderers.Add(sr);
            }

            for (int i = count; i < activeCueRenderers.Count; i++)
            {
                if (activeCueRenderers[i] != null)
                {
                    activeCueRenderers[i].gameObject.SetActive(false);
                }
            }
        }

        private void ClearCueRenderers()
        {
            if (cueContainer == null) return;
            for (int i = 0; i < cueContainer.childCount; i++)
            {
                cueContainer.GetChild(i).gameObject.SetActive(false);
            }
        }

        private static readonly Gradient SharedThrusterGradient = new Gradient { mode = GradientMode.Fixed };
        private static readonly GradientColorKey[] SharedThrusterColorKeys = new GradientColorKey[3];
        private static readonly GradientAlphaKey[] SharedThrusterAlphaKeys = {
            new GradientAlphaKey(1.0f, 0.0f),
            new GradientAlphaKey(1.0f, 0.98f),
            new GradientAlphaKey(0.0f, 1.0f)
        };
        private static readonly Color ThrusterYellow = new Color(1f, 0.8784314f, 0.4f, 1f);
        private static readonly Color ThrusterOrange = new Color(0.95686275f, 0.54901963f, 0.16470589f, 1f);
        private static readonly AnimationCurve SharedAbsorbSizeCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
        private static readonly ParticleSystem.Burst[] SharedAbsorbOuterBurst = { new ParticleSystem.Burst(0f, 16) };
        private static readonly ParticleSystem.Burst[] SharedAbsorbCoreBurst = { new ParticleSystem.Burst(0f, 12) };

        /// <summary>
        /// Menerapkan cel-shaded color gradient pada semburan api thruster.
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

            SharedThrusterColorKeys[0] = new GradientColorKey(ThrusterYellow, 0.25f);
            SharedThrusterColorKeys[1] = new GradientColorKey(ThrusterOrange, 0.55f);
            SharedThrusterColorKeys[2] = new GradientColorKey(padColor, 1.0f);

            SharedThrusterGradient.SetKeys(SharedThrusterColorKeys, SharedThrusterAlphaKeys);
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(SharedThrusterGradient);
        }

        private void HandleSwitchStateChanged(bool isActive)
        {
            ApplyStateImmediate(isActive);
        }

        private void HandleCountChanged(int current, int required)
        {
            UpdateCueDisplay(current, required);
        }

        private void HandleBoxAbsorbed(Vector3 position, Color color)
        {
            PlayBoxAbsorbedEffect(position, color);
        }

        /// <summary>
        /// Memunculkan letupan partikel spark terang cerah (tanpa siluet gelap) saat Box hilang.
        /// </summary>
        /// <param name="position">Posisi letupan partikel.</param>
        private GameObject pooledAbsorbBurstObj;
        private ParticleSystem pooledAbsorbMainPs;
        private ParticleSystem pooledAbsorbCorePs;

        /// <summary>
        /// Memicu efek percikan partikel terang saat kargo Box diserap pad (menggunakan instance pool agar bebas alokasi AddComponent/Destroy di WebGL).
        /// </summary>
        /// <param name="position">Posisi ledakan partikel.</param>
        /// <param name="color">Warna modulasi kargo Box.</param>
        public void PlayBoxAbsorbedEffect(Vector3 position, Color color)
        {
            Color brightColor = Color.Lerp(color, Color.white, 0.45f);
            if (pooledAbsorbBurstObj == null)
            {
                EnsurePooledAbsorbEffect();
            }

            pooledAbsorbBurstObj.transform.position = position;
            var main = pooledAbsorbMainPs.main;
            main.startColor = brightColor;

            pooledAbsorbMainPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            pooledAbsorbCorePs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            pooledAbsorbMainPs.Play();
            pooledAbsorbCorePs.Play();
        }

        private void EnsurePooledAbsorbEffect()
        {
            pooledAbsorbBurstObj = new GameObject("BoxAbsorbBurst");
            pooledAbsorbBurstObj.transform.SetParent(transform, false);

            // 1. Percikan spark utama berwarna cerah terang
            pooledAbsorbMainPs = pooledAbsorbBurstObj.AddComponent<ParticleSystem>();
            ParticleSystemRenderer psr = pooledAbsorbBurstObj.GetComponent<ParticleSystemRenderer>();
            psr.sortingLayerName = padRenderer != null ? padRenderer.sortingLayerName : "Default";
            psr.sortingOrder = (padRenderer != null ? padRenderer.sortingOrder : 0) + 15;
            if (sparkParticleMaterial != null)
            {
                psr.sharedMaterial = sparkParticleMaterial;
            }

            var main = pooledAbsorbMainPs.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.6f, 6.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.28f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.42f);
            main.loop = false;
            main.playOnAwake = false;

            var emission = pooledAbsorbMainPs.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(SharedAbsorbOuterBurst);

            var shape = pooledAbsorbMainPs.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.12f;

            var sizeOverLifetime = pooledAbsorbMainPs.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, SharedAbsorbSizeCurve);

            // 2. Percikan spark inti putih terang (white-hot sparks, TIDAK ada partikel gelap)
            GameObject coreSparksObj = new GameObject("BoxAbsorbCoreSparks");
            coreSparksObj.transform.SetParent(pooledAbsorbBurstObj.transform, false);

            pooledAbsorbCorePs = coreSparksObj.AddComponent<ParticleSystem>();
            ParticleSystemRenderer corePsr = coreSparksObj.GetComponent<ParticleSystemRenderer>();
            corePsr.sortingLayerName = psr.sortingLayerName;
            corePsr.sortingOrder = psr.sortingOrder + 1;
            if (sparkParticleMaterial != null)
            {
                corePsr.sharedMaterial = sparkParticleMaterial;
            }

            var coreMain = pooledAbsorbCorePs.main;
            coreMain.startColor = Color.white;
            coreMain.startSpeed = new ParticleSystem.MinMaxCurve(4.8f, 7.8f);
            coreMain.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
            coreMain.startLifetime = new ParticleSystem.MinMaxCurve(0.20f, 0.32f);
            coreMain.loop = false;
            coreMain.playOnAwake = false;

            var coreEmission = pooledAbsorbCorePs.emission;
            coreEmission.rateOverTime = 0;
            coreEmission.SetBursts(SharedAbsorbCoreBurst);

            var coreShape = pooledAbsorbCorePs.shape;
            coreShape.shapeType = ParticleSystemShapeType.Circle;
            coreShape.radius = 0.08f;

            var coreSizeOverLifetime = pooledAbsorbCorePs.sizeOverLifetime;
            coreSizeOverLifetime.enabled = true;
            coreSizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, SharedAbsorbSizeCurve);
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
