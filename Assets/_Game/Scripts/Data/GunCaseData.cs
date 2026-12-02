using System;
using System.Collections.Generic;
using CaseOpening.Interfaces;
using UnityEngine;

namespace CaseOpening.Data
{
    // The weapon case: no roulette, one 3D weapon comes straight out of the chest.
    // Adding a weapon is data only: add an entry, assign the model and a material.
    [CreateAssetMenu(fileName = "GunCaseData", menuName = "Case Opening/Gun Case")]
    public sealed class GunCaseData : ScriptableObject
    {
        [Serializable]
        public sealed class Weapon
        {
            [SerializeField] private string displayName = "Weapon";
            [SerializeField] private ItemRarity rarity = ItemRarity.MilSpec;
            [SerializeField] private GameObject prefab;
            [SerializeField] private Material material;
            [SerializeField, Min(0f)] private float marketValue = 10f;
            [SerializeField, Min(0f)] private float weight = 1f;
            [Tooltip("Leave on for long weapons: the longest side is laid horizontally. Turn off for upright things such as grenades.")]
            [SerializeField] private bool autoOrient = true;
            [Tooltip("Extra rotation if the model still faces the wrong way.")]
            [SerializeField] private Vector3 eulerOffset;
            [SerializeField, Range(0.2f, 2f)] private float sizeMultiplier = 1f;

            public string DisplayName => displayName;
            public ItemRarity Rarity => rarity;
            public GameObject Prefab => prefab;
            public Material Material => material;
            public float MarketValue => marketValue;
            public float Weight => weight;
            public bool AutoOrient => autoOrient;
            public Vector3 EulerOffset => eulerOffset;
            public float SizeMultiplier => sizeMultiplier;
            public bool IsDroppable => prefab != null && weight > 0f;
        }

        [SerializeField] private string displayName = "GUN CASE";
        [SerializeField] private RarityStyleData rarityStyles;
        [Tooltip("The chest model is shared with the Gold Case. This color is multiplied onto it.")]
        [SerializeField] private Color caseTint = new Color(0.42f, 0.62f, 0.5f, 1f);
        [SerializeField] private List<Weapon> weapons = new List<Weapon>();

        public string DisplayName => displayName;
        public RarityStyleData RarityStyles => rarityStyles;
        public Color CaseTint => caseTint;
        public IReadOnlyList<Weapon> Weapons => weapons;

        // Weighted pick. Returns null when nothing can drop.
        public Weapon Roll(IRandomSource random)
        {
            float total = 0f;
            for (int i = 0; i < weapons.Count; i++)
                if (weapons[i] != null && weapons[i].IsDroppable) total += weapons[i].Weight;
            if (total <= 0f) return null;

            float pick = random.Value * total;
            Weapon last = null;
            for (int i = 0; i < weapons.Count; i++)
            {
                Weapon weapon = weapons[i];
                if (weapon == null || !weapon.IsDroppable) continue;
                last = weapon;
                pick -= weapon.Weight;
                if (pick < 0f) return weapon;
            }
            return last;
        }
    }
}
