using System;
using UnityEngine;

namespace EchoesNorth.Gameplay
{
    /// <summary>Plays a step each time a foot of the walking animation reaches the ground.</summary>
    [RequireComponent(typeof(Person))]
    public sealed class Footsteps : MonoBehaviour
    {
        /// <summary>A part of the scene with its own floor, such as a road or a boarded room.</summary>
        [Serializable]
        public struct Floor
        {
            public Bounds area;
            public AudioClip[] steps;
        }

        public AudioSource source = null!;
        public AudioClip[] steps = Array.Empty<AudioClip>();
        public Floor[] floors = Array.Empty<Floor>();

        private Person _person = null!;
        private Transform[] _feet = null!;
        private readonly float[] _low = { 1, 1 };
        private readonly bool[] _up = new bool[2];
        private int _last;

        public int Count { get; private set; }

        private void Awake()
        {
            _person = GetComponent<Person>();
            var body = GetComponent<Animator>();
            _feet = new[] { body.GetBoneTransform(HumanBodyBones.LeftFoot), body.GetBoneTransform(HumanBodyBones.RightFoot) };
        }

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0) return;
            for (var i = 0; i < 2; i++)
            {
                var height = _feet[i].position.y - transform.position.y;
                // The lowest point seen lately is the ankle with the foot flat on the ground.
                _low[i] = Mathf.Min(_low[i] + 0.02f * Time.deltaTime, height);
                if (height > _low[i] + 0.07f) _up[i] = true;
                else if (_up[i] && height < _low[i] + 0.035f)
                {
                    _up[i] = false;
                    if (_person.Pace > 0.4f) Play();
                }
            }
        }

        private void Play()
        {
            var clips = steps;
            foreach (var floor in floors)
                if (floor.area.Contains(transform.position)) clips = floor.steps;
            // Never the same recording twice in a row.
            _last = (_last + UnityEngine.Random.Range(1, clips.Length)) % clips.Length;
            source.pitch = UnityEngine.Random.Range(0.92f, 1.08f);
            source.PlayOneShot(clips[_last], UnityEngine.Random.Range(0.75f, 1f));
            Count++;
        }
    }
}
