using System;
using System.Collections.Generic;
using System.Linq;

namespace EchoesNorth.Core
{
    public sealed class ObjectiveDefinition
    {
        public string Id { get; set; } = "";
        public string Key { get; set; } = "";
        /// <summary>Objectives that must be complete before this one.</summary>
        public List<string> Requires { get; set; } = new List<string>();
    }

    public sealed class MissionDefinition
    {
        public string Id { get; set; } = "";
        public string TitleKey { get; set; } = "";
        public List<ObjectiveDefinition> Objectives { get; set; } = new List<ObjectiveDefinition>();
    }

    public enum CommandResult { Accepted, UnknownObjective, AlreadyComplete, RequirementsMissing }

    public enum MissionEventKind { ObjectiveCompleted, MissionCompleted }

    public readonly struct MissionEvent
    {
        public MissionEvent(MissionEventKind kind, string id) { Kind = kind; Id = id; }
        public MissionEventKind Kind { get; }
        public string Id { get; }
    }

    /// <summary>
    /// The only place mission state changes. Gameplay asks, this class decides, and listeners react.
    /// In multiplayer it will run on the host.
    /// </summary>
    public sealed class MissionAuthority
    {
        private readonly HashSet<string> _done = new HashSet<string>();

        public MissionAuthority(MissionDefinition mission, IEnumerable<string>? alreadyDone = null)
        {
            Mission = mission ?? throw new ArgumentNullException(nameof(mission));
            CheckDefinition(mission);
            foreach (var id in alreadyDone ?? Enumerable.Empty<string>())
                if (Find(id) != null) _done.Add(id);
        }

        public event Action<MissionEvent>? Changed;
        public MissionDefinition Mission { get; }
        public bool IsComplete => _done.Count == Mission.Objectives.Count;
        public IReadOnlyList<string> Completed => Mission.Objectives.Select(o => o.Id).Where(_done.Contains).ToList();

        public bool IsAvailable(string id)
        {
            var objective = Find(id);
            return objective != null && !_done.Contains(id) && objective.Requires.All(_done.Contains);
        }

        public CommandResult CompleteObjective(string id)
        {
            if (Find(id) == null) return CommandResult.UnknownObjective;
            if (_done.Contains(id)) return CommandResult.AlreadyComplete;
            if (!IsAvailable(id)) return CommandResult.RequirementsMissing;
            _done.Add(id);
            // Decide this first: a listener may submit another command before we continue.
            var finished = IsComplete;
            Changed?.Invoke(new MissionEvent(MissionEventKind.ObjectiveCompleted, id));
            if (finished) Changed?.Invoke(new MissionEvent(MissionEventKind.MissionCompleted, Mission.Id));
            return CommandResult.Accepted;
        }

        private ObjectiveDefinition? Find(string id) => Mission.Objectives.FirstOrDefault(o => o.Id == id);

        private static void CheckDefinition(MissionDefinition mission)
        {
            if (mission.Objectives.Count == 0) throw new ArgumentException("A mission needs at least one objective.");
            var reachable = new HashSet<string>();
            bool grew;
            do
            {
                grew = false;
                foreach (var o in mission.Objectives)
                    if (o.Requires.All(reachable.Contains)) grew |= reachable.Add(o.Id);
            } while (grew);
            if (reachable.Count != mission.Objectives.Count)
                throw new ArgumentException($"Mission {mission.Id} has duplicate, missing or circular objective requirements.");
        }
    }
}
