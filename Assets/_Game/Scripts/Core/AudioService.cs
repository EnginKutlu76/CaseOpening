using CaseOpening.Data;
using CaseOpening.Interfaces;
using UnityEngine;

namespace CaseOpening.Core
{
    // Round-robin voice pool so rapid roulette ticks never cut the win jingle.
    public sealed class AudioService : MonoBehaviour, IAudioService
    {
        [SerializeField] private AudioLibrary library;
        [SerializeField, Range(0f, 1f)] private float masterVolume = 1f;
        [SerializeField, Min(2)] private int voiceCount = 8;

        private AudioSource[] voices;
        private int nextVoice;

        private void Awake()
        {
            voices = new AudioSource[voiceCount];
            for (int i = 0; i < voiceCount; i++)
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                voices[i] = source;
            }
        }

        public void Play(SfxId id, float pitch = 1f)
        {
            if (library == null) return;
            if (library.TryGet(id, out AudioClip clip, out float volume))
                Play(clip, volume, pitch);
        }

        public void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null || voices == null) return;
            AudioSource source = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            source.Stop();
            source.clip = clip;
            source.volume = Mathf.Clamp01(volume * masterVolume);
            source.pitch = pitch;
            source.Play();
        }
    }
}
