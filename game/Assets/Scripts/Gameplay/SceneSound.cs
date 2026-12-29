using System;
using UnityEngine;

namespace EchoesNorth.Gameplay
{
    /// <summary>The background of a place: steady sounds, and calls of birds from changing directions.</summary>
    public sealed class SceneSound : MonoBehaviour
    {
        public GameController game = null!;
        public AudioSource[] steady = Array.Empty<AudioSource>();
        public AudioSource caller = null!;
        public AudioClip[] calls = Array.Empty<AudioClip>();
        public Vector2 secondsBetween = new Vector2(4, 11);

        private float[] _full = null!;
        private float _loud, _next = 2;

        private void Awake()
        {
            _full = Array.ConvertAll(steady, s => s.volume);
            foreach (var s in steady) s.volume = 0;
        }

        private void Update()
        {
            // Quieter under the menu, and it fades in instead of starting suddenly.
            _loud = Mathf.MoveTowards(_loud, game.State == GameState.Menu ? 0.5f : 1, Time.unscaledDeltaTime * 0.5f);
            for (var i = 0; i < steady.Length; i++) steady[i].volume = _full[i] * _loud;
            _next -= Time.deltaTime;
            if (_next > 0 || calls.Length == 0 || game.State == GameState.Menu) return;
            _next = UnityEngine.Random.Range(secondsBetween.x, secondsBetween.y);
            var way = Quaternion.Euler(0, UnityEngine.Random.Range(0, 360f), 0) * Vector3.forward;
            caller.transform.position = Camera.main.transform.position + way * UnityEngine.Random.Range(9, 24f) + Vector3.up * 4;
            caller.pitch = UnityEngine.Random.Range(0.94f, 1.06f);
            caller.PlayOneShot(calls[UnityEngine.Random.Range(0, calls.Length)], UnityEngine.Random.Range(0.5f, 1f));
        }
    }
}
