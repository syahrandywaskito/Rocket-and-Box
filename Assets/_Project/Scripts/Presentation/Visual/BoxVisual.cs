using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Presentation.Visual
{
    /// <summary>
    /// Visual untuk entitas Box: menerapkan warna tint dari BoxColorDefinition, menampilkan simbol pembeda,
    /// serta memberi respon visual kecil (misal sedikit scale pop) saat kargo diangkut/dilepas (PRD 10.2).
    /// </summary>
    public class BoxVisual : MonoBehaviour
    {
        [Header("Renderers")]

        [SerializeField] private SpriteRenderer baseRenderer;
        [SerializeField] private SpriteRenderer symbolRenderer;

        [Header("Color Definition")]

        [SerializeField] private BoxColorDefinition colorDefinition;

        private IBoxStateProvider stateProvider;

        private void Awake()
        {
            stateProvider = GetComponentInParent<IBoxStateProvider>();
            ApplyColor();
        }

        private void OnEnable()
        {
            if (stateProvider != null)
            {
                stateProvider.OnCarriedStateChanged += HandleCarriedStateChanged;
            }
        }

        private void OnDisable()
        {
            if (stateProvider != null)
            {
                stateProvider.OnCarriedStateChanged -= HandleCarriedStateChanged;
            }
        }

        /// <summary>
        /// Mengatur definisi warna dan simbol secara runtime.
        /// </summary>
        public void SetColorDefinition(BoxColorDefinition definition)
        {
            colorDefinition = definition;
            ApplyColor();
        }

        private void ApplyColor()
        {
            if (colorDefinition == null)
            {
                return;
            }

            if (baseRenderer != null)
            {
                baseRenderer.color = colorDefinition.DisplayColor;
            }

            if (symbolRenderer != null && colorDefinition.SymbolSprite != null)
            {
                symbolRenderer.sprite = colorDefinition.SymbolSprite;
            }
        }

        private void HandleCarriedStateChanged(bool isCarried)
        {
            // Respon skala halus saat kargo diangkat/dilepas (PRD 10.2: pop skala kecil)
            transform.localScale = isCarried ? new Vector3(1.08f, 1.08f, 1f) : Vector3.one;
        }
    }
}
