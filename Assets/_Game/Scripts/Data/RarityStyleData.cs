using System;
using System.Collections.Generic;
using CaseOpening.Interfaces;
using UnityEngine;

namespace CaseOpening.Data
{
    // Open/Closed: a new rarity look is data, not code.
    [CreateAssetMenu(fileName = "RarityStyles", menuName = "Case Opening/Rarity Styles")]
    public sealed class RarityStyleData : ScriptableObject, IRarityStyleProvider
    {
        [Serializable]
        private sealed class Entry
        {
            [SerializeField] private ItemRarity rarity;
            [SerializeField] private Color color = Color.white;
            [SerializeField] private AudioClip winClip;
            [SerializeField, Range(0f, 1f)] private float intensity = 0.2f;

            public ItemRarity Rarity => rarity;
            public RarityStyle ToStyle() => new RarityStyle(color, winClip, intensity);
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        private Dictionary<ItemRarity, RarityStyle> lookup;

        public RarityStyle GetStyle(ItemRarity rarity)
        {
            if (lookup == null) BuildLookup();
            return lookup.TryGetValue(rarity, out RarityStyle style) ? style : RarityStyle.Default;
        }

        private void BuildLookup()
        {
            lookup = new Dictionary<ItemRarity, RarityStyle>();
            for (int i = 0; i < entries.Count; i++)
                if (entries[i] != null) lookup[entries[i].Rarity] = entries[i].ToStyle();
        }

        private void OnEnable() => lookup = null;
        private void OnValidate() => lookup = null;
    }
}
