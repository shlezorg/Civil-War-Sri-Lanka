using System;
using System.Collections.Generic;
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

        private static readonly Dictionary<string, string> Speakers = new Dictionary<string, string>
            { ["nimal"] = "character.nimal", ["yogarani"] = "character.yogarani" };
        private static readonly string[] Languages = { "si", "ta", "en" };
        private static readonly string[] LanguageNames = { "සිංහල", "தமிழ்", "English" };

        private VisualElement _root = null!;
        private readonly Dictionary<string, FontAsset> _fonts = new Dictionary<string, FontAsset>();
        private bool _confirmNew, _usedFallback;

        private void OnEnable()
        {
            foreach (var (language, font) in new[] { ("en", latin), ("si", sinhala), ("ta", tamil) })
                _fonts[language] = FontAsset.CreateFontAsset(font);
            _fonts["en"].fallbackFontAssetTable = new List<FontAsset> { _fonts["si"], _fonts["ta"] };
            _fonts["si"].fallbackFontAssetTable = new List<FontAsset> { _fonts["en"], _fonts["ta"] };
            _fonts["ta"].fallbackFontAssetTable = new List<FontAsset> { _fonts["en"], _fonts["si"] };

            var document = GetComponent<UIDocument>().rootVisualElement;
            document.styleSheets.Add(style);
            _root = new VisualElement();
            _root.AddToClassList("root");
            _root.StretchToParentSize();
            document.Add(_root);
            game.Changed += Redraw;
        }

        private void OnDisable() => game.Changed -= Redraw;

        private void Redraw()
        {
            _root.Clear();
            _usedFallback = false;
            _root.style.unityFontDefinition = new StyleFontDefinition(_fonts[game.Text.Language]);
            if (game.State != GameState.Menu) _confirmNew = false;
            switch (game.State)
            {
                case GameState.Menu: DrawMenu(); break;
                case GameState.Playing: DrawPlaying(); break;
                case GameState.Dialogue: DrawDialogue(); break;
                case GameState.Paused: DrawPause(); break;
                case GameState.Results: DrawResults(); break;
            }
            if (_usedFallback && game.Text.Language != "en") Add(_root, "notice", T("ui.translation_pending"));
            // Keyboard and gamepad need something selected. Wait one frame until the buttons have a layout.
            var first = _root.Query<Button>().Where(b => b.enabledSelf).First();
            first?.schedule.Execute(() => first.Focus());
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
            Press(screen, "ui.menu.new_game", () =>
            {
                if ((game.CanContinue || game.SaveStatus == LoadStatus.FromNewerGame) && !_confirmNew)
                {
                    _confirmNew = true;
                    Redraw();
                }
                else game.NewGame();
            });
            if (_confirmNew) Add(screen, "message", T("ui.menu.replace_save"));
            Press(screen, "ui.menu.quit", Application.Quit);
            DrawLanguages(screen);
        }

        private void DrawPlaying()
        {
            var objective = game.CurrentObjective;
            if (objective != null) Add(_root, "objective", T(objective.Key));
            var prompt = game.Nearby switch
            {
                Interaction.Teacher => "ui.prompt.talk",
                Interaction.Patient => "ui.prompt.help",
                Interaction.Barrier => "ui.prompt.barrier",
                _ => null
            };
            if (prompt != null) Add(_root, "prompt", $"[E]  {T(prompt)}");
        }

        private void DrawDialogue()
        {
            var node = game.Dialogue!.Current!;
            var box = new VisualElement();
            box.AddToClassList("dialogue");
            _root.Add(box);
            Add(box, "speaker", T(Speakers[node.Speaker]));
            Add(box, "line", T(node.Key));
            if (node.Choices.Count == 0) Press(box, "ui.next", game.AdvanceDialogue);
            for (var i = 0; i < node.Choices.Count; i++)
            {
                var index = i;
                Press(box, node.Choices[i].Key, () => game.ChooseDialogue(index));
            }
        }

        private void DrawPause()
        {
            var screen = Screen("ui.pause.title", null);
            Press(screen, "ui.pause.resume", game.Resume);
            Press(screen, "ui.pause.to_menu", game.ReturnToMenu);
            DrawLanguages(screen);
        }

        private void DrawResults()
        {
            var screen = Screen("ui.results.title", game.Mission.TitleKey);
            foreach (var objective in game.Mission.Objectives) Add(screen, "line", "•  " + T(objective.Key));
            if (game.RememberedChoices.Count > 0) Add(screen, "message", T("ui.results." + game.RememberedChoices[0]));
            Press(screen, "ui.pause.to_menu", game.ReturnToMenu);
        }

        private void DrawLanguages(VisualElement parent)
        {
            var row = new VisualElement();
            row.AddToClassList("languages");
            parent.Add(row);
            for (var i = 0; i < Languages.Length; i++)
            {
                var language = Languages[i];
                var button = new Button(() => game.SetLanguage(language)) { text = LanguageNames[i] };
                button.AddToClassList("button");
                button.EnableInClassList("selected", language == game.Text.Language);
                row.Add(button);
            }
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

        private string T(string key)
        {
            var text = game.Text.Get(key);
            _usedFallback |= text.IsFallback;
            return text.Text;
        }

        private static void Add(VisualElement parent, string kind, string text)
        {
            var label = new Label(text);
            label.AddToClassList(kind);
            parent.Add(label);
        }

        private void Press(VisualElement parent, string key, Action action)
        {
            var button = new Button(action) { text = T(key), name = key };
            button.AddToClassList("button");
            parent.Add(button);
        }
    }
}
