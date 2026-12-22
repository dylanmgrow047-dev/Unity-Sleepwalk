using UnityEngine;
using Sleepwalk.Core;
using Sleepwalk.Player;

namespace Sleepwalk.Interaction
{
    /// <summary>
    /// Decides what the player is looking at and lets them press E to use it.
    /// Put this on the Player. It uses the same rule as the original game: a target counts if it is within range
    /// and inside a cone around the crosshair; the one closest to the crosshair line wins (with a small distance penalty).
    /// </summary>
    public class InteractionSensor : MonoBehaviour
    {
        public PlayerController player;
        public Transform cameraTransform;

        [Tooltip("Cosine of the aiming cone. 0.72 = about 44 degrees (the original game's value).")]
        public float minAimDot = 0.72f;
        [Tooltip("How much farther-away targets are penalised (original: 0.14).")]
        public float distanceBias = 0.14f;

        public Interactable Current { get; private set; }

        void Update()
        {
            if (player == null || cameraTransform == null || !player.InputEnabled)
            {
                SetCurrent(null);
                return;
            }

            Vector3 eye = cameraTransform.position;
            Vector3 look = cameraTransform.forward;
            Interactable best = null;
            float bestScore = float.MaxValue;

            FindBest(eye, look, ref best, ref bestScore);
            SetCurrent(best);

            if (best != null && GameInput.InteractPressed()) best.Interact();
        }

        void FindBest(Vector3 eye, Vector3 look, ref Interactable best, ref float bestScore)
        {
            var all = Interactable.All;
            for (int i = 0; i < all.Count; i++)
            {
                Interactable it = all[i];
                if (it == null || !it.IsAvailable) continue;

                Vector3 toTarget = it.AimPoint - eye;
                float distance = toTarget.magnitude;
                if (distance > it.maxDistance || distance < 0.01f) continue;

                float dot = Vector3.Dot(toTarget / distance, look);
                if (dot < minAimDot) continue;   // not really aimed at it

                float perpendicular = distance * Mathf.Sqrt(Mathf.Max(0f, 1f - dot * dot));
                float score = perpendicular + distance * distanceBias;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = it;
                }
            }
        }

        void SetCurrent(Interactable target)
        {
            Current = target;
            InteractionHud hud = InteractionHud.Instance;
            if (hud == null) return;
            if (target == null) hud.ClearPrompt();
            else hud.ShowPrompt(target.GetPrompt());
        }

        void OnDisable()
        {
            if (InteractionHud.Instance != null) InteractionHud.Instance.ClearPrompt();
        }
    }
}
