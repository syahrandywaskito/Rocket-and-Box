using System.Collections;
using ProjectRocket.Core;
using UnityEngine;

namespace ProjectRocket.Presentation.Visual
{
    /// <summary>
    /// Visual presentation untuk Door: memberikan efek game feel (juice) saat pintu terbuka/tertutup,
    /// meliputi deformasi mekanik (squash & stretch pop), kilatan energi (flash),
    /// letupan percikan terminal cel-shaded di engsel pintu, dan impulse camera shake halus.
    /// </summary>
    [DisallowMultipleComponent]
    public class DoorVisual : MonoBehaviour
    {
        [Header("Squash & Stretch (Mechanical Pop)")]
        [Tooltip("Aktifkan animasi deformasi elastis saat pintu membuka/menutup.")]
        [SerializeField] private bool enablePopAnimation = true;

        [Tooltip("Durasi animasi pop saat pintu terbuka.")]
        [SerializeField] private float openPopDuration = 0.24f;

        [Tooltip("Durasi antisipasi getaran awal sebelum pintu terlepas.")]
        [SerializeField] private float anticipationDuration = 0.05f;

        [Tooltip("Faktor skala saat fase antisipasi (sedikit memipih vertikal).")]
        [SerializeField] private Vector3 anticipationScale = new Vector3(1.10f, 0.92f, 1f);

        [Tooltip("Faktor skala saat meletup keluar (overshoot elastis).")]
        [SerializeField] private Vector3 overshootScale = new Vector3(0.92f, 1.10f, 1f);

        [Header("Flash (Energy Release)")]
        [Tooltip("Aktifkan kilatan putih/energi pada sprite pintu saat kunci terbuka.")]
        [SerializeField] private bool enableFlash = true;

        [Tooltip("Durasi kilatan energi dalam detik.")]
        [SerializeField] private float flashDuration = 0.10f;

        [Tooltip("Warna kilatan energi.")]
        [SerializeField] private Color flashColor = Color.white;

        [Header("Terminal Sparks (Cel-Shaded)")]
        [Tooltip("Aktifkan letupan percikan spark cel-shaded di terminal atas & bawah pintu saat terbuka.")]
        [SerializeField] private bool enableTerminalSparks = true;

        [Tooltip("Warna inti spark cel-shaded (#FDF1FF independen dari warna SwitchPad).")]
        [SerializeField] private Color sparkCoreColor = new Color32(253, 241, 255, 255);

        [Tooltip("Material partikel spark cel-shaded (M_RocketSparkParticle).")]
        [SerializeField] private Material sparkParticleMaterial;

        [Tooltip("Sorting Layer untuk partikel pintu.")]
        [SerializeField] private string sortingLayerName = "Default";

        [Tooltip("Sorting Order tambahan untuk partikel spark.")]
        [SerializeField] private int sparkSortingOrderOffset = 15;

        [Header("Steam Puff (Cel-Shaded)")]
        [Tooltip("Aktifkan kepulan asap steam cel-shaded yang menyembur ke kiri & kanan engsel saat terbuka.")]
        [SerializeField] private bool enableSteamPuff = true;

        [Tooltip("Warna inti kepulan uap/steam cel-shaded (#FDF1FF).")]
        [SerializeField] private Color steamColor = new Color32(253, 241, 255, 255);

        [Tooltip("Material partikel uap/steam cel-shaded bulat (M_RocketFlameParticle).")]
        [SerializeField] private Material steamParticleMaterial;

        [Tooltip("Sorting Order tambahan untuk partikel steam.")]
        [SerializeField] private int steamSortingOrderOffset = 12;

        [Header("Camera Shake Impulse")]
        [Tooltip("Aktifkan getaran kamera halus saat pintu terbuka.")]
        [SerializeField] private bool enableCameraShake = true;

        [Tooltip("Amplitudo hentakan kamera saat pintu terbuka.")]
        [SerializeField] private float openShakeAmplitude = 0.10f;

        [Tooltip("Durasi hentakan kamera saat pintu terbuka.")]
        [SerializeField] private float openShakeDuration = 0.14f;

