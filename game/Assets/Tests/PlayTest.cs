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
    /// <summary>
    /// Shared by the tests that play a real scene with a virtual keyboard or gamepad.
    /// Pictures go to game/Logs/Screens for a person to look at.
    /// </summary>
    public abstract class PlayTest
    {
        protected string _saves;
        protected GameController _game;
        protected Transform _nimal;
        protected Keyboard _keyboard;
        /// <summary>When a test sets this, walking uses its stick instead of the keyboard.</summary>
        protected Gamepad _gamepad;
        protected float _walked;

        protected abstract string SceneName { get; }
        protected abstract void Loaded();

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
            if (_gamepad != null) InputSystem.RemoveDevice(_gamepad);
            _gamepad = null;
            Time.timeScale = 1;
            GameController.SaveFolderOverride = null;
            if (Directory.Exists(_saves)) Directory.Delete(_saves, true);
            yield return null;
        }

        protected IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync(SceneName);
            yield return null;
            Find();
        }

        /// <summary>Finds the game again after a scene was loaded.</summary>
        protected void Find()
        {
            _game = UnityEngine.Object.FindAnyObjectByType<GameController>();
            _nimal = UnityEngine.Object.FindAnyObjectByType<PlayerMovement>().transform;
            Loaded();
        }

        /// <summary>Gives an answer, and does not wait for Nimal to finish saying it.</summary>
        protected void Choose(int index)
        {
            _game.ChooseDialogue(index);
            if (_game.Said != null) _game.AdvanceDialogue();
        }

        protected void Hold(params Key[] keys) => InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys));

        protected IEnumerator Tap(Key key)
        {
            Hold(key);
            yield return null;
            yield return null;
            Hold();
            yield return null;
        }

        /// <summary>Walks with the real keys, steering by the camera direction, until close to the place.</summary>
        protected IEnumerator WalkTo(Vector3 place, float near)
        {
            var until = Time.time + 60;
            var last = _nimal.position;
            while (Vector3.ProjectOnPlane(place - _nimal.position, Vector3.up).magnitude > near)
            {
                Assert.Less(Time.time, until, $"Could not walk to {place}. Stopped at {_nimal.position}.");
                var way = Quaternion.Inverse(Quaternion.Euler(0, Camera.main.transform.eulerAngles.y, 0)) * (place - _nimal.position).normalized;
                if (_gamepad != null) InputSystem.QueueStateEvent(_gamepad, new GamepadState { leftStick = new Vector2(way.x, way.z).normalized });
                else Hold(new[] { (way.z > 0.38f, Key.W), (way.z < -0.38f, Key.S), (way.x > 0.38f, Key.D), (way.x < -0.38f, Key.A) }
                    .Where(k => k.Item1).Select(k => k.Item2).ToArray());
                yield return null;
                _walked += (_nimal.position - last).magnitude;
                last = _nimal.position;
            }
            if (_gamepad != null) InputSystem.QueueStateEvent(_gamepad, new GamepadState());
            else Hold();
            yield return null;
            yield return null;
        }

        protected static Vector3 At(float x, float z) => new Vector3(x, 0, z);

        protected IEnumerator Go(params Vector3[] way)
        {
            foreach (var place in way) yield return WalkTo(place, 0.7f);
        }

        /// <summary>Reads a conversation to its end, always taking the same choice. Takes a picture of the named lines.</summary>
        protected IEnumerator Read(int choice, params (string Line, string Picture)[] pictures)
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

        protected IEnumerator Picture(string name)
        {
            for (var i = 0; i < 4; i++) yield return null;
            var folder = Path.Combine(Application.dataPath, "..", "Logs", "Screens");
            Directory.CreateDirectory(folder);
            var document = UnityEngine.Object.FindAnyObjectByType<UIDocument>();
            document.rootVisualElement.Query<TextElement>().ForEach(t => StringAssert.DoesNotContain("[[", t.text, "A text is missing in picture " + name));
            var panel = document.panelSettings;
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
    }
}
