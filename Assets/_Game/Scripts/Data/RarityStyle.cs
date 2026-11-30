using UnityEngine;

namespace CaseOpening.Data
{
    // Immutable presentation values resolved for one rarity.
    public readonly struct RarityStyle
    {
        public static readonly RarityStyle Default = new RarityStyle(new Color(0.7f, 0.72f, 0.78f), null, 0.1f);

        public RarityStyle(Color color, AudioClip winClip, float intensity)
        {
            Color = color;
            WinClip = winClip;
            Intensity = intensity;
        }

        public Color Color { get; }
        public AudioClip WinClip { get; }
        // 0..1. Drives flash strength and screen shake for the win reveal.
        public float Intensity { get; }
    }
}
