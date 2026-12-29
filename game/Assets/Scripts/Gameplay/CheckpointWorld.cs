using UnityEngine;

namespace EchoesNorth.Gameplay
{
    public enum Interaction { None, Teacher, Patient, Barrier }

    /// <summary>The moving parts of the checkpoint scene. It shows state and never decides it.</summary>
    public sealed class CheckpointWorld : MonoBehaviour
    {
        public Transform start = null!;
        public Transform teacher = null!;
        public Transform patient = null!;
        public Transform shade = null!;
        public Transform crank = null!;
        public Transform barrierArm = null!;
        public Transform bus = null!;

        private const float Reach = 2.2f;
        // The arm points left from its post, so a negative turn lifts it.
        private static readonly Quaternion Raised = Quaternion.Euler(0, 0, -75f);
        private Vector3 _patientStart, _busStart;
        private Transform? _follow;
        private bool _open;
        private Person _teacher = null!, _patient = null!;
        private Transform? _listener;

        public bool PatientFollowing => _follow != null;
        public bool PatientInShade => Vector3.Distance(patient.position, shade.position) < 2.4f;

        private void Awake()
        {
            _patientStart = patient.position;
            _busStart = bus.position;
            _teacher = teacher.GetComponent<Person>();
            _patient = patient.GetComponent<Person>();
        }

        public void Show(bool patientHelped, bool barrierOpen)
        {
            _follow = null;
            _open = barrierOpen;
            if (patientHelped) SettlePatient();
            else
            {
                patient.position = _patientStart;
                _patient.Seated = false;
            }
            bus.position = barrierOpen ? _busStart + Vector3.forward * 22f : _busStart;
            barrierArm.localRotation = barrierOpen ? Raised : Quaternion.identity;
        }

        public void LeadPatient(Transform leader) => _follow = leader;

        public void SettlePatient()
        {
            _follow = null;
            patient.SetPositionAndRotation(shade.position, shade.rotation);
            _patient.Seated = true;
        }

        /// <summary>The teacher speaks, and turns to the person she is speaking to.</summary>
        public void Talk(bool talking, Transform listener)
        {
            _teacher.Talking = talking;
            _listener = talking ? listener : null;
        }

        public void OpenBarrier() => _open = true;

        public bool InReach(Transform who, Transform target) => Flat(who.position - target.position).magnitude < Reach;

        public void Tick()
        {
            if (_listener != null)
                teacher.rotation = Quaternion.RotateTowards(teacher.rotation, Quaternion.LookRotation(Flat(_listener.position - teacher.position)), 180f * Time.deltaTime);
            if (_follow != null)
            {
                var gap = Flat(_follow.position - patient.position);
                if (gap.magnitude > 1.3f)
                {
                    patient.position += gap.normalized * Mathf.Min(1.7f * Time.deltaTime, gap.magnitude - 1.3f);
                    patient.rotation = Quaternion.RotateTowards(patient.rotation, Quaternion.LookRotation(gap), 240f * Time.deltaTime);
                }
            }
            if (!_open) return;
            barrierArm.localRotation = Quaternion.RotateTowards(barrierArm.localRotation, Raised, 40f * Time.deltaTime);
            if (Quaternion.Angle(barrierArm.localRotation, Raised) < 1f)
                bus.position = Vector3.MoveTowards(bus.position, _busStart + Vector3.forward * 22f, 5f * Time.deltaTime);
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
    }
}
