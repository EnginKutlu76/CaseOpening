using CaseOpening.Data;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseOpening.UI
{
    public sealed class ItemCardUI : MonoBehaviour
    {
        [SerializeField] private Image itemImage;
        [SerializeField] private Image rarityBar;
        [SerializeField] private TMP_Text itemName_value;

        public void Bind(ItemData item, Color rarityColor)
        {
            if (item == null) return;

            if (itemImage != null)
            {
                itemImage.sprite = item.Icon;
                itemImage.preserveAspect = true;
                itemImage.raycastTarget = false;
                itemImage.maskable = true; // Required so RectMask2D can clip roulette cards.
            }

            if (itemName_value != null)
            {
                itemName_value.text = item.DisplayName;
                itemName_value.raycastTarget = false;
                itemName_value.maskable = true;
            }

            if (rarityBar != null)
            {
                rarityBar.color = rarityColor;
                rarityBar.raycastTarget = false;
                rarityBar.maskable = true;
            }
        }

        public void PlayWinPulse()
        {
            transform.DOKill(true);
            transform.DOPunchScale(Vector3.one * 0.12f, 0.55f, 6, 0.8f).SetLink(gameObject);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (itemImage == null) itemImage = transform.Find("ui_image_item_value")?.GetComponent<Image>();
            if (rarityBar == null) rarityBar = transform.Find("ui_image_rarity_value")?.GetComponent<Image>();
            if (itemName_value == null) itemName_value = GetComponentInChildren<TMP_Text>(true);
        }
#endif
    }
}
