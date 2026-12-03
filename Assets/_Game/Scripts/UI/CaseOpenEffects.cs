using System;
using System.Collections.Generic;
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
        [Tooltip("How visible the opened chest stays behind the roulette while the slot is spinning (0 = hidden, 1 = fully visible).")]
        [SerializeField, Range(0f, 1f)] private float chestAlphaOnSpin = 1f;
        [Tooltip("Size of the opened chest while the slot spins (1 = normal, below 1 = smaller). Bigger = more of it peeks out around the roulette.")]
        [SerializeField, Range(0.4f, 2f)] private float chestScaleOnSpin = 0.8f;
        [Tooltip("How visible the opened chest stays behind the result panel once the spin is over.")]
        [SerializeField, Range(0f, 1f)] private float chestAlphaOnResult = 0.5f;

        [Header("Roulette")]
        [Tooltip("How visible the dark panels of the slot are (cards, magnifier, frame). 0 = fully transparent so the chest shows through, 1 = as in the scene.")]
        [SerializeField, Range(0f, 1f)] private float rouletteSlotAlpha = 0.3f;
        [Tooltip("Optional. Extra Images to make see-through even if they are not dark. Dark Images of the slot are found automatically.")]
        [SerializeField] private Image[] rouletteBackdrops;

        [Header("Screen")]
        [SerializeField] private Image flashImage;
        [SerializeField] private RectTransform shakeTarget;

        private const float DarkLimit = 0.25f;       // an Image tinted at most this bright counts as a dark panel
        private const float SweepInterval = 0.05f;

        private readonly Dictionary<Image, float> backdropAlpha = new Dictionary<Image, float>();
        private readonly HashSet<string> loggedBackdrops = new HashSet<string>();
        private readonly List<Image> sweepBuffer = new List<Image>();
        private readonly Vector3[] cornerBuffer = new Vector3[4];
        private RectTransform lensRect;
        private RectTransform lensRim;
        private RectTransform plate;
        private RectTransform plateGlow;
        private RectTransform plateChest;
        private Image plateGlowImage;
        private RawImage plateChestImage;
        private RawImage chestSource;
        private static Sprite circleSprite;
        private float nextSweep;
        private bool sweeping;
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

            // The chest stays visible while the slot spins, so it has to be drawn behind the roulette.
            if (caseGroup != null && rouletteGroup != null &&
                caseGroup.transform.parent == rouletteGroup.transform.parent &&
                caseGroup.transform.GetSiblingIndex() > rouletteGroup.transform.GetSiblingIndex())
                caseGroup.transform.SetSiblingIndex(rouletteGroup.transform.GetSiblingIndex());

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

        // While the slot is on screen the dark panels are swept continuously: the cards and the magnifier's
        // zoomed copy are created at runtime, so they have to be caught as they appear.
        private void LateUpdate()
        {
            if (!sweeping) return;
            SyncPlate();
            if (Time.unscaledTime < nextSweep) return;
            nextSweep = Time.unscaledTime + SweepInterval;
            SweepBackdrops();
        }

        // The magnifier draws a zoomed copy of the strip on top of the real strip. With see-through panels the
        // real strip would show through the circle and everything would look doubled (worst at the circle's edge).
        // So a round plate sits between the real strip and the magnifier. It repeats the glow and the chest inside
        // the circle, which is the only place they are visible anyway.
        private void EnsurePlate()
        {
            if (plate != null || rouletteGroup == null) return;

            foreach (RectTransform rect in rouletteGroup.GetComponentsInChildren<RectTransform>(true))
            {
                if (rect.name == "ui_lens_roulette") lensRect = rect;
                else if (rect.name == "ui_image_lens_rim") lensRim = rect;
            }
            if (lensRect == null) return;

            RectTransform shape = lensRim != null && lensRim.parent == lensRect.parent ? lensRim : lensRect;
            if (circleSprite == null) circleSprite = CreateCircleSprite();

            var go = new GameObject("ui_image_lens_plate", typeof(RectTransform), typeof(Image), typeof(Mask));
            go.layer = lensRect.gameObject.layer;
            plate = (RectTransform)go.transform;
            plate.SetParent(lensRect.parent, false);
            plate.SetSiblingIndex(lensRect.GetSiblingIndex()); // behind the magnifier, above the real strip
            plate.anchorMin = shape.anchorMin;
            plate.anchorMax = shape.anchorMax;
            plate.pivot = shape.pivot;
            plate.anchoredPosition = shape.anchoredPosition;
            plate.sizeDelta = shape.sizeDelta;
            plate.localScale = shape.localScale;

            Image bg = go.GetComponent<Image>();
            bg.sprite = circleSprite;
            bg.color = new Color(0.04f, 0.05f, 0.12f, 1f);
            bg.raycastTarget = false;
            go.GetComponent<Mask>().showMaskGraphic = true;

            plateGlowImage = NewPlateChild("plate_glow", typeof(Image)).GetComponent<Image>();
            plateGlow = plateGlowImage.rectTransform;
            plateGlowImage.raycastTarget = false;

            RawImage chestImage = NewPlateChild("plate_chest", typeof(RawImage)).GetComponent<RawImage>();
            plateChestImage = chestImage;
            plateChest = chestImage.rectTransform;
            chestImage.raycastTarget = false;

            if (caseVisual != null) chestSource = caseVisual.GetComponentInChildren<RawImage>(true);
        }

        private GameObject NewPlateChild(string childName, System.Type graphicType)
        {
            var child = new GameObject(childName, typeof(RectTransform), graphicType);
            child.layer = plate.gameObject.layer;
            child.transform.SetParent(plate, false);
            return child;
        }

        private void SyncPlate()
        {
            if (plate == null) return;

            if (caseGlow != null && plateGlowImage != null)
            {
                plateGlowImage.sprite = caseGlow.sprite;
                plateGlowImage.color = caseGlow.color;
                plateGlowImage.enabled = caseGlow.enabled && caseGroup != null && caseGroup.gameObject.activeInHierarchy;
                MatchWorldRect(plateGlow, caseGlow.rectTransform);
            }

            if (chestSource != null && plateChestImage != null)
            {
                plateChestImage.texture = chestSource.texture;
                plateChestImage.enabled = chestSource.texture != null && chestSource.gameObject.activeInHierarchy;
                Color c = Color.white;
                if (caseGroup != null) c.a = caseGroup.alpha;
                plateChestImage.color = c;
                MatchWorldRect(plateChest, chestSource.rectTransform);
            }
        }

        // Puts 'target' exactly over 'source' on screen, whatever the two are parented to.
        private void MatchWorldRect(RectTransform target, RectTransform source)
        {
            source.GetWorldCorners(cornerBuffer);
            float width = Vector3.Distance(cornerBuffer[0], cornerBuffer[3]);
            float height = Vector3.Distance(cornerBuffer[0], cornerBuffer[1]);
            Vector3 center = (cornerBuffer[0] + cornerBuffer[2]) * 0.5f;

            target.anchorMin = target.anchorMax = target.pivot = new Vector2(0.5f, 0.5f);
            target.SetPositionAndRotation(center, source.rotation);
            Vector3 scale = target.lossyScale;
            target.sizeDelta = new Vector2(width / Mathf.Max(0.0001f, scale.x), height / Mathf.Max(0.0001f, scale.y));
        }

        private static Sprite CreateCircleSprite()
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - d)));
                }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private void SweepBackdrops()
        {
            if (rouletteGroup == null) return;

            rouletteGroup.GetComponentsInChildren(true, sweepBuffer);
            for (int i = 0; i < sweepBuffer.Count; i++) MakeSeeThrough(sweepBuffer[i], false);

            if (rouletteBackdrops != null)
                for (int i = 0; i < rouletteBackdrops.Length; i++) MakeSeeThrough(rouletteBackdrops[i], true);

            if (backdropAlpha.Count > 600) PruneBackdrops();
        }

        private void MakeSeeThrough(Image image, bool force)
        {
            if (image == null) return;
            if (plate != null && image.transform.IsChildOf(plate)) return; // the plate is ours, never fade it

            Color c = image.color;
            if (!force && !(c.a > 0.01f && c.r <= DarkLimit && c.g <= DarkLimit && c.b <= DarkLimit)) return;

            // A Mask needs its graphic to cut the strip: hide the graphic instead of fading it.
            // It stays hidden at any alpha, otherwise this one big opaque panel would cover the whole chest;
            // the see-through look comes from the cards themselves.
            Mask mask = image.GetComponent<Mask>();
            if (mask != null)
            {
                mask.showMaskGraphic = false;
                return;
            }

            // Remember the alpha the scene gave it; if something sets it back up, take that as the new original.
            if (!backdropAlpha.TryGetValue(image, out float original)) original = c.a;
            else if (c.a > original + 0.005f) original = c.a;
            backdropAlpha[image] = original;

            float target = original * rouletteSlotAlpha;
            if (c.a > target + 0.005f)
            {
                c.a = target;
                image.color = c;
            }

            if (loggedBackdrops.Add(image.name))
                Debug.Log("CaseOpenEffects: made see-through: " + image.name);
        }

        private void PruneBackdrops()
        {
            var dead = new List<Image>();
            foreach (Image key in backdropAlpha.Keys) if (key == null) dead.Add(key);
            foreach (Image key in dead) backdropAlpha.Remove(key);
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
            // Coming back from an opening the chest is still visible: fade it up from where it is instead of blinking out first.
            float startAlpha = caseGroup != null && caseGroup.gameObject.activeSelf ? caseGroup.alpha : 0f;
            if (caseGroup != null) caseGroup.gameObject.SetActive(true);
            ResetCaseVisual();
            if (caseGroup != null)
            {
                caseGroup.alpha = startAlpha;
                FadeGroup(caseGroup, 1f, 0.35f);
            }
            PlayIdle();
        }

        public void ShowRoulette()
        {
            if (rouletteGroup == null) return;
            sweeping = true;
            EnsurePlate();
            if (plate != null) plate.gameObject.SetActive(true);
            SyncPlate();
            SweepBackdrops();
            rouletteGroup.transform.localScale = Vector3.one * 0.92f;
            rouletteGroup.transform.DOKill();
            rouletteGroup.transform.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetLink(gameObject);
            FadeGroup(rouletteGroup, 1f, 0.25f);
        }

        public void HideRoulette()
        {
            sweeping = false;
            if (plate != null) plate.gameObject.SetActive(false);
            if (rouletteGroup != null) FadeGroup(rouletteGroup, 0f, 0.2f);
        }

        // The spin is over and the reward panel is about to show: now the chest can step back.
        public void DimChestForResult()
        {
            if (caseGroup != null) FadeGroup(caseGroup, chestAlphaOnResult, 0.3f);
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
            // The opened chest stays on screen behind the roulette for the whole spin: it pops up bigger, no dimming.
            if (caseVisual != null) seq.Join(caseVisual.DOScale(chestScaleOnSpin, 0.25f).SetEase(Ease.OutBack));
            if (caseGroup != null) seq.Join(caseGroup.DOFade(chestAlphaOnSpin, 0.25f));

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