using System;
using Unity.Cinemachine;
using UnityEngine;

namespace EchoesNorth.Gameplay
{
    /// <summary>The film at the start of a mission: one moving camera, and one shot for each line of the narrator.</summary>
    public sealed class OpeningFilm : MonoBehaviour
    {
        [Serializable]
        public struct Shot
        {
            public Vector3 from, to, lookFrom, lookTo;
            public float angle;
            /// <summary>0 is night and 1 is the light at the edge of the day.</summary>
            public float light;
            public bool patrol;
        }

        public Shot[] shots = Array.Empty<Shot>();
        public CinemachineCamera view = null!;
        public GameObject wideLand = null!;
        [Tooltip("Things made to be seen from the ground only.")]
        public GameObject[] hidden = Array.Empty<GameObject>();
        public Transform patrol = null!;
        public Vector3 patrolFrom, patrolWay;
        public float patrolSpeed = 8, thinFog = 0.0026f;

        private const float FadeSeconds = 0.7f;
        private int _shot = -1;
        private float _time, _length, _fog;

        public bool Running => _shot >= 0;
        /// <summary>The number of the shot, from 0, and how long it has run.</summary>
        public int Current => _shot;
        public float Seconds => _time;
        public float Light => shots[_shot].light;
        public float Darkness => !Running ? 0 : Mathf.Clamp01(1 - Mathf.Min(_time, _length - _time) / FadeSeconds);

        private void Awake()
        {
            _fog = RenderSettings.fogDensity;
            Stop();
        }

        public void Play(int shot, float seconds)
        {
            if (!Running) Cut();
            _shot = Mathf.Clamp(shot, 0, shots.Length - 1);
            _time = 0;
            _length = seconds;
            Set(true);
            patrol.gameObject.SetActive(shots[_shot].patrol);
            Move();
            // A new shot is a cut. Without this, the camera would fly from one to the next.
            view.PreviousStateIsValid = false;
        }

        private static void Cut()
        {
            if (Camera.main != null) Camera.main.GetComponent<CinemachineBrain>().ResetState();
        }

        public void Stop()
        {
            if (Running) Cut();
            _shot = -1;
            Set(false);
            patrol.gameObject.SetActive(false);
        }

        private void Set(bool film)
        {
            view.gameObject.SetActive(film);
            wideLand.SetActive(film);
            foreach (var thing in hidden) thing.SetActive(!film);
            RenderSettings.fogDensity = film ? thinFog : _fog;
        }

        private void Update()
        {
            if (!Running) return;
            _time += Time.deltaTime;
            Move();
        }

        private void Move()
        {
            var shot = shots[_shot];
            var t = Mathf.Clamp01(_time / _length);
            var from = Vector3.Lerp(shot.from, shot.to, t);
            view.transform.SetPositionAndRotation(from, Quaternion.LookRotation(Vector3.Lerp(shot.lookFrom, shot.lookTo, t) - from));
            view.Lens.FieldOfView = shot.angle;
            patrol.position = patrolFrom + patrolWay.normalized * (patrolSpeed * _time);
        }
    }
}
