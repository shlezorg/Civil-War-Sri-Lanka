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

        public bool PatientFollowing => _follow != null;
        public bool PatientInShade => Vector3.Distance(patient.position, shade.position) < 2.4f;

        private void Awake()
        {
            _patientStart = patient.position;
            _busStart = bus.position;
        }

        public void Show(bool patientHelped, bool barrierOpen)
        {
            _follow = null;
            _open = barrierOpen;
            patient.position = patientHelped ? shade.position : _patientStart;
            bus.position = barrierOpen ? _busStart + Vector3.forward * 22f : _busStart;
            barrierArm.localRotation = barrierOpen ? Raised : Quaternion.identity;
        }

        public void LeadPatient(Transform leader) => _follow = leader;

        public void SettlePatient()
        {
            _follow = null;
            patient.position = shade.position;
        }

        public void OpenBarrier() => _open = true;

        public bool InReach(Transform who, Transform target) => Flat(who.position - target.position).magnitude < Reach;

        public void Tick()
        {
            if (_follow != null)
            {
                var gap = Flat(_follow.position - patient.position);
                if (gap.magnitude > 1.3f)
                {
                    patient.position += gap.normalized * Mathf.Min(2.4f * Time.deltaTime, gap.magnitude - 1.3f);
                    patient.rotation = Quaternion.LookRotation(gap);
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
