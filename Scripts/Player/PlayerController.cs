using UnityEngine;
using Sleepwalk.Core;

namespace Sleepwalk.Player
{
    /// <summary>
    /// First-person walking controller, ported from the original game's PlayerController.
    /// Every number below is the original game's value, and all of them can be tuned in the Inspector.
    /// Put this on an empty GameObject that also has a CharacterController. The camera must be a child.
    /// The GameObject's position is the player's FEET.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Speeds (meters per second)")]
        public float walkSpeed = 4.5f;
        public float sprintSpeed = 7.2f;
        public float crouchSpeed = 2.4f;
        public float jumpVelocity = 7.4f;
        public float gravity = 20f;

        [Header("Body")]
        public float radius = 0.42f;
        public float standHeight = 1.72f;
        public float crouchHeight = 1.05f;
        public float standEyeHeight = 1.7f;
        public float crouchEyeHeight = 1.05f;
        [Tooltip("How fast the eyes drop/rise when crouching (original: 10)")]
        public float eyeLerpRate = 10f;

        [Header("Mouse look")]
        public float mouseSensitivity = 1f;
        [Tooltip("Radians of turn per mouse pixel at sensitivity 1 (original: 0.0022)")]
        public float radiansPerPixel = 0.0022f;
        public float maxPitchDegrees = 79.2f;

        [Header("Head bob")]
        public float bobAmplitude = 0.055f;
        public float walkBobRate = 8.5f;
        public float sprintBobRate = 12f;
        public float crouchBobRate = 5.5f;

        [Header("References")]
        [Tooltip("The camera (a child of this object)")]
        public Transform cameraTransform;

        /// <summary>The GameManager switches this on and off (off on the title screen and in the pause menu).</summary>
        public bool InputEnabled { get; set; } = true;

        /// TEMP///
        void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public bool IsMoving { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsGrounded => grounded;
        public float Yaw => yaw;
        public float Pitch => pitch;

        CharacterController controller;
        float yaw;
        float pitch;
        float verticalVelocity;
        float eyeHeight;
        float bobPhase;
        bool grounded;

        void Awake()
        {
            EnsureController();
            eyeHeight = standEyeHeight;
        }

        void EnsureController()
        {
            if (controller != null) return;
            controller = GetComponent<CharacterController>();
            controller.radius = radius;
            controller.stepOffset = 0.3f;
            controller.slopeLimit = 50f;
            ApplyBodyShape(standHeight);
        }

        void ApplyBodyShape(float height)
        {
            controller.height = height;
            controller.center = new Vector3(0f, height * 0.5f, 0f);
        }

        /// <summary>Instantly move the player (feet position) and turn them. yaw is in Unity degrees (0 = looking along +Z).</summary>
        public void Teleport(Vector3 feetPosition, float yawDegrees, float pitchDegrees = 0f)
        {
            EnsureController();
            controller.enabled = false;
            transform.position = feetPosition;
            controller.enabled = true;
            yaw = yawDegrees;
            pitch = pitchDegrees;
            verticalVelocity = 0f;
            grounded = false;
            eyeHeight = standEyeHeight;
            bobPhase = 0f;
            ApplyBodyShape(standHeight);
            ApplyPose(0f);
        }

        void Update()
        {
            if (!InputEnabled) return;
            float dt = Mathf.Min(0.05f, Time.deltaTime);

            // ---- Look ----
            Vector2 look = GameInput.LookPixels();
            float degreesPerPixel = radiansPerPixel * mouseSensitivity * Mathf.Rad2Deg;
            yaw += look.x * degreesPerPixel;
            pitch = Mathf.Clamp(pitch - look.y * degreesPerPixel, -maxPitchDegrees, maxPitchDegrees);

            // ---- Walk / sprint / crouch ----
            IsCrouching = GameInput.CrouchHeld();
            IsSprinting = GameInput.SprintHeld() && !IsCrouching;
            float speed = IsCrouching ? crouchSpeed : IsSprinting ? sprintSpeed : walkSpeed;

            Vector2 input = GameInput.Move();
            IsMoving = input.sqrMagnitude > 0.001f;
            Vector3 wish = Quaternion.Euler(0f, yaw, 0f) * new Vector3(input.x, 0f, input.y);

            // ---- Jump and gravity ----
            if (grounded && verticalVelocity <= 0f) verticalVelocity = -2f; // keeps us stuck to the floor
            if (grounded && GameInput.JumpHeld()) verticalVelocity = jumpVelocity;
            verticalVelocity -= gravity * dt;

            Vector3 velocity = wish * speed + Vector3.up * verticalVelocity;
            CollisionFlags flags = controller.Move(velocity * dt);
            if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f) verticalVelocity = 0f;
            grounded = controller.isGrounded;

            // ---- Crouch body shape ----
            float targetHeight = IsCrouching ? crouchHeight : standHeight;
            if (!Mathf.Approximately(controller.height, targetHeight))
                ApplyBodyShape(Mathf.MoveTowards(controller.height, targetHeight, 6f * dt));

            // ---- Eyes and head bob ----
            float targetEye = IsCrouching ? crouchEyeHeight : standEyeHeight;
            eyeHeight = Mathf.Lerp(eyeHeight, targetEye, dt * eyeLerpRate);

            float bobOffset = 0f;
            if (IsMoving && grounded)
            {
                float rate = IsSprinting ? sprintBobRate : IsCrouching ? crouchBobRate : walkBobRate;
                bobPhase += dt * rate;
                bobOffset = Mathf.Sin(bobPhase) * bobAmplitude;
            }

            ApplyPose(bobOffset);
        }

        void ApplyPose(float bobOffset)
        {
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (cameraTransform != null)
            {
                cameraTransform.localPosition = new Vector3(0f, eyeHeight + bobOffset, 0f);
                cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
        }
    }
}
