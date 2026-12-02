using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CaseOpening.UI
{
    // All presentation tweens for the chest and the reveal live here, so game flow
    // code stays free of animation details.
    public sealed class CaseOpenEffects : MonoBehaviour
    {
        [Header("Groups")]
        [SerializeField] private CanvasGroup caseGroup;
        [SerializeField] private CanvasGroup rouletteGroup;

        [Header("Chest")]
        [SerializeField] private RectTransform caseVisual;
        [SerializeField] private Image caseGlow;

        [Header("Screen")]
        [SerializeField] private Image flashImage;
        [SerializeField] private RectTransform shakeTarget;

        private Tween idleScaleTween;
        private Tween idleGlowTween;
        private Tween idleSpinTween;
        private Sequence openSequence;
        private Vector2 caseBasePosition;
        private Case3DView case3D;
        private FireworksUI fireworks;

        private void Awake()
        {
            if (caseVisual != null)
            {
                caseBasePosition = caseVisual.anchoredPosition;
                case3D = caseVisual.GetComponent<Case3DView>();
            }
            if (flashImage != null) SetAlpha(flashImage, 0f);

            // Sits just above the chest and below the roulette.
            RectTransform host = shakeTarget != null ? shakeTarget : transform.parent as RectTransform;
            if (host != null)
            {
                int index = caseGroup != null && caseGroup.transform.parent == host
                    ? caseGroup.transform.GetSiblingIndex() + 1
                    : host.childCount;
                fireworks = FireworksUI.Create(host, index);
            }
        }

        // ---------- Idle / state visuals ----------

        public void SetIdleImmediate()
        {
            ResetCaseVisual();
            if (caseGroup != null) caseGroup.alpha = 1f;
            if (rouletteGroup != null) rouletteGroup.alpha = 0f;
            PlayIdle();
        }

        public void HideCase()
        {
            StopIdle();
            if (caseGroup != null) caseGroup.gameObject.SetActive(false);
        }

        public void ShowCase()
        {
            if (caseGroup != null) caseGroup.gameObject.SetActive(true);
            ResetCaseVisual();
            if (caseGroup != null)
            {
                caseGroup.alpha = 0f;
                FadeGroup(caseGroup, 1f, 0.35f);
            }
            PlayIdle();
        }

        public void ShowRoulette()
        {
            if (rouletteGroup == null) return;
            rouletteGroup.transform.localScale = Vector3.one * 0.92f;
            rouletteGroup.transform.DOKill();
            rouletteGroup.transform.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetLink(gameObject);
            FadeGroup(rouletteGroup, 1f, 0.25f);
        }

        public void HideRoulette()
        {
            if (rouletteGroup != null) FadeGroup(rouletteGroup, 0f, 0.2f);
        }

        // ---------- Chest opening ----------

        // onBurst fires at the flash peak: the right moment to reveal the roulette.
        public void PlayChestOpen(Action onBurst)
        {
            StopIdle();
            openSequence?.Kill();
            ResetCaseVisual();
            if (flashImage != null) SetColor(flashImage, Color.white, 0f);

            Sequence seq = DOTween.Sequence().SetLink(gameObject);
            if (caseVisual != null)
            {
                seq.Append(caseVisual.DOShakeAnchorPos(0.75f, new Vector2(26f, 10f), 30, 90f, false, true));
                seq.Join(caseVisual.DOPunchScale(Vector3.one * 0.12f, 0.75f, 8, 0.6f));
            }
            if (caseGlow != null) seq.Join(caseGlow.DOFade(1f, 0.75f));
            if (fireworks != null && caseVisual != null)
                seq.AppendCallback(() => fireworks.Launch(caseVisual.position)); // as the lid lifts
            if (case3D != null && case3D.CanOpenLid) seq.Append(case3D.CreateOpenTween(0.75f));

            if (flashImage != null) seq.Append(flashImage.DOFade(0.95f, 0.1f));
            if (caseVisual != null) seq.Join(caseVisual.DOScale(1.6f, 0.25f).SetEase(Ease.OutQuad));
            if (caseGroup != null) seq.Join(caseGroup.DOFade(0f, 0.25f));

            seq.AppendCallback(() => onBurst?.Invoke());
            if (flashImage != null) seq.Append(flashImage.DOFade(0f, 0.35f));
            openSequence = seq;
        }

        // ---------- Win reveal ----------

        public void PlayWinBurst(Color color, float intensity)
        {
            if (flashImage != null)
            {
                flashImage.DOKill();
                SetColor(flashImage, color, 0f);
                flashImage.DOFade(0.15f + 0.45f * intensity, 0.1f)
                    .SetLoops(2, LoopType.Yoyo).SetLink(gameObject);
            }

            if (shakeTarget != null && intensity >= 0.5f)
            {
                shakeTarget.DOKill(true);
                shakeTarget.DOShakeAnchorPos(0.5f, 12f + 28f * intensity, 28, 90f, false, true)
                    .SetLink(gameObject);
            }
        }

        // ---------- Helpers ----------

        private void PlayIdle()
        {
            StopIdle();
            if (caseVisual != null)
                idleScaleTween = caseVisual.DOScale(1.05f, 1.6f).SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
            if (caseGlow != null)
            {
                SetAlpha(caseGlow, 0.25f);
                idleGlowTween = caseGlow.DOFade(0.65f, 1.6f).SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
                idleSpinTween = caseGlow.rectTransform
                    .DORotate(new Vector3(0f, 0f, 360f), 24f, RotateMode.FastBeyond360)
                    .SetEase(Ease.Linear).SetLoops(-1, LoopType.Restart).SetLink(gameObject);
            }
        }

        private void StopIdle()
        {
            idleScaleTween?.Kill();
            idleGlowTween?.Kill();
            idleSpinTween?.Kill();
        }

        private void ResetCaseVisual()
        {
            StopIdle();
            openSequence?.Kill();
            if (fireworks != null) fireworks.Clear();
            if (case3D != null) case3D.ResetLid();
            if (caseVisual != null)
            {
                caseVisual.DOKill();
                caseVisual.localScale = Vector3.one;
                caseVisual.anchoredPosition = caseBasePosition;
            }
            if (caseGlow != null)
            {
                caseGlow.DOKill();
                caseGlow.rectTransform.localRotation = Quaternion.identity;
                SetAlpha(caseGlow, 0.25f);
            }
            if (shakeTarget != null)
            {
                shakeTarget.DOKill();
                shakeTarget.anchoredPosition = Vector2.zero;
            }
        }

        private void FadeGroup(CanvasGroup group, float alpha, float duration)
        {
            group.DOKill();
            group.DOFade(alpha, duration).SetLink(gameObject);
        }

        private static void SetAlpha(Graphic graphic, float alpha)
        {
            Color c = graphic.color;
            c.a = alpha;
            graphic.color = c;
        }

        private static void SetColor(Graphic graphic, Color color, float alpha)
        {
            color.a = alpha;
            graphic.color = color;
        }

        private void OnDestroy()
        {
            StopIdle();
            openSequence?.Kill();
        }
    }
}
