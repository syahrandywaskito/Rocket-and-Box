using ProjectRocket.Core;
using UnityEngine;

namespace ProjectRocket.Presentation.Visual
{
    /// <summary>
    /// Visual untuk entitas Pad (HomePad / SwitchPad / BoxPad dasar).
    /// Mengatur modulasi warna SpriteRenderer sesuai warna yang diterima (AcceptedColor).
    /// Mendukung sinkronisasi realtime saat diedit di Inspector ([ExecuteAlways]).
    /// </summary>
    [ExecuteAlways]
    public class BoxPadVisual : MonoBehaviour
    {
        [Header("Renderers")]
        [SerializeField] private SpriteRenderer padRenderer;

        private IPuzzleColorEntity colorEntity;

        private void Awake()
        {
            FindReferences();
            ApplyVisual();
        }

        private void OnEnable()
        {
            FindReferences();
            if (colorEntity != null)
            {
                colorEntity.OnColorChanged += ApplyVisual;
            }
            ApplyVisual();
        }

        private void OnDisable()
        {
            if (colorEntity != null)
            {
                colorEntity.OnColorChanged -= ApplyVisual;
            }
        }

        private void OnValidate()
        {
            FindReferences();
            ApplyVisual();
        }

        private void FindReferences()
        {
            if (padRenderer == null)
            {
                padRenderer = GetComponent<SpriteRenderer>();
                if (padRenderer == null)
                {
                    padRenderer = GetComponentInChildren<SpriteRenderer>();
                }
            }

            if (colorEntity == null)
            {
                colorEntity = GetComponent<IPuzzleColorEntity>();
                if (colorEntity == null)
                {
                    colorEntity = GetComponentInParent<IPuzzleColorEntity>();
                }
            }
        }

        public void ApplyVisual()
        {
            FindReferences();

            if (padRenderer == null || colorEntity == null)
            {
                return;
            }

            padRenderer.color = colorEntity.GetCurrentModulateColor();
        }
    }
}
