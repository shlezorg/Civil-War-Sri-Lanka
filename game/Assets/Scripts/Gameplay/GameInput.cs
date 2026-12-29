using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoesNorth.Gameplay
{
    /// <summary>All controls in one place, for keyboard with mouse and for gamepad.</summary>
    public sealed class GameInput : IDisposable
    {
        private readonly InputActionMap _map = new InputActionMap("Game");
        private readonly InputAction _move, _mouse, _stick, _interact, _pause;

        public GameInput()
        {
            _move = _map.AddAction("Move", InputActionType.Value);
            _move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            _move.AddBinding("<Gamepad>/leftStick");
            _mouse = _map.AddAction("LookMouse", InputActionType.Value, "<Mouse>/delta");
            _stick = _map.AddAction("LookStick", InputActionType.Value, "<Gamepad>/rightStick");
            _interact = _map.AddAction("Interact", InputActionType.Button, "<Keyboard>/e");
            _interact.AddBinding("<Gamepad>/buttonWest");
            _pause = _map.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            _pause.AddBinding("<Gamepad>/start");
            _map.actionTriggered += c => UsingGamepad = c.control.device is Gamepad;
            _map.Enable();
        }

        /// <summary>True when the last control used was on a gamepad, so prompts can name the right button.</summary>
        public bool UsingGamepad { get; private set; }
        public Vector2 Move => Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f);
        /// <summary>Degrees to turn this frame.</summary>
        public Vector2 Look => _mouse.ReadValue<Vector2>() * 0.12f + _stick.ReadValue<Vector2>() * (150f * Time.deltaTime);
        public bool InteractPressed => _interact.WasPressedThisFrame();
        public bool PausePressed => _pause.WasPressedThisFrame();
        public void Dispose() => _map.Dispose();
    }
}
