using UnityEngine;

namespace Sleepwalk.Apartment
{
    /// <summary>
    /// Invisible collision boxes for Apartment 14B (floor, outer walls, inner dividers, big furniture).
    /// These are the original game's hand-placed collision boxes, converted to Unity coordinates.
    /// The apartment model itself has no collision, so these are what the player bumps into.
    /// Tweak them by selecting the "Generated Colliders" child and moving the boxes.
    /// </summary>
    public class ApartmentColliders : MonoBehaviour
    {
        const string ChildName = "Generated Colliders";

        [Tooltip("Later: the walk-in Charm Closet opens up. Not used yet.")]
        public bool charmClosetOpen = false;

        // Each box: minX, maxX, minY, maxY, minZ, maxZ in the ORIGINAL (three.js) coordinates.
        // Z is flipped to Unity's when the boxes are built.
        static readonly float[][] Boxes =
        {
            // Floor
            new[] { -9f, 9f, -1f, 0f, -8f, 8f },
            // Outer perimeter
            new[] { -9.3f, -8.7f, 0f, 4f, -8f, 8f },     // West (window wall)
            new[] { 8.7f, 9.3f, 0f, 4f, -8f, 8f },       // East (entrance wall)
            new[] { -9f, 9f, 0f, 4f, -8.3f, -7.7f },     // North
            new[] { -9f, 9f, 0f, 4f, 7.7f, 8.3f },       // South
            // Divider between bedroom (west) and kitchen/hall (east), doorway z -1.5..1.5
            new[] { -0.2f, 0.2f, 0f, 4f, -8f, -1.6f },
            new[] { -0.2f, 0.2f, 0f, 4f, 1.6f, 8f },
            // Bathroom walls (north-east), doorway x 4.5..6.3
            new[] { 3.8f, 4.2f, 0f, 4f, -8f, -2.5f },
            new[] { 6.4f, 9f, 0f, 4f, -2.7f, -2.3f },
            // Empty room walls (south-east), doorway x 4.2..6.0
            new[] { 3.3f, 3.7f, 0f, 4f, 2.5f, 8f },
            new[] { 6.1f, 9f, 0f, 4f, 2.3f, 2.7f },
            // Furniture
            new[] { -8.75f, -5.3f, 0f, 2.3f, -3.3f, 1.48f },   // Bed + headboard + nightstand
            new[] { -6.15f, -3.05f, 0f, 2.5f, -7.9f, -6.65f }, // TV mantle + CRT TV
            new[] { -2.65f, -1.75f, 0f, 1.6f, 4.75f, 5.65f },  // Wooden chair
            new[] { 0.25f, 3.6f, 0f, 1.5f, -7.8f, -6.3f },     // Kitchen counter
            new[] { 0.1f, 1.2f, 0f, 2.7f, -4.78f, -3.62f },    // Retro fridge
            new[] { 7.18f, 8.85f, 0f, 2.5f, -7.85f, -5.18f },  // Bathtub + shower
            new[] { 4.15f, 5.05f, 0f, 2.2f, -7.2f, -5.45f },   // Sink vanity
            new[] { 5.75f, 6.55f, 0f, 1.5f, -7.8f, -6.85f },   // Toilet
        };

        void Awake()
        {
            // Normally the builder already made them; this is just a safety net.
            if (transform.Find(ChildName) == null) Rebuild();
        }

        [ContextMenu("Rebuild Colliders")]
        public void Rebuild()
        {
            Transform old = transform.Find(ChildName);
            if (old != null)
            {
                if (Application.isPlaying) Destroy(old.gameObject);
                else DestroyImmediate(old.gameObject);
            }

            GameObject holder = new GameObject(ChildName);
            holder.transform.SetParent(transform, false);

            for (int i = 0; i < Boxes.Length; i++)
            {
                float[] b = Boxes[i];
                GameObject go = new GameObject("Box " + i);
                go.transform.SetParent(holder.transform, false);
                BoxCollider col = go.AddComponent<BoxCollider>();
                // centre and size; Z is mirrored (three.js -> Unity)
                col.center = new Vector3((b[0] + b[1]) * 0.5f, (b[2] + b[3]) * 0.5f, -(b[4] + b[5]) * 0.5f);
                col.size = new Vector3(b[1] - b[0], b[3] - b[2], b[5] - b[4]);
            }
        }
    }
}
