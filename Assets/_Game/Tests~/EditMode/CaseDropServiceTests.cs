using CaseOpening.Data;
using CaseOpening.Gameplay;
using CaseOpening.Interfaces;
using NUnit.Framework;
using UnityEngine;

namespace CaseOpening.Tests
{
    public sealed class CaseDropServiceTests
    {
        private sealed class FixedRandom : IRandomSource
        {
            private readonly float value;
            public FixedRandom(float value) { this.value = value; }
            public float Value => value;
            public int Range(int minInclusive, int maxExclusive) => minInclusive;
        }

        private static CaseData MakeCase(params (string name, float weight)[] drops)
        {
            var caseData = ScriptableObject.CreateInstance<CaseData>();
            var so = new UnityEditor.SerializedObject(caseData);
            var list = so.FindProperty("drops");
            list.arraySize = drops.Length;
            for (int i = 0; i < drops.Length; i++)
            {
                var item = ScriptableObject.CreateInstance<ItemData>();
                item.name = drops[i].name;
                var e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("item").objectReferenceValue = item;
                e.FindPropertyRelative("weight").floatValue = drops[i].weight;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return caseData;
        }

        [Test]
        public void LowRoll_ReturnsFirstItem()
        {
            var service = new CaseDropService(new FixedRandom(0.01f));
            Assert.AreEqual("common", service.Roll(MakeCase(("common", 90f), ("rare", 10f))).name);
        }

        [Test]
        public void HighRoll_ReturnsRareItem()
        {
            var service = new CaseDropService(new FixedRandom(0.95f));
            Assert.AreEqual("rare", service.Roll(MakeCase(("common", 90f), ("rare", 10f))).name);
        }

        [Test]
        public void RollOfExactlyOne_DoesNotThrow()
        {
            var service = new CaseDropService(new FixedRandom(1f));
            Assert.AreEqual("rare", service.Roll(MakeCase(("common", 90f), ("rare", 10f))).name);
        }

        [Test]
        public void EmptyCase_Throws()
        {
            var service = new CaseDropService(new FixedRandom(0.5f));
            Assert.Throws<System.InvalidOperationException>(() => service.Roll(MakeCase()));
        }
    }
}
