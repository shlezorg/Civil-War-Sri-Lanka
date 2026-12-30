using System.Collections.Generic;
using System.Linq;
using EchoesNorth.Core;
using Unity.Cinemachine;
using UnityEngine;

namespace EchoesNorth.Gameplay
{
    /// <summary>Something the player can use, and the text key of the prompt for it.</summary>
    public sealed class Thing
    {
        public Thing(string id, string promptKey) { Id = id; PromptKey = promptKey; }
        public string Id { get; }
        public string PromptKey { get; }
    }

    /// <summary>
    /// The people and moving parts of one mission. It shows the state of the mission and asks the game for changes.
    /// It never decides whether an objective is complete.
    /// </summary>
    public abstract class MissionWorld : MonoBehaviour
    {
        public string missionId = "";
        public Transform start = null!;

        protected GameController Game { get; private set; } = null!;
        public void Attach(GameController game) => Game = game;

        /// <summary>Puts everything in place at once, for a new game, a loaded game or the menu.</summary>
        public abstract void Show(bool inMenu);
        /// <summary>What the player can use from here. Null when there is nothing.</summary>
        public abstract Thing? Near(Transform player);
        public abstract void Use(string thing, Transform player);
        /// <summary>Runs every frame, also in the menu.</summary>
        public abstract void Tick(Transform player);

        /// <summary>The conversation that opens the mission, if there is one.</summary>
        public virtual string? Opening => null;
        /// <summary>The conversation that is shown as a film: no buttons for each line, and it goes on by itself.</summary>
        public virtual string? Film => null;
        /// <summary>Called for every new line, and with null when nobody is speaking.</summary>
        public virtual void Speaking(DialogueNode? line, Transform player) { }
        public virtual void ConversationEnded(string dialogue) { }
        public virtual void ObjectiveDone(string objective) { }
        /// <summary>True while a scene plays and the player cannot walk.</summary>
        public virtual bool HoldsPlayer => false;
        /// <summary>How black the screen is, from 0 to 1, while time passes in the story.</summary>
        public virtual float Darkness => 0;
        public virtual float EndingSeconds => 5;
        public virtual string? HintKey => null;
        public virtual (int Done, int Of)? Progress => null;
        /// <summary>Places the current objective points to.</summary>
        public virtual IEnumerable<Vector3> Targets => Enumerable.Empty<Vector3>();

        public static bool InReach(Transform who, Vector3 target, float reach = 2.2f) => Flat(who.position - target).magnitude < reach;
        protected static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);

        /// <summary>Puts the camera beside two people who talk, on the side with more room, so that both faces are seen.</summary>
        protected static void FrameTalk(GameObject talkView, Transform player, Transform other)
        {
            var along = Flat(other.position - player.position).normalized;
            var middle = Flat(other.position + player.position) / 2;
            var eyes = middle + Vector3.up * 1.45f;
            var best = Vector3.zero;
            foreach (var side in new[] { 1f, -1f })
            {
                var way = (Vector3.Cross(Vector3.up, along) * side - along * 0.35f).normalized;
                var room = Physics.Raycast(eyes, way, out var hit, 2.7f) ? hit.distance : 2.7f;
                if (room > best.magnitude + 0.1f) best = way * room;
            }
            var far = Mathf.Max(best.magnitude - 0.25f, 0.9f);
            var from = eyes + best.normalized * far;
            talkView.transform.SetPositionAndRotation(from, Quaternion.LookRotation(middle + Vector3.up * 1.08f - from));
            talkView.GetComponent<CinemachineCamera>().Lens.FieldOfView = Mathf.Clamp(2 * Mathf.Atan(0.92f / far) * Mathf.Rad2Deg, 34, 66);
        }

        protected static void TurnTo(Transform who, Vector3 place, float degreesPerSecond = 180)
        {
            var way = Flat(place - who.position);
            if (way.sqrMagnitude > 0.01f)
                who.rotation = Quaternion.RotateTowards(who.rotation, Quaternion.LookRotation(way), degreesPerSecond * Time.deltaTime);
        }

        /// <summary>Walks straight to a place. Returns true on arrival.</summary>
        protected static bool WalkTo(Transform who, Vector3 place, float speed, float near = 0.03f)
        {
            var way = Flat(place - who.position);
            if (way.magnitude <= near) return true;
            who.position += way.normalized * Mathf.Min(speed * Time.deltaTime, way.magnitude - near * 0.9f);
            TurnTo(who, place, 300);
            return false;
        }
    }
}
