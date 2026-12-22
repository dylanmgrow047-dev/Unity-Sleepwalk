using UnityEngine;
using Sleepwalk.Interaction;

namespace Sleepwalk.Dream
{
    /// <summary>
    /// Works out which area the player is standing in. When it changes, the sky and light blend to that area's colours
    /// and the name of the area appears on screen.
    /// </summary>
    public sealed class AreaTracker : MonoBehaviour
    {
        public CastleInstance castle;
        public Transform viewer;
        public CastleKit kit;
        public DreamAtmosphere atmosphere;

        public AreaId Current { get; private set; }
        bool first = true;
        float timer;

        void Update()
        {
            if (castle == null || viewer == null || kit == null) return;
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = 0.2f;

            RoomView best = Nearest(viewer.position);
            if (best == null) return;
            AreaId area = best.room.Area;
            if (!first && area == Current) return;

            AreaTheme theme = kit.GetTheme(area);
            if (atmosphere != null) atmosphere.SetArea(theme, first);
            if (!first) InteractionHud.Toast(theme.displayName, ToastTone.Discovery);
            Current = area;
            first = false;
        }

        /// <summary>The room whose box is closest to the point (zero distance when you are inside it).</summary>
        RoomView Nearest(Vector3 p)
        {
            RoomView best = null;
            float bestD = float.MaxValue;
            foreach (RoomView r in castle.rooms)
            {
                float dx = Mathf.Max(0f, Mathf.Abs(p.x - r.center.x) - r.halfX);
                float dz = Mathf.Max(0f, Mathf.Abs(p.z - r.center.z) - r.halfZ);
                float dy = p.y < r.minY ? r.minY - p.y : (p.y > r.maxY ? p.y - r.maxY : 0f);
                float d = dx * dx + dz * dz + dy * dy;
                if (d < bestD) { bestD = d; best = r; }
            }
            return best;
        }
    }
}
