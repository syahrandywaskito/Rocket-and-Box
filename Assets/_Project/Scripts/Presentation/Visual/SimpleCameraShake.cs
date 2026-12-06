using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectRocket.Presentation
{
    /// <summary>
    /// Screen shake controller yang mengguncang Camera dan seluruh panel layar UI secara serempak.
    /// Bekerja optimal pada Canvas ScreenSpaceCamera dengan langsung menggeser RectTransform layar aktif.
    /// </summary>
    [DisallowMultipleComponent]
    public class SimpleCameraShake : MonoBehaviour
    {
        public static SimpleCameraShake Instance { get; private set; }

        [Header("Target UI Container / Screens")]
        [Tooltip("RectTransform layar UI yang diguncang (misal MainMenuScreen). Jika kosong, akan otomatis mencari screen anak UICanvas.")]
        [SerializeField] private List<RectTransform> targetScreensToShake = new List<RectTransform>();

        [Header("Shake Tuning")]
        [Tooltip("Amplitudo hentakan kamera world.")]
        [SerializeField] private float defaultAmplitude = 0.85f;

        [Tooltip("Durasi hentakan dalam detik.")]
        [SerializeField] private float defaultDuration = 0.50f;

        [Tooltip("Simpangan rotasi kamera roll (derajat).")]
        [SerializeField] private float defaultRollDegrees = 3.2f;

        [Tooltip("Simpangan hentakan elemen UI dalam satuan pixel.")]
        [SerializeField] private float defaultUiPixelOffset = 70f;

        private Vector3 originalCameraPos;
        private Quaternion originalCameraRot;
        private readonly Dictionary<RectTransform, Vector2> originalScreenPositions = new Dictionary<RectTransform, Vector2>();
        private Coroutine shakeRoutine;
        private float shakeSeed;

        private void Awake()
        {
            RegisterInstance();
            originalCameraPos = transform.localPosition;
            originalCameraRot = transform.localRotation;
            CacheScreenPositions();
        }

        private void OnEnable()
        {
            RegisterInstance();
            CacheScreenPositions();
        }

        private void OnDisable()
        {
            ResetTransforms();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            originalScreenPositions.Clear();
        }

        private void RegisterInstance()
        {
            Instance = this;
        }

        private bool hasSearchedUiCanvas;

        public void CacheScreenPositions()
        {
            if (targetScreensToShake == null)
            {
                targetScreensToShake = new List<RectTransform>();
            }

            // Jika kosong, cari screen di bawah UICanvas sekali saja
            if (targetScreensToShake.Count == 0 && !hasSearchedUiCanvas)
            {
                hasSearchedUiCanvas = true;
                var canvasObj = GameObject.Find("UICanvas");
                if (canvasObj != null)
                {
                    foreach (Transform child in canvasObj.transform)
                    {
                        var rt = child.GetComponent<RectTransform>();
                        if (rt != null && !targetScreensToShake.Contains(rt))
                        {
                            targetScreensToShake.Add(rt);
                        }
                    }
                }
            }

            for (int i = 0; i < targetScreensToShake.Count; i++)
            {
                RectTransform rt = targetScreensToShake[i];
                if (rt != null && !originalScreenPositions.ContainsKey(rt))
                {
                    originalScreenPositions[rt] = rt.anchoredPosition;
                }
            }
        }

        public void TriggerShake(float amplitude = -1f, float duration = -1f)
        {
            float amp = amplitude > 0f ? amplitude : defaultAmplitude;
            float dur = duration > 0f ? duration : defaultDuration;

            if (shakeRoutine != null)
            {
                StopCoroutine(shakeRoutine);
            }
            shakeRoutine = StartCoroutine(ShakeCoroutine(amp, dur));
        }

        private IEnumerator ShakeCoroutine(float amplitude, float duration)
        {
            CacheScreenPositions();
            shakeSeed = Random.Range(10f, 100f);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float normalizedProgress = Mathf.Clamp01(elapsed / duration);
                // Trauma cubic/quadratic decay untuk hentakan tajam lalu mereda
                float trauma = (1f - normalizedProgress) * (1f - normalizedProgress);

                float timeSample = elapsed * 45f;
                float offsetX = (Mathf.PerlinNoise(shakeSeed, timeSample) * 2f - 1f) * amplitude * trauma;
                float offsetY = (Mathf.PerlinNoise(shakeSeed + 25.5f, timeSample) * 2f - 1f) * amplitude * trauma;
                float rollZ = Mathf.Sin(timeSample * 0.95f) * defaultRollDegrees * trauma;

                // Guncang Main Camera
                transform.localPosition = new Vector3(originalCameraPos.x + offsetX, originalCameraPos.y + offsetY, originalCameraPos.z);
                transform.localRotation = Quaternion.Euler(0f, 0f, rollZ);

                // Guncang UI Screens (dalam pixel coordinate)
                float currentUiOffset = defaultUiPixelOffset * trauma;
                float uiX = (Mathf.PerlinNoise(shakeSeed + 50f, timeSample) * 2f - 1f) * currentUiOffset;
                float uiY = (Mathf.PerlinNoise(shakeSeed + 75f, timeSample) * 2f - 1f) * currentUiOffset;

                for (int i = 0; i < targetScreensToShake.Count; i++)
                {
                    RectTransform rt = targetScreensToShake[i];
                    if (rt != null && rt.gameObject.activeInHierarchy && originalScreenPositions.TryGetValue(rt, out Vector2 basePos))
                    {
                        rt.anchoredPosition = basePos + new Vector2(uiX, uiY);
                    }
                }

                yield return null;
            }

            ResetTransforms();
            shakeRoutine = null;
        }

        private void ResetTransforms()
        {
            transform.localPosition = originalCameraPos;
            transform.localRotation = originalCameraRot;

            for (int i = 0; i < targetScreensToShake.Count; i++)
            {
                RectTransform rt = targetScreensToShake[i];
                if (rt != null && originalScreenPositions.TryGetValue(rt, out Vector2 basePos))
                {
                    rt.anchoredPosition = basePos;
                }
            }
        }
    }
}
