using ProjectRocket.Core;
using ProjectRocket.Data;
using ProjectRocket.Presentation.Puzzle;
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

        [Header("Visual Set")]

        [SerializeField] private BoxColorVisualSet visualSet;

        private IBoxStateProvider stateProvider;
        private Vector3 initialScale;

        private void Awake()
        {
            initialScale = transform.localScale;
            stateProvider = GetComponentInParent<IBoxStateProvider>();
            ApplyVisual();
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
        /// Mengatur visual set secara runtime.
        /// </summary>
        public void SetVisualSet(BoxColorVisualSet set)
        {
            visualSet = set;
            ApplyVisual();
        }

        private void ApplyVisual()
        {
            if (visualSet == null || baseRenderer == null)
            {
                return;
            }

            if (visualSet.BoxSprite != null)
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
