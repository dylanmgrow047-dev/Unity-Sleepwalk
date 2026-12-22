using System;
using UnityEngine;
using Sleepwalk.Interaction;

namespace Sleepwalk.Apartment
{
    /// <summary>
    /// One editable interaction point in the apartment.
    ///
    /// Move this GameObject in the Scene to change the exact location
    /// the player needs to aim at.
    /// </summary>
    public class ApartmentPoint : Interactable
    {
        [Header("Interaction Point")]
        [Tooltip("Unique ID used by ApartmentController.")]
        public string id;

        [Tooltip("Friendly name to make this point easier to identify.")]
        public string displayName;

        [Header("Scene Visualization")]
        [Tooltip("Show the interaction range in the Scene view.")]
        public bool showRangeGizmo = true;

        [Tooltip("Size of the point marker.")]
        public float pointGizmoSize = 0.10f;

        public Color pointGizmoColor =
            new Color(0.85f, 0.72f, 0.42f, 0.95f);

        public Color rangeGizmoColor =
            new Color(0.85f, 0.72f, 0.42f, 0.16f);

        Func<Prompt> promptProvider;
        Func<bool> availability;
        Action action;

        public string DisplayName
        {
            get
            {
                return string.IsNullOrEmpty(displayName)
                    ? id
                    : displayName;
            }
        }

        public void SetIdentity(
            string newId,
            string newDisplayName = null)
        {
            id = newId;

            if (!string.IsNullOrEmpty(newDisplayName))
                displayName = newDisplayName;
        }

        public void SetRange(float range)
        {
            maxDistance =
                Mathf.Max(0.1f, range);
        }

        public void Setup(
            Func<Prompt> prompt,
            Action onInteract,
            Func<bool> isAvailable = null)
        {
            promptProvider = prompt;
            action = onInteract;
            availability = isAvailable;
        }

        public override bool IsAvailable
        {
            get
            {
                return
                    action != null &&
                    (
                        availability == null ||
                        availability()
                    );
            }
        }

        public override Vector3 AimPoint
        {
            get
            {
                return transform.position;
            }
        }

        public override Prompt GetPrompt()
        {
            return promptProvider != null
                ? promptProvider()
                : new Prompt(
                    string.IsNullOrEmpty(id)
                        ? "Interact"
                        : id
                );
        }

        public override void Interact()
        {
            if (action != null)
                action();
        }

        // ============================================================
        // SCENE GIZMOS
        // ============================================================

        void OnDrawGizmos()
        {
            // Interaction point.
            Gizmos.color =
                pointGizmoColor;

            Gizmos.DrawSphere(
                transform.position,
                pointGizmoSize
            );

            // Small 3D cross.
            float crossSize =
                pointGizmoSize * 1.8f;

            Gizmos.DrawLine(
                transform.position -
                Vector3.right * crossSize,
                transform.position +
                Vector3.right * crossSize
            );

            Gizmos.DrawLine(
                transform.position -
                Vector3.up * crossSize,
                transform.position +
                Vector3.up * crossSize
            );

            Gizmos.DrawLine(
                transform.position -
                Vector3.forward * crossSize,
                transform.position +
                Vector3.forward * crossSize
            );

            if (!showRangeGizmo)
                return;

            // Interaction range.
            Gizmos.color =
                rangeGizmoColor;

            Gizmos.DrawWireSphere(
                transform.position,
                maxDistance
            );
        }

        void OnDrawGizmosSelected()
        {
            // Make selected points much easier to see.
            Gizmos.color =
                new Color(
                    rangeGizmoColor.r,
                    rangeGizmoColor.g,
                    rangeGizmoColor.b,
                    0.30f
                );

            Gizmos.DrawWireSphere(
                transform.position,
                maxDistance
            );

            Gizmos.color =
                pointGizmoColor;

            Gizmos.DrawLine(
                transform.position -
                Vector3.up * 0.3f,
                transform.position +
                Vector3.up * 0.3f
            );
        }
    }
}