using System;
using System.Collections;
using ProjectRocket.Core;
using ProjectRocket.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Satu ubin dalam grid Level Select (menampilkan nomor, status terkunci/terbuka/selesai, dan menangani klik).
    /// </summary>
    public class LevelTileView : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private Button tileButton;
        [SerializeField] private Image tileImage;
        [SerializeField] private TextMeshProUGUI levelNumberText;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private GameObject starContainer;
        [SerializeField] private Image starImage;
        [SerializeField] private Image starHighlightImage;

        [Header("Tile Sprites")]
        [SerializeField] private Sprite unlockedSprite;
        [SerializeField] private Sprite unlockedPressedSprite;
        [SerializeField] private Sprite completedSprite;
        [SerializeField] private Sprite completedPressedSprite;
        [SerializeField] private Sprite lockedSprite;

        private LevelData boundLevelData;
        private LevelTileStatus currentStatus = LevelTileStatus.Locked;
        private Action<LevelData> onSelectedCallback;

        private static readonly Color32 BrandDarkColor = new Color32(20, 10, 52, 255); // #140A34

        private void Awake()
        {
            if (tileButton == null)
            {
                tileButton = GetComponent<Button>();
            }

            if (tileImage == null)
            {
                tileImage = GetComponent<Image>();
            }

            if (tileButton != null)
            {
                tileButton.onClick.AddListener(HandleClicked);
            }
        }

        private void OnDestroy()
        {
            if (tileButton != null)
            {
                tileButton.onClick.RemoveListener(HandleClicked);
            }
        }

        private void OnDisable()
        {
        }

        /// <summary>
        /// Mengikat data level dan status ubin.
        /// </summary>
        public void Bind(LevelData levelData, int levelIndex, LevelTileStatus status, Action<LevelData> onSelected, string customLabel = null)
        {
            boundLevelData = levelData;
            currentStatus = status;
            onSelectedCallback = onSelected;

            string label = !string.IsNullOrEmpty(customLabel) ? customLabel : (levelIndex + 1).ToString();
            SetPreviewStatus(status, label);
        }

        /// <summary>
        /// Mengatur visual ubin secara langsung (untuk preview di Editor atau placeholder).
        /// </summary>
        public void SetPreviewStatus(LevelTileStatus status, string label)
        {
            if (tileImage == null)
            {
                tileImage = GetComponent<Image>();
            }

            if (tileButton == null)
            {
                tileButton = GetComponent<Button>();
            }

            // 1. Text Nomor Level (Warna #140A34, disembunyikan saat terkunci)
            if (levelNumberText != null)
            {
                levelNumberText.text = label;
                levelNumberText.color = BrandDarkColor;
                levelNumberText.gameObject.SetActive(status != LevelTileStatus.Locked);
            }

            // 2. Terapkan visual berdasarkan Status
            switch (status)
            {
                case LevelTileStatus.Locked:
                    ApplyLockedVisual();
                    break;

                case LevelTileStatus.Completed:
                    ApplyCompletedVisual();
                    break;

                case LevelTileStatus.Unlocked:
                default:
                    ApplyUnlockedVisual();
                    break;
            }
        }

        private void ApplyLockedVisual()
        {
            if (tileImage != null)
            {
                if (lockedSprite != null) tileImage.sprite = lockedSprite;
                tileImage.type = Image.Type.Sliced;
                tileImage.color = Color.white;
            }

            if (tileButton != null)
            {
                tileButton.interactable = false;
                tileButton.transition = Selectable.Transition.None;
            }

            if (lockIcon != null)
            {
                lockIcon.SetActive(true);
            }

            if (starContainer != null)
            {
                starContainer.SetActive(false);
            }
        }

        private void ApplyUnlockedVisual()
        {
            if (tileImage != null)
            {
                if (unlockedSprite != null) tileImage.sprite = unlockedSprite;
                tileImage.type = Image.Type.Sliced;
                tileImage.color = Color.white;
            }

            if (tileButton != null)
            {
                tileButton.interactable = true;
                tileButton.transition = Selectable.Transition.SpriteSwap;
                var ss = tileButton.spriteState;
                ss.pressedSprite = unlockedPressedSprite;
                tileButton.spriteState = ss;
            }

            if (lockIcon != null)
            {
                lockIcon.SetActive(false);
            }

            if (starContainer != null)
            {
                starContainer.SetActive(false);
            }
        }

        private void ApplyCompletedVisual()
        {
            if (tileImage != null)
            {
                if (completedSprite != null) tileImage.sprite = completedSprite;
                tileImage.type = Image.Type.Sliced;
                tileImage.color = Color.white;
            }

            if (tileButton != null)
            {
                tileButton.interactable = true;
                tileButton.transition = Selectable.Transition.SpriteSwap;
                var ss = tileButton.spriteState;
                ss.pressedSprite = completedPressedSprite;
                tileButton.spriteState = ss;
            }

            if (lockIcon != null)
            {
                lockIcon.SetActive(false);
            }

            if (starContainer != null)
            {
                starContainer.SetActive(true);
            }
        }

        private void HandleClicked()
        {
            if (currentStatus != LevelTileStatus.Locked && boundLevelData != null)
            {
                onSelectedCallback?.Invoke(boundLevelData);
            }
        }
    }
}
