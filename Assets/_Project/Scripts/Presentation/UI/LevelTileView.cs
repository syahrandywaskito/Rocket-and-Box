using System;
using ProjectRocket.Core;
using ProjectRocket.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Satu ubin dalam grid Level Select (menampilkan nomor, ikon gembok/centang, dan menangani klik).
    /// </summary>
    public class LevelTileView : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private Button tileButton;
        [SerializeField] private TextMeshProUGUI levelNumberText;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private GameObject checkmarkIcon;

        private LevelData boundLevelData;
        private LevelTileStatus currentStatus = LevelTileStatus.Locked;
        private Action<LevelData> onSelectedCallback;

        private void Awake()
        {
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

        /// <summary>
        /// Mengikat data level dan status ubin.
        /// </summary>
        public void Bind(LevelData levelData, int levelIndex, LevelTileStatus status, Action<LevelData> onSelected, string customLabel = null)
        {
            boundLevelData = levelData;
            currentStatus = status;
            onSelectedCallback = onSelected;

            if (levelNumberText != null)
            {
                if (!string.IsNullOrEmpty(customLabel))
                {
                    levelNumberText.text = customLabel;
                }
                else if (levelData != null)
                {
                    levelNumberText.text = levelData.FormattedLevelLabel;
                }
                else
                {
                    levelNumberText.text = (levelIndex + 1).ToString();
                }

                levelNumberText.gameObject.SetActive(status != LevelTileStatus.Locked);
            }

            if (lockIcon != null)
            {
                lockIcon.SetActive(status == LevelTileStatus.Locked);
            }

            if (checkmarkIcon != null)
            {
                checkmarkIcon.SetActive(status == LevelTileStatus.Completed);
            }

            if (tileButton != null)
            {
                tileButton.interactable = status != LevelTileStatus.Locked;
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
