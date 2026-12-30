using System.Collections.Generic;
using UnityEngine;

namespace EchoesNorth.Gameplay
{
    /// <summary>People who walk behind somebody, each on the same path, so they never go through a wall.</summary>
    public sealed class Followers
    {
        private const float PointEvery = 0.35f, Between = 1.25f;

        private readonly List<Vector3> _path = new List<Vector3>();
        private Transform[] _people = System.Array.Empty<Transform>();
        private float _speed;

        public bool Any => _people.Length > 0;
        public IReadOnlyList<Transform> People => _people;

        /// <summary>The first person in the list walks closest to the leader. They pass the given places first, such as a gate.</summary>
        public void Begin(Transform[] people, Vector3 leader, float speed, params Vector3[] through)
        {
            _people = people;
            _speed = speed;
            _path.Clear();
            for (var i = people.Length - 1; i >= 0; i--) _path.Add(people[i].position);
            foreach (var place in through) _path.Add(new Vector3(place.x, 0, place.z));
            _path.Add(new Vector3(leader.x, 0, leader.z));
        }

        public void Stop()
        {
            _people = System.Array.Empty<Transform>();
            _path.Clear();
        }

        /// <summary>Brings everybody to a place at once, one behind the other.</summary>
        public void Gather(Vector3 place, Vector3 away)
        {
            place.y = 0;
            for (var i = 0; i < _people.Length; i++) _people[i].position = place + away.normalized * (Between * (i + 1));
            Begin(_people, place, _speed);
        }

        public void Tick(Vector3 leader)
        {
            if (!Any) return;
            leader.y = 0;
            if ((_path[_path.Count - 1] - leader).magnitude > PointEvery) _path.Add(leader);
            for (var i = 0; i < _people.Length; i++) Walk(_people[i], Between * (i + 1), leader);
        }

        /// <summary>Walks along the path until only the given distance is left to the leader.</summary>
        private void Walk(Transform who, float behind, Vector3 leader)
        {
            var next = _path.Count - 1;
            for (var i = 0; i < _path.Count; i++)
                if ((_path[i] - who.position).sqrMagnitude < (_path[next] - who.position).sqrMagnitude) next = i;
            var left = 0f;
            for (var i = next; i < _path.Count - 1; i++) left += (_path[i + 1] - _path[i]).magnitude;
            left += (leader - _path[_path.Count - 1]).magnitude;
            if (left <= behind) return;
            var goal = _path[Mathf.Min(next + 1, _path.Count - 1)];
            var way = goal - who.position;
            way.y = 0;
            if (way.magnitude < 0.02f) return;
            // Somebody far behind hurries a little.
            var step = Mathf.Min(_speed * (left > behind + 2 ? 1.25f : 1) * Time.deltaTime, way.magnitude);
            who.position += way.normalized * step;
            who.rotation = Quaternion.RotateTowards(who.rotation, Quaternion.LookRotation(way), 300 * Time.deltaTime);
        }
    }
}
