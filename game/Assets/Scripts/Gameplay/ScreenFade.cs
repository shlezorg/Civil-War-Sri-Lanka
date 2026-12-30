using System;
using UnityEngine;

namespace EchoesNorth.Gameplay
{
    /// <summary>The screen goes black, something changes, and the picture comes back.</summary>
    public sealed class ScreenFade
    {
        public const float DarkSeconds = 1.6f;
        private const float FadeSeconds = 0.9f;

        private float _time = -1;
        private Action? _whenDark;

        public bool Running => _time >= 0;
        public float Darkness => !Running ? 0
            : Mathf.Clamp01(Mathf.Min(_time / FadeSeconds, (2 * FadeSeconds + DarkSeconds - _time) / FadeSeconds));

        public void Begin(Action whenDark)
        {
            _time = 0;
            _whenDark = whenDark;
        }

        public void Stop()
        {
            _time = -1;
            _whenDark = null;
        }

        public void Tick()
        {
            if (!Running) return;
            _time += Time.deltaTime;
            if (_time > FadeSeconds && _whenDark is { } change)
            {
                _whenDark = null;
                change();
            }
            if (_time > 2 * FadeSeconds + DarkSeconds) _time = -1;
        }
    }
}
