using UnityEngine;
using UnityEngine.UI;

namespace CaseOpening.UI
{
    // Circular magnifier over the middle of the strip. It shows a second, zoomed copy of
    // the cards inside a round mask. Built at runtime, so no scene setup or art is needed.
    internal sealed class RouletteLens
    {
        private const int TextureSize = 512;

        private static Sprite discSprite;
        private static Sprite ringSprite;

        private readonly RectTransform mask;
        private readonly RectTransform window;
        private readonly RectTransform rim;

        // Parent for the zoomed card copies. Mirror the strip position onto it.
        public RectTransform Content { get; }

        public RouletteLens(RectTransform viewport, Color fillColor, Color rimColor)
        {
            if (discSprite == null) discSprite = CreateCircle(0f);
            if (ringSprite == null) ringSprite = CreateCircle(0.985f);

            Transform parent = viewport.parent;

            mask = CreateRect(parent, "ui_lens_roulette");
            AddImage(mask, discSprite, fillColor);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            window = CreateRect(mask, "ui_viewport_lens");
            Content = CreateRect(window, "ui_content_lens");

            rim = CreateRect(parent, "ui_image_lens_rim");
            AddImage(rim, ringSprite, rimColor);

            // Above the normal strip, below the indicator line.
            mask.SetSiblingIndex(viewport.GetSiblingIndex() + 1);
            rim.SetSiblingIndex(mask.GetSiblingIndex() + 1);
        }

        public void Layout(RectTransform viewport, RectTransform source, float diameter, float zoom)
        {
            Vector3 center = viewport.parent.InverseTransformPoint(viewport.TransformPoint(viewport.rect.center));
            Place(mask, new Vector2(diameter, diameter));
            Place(rim, new Vector2(diameter, diameter));
            mask.localPosition = center;
            rim.localPosition = center;

            Place(window, viewport.rect.size);
            window.localScale = new Vector3(zoom, zoom, 1f);

            Content.anchorMin = source.anchorMin;
            Content.anchorMax = source.anchorMax;
            Content.pivot = source.pivot;
            Content.sizeDelta = source.sizeDelta;
            Content.anchoredPosition = source.anchoredPosition;
        }

        private static void Place(RectTransform rect, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
        }

        private static RectTransform CreateRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void AddImage(RectTransform rect, Sprite sprite, Color color)
        {
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
        }

        // Anti-aliased white disc (innerRadius = 0) or ring (innerRadius = 0..1 of the radius).
        private static Sprite CreateCircle(float innerRadius)
        {
            var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };

            var pixels = new Color32[TextureSize * TextureSize];
            float half = TextureSize * 0.5f;
            float radius = half - 1f;
            for (int y = 0; y < TextureSize; y++)
            {
                for (int x = 0; x < TextureSize; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - distance + 0.5f);
                    if (innerRadius > 0f) alpha *= Mathf.Clamp01(distance - radius * innerRadius + 0.5f);
                    pixels[y * TextureSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, TextureSize, TextureSize), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }
    }
}