        [Header("References")]
        [SerializeField] private Transform visualTransform;
        [SerializeField] private SpriteRenderer doorRenderer;

        private IDoorStateProvider stateProvider;
        private Vector3 initialScale = Vector3.one;
        private Color initialRendererColor = Color.white;
        private Coroutine activePopRoutine;
        private Coroutine activeFlashRoutine;
        private bool hasInitialized;
        private bool lastState;

        private void Awake()
        {
            FindReferences();
        }

        private void OnValidate()
        {
            FindReferences();
        }

        private void FindReferences()
        {
            if (visualTransform == null)
            {
                visualTransform = transform;
            }

            if (doorRenderer == null)
            {
                doorRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (stateProvider == null)
            {
                stateProvider = GetComponentInParent<IDoorStateProvider>() ?? GetComponent<IDoorStateProvider>();
            }

#if UNITY_EDITOR
            if (sparkParticleMaterial == null)
            {
                sparkParticleMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_RocketSparkParticle.mat");
            }
            if (steamParticleMaterial == null)
            {
                steamParticleMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_RocketFlameParticle.mat");
            }
#endif
        }

        private void OnEnable()
        {
            FindReferences();
            if (visualTransform != null)
            {
                initialScale = visualTransform.localScale;
            }

            if (doorRenderer != null)
            {
                initialRendererColor = doorRenderer.color;
                sortingLayerName = doorRenderer.sortingLayerName;
            }

            if (stateProvider != null)
            {
                stateProvider.OnDoorStateChanged += HandleDoorStateChanged;
                lastState = stateProvider.IsOpen;
            }
        }

        private void Start()
        {
            if (visualTransform != null)
            {
                initialScale = visualTransform.localScale;
            }
            if (doorRenderer != null)
            {
                initialRendererColor = doorRenderer.color;
            }
            hasInitialized = true;
        }

        private void OnDisable()
        {
            if (stateProvider != null)
            {
                stateProvider.OnDoorStateChanged -= HandleDoorStateChanged;
            }

            StopAllVisualCoroutines();
            ResetVisualState();
        }

        private void HandleDoorStateChanged(bool isOpen)
        {
            if (lastState == isOpen && hasInitialized)
            {
                return;
            }

            lastState = isOpen;

            // Jika dipanggil saat inisialisasi Start() level, jangan picu ledakan partikel / camera shake
            if (!hasInitialized || !Application.isPlaying)
            {
                return;
            }

            if (isOpen)
            {
                PlayOpenEffects();
            }
            else
            {
                PlayCloseEffects();
            }
        }

        /// <summary>
        /// Menjalankan seluruh feedback juice saat pintu terbuka.
        /// </summary>
        public void PlayOpenEffects()
        {
            // 1. Squash & Stretch Pop Animasi
            if (enablePopAnimation && gameObject.activeInHierarchy)
            {
                if (activePopRoutine != null) StopCoroutine(activePopRoutine);
                activePopRoutine = StartCoroutine(AnimateOpenPop());
            }

            // 2. Kilatan Energi (Hit Flash)
            if (enableFlash && doorRenderer != null && gameObject.activeInHierarchy)
            {
                if (activeFlashRoutine != null) StopCoroutine(activeFlashRoutine);
                activeFlashRoutine = StartCoroutine(AnimateFlash(flashColor));
            }

            // 3. Letupan Spark Cel-Shaded di Terminal Atas & Bawah (#FDF1FF)
            if (enableTerminalSparks)
            {
                SpawnTerminalSparks();
            }

            // 4. Kepulan Asap Steam Cel-Shaded Menyembur ke Kiri & Kanan Engsel
            if (enableSteamPuff)
            {
                SpawnTerminalSteamPuffs();
            }

            // 5. Subtle Camera Shake
            if (enableCameraShake)
            {
                TriggerCameraShake(openShakeAmplitude, openShakeDuration);
            }
        }

        /// <summary>
        /// Menjalankan feedback juice saat pintu tertutup kembali.
        /// </summary>
        public void PlayCloseEffects()
        {
            if (enablePopAnimation && gameObject.activeInHierarchy)
            {
                if (activePopRoutine != null) StopCoroutine(activePopRoutine);
                activePopRoutine = StartCoroutine(AnimateClosePop());
            }

            if (enableCameraShake)
            {
                TriggerCameraShake(openShakeAmplitude * 0.6f, openShakeDuration * 0.8f);
            }
        }

        private static readonly AnimationCurve SharedSparkSizeCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
        private static readonly ParticleSystem.Burst[] SharedTenBurst = { new ParticleSystem.Burst(0f, 10) };
        private static readonly ParticleSystem.Burst[] SharedSixBurst = { new ParticleSystem.Burst(0f, 6) };
        private static readonly AnimationCurve SharedPuffCurve = new AnimationCurve(
            new Keyframe(0f, 0.35f),
            new Keyframe(0.20f, 1.0f),
            new Keyframe(0.75f, 0.85f),
            new Keyframe(1f, 0f));

        private IEnumerator AnimateOpenPop()
        {
            if (visualTransform == null) yield break;

            // Fase 1: Anticipation / Tension shudder (0.05s)
            float elapsed = 0f;
            Vector3 targetAnticipation = Vector3.Scale(initialScale, anticipationScale);

            while (elapsed < anticipationDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / anticipationDuration);
                visualTransform.localScale = Vector3.Lerp(initialScale, targetAnticipation, t);
                yield return null;
            }

            // Fase 2: Elastic Pop & Settle (openPopDuration)
            elapsed = 0f;
            Vector3 targetOvershoot = Vector3.Scale(initialScale, overshootScale);

            while (elapsed < openPopDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / openPopDuration);

                // Damped sine wave bounce
                float decay = 1f - t;
                float oscillation = Mathf.Sin(t * Mathf.PI * 3f) * decay;
                float scaleFactor = 1f + (0.12f * oscillation);

                visualTransform.localScale = initialScale * scaleFactor;
                yield return null;
            }

