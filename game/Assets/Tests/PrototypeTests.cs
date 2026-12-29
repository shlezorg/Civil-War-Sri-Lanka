using System;
using System.Collections;
using System.IO;
using System.Linq;
using EchoesNorth.Core;
using EchoesNorth.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace EchoesNorth.PlayTests
{
    /// <summary>Plays the checkpoint scene.</summary>
    public class PrototypeTests : PlayTest
    {
        private CheckpointWorld _world;

        protected override string SceneName => "Checkpoint";

        protected override void Loaded() => _world = UnityEngine.Object.FindAnyObjectByType<CheckpointWorld>();

        [UnityTest, Timeout(180000)]
        public IEnumerator The_mission_can_be_played_from_menu_to_results_with_the_keyboard()
        {
            Assert.AreEqual(GameState.Menu, _game.State);
            Assert.IsFalse(_game.CanContinue);
            yield return Picture("1-menu");
            _game.StartMission("p01");
            yield return Picture("2-start");
            var steps = _nimal.GetComponent<Footsteps>();
            var bus = _world.bus.GetComponent<EngineSound>();

            yield return WalkTo(_world.crank.position, 1.5f);
            Assert.IsNull(_game.Nearby, "The barrier must wait for the other objectives.");
            yield return WalkTo(_world.teacher.position, 1.8f);
            Assert.AreEqual("teacher", _game.Nearby?.Id);
            yield return Picture("3-prompt");
            yield return Tap(Key.E);
            Assert.AreEqual(GameState.Dialogue, _game.State);
            _game.AdvanceDialogue();
            yield return Picture("4-choice");
            _game.ChooseDialogue(0);
            Assert.AreEqual("p01.c01", _game.Said, "Nimal must say his answer aloud.");
            _game.AdvanceDialogue();
            _game.AdvanceDialogue();
            _game.AdvanceDialogue();
            Assert.AreEqual(GameState.Playing, _game.State);
            CollectionAssert.AreEqual(new[] { "talk" }, _game.CompletedObjectives);

            yield return WalkTo(_world.patient.position, 1.4f);
            yield return Tap(Key.E);
            Assert.IsTrue(_world.PatientFollowing);
            // Around the queue and behind the bus, as a player would go.
            yield return WalkTo(new Vector3(5, 0, -1), 0.6f);
            yield return WalkTo(new Vector3(5, 0, -12), 1f);
            yield return WalkTo(new Vector3(-5, 0, -12), 1f);
            yield return WalkTo(_world.shade.position, 0.8f);
            // He walks more slowly than Nimal.
            for (var until = Time.time + 25; _world.PatientFollowing && Time.time < until;) yield return null;
            CollectionAssert.AreEqual(new[] { "talk", "patient" }, _game.CompletedObjectives);
            // Time to sit down.
            yield return new WaitForSeconds(1f);
            yield return Picture("5-shade");

            yield return WalkTo(new Vector3(-5, 0, 3.2f), 1f);
            yield return WalkTo(_world.crank.position, 1.2f);
            Assert.AreEqual("barrier", _game.Nearby?.Id);
            Assert.That(_walked / steps.Count, Is.InRange(0.5f, 1.1f), $"Metres for each footstep heard, after {_walked:F0} metres.");
            yield return Tap(Key.E);
            Assert.IsTrue(_world.barrierSound.isPlaying);
            Assert.AreEqual(0, bus.drive.volume, 0.01f);
            yield return new WaitForSeconds(3f);
            Assert.Greater(bus.drive.volume, 0.1f, "The engine must be heard working when the bus drives.");
            Assert.Greater(_world.barrierArm.Find("End").position.y, 5f, "The end of the barrier must be up in the air.");
            yield return Picture("6-barrier");
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(GameState.Results, _game.State);
            yield return Picture("7-results");
            _game.ReturnToMenu();
            Assert.IsFalse(_game.CanContinue, "A finished mission starts again. It is not continued.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator A_half_finished_game_continues_after_restart()
        {
            _game.StartMission("p01");
            yield return WalkTo(_world.teacher.position, 1.8f);
            _game.Interact();
            _game.AdvanceDialogue();
            Choose(1);
            _game.AdvanceDialogue();
            _game.AdvanceDialogue();
            yield return Load();
            Assert.IsTrue(_game.CanContinue);
            _game.ContinueGame();
            CollectionAssert.AreEqual(new[] { "talk" }, _game.CompletedObjectives);
            Assert.AreEqual("patient", _game.CurrentObjective.Id);
            CollectionAssert.AreEqual(new[] { "p01.followed_rules" }, _game.RememberedChoices);
        }

        [UnityTest]
        public IEnumerator Pausing_stops_the_game_and_escape_resumes_it()
        {
            _game.StartMission("p01");
            yield return null;
            yield return Tap(Key.Escape);
            Assert.AreEqual(GameState.Paused, _game.State);
            var before = _nimal.position;
            Hold(Key.W);
            for (var i = 0; i < 20; i++) yield return null;
            Assert.AreEqual(before, _nimal.position);
            Assert.IsTrue(AudioListener.pause);
            Hold();
            yield return Picture("8-pause");
            yield return Tap(Key.Escape);
            Assert.AreEqual(GameState.Playing, _game.State);
            Assert.IsFalse(AudioListener.pause);
        }

        [UnityTest]
        public IEnumerator The_volume_is_remembered_and_a_new_game_keeps_it()
        {
            Assert.AreEqual(8, _game.Volume);
            for (var i = 0; i < 5; i++) _game.SetVolume(_game.Volume - 1);
            Assert.AreEqual(0.3f, AudioListener.volume, 0.001f);
            _game.StartMission("p01");
            yield return Load();
            Assert.AreEqual(3, _game.Volume);
            Assert.AreEqual(0.3f, AudioListener.volume, 0.001f);
            for (var i = 0; i < 5; i++) _game.SetVolume(_game.Volume - 1);
            Assert.AreEqual(0, _game.Volume);
            File.WriteAllText(Path.Combine(_saves, "settings.json"), "broken");
            yield return Load();
            Assert.AreEqual(8, _game.Volume, "Damaged settings must not stop the game.");
        }

        [UnityTest]
        public IEnumerator A_damaged_save_is_reported_and_does_not_stop_the_game()
        {
            Directory.CreateDirectory(_saves);
            File.WriteAllText(Path.Combine(_saves, "slot1.json"), "broken");
            yield return Load();
            Assert.AreEqual(LoadStatus.Damaged, _game.SaveStatus);
            Assert.IsFalse(_game.CanContinue);
            yield return Picture("9-damaged-save");
            _game.StartMission("p01");
            Assert.AreEqual(GameState.Playing, _game.State);
        }

        [UnityTest]
        public IEnumerator Menu_buttons_work_with_the_keyboard()
        {
            if (Application.isEditor && Application.isBatchMode)
                Assert.Ignore("Menus need a focused window. This test runs in the Windows build.");
            for (var i = 0; i < 5; i++) yield return null;
            yield return Tap(Key.Enter);
            for (var until = Time.time + 20; SceneManager.GetActiveScene().name != "Camp" && Time.time < until;) yield return null;
            yield return null;
            yield return null;
            Find();
            Assert.AreEqual("m01", _game.Mission.Id);
            Assert.AreEqual(GameState.Dialogue, _game.State, "A new game begins with the opening of Mission 1.");
            Assert.IsTrue(_game.InFilm);
            yield return Tap(Key.Enter);
            Assert.AreEqual("a", _game.Dialogue.Current.Id, "Enter must go past the film.");
            yield return Tap(Key.Enter);
            Assert.AreEqual("b", _game.Dialogue.Current.Id, "Enter must move the conversation on.");
        }

        [UnityTest]
        public IEnumerator The_language_is_Sinhala_at_first_and_a_choice_is_remembered()
        {
            Assert.AreEqual("si", _game.Text.Language);
            _game.SetLanguage("en");
            yield return Load();
            Assert.AreEqual("en", _game.Text.Language);
        }

        [UnityTest]
        public IEnumerator The_menu_changes_language()
        {
            foreach (var language in new[] { "si", "ta" })
            {
                _game.SetLanguage(language);
                yield return null;
                var button = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement.Q<Button>("ui.menu.new_game");
                Assert.AreEqual(_game.Text.Get("ui.menu.new_game").Text, button.text);
                Assert.IsFalse(_game.Text.Get("ui.menu.new_game").IsFallback);
                yield return Picture("menu-" + language);
            }
        }
    }
}
