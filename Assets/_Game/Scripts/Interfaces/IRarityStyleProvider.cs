using CaseOpening.Data;

namespace CaseOpening.Interfaces
{
    public interface IRarityStyleProvider
    {
        RarityStyle GetStyle(ItemRarity rarity);
    }
}
