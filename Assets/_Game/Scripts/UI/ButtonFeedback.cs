using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CaseOpening.UI
{
    // Press feedback. Animates a child "visual" so the button root (the raycast target) never moves.
    public sealed class ButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private RectTransform target;
        [SerializeField, Range(0.8f, 1f)] private float pressedScale = 0.92f;

        public void OnPointerDown(PointerEventData eventData) => Animate(pressedScale, 0.08f, Ease.OutQuad);
        public void OnPointerUp(PointerEventData eventData) => Animate(1f, 0.18f, Ease.OutBack);
        public void OnPointerExit(PointerEventData eventData) => Animate(1f, 0.12f, Ease.OutQuad);

        private void Animate(float scale, float duration, Ease ease)
        {
            if (target == null) return;
            target.DOKill();
            target.DOScale(scale, duration).SetEase(ease).SetLink(gameObject);
        }

        private void OnDisable()
        {
            if (target == null) return;
            target.DOKill();
            target.localScale = Vector3.one;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (target != null) return;
            foreach (Transform child in transform)
                if (child.name.Contains("visual")) { target = (RectTransform)child; return; }
        }
#endif
    }
}
