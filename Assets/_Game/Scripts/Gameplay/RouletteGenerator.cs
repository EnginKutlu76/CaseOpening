using System;
using System.Collections.Generic;
using CaseOpening.Data;
using CaseOpening.Interfaces;

namespace CaseOpening.Gameplay
{
    // Creates presentation-only filler entries (weighted like the real drops, so rare
    // items stay rare on the strip). The actual winner comes from IDropService.
    public sealed class RouletteGenerator
    {
        private readonly IRandomSource random;

        public RouletteGenerator(IRandomSource randomSource)
        {
            random = randomSource ?? throw new ArgumentNullException(nameof(randomSource));
        }

        public IReadOnlyList<ItemData> CreateSequence(CaseData caseData, ItemData winner, int count, int winnerIndex)
        {
            if (caseData == null) throw new ArgumentNullException(nameof(caseData));
            if (winner == null) throw new ArgumentNullException(nameof(winner));
            if (count < 3) throw new ArgumentOutOfRangeException(nameof(count));
            if (winnerIndex < 0 || winnerIndex >= count) throw new ArgumentOutOfRangeException(nameof(winnerIndex));

            var items = new List<ItemData>();
            var weights = new List<float>();
            float total = 0f;
            foreach (CaseDropEntry entry in caseData.Drops)
            {
                if (entry == null || entry.Item == null || entry.Weight <= 0f) continue;
                items.Add(entry.Item);
                weights.Add(entry.Weight);
                total += entry.Weight;
            }

            if (items.Count == 0)
                throw new InvalidOperationException("Case has no valid items for roulette presentation.");

            var sequence = new List<ItemData>(count);
            for (int i = 0; i < count; i++)
                sequence.Add(i == winnerIndex ? winner : PickWeighted(items, weights, total));

            return sequence;
        }

        private ItemData PickWeighted(List<ItemData> items, List<float> weights, float total)
        {
            float roll = random.Value * total;
            float cumulative = 0f;
            for (int i = 0; i < items.Count; i++)
            {
                cumulative += weights[i];
                if (roll < cumulative) return items[i];
            }
            return items[items.Count - 1];
        }
    }
}
