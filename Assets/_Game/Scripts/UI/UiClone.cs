using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseOpening.UI
{
    // Runtime-built screens copy the look of buttons and texts that already exist in the scene,
    // so they always match the rest of the UI.
    internal static class UiClone
    {
        public static Transform FindDeep(Transform root, string objectName)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == objectName) return child;
            return null;
        }

        public static RectTransform NewRect(Transform parent, string objectName)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        public static void Center(RectTransform rect, Vector2 size, Vector2 position)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        // The visual child of a button is the first one (the root is an invisible raycast target).
        public static Image Visual(Button button) =>
            button != null && button.transform.childCount > 0 ? button.transform.GetChild(0).GetComponent<Image>() : null;

        public static Button CloneButton(Button template, Transform parent, string objectName, string label, Vector2 size, Vector2 position)
        {
            Button button = Object.Instantiate(template, parent);
            button.gameObject.name = objectName;
            button.gameObject.SetActive(true);
            Center((RectTransform)button.transform, size, position);

            TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
            {
                text.text = label;
                text.fontSizeMax = size.y * 0.36f;
            }
            return button;
        }

        public static TMP_Text CloneText(TMP_Text template, Transform parent, string objectName, string value,
            float fontSize, Color color, Vector2 size, Vector2 position)
        {
            TMP_Text text = Object.Instantiate(template, parent);
            text.gameObject.name = objectName;
            text.gameObject.SetActive(true);
            Center(text.rectTransform, size, position);

            text.text = value;
            text.enableAutoSizing = true;
            text.fontSize = fontSize;
            text.fontSizeMax = fontSize;
            text.fontSizeMin = fontSize * 0.4f;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center; // the template may be bottom/top aligned, which pushes the text out of its box
            text.raycastTarget = false;
            return text;
        }
    }
}
