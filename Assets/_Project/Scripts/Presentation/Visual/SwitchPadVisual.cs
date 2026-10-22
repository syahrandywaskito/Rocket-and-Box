using System.Collections;
using ProjectRocket.Core;
using TMPro;
using UnityEngine;

namespace ProjectRocket.Presentation.Visual
{
    /// <summary>
    /// Visual untuk entitas SwitchPad: merespons penekanan sakelar dengan animasi squash,
    /// pembaruan modulasi warna sesuai AcceptedColor, dan tampilan counter angka jika dibutuhkan (PRD 3.2, 10.2).
    /// </summary>
    [ExecuteAlways]
    public class SwitchPadVisual : MonoBehaviour
    {
        [Header("Renderers")]

        [SerializeField] private SpriteRenderer padRenderer;
        [SerializeField] private SpriteRenderer indicatorRenderer;
        [SerializeField] private TextMeshPro counterText;

        [Header("Squash / Compression")]

        [SerializeField] private Transform padTransform;
        [SerializeField] private Vector3 unpressedScale = Vector3.one;
        [SerializeField] private Vector3 pressedScale = new Vector3(1.05f, 0.7f, 1f);
        [SerializeField] private float transitionDuration = 0.15f;

        private ISwitchStateProvider stateProvider;
        private IPuzzleColorEntity colorEntity;
        private Coroutine transitionCoroutine;

        private void Awake()
        {
            FindReferences();
            ApplyVisual();
        }

        private void OnEnable()
        {
            FindReferences();
            if (stateProvider != null)
            {
                stateProvider.OnSwitchStateChanged += HandleSwitchStateChanged;
                stateProvider.OnCountChanged += HandleCountChanged;
                ApplyStateImmediate(stateProvider.IsActive);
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
                stateProvider.OnSwitchStateChanged -= HandleSwitchStateChanged;
                stateProvider.OnCountChanged -= HandleCountChanged;
            }

            if (colorEntity != null)
            {
                colorEntity.OnColorChanged -= ApplyVisual;
            }

            if (transitionCoroutine != null)
            {
                StopCoroutine(transitionCoroutine);
                transitionCoroutine = null;
            }
        }

        private void OnValidate()
        {
            FindReferences();
            ApplyVisual();
        }

        private void FindReferences()
        {
            if (padTransform == null)
            {
                padTransform = transform;
            }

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

            if (stateProvider == null)
            {
                stateProvider = GetComponentInParent<ISwitchStateProvider>();
                if (stateProvider == null)
                {
                    stateProvider = GetComponent<ISwitchStateProvider>();
                }
            }

            if (counterText == null)
            {
                counterText = GetComponentInChildren<TextMeshPro>();
            }
        }

        public void ApplyVisual()
        {
            FindReferences();

            if (colorEntity != null && padRenderer != null)
            {
                padRenderer.color = colorEntity.GetCurrentModulateColor();
            }

            if (stateProvider != null)
            {
                UpdateCounterDisplay(stateProvider.CurrentCount, stateProvider.RequiredCount);
                if (Application.isPlaying)
                {
                    ApplyStateImmediate(stateProvider.IsActive);
                }
            }
        }

        private void HandleSwitchStateChanged(bool isActive)
        {
            if (!Application.isPlaying)
            {
                ApplyStateImmediate(isActive);
                return;
            }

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

        private void HandleCountChanged(int current, int required)
        {
            UpdateCounterDisplay(current, required);
        }

        private void UpdateCounterDisplay(int current, int required)
        {
            if (counterText == null)
            {
                return;
            }

            if (required > 1)
            {
                counterText.gameObject.SetActive(true);
                counterText.text = $"{current}/{required}";
                counterText.color = current >= required ? Color.white : new Color(1f, 1f, 1f, 0.85f);
            }
            else
            {
                counterText.gameObject.SetActive(false);
            }
        }

        private void ApplyStateImmediate(bool isActive)
        {
            if (padTransform != null)
            {
                padTransform.localScale = isActive ? pressedScale : unpressedScale;
            }

            if (indicatorRenderer != null)
            {
                indicatorRenderer.color = isActive ? Color.green : Color.white;
            }
        }

        private IEnumerator AnimateTransition(bool isActive)
        {
            Vector3 startScale = padTransform.localScale;
            Vector3 targetScale = isActive ? pressedScale : unpressedScale;

            float elapsed = 0f;
            while (elapsed < transitionDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / transitionDuration);
                padTransform.localScale = Vector3.Lerp(startScale, targetScale, t);
                yield return null;
            }

            padTransform.localScale = targetScale;
            transitionCoroutine = null;
        }
    }
}
