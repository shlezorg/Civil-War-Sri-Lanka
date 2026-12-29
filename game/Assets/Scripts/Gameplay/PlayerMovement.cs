using UnityEngine;

namespace EchoesNorth.Gameplay
{
    /// <summary>Walks the character relative to the camera and turns the point the camera follows.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMovement : MonoBehaviour
    {
        [SerializeField] private Transform cameraTarget = null!;
        [SerializeField] private float speed = 2.6f;

        private CharacterController _body = null!;
        private float _yaw, _pitch = 12f, _fall;

        private void Awake() => _body = GetComponent<CharacterController>();

        public void Place(Vector3 position, float yaw)
        {
            _body.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            _body.enabled = true;
            _yaw = yaw;
            _pitch = 12f;
            _fall = 0;
            cameraTarget.rotation = Quaternion.Euler(_pitch, _yaw, 0);
        }

        public void Tick(Vector2 move, Vector2 look)
        {
            _yaw += look.x;
            _pitch = Mathf.Clamp(_pitch - look.y, -20f, 60f);
            var direction = Quaternion.Euler(0, _yaw, 0) * new Vector3(move.x, 0, move.y);
            _fall = _body.isGrounded ? -1f : _fall + Physics.gravity.y * Time.deltaTime;
            _body.Move((direction * speed + Vector3.up * _fall) * Time.deltaTime);
            if (direction.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 600f * Time.deltaTime);
            cameraTarget.rotation = Quaternion.Euler(_pitch, _yaw, 0);
        }
    }
}
