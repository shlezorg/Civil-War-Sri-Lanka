using System;
using UnityEngine;

namespace EchoesNorth.Gameplay
{
    /// <summary>Lamps that share one weak generator, so they all dip together.</summary>
    public sealed class Flicker : MonoBehaviour
    {
        public Light[] lamps = Array.Empty<Light>();
        [Range(0, 1)] public float depth = 0.25f;

        private float[] _full = null!;

        private void Awake() => _full = Array.ConvertAll(lamps, l => l.intensity);

        private void Update()
        {
            var slow = Mathf.PerlinNoise(Time.time * 0.8f, 3) * 0.5f;
            var dip = Mathf.Max(0, Mathf.PerlinNoise(Time.time * 3.1f, 17) - 0.62f) * 2.4f;
            var power = 1 - depth * Mathf.Clamp01(slow + dip);
            for (var i = 0; i < lamps.Length; i++) lamps[i].intensity = _full[i] * power;
        }
    }
}
