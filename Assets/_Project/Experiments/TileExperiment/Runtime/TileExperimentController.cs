using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

namespace Rocket.Experiments
{
    /// <summary>
    /// Pengendali interaksi runtime untuk eksperimen perbandingan tile 32 px vs 64 px dengan Smooth Pixel Shader.
    /// Mengelola pergantian ruangan, toggle shader keyword, kelembutan tepi, filter tekstur, zoom kamera, dan putaran roket.
    /// </summary>
    public class TileExperimentController : MonoBehaviour
    {
        [Header("Rooms")]

        [Tooltip("Wadah ruangan uji tile ukuran 16 piksel.")]
        [SerializeField] private GameObject room16;

        [Tooltip("Wadah ruangan uji tile ukuran 32 piksel.")]
        [SerializeField] private GameObject room32;

        [Tooltip("Wadah ruangan uji tile ukuran 64 piksel.")]
        [SerializeField] private GameObject room64;

        [Header("Camera")]

        [Tooltip("Kamera utama ortografis eksperimen.")]
        [SerializeField] private Camera experimentCamera;

        [Header("Props")]

        [Tooltip("Transform roket di Room 16 untuk demonstrasi putaran.")]
        [SerializeField] private Transform rocket16Transform;

        [Tooltip("Transform roket di Room 32 untuk demonstrasi putaran.")]
        [SerializeField] private Transform rocket32Transform;

        [Tooltip("Transform roket di Room 64 untuk demonstrasi putaran.")]
        [SerializeField] private Transform rocket64Transform;

        [Header("Materials")]

        [Tooltip("Material yang menggunakan shader SmoothPixelSprite.")]
        [SerializeField] private Material smoothPixelMaterial;

        [Tooltip("Material kontrol yang menggunakan shader 2D standar tanpa efek smooth.")]
        [SerializeField] private Material controlMaterial;

        [Header("Renderers to Toggle Material")]

        [Tooltip("Seluruh renderer yang dapat diganti materialnya antara Smooth dan Control.")]
        [SerializeField] private List<Renderer> targetRenderers = new List<Renderer>();

        [Header("Textures for Filter Mode")]

        [Tooltip("Daftar tekstur eksperimen untuk uji perbandingan filter Point vs Bilinear.")]
        [SerializeField] private List<Texture2D> experimentTextures = new List<Texture2D>();

        public enum RoomVariant
        {
            Room16 = 16,
            Room32 = 32,
            Room64 = 64
        }

        private const string SmoothPixelKeyword = "_SMOOTH_PIXEL";
        private const string SmoothPixelFloatProp = "_SmoothPixel";
        private const string EdgeSoftnessFloatProp = "_EdgeSoftness";

        private const float DefaultOrthoSize = 9.0f;
        private const float ZoomOrthoSize = 4.5f;
        private const float RotationSpeedDegreesPerSec = 30.0f;

        private RoomVariant activeRoom = RoomVariant.Room16;
        private bool isSmoothPixelEnabled = true;
        private float edgeSoftness = 1.0f;
        private bool isBilinearFilter = true;
        private bool isUsingSmoothMaterial = true;
        private bool isRotatingRocket;
        private bool isZoomed;

        // FPS calculation variables (cached to prevent allocation)
        private float fpsAccumulator;
        private int fpsFrameCount;
        private float fpsTimeLeft = 0.5f;
        private float currentFps;

        // UI string caching
        private string cachedStatusText = string.Empty;
        private bool isStatusDirty = true;
        private GUIStyle boxStyle;
        private GUIStyle labelStyle;
        private int lastScreenWidth;
        private int lastScreenHeight;

        private void Start()
        {
            ApplyRoomState();
            ApplySmoothPixelState();
            ApplyEdgeSoftness();
            ApplyTextureFilter();
            ApplyMaterialState();
            ApplyZoomState();
            isStatusDirty = true;
        }

        private void Update()
        {
            HandleInput();
            HandleRocketRotation();
            UpdateFps();

            if (Screen.width != lastScreenWidth || Screen.height != lastScreenHeight)
            {
                lastScreenWidth = Screen.width;
                lastScreenHeight = Screen.height;
                isStatusDirty = true;
            }

            if (isStatusDirty)
            {
                RebuildStatusText();
            }
        }

        /// <summary>
        /// Membaca masukan tombol dari keyboard untuk mengontrol parameter eksperimen.
        /// </summary>
        private void HandleInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            // 1 / 2 / 3: Toggle Room 16 / Room 32 / Room 64
            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
            {
                activeRoom = RoomVariant.Room16;
                ApplyRoomState();
                isStatusDirty = true;
            }
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
            {
                activeRoom = RoomVariant.Room32;
                ApplyRoomState();
                isStatusDirty = true;
            }
            else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
            {
                activeRoom = RoomVariant.Room64;
                ApplyRoomState();
                isStatusDirty = true;
            }

            // S: Toggle Smooth Pixel
            if (keyboard.sKey.wasPressedThisFrame)
            {
                isSmoothPixelEnabled = !isSmoothPixelEnabled;
                ApplySmoothPixelState();
                isStatusDirty = true;
            }

            // [ / ]: Kurangi / tambah Edge Softness sebesar 0.25
            if (keyboard.leftBracketKey.wasPressedThisFrame)
            {
                edgeSoftness = Mathf.Clamp(edgeSoftness - 0.25f, 0.25f, 4.0f);
                ApplyEdgeSoftness();
                isStatusDirty = true;
            }
            else if (keyboard.rightBracketKey.wasPressedThisFrame)
            {
                edgeSoftness = Mathf.Clamp(edgeSoftness + 0.25f, 0.25f, 4.0f);
                ApplyEdgeSoftness();
                isStatusDirty = true;
            }

            // P: Toggle Filter Mode: Point <-> Bilinear
            if (keyboard.pKey.wasPressedThisFrame)
            {
                isBilinearFilter = !isBilinearFilter;
                ApplyTextureFilter();
                isStatusDirty = true;
            }

            // C: Toggle Material: SmoothPixel <-> Control
            if (keyboard.cKey.wasPressedThisFrame)
            {
                isUsingSmoothMaterial = !isUsingSmoothMaterial;
                ApplyMaterialState();
                isStatusDirty = true;
            }

            // R: Toggle Rocket Rotation
            if (keyboard.rKey.wasPressedThisFrame)
            {
                isRotatingRocket = !isRotatingRocket;
                isStatusDirty = true;
            }

            // Z: Zoom Camera Orthographic Size 9 <-> 4.5
            if (keyboard.zKey.wasPressedThisFrame)
            {
                isZoomed = !isZoomed;
                ApplyZoomState();
                isStatusDirty = true;
            }
        }

        /// <summary>
        /// Menerapkan status aktif ruangan antara Room 16, Room 32, dan Room 64.
        /// </summary>
        private void ApplyRoomState()
        {
            if (room16 != null)
            {
                room16.SetActive(activeRoom == RoomVariant.Room16);
            }

            if (room32 != null)
            {
                room32.SetActive(activeRoom == RoomVariant.Room32);
            }

            if (room64 != null)
            {
                room64.SetActive(activeRoom == RoomVariant.Room64);
            }
        }

        /// <summary>
        /// Menerapkan status keyword dan property shader Smooth Pixel pada material.
        /// </summary>
        private void ApplySmoothPixelState()
        {
            if (smoothPixelMaterial == null)
            {
                return;
            }

            if (isSmoothPixelEnabled)
            {
                smoothPixelMaterial.EnableKeyword(SmoothPixelKeyword);
                smoothPixelMaterial.SetFloat(SmoothPixelFloatProp, 1.0f);
            }
            else
            {
                smoothPixelMaterial.DisableKeyword(SmoothPixelKeyword);
                smoothPixelMaterial.SetFloat(SmoothPixelFloatProp, 0.0f);
            }
        }

        /// <summary>
        /// Menerapkan nilai kelembutan tepi shader _EdgeSoftness.
        /// </summary>
        private void ApplyEdgeSoftness()
        {
            if (smoothPixelMaterial != null)
            {
                smoothPixelMaterial.SetFloat(EdgeSoftnessFloatProp, edgeSoftness);
            }
        }

        /// <summary>
        /// Mengubah filter mode pada tekstur eksperimen antara Bilinear dan Point.
        /// </summary>
        private void ApplyTextureFilter()
        {
            FilterMode targetFilter = isBilinearFilter ? FilterMode.Bilinear : FilterMode.Point;
            for (int i = 0; i < experimentTextures.Count; i++)
            {
                if (experimentTextures[i] != null)
                {
                    experimentTextures[i].filterMode = targetFilter;
                }
            }
        }

        /// <summary>
        /// Mengganti material pada seluruh target renderer antara M_SmoothPixel dan M_Control.
        /// </summary>
        private void ApplyMaterialState()
        {
            Material targetMat = isUsingSmoothMaterial ? smoothPixelMaterial : controlMaterial;
            if (targetMat == null)
            {
                return;
            }

            for (int i = 0; i < targetRenderers.Count; i++)
            {
                if (targetRenderers[i] != null)
                {
                    targetRenderers[i].sharedMaterial = targetMat;
                }
            }
        }

