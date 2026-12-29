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
    /// <summary>Plays the prototype in the real scene. Pictures go to game/Logs/Screens for a person to look at.</summary>
    public class PrototypeTests
    {
        private string _saves;
        private GameController _game;
        private CheckpointWorld _world;
        private Transform _nimal;
        private Keyboard _keyboard;
        private float _walked;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _walked = 0;
            _saves = Path.Combine(Path.GetTempPath(), "echoes-play-" + Guid.NewGuid());
            GameController.SaveFolderOverride = _saves;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            _keyboard = InputSystem.AddDevice<Keyboard>("Test keyboard");
            yield return Load();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            InputSystem.RemoveDevice(_keyboard);
            Time.timeScale = 1;
            GameController.SaveFolderOverride = null;
            if (Directory.Exists(_saves)) Directory.Delete(_saves, true);
            yield return null;
        }

        private IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("Checkpoint");
            yield return null;
            _game = UnityEngine.Object.FindAnyObjectByType<GameController>();
            _world = UnityEngine.Object.FindAnyObjectByType<CheckpointWorld>();
            _nimal = UnityEngine.Object.FindAnyObjectByType<PlayerMovement>().transform;
        }

        private void Hold(params Key[] keys) => InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys));

        private IEnumerator Tap(Key key)
        {
            Hold(key);
            yield return null;
            yield return null;
            Hold();
            yield return null;
        }

        /// <summary>Walks with the real keys, steering by the camera direction, until close to the place.</summary>
        private IEnumerator WalkTo(Vector3 place, float near)
        {
            var until = Time.time + 30;
            var last = _nimal.position;
            while (Vector3.ProjectOnPlane(place - _nimal.position, Vector3.up).magnitude > near)
            {
                Assert.Less(Time.time, until, $"Could not walk to {place}. Stopped at {_nimal.position}.");
                var way = Quaternion.Inverse(Quaternion.Euler(0, Camera.main.transform.eulerAngles.y, 0)) * (place - _nimal.position).normalized;
                Hold(new[] { (way.z > 0.38f, Key.W), (way.z < -0.38f, Key.S), (way.x > 0.38f, Key.D), (way.x < -0.38f, Key.A) }
                    .Where(k => k.Item1).Select(k => k.Item2).ToArray());
                yield return null;
                _walked += (_nimal.position - last).magnitude;
                last = _nimal.position;
            }
            Hold();
            yield return null;
            yield return null;
        }

        private IEnumerator Picture(string name)
        {
            for (var i = 0; i < 4; i++) yield return null;
            var folder = Path.Combine(Application.dataPath, "..", "Logs", "Screens");
            Directory.CreateDirectory(folder);
            var panel = UnityEngine.Object.FindAnyObjectByType<UIDocument>().panelSettings;
            var target = new RenderTexture(1920, 1080, 24);
            var camera = Camera.main;
            camera.targetTexture = target;
            camera.Render();
            camera.targetTexture = null;
            panel.targetTexture = target;
            panel.clearColor = false;
            panel.clearDepthStencil = true;
            yield return null;
            // WaitForEndOfFrame never returns in batch mode, so wait for whole frames.
            yield return null;
            RenderTexture.active = target;
            var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            RenderTexture.active = null;
            panel.targetTexture = null;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
            UnityEngine.Object.Destroy(image);
            target.Release();
            yield return null;
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator The_mission_can_be_played_from_menu_to_results_with_the_keyboard()
        {
            Assert.AreEqual(GameState.Menu, _game.State);
            Assert.IsFalse(_game.CanContinue);
            yield return Picture("1-menu-en");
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
            _game.ChooseDialogue(1);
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
            for (var i = 0; i < 5; i++) yield return null;
            Assert.AreEqual(GameState.Playing, _game.State);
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
