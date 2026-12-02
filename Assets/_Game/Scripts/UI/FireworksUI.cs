using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CaseOpening.UI
{
    // Firework show drawn with UI images (the canvas is Screen Space Overlay, so 3D particles
    // would be hidden). Created at runtime by CaseOpenEffects, no scene setup needed.
    public sealed class FireworksUI : MonoBehaviour
    {
        private const int DotSize = 64;

        private static readonly Color[][] Palettes =
        {
            new[] { new Color(1f, 0.82f, 0.25f), new Color(1f, 0.55f, 0.1f), Color.white },
            new[] { new Color(0.4f, 0.8f, 1f), new Color(0.6f, 0.5f, 1f), Color.white },
            new[] { new Color(1f, 0.4f, 0.7f), new Color(1f, 0.75f, 0.3f), Color.white },
            new[] { new Color(0.5f, 1f, 0.6f), new Color(1f, 0.9f, 0.4f), Color.white },
        };

        private static Sprite dotSprite;

        [SerializeField, Range(1, 8)] private int rockets = 5;
        [SerializeField, Range(8, 60)] private int sparksPerBurst = 36;
        [SerializeField, Min(0.1f)] private float spread = 440f;     // horizontal range of the rockets
        [SerializeField, Min(0.1f)] private float burstRadius = 300f;
        [SerializeField, Min(0.1f)] private float gravity = 220f;
        [SerializeField, Min(0.2f)] private float sparkLife = 1.2f;

        public static FireworksUI Create(RectTransform parent, int siblingIndex)
        {
            var go = new GameObject("ui_effects_fireworks", typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, parent.childCount - 1));
            return go.AddComponent<FireworksUI>();
        }

        // worldOrigin: where the rockets start (the case).
        public void Launch(Vector3 worldOrigin)
        {
            Clear();
            Vector3 local = transform.InverseTransformPoint(worldOrigin);
            var origin = new Vector2(local.x, local.y);

            for (int i = 0; i < rockets; i++)
            {
                float x = Mathf.Lerp(-spread, spread, (i + 0.5f) / rockets) + Random.Range(-50f, 50f);
                Vector2 apex = origin + new Vector2(x, Random.Range(230f, 380f));
                Color[] palette = Palettes[Random.Range(0, Palettes.Length)];

                Image rocket = CreateDot("rocket", origin, 16f, new Color(1f, 0.9f, 0.6f, 1f));
                rocket.gameObject.SetActive(false);
                rocket.rectTransform
                    .DOAnchorPos(apex, 0.5f).SetDelay(i * 0.16f).SetEase(Ease.OutCubic).SetId(this)
                    .OnStart(() => rocket.gameObject.SetActive(true))
                    .OnComplete(() =>
                    {
                        Destroy(rocket.gameObject);
                        Explode(apex, palette);
                    });
            }
        }

        public void Clear()
        {
            DOTween.Kill(this);
            for (int i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);
        }

        private void Explode(Vector2 center, Color[] palette)
        {
            var sparks = new Image[sparksPerBurst];
            var directions = new Vector2[sparksPerBurst];
            var speeds = new float[sparksPerBurst];
            var colors = new Color[sparksPerBurst];

            for (int i = 0; i < sparksPerBurst; i++)
            {
                float angle = (i + Random.value * 0.6f) / sparksPerBurst * Mathf.PI * 2f;
                directions[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                speeds[i] = burstRadius * Random.Range(0.45f, 1f);
                colors[i] = palette[Random.Range(0, palette.Length)];
                sparks[i] = CreateDot("spark", center, Random.Range(9f, 18f), colors[i]);
            }

            var flash = CreateDot("flash", center, 150f, new Color(1f, 0.95f, 0.8f, 0.5f));
            flash.rectTransform.DOScale(1.6f, 0.25f).SetId(this);
            flash.DOFade(0f, 0.25f).SetId(this).OnComplete(() => Destroy(flash.gameObject));

            DOVirtual.Float(0f, 1f, sparkLife, t =>
                {
                    float travel = 1f - (1f - t) * (1f - t);   // fast start, slows down
                    Vector2 drop = Vector2.down * (gravity * t * t);
                    float alpha = 1f - t * t * t;               // stays bright, fades at the end
                    float size = Mathf.Lerp(1f, 0.25f, t);
                    for (int i = 0; i < sparks.Length; i++)
                    {
                        if (sparks[i] == null) continue;
                        sparks[i].rectTransform.anchoredPosition = center + directions[i] * (speeds[i] * travel) + drop;
                        sparks[i].rectTransform.localScale = Vector3.one * size;
                        Color c = colors[i];
                        c.a = alpha;
                        sparks[i].color = c;
                    }
                })
                .SetEase(Ease.Linear).SetId(this)
                .OnComplete(() =>
                {
                    for (int i = 0; i < sparks.Length; i++)
                        if (sparks[i] != null) Destroy(sparks[i].gameObject);
                });
        }

        private Image CreateDot(string objectName, Vector2 position, float size, Color color)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            go.layer = gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(size, size);
            rect.anchoredPosition = position;

            Image image = go.GetComponent<Image>();
            image.sprite = GetDot();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        // Soft round dot, generated once.
        private static Sprite GetDot()
        {
            if (dotSprite != null) return dotSprite;

            var texture = new Texture2D(DotSize, DotSize, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            var pixels = new Color32[DotSize * DotSize];
            float half = DotSize * 0.5f;
            for (int y = 0; y < DotSize; y++)
            {
                for (int x = 0; x < DotSize; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - half) * (x + 0.5f - half) + (y + 0.5f - half) * (y + 0.5f - half)) / half;
                    float a = Mathf.Clamp01(1f - d);
                    a = Mathf.Min(1f, a * 2.2f);               // bright core, soft edge
                    pixels[y * DotSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            dotSprite = Sprite.Create(texture, new Rect(0f, 0f, DotSize, DotSize), new Vector2(0.5f, 0.5f), 100f);
            dotSprite.hideFlags = HideFlags.DontSave;
            return dotSprite;
        }

        private void OnDestroy() => DOTween.Kill(this);
    }
}
