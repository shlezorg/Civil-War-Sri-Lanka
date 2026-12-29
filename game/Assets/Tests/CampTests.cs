using System.Collections;
using System.Linq;
using EchoesNorth.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EchoesNorth.PlayTests
{
    /// <summary>Plays Mission 1 in the camp.</summary>
    public class CampTests : PlayTest
    {
        private CampWorld _world;

        protected override string SceneName => "Camp";
        protected override void Loaded() => _world = Object.FindAnyObjectByType<CampWorld>();

        private static Vector3 At(float x, float z) => new Vector3(x, 0, z);

        private IEnumerator Go(params Vector3[] way)
        {
            foreach (var place in way) yield return WalkTo(place, 0.7f);
        }

        /// <summary>Reads a conversation to its end, always taking the same choice. Takes a picture of the named lines.</summary>
        private IEnumerator Read(int choice, params (string Line, string Picture)[] pictures)
        {
            Assert.AreEqual(GameState.Dialogue, _game.State);
            while (_game.State == GameState.Dialogue)
            {
                var line = _game.Dialogue.Current;
                foreach (var (at, name) in pictures.Where(p => p.Line == line.Id))
                {
                    yield return new WaitForSeconds(1.6f);
                    yield return Picture(name);
                }
                if (line.Choices.Count > 0) Choose(choice);
                else _game.AdvanceDialogue();
                yield return null;
            }
        }

        private IEnumerator WaitForDark()
        {
            for (var until = Time.time + 10; _world.HoldsPlayer && Time.time < until;) yield return null;
            Assert.IsFalse(_world.HoldsPlayer);
        }

        private IEnumerator WalkTheRound(bool pictures)
        {
            yield return Go(At(6.2f, 8.85f), At(5.6f, 12), At(12.3f, 11.6f));
            yield return WalkTo(_world.round[0].position, 1.2f);
            Assert.AreEqual("round-generator", _game.Nearby?.Id);
            if (pictures) yield return Picture("m01-03-generator");
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator Mission_1_can_be_played_from_menu_to_results_with_the_keyboard()
        {
            Assert.AreEqual(GameState.Menu, _game.State);
            yield return Picture("m01-01-menu");
            _game.NewGame();
            yield return Read(0, ("b", "m01-02-radio"));
            Assert.AreEqual("ui.hint.walk", Hint());
            yield return Picture("m01-02b-start");

            yield return WalkTheRound(true);
            yield return Tap(Key.E);
            Assert.AreEqual((1, 3), _game.Progress);
            yield return Go(At(12.3f, 11.6f), At(5.6f, 12), At(-3, 8));
            yield return Picture("m01-04-yard");
            yield return Go(At(-3, -7), At(-13.5f, -8));
            yield return WalkTo(_world.round[1].position, 1.2f);
            yield return Tap(Key.E);
            yield return Go(At(-4, -11));
            yield return WalkTo(_world.round[2].position, 1.2f);
            yield return Picture("m01-05-gate");
            yield return Tap(Key.E);
            CollectionAssert.AreEqual(new[] { "o01" }, _game.CompletedObjectives);

            yield return Go(At(3, -6), At(5.6f, 8.85f));
            yield return WalkTo(_world.ruwan.position, 1.6f);
            yield return Tap(Key.E);
            yield return Read(0, ("a", "m01-06-log"));
            yield return Go(At(5.6f, 8.85f), At(5.6f, -1));
            yield return WalkTo(_world.asela.position, 1.7f);
            yield return Tap(Key.E);
            yield return Read(1, ("c", "m01-07-asela"));
            CollectionAssert.AreEqual(new[] { "o01", "o02" }, _game.CompletedObjectives);
            yield return WaitForDark();

            yield return Go(At(3, -6), At(-3, -7), At(-9, -7), At(-9, -4));
            yield return Picture("m01-08-barracks");
            for (var i = 0; i < 12; i++)
            {
                Assert.AreEqual((i, 13), _game.Progress);
                yield return WalkTo(At(-9, _game.Targets.First().z), 0.35f);
                StringAssert.StartsWith("box", _game.Nearby?.Id);
                yield return Tap(Key.E);
                if (i == 5) yield return Picture("m01-09-box");
            }
            yield return WalkTo(_world.ruwan.position, 1.6f);
            Assert.AreEqual("ruwan", _game.Nearby?.Id);
            yield return Tap(Key.E);
            yield return Read(1, ("b", "m01-10-ruwan"));
            Assert.AreEqual((13, 13), _game.Progress);
            Assert.AreEqual(13, _world.boxes.Count(b => b.position.z > 10.3f), "All thirteen boxes must stand on the table.");
            yield return Go(At(-9, 8.8f));
            yield return Picture("m01-11-table");
            yield return WalkTo(_world.writing.position, 1.3f);
            yield return Tap(Key.E);
            yield return Read(0, ("a", "m01-12-ledger"), ("b", "m01-13-writing"));
            yield return WaitForDark();

            yield return Go(At(-9, 8.6f), At(-9, -7), At(-3, -6));
            yield return Picture("m01-14-dawn");
            yield return WalkTo(_world.asela.position, 1.7f);
            yield return Tap(Key.E);
            yield return Read(1);
            for (var until = Time.time + 40; _game.State == GameState.Playing;)
            {
                Assert.Less(Time.time, until, "The conversation at the gate must begin.");
                yield return WalkTo(_world.asela.position, 1.8f);
            }
            yield return Read(0, ("a", "m01-15-soldiers"), ("d", "m01-16-asela-gate"), ("h", "m01-17-doors"));
            CollectionAssert.AreEqual(new[] { "o01", "o02", "o03", "o04" }, _game.CompletedObjectives);
            yield return new WaitForSeconds(4f);
            yield return Picture("m01-18-lights");
            yield return new WaitForSeconds(6f);
            Assert.IsTrue(_world.villageLights.All(l => !l.activeSelf));
            for (var until = Time.time + 6; _game.State != GameState.Results && Time.time < until;) yield return null;
            Assert.AreEqual(GameState.Results, _game.State);
            CollectionAssert.AreEqual(new[] { "m01.asked_who", "m01.lighter_kept", "m01.no_more_names", "m01.called_ruwan" }, _game.RememberedChoices);
            yield return Picture("m01-19-results");

            _game.PlayNext();
            yield return null;
            yield return null;
            yield return null;
            Assert.AreEqual("Checkpoint", SceneManager.GetActiveScene().name);
        }

        private string Hint() => _game.HintKey;

        [UnityTest, Timeout(150000)]
        public IEnumerator The_film_tells_the_story_and_leads_into_the_mission()
        {
            _game.NewGame();
            var said = 0;
            for (var i = 1; i <= 7; i++)
            {
                Assert.IsTrue(_game.InFilm);
                Assert.AreEqual("f" + i, _game.Dialogue.Current.Id);
                if (_game.Voice.Has(_game.Dialogue.Current.Key)) said++;
                yield return new WaitForSeconds(_game.LineSeconds * 0.45f);
                yield return Picture("film-" + i);
                // The last one must go on by itself.
                if (i < 7) _game.AdvanceDialogue();
            }
            Assert.AreEqual(6, said, "The narrator speaks in every shot except the title.");
            for (var until = Time.time + 8; _game.InFilm && Time.time < until;) yield return null;
            Assert.AreEqual("a", _game.Dialogue.Current.Id);
            Assert.IsFalse(_world.film.Running);
            Assert.IsFalse(_world.film.wideLand.activeSelf);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Every_line_has_a_voice_and_the_mouth_moves_with_it()
        {
            var silent = _game.Content.Dialogues.SelectMany(d => d.Nodes).SelectMany(n => n.Choices.Select(c => c.Key).Append(n.Key))
                .Where(k => !_game.Voice.Has(k));
            CollectionAssert.AreEquivalent(new[] { "m01.title", "m01.c08" }, silent);

            _game.NewGame();
            _game.SkipFilm();
            _game.AdvanceDialogue();
            Assert.AreEqual("nimal", _game.Dialogue.Current.Speaker);
            float Moved(Transform who)
            {
                var jaw = who.GetComponentsInChildren<Transform>().First(t => t.name.EndsWith("MJaw"));
                return jaw.localEulerAngles.x + jaw.localEulerAngles.y * 3 + jaw.localEulerAngles.z * 7;
            }
            var mine = new System.Collections.Generic.HashSet<int>();
            var his = new System.Collections.Generic.HashSet<int>();
            for (var until = Time.time + 1.8f; Time.time < until;)
            {
                yield return null;
                mine.Add(Mathf.RoundToInt(Moved(_nimal) * 2));
                his.Add(Mathf.RoundToInt(Moved(_world.ruwan) * 2));
            }
            Assert.Greater(mine.Count, 4, "The mouth of the speaker must move.");
            Assert.AreEqual(1, his.Count, "The mouth of the listener must stay still.");
        }

        /// <summary>Measures the finished mix inside the game, so it also works when the computer has no working sound output.</summary>
        [UnityTest, Timeout(60000)]
        public IEnumerator The_camp_can_be_heard_and_volume_zero_is_silent()
        {
            _game.NewGame();
            yield return Read(0);
            yield return new WaitForSeconds(2.5f);
            float loud = 0, quiet = 0;
            for (var i = 0; i < 30; i++, loud = Mathf.Max(loud, Loudness())) yield return null;
            Debug.Log($"Camp loudness: {loud:F4}");
            Assert.Greater(loud, 0.003f, "The camp must be heard.");
            for (var i = 0; i < 10; i++) _game.SetVolume(_game.Volume - 1);
            yield return new WaitForSeconds(0.5f);
            for (var i = 0; i < 30; i++, quiet = Mathf.Max(quiet, Loudness())) yield return null;
            Assert.Less(quiet, 0.0001f);
        }

        private static float Loudness()
        {
            var wave = new float[1024];
            AudioListener.GetOutputData(wave, 0);
            return Mathf.Sqrt(wave.Average(s => s * s));
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator The_tutorial_works_with_a_gamepad()
        {
            _gamepad = InputSystem.AddDevice<Gamepad>("Test gamepad");
            _game.NewGame();
            yield return Read(0);
            Assert.AreEqual("ui.hint.walk", Hint());
            yield return WalkTheRound(false);
            Assert.IsTrue(_game.UsingGamepad);
            Assert.AreEqual("ui.hint.look", Hint());
            for (var until = Time.time + 5; Hint() == "ui.hint.look" && Time.time < until;)
            {
                InputSystem.QueueStateEvent(_gamepad, new GamepadState { rightStick = new Vector2(1, 0) });
                yield return null;
            }
            Assert.AreEqual("ui.hint.use", Hint());
            InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(GamepadButton.West));
            yield return null;
            yield return null;
            Assert.AreEqual((1, 3), _game.Progress);
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator Mission_1_continues_in_the_middle_of_the_round()
        {
            _game.NewGame();
            yield return Read(0);
            yield return WalkTheRound(false);
            _game.Interact();
            yield return Load();
            Assert.IsTrue(_game.CanContinue);
            _game.ContinueGame();
            Assert.AreEqual(GameState.Playing, _game.State, "The opening is not shown twice.");
            Assert.AreEqual((1, 3), _game.Progress);
            Assert.AreEqual(2, _game.Targets.Count());
        }
    }
}
