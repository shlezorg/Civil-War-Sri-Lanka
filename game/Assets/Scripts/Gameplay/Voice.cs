using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoesNorth.Gameplay
{
    /// <summary>Speaks the lines of the story. A clip has the same name as the text key of its line.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class Voice : MonoBehaviour
    {
        public AudioClip[] lines = Array.Empty<AudioClip>();

        private readonly Dictionary<string, AudioClip> _byKey = new Dictionary<string, AudioClip>();
        private readonly float[] _wave = new float[512];
        private AudioSource _source = null!;

        /// <summary>How loud the voice is at this moment, from 0 to about 1. It moves the mouth of the speaker.</summary>
        public float Loudness { get; private set; }

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            foreach (var line in lines) _byKey[line.name] = line;
        }

        public bool Has(string key) => _byKey.ContainsKey(key);

        /// <summary>Says a line in place of the one before it. Returns its length in seconds, or 0 when it has no voice.</summary>
        public float Say(string key)
        {
            _source.Stop();
            if (!_byKey.TryGetValue(key, out var clip)) return 0;
            _source.clip = clip;
            _source.Play();
            return clip.length;
        }

        public void Stop() => _source.Stop();

        private void Update()
        {
            var goal = 0f;
            if (_source.isPlaying)
            {
                _source.GetOutputData(_wave, 0);
                var sum = 0f;
                foreach (var s in _wave) sum += s * s;
                goal = Mathf.Clamp01(Mathf.Sqrt(sum / _wave.Length) * 6);
            }
            // A mouth opens faster than it closes.
            Loudness = Mathf.MoveTowards(Loudness, goal, Time.deltaTime * (goal > Loudness ? 14 : 9));
        }
    }
}
