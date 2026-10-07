using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Menampilkan peringatan orientasi layar (putar ke landscape) jika perangkat memakai Touch dan orientasi layar portrait.
    /// Memeriksa perubahan dimensi di Update tanpa alokasi memori (PRD 9.2, ARCHITECTURE 9.4 & 9.6).
    /// </summary>
    public class RotateDevicePrompt : MonoBehaviour
    {
        [Header("Event Channels")]

        /// <summary>Event channel untuk mendengarkan skema kontrol yang aktif.</summary>
        [SerializeField] private ControlSchemeEventChannel onControlSchemeChangedChannel;

        [Header("UI Visual")]

        /// <summary>Panel overlay peringatan putar perangkat.</summary>
        [SerializeField] private GameObject promptOverlay;

        private ControlScheme currentScheme = ControlScheme.Keyboard;
        private int lastScreenWidth = -1;
        private int lastScreenHeight = -1;

        private void Awake()
        {
            if (promptOverlay != null)
            {
                promptOverlay.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (onControlSchemeChangedChannel != null)
            {
                onControlSchemeChangedChannel.OnEventRaised += HandleControlSchemeChanged;
            }

            CheckOrientation();
        }

        private void OnDisable()
        {
            if (onControlSchemeChangedChannel != null)
            {
                onControlSchemeChangedChannel.OnEventRaised -= HandleControlSchemeChanged;
            }
        }

        private void Update()
        {
            int currentWidth = Screen.width;
            int currentHeight = Screen.height;

            if (currentWidth != lastScreenWidth || currentHeight != lastScreenHeight)
            {
                lastScreenWidth = currentWidth;
                lastScreenHeight = currentHeight;
                CheckOrientation();
            }
        }

        private void HandleControlSchemeChanged(ControlScheme scheme)
        {
            currentScheme = scheme;
            CheckOrientation();
        }

        private void CheckOrientation()
        {
            if (promptOverlay == null)
            {
                return;
            }

            // Peringatan hanya relevan jika kontrolnya adalah Touch dan orientasi portrait (PRD 9.2)
            bool isPortrait = Screen.height > Screen.width;
            bool shouldShow = currentScheme == ControlScheme.Touch && isPortrait;

            if (promptOverlay.activeSelf != shouldShow)
            {
                promptOverlay.SetActive(shouldShow);
            }
        }
    }
}
