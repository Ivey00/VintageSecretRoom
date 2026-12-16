using UnityEngine;
using UnityEngine.InputSystem;

namespace VintageSecretRoom
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class VintageFirstPersonController : MonoBehaviour
    {
        public Camera view;
        [Min(.1f)] public float walkingSpeed = 2.3f;
        [Min(.001f)] public float mouseSensitivity = .085f;
        public float gravity = -20f;
        public bool ControlsEnabled { get; private set; } = true;
        CharacterController controller;
        float pitch, verticalSpeed;
        Vector3 velocity;
        public Vector2 MovementInput { get; private set; }

        void Awake() { controller = GetComponent<CharacterController>(); }
        public void SetControls(bool enabled)
        {
            ControlsEnabled = enabled;
            velocity = Vector3.zero;
            MovementInput = Vector2.zero;
            verticalSpeed = -2f;
        }
        void Update()
        {
            if (!ControlsEnabled) return;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null) return;
            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                var delta = mouse.delta.ReadValue() * mouseSensitivity;
                transform.Rotate(0, delta.x, 0);
                pitch = Mathf.Clamp(pitch - delta.y, -78, 78);
                view.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            }
            var input = new Vector2(
                (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed || keyboard.qKey.isPressed ? 1 : 0),
                (keyboard.wKey.isPressed || keyboard.zKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0));
            MovementInput = Vector2.ClampMagnitude(input, 1);
            var target = (transform.right * MovementInput.x + transform.forward * MovementInput.y) * walkingSpeed;
            velocity = Vector3.MoveTowards(velocity, target, 16f * Time.deltaTime);
            if (controller.isGrounded && verticalSpeed < 0) verticalSpeed = -2f;
            verticalSpeed += gravity * Time.deltaTime;
            controller.Move((velocity + Vector3.up * verticalSpeed) * Time.deltaTime);
        }
    }
}
