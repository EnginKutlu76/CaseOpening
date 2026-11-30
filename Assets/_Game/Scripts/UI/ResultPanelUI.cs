using System;
using System.Globalization;
using CaseOpening.Data;
using CaseOpening.Interfaces;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseOpening.UI
{
    public sealed class ResultPanelUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup panelGroup;
        [SerializeField] private RectTransform animatedContent;
        [SerializeField] private Image itemImage;
        [SerializeField] private Image glowImage;
        [SerializeField] private TMP_Text itemName_value;
        [SerializeField] private TMP_Text itemRarity_value;
        [SerializeField] private TMP_Text itemPrice_value;
        [SerializeField] private Button againButton;
        [SerializeField] private Button backButton;

        private IRarityStyleProvider styles;
        private Tween fadeTween;
        private Tween scaleTween;
        private Tween priceTween;
        private Tween glowTween;
        private Tween iconTween;

        public event Action AgainClicked;
        public event Action BackClicked;

        public void Initialize(IRarityStyleProvider styleProvider) => styles = styleProvider;

        private void Awake()
        {
            if (againButton != null) againButton.onClick.AddListener(HandleAgain);
            if (backButton != null) backButton.onClick.AddListener(HandleBack);
            ApplyHidden();
        }

        public void Show(ItemData item)
        {
            if (item == null) return;
            KillTweens();

            RarityStyle style = styles != null ? styles.GetStyle(item.Rarity) : RarityStyle.Default;

            if (itemImage != null)
            {
                itemImage.sprite = item.Icon;
                itemImage.preserveAspect = true;
                itemImage.rectTransform.localScale = Vector3.one;
            }
            if (itemName_value != null) itemName_value.text = item.DisplayName;
            if (itemRarity_value != null)
            {
                itemRarity_value.text = item.Rarity.ToString().ToUpperInvariant();
                itemRarity_value.color = style.Color;
            }
            if (itemPrice_value != null) itemPrice_value.text = FormatPrice(0f);

            panelGroup.alpha = 0f;
            panelGroup.interactable = true;
            panelGroup.blocksRaycasts = true;
            fadeTween = panelGroup.DOFade(1f, 0.25f).SetEase(Ease.OutQuad).SetLink(gameObject);

            if (animatedContent != null)
            {
                animatedContent.localScale = Vector3.one * 0.8f;
                scaleTween = animatedContent.DOScale(1f, 0.4f).SetEase(Ease.OutBack).SetLink(gameObject);
            }

            if (glowImage != null)
            {
                Color glow = style.Color;
                glow.a = 0.35f + 0.4f * style.Intensity;
                glowImage.color = glow;
                glowImage.rectTransform.localRotation = Quaternion.identity;
                glowTween = glowImage.rectTransform
                    .DORotate(new Vector3(0f, 0f, -360f), 16f, RotateMode.FastBeyond360)
                    .SetEase(Ease.Linear)
                    .SetLoops(-1, LoopType.Restart)
                    .SetLink(gameObject);
            }

            if (itemImage != null)
                iconTween = itemImage.rectTransform.DOPunchScale(Vector3.one * 0.18f, 0.6f, 8, 0.6f)
                    .SetDelay(0.2f).SetLink(gameObject);

            if (itemPrice_value != null)
                priceTween = DOVirtual.Float(0f, item.MarketValue, 0.9f, v => itemPrice_value.text = FormatPrice(v))
                    .SetEase(Ease.OutQuad).SetDelay(0.25f).SetLink(gameObject);
        }

        public void Hide()
        {
            KillTweens();
            ApplyHidden();
        }

        private void ApplyHidden()
        {
            if (panelGroup == null) return;
            panelGroup.alpha = 0f;
            panelGroup.interactable = false;
            panelGroup.blocksRaycasts = false;
        }

        private static string FormatPrice(float value) =>
            value.ToString("F2", CultureInfo.InvariantCulture) + " $";

        private void HandleAgain() => AgainClicked?.Invoke();
        private void HandleBack() => BackClicked?.Invoke();

        private void KillTweens()
        {
            fadeTween?.Kill();
            scaleTween?.Kill();
            priceTween?.Kill();
            glowTween?.Kill();
            iconTween?.Kill();
        }

        private void OnDestroy()
        {
            KillTweens();
            if (againButton != null) againButton.onClick.RemoveListener(HandleAgain);
            if (backButton != null) backButton.onClick.RemoveListener(HandleBack);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (panelGroup == null) panelGroup = GetComponent<CanvasGroup>();
            if (animatedContent == null) animatedContent = transform.Find("ui_content_result") as RectTransform;

            foreach (Image image in GetComponentsInChildren<Image>(true))
            {
                if (itemImage == null && image.name.Contains("item")) itemImage = image;
                if (glowImage == null && image.name.Contains("glow")) glowImage = image;
            }
            foreach (TMP_Text text in GetComponentsInChildren<TMP_Text>(true))
            {
                if (itemName_value == null && text.name.Contains("item_name")) itemName_value = text;
                else if (itemRarity_value == null && text.name.Contains("item_rarity")) itemRarity_value = text;
                else if (itemPrice_value == null && text.name.Contains("item_price")) itemPrice_value = text;
            }
            foreach (Button button in GetComponentsInChildren<Button>(true))
            {
                string n = button.name.ToLowerInvariant();
                if (againButton == null && n.Contains("again")) againButton = button;
                if (backButton == null && n.Contains("back")) backButton = button;
            }
        }
#endif
    }
}
