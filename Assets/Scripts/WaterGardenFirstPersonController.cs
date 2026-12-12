using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Joy.WaterGarden
{
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public sealed class WaterGardenFirstPersonController : MonoBehaviour
    {
        public Transform view;
        [Min(0.1f)] public float walkSpeed = 2.2f;
        [Min(0.1f)] public float fastWalkSpeed = 3.5f;
        [Min(0.01f)] public float mouseSensitivity = 0.12f;
        private CharacterController motor;
        private Vector3 spawn;
        private Quaternion spawnRotation;
        private float pitch;
        private bool captured;

        private void Awake()
        {
            motor = GetComponent<CharacterController>();
            if (view == null)
            {
                Camera cam = GetComponentInChildren<Camera>();
                if (cam != null) view = cam.transform;
            }
            if (view == null)
            {
                Debug.LogError("Water Garden: assign the player's camera.", this);
                enabled = false;
                return;
            }
            spawn = transform.position;
            spawnRotation = transform.rotation;
            pitch = Mathf.DeltaAngle(0, view.localEulerAngles.x);
        }

        private void Update()
        {
            Vector2 move = Vector2.zero;
            Vector2 look = Vector2.zero;
            bool click = false, escape = false, faster = false, reset = false;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            var m = Mouse.current;
            if (k != null)
            {
                move.x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f)
                       - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
                move.y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f)
                       - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
                escape = k.escapeKey.wasPressedThisFrame;
                faster = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
                reset = k.rKey.wasPressedThisFrame;
            }
            if (m != null)
            {
                click = m.leftButton.wasPressedThisFrame;
                look = m.delta.ReadValue() * mouseSensitivity;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            move.x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                   - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            move.y = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                   - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
            escape = Input.GetKeyDown(KeyCode.Escape);
            faster = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            reset = Input.GetKeyDown(KeyCode.R);
            click = Input.GetMouseButtonDown(0);
            look = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"))
                   * (mouseSensitivity * 15f);
#endif
            if (escape) ReleaseCursor();
            if (captured && Cursor.lockState != CursorLockMode.Locked) ReleaseCursor();
            if (click && !escape && !captured)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                captured = true;
                look = Vector2.zero;
            }

            if (captured)
            {
                transform.Rotate(0f, look.x, 0f, Space.Self);
                pitch = Mathf.Clamp(pitch - look.y, -80f, 80f);
                view.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                move = Vector2.ClampMagnitude(move, 1f);
            }
            else move = Vector2.zero;

            if ((captured && reset) || transform.position.y < spawn.y - 5f)
            {
                motor.enabled = false;
                transform.SetPositionAndRotation(spawn, spawnRotation);
                motor.enabled = true;
                pitch = 0f;
                view.localRotation = Quaternion.identity;
                return;
            }

            Vector3 direction = transform.right * move.x + transform.forward * move.y;
            motor.SimpleMove(direction * (faster ? fastWalkSpeed : walkSpeed));
        }

        private void ReleaseCursor()
        {
            captured = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnDisable() => ReleaseCursor();
        private void OnApplicationFocus(bool focus)
        {
            if (!focus) ReleaseCursor();
        }
    }
}
