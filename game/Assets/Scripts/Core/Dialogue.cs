using System;
using System.Collections.Generic;
using System.Linq;

namespace EchoesNorth.Core
{
    public sealed class DialogueChoice
    {
        public string Key { get; set; } = "";
        public string? Next { get; set; }
        /// <summary>Optional name of a choice to remember in the save.</summary>
        public string? Remember { get; set; }
        /// <summary>The language of this answer, such as "si" or "ta", when it differs from the line it answers.</summary>
        public string? Spoken { get; set; }
    }

    public sealed class DialogueNode
    {
        public string Id { get; set; } = "";
        public string Speaker { get; set; } = "";
        public string Key { get; set; } = "";
        /// <summary>The language that is heard, when it is not Sinhala. The answers to this line are spoken in it too, unless they name another.</summary>
        public string? Spoken { get; set; }
        public string? Next { get; set; }
        public string? CompletesObjective { get; set; }
        public List<DialogueChoice> Choices { get; set; } = new List<DialogueChoice>();
    }

    public sealed class DialogueDefinition
    {
        public string Id { get; set; } = "";
        public string Start { get; set; } = "";
        public List<DialogueNode> Nodes { get; set; } = new List<DialogueNode>();
    }

    /// <summary>Walks through one conversation. It knows text keys only, never the text itself.</summary>
    public sealed class DialogueRunner
    {
        private readonly Dictionary<string, DialogueNode> _nodes;

        public DialogueRunner(DialogueDefinition dialogue)
        {
            _nodes = dialogue.Nodes.ToDictionary(n => n.Id);
            foreach (var target in dialogue.Nodes.Select(n => n.Next)
                         .Concat(dialogue.Nodes.SelectMany(n => n.Choices).Select(c => c.Next)).Append(dialogue.Start))
                if (target != null && !_nodes.ContainsKey(target))
                    throw new ArgumentException($"Dialogue {dialogue.Id} points to missing node '{target}'.");
            Current = _nodes[dialogue.Start];
        }

        /// <summary>Raised when the player has finished a line that completes an objective.</summary>
        public event Action<string>? ObjectiveReached;
        public event Action<string>? ChoiceRemembered;
        public DialogueNode? Current { get; private set; }
        public bool IsFinished => Current == null;

        public void Advance()
        {
            var node = Current ?? throw new InvalidOperationException("The conversation is over.");
            if (node.Choices.Count > 0) throw new InvalidOperationException("Choose an answer first.");
            Leave(node, node.Next);
        }

        public void Choose(int index)
        {
            var node = Current ?? throw new InvalidOperationException("The conversation is over.");
            if (index < 0 || index >= node.Choices.Count) throw new ArgumentOutOfRangeException(nameof(index));
            var choice = node.Choices[index];
            if (choice.Remember != null) ChoiceRemembered?.Invoke(choice.Remember);
            Leave(node, choice.Next);
        }

        private void Leave(DialogueNode node, string? next)
        {
            Current = next == null ? null : _nodes[next];
            if (node.CompletesObjective != null) ObjectiveReached?.Invoke(node.CompletesObjective);
        }
    }
}
