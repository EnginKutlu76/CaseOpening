using CaseOpening.Data;
using UnityEngine;

namespace CaseOpening.Core
{
    // Adds the gun case next to the first case when the scene starts. It only needs the
    // GunCaseData asset in a Resources folder; delete that asset to turn the gun case off.
    internal static class GunCaseBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            var gold = Object.FindFirstObjectByType<CaseOpeningController>();
            var data = Resources.Load<GunCaseData>("GunCaseData");
            if (gold == null || data == null) return;

            var go = new GameObject("GunCase");
            go.AddComponent<GunCaseController>().Initialize(gold, data);
        }
    }
}
