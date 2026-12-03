using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CaseOpening.UI
{
    // Extra eye candy for the gun case, built entirely from generated sprites (no assets needed):
    //  - Charge:  energy sparks get sucked into the chest while it shakes
    //  - Burst:   bright core flash, shockwave rings, light streaks and a shower of sparks/stars
    //  - Twinkle: stars keep popping around the weapon while it is on display
    public sealed class GunCaseFlair : MonoBehaviour
    {
        private static readonly Color Gold = new Color(1f, 0.82f, 0.25f, 1f);

        private Sprite softSprite;
        private Sprite ringSprite;
        private Sprite starSprite;
        private Vector2 center;
        private Color tint = Color.white;
        private float power = 1f;
        private Tween chargeTween;
        private Tween twinkleTween;
        private float chargeStart;

        public static GunCaseFlair Create(RectTransform parent, Vector2 center)
        {
            var go = new GameObject("ui_group_gun_flair", typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            UiClone.Stretch(rect);

            var flair = go.AddComponent<GunCaseFlair>();
            flair.center = center;
            flair.BuildSprites();
            return flair;
        }

        // ---------- Public ----------

        public void StartCharge(Color color)
        {
            StopCharge();
            tint = color;
            tint.a = 1f;
            chargeStart = Time.time;
            chargeTween = DOVirtual.DelayedCall(0.03f, SpawnChargeSparks)
                .SetLoops(-1).SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }

        public void Burst(Color color, float intensity)
        {
            StopCharge();
            power = Mathf.Clamp(intensity, 0.5f, 2f);
            color.a = 1f;
            Color hot = Color.Lerp(color, Color.white, 0.55f);

            SpawnCoreFlash();
            SpawnPillar(hot, 280f, 1500f, 0.9f);
            SpawnPillar(Color.white, 100f, 1500f, 0.6f);

            for (int i = 0; i < 3; i++) SpawnRing(i, i == 0 ? Color.white : hot);

            int streaks = 10 + Mathf.RoundToInt(6f * power);
            for (int i = 0; i < streaks; i++) SpawnStreak(hot);

            int sparks = Mathf.RoundToInt(80f * power);
            for (int i = 0; i < sparks; i++)
            {
                float roll = Random.value;
                Color c = roll < 0.35f ? color : roll < 0.6f ? hot : roll < 0.8f ? Color.white : Gold;
                SpawnSpark(c);
            }
        }

        public void StartTwinkle(Color color, float intensity)
        {
            StopTwinkle();
            tint = color;
            tint.a = 1f;
            power = Mathf.Clamp(intensity, 0.5f, 2f);
            float interval = Mathf.Lerp(0.16f, 0.08f, Mathf.InverseLerp(0.5f, 2f, power));
            twinkleTween = DOVirtual.DelayedCall(interval, SpawnTwinkle)
                .SetLoops(-1).SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }

        // Stops all loops and removes every leftover particle.
        public void Stop()
        {
            StopCharge();
            StopTwinkle();
            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);
        }

        // ---------- Effects ----------

        private void SpawnCoreFlash()
        {
            Image core = Spawn(softSprite, Color.white, new Vector2(520f, 520f), center);
            RectTransform rt = core.rectTransform;
            rt.localScale = Vector3.one * 0.2f;

            Sequence s = DOTween.Sequence().SetLink(core.gameObject);
            s.Append(rt.DOScale(6f * (0.8f + 0.2f * power), 0.45f).SetEase(Ease.OutCubic));
            s.Join(core.DOFade(0f, 0.45f).SetEase(Ease.InQuad));
            s.OnComplete(() => Destroy(core.gameObject));
        }

        // A column of light that shoots up out of the chest.
        private void SpawnPillar(Color color, float width, float height, float life)
        {
            Image beam = Spawn(softSprite, new Color(color.r, color.g, color.b, 0f), new Vector2(width, height), center);
            RectTransform rt = beam.rectTransform;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = center + Vector2.down * 60f;
            rt.localScale = new Vector3(0.2f, 0.15f, 1f);

            Sequence s = DOTween.Sequence().SetLink(beam.gameObject);
            s.Append(beam.DOFade(0.95f, 0.05f));
            s.Join(rt.DOScale(Vector3.one, life * 0.35f).SetEase(Ease.OutExpo));
            s.Append(beam.DOFade(0f, life * 0.65f).SetEase(Ease.InQuad));
            s.Join(rt.DOScaleX(0.2f, life * 0.65f).SetEase(Ease.InQuad));
            s.OnComplete(() => Destroy(beam.gameObject));
        }

        private void SpawnRing(int index, Color color)
        {
            Image ring = Spawn(ringSprite, new Color(color.r, color.g, color.b, 0f), new Vector2(300f, 300f), center);
            RectTransform rt = ring.rectTransform;
            rt.localScale = Vector3.one * 0.15f;

            float delay = index * 0.12f;
            float grow = (3.2f + index * 1.2f) * (0.8f + 0.2f * power);

            Sequence s = DOTween.Sequence().SetLink(ring.gameObject);
            s.AppendInterval(delay);
            s.Append(ring.DOFade(0.95f, 0.05f));
            s.Join(rt.DOScale(grow, 0.9f).SetEase(Ease.OutCubic));
            s.Insert(delay + 0.1f, ring.DOFade(0f, 0.8f));
            s.OnComplete(() => Destroy(ring.gameObject));
        }

        private void SpawnStreak(Color color)
        {
            var size = new Vector2(Random.Range(24f, 54f), Random.Range(650f, 1000f));
            Image ray = Spawn(softSprite, new Color(color.r, color.g, color.b, 0f), size, center);
            RectTransform rt = ray.rectTransform;
            rt.pivot = new Vector2(0.5f, 0f); // grows outward from the center
            rt.anchoredPosition = center;
            rt.localRotation = Quaternion.Euler(0f, 0f, Random.value * 360f);
            rt.localScale = new Vector3(1f, 0.1f, 1f);

            Sequence s = DOTween.Sequence().SetLink(ray.gameObject);
            s.Append(ray.DOFade(0.85f, 0.05f));
            s.Join(rt.DOScaleY(1f, 0.45f).SetEase(Ease.OutCubic));
            s.Append(ray.DOFade(0f, 0.35f));
            s.OnComplete(() => Destroy(ray.gameObject));
        }

        private void SpawnSpark(Color color)
        {
            bool star = Random.value < 0.35f;
            float size = Random.Range(14f, 40f) * (star ? 1.6f : 1f);
            Image spark = Spawn(star ? starSprite : softSprite, color, new Vector2(size, size), center);
            RectTransform rt = spark.rectTransform;

            float angle = Random.value * Mathf.PI * 2f;
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.8f);
            float distance = Random.Range(250f, 900f) * (0.8f + 0.2f * power);
            float gravity = Random.Range(120f, 380f);
            float duration = Random.Range(0.9f, 1.7f);
            float spin = Random.Range(-360f, 360f);
            Vector2 origin = center;

            DOVirtual.Float(0f, 1f, duration, t =>
            {
                float travel = 1f - (1f - t) * (1f - t) * (1f - t); // ease-out
                rt.anchoredPosition = origin + dir * (distance * travel) + Vector2.down * (gravity * t * t);
                rt.localScale = Vector3.one * (1f - 0.5f * t);
                rt.localRotation = Quaternion.Euler(0f, 0f, spin * t);
                Color c = spark.color;
                c.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
                spark.color = c;
            }).SetEase(Ease.Linear).SetLink(spark.gameObject).OnComplete(() => Destroy(spark.gameObject));
        }

        // The longer the charge runs, the more (and bigger) sparks are pulled in.
        private void SpawnChargeSparks()
        {
            float heat = Mathf.Clamp01((Time.time - chargeStart) / 1f);
            int count = 1 + Mathf.RoundToInt(heat * 3f);
            for (int i = 0; i < count; i++) SpawnChargeSpark(heat);
        }

        private void SpawnChargeSpark(float heat)
        {
            float angle = Random.value * Mathf.PI * 2f;
            float radius = Random.Range(380f, 760f);
            Vector2 start = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.75f) * radius;
            Color color = Random.value < 0.5f ? tint : Color.Lerp(tint, Color.white, 0.6f);
            float size = Random.Range(10f, 24f) * (1f + 0.8f * heat);

            Image spark = Spawn(softSprite, color, new Vector2(size, size), start);
            RectTransform rt = spark.rectTransform;
            Vector2 target = center;
            float duration = Random.Range(0.3f, 0.55f);

            DOVirtual.Float(0f, 1f, duration, t =>
            {
                rt.anchoredPosition = Vector2.Lerp(start, target, t * t);
                rt.localScale = Vector3.one * (1f - 0.5f * t);
                Color c = spark.color;
                c.a = 0.2f + 0.8f * t;
                spark.color = c;
            }).SetEase(Ease.Linear).SetLink(spark.gameObject).OnComplete(() => Destroy(spark.gameObject));
        }

        private void SpawnTwinkle()
        {
            Vector2 position = center + new Vector2(Random.Range(-520f, 520f), Random.Range(-260f, 300f));
            float size = Random.Range(34f, 84f);
            Color color = Random.value < 0.5f ? Color.white : Color.Lerp(tint, Color.white, 0.5f);

            Image star = Spawn(starSprite, color, new Vector2(size, size), position);
            RectTransform rt = star.rectTransform;
            rt.localScale = Vector3.zero;

            float life = Random.Range(0.6f, 1.1f);
            Sequence s = DOTween.Sequence().SetLink(star.gameObject);
            s.Append(rt.DOScale(1f, life * 0.45f).SetEase(Ease.OutBack));
            s.Join(rt.DOLocalRotate(new Vector3(0f, 0f, Random.Range(-90f, 90f)), life, RotateMode.FastBeyond360));
            s.Append(rt.DOScale(0f, life * 0.55f).SetEase(Ease.InQuad));
            s.OnComplete(() => Destroy(star.gameObject));
        }

        // ---------- Helpers ----------

        private void StopCharge()
        {
            chargeTween?.Kill();
            chargeTween = null;
        }

        private void StopTwinkle()
        {
            twinkleTween?.Kill();
            twinkleTween = null;
        }

        private Image Spawn(Sprite sprite, Color color, Vector2 size, Vector2 position)
        {
            var go = new GameObject("fx", typeof(RectTransform), typeof(Image));
            go.layer = gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;

            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        // ---------- Generated sprites ----------

        private void BuildSprites()
        {
            softSprite = MakeSprite(64, (x, y) =>
            {
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y));
                return a * a * (3f - 2f * a);
            });

            ringSprite = MakeSprite(128, (x, y) =>
            {
                float d = Mathf.Sqrt(x * x + y * y);
                return Mathf.Clamp01(1f - Mathf.Abs(d - 0.8f) / 0.12f);
            });

            starSprite = MakeSprite(96, (x, y) =>
            {
                float v = 1f - (Mathf.Sqrt(Mathf.Abs(x)) + Mathf.Sqrt(Mathf.Abs(y)));
                float star = Mathf.Clamp01(v * 2.5f);
                float glow = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y) * 3f);
                return Mathf.Max(star, glow);
            });
        }

        private static Sprite MakeSprite(int size, System.Func<float, float, float> alpha)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    byte a = (byte)(Mathf.Clamp01(alpha(nx, ny)) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false);

            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private void OnDestroy()
        {
            DestroySprite(softSprite);
            DestroySprite(ringSprite);
            DestroySprite(starSprite);
        }

        private static void DestroySprite(Sprite sprite)
        {
            if (sprite == null) return;
            Texture2D texture = sprite.texture;
            Destroy(sprite);
            if (texture != null) Destroy(texture);
        }
    }
}
