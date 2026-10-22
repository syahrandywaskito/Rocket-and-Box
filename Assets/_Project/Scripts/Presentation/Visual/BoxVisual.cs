using ProjectRocket.Core;
using ProjectRocket.Data;
using ProjectRocket.Presentation.Puzzle;
using UnityEngine;

namespace ProjectRocket.Presentation.Visual
{
    /// <summary>
    /// Visual untuk entitas Box: menerapkan modulasi warna dari BoxColorDefinition, menampilkan simbol pembeda,
    /// serta memberi respon visual kecil (misal sedikit scale pop) saat kargo diangkut/dilepas (PRD 10.2).
    /// </summary>
    [ExecuteAlways]
    public class BoxVisual : MonoBehaviour
    {
        [Header("Renderers")]

        [SerializeField] private SpriteRenderer baseRenderer;
        [SerializeField] private SpriteRenderer symbolRenderer;

        [Header("Visual Set")]

        [SerializeField] private BoxColorVisualSet visualSet;

        private IBoxStateProvider stateProvider;
        private IPuzzleColorEntity colorEntity;
        private Vector3 initialScale;

        private void Awake()
        {
            initialScale = transform.localScale;
            FindReferences();
            ApplyVisual();
        }

        private void OnEnable()
        {
            FindReferences();
            if (stateProvider != null)
            {
                stateProvider.OnCarriedStateChanged += HandleCarriedStateChanged;
            }

            if (colorEntity != null)
            {
                colorEntity.OnColorChanged += ApplyVisual;
            }

            ApplyVisual();
        }

        private void OnDisable()
        {
            if (stateProvider != null)
            {
                stateProvider.OnCarriedStateChanged -= HandleCarriedStateChanged;
            }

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
            if (baseRenderer == null)
            {
                baseRenderer = GetComponent<SpriteRenderer>();
            }

            if (symbolRenderer == null)
            {
                var symbolTransform = transform.Find("BoxSymbol");
                if (symbolTransform != null)
                {
                    symbolRenderer = symbolTransform.GetComponent<SpriteRenderer>();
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

            if (stateProvider == null)
            {
                stateProvider = GetComponentInParent<IBoxStateProvider>();
            }
        }

        /// <summary>
        /// Mengatur visual set secara runtime.
        /// </summary>
        public void SetVisualSet(BoxColorVisualSet set)
        {
            visualSet = set;
            ApplyVisual();
        }

        public void ApplyVisual()
        {
            FindReferences();

            if (colorEntity != null)
            {
                Color color = colorEntity.GetCurrentModulateColor();
                Sprite symbol = colorEntity.GetCurrentSymbolSprite();

                if (baseRenderer != null)
                {
                    baseRenderer.color = color;
                }

                if (symbolRenderer != null)
                {
                    symbolRenderer.sprite = symbol;
                    symbolRenderer.enabled = symbol != null;
                }
            }

            if (visualSet != null && visualSet.BoxSprite != null && baseRenderer != null)
            {
                baseRenderer.sprite = visualSet.BoxSprite;
            }
        }

        private void HandleCarriedStateChanged(bool isCarried)
        {
            // Respon skala halus relatif terhadap ukuran dasar saat kargo diangkat/dilepas (PRD 10.2)
            transform.localScale = isCarried ? initialScale * 1.08f : initialScale;
        }
    }
}
