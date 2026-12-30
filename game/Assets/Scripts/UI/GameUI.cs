using System;
using System.Collections.Generic;
using System.Linq;
using EchoesNorth.Core;
using EchoesNorth.Gameplay;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace EchoesNorth.UI
{
    /// <summary>Draws the menu, objective, dialogue, pause and results screens. It redraws whenever the game changes.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class GameUI : MonoBehaviour
    {
        [SerializeField] private GameController game = null!;
        [SerializeField] private StyleSheet style = null!;
        [SerializeField] private Font latin = null!, sinhala = null!, tamil = null!;
        [SerializeField] private AudioSource sound = null!;
        [SerializeField] private AudioClip press = null!, turnPage = null!;

        private static readonly string[] Languages = { "si", "ta", "en" };
        private static readonly string[] LanguageNames = { "සිංහල", "தமிழ்", "English" };

        private VisualElement _root = null!, _markers = null!, _dark = null!;
        private readonly Dictionary<string, FontAsset> _fonts = new Dictionary<string, FontAsset>();
        private GameState _drawn;
        private string? _confirm;
        private bool _usedFallback;

        private void OnEnable()
        {
            foreach (var (language, font) in new[] { ("en", latin), ("si", sinhala), ("ta", tamil) })
                _fonts[language] = FontAsset.CreateFontAsset(font);
            _fonts["en"].fallbackFontAssetTable = new List<FontAsset> { _fonts["si"], _fonts["ta"] };
            _fonts["si"].fallbackFontAssetTable = new List<FontAsset> { _fonts["en"], _fonts["ta"] };
            _fonts["ta"].fallbackFontAssetTable = new List<FontAsset> { _fonts["en"], _fonts["si"] };

            var document = GetComponent<UIDocument>().rootVisualElement;
            document.styleSheets.Add(style);
            foreach (var layer in new[] { _dark = new VisualElement { pickingMode = PickingMode.Ignore }, _markers = new VisualElement { pickingMode = PickingMode.Ignore }, _root = new VisualElement() })
            {
                layer.AddToClassList("root");
                layer.StretchToParentSize();
                document.Add(layer);
            }
            game.Changed += Redraw;
        }

        private void OnDisable() => game.Changed -= Redraw;

        /// <summary>Keeps a small mark over each place the objective points to, or at the edge when it is out of view.</summary>
        private void LateUpdate()
        {
            _dark.style.backgroundColor = new Color(0, 0, 0, game.Darkness);
            var camera = Camera.main;
            var used = 0;
            if (camera != null && _root.panel != null)
                foreach (var place in game.Targets)
                {
                    if (used == _markers.childCount)
                    {
                        var fresh = new VisualElement();
                        fresh.AddToClassList("marker");
                        _markers.Add(fresh);
                    }
                    var mark = _markers[used++];
                    var at = camera.WorldToViewportPoint(place + Vector3.up * 2.1f);
                    // Behind the camera everything is mirrored.
                    if (at.z < 0) at = new Vector3(at.x < 0.5f ? 1 : 0, 0.5f, 0);
                    mark.style.display = DisplayStyle.Flex;
                    mark.style.left = Length.Percent(Mathf.Clamp(at.x, 0.03f, 0.97f) * 100);
                    mark.style.top = Length.Percent((1 - Mathf.Clamp(at.y, 0.08f, 0.88f)) * 100);
                }
            for (; used < _markers.childCount; used++) _markers[used].style.display = DisplayStyle.None;
        }

        private void Redraw()
        {
            // Changing the volume or the language must not move the keyboard back to the first button.
            var selected = game.State == _drawn ? (_root.focusController?.focusedElement as VisualElement)?.name : null;
            _drawn = game.State;
            _root.Clear();
            _usedFallback = false;
            _root.style.unityFontDefinition = new StyleFontDefinition(_fonts[game.Text.Language]);
            if (game.State != GameState.Menu) _confirm = null;
            switch (game.State)
            {
                case GameState.Menu: DrawMenu(); break;
                case GameState.Playing: DrawPlaying(); break;
                case GameState.Dialogue when game.InFilm: DrawFilm(); break;
                case GameState.Dialogue: DrawDialogue(); break;
                case GameState.Paused: DrawPause(); break;
                case GameState.Results: DrawResults(); break;
            }
            if (_usedFallback && game.Text.Language != "en") Add(_root, "notice", T("ui.translation_pending"));
            // Keyboard and gamepad need something selected. Wait one frame until the buttons have a layout.
            var buttons = _root.Query<Button>().Where(b => b.enabledSelf).ToList();
            var focus = buttons.FirstOrDefault(b => b.name == selected) ?? buttons.FirstOrDefault();
            focus?.schedule.Execute(() => focus.Focus());
        }

        private void DrawMenu()
        {
            var screen = Screen("ui.game_title", "ui.prototype_note");
            var problem = game.SaveStatus switch
            {
                LoadStatus.LoadedFromBackup => "ui.save.backup",
                LoadStatus.Damaged => "ui.save.damaged",
                LoadStatus.FromNewerGame => "ui.save.newer",
                _ => null
            };
            if (problem != null) Add(screen, "message", T(problem));
            if (game.CanContinue) Press(screen, "ui.menu.continue", game.ContinueGame);
            PressTwice(screen, "ui.menu.new_game", game.NewGame);
            // Later missions can be opened directly while the game is being made.
            foreach (var mission in Campaign.Missions.Skip(1)) PressTwice(screen, mission.Id + ".title", () => game.StartMission(mission.Id));
            Press(screen, "ui.menu.quit", Application.Quit);
            DrawSettings(screen);
        }

        /// <summary>Asks for a second press when the first would replace a saved game.</summary>
        private void PressTwice(VisualElement screen, string key, Action action)
        {
            Press(screen, key, () =>
            {
                if ((game.CanContinue || game.SaveStatus == LoadStatus.FromNewerGame) && _confirm != key)
                {
                    _confirm = key;
                    Redraw();
                }
                else action();
            });
            if (_confirm == key) Add(screen, "message", T("ui.menu.replace_save"));
        }

        private void DrawPlaying()
        {
            var objective = game.CurrentObjective;
            if (objective != null)
            {
                var progress = game.Progress;
                var box = Box(_root, "objective");
                Add(box, "objective-text", T(objective.Key) + (progress == null ? "" : $"   {progress.Value.Done} / {progress.Value.Of}"));
                Subtitle(box, objective.Key);
            }
            var low = new VisualElement();
            low.AddToClassList("low");
            _root.Add(low);
            if (game.CaptionKey != null)
            {
                var caption = Box(low, "caption");
                Add(caption, "caption-text", T(game.CaptionKey));
                Subtitle(caption, game.CaptionKey);
            }
            if (game.HintKey != null) Add(low, "hint", T(HintText(game.HintKey)));
            if (game.Nearby != null) Add(low, "prompt", $"[{(game.UsingGamepad ? "X" : "E")}]  {T(game.Nearby.PromptKey)}");
        }

        /// <summary>Black bands above and below, the words of the narrator, and one button to go past it all.</summary>
        private void DrawFilm()
        {
            var key = game.Dialogue!.Current!.Key;
            Box(_root, "band-top");
            var low = Box(_root, "band-low");
            if (key == game.Mission.TitleKey)
            {
                var middle = Box(_root, "film-title");
                Add(middle, "title", T(key));
                Subtitle(middle, key);
                Add(low, "film-line", T("ui.film.fiction"));
                Subtitle(low, "ui.film.fiction");
            }
            else
            {
                Add(low, "film-line", T(key));
                Subtitle(low, key);
            }
            Press(_root, "ui.film.skip", game.SkipFilm);
            _root.Q<Button>("ui.film.skip").AddToClassList("skip");
        }

        private void DrawDialogue()
        {
            var box = Box(_root, "dialogue");
            if (game.Said != null)
            {
                Add(box, "speaker", Speaker(game.Content.Hero));
                Add(box, "line", T(game.Said));
                Subtitle(box, game.Said);
                Press(box, "ui.next", game.AdvanceDialogue, turnPage);
                return;
            }
            var node = game.Dialogue!.Current!;
            // A line without a speaker tells what happens.
            if (node.Speaker != "") Add(box, "speaker", Speaker(node.Speaker));
            Add(box, node.Speaker != "" ? "line" : "telling", T(node.Key));
            Subtitle(box, node.Key);
            if (node.Choices.Count == 0) Press(box, "ui.next", game.AdvanceDialogue, turnPage);
            for (var i = 0; i < node.Choices.Count; i++)
            {
                var index = i;
                Press(box, node.Choices[i].Key, () => game.ChooseDialogue(index), turnPage);
                Subtitle(box, node.Choices[i].Key, "choice-english");
            }
        }

        /// <summary>The name of a speaker, and the language when a line is heard in another one than Sinhala.</summary>
        private string Speaker(string id) =>
            T("character." + id) + (game.SpokenLanguage == null ? "" : $"  ({T("ui.spoken_" + game.SpokenLanguage)})");

        private void DrawPause()
        {
            var screen = Screen("ui.pause.title", null);
            Press(screen, "ui.pause.resume", game.Resume);
            Press(screen, "ui.pause.to_menu", game.ReturnToMenu);
            DrawSettings(screen);
        }

        private void DrawResults()
        {
            var screen = Screen(game.Content.ResultsTitleKey, game.Mission.TitleKey);
            var choices = game.RememberedChoices.ToList();
            // What the player chose says more than a list of finished tasks.
            if (choices.Count < 2) foreach (var objective in game.Mission.Objectives) Add(screen, "done", "•  " + T(objective.Key));
            foreach (var choice in choices) Add(screen, "choice", T("ui.results." + choice));
            if (game.Content.HistoryKeys.Count > 0)
            {
                Add(screen, "heading", T("ui.results.history"));
                foreach (var key in game.Content.HistoryKeys) Add(screen, "history", T(key));
            }
            if (Campaign.After(game.Mission.Id) != null) Press(screen, "ui.results.next", game.PlayNext);
            Press(screen, "ui.pause.to_menu", game.ReturnToMenu);
        }

        private void DrawSettings(VisualElement parent)
        {
            var volume = Row(parent);
            Choose(volume, "quieter", "−", false, () => game.SetVolume(game.Volume - 1)).SetEnabled(game.Volume > 0);
            Add(volume, "volume", $"{T("ui.settings.sound")}  {game.Volume * 10}%");
            Choose(volume, "louder", "+", false, () => game.SetVolume(game.Volume + 1)).SetEnabled(game.Volume < 10);
            var row = Row(parent);
            for (var i = 0; i < Languages.Length; i++)
            {
                var language = Languages[i];
                Choose(row, "language-" + language, LanguageNames[i], language == game.Text.Language, () => game.SetLanguage(language));
            }
        }

        private static VisualElement Row(VisualElement parent)
        {
            var row = new VisualElement();
            row.AddToClassList("row");
            parent.Add(row);
            return row;
        }

        private Button Choose(VisualElement row, string name, string text, bool selected, Action action)
        {
            var button = new Button(() => Click(action, press)) { text = text, name = name };
            button.AddToClassList("button");
            button.EnableInClassList("selected", selected);
            row.Add(button);
            return button;
        }

        private VisualElement Screen(string titleKey, string? subtitleKey)
        {
            var screen = new VisualElement();
            screen.AddToClassList("screen");
            _root.Add(screen);
            Add(screen, "title", T(titleKey));
            if (subtitleKey != null) Add(screen, "subtitle", T(subtitleKey));
            return screen;
        }

        /// <summary>A hint that names buttons has one text for the keyboard and one for the gamepad. Others have one text.</summary>
        private string HintText(string key)
        {
            var withButtons = key + (game.UsingGamepad ? ".gamepad" : ".keys");
            return game.Text.Has(withButtons) ? withButtons : key;
        }

        private string T(string key)
        {
            var text = game.Text.Get(key);
            _usedFallback |= text.IsFallback;
            return text.Text;
        }

        /// <summary>The same words in small English letters, under Sinhala or Tamil.</summary>
        private void Subtitle(VisualElement parent, string key, string kind = "english")
        {
            if (game.Text.Subtitle(key) is { } english) Add(parent, kind, english);
        }

        private static VisualElement Box(VisualElement parent, string kind)
        {
            var box = new VisualElement();
            box.AddToClassList(kind);
            parent.Add(box);
            return box;
        }

        private static void Add(VisualElement parent, string kind, string text)
        {
            var label = new Label(text);
            label.AddToClassList(kind);
            parent.Add(label);
        }

        private void Press(VisualElement parent, string key, Action action, AudioClip? clip = null)
        {
            var button = new Button(() => Click(action, clip ?? press)) { text = T(key), name = key };
            button.AddToClassList("button");
            parent.Add(button);
        }

        private void Click(Action action, AudioClip clip)
        {
            sound.PlayOneShot(clip);
            action();
        }
    }
}