        /// <summary>
        /// Mengatur ukuran ortografis kamera sesuai status zoom.
        /// </summary>
        private void ApplyZoomState()
        {
            if (experimentCamera != null)
            {
                experimentCamera.orthographicSize = isZoomed ? ZoomOrthoSize : DefaultOrthoSize;
            }
        }

        /// <summary>
        /// Memutar sprite roket jika mode rotasi aktif.
        /// </summary>
        private void HandleRocketRotation()
        {
            if (!isRotatingRocket)
            {
                return;
            }

            float deltaAngle = RotationSpeedDegreesPerSec * Time.deltaTime;
            Transform targetRocket = activeRoom switch
            {
                RoomVariant.Room16 => rocket16Transform,
                RoomVariant.Room32 => rocket32Transform,
                RoomVariant.Room64 => rocket64Transform,
                _ => null
            };

            if (targetRocket != null)
            {
                targetRocket.Rotate(0f, 0f, deltaAngle);
            }
        }

        /// <summary>
        /// Menghitung FPS yang dihaluskan setiap 0.5 detik tanpa alokasi.
        /// </summary>
        private void UpdateFps()
        {
            fpsTimeLeft -= Time.unscaledDeltaTime;
            fpsAccumulator += Time.unscaledDeltaTime;
            fpsFrameCount++;

            if (fpsTimeLeft <= 0.0f)
            {
                currentFps = fpsAccumulator > 0.0f ? fpsFrameCount / fpsAccumulator : 0.0f;
                fpsTimeLeft = 0.5f;
                fpsAccumulator = 0.0f;
                fpsFrameCount = 0;
                isStatusDirty = true;
            }
        }

        /// <summary>
        /// Memperbarui cache string status tampilan hanya saat terjadi perubahan.
        /// </summary>
        private void RebuildStatusText()
        {
            isStatusDirty = false;
            string roomName = activeRoom switch
            {
                RoomVariant.Room16 => "Room_16 (16 px)",
                RoomVariant.Room32 => "Room_32 (32 px)",
                RoomVariant.Room64 => "Room_64 (64 px)",
                _ => "Unknown"
            };

            cachedStatusText = string.Format(
                "=== PIXEL TILE EXPERIMENT ===\n" +
                "Ruangan        : {0}\n" +
                "Smooth Shader  : {1}\n" +
                "Edge Softness  : {2:F2} (tekan [ atau ])\n" +
                "Texture Filter : {3} (tekan P)\n" +
                "Material       : {4} (tekan C)\n" +
                "Putar Roket    : {5} (tekan R)\n" +
                "Zoom Kamera    : {6} (tekan Z)\n" +
                "Resolusi Layar : {7} x {8}\n" +
                "FPS            : {9:F1}\n" +
                "------------------------------------\n" +
                "Pintasan: [1/2/3] Ganti Ruangan | [S] Toggle Smooth\n" +
                "          [P] Filter | [C] Material | [R] Rotasi | [Z] Zoom",
                roomName,
                isSmoothPixelEnabled ? "AKTIF" : "NONAKTIF",
                edgeSoftness,
                isBilinearFilter ? "Bilinear" : "Point",
                isUsingSmoothMaterial ? "M_SmoothPixel" : "M_Control",
                isRotatingRocket ? "AKTIF (30 deg/s)" : "BERHENTI",
                isZoomed ? "4.5 (Zoom 2x)" : "9.0 (Normal)",
                Screen.width,
                Screen.height,
                currentFps
            );
        }

        private void OnGUI()
        {
            if (boxStyle == null)
            {
                boxStyle = new GUIStyle(GUI.skin.box);
                Texture2D bgTex = new Texture2D(1, 1);
                bgTex.SetPixel(0, 0, new Color(0.08f, 0.09f, 0.12f, 0.85f));
                bgTex.Apply();
                boxStyle.normal.background = bgTex;
            }

            if (labelStyle == null)
            {
                labelStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    normal = { textColor = new Color(0.92f, 0.94f, 0.98f, 1f) }
                };
            }

            GUILayout.BeginArea(new Rect(16, 16, 420, 260), boxStyle);
            GUILayout.Space(6);
            GUILayout.Label(cachedStatusText, labelStyle);
            GUILayout.EndArea();
        }
    }
}
