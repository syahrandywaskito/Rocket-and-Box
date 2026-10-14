using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Menampilkan tiga tombol kontrol sentuh di layar (Thrust kiri-bawah, Belok Kiri & Belok Kanan kanan-bawah)
    /// dan menyiarkan sinyal input jika ControlScheme bernilai Touch (PRD 9.1).
    /// </summary>
    public class TouchButtonsUI : MonoBehaviour
    {
        [Header("Event Channels")]

        /// <summary>Event channel untuk menyiarkan status masukan tombol sentuh ke InputReader.</summary>
        [SerializeField] private RocketControlInputEventChannel onTouchInputChangedChannel;

        /// <summary>Event channel untuk mendengarkan skema kontrol yang aktif.</summary>
        [SerializeField] private ControlSchemeEventChannel onControlSchemeChangedChannel;

        [Header("Touch Buttons")]

        [SerializeField] private VirtualTouchButton thrustButton;
        [SerializeField] private VirtualTouchButton turnLeftButton;
        [SerializeField] private VirtualTouchButton turnRightButton;

        [Header("Safe Area Container")]

        [SerializeField] private RectTransform safeAreaRect;

        private ControlScheme currentScheme = ControlScheme.Keyboard;
        private Rect lastSafeArea;

        private void Awake()
        {
            ApplySafeArea();
            UpdateVisibility();
        }

        private void OnEnable()
        {
            if (onControlSchemeChangedChannel != null)
            {
                onControlSchemeChangedChannel.OnEventRaised += HandleControlSchemeChanged;
            }

            if (thrustButton != null) thrustButton.OnPressedStateChanged += HandleButtonStateChanged;
            if (turnLeftButton != null) turnLeftButton.OnPressedStateChanged += HandleButtonStateChanged;
            if (turnRightButton != null) turnRightButton.OnPressedStateChanged += HandleButtonStateChanged;

            ApplySafeArea();
        }

        private void OnDisable()
        {
            if (onControlSchemeChangedChannel != null)
            {
                onControlSchemeChangedChannel.OnEventRaised -= HandleControlSchemeChanged;
            }

            if (thrustButton != null) thrustButton.OnPressedStateChanged -= HandleButtonStateChanged;
            if (turnLeftButton != null) turnLeftButton.OnPressedStateChanged -= HandleButtonStateChanged;
            if (turnRightButton != null) turnRightButton.OnPressedStateChanged -= HandleButtonStateChanged;

            // Pastikan jika tombol dinonaktifkan, input dilepas
            BroadcastCurrentInput(new RocketControlInput(false, false, false));
        }

        private void Update()
        {
            if (Screen.safeArea != lastSafeArea)
            {
                ApplySafeArea();
            }
        }

        private void HandleControlSchemeChanged(ControlScheme scheme)
        {
            currentScheme = scheme;
            UpdateVisibility();
        }

        private void UpdateVisibility()
        {
            // Tombol on-screen hanya tampil pada perangkat Touch (PRD 9.1).
            // Yang di-toggle adalah container safe area (child), bukan GameObject ini,
            // supaya listener skema kontrol tetap aktif dan tombol bisa muncul kembali.
            bool shouldBeActive = currentScheme == ControlScheme.Touch;
            GameObject target = safeAreaRect != null ? safeAreaRect.gameObject : gameObject;
            if (target.activeSelf != shouldBeActive)
            {
                target.SetActive(shouldBeActive);
            }
        }

        private void HandleButtonStateChanged(bool _)
        {
            bool isThrust = thrustButton != null && thrustButton.IsPressed;
            bool isLeft = turnLeftButton != null && turnLeftButton.IsPressed;
            bool isRight = turnRightButton != null && turnRightButton.IsPressed;

            BroadcastCurrentInput(new RocketControlInput(isThrust, isLeft, isRight));
        }

        private void BroadcastCurrentInput(RocketControlInput input)
        {
            if (onTouchInputChangedChannel != null)
            {
                onTouchInputChangedChannel.RaiseEvent(input);
            }
        }

        /// <summary>
        /// Menyesuaikan penempatan tombol agar berada di dalam safe area layar (bebas notch & gesture bar).
        /// </summary>
        private void ApplySafeArea()
        {
            if (safeAreaRect == null)
            {
                return;
            }

            lastSafeArea = Screen.safeArea;
            Vector2 minAnchor = lastSafeArea.position;
            Vector2 maxAnchor = lastSafeArea.position + lastSafeArea.size;

            minAnchor.x /= Screen.width;
            minAnchor.y /= Screen.height;
            maxAnchor.x /= Screen.width;
            maxAnchor.y /= Screen.height;

            safeAreaRect.anchorMin = minAnchor;
            safeAreaRect.anchorMax = maxAnchor;
        }
    }
}
