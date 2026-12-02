using System;
using UnityEngine;
using UnityEngine.UI;

namespace CaseOpening.UI
{
    // Tab row at the top of the screen to switch between cases. Fades out while a case is opening.
    public sealed class CaseTabsUI
    {
        private static readonly Color InactiveColor = new Color(1f, 1f, 1f, 0.8f);

        private readonly CanvasGroup group;
        private readonly Image[] visuals;
        private readonly Sprite activeSprite;
        private readonly Sprite inactiveSprite;

        public event Action<int> Selected;

        // orangeTemplate / greyTemplate are existing scene buttons; their look is copied.
        public CaseTabsUI(Transform parent, Button orangeTemplate, Button greyTemplate, params string[] labels)
        {
            activeSprite = UiClone.Visual(orangeTemplate)?.sprite;
            inactiveSprite = UiClone.Visual(greyTemplate)?.sprite;

            RectTransform container = UiClone.NewRect(parent, "ui_group_case_tabs");
            container.anchorMin = container.anchorMax = new Vector2(0.5f, 1f);
            container.pivot = new Vector2(0.5f, 1f);
            container.sizeDelta = new Vector2(1000f, 110f);
            container.anchoredPosition = new Vector2(0f, -28f);
            group = container.gameObject.AddComponent<CanvasGroup>();

            visuals = new Image[labels.Length];
            const float width = 440f;
            const float gap = 24f;
            float firstX = -(labels.Length - 1) * (width + gap) * 0.5f;

            for (int i = 0; i < labels.Length; i++)
            {
                int index = i; // captured per button
                Button button = UiClone.CloneButton(orangeTemplate, container, "ui_button_tab_" + i, labels[i],
                    new Vector2(width, 96f), new Vector2(firstX + i * (width + gap), 0f));
                button.onClick.AddListener(() => Selected?.Invoke(index));
                visuals[i] = UiClone.Visual(button);
            }
        }

        public void Highlight(int index)
        {
            for (int i = 0; i < visuals.Length; i++)
            {
                if (visuals[i] == null) continue;
                bool active = i == index;
                if (activeSprite != null && inactiveSprite != null) visuals[i].sprite = active ? activeSprite : inactiveSprite;
                visuals[i].color = active ? Color.white : InactiveColor;
            }
        }

        public void SetAvailable(bool available, float deltaTime)
        {
            group.alpha = Mathf.MoveTowards(group.alpha, available ? 1f : 0f, deltaTime * 4f);
            group.interactable = available;
            group.blocksRaycasts = available;
        }
    }
}