            visualTransform.localScale = initialScale;
            activePopRoutine = null;
        }

        private IEnumerator AnimateClosePop()
        {
            if (visualTransform == null) yield break;

            float duration = 0.16f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float decay = 1f - t;
                float oscillation = Mathf.Sin(t * Mathf.PI * 2.5f) * decay;
                float scaleFactor = 1f + (0.08f * oscillation);

                visualTransform.localScale = initialScale * scaleFactor;
                yield return null;
            }

            visualTransform.localScale = initialScale;
            activePopRoutine = null;
        }

        private IEnumerator AnimateFlash(Color targetFlashColor)
        {
            if (doorRenderer == null) yield break;

            Color baseColor = initialRendererColor;
            float elapsed = 0f;

            // Flash in
            doorRenderer.color = targetFlashColor;

            while (elapsed < flashDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / flashDuration);
                doorRenderer.color = Color.Lerp(targetFlashColor, baseColor, t);
                yield return null;
            }

            doorRenderer.color = baseColor;
            activeFlashRoutine = null;
        }

        private readonly GameObject[] pooledBurstRoots = new GameObject[2];
        private readonly ParticleSystem[][] pooledBurstSystems = new ParticleSystem[2][];
        private readonly GameObject[] pooledSteamRoots = new GameObject[2];
        private readonly ParticleSystem[][] pooledSteamSystems = new ParticleSystem[2][];

        private void SpawnTerminalSparks()
        {
            Bounds bounds = (doorRenderer != null) ? doorRenderer.bounds : new Bounds(transform.position, Vector3.one);

            // Engsel atas dan engsel bawah gerbang
            Vector3 topPos = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
            Vector3 bottomPos = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

            SpawnBurstAtPoint(0, topPos, sparkCoreColor);
            SpawnBurstAtPoint(1, bottomPos, sparkCoreColor);
        }

        private void SpawnTerminalSteamPuffs()
        {
            Bounds bounds = (doorRenderer != null) ? doorRenderer.bounds : new Bounds(transform.position, Vector3.one);

            Vector3 topPos = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
            Vector3 bottomPos = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

            SpawnSteamPuffAtTerminal(0, topPos);
            SpawnSteamPuffAtTerminal(1, bottomPos);
        }

        private void SpawnBurstAtPoint(int slotIndex, Vector3 pos, Color coreColor)
        {
            if (pooledBurstRoots[slotIndex] == null)
            {
                pooledBurstRoots[slotIndex] = CreateBurstRoot(coreColor, out pooledBurstSystems[slotIndex]);
            }

            pooledBurstRoots[slotIndex].transform.position = pos;
            ParticleSystem[] systems = pooledBurstSystems[slotIndex];
            var coreMain = systems[1].main;
            coreMain.startColor = coreColor;

            for (int i = 0; i < systems.Length; i++)
            {
                systems[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                systems[i].Play();
            }
        }

        private GameObject CreateBurstRoot(Color coreColor, out ParticleSystem[] systems)
        {
            GameObject burstObj = new GameObject("DoorTerminalBurst");
            burstObj.transform.SetParent(transform, false);

            Color celOutlineColor = new Color32(20, 10, 52, 255);
            int baseOrder = (doorRenderer != null ? doorRenderer.sortingOrder : 0) + sparkSortingOrderOffset;
            string sLayer = string.IsNullOrEmpty(sortingLayerName) ? "Default" : sortingLayerName;

            // 1. Lapisan Outline Cel-Shaded Gelap (#140A34)
            GameObject outlineObj = new GameObject("OutlineSparks");
            outlineObj.transform.SetParent(burstObj.transform, false);
            ParticleSystem outlinePs = outlineObj.AddComponent<ParticleSystem>();
            ParticleSystemRenderer outlinePsr = outlineObj.GetComponent<ParticleSystemRenderer>();
            outlinePsr.sortingLayerName = sLayer;
            outlinePsr.sortingOrder = baseOrder;
            if (sparkParticleMaterial != null) outlinePsr.sharedMaterial = sparkParticleMaterial;

            var outlineMain = outlinePs.main;
            outlineMain.startColor = celOutlineColor;
            outlineMain.startSpeed = new ParticleSystem.MinMaxCurve(2.8f, 5.2f);
            outlineMain.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.28f);
            outlineMain.startLifetime = new ParticleSystem.MinMaxCurve(0.20f, 0.32f);
            outlineMain.loop = false;
            outlineMain.playOnAwake = false;

            var outlineEmission = outlinePs.emission;
            outlineEmission.rateOverTime = 0;
            outlineEmission.SetBursts(SharedTenBurst);

            var outlineShape = outlinePs.shape;
            outlineShape.shapeType = ParticleSystemShapeType.Circle;
            outlineShape.radius = 0.08f;

            var outlineSol = outlinePs.sizeOverLifetime;
            outlineSol.enabled = true;
            outlineSol.size = new ParticleSystem.MinMaxCurve(1f, SharedSparkSizeCurve);

            // 2. Lapisan Inti Berwarna Pad Solid (#FDF1FF)
            GameObject coreObj = new GameObject("CoreSparks");
            coreObj.transform.SetParent(burstObj.transform, false);
            ParticleSystem corePs = coreObj.AddComponent<ParticleSystem>();
            ParticleSystemRenderer corePsr = coreObj.GetComponent<ParticleSystemRenderer>();
            corePsr.sortingLayerName = sLayer;
            corePsr.sortingOrder = baseOrder + 1;
            if (sparkParticleMaterial != null) corePsr.sharedMaterial = sparkParticleMaterial;

            var coreMain = corePs.main;
            coreMain.startColor = coreColor;
            coreMain.startSpeed = new ParticleSystem.MinMaxCurve(3.2f, 5.8f);
            coreMain.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.20f);
            coreMain.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.30f);
            coreMain.loop = false;
            coreMain.playOnAwake = false;

            var coreEmission = corePs.emission;
            coreEmission.rateOverTime = 0;
            coreEmission.SetBursts(SharedTenBurst);

            var coreShape = corePs.shape;
            coreShape.shapeType = ParticleSystemShapeType.Circle;
            coreShape.radius = 0.08f;

            var coreSol = corePs.sizeOverLifetime;
            coreSol.enabled = true;
            coreSol.size = new ParticleSystem.MinMaxCurve(1f, SharedSparkSizeCurve);

            // 3. Lapisan Kilau Putih Spekular (Highlight Spark)
            GameObject whiteObj = new GameObject("WhiteSparks");
            whiteObj.transform.SetParent(burstObj.transform, false);
            ParticleSystem whitePs = whiteObj.AddComponent<ParticleSystem>();
            ParticleSystemRenderer whitePsr = whiteObj.GetComponent<ParticleSystemRenderer>();
            whitePsr.sortingLayerName = sLayer;
            whitePsr.sortingOrder = baseOrder + 2;
            if (sparkParticleMaterial != null) whitePsr.sharedMaterial = sparkParticleMaterial;

            var whiteMain = whitePs.main;
            whiteMain.startColor = Color.white;
            whiteMain.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.4f);
            whiteMain.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.14f);
            whiteMain.startLifetime = new ParticleSystem.MinMaxCurve(0.14f, 0.24f);
            whiteMain.loop = false;
            whiteMain.playOnAwake = false;

            var whiteEmission = whitePs.emission;
            whiteEmission.rateOverTime = 0;
            whiteEmission.SetBursts(SharedSixBurst);

            var whiteShape = whitePs.shape;
            whiteShape.shapeType = ParticleSystemShapeType.Circle;
            whiteShape.radius = 0.05f;

            var whiteSol = whitePs.sizeOverLifetime;
            whiteSol.enabled = true;
            whiteSol.size = new ParticleSystem.MinMaxCurve(1f, SharedSparkSizeCurve);

            systems = new ParticleSystem[] { outlinePs, corePs, whitePs };
            return burstObj;
        }

        private void SpawnSteamPuffAtTerminal(int slotIndex, Vector3 pos)
        {
            if (pooledSteamRoots[slotIndex] == null)
            {
                pooledSteamRoots[slotIndex] = CreateSteamRoot(out pooledSteamSystems[slotIndex]);
            }

            pooledSteamRoots[slotIndex].transform.position = pos;
            ParticleSystem[] systems = pooledSteamSystems[slotIndex];
            for (int i = 0; i < systems.Length; i++)
            {
                systems[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                systems[i].Play();
            }
        }

        private GameObject CreateSteamRoot(out ParticleSystem[] systems)
        {
            GameObject steamObj = new GameObject("DoorTerminalSteam");
            steamObj.transform.SetParent(transform, false);

            Color celOutlineColor = new Color32(20, 10, 52, 255);
            int baseOrder = (doorRenderer != null ? doorRenderer.sortingOrder : 0) + steamSortingOrderOffset;
            string sLayer = string.IsNullOrEmpty(sortingLayerName) ? "Default" : sortingLayerName;
            Material mat = steamParticleMaterial ?? sparkParticleMaterial;

            // Semburan ke kiri (-X) dan kanan (+X)
            CreateSteamVentPair(steamObj.transform, Vector3.left, celOutlineColor, steamColor, baseOrder, sLayer, mat, SharedPuffCurve, out ParticleSystem leftOut, out ParticleSystem leftCore);
            CreateSteamVentPair(steamObj.transform, Vector3.right, celOutlineColor, steamColor, baseOrder, sLayer, mat, SharedPuffCurve, out ParticleSystem rightOut, out ParticleSystem rightCore);

            systems = new ParticleSystem[] { leftOut, leftCore, rightOut, rightCore };
            return steamObj;
        }

        private void CreateSteamVentPair(Transform parent, Vector3 direction, Color outlineCol, Color coreCol, int baseOrder, string sLayer, Material mat, AnimationCurve puffCurve, out ParticleSystem outPs, out ParticleSystem corePs)
        {
            GameObject ventRoot = new GameObject(direction.x < 0 ? "SteamVent_Left" : "SteamVent_Right");
            ventRoot.transform.SetParent(parent, false);

            float angleZ = direction.x < 0 ? 180f : 0f;
            ventRoot.transform.localRotation = Quaternion.Euler(0f, 0f, angleZ);

            // 1. Outline Steam Puff (#140A34)
            GameObject outlinePuff = new GameObject("SteamOutline");
            outlinePuff.transform.SetParent(ventRoot.transform, false);
            outPs = outlinePuff.AddComponent<ParticleSystem>();
            ParticleSystemRenderer outPsr = outlinePuff.GetComponent<ParticleSystemRenderer>();
            outPsr.sortingLayerName = sLayer;
            outPsr.sortingOrder = baseOrder;
            if (mat != null) outPsr.sharedMaterial = mat;

            var outMain = outPs.main;
            outMain.startColor = outlineCol;
            outMain.startSpeed = new ParticleSystem.MinMaxCurve(2.4f, 4.2f);
            outMain.startSize = new ParticleSystem.MinMaxCurve(0.24f, 0.38f);
            outMain.startLifetime = new ParticleSystem.MinMaxCurve(0.26f, 0.38f);
            outMain.loop = false;
            outMain.playOnAwake = false;

            var outEmission = outPs.emission;
            outEmission.rateOverTime = 0;
            outEmission.SetBursts(SharedSixBurst);

            var outShape = outPs.shape;
            outShape.shapeType = ParticleSystemShapeType.Cone;
            outShape.angle = 22f;
            outShape.radius = 0.04f;

            var outLimit = outPs.limitVelocityOverLifetime;
            outLimit.enabled = true;
            outLimit.dampen = 0.65f;
            outLimit.limit = 0.6f;

            var outSol = outPs.sizeOverLifetime;
            outSol.enabled = true;
            outSol.size = new ParticleSystem.MinMaxCurve(1f, puffCurve);

            // 2. Core Steam Puff (#FDF1FF)
            GameObject corePuff = new GameObject("SteamCore");
            corePuff.transform.SetParent(ventRoot.transform, false);
            corePs = corePuff.AddComponent<ParticleSystem>();
            ParticleSystemRenderer corePsr = corePuff.GetComponent<ParticleSystemRenderer>();
            corePsr.sortingLayerName = sLayer;
            corePsr.sortingOrder = baseOrder + 1;
            if (mat != null) corePsr.sharedMaterial = mat;

            var coreMain = corePs.main;
            coreMain.startColor = coreCol;
            coreMain.startSpeed = new ParticleSystem.MinMaxCurve(2.4f, 4.2f);
            coreMain.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.26f);
            coreMain.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.36f);
            coreMain.loop = false;
            coreMain.playOnAwake = false;

            var coreEmission = corePs.emission;
            coreEmission.rateOverTime = 0;
            coreEmission.SetBursts(SharedSixBurst);

            var coreShape = corePs.shape;
            coreShape.shapeType = ParticleSystemShapeType.Cone;
            coreShape.angle = 22f;
            coreShape.radius = 0.04f;

            var coreLimit = corePs.limitVelocityOverLifetime;
            coreLimit.enabled = true;
            coreLimit.dampen = 0.65f;
            coreLimit.limit = 0.6f;

            var coreSol = corePs.sizeOverLifetime;
            coreSol.enabled = true;
            coreSol.size = new ParticleSystem.MinMaxCurve(1f, puffCurve);
        }

        private void TriggerCameraShake(float amplitude, float duration)
        {
            if (SimpleCameraShake.Instance != null)
            {
                SimpleCameraShake.Instance.TriggerShake(amplitude, duration);
            }
        }

        private void StopAllVisualCoroutines()
        {
            if (activePopRoutine != null)
            {
                StopCoroutine(activePopRoutine);
                activePopRoutine = null;
            }

            if (activeFlashRoutine != null)
            {
                StopCoroutine(activeFlashRoutine);
                activeFlashRoutine = null;
            }
        }

        private void ResetVisualState()
        {
            if (visualTransform != null)
            {
                visualTransform.localScale = initialScale;
            }

            if (doorRenderer != null)
            {
                doorRenderer.color = initialRendererColor;
            }
        }
    }
}
