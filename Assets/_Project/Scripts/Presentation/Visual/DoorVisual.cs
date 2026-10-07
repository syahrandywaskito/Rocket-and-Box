using System.Collections;
using ProjectRocket.Core;
using UnityEngine;

namespace ProjectRocket.Presentation.Visual
{
    /// <summary>
    /// Visual untuk entitas Door: menggeser atau menganimasikan pintu saat terbuka / tertutup (PRD 10.2).
    /// Mendukung transisi posisi atau transparansi.
    /// </summary>
    public class DoorVisual : MonoBehaviour
    {
        [Header("Movement Settings")]

        [SerializeField] private Transform doorTransform;
        [SerializeField] private Vector3 closedOffset = Vector3.zero;
        [SerializeField] private Vector3 openOffset = new Vector3(0f, 2f, 0f);
        [SerializeField] private float transitionDuration = 0.35f;

        [Header("Alpha Settings (Optional)")]

        [SerializeField] private SpriteRenderer doorRenderer;
        [SerializeField] private float openAlpha = 0.3f;
        [SerializeField] private float closedAlpha = 1f;

        private IDoorStateProvider stateProvider;
        private Vector3 initialPosition;
        private Coroutine transitionCoroutine;

        private void Awake()
        {
            if (doorTransform == null)
            {
                doorTransform = transform;
            }

            initialPosition = doorTransform.localPosition;
            stateProvider = GetComponentInParent<IDoorStateProvider>();
        }

        private void OnEnable()
        {
            if (stateProvider != null)
            {
                stateProvider.OnDoorStateChanged += HandleDoorStateChanged;
                ApplyStateImmediate(stateProvider.IsOpen);
            }
        }

        private void OnDisable()
        {
            if (stateProvider != null)
            {
                stateProvider.OnDoorStateChanged -= HandleDoorStateChanged;
            }

            if (transitionCoroutine != null)
            {
                StopCoroutine(transitionCoroutine);
                transitionCoroutine = null;
            }
        }

        private void HandleDoorStateChanged(bool isOpen)
        {
            if (transitionCoroutine != null)
            {
                StopCoroutine(transitionCoroutine);
            }

            if (gameObject.activeInHierarchy)
            {
                transitionCoroutine = StartCoroutine(AnimateTransition(isOpen));
            }
            else
            {
                ApplyStateImmediate(isOpen);
            }
        }

        private void ApplyStateImmediate(bool isOpen)
        {
            doorTransform.localPosition = initialPosition + (isOpen ? openOffset : closedOffset);

            if (doorRenderer != null)
            {
                Color c = doorRenderer.color;
                c.a = isOpen ? openAlpha : closedAlpha;
                doorRenderer.color = c;
            }
        }

        private IEnumerator AnimateTransition(bool isOpen)
        {
            Vector3 startPos = doorTransform.localPosition;
            Vector3 targetPos = initialPosition + (isOpen ? openOffset : closedOffset);

            float startAlpha = doorRenderer != null ? doorRenderer.color.a : 1f;
            float targetAlpha = isOpen ? openAlpha : closedAlpha;

            float elapsed = 0f;

            while (elapsed < transitionDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / transitionDuration);
                // Ease out quad
                t = t * (2f - t);

                doorTransform.localPosition = Vector3.Lerp(startPos, targetPos, t);

                if (doorRenderer != null)
                {
                    Color c = doorRenderer.color;
                    c.a = Mathf.Lerp(startAlpha, targetAlpha, t);
                    doorRenderer.color = c;
                }

                yield return null;
            }

            doorTransform.localPosition = targetPos;

            if (doorRenderer != null)
            {
                Color c = doorRenderer.color;
                c.a = targetAlpha;
                doorRenderer.color = c;
            }

            transitionCoroutine = null;
        }
    }
}
