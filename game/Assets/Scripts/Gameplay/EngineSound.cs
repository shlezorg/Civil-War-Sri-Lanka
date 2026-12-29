using UnityEngine;

namespace EchoesNorth.Gameplay
{
    /// <summary>An engine that ticks over when the vehicle stands and works when it moves.</summary>
    public sealed class EngineSound : MonoBehaviour
    {
        public AudioSource idle = null!, drive = null!;
        public float volume = 0.7f, fullSpeed = 5;

        private Vector3 _last;
        private float _work;

        private void Awake() => _last = transform.position;

        private void Update()
        {
            if (Time.deltaTime <= 0) return;
            var moved = (transform.position - _last).magnitude;
            _last = transform.position;
            // A jump to a new place, such as loading a save, is not driving.
            var speed = moved > 2 ? 0 : moved / Time.deltaTime;
            _work = Mathf.MoveTowards(_work, Mathf.Clamp01(speed / fullSpeed), Time.deltaTime * 1.2f);
            idle.volume = volume * (1 - _work);
            drive.volume = volume * _work;
            drive.pitch = 0.75f + 0.35f * _work;
        }
    }
}
