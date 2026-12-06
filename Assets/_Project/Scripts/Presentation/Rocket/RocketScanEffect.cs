using System.Collections;
using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Presentation
{
    /// <summary>
    /// Menjalankan efek shader scanning holografik vertikal dari bawah (thruster) ke atas (tip)
    /// saat roket berhasil mendarat secara sah di LandingZone (GameState.Won).
    /// </summary>
    [DisallowMultipleComponent]
    public class RocketScanEffect : MonoBehaviour
    {
        [Header("Event Channels")]
        [Tooltip("Channel pemantau status permainan untuk mendeteksi kondisi Won")]
        [SerializeField] private GameStateEventChannel gameStateChannel;

        [Header("Visual Renderers")]
        [Tooltip("SpriteRenderer badan roket utama")]
        [SerializeField] private SpriteRenderer bodyRenderer;

        [Tooltip("SpriteRenderer thruster kiri")]
        [SerializeField] private SpriteRenderer leftThrusterRenderer;

        [Tooltip("SpriteRenderer thruster kanan")]
        [SerializeField] private SpriteRenderer rightThrusterRenderer;

        [Header("Scan Tuning")]
        [Tooltip("Durasi sapuan garis scan dari bawah ke atas (detik)")]
        [SerializeField] private float scanDuration = 0.75f;

        [Tooltip("Durasi kilatan konfirmasi di akhir scan (detik)")]
        [SerializeField] private float completionFlashDuration = 0.15f;

        [Tooltip("Lebar garis pemindai (satuan dunia)")]
        [SerializeField] private float scanBeamWidth = 0.09f;

        [Tooltip("Warna laser pemindai (neon cyan / holo)")]
        [SerializeField] private Color scanBeamColor = new Color(0.2f, 0.95f, 1.0f, 1.0f);

        [Tooltip("Intensitas glow garis pemindai")]
        [SerializeField] private float scanGlowIntensity = 2.5f;

        private MaterialPropertyBlock propertyBlock;
        private Coroutine scanCoroutine;
        private bool isScanning;

        private static readonly int ScanActiveId = Shader.PropertyToID("_ScanActive");
        private static readonly int ScanProgressId = Shader.PropertyToID("_ScanProgress");
        private static readonly int ScanOriginYId = Shader.PropertyToID("_ScanOriginY");
        private static readonly int ScanHeightId = Shader.PropertyToID("_ScanHeight");
        private static readonly int ScanWidthId = Shader.PropertyToID("_ScanWidth");
        private static readonly int ScanColorId = Shader.PropertyToID("_ScanColor");
        private static readonly int ScanGlowId = Shader.PropertyToID("_ScanGlow");

        /// <summary>Status apakah proses scan sedang berjalan.</summary>
        public bool IsScanning => isScanning;

        private void Awake()
        {
            propertyBlock = new MaterialPropertyBlock();

            if (bodyRenderer == null)
            {
                bodyRenderer = GetComponent<SpriteRenderer>();
            }

            if (leftThrusterRenderer == null)
            {
                Transform t = transform.Find("ThrusterLeft");
                if (t != null) leftThrusterRenderer = t.GetComponent<SpriteRenderer>();
            }

            if (rightThrusterRenderer == null)
            {
                Transform t = transform.Find("ThrusterRight");
                if (t != null) rightThrusterRenderer = t.GetComponent<SpriteRenderer>();
            }

            ResetScanEffect();
        }

        private void OnEnable()
        {
            if (gameStateChannel != null)
            {
                gameStateChannel.OnEventRaised += HandleGameStateChanged;
            }
        }

        private void OnDisable()
        {
            if (gameStateChannel != null)
            {
                gameStateChannel.OnEventRaised -= HandleGameStateChanged;
            }

            StopScanRoutine();
            ResetScanEffect();
        }

        private void HandleGameStateChanged(GameState newState)
        {
            if (newState == GameState.Won)
            {
                StartScanRoutine();
            }
            else if (newState == GameState.Spawning || newState == GameState.Playing)
            {
                StopScanRoutine();
                ResetScanEffect();
            }
        }

        /// <summary>
        /// Memulai animasi pemindaian vertikal saat pendaratan berhasil.
        /// </summary>
        public void StartScanRoutine()
        {
            StopScanRoutine();
            if (isActiveAndEnabled)
            {
                scanCoroutine = StartCoroutine(ScanSweepRoutine());
            }
        }

        /// <summary>
        /// Menghentikan coroutine pemindaian jika sedang berjalan.
        /// </summary>
        public void StopScanRoutine()
        {
            if (scanCoroutine != null)
            {
                StopCoroutine(scanCoroutine);
                scanCoroutine = null;
            }
            isScanning = false;
        }

        private IEnumerator ScanSweepRoutine()
        {
            isScanning = true;

            // Hitung batas terendah (kaki thruster) dan tertinggi (ujung nose cone / tip)
            float minY = transform.position.y - 0.7f;
            float maxY = transform.position.y + 0.6f;

            if (leftThrusterRenderer != null && rightThrusterRenderer != null)
            {
                minY = Mathf.Min(leftThrusterRenderer.bounds.min.y, rightThrusterRenderer.bounds.min.y) - 0.05f;
            }
            else if (bodyRenderer != null)
            {
                minY = bodyRenderer.bounds.min.y - 0.1f;
            }

            if (bodyRenderer != null)
            {
                maxY = bodyRenderer.bounds.max.y + 0.08f;
            }

            Transform tipTransform = transform.Find("Tip");
            if (tipTransform != null)
            {
                Collider2D tipCol = tipTransform.GetComponent<Collider2D>();
                if (tipCol != null)
                {
                    maxY = Mathf.Max(maxY, tipCol.bounds.max.y + 0.05f);
                }
            }

            float scanHeight = Mathf.Max(0.2f, maxY - minY);

            if (propertyBlock == null)
            {
                propertyBlock = new MaterialPropertyBlock();
            }

            propertyBlock.SetFloat(ScanActiveId, 1f);
            propertyBlock.SetFloat(ScanOriginYId, minY);
            propertyBlock.SetFloat(ScanHeightId, scanHeight);
            propertyBlock.SetFloat(ScanWidthId, scanBeamWidth);
            propertyBlock.SetColor(ScanColorId, scanBeamColor);
            propertyBlock.SetFloat(ScanGlowId, scanGlowIntensity);
            propertyBlock.SetFloat(ScanProgressId, 0f);
            ApplyPropertyBlock();

            // Sapuan garis laser dari bawah ke atas
            float elapsed = 0f;
            while (elapsed < scanDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / scanDuration);
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                propertyBlock.SetFloat(ScanProgressId, smoothT);
                ApplyPropertyBlock();

                yield return null;
            }

            // Kilatan lembut di akhir pemindaian
            propertyBlock.SetFloat(ScanProgressId, 1f);
            ApplyPropertyBlock();

            if (completionFlashDuration > 0f)
            {
                float flashElapsed = 0f;
                while (flashElapsed < completionFlashDuration)
                {
                    flashElapsed += Time.deltaTime;
                    yield return null;
                }
            }

            // Redupkan dan matikan efek scan
            ResetScanEffect();
            isScanning = false;
        }

        private void ResetScanEffect()
        {
            if (propertyBlock == null)
            {
                propertyBlock = new MaterialPropertyBlock();
            }

            propertyBlock.SetFloat(ScanActiveId, 0f);
            propertyBlock.SetFloat(ScanProgressId, 0f);
            ApplyPropertyBlock();
        }

        private void ApplyPropertyBlock()
        {
            if (bodyRenderer != null)
            {
                bodyRenderer.SetPropertyBlock(propertyBlock);
            }

            if (leftThrusterRenderer != null)
            {
                leftThrusterRenderer.SetPropertyBlock(propertyBlock);
            }

            if (rightThrusterRenderer != null)
            {
                rightThrusterRenderer.SetPropertyBlock(propertyBlock);
            }
        }
    }
}