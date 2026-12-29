using System.Collections.Generic;
using EchoesNorth.Core;
using UnityEngine;

namespace EchoesNorth.Gameplay
{
    /// <summary>The checkpoint: a teacher, a sick man, a barrier and a bus.</summary>
    public sealed class CheckpointWorld : MissionWorld
    {
        public Transform teacher = null!;
        public Transform patient = null!;
        public Transform shade = null!;
        public Transform crank = null!;
        public Transform barrierArm = null!;
        public Transform bus = null!;
        public AudioSource barrierSound = null!;

        // The arm points left from its post, so a negative turn lifts it.
        private static readonly Quaternion Raised = Quaternion.Euler(0, 0, -75f);
        private Vector3 _patientStart, _busStart;
        private Transform? _follow, _listener;
        private bool _open;
        private Person _teacher = null!, _patient = null!;

        public bool PatientFollowing => _follow != null;

        private void Awake()
        {
            _patientStart = patient.position;
            _busStart = bus.position;
            _teacher = teacher.GetComponent<Person>();
            _patient = patient.GetComponent<Person>();
        }

        public override void Show(bool inMenu)
        {
            _follow = null;
            _open = Game.Done("barrier");
            if (Game.Done("patient")) SettlePatient();
            else
            {
                patient.position = _patientStart;
                _patient.Seated = false;
            }
            bus.position = _open ? _busStart + Vector3.forward * 22f : _busStart;
            barrierArm.localRotation = _open ? Raised : Quaternion.identity;
        }

        public override Thing? Near(Transform player)
        {
            if (Game.Available("talk") && InReach(player, teacher.position)) return new Thing("teacher", "ui.prompt.talk");
            if (Game.Available("patient") && !PatientFollowing && InReach(player, patient.position)) return new Thing("patient", "ui.prompt.help");
            if (Game.Available("barrier") && InReach(player, crank.position)) return new Thing("barrier", "ui.prompt.barrier");
            return null;
        }

        public override void Use(string thing, Transform player)
        {
            if (thing == "teacher") Game.Talk("teacher");
            else if (thing == "patient") _follow = player;
            else Game.Complete("barrier");
        }

        public override void ObjectiveDone(string objective)
        {
            if (objective == "patient") SettlePatient();
            if (objective != "barrier") return;
            _open = true;
            barrierSound.Play();
        }

        public override IEnumerable<Vector3> Targets
        {
            get
            {
                if (Game.Available("talk")) yield return teacher.position;
                else if (Game.Available("patient")) yield return PatientFollowing ? shade.position : patient.position;
                else if (Game.Available("barrier")) yield return crank.position;
            }
        }

        /// <summary>The teacher speaks, and turns to the person she is speaking to.</summary>
        public override void Speaking(DialogueNode? line, Transform player)
        {
            _teacher.Talking = line?.Speaker == "yogarani";
            _teacher.GetComponent<Face>().Speaking = line?.Speaker == "yogarani";
            player.GetComponent<Face>().Speaking = line?.Speaker == "nimal";
            _listener = line == null ? null : player;
        }

        public override void Tick(Transform player)
        {
            if (_listener != null) TurnTo(teacher, _listener.position);
            if (_follow != null)
            {
                WalkTo(patient, _follow.position, 1.7f, 1.3f);
                if (Game.State == GameState.Playing && InReach(patient, shade.position, 2.4f)) Game.Complete("patient");
            }
            if (!_open) return;
            barrierArm.localRotation = Quaternion.RotateTowards(barrierArm.localRotation, Raised, 40f * Time.deltaTime);
            if (Quaternion.Angle(barrierArm.localRotation, Raised) < 1f)
                bus.position = Vector3.MoveTowards(bus.position, _busStart + Vector3.forward * 22f, 5f * Time.deltaTime);
        }

        private void SettlePatient()
        {
            _follow = null;
            patient.SetPositionAndRotation(shade.position, shade.rotation);
            _patient.Seated = true;
        }
    }
}
