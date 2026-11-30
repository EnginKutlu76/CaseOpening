using CaseOpening.Data;
using UnityEngine;

namespace CaseOpening.Interfaces
{
    public interface IAudioService
    {
        void Play(SfxId id, float pitch = 1f);
        void Play(AudioClip clip, float volume = 1f, float pitch = 1f);
    }
}
