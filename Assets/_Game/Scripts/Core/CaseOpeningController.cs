using System;
using CaseOpening.Data;
using CaseOpening.Gameplay;
using CaseOpening.Interfaces;
using CaseOpening.UI;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseOpening.Core
{
    // Composition root + game flow: Idle -> ChestOpening -> Spinning -> Result -> (Again | Back).
    // Rolling, audio, effects and views are separate collaborators.
    public sealed class CaseOpeningController : MonoBehaviour
    {
        private enum State { Idle, ChestOpening, Spinning, Result }

        [Header("Configuration")]
        [SerializeField] private CaseData caseData;
        [SerializeField] private RarityStyleData rarityStyles;
        [SerializeField, Min(10)] private int rouletteItemCount = 57;
        [SerializeField, Min(1)] private int winnerIndex = 48;
        [SerializeField, Min(0f)] private float resultDelay = 0.85f;

        [Header("Views")]
        [SerializeField] private RouletteController rouletteController;
        [SerializeField] private ResultPanelUI resultPanel;
        [SerializeField] private CaseOpenEffects effects;
        [SerializeField] private AudioService audioService;
        [SerializeField] private Button openButton;
        [SerializeField] private Button skipButton;
        [SerializeField] private TMP_Text caseName_value;
        [SerializeField] private Image caseImage;

        private IRandomSource random;
        private IDropService dropService;
        private RouletteGenerator rouletteGenerator;
        private IAudioService audioPlayer;
        private ItemData currentWinner;
        private State state;

        private void Awake()
        {
            random = new UnityRandomSource();
            dropService = new CaseDropService(random);
            rouletteGenerator = new RouletteGenerator(random);
            audioPlayer = audioService;

            rouletteController.Initialize(rarityStyles);
            resultPanel.Initialize(rarityStyles);

            rouletteController.OnSpinCompleted += HandleSpinCompleted;
            rouletteController.OnCardPassed += HandleCardPassed;
            resultPanel.AgainClicked += HandleAgain;
            resultPanel.BackClicked += HandleBack;

            // Runtime listeners only. Never wire Button OnClick in the Inspector.
            openButton.onClick.AddListener(OpenCase);
            skipButton.onClick.AddListener(SkipOpening);
        }

        private void Start()
        {
            if (caseData != null)
            {
                if (caseName_value != null) caseName_value.text = caseData.DisplayName;
                if (caseImage != null && caseData.CaseIcon != null) caseImage.sprite = caseData.CaseIcon;
            }
            EnterIdle(immediate: true);
        }

        public bool IsIdle => state == State.Idle;
        public string DisplayName => caseData != null ? caseData.DisplayName : "CASE";

        // Lets another case take over the screen. Only works while idle.
        public void SetVisible(bool visible)
        {
            if (state != State.Idle) return;
            if (visible)
            {
                EnterIdle(immediate: false);
                return;
            }
            effects?.HideCase();
            openButton.gameObject.SetActive(false);
        }

        // ---------- Flow ----------

        public void OpenCase()
        {
            if (state != State.Idle || caseData == null) return;

            state = State.ChestOpening;
            openButton.gameObject.SetActive(false);
            audioPlayer?.Play(SfxId.Click);
            audioPlayer?.Play(SfxId.ChestOpen);

            if (effects != null) effects.PlayChestOpen(BeginSpin);
            else BeginSpin();
        }

        private void BeginSpin()
        {
            try
            {
                currentWinner = dropService.Roll(caseData);
                int safeWinnerIndex = Mathf.Clamp(winnerIndex, 1, rouletteItemCount - 2);
                var sequence = rouletteGenerator.CreateSequence(caseData, currentWinner, rouletteItemCount, safeWinnerIndex);
                float landingOffset = random.Value * 2f - 1f;

                rouletteController.Build(sequence, safeWinnerIndex, landingOffset);
                effects?.ShowRoulette();
                if (caseName_value != null) caseName_value.gameObject.SetActive(false); // no "GOLD CASE" over the spin
                skipButton.gameObject.SetActive(true);
                state = State.Spinning;
                audioPlayer?.Play(SfxId.SpinStart);
                rouletteController.Play();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EnterIdle(immediate: false);
            }
        }

        private void SkipOpening()
        {
            if (state != State.Spinning) return;
            audioPlayer?.Play(SfxId.Click);
            rouletteController.Skip();
        }

        private void HandleCardPassed(float progress)
        {
            audioPlayer?.Play(SfxId.Tick, Mathf.Lerp(1.25f, 0.85f, progress));
        }

        private void HandleSpinCompleted()
        {
            if (state != State.Spinning) return;

            state = State.Result;
            skipButton.gameObject.SetActive(false);

            RarityStyle style = rarityStyles != null
                ? rarityStyles.GetStyle(currentWinner.Rarity)
                : RarityStyle.Default;

            rouletteController.HighlightWinner();
            effects?.PlayWinBurst(style.Color, style.Intensity);
            if (style.WinClip != null) audioPlayer?.Play(style.WinClip);
            else audioPlayer?.Play(SfxId.Win);

            DOVirtual.DelayedCall(resultDelay, ShowResult).SetLink(gameObject);
        }

        private void ShowResult()
        {
            if (state != State.Result) return;
            effects?.HideRoulette(); // strip and magnifier must not show behind the reward
            effects?.DimChestForResult(); // the chest stayed fully visible during the spin, now it steps back
            resultPanel.Show(currentWinner);
        }

        private void HandleAgain()
        {
            if (state != State.Result) return;
            audioPlayer?.Play(SfxId.Again);
            resultPanel.Hide();
            BeginSpin();
        }

        private void HandleBack()
        {
            if (state != State.Result) return;
            audioPlayer?.Play(SfxId.Back);
            resultPanel.Hide();
            EnterIdle(immediate: false);
        }

        private void EnterIdle(bool immediate)
        {
            state = State.Idle;
            rouletteController.Clear();
            resultPanel.Hide();
            skipButton.gameObject.SetActive(false);
            openButton.gameObject.SetActive(true);
            if (caseName_value != null) caseName_value.gameObject.SetActive(true);
            openButton.interactable = caseData != null;

            if (effects == null) return;
            if (immediate)
            {
                effects.SetIdleImmediate();
            }
            else
            {
                effects.HideRoulette();
                effects.ShowCase();
            }
        }

        private void OnDestroy()
        {
            if (rouletteController != null)
            {
                rouletteController.OnSpinCompleted -= HandleSpinCompleted;
                rouletteController.OnCardPassed -= HandleCardPassed;
            }
            if (resultPanel != null)
            {
                resultPanel.AgainClicked -= HandleAgain;
                resultPanel.BackClicked -= HandleBack;
            }
            if (openButton != null) openButton.onClick.RemoveListener(OpenCase);
            if (skipButton != null) skipButton.onClick.RemoveListener(SkipOpening);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (rouletteController == null) rouletteController = GetComponentInChildren<RouletteController>(true);
            if (resultPanel == null) resultPanel = GetComponentInChildren<ResultPanelUI>(true);
            if (effects == null) effects = GetComponentInChildren<CaseOpenEffects>(true);
            if (audioService == null) audioService = GetComponent<AudioService>();

            foreach (Button button in GetComponentsInChildren<Button>(true))
            {
                string buttonName = button.name.ToLowerInvariant();
                if (openButton == null && buttonName.Contains("open")) openButton = button;
                if (skipButton == null && buttonName.Contains("skip")) skipButton = button;
            }
            foreach (TMP_Text text in GetComponentsInChildren<TMP_Text>(true))
                if (caseName_value == null && text.name.Contains("case_name")) caseName_value = text;
            foreach (Image image in GetComponentsInChildren<Image>(true))
                if (caseImage == null && image.name == "ui_image_case") caseImage = image;

            winnerIndex = Mathf.Clamp(winnerIndex, 1, Mathf.Max(1, rouletteItemCount - 2));
        }
#endif
    }
}