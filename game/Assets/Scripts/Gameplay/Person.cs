using UnityEngine;

namespace EchoesNorth.Gameplay
{
    /// <summary>Plays the right movement for what a character is doing. It only shows and never decides.</summary>
    [RequireComponent(typeof(Animator))]
    public sealed class Person : MonoBehaviour
    {
        private static readonly int SpeedId = Animator.StringToHash("Speed"), TalkingId = Animator.StringToHash("Talking"),
            SeatedId = Animator.StringToHash("Seated"), WritingId = Animator.StringToHash("Writing"), OffsetId = Animator.StringToHash("Offset");

        private Animator _animator = null!;
        private Vector3 _last;
        private float _speed;

        /// <summary>Metres per second, smoothed.</summary>
        public float Pace => _speed;
        public bool Talking { set => _animator.SetBool(TalkingId, value); }
        public bool Writing { set => _animator.SetBool(WritingId, value); }
        public bool Seated { set => _animator.SetBool(SeatedId, value); }

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            // People in a queue must not all move in step.
            _animator.SetFloat(OffsetId, Mathf.Repeat(transform.position.x * 3.7f + transform.position.z * 1.3f, 1f));
            _last = transform.position;
        }

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0) return;
            var step = transform.position - _last;
            _last = transform.position;
            step.y = 0;
            // A jump to a new place, such as loading a save, is not a run.
            var now = step.magnitude > 0.5f ? 0 : step.magnitude / Time.deltaTime;
            _speed = Mathf.Lerp(_speed, now, 1 - Mathf.Exp(-12 * Time.deltaTime));
            _animator.SetFloat(SpeedId, _speed);
        }
    }
}
