using CaseOpening.Data;

namespace CaseOpening.Interfaces
{
    public interface IDropService
    {
        ItemData Roll(CaseData caseData);
    }
}
