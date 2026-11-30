using System;
using System.Collections.Generic;
using UnityEngine;

namespace CaseOpening.Data
{
    [CreateAssetMenu(fileName = "AudioLibrary", menuName = "Case Opening/Audio Library")]
    public sealed class AudioLibrary : ScriptableObject
    {
        [Serializable]
        private sealed class Entry
        {
            [SerializeField] private SfxId id;
            [SerializeField] private AudioClip clip;
            [SerializeField, Range(0f, 1f)] private float volume = 1f;

            public SfxId Id => id;
            public AudioClip Clip => clip;
            public float Volume => volume;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        private Dictionary<SfxId, Entry> lookup;

        public bool TryGet(SfxId id, out AudioClip clip, out float volume)
        {
            if (lookup == null)
            {
                lookup = new Dictionary<SfxId, Entry>();
                for (int i = 0; i < entries.Count; i++)
                    if (entries[i] != null) lookup[entries[i].Id] = entries[i];
            }

            if (lookup.TryGetValue(id, out Entry entry) && entry.Clip != null)
            {
                clip = entry.Clip;
                volume = entry.Volume;
                return true;
            }

            clip = null;
            volume = 0f;
            return false;
        }

        private void OnEnable() => lookup = null;
        private void OnValidate() => lookup = null;
    }
}
