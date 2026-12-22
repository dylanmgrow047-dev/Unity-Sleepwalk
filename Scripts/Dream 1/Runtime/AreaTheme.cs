using System;
using UnityEngine;

namespace Sleepwalk.Dream
{
    /// <summary>How one area of the world looks: its name, the colour its stone is tinted, and its sky.</summary>
    [Serializable]
    public class AreaTheme
    {
        public AreaId area;
        public string displayName;
        [Tooltip("Every stone/wood surface in the area is multiplied by this colour. White = unchanged.")]
        public Color tint = Color.white;
        [Tooltip("Colour of the sky and fog while you are in this area.")]
        public Color sky = new Color(0.741f, 0.847f, 0.933f);
        [Tooltip("1 = the original sunlight. Lower = gloomier.")]
        [Range(0f, 1.5f)] public float sunScale = 1f;

        /// <summary>The default look of an area (the colours from the original design chart).</summary>
        public static AreaTheme Default(AreaId id)
        {
            AreaInfo info = Areas.Get(id);
            AreaTheme t = new AreaTheme();
            t.area = id;
            t.displayName = info.Name;
            t.tint = new Color((float)info.Tint[0], (float)info.Tint[1], (float)info.Tint[2]);
            t.sky = new Color((float)info.Sky[0], (float)info.Sky[1], (float)info.Sky[2]);
            t.sunScale = (float)info.SunScale;
            return t;
        }
    }
}
