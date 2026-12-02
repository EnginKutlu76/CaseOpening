using System.Globalization;
using CaseOpening.Data;
using CaseOpening.Interfaces;
using CaseOpening.UI;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseOpening.Core
{
    // Second case. Flow: Idle -> Opening (3D chest animation) -> Showcase (weapon on display) -> Again | Back.
    // There is no roulette: one weapon comes straight out of the chest. The screen is built at runtime
    // from copies of the existing buttons and texts, so it never needs changes to the scene.
    public sealed class GunCaseController : MonoBehaviour
    {
        private enum State { Idle, Opening, Showcase }

        private static readonly Vector2 StageSize = new Vector2(1400f, 900f);
        private static readonly Vector2 StagePosition = new Vector2(0f, 60f);

        private CaseOpeningController gold;
        private GunCaseData data;

        private IRandomSource random;
        private IAudioService audioPlayer;
        private CaseOpenEffects effects;

        private RectTransform root;
        private CanvasGroup rootGroup;
        private Image glow;
        private GunCaseStage stage;
        private FireworksUI fireworks;
        private TMP_Text titleText;
        private TMP_Text nameText;
        private TMP_Text rarityText;
        private TMP_Text priceText;
        private CanvasGroup revealGroup;
        private Button openButton;
        private Button againButton;
        private Button backButton;
        private CaseTabsUI tabs;

        private Tween fadeTween;
        private Tween glowSpinTween;
        private Tween glowFadeTween;
        private Tween priceTween;

        private GunCaseData.Weapon current;
        private RarityStyle currentStyle;
        private State state;
        private int mode; // 0 = first case, 1 = gun case
        private bool built;

        public void Initialize(CaseOpeningController goldCase, GunCaseData caseData)
        {
            gold = goldCase;
            data = caseData;
        }

        private void Start()
        {
            built = TryBuild();
            if (!built) enabled = false;
        }

        // ---------- Build ----------

        private bool TryBuild()
        {
            if (gold == null || data == null) return false;

            Canvas canvas = gold.GetComponentInParent<Canvas>();
            if (canvas == null) return Fail("no Canvas");
            Transform canvasRoot = canvas.transform;

            Transform main = UiClone.FindDeep(canvasRoot, "ui_group_main");
            Button openTemplate = UiClone.FindDeep(canvasRoot, "ui_button_open")?.GetComponent<Button>();
            Button greyTemplate = UiClone.FindDeep(canvasRoot, "ui_button_skip")?.GetComponent<Button>();
            Button againTemplate = UiClone.FindDeep(canvasRoot, "ui_button_again")?.GetComponent<Button>();
            Button backTemplate = UiClone.FindDeep(canvasRoot, "ui_button_back")?.GetComponent<Button>();
            TMP_Text textTemplate = UiClone.FindDeep(canvasRoot, "ui_text_case_name_value")?.GetComponent<TMP_Text>();
            Image glowTemplate = UiClone.FindDeep(canvasRoot, "ui_image_case_glow")?.GetComponent<Image>();
            GameObject chestObject = GameObject.Find("CaseRoot");

            if (main == null || openTemplate == null || greyTemplate == null || againTemplate == null ||
                backTemplate == null || textTemplate == null || glowTemplate == null || chestObject == null)
                return Fail("a scene object it copies is missing (ui_group_main, buttons, texts, glow or CaseRoot)");

            random = new UnityRandomSource();
            audioPlayer = FindFirstObjectByType<AudioService>();
            effects = FindFirstObjectByType<CaseOpenEffects>();

            // ---- Screen ----
            root = UiClone.NewRect(main, "ui_group_gun");
            UiClone.Stretch(root);
            rootGroup = root.gameObject.AddComponent<CanvasGroup>();
            rootGroup.blocksRaycasts = true;

            glow = Instantiate(glowTemplate, root);
            glow.gameObject.name = "ui_image_gun_glow";
            glow.rectTransform.localRotation = Quaternion.identity;
            UiClone.Center(glow.rectTransform, new Vector2(1000f, 1000f), StagePosition);
            glow.raycastTarget = false;

            stage = GunCaseStage.Create((RectTransform)root, chestObject.transform, StageSize, data.CaseTint);
            ((RectTransform)stage.transform).anchoredPosition = StagePosition;

            fireworks = FireworksUI.Create(root, root.childCount);

            titleText = UiClone.CloneText(textTemplate, root, "ui_text_gun_case_name", data.DisplayName, 56, Color.white,
                new Vector2(760f, 90f), new Vector2(0f, -330f));
            openButton = UiClone.CloneButton(openTemplate, root, "ui_button_gun_open", "OPEN CASE",
                new Vector2(560f, 150f), new Vector2(0f, -400f));

            RectTransform reveal = UiClone.NewRect(root, "ui_group_gun_reveal");
            UiClone.Stretch(reveal);
            revealGroup = reveal.gameObject.AddComponent<CanvasGroup>();
            nameText = UiClone.CloneText(textTemplate, reveal, "ui_text_gun_name_value", "WEAPON", 64, Color.white,
                new Vector2(1100f, 90f), new Vector2(0f, -290f));
            rarityText = UiClone.CloneText(textTemplate, reveal, "ui_text_gun_rarity_value", "RARITY", 44, Color.white,
                new Vector2(800f, 64f), new Vector2(0f, -352f));
            priceText = UiClone.CloneText(textTemplate, reveal, "ui_text_gun_price_value", "0.00 $", 48,
                new Color(1f, 0.82f, 0.25f, 1f), new Vector2(800f, 64f), new Vector2(0f, -408f));
            againButton = UiClone.CloneButton(againTemplate, reveal, "ui_button_gun_again", "AGAIN",
                new Vector2(400f, 100f), new Vector2(-230f, -485f));
            backButton = UiClone.CloneButton(backTemplate, reveal, "ui_button_gun_back", "BACK",
                new Vector2(400f, 100f), new Vector2(230f, -485f));

            tabs = new CaseTabsUI(main, openTemplate, greyTemplate, gold.DisplayName, data.DisplayName);
            tabs.Highlight(0);

            openButton.onClick.AddListener(Open);
            againButton.onClick.AddListener(HandleAgain);
            backButton.onClick.AddListener(HandleBack);
            tabs.Selected += SelectMode;

            HideReveal();
            root.gameObject.SetActive(false);
            return true;
        }

        private bool Fail(string reason)
        {
            Debug.LogWarning("Gun case is disabled: " + reason + ".");
            return false;
        }

        // ---------- Switching ----------

        private void Update()
        {
            if (!built) return;
            bool canSwitch = gold.IsIdle && (mode == 0 || state == State.Idle);
            tabs.SetAvailable(canSwitch, Time.unscaledDeltaTime);
        }

        private void SelectMode(int newMode)
        {
            bool canSwitch = gold.IsIdle && (mode == 0 || state == State.Idle);
            if (newMode == mode || !canSwitch) return;

            audioPlayer?.Play(SfxId.Click);
            mode = newMode;
            tabs.Highlight(mode);

            if (mode == 1)
            {
                gold.SetVisible(false);
                root.gameObject.SetActive(true);
                rootGroup.alpha = 0f;
                fadeTween?.Kill();
                fadeTween = rootGroup.DOFade(1f, 0.3f).SetLink(gameObject);
                EnterIdle();
            }
            else
            {
                StopGlow();
                stage.ResetStage();
                root.gameObject.SetActive(false);
                gold.SetVisible(true);
            }
        }

        // ---------- Flow ----------

        private void Open()
        {
            if (state != State.Idle) return;

            current = data.Roll(random);
            if (current == null)
            {
                Debug.LogWarning("Gun case has no weapon that can drop. Check GunCaseData.");
                return;
            }
            currentStyle = data.RarityStyles != null ? data.RarityStyles.GetStyle(current.Rarity) : RarityStyle.Default;

            state = State.Opening;
            openButton.gameObject.SetActive(false);
            titleText.gameObject.SetActive(false);
            StopGlow();
            SetGlowAlpha(0.2f);
            audioPlayer?.Play(SfxId.Click);
            audioPlayer?.Play(SfxId.ChestOpen);

            stage.PlayOpen(current, currentStyle.Color, HandleBurst, HandleShowcase);
        }

        // The lid is open and the weapon shoots out.
        private void HandleBurst()
        {
            if (state != State.Opening) return;

            effects?.PlayWinBurst(currentStyle.Color, Mathf.Max(0.5f, currentStyle.Intensity));
            fireworks?.Launch(stage.transform.position);

            if (currentStyle.WinClip != null) audioPlayer?.Play(currentStyle.WinClip);
            else audioPlayer?.Play(SfxId.Win);

            Color glowColor = currentStyle.Color;
            glowColor.a = 0f;
            glow.color = glowColor;
            glow.rectTransform.localScale = Vector3.one * 0.4f;
            glow.rectTransform.DOScale(1f, 0.7f).SetEase(Ease.OutBack).SetLink(gameObject);
            glowFadeTween = glow.DOFade(0.45f + 0.4f * currentStyle.Intensity, 0.5f).SetLink(gameObject);
            glowSpinTween = glow.rectTransform
                .DORotate(new Vector3(0f, 0f, -360f), 18f, RotateMode.FastBeyond360)
                .SetEase(Ease.Linear).SetLoops(-1, LoopType.Restart).SetLink(gameObject);
        }

        // The weapon is on display: show its name, rarity and price.
        private void HandleShowcase()
        {
            if (state != State.Opening) return;
            state = State.Showcase;

            nameText.text = current.DisplayName.ToUpperInvariant();
            rarityText.text = current.Rarity.ToString().ToUpperInvariant();
            rarityText.color = currentStyle.Color;
            priceText.text = FormatPrice(0f);

            revealGroup.gameObject.SetActive(true);
            revealGroup.alpha = 0f;
            revealGroup.interactable = true;
            revealGroup.blocksRaycasts = true;
            revealGroup.DOKill();
            revealGroup.DOFade(1f, 0.35f).SetLink(gameObject);

            nameText.rectTransform.DOKill();
            nameText.rectTransform.localScale = Vector3.one * 0.7f;
            nameText.rectTransform.DOScale(1f, 0.45f).SetEase(Ease.OutBack).SetLink(gameObject);

            priceTween?.Kill();
            priceTween = DOVirtual.Float(0f, current.MarketValue, 0.9f, v => priceText.text = FormatPrice(v))
                .SetEase(Ease.OutQuad).SetLink(gameObject);
        }

        private void HandleAgain()
        {
            if (state != State.Showcase) return;
            audioPlayer?.Play(SfxId.Again);
            HideReveal();
            stage.ResetStage();
            state = State.Idle;
            Open();
        }

        private void HandleBack()
        {
            if (state != State.Showcase) return;
            audioPlayer?.Play(SfxId.Back);
            EnterIdle();
        }

        private void EnterIdle()
        {
            state = State.Idle;
            HideReveal();
            stage.ResetStage();
            titleText.gameObject.SetActive(true);
            openButton.gameObject.SetActive(true);

            StopGlow();
            glow.rectTransform.localScale = Vector3.one;
            glow.color = new Color(1f, 0.82f, 0.25f, 0.25f);
            glowFadeTween = glow.DOFade(0.6f, 1.6f).SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
            glowSpinTween = glow.rectTransform
                .DORotate(new Vector3(0f, 0f, 360f), 24f, RotateMode.FastBeyond360)
                .SetEase(Ease.Linear).SetLoops(-1, LoopType.Restart).SetLink(gameObject);
        }

        // ---------- Helpers ----------

        private void HideReveal()
        {
            priceTween?.Kill();
            revealGroup.DOKill();
            revealGroup.alpha = 0f;
            revealGroup.interactable = false;
            revealGroup.blocksRaycasts = false;
            revealGroup.gameObject.SetActive(false);
        }

        private void StopGlow()
        {
            glowSpinTween?.Kill();
            glowFadeTween?.Kill();
            glow.rectTransform.DOKill();
            glow.DOKill();
        }

        private void SetGlowAlpha(float alpha)
        {
            Color c = glow.color;
            c.a = alpha;
            glow.color = c;
        }

        private static string FormatPrice(float value) =>
            value.ToString("F2", CultureInfo.InvariantCulture) + " $";

        private void OnDestroy()
        {
            fadeTween?.Kill();
            priceTween?.Kill();
            if (!built) return;
            if (openButton != null) openButton.onClick.RemoveListener(Open);
            if (againButton != null) againButton.onClick.RemoveListener(HandleAgain);
            if (backButton != null) backButton.onClick.RemoveListener(HandleBack);
            if (tabs != null) tabs.Selected -= SelectMode;
        }
    }
}
