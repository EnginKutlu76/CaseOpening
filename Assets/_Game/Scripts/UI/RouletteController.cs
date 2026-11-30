using System;
using System.Collections.Generic;
using CaseOpening.Data;
using CaseOpening.Interfaces;
using DG.Tweening;
using UnityEngine;

namespace CaseOpening.UI
{
    public sealed class RouletteController : MonoBehaviour
    {
        [Header("Layout")]
        [SerializeField] private RectTransform content;
        [SerializeField] private ItemCardUI itemCardPrefab;
        [SerializeField] private RectTransform viewport;
        [SerializeField, Range(0.5f, 1.5f)] private float cardAspect = 0.9f;   // width / height
        [SerializeField, Range(0f, 0.3f)] private float spacingRatio = 0.06f;  // of card width

        [Header("Animation")]
        [SerializeField, Min(1f)] private float spinDuration = 8f;
        [SerializeField] private Ease spinEase = Ease.OutQuart;
        [SerializeField, Range(0f, 0.5f)] private float maxLandingOffset = 0.4f; // of card width

        [Header("Magnifier")]
        [SerializeField] private bool useLens = true;
        [SerializeField, Range(1f, 1.4f)] private float lensZoom = 1.15f;
        [SerializeField, Range(1.2f, 2f)] private float lensSize = 1.75f;       // diameter / card height
        [SerializeField, Range(0.2f, 1f)] private float outsideAlpha = 0.55f;   // cards outside the lens
        [SerializeField] private Color lensColor = new Color(0.07f, 0.1f, 0.22f, 1f); // keep opaque
        [SerializeField] private Color lensRimColor = new Color(1f, 0.82f, 0.25f, 0.6f);

        private readonly List<ItemCardUI> spawnedCards = new List<ItemCardUI>();
        private readonly List<ItemCardUI> lensCards = new List<ItemCardUI>();
        private RouletteLens lens;
        private IRarityStyleProvider styles;
        private Tween activeTween;
        private float startX;
        private float targetX;
        private float stride;
        private float viewportCenter;
        private int lastTickIndex;
        private int winnerIndex;
        private bool isSpinning;

        public event Action OnSpinCompleted;
        // Raised every time a card crosses the indicator. Argument: spin progress 0..1.
        public event Action<float> OnCardPassed;
        public bool IsSpinning => isSpinning;

        public void Initialize(IRarityStyleProvider styleProvider) => styles = styleProvider;

        // landingOffset is -1..1: where inside the winning card the strip stops.
        public void Build(IReadOnlyList<ItemData> items, int winner, float landingOffset)
        {
            if (content == null || viewport == null || itemCardPrefab == null)
                throw new InvalidOperationException("Roulette references are not assigned.");
            if (items == null || items.Count == 0)
                throw new ArgumentException("Roulette items are required.", nameof(items));
            if (winner < 0 || winner >= items.Count)
                throw new ArgumentOutOfRangeException(nameof(winner));

            Clear();
            Canvas.ForceUpdateCanvases();

            float cardHeight = viewport.rect.height;
            float cardWidth = Mathf.Max(1f, cardHeight * cardAspect);
            stride = cardWidth * (1f + spacingRatio);
            viewportCenter = viewport.rect.width * 0.5f;
            winnerIndex = winner;

            for (int i = 0; i < items.Count; i++)
                spawnedCards.Add(SpawnCard(content, items[i], i, cardWidth));

            content.anchorMin = new Vector2(0f, 0f);
            content.anchorMax = new Vector2(0f, 1f);
            content.pivot = new Vector2(0f, 0.5f);
            content.sizeDelta = new Vector2(items.Count * stride, 0f);
            content.anchoredPosition = Vector2.zero;

            BuildLens(items, cardWidth, cardHeight);

            float winnerCenter = winner * stride + cardWidth * 0.5f;
            float offsetPixels = Mathf.Clamp(landingOffset, -1f, 1f) * maxLandingOffset * cardWidth;
            startX = 0f;
            targetX = viewportCenter - winnerCenter + offsetPixels;
            lastTickIndex = CardIndexAt(startX);
        }

        private ItemCardUI SpawnCard(RectTransform parent, ItemData item, int index, float cardWidth)
        {
            Color rarityColor = styles != null ? styles.GetStyle(item.Rarity).Color : Color.white;
            ItemCardUI card = Instantiate(itemCardPrefab, parent);
            card.Bind(item, rarityColor);

            RectTransform rect = (RectTransform)card.transform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(cardWidth, 0f);
            rect.anchoredPosition = new Vector2(index * stride + cardWidth * 0.5f, 0f);
            return card;
        }

        private void BuildLens(IReadOnlyList<ItemData> items, float cardWidth, float cardHeight)
        {
            if (!viewport.TryGetComponent(out CanvasGroup stripGroup))
                stripGroup = viewport.gameObject.AddComponent<CanvasGroup>();
            stripGroup.alpha = useLens ? outsideAlpha : 1f;

            if (!useLens) return;
            if (lens == null) lens = new RouletteLens(viewport, lensColor, lensRimColor);
            lens.Layout(viewport, content, cardHeight * lensSize, lensZoom);

            for (int i = 0; i < items.Count; i++)
                lensCards.Add(SpawnCard(lens.Content, items[i], i, cardWidth));
        }

        public void Play()
        {
            if (isSpinning || spawnedCards.Count == 0) return;

            isSpinning = true;
            activeTween?.Kill();
            activeTween = content.DOAnchorPosX(targetX, spinDuration)
                .SetEase(spinEase)
                .OnUpdate(HandleUpdate)
                .OnComplete(CompleteSpin)
                .SetLink(gameObject);
        }

        public void Skip()
        {
            if (!isSpinning) return;
            activeTween?.Kill();
            content.anchoredPosition = new Vector2(targetX, content.anchoredPosition.y);
            CompleteSpin();
        }

        public void HighlightWinner()
        {
            PulseCard(spawnedCards, winnerIndex);
            PulseCard(lensCards, winnerIndex);
        }

        public void Clear()
        {
            activeTween?.Kill();
            isSpinning = false;
            DestroyCards(spawnedCards);
            DestroyCards(lensCards);
        }

        // Runs after the tween has moved the strip, so the magnified copy never lags behind.
        private void LateUpdate()
        {
            if (lens != null) lens.Content.anchoredPosition = content.anchoredPosition;
        }

        private static void PulseCard(List<ItemCardUI> cards, int index)
        {
            if (index >= 0 && index < cards.Count && cards[index] != null) cards[index].PlayWinPulse();
        }

        private static void DestroyCards(List<ItemCardUI> cards)
        {
            for (int i = 0; i < cards.Count; i++)
                if (cards[i] != null) Destroy(cards[i].gameObject);
            cards.Clear();
        }

        private void HandleUpdate()
        {
            float x = content.anchoredPosition.x;
            int index = CardIndexAt(x);
            if (index == lastTickIndex) return;

            lastTickIndex = index;
            OnCardPassed?.Invoke(Mathf.InverseLerp(startX, targetX, x));
        }

        private int CardIndexAt(float contentX) => Mathf.FloorToInt((viewportCenter - contentX) / stride);

        private void CompleteSpin()
        {
            isSpinning = false;
            OnSpinCompleted?.Invoke();
        }

        private void OnDestroy() => activeTween?.Kill();

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (content == null) content = transform.Find("ui_viewport_roulette/ui_content_roulette") as RectTransform;
            if (viewport == null) viewport = transform.Find("ui_viewport_roulette") as RectTransform;
            spinDuration = Mathf.Max(1f, spinDuration);
        }
#endif
    }
}
