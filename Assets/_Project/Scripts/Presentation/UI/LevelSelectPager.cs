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
        /// Memperbarui tampilan tombol dan label halaman terkini.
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
