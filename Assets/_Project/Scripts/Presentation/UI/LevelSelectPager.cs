using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Navigasi pergantian halaman pada grid Level Select (tombol Previous dan Next).
    /// </summary>
    public class LevelSelectPager : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private Button prevButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private TextMeshProUGUI pageIndicatorText;

        public event Action OnPrevClicked;
        public event Action OnNextClicked;

        private void Awake()
        {
            if (prevButton != null) prevButton.onClick.AddListener(() => OnPrevClicked?.Invoke());
            if (nextButton != null) nextButton.onClick.AddListener(() => OnNextClicked?.Invoke());
        }

        private void OnDestroy()
        {
            if (prevButton != null) prevButton.onClick.RemoveAllListeners();
            if (nextButton != null) nextButton.onClick.RemoveAllListeners();
        }

        /// <summary>
        /// Memperbarui tampilan navigasi berbasis Area (PRD v0.37).
        /// Tombol Next muncul saat syarat minimal level area aktif terpenuhi.
        /// </summary>
        public void UpdateAreaInfo(int currentArea, int totalAreas, string areaDisplayName, bool canUnlockNextArea)
        {
            if (pageIndicatorText != null)
            {
                pageIndicatorText.text = !string.IsNullOrEmpty(areaDisplayName) 
                    ? areaDisplayName.ToUpper() 
                    : $"AREA {currentArea + 1}";
            }

            if (prevButton != null)
            {
                prevButton.gameObject.SetActive(currentArea > 0);
                prevButton.interactable = currentArea > 0;
            }

            if (nextButton != null)
            {
                bool hasNextArea = currentArea < totalAreas - 1;
                // Tombol Next muncul dan aktif jika masih ada area berikutnya dan syarat level telah terpenuhi
                nextButton.gameObject.SetActive(hasNextArea && canUnlockNextArea);
                nextButton.interactable = hasNextArea && canUnlockNextArea;
            }

            gameObject.SetActive(true);
        }

        /// <summary>
        /// Memperbarui tampilan tombol dan label halaman terkini (fallback mode).
        /// </summary>
        public void UpdatePageInfo(int currentPage, int totalPages)
        {
            if (pageIndicatorText != null)
            {
                pageIndicatorText.text = $"{currentPage + 1} / {Math.Max(1, totalPages)}";
            }

            if (prevButton != null)
            {
                prevButton.interactable = currentPage > 0;
            }

            if (nextButton != null)
            {
                nextButton.interactable = currentPage < totalPages - 1;
            }

            // Sembunyikan kontrol jika hanya ada 1 halaman
            gameObject.SetActive(totalPages > 1);
        }
    }
}
