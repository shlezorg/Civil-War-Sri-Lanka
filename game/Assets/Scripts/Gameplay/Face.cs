using System.Linq;
using UnityEngine;

namespace EchoesNorth.Gameplay
{
    /// <summary>Moves the jaw and lips with the voice, and blinks. It runs after the body movement of the same frame.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class Face : MonoBehaviour
    {
        /// <summary>One bone of the face, how it lies at rest, and the sideways direction it turns around.</summary>
        private sealed class Part
        {
            private readonly Transform _bone;
            private readonly Quaternion _rest;
            private readonly Vector3 _place, _sideways, _down;

            public Part(Transform person, Transform bone)
            {
                _bone = bone;
                _rest = bone.localRotation;
                _place = bone.localPosition;
                _sideways = bone.parent.InverseTransformDirection(person.right);
                _down = bone.parent.InverseTransformVector(Vector3.down);
            }

            public void Turn(float degrees) => _bone.localRotation = Quaternion.AngleAxis(degrees, _sideways) * _rest;
            public void Lower(float metres) => _bone.localPosition = _place + _down * metres;
        }

        public Voice voice = null!;
        public float jawDegrees = 6.5f, lidDrop = 0.0098f;

        private Part? _jaw;
        private Part[] _upperLids = null!, _lowerLids = null!;
        private float _open, _nextBlink, _blink = 1;

        /// <summary>True while this person says the line that is heard.</summary>
        public bool Speaking { get; set; }

        private void Awake()
        {
            var bones = GetComponentsInChildren<Transform>();
            Part[] Find(string end) => bones.Where(b => b.name.EndsWith(end)).Select(b => new Part(transform, b)).ToArray();
            _jaw = Find("MJaw").FirstOrDefault();
            _upperLids = Find("EyeBlinkTop");
            _lowerLids = Find("EyeBlinkBottom");
            _nextBlink = Random.Range(0.5f, 5);
        }

        private void LateUpdate()
        {
            _open = Mathf.Lerp(_open, Speaking && voice != null ? voice.Loudness : 0, 1 - Mathf.Exp(-25 * Time.deltaTime));
            _jaw?.Turn(_open * jawDegrees);

            _nextBlink -= Time.deltaTime;
            if (_nextBlink < 0)
            {
                _nextBlink = Random.Range(2.2f, 6);
                _blink = 0;
            }
            _blink = Mathf.Min(1, _blink + Time.deltaTime / 0.18f);
            var shut = Mathf.Sin(_blink * Mathf.PI);
            foreach (var lid in _upperLids) lid.Lower(shut * lidDrop);
            foreach (var lid in _lowerLids) lid.Lower(-shut * lidDrop * 0.15f);
        }
    }
}
