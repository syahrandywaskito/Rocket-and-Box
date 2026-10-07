using System.Collections;
using ProjectRocket.Core;
using UnityEngine;

namespace ProjectRocket.Presentation.Visual
{
    /// <summary>
    /// Visual untuk entitas SwitchPad: merespons penekanan sakelar dengan perubahan warna dan sedikit kompresi tinggi (PRD 10.2).
    /// </summary>
    public class SwitchPadVisual : MonoBehaviour
    {
        [Header("Renderers")]

        [SerializeField] private SpriteRenderer padRenderer;
        [SerializeField] private SpriteRenderer indicatorRenderer;

        [Header("Colors")]

        [SerializeField] private Color inactiveColor = new Color(0.6f, 0.6f, 0.6f, 1f);
        [SerializeField] private Color activeColor = new Color(0.2f, 1f, 0.4f, 1f);

        [Header("Squash / Compression")]

        [SerializeField] private Transform padTransform;
        [SerializeField] private Vector3 unpressedScale = Vector3.one;
        [SerializeField] private Vector3 pressedScale = new Vector3(1.05f, 0.7f, 1f);
        [SerializeField] private float transitionDuration = 0.15f;

        private ISwitchStateProvider stateProvider;
        private Coroutine transitionCoroutine;

        private void Awake()
        {
            if (padTransform == null)
            {
                padTransform = transform;
            }

            stateProvider = GetComponentInParent<ISwitchStateProvider>();
        }

        private void OnEnable()
        {
            if (stateProvider != null)
            {
                stateProvider.OnSwitchStateChanged += HandleSwitchStateChanged;
                ApplyStateImmediate(stateProvider.IsActive);
            }
        }

        private void OnDisable()
        {
            if (stateProvider != null)
            {
                stateProvider.OnSwitchStateChanged -= HandleSwitchStateChanged;
            }

            if (transitionCoroutine != null)
            {
                StopCoroutine(transitionCoroutine);
                transitionCoroutine = null;
            }
        }

        private void HandleSwitchStateChanged(bool isActive)
        {
            if (transitionCoroutine != null)
            {
                StopCoroutine(transitionCoroutine);
            }

            if (gameObject.activeInHierarchy)
            {
                transitionCoroutine = StartCoroutine(AnimateTransition(isActive));
            }
            else
            {
                ApplyStateImmediate(isActive);
            }
        }

        private void ApplyStateImmediate(bool isActive)
        {
            Color targetColor = isActive ? activeColor : inactiveColor;
            if (padRenderer != null)
            {
                padRenderer.color = targetColor;
            }

            if (indicatorRenderer != null)
            {
                indicatorRenderer.color = targetColor;
            }

            padTransform.localScale = isActive ? pressedScale : unpressedScale;
        }

        private IEnumerator AnimateTransition(bool isActive)
        {
            Vector3 startScale = padTransform.localScale;
            Vector3 targetScale = isActive ? pressedScale : unpressedScale;

            Color startPadCol = padRenderer != null ? padRenderer.color : inactiveColor;
            Color targetCol = isActive ? activeColor : inactiveColor;

            float elapsed = 0f;

            while (elapsed < transitionDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / transitionDuration);
                t = t * (2f - t); // Ease out quad

                padTransform.localScale = Vector3.Lerp(startScale, targetScale, t);

                if (padRenderer != null)
                {
                    padRenderer.color = Color.Lerp(startPadCol, targetCol, t);
                }

                if (indicatorRenderer != null)
                {
                    indicatorRenderer.color = Color.Lerp(startPadCol, targetCol, t);
                }

                yield return null;
            }

            padTransform.localScale = targetScale;
            if (padRenderer != null)
            {
                padRenderer.color = targetCol;
            }

            if (indicatorRenderer != null)
            {
                indicatorRenderer.color = targetCol;
            }

            transitionCoroutine = null;
        }
    }
}
