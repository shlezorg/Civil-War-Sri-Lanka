using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EchoesNorth.Content;
using EchoesNorth.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoesNorth.Gameplay
{
    public enum GameState { Menu, Playing, Dialogue, Paused, Results }

    /// <summary>Connects controls, the scene, the mission rules and saving. The interface listens to Changed.</summary>
    public sealed class GameController : MonoBehaviour
    {
        /// <summary>Set by automated tests so they never touch a real save.</summary>
        public static string? SaveFolderOverride;
        // True while moving to the scene of another mission, so that it begins without showing the menu.
        private static bool _entering;

        [SerializeField] private PlayerMovement player = null!;
        [SerializeField] private MissionWorld world = null!;
        [SerializeField] private Voice voice = null!;

        private MissionAuthority _mission = null!;
        private GameInput _input = null!;
        private SaveStore _saves = null!;
        private SaveData _data = new SaveData();
        private GameSettings _settings = new GameSettings();
        private readonly HashSet<string> _steps = new HashSet<string>();
        private string _talk = "";
        private float _resultsAt, _captionUntil, _lineEnds;

        public event Action? Changed;
        public GameState State { get; private set; } = GameState.Menu;
        public Localizer Text { get; private set; } = null!;
        public DialogueRunner? Dialogue { get; private set; }
        /// <summary>The answer that the player is saying aloud, until the conversation goes on.</summary>
        public string? Said { get; private set; }
        /// <summary>The language of the line on the screen, when it is not Sinhala.</summary>
        public string? SpokenLanguage { get; private set; }
        public bool InFilm => Dialogue != null && _talk == world.Film;
        /// <summary>How long the line on the screen stays when it goes on by itself.</summary>
        public float LineSeconds { get; private set; }
        public Voice Voice => voice;
        public Thing? Nearby { get; private set; }
        public LoadStatus SaveStatus { get; private set; }
        public bool CanContinue { get; private set; }
        public PlayableMission Content { get; private set; } = null!;
        public MissionDefinition Mission => Content.Mission;
        public IReadOnlyList<string> CompletedObjectives => _mission.Completed;
        public ObjectiveDefinition? CurrentObjective => Mission.Objectives.FirstOrDefault(o => _mission.IsAvailable(o.Id));
        public IEnumerable<string> RememberedChoices => _data.RememberedChoices.Where(c => c.StartsWith(Mission.Id + "."));
        public string? HintKey { get; private set; }
        public string? CaptionKey { get; private set; }
        public (int Done, int Of)? Progress => State == GameState.Playing ? world.Progress : null;
        public float Darkness => State == GameState.Menu ? 0 : world.Darkness;
        public IEnumerable<Vector3> Targets => State == GameState.Playing && !world.HoldsPlayer ? world.Targets : Enumerable.Empty<Vector3>();
        public bool UsingGamepad => _input.UsingGamepad;
        /// <summary>From 0 to 10.</summary>
        public int Volume => _settings.Volume;
        /// <summary>How long the player has walked, and how far they have looked around. The first mission teaches both.</summary>
        public float SecondsWalked { get; private set; }
        public float DegreesTurned { get; private set; }

        private static string ContentFolder => Application.isEditor
            ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "content"))
            : Path.Combine(Application.streamingAssetsPath, "content");

        private static string SaveFolder => SaveFolderOverride ?? Path.Combine(Application.persistentDataPath, "saves");
        private static string SettingsFile => Path.Combine(SaveFolder, "settings.json");

        private void Awake()
        {
            Content = JsonContent.LoadMission(Path.Combine(ContentFolder, "prototype", Campaign.Find(world.missionId).File));
            Text = JsonContent.LoadLanguages(Path.Combine(ContentFolder, "localization"));
            _input = new GameInput();
            _saves = new SaveStore(SaveFolder, 1, new JsonSaveCodec());
            _settings = JsonContent.LoadSettings(SettingsFile);
            AudioListener.volume = _settings.Volume / 10f;
            Text.Language = _settings.Language;
            ReadSave();
            world.Attach(this);
        }

        private void Start()
        {
            var begin = _entering;
            _entering = false;
            if (begin) Begin();
            else
            {
                world.Show(true);
                Set(GameState.Menu);
            }
        }

        private void OnDestroy() => _input.Dispose();

        /// <summary>Starts the whole story again and forgets everything in the save.</summary>
        public void NewGame()
        {
            _data = new SaveData { Language = Text.Language };
            StartMission(Campaign.First);
        }

        /// <summary>Starts one mission from its beginning. Other finished missions stay finished.</summary>
        public void StartMission(string id)
        {
            _data.Language = Text.Language;
            _data.CurrentMission = id;
            _data.CompletedObjectives = new List<string>();
            _data.SmallSteps = new List<string>();
            _data.CompletedMissions.RemoveAll(m => m == id);
            _data.RememberedChoices.RemoveAll(c => c.StartsWith(id + "."));
            Write();
            Enter(id);
        }

        public void ContinueGame()
        {
            if (CanContinue) Enter(_data.CurrentMission!);
        }

        /// <summary>Goes on from the results screen to the next mission.</summary>
        public void PlayNext()
        {
            if (Campaign.After(Mission.Id) is { } next) StartMission(next);
        }

        public void SetLanguage(string language)
        {
            Text.Language = language;
            _data.Language = language;
            _settings.Language = language;
            JsonContent.SaveSettings(SettingsFile, _settings);
            // A mission in progress is already in the save, so this never creates an empty one.
            if (_data.CurrentMission != null) Write();
            Changed?.Invoke();
        }

        public void SetVolume(int volume)
        {
            _settings.Volume = Mathf.Clamp(volume, 0, 10);
            AudioListener.volume = _settings.Volume / 10f;
            JsonContent.SaveSettings(SettingsFile, _settings);
            Changed?.Invoke();
        }

        public void Resume()
        {
            if (State == GameState.Paused) Set(GameState.Playing);
        }

        public void ReturnToMenu()
        {
            if (State == GameState.Paused || State == GameState.Dialogue) Save();
            Silence();
            Dialogue = null;
            ReadSave();
            world.Show(true);
            Set(GameState.Menu);
        }

        public void AdvanceDialogue()
        {
            if (Dialogue == null) return;
            if (Said != null)
            {
                Said = null;
                AfterDialogueStep();
                return;
            }
            if (Dialogue.Current!.Choices.Count > 0) return;
            Dialogue.Advance();
            AfterDialogueStep();
        }

        public void ChooseDialogue(int index)
        {
            if (Dialogue == null || Said != null) return;
            var choice = Dialogue.Current!.Choices[index];
            var answer = choice.Key;
            if (choice.Spoken != null) SpokenLanguage = choice.Spoken == "si" ? null : choice.Spoken;
            Dialogue.Choose(index);
            if (!voice.Has(answer))
            {
                AfterDialogueStep();
                return;
            }
            Said = answer;
            voice.Say(answer);
            world.Speaking(new DialogueNode { Speaker = Content.Hero, Key = answer }, player.transform);
            Changed?.Invoke();
        }

        /// <summary>Goes past the whole film at once.</summary>
        public void SkipFilm()
        {
            while (InFilm) AdvanceDialogue();
        }

        /// <summary>Uses whatever is in reach. Also called by the interact control.</summary>
        public void Interact()
        {
            if (State != GameState.Playing || Nearby == null) return;
            world.Use(Nearby.Id, player.transform);
            if (State == GameState.Playing) LookAround();
        }

        // The mission's world uses the part below.

        /// <summary>True when an objective or a small step is done.</summary>
        public bool Done(string id) => _steps.Contains(id) || _mission.Completed.Contains(id);
        public bool Available(string objective) => _mission.IsAvailable(objective);
        public Vector3 PlayerPosition => player.transform.position;
        public void MovePlayer(Transform place) => player.Place(place.position, place.eulerAngles.y);

        public void Talk(string dialogue)
        {
            _talk = dialogue;
            Dialogue = new DialogueRunner(Content.Dialogues.Single(d => d.Id == dialogue));
            Dialogue.ObjectiveReached += Complete;
            Dialogue.ChoiceRemembered += choice =>
            {
                if (!_data.RememberedChoices.Contains(choice)) _data.RememberedChoices.Add(choice);
            };
            SayLine();
            Set(GameState.Dialogue);
        }

        public void Complete(string objective)
        {
            if (_mission.CompleteObjective(objective) != CommandResult.Accepted) return;
            world.ObjectiveDone(objective);
            Save();
            // During a conversation, AfterDialogueStep redraws once the conversation has moved on.
            if (State == GameState.Playing) Changed?.Invoke();
        }

        /// <summary>Remembers a small part of an objective, such as one of thirteen boxes.</summary>
        public void Step(string id)
        {
            if (!_steps.Add(id)) return;
            Save();
            if (State == GameState.Playing) Changed?.Invoke();
        }

        /// <summary>Shows a short line for a few seconds.</summary>
        public void Caption(string key, float seconds = 5)
        {
            CaptionKey = key;
            _captionUntil = Time.time + Mathf.Max(seconds, voice.Say(key) + 0.6f);
            Changed?.Invoke();
        }

        private void Update()
        {
            world.Tick(player.transform);
            if (State == GameState.Dialogue && InFilm && Time.time >= _lineEnds)
            {
                AdvanceDialogue();
                return;
            }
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
            if (_mission.IsComplete && Time.time >= _resultsAt)
            {
                Set(GameState.Results);
                return;
            }
            if (CaptionKey != null && Time.time > _captionUntil)
            {
                CaptionKey = null;
                Changed?.Invoke();
            }
            if (!world.HoldsPlayer)
            {
                if (_input.Move.magnitude > 0.3f) SecondsWalked += Time.deltaTime;
                DegreesTurned += _input.Look.magnitude;
                player.Tick(_input.Move, _input.Look);
            }
            LookAround();
            if (_input.InteractPressed) Interact();
        }

        private void Enter(string id)
        {
            if (id != Mission.Id)
            {
                _entering = true;
                SceneManager.LoadScene(Campaign.Find(id).Scene);
                return;
            }
            ReadSave();
            Begin();
        }

        private void Begin()
        {
            _mission.Changed += e =>
            {
                if (e.Kind != MissionEventKind.MissionCompleted) return;
                _data.CompletedMissions.Add(e.Id);
                // Continue leads to the next mission from now on.
                _data.CurrentMission = Campaign.After(e.Id) ?? e.Id;
                _resultsAt = Time.time + world.EndingSeconds;
            };
            SecondsWalked = DegreesTurned = 0;
            CaptionKey = null;
            Silence();
            Dialogue = null;
            player.Place(world.start.position, world.start.eulerAngles.y);
            world.Show(false);
            if (world.Opening != null && _mission.Completed.Count == 0 && _steps.Count == 0) Talk(world.Opening);
            else Set(GameState.Playing);
        }

        private void AfterDialogueStep()
        {
            if (!Dialogue!.IsFinished)
            {
                SayLine();
                world.Speaking(Dialogue.Current, player.transform);
                Changed?.Invoke();
                return;
            }
            Dialogue = null;
            voice.Stop();
            Set(GameState.Playing);
            world.ConversationEnded(_talk);
        }

        private void SayLine()
        {
            SpokenLanguage = Dialogue!.Current!.Spoken;
            var spoken = voice.Say(Dialogue.Current.Key);
            LineSeconds = spoken > 0 ? spoken + 1.9f : 5;
            _lineEnds = Time.time + LineSeconds;
        }

        private void Silence()
        {
            Said = null;
            voice.Stop();
        }

        private void LookAround()
        {
            var found = world.HoldsPlayer ? null : world.Near(player.transform);
            var hint = world.HoldsPlayer ? null : world.HintKey;
            if (found?.Id == Nearby?.Id && hint == HintKey) return;
            Nearby = found;
            HintKey = hint;
            Changed?.Invoke();
        }

        private void Save()
        {
            // After the last objective the save already points to the next mission.
            var here = _data.CurrentMission == Mission.Id;
            _data.CompletedObjectives = here ? _mission.Completed.ToList() : new List<string>();
            _data.SmallSteps = here ? _steps.ToList() : new List<string>();
            Write();
        }

        private void Write()
        {
            _data.SavedAtUtc = DateTime.UtcNow;
            _saves.Save(_data);
        }

        private void ReadSave()
        {
            var result = _saves.Load();
            SaveStatus = result.Status;
            _data = result.Data ?? new SaveData { Language = Text.Language };
            CanContinue = Campaign.Has(_data.CurrentMission) && !_data.CompletedMissions.Contains(_data.CurrentMission!);
            var here = CanContinue && _data.CurrentMission == Mission.Id;
            _mission = new MissionAuthority(Mission, here ? _data.CompletedObjectives : null);
            _steps.Clear();
            if (here) _steps.UnionWith(_data.SmallSteps);
        }

        private void Set(GameState state)
        {
            State = state;
            world.Speaking(Dialogue?.Current, player.transform);
            Nearby = null;
            HintKey = null;
            Time.timeScale = state == GameState.Paused ? 0f : 1f;
            AudioListener.pause = state == GameState.Paused;
            var playing = state == GameState.Playing;
            Cursor.lockState = playing ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !playing;
            Changed?.Invoke();
        }
    }
}
