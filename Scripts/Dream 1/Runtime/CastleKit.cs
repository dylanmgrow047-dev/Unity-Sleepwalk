using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sleepwalk.Dream
{
    /// <summary>
    /// The list of 3D pieces the castle is built from. This is the "tile set":
    ///   - one SHELL per room type (floor, pillars, ceiling) - the room_*.glb files,
    ///   - the wall pieces that go on every 8m edge: solid (plain / tapestry / tomb / torch), window, doorway
    ///     (open or with a portcullis) and the lookout parapet.
    /// To change how the castle looks, swap a piece here. The castle logic never needs to change.
    /// Create it with the menu Sleepwalk > Castle > Create Castle Kit (it finds the pieces for you).
    /// </summary>
    [CreateAssetMenu(fileName = "CastleKit", menuName = "Sleepwalk/Castle Kit")]
    public class CastleKit : ScriptableObject
    {
        [Serializable]
        public class ShellEntry
        {
            public string variant;
            public GameObject prefab;
            [Tooltip("Extra turn (degrees) so the room stands upright. Found automatically by Create Castle Kit.")]
            public Vector3 rotationFix;
        }

        [Header("Room shells (one per room type; the file name is room_<variant>.glb)")]
        public List<ShellEntry> roomShells = new List<ShellEntry>();

        [Header("Wall pieces (each is one 8m bay, centred on the wall, facing into the room)")]
        public GameObject bayPlain;
        public GameObject bayTapestry;
        public GameObject bayTomb;
        public GameObject bayTorch;
        public GameObject bayWindow;
        public GameObject doorwayOpen;
        public GameObject doorwayPortcullis;
        public GameObject lookoutParapet;

        [Header("Orientation (found automatically; change by hand only if a piece is still the wrong way round)")]
        [Tooltip("Extra turn (degrees) applied to every wall piece. (0,0,0) = the models are already upright.")]
        public Vector3 bayRotationFix;
        [Tooltip("Tick to stop 'Create Castle Kit' from re-detecting the orientation, so your own numbers are kept.")]
        public bool lockOrientation;

        [Header("Area colours")]
        public System.Collections.Generic.List<AreaTheme> themes = new System.Collections.Generic.List<AreaTheme>();

        public Vector3 GetShellFix(string variant)
        {
            for (int i = 0; i < roomShells.Count; i++)
                if (roomShells[i].variant == variant) return roomShells[i].rotationFix;
            return Vector3.zero;
        }

        /// <summary>The look of an area; if you have not customised it, the default from the design chart.</summary>
        public AreaTheme GetTheme(AreaId id)
        {
            for (int i = 0; i < themes.Count; i++) if (themes[i].area == id) return themes[i];
            return AreaTheme.Default(id);
        }

        /// <summary>Adds the default colours for any area that has none yet.</summary>
        public void EnsureThemes()
        {
            foreach (AreaInfo info in Areas.All)
            {
                bool found = false;
                for (int i = 0; i < themes.Count; i++) if (themes[i].area == info.Id) { found = true; break; }
                if (!found) themes.Add(AreaTheme.Default(info.Id));
            }
        }

        public GameObject GetShell(string variant)
        {
            for (int i = 0; i < roomShells.Count; i++)
                if (roomShells[i].variant == variant) return roomShells[i].prefab;
            return null;
        }

        public GameObject GetBay(BayKind kind)
        {
            switch (kind)
            {
                case BayKind.SolidPlain: return bayPlain;
                case BayKind.SolidTapestry: return bayTapestry != null ? bayTapestry : bayPlain;
                case BayKind.SolidTomb: return bayTomb != null ? bayTomb : bayPlain;
                case BayKind.SolidTorch: return bayTorch != null ? bayTorch : bayPlain;
                case BayKind.Window: return bayWindow != null ? bayWindow : bayPlain;
                case BayKind.Doorway: return doorwayOpen;
                case BayKind.DoorwayPortcullis: return doorwayPortcullis != null ? doorwayPortcullis : doorwayOpen;
                case BayKind.LookoutParapet: return lookoutParapet;
                default: return bayPlain;
            }
        }

        /// <summary>Names of anything still missing (empty = the kit is complete).</summary>
        public List<string> FindMissing()
        {
            List<string> missing = new List<string>();
            foreach (CastleRoomTemplate t in CastleTemplates.All)
            {
                if (t.IsCloud) continue;   // the cloud viaduct is built from simple shapes
                if (GetShell(t.Variant) == null) missing.Add("room shell: " + t.Variant);
            }
            if (bayPlain == null) missing.Add("bayPlain");
            if (bayTapestry == null) missing.Add("bayTapestry");
            if (bayTomb == null) missing.Add("bayTomb");
            if (bayTorch == null) missing.Add("bayTorch");
            if (bayWindow == null) missing.Add("bayWindow");
            if (doorwayOpen == null) missing.Add("doorwayOpen");
            if (doorwayPortcullis == null) missing.Add("doorwayPortcullis");
            if (lookoutParapet == null) missing.Add("lookoutParapet");
            return missing;
        }
    }
}
