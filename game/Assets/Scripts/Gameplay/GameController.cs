using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EchoesNorth.Content;
using EchoesNorth.Core;
using UnityEngine;

namespace EchoesNorth.Gameplay
{
    public enum GameState { Menu, Playing, Dialogue, Paused, Results }

    /// <summary>Connects controls, the scene, the mission rules and saving. The interface listens to Changed.</summary>
    public sealed class GameController : MonoBehaviour
    {
        /// <summary>Set by automated tests so they never touch a real save.</summary>
        public static string? SaveFolderOverride;

        [SerializeField] private PlayerMovement player = null!;
        [SerializeField] private CheckpointWorld world = null!;

        private PlayableMission _content = null!;
        private MissionAuthority _mission = null!;
        private GameInput _input = null!;
        private SaveStore _saves = null!;
        private SaveData _data = new SaveData();
        private float _resultsAt;

        public event Action? Changed;
        public GameState State { get; private set; } = GameState.Menu;
        public Localizer Text { get; private set; } = null!;
        public DialogueRunner? Dialogue { get; private set; }
        public Interaction Nearby { get; private set; }
        public LoadStatus SaveStatus { get; private set; }
        public bool PatientFollowing => world.PatientFollowing;
        public bool CanContinue { get; private set; }
        public MissionDefinition Mission => _content.Mission;
        public IReadOnlyList<string> CompletedObjectives => _mission.Completed;
        public ObjectiveDefinition? CurrentObjective => Mission.Objectives.FirstOrDefault(o => _mission.IsAvailable(o.Id));
        public IReadOnlyList<string> RememberedChoices => _data.RememberedChoices;

        private static string ContentFolder => Application.isEditor
            ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "content"))
            : Path.Combine(Application.streamingAssetsPath, "content");

        private void Awake()
        {
            _content = JsonContent.LoadMission(Path.Combine(ContentFolder, "prototype", "checkpoint.json"));
            Text = JsonContent.LoadLanguages(Path.Combine(ContentFolder, "localization"));
            _mission = new MissionAuthority(Mission);
            _input = new GameInput();
            _saves = new SaveStore(SaveFolderOverride ?? Path.Combine(Application.persistentDataPath, "saves"), 1, new JsonSaveCodec());
            ReadSave();
        }

        private void Start()
        {
            ShowWorld();
            Set(GameState.Menu);
        }

        private void OnDestroy() => _input.Dispose();

        public void NewGame()
        {
            _data = new SaveData { Language = Text.Language, CurrentMission = Mission.Id };
            Begin();
            Save();
        }

        public void ContinueGame()
        {
            if (CanContinue) Begin();
        }

        public void SetLanguage(string language)
        {
            Text.Language = language;
            _data.Language = language;
            // A mission in progress is already in the save, so this never creates an empty one.
            if (_data.CurrentMission != null) Save();
            Changed?.Invoke();
        }

        public void Resume()
        {
            if (State == GameState.Paused) Set(GameState.Playing);
        }

        public void ReturnToMenu()
        {
            if (State == GameState.Paused || State == GameState.Dialogue) Save();
            Dialogue = null;
            ReadSave();
            ShowWorld();
            Set(GameState.Menu);
        }

        public void AdvanceDialogue()
        {
            if (Dialogue == null || Dialogue.Current!.Choices.Count > 0) return;
            Dialogue.Advance();
            AfterDialogueStep();
        }

        public void ChooseDialogue(int index)
        {
            if (Dialogue == null) return;
            Dialogue.Choose(index);
            AfterDialogueStep();
        }

        /// <summary>Uses whatever is in reach. Also called by the interact control.</summary>
        public void Interact()
        {
            if (State != GameState.Playing) return;
            switch (Nearby)
            {
                case Interaction.Teacher:
                    Dialogue = new DialogueRunner(_content.Dialogues.Single(d => d.Id == "teacher"));
                    Dialogue.ObjectiveReached += Complete;
                    Dialogue.ChoiceRemembered += choice => _data.RememberedChoices.Add(choice);
                    Set(GameState.Dialogue);
                    break;
                case Interaction.Patient:
                    world.LeadPatient(player.transform);
                    Changed?.Invoke();
                    break;
                case Interaction.Barrier:
                    Complete("barrier");
                    break;
            }
        }

        private void Update()
        {
            world.Tick();
            if (State == GameState.Paused && _input.PausePressed)
            {
                Resume();
                return;
            }
            if (State != GameState.Playing) return;
            if (_input.PausePressed)
            {
                Set(GameState.Paused);
                return;
            }
            player.Tick(_input.Move, _input.Look);
            if (world.PatientFollowing && world.PatientInShade) Complete("patient");
            UpdateNearby();
            if (_input.InteractPressed) Interact();
            if (_mission.IsComplete && Time.time >= _resultsAt) Set(GameState.Results);
        }

        private void Begin()
        {
            _mission = new MissionAuthority(Mission, _data.CompletedObjectives);
            _mission.Changed += e =>
            {
                if (e.Kind == MissionEventKind.MissionCompleted)
                {
                    _data.CompletedMissions.Add(e.Id);
                    _resultsAt = Time.time + 5f;
                }
            };
            ShowWorld();
            player.Place(world.start.position, world.start.eulerAngles.y);
            Dialogue = null;
            Set(GameState.Playing);
        }

        private void Complete(string objective)
        {
            if (_mission.CompleteObjective(objective) != CommandResult.Accepted) return;
            if (objective == "patient") world.SettlePatient();
            if (objective == "barrier") world.OpenBarrier();
            Save();
            // During a conversation, AfterDialogueStep redraws once the conversation has moved on.
            if (State == GameState.Playing) Changed?.Invoke();
        }

        private void AfterDialogueStep()
        {
            if (Dialogue!.IsFinished)
            {
                Dialogue = null;
                Set(GameState.Playing);
            }
            else Changed?.Invoke();
        }

        private void UpdateNearby()
        {
            var who = player.transform;
            var found = Interaction.None;
            if (_mission.IsAvailable("talk") && world.InReach(who, world.teacher)) found = Interaction.Teacher;
            else if (_mission.IsAvailable("patient") && !world.PatientFollowing && world.InReach(who, world.patient)) found = Interaction.Patient;
            else if (_mission.IsAvailable("barrier") && world.InReach(who, world.crank)) found = Interaction.Barrier;
            if (found == Nearby) return;
            Nearby = found;
            Changed?.Invoke();
        }

        private void ShowWorld() => world.Show(_mission.Completed.Contains("patient"), _mission.Completed.Contains("barrier"));

        private void Save()
        {
            _data.CompletedObjectives = _mission.Completed.ToList();
            _data.SavedAtUtc = DateTime.UtcNow;
            _saves.Save(_data);
        }

        private void ReadSave()
        {
            var result = _saves.Load();
            SaveStatus = result.Status;
            _data = result.Data ?? new SaveData { Language = Text.Language };
            if (result.Data != null) Text.Language = result.Data.Language is "si" or "ta" ? result.Data.Language : "en";
            CanContinue = _data.CurrentMission == Mission.Id && !_data.CompletedMissions.Contains(Mission.Id);
            _mission = new MissionAuthority(Mission, CanContinue ? _data.CompletedObjectives : null);
        }

        private void Set(GameState state)
        {
            State = state;
            world.Talk(state == GameState.Dialogue, player.transform);
            Nearby = Interaction.None;
            Time.timeScale = state == GameState.Paused ? 0f : 1f;
            var playing = state == GameState.Playing;
            Cursor.lockState = playing ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !playing;
            Changed?.Invoke();
        }
    }
}
