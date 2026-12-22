using System.Collections.Generic;
using UnityEngine;

namespace Sleepwalk.Dream
{
    /// <summary>
    /// Gives castle pieces their area colours (and, for room shells, shows both sides of every surface).
    /// It never edits your original materials: it makes one tinted copy per material per area and reuses it everywhere,
    /// so even a huge world only needs a few dozen materials.
    /// </summary>
    public sealed class CastleAppearance
    {
        // The colour property differs between shaders (glTFast, URP/HDRP Lit, built-in)
        static readonly string[] ColorProps = { "baseColorFactor", "_BaseColor", "_Color" };
        static readonly string[] CullProps = { "_Cull", "cullMode", "_CullMode" };

        readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        public static bool IsWhite(Color c)
        {
            return Mathf.Abs(c.r - 1f) < 0.01f &&
                   Mathf.Abs(c.g - 1f) < 0.01f &&
                   Mathf.Abs(c.b - 1f) < 0.01f;
        }

        public void Apply(GameObject root, AreaTheme theme, bool doubleSided)
        {
            bool tint = theme != null && !IsWhite(theme.tint);

            if (!tint && !doubleSided)
                return;

            foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
            {
                Material[] mats = r.sharedMaterials;

                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null)
                    {
                        mats[i] = Get(
                            mats[i],
                            tint ? theme : null,
                            doubleSided
                        );
                    }
                }

                r.sharedMaterials = mats;
            }
        }

        /// <summary>
        /// A plain colour multiplied by the area tint
        /// (for the simple shapes built from primitives).
        /// </summary>
        public static Color Tinted(Color baseColor, AreaTheme theme)
        {
            if (theme == null)
                return baseColor;

            return new Color(
                baseColor.r * theme.tint.r,
                baseColor.g * theme.tint.g,
                baseColor.b * theme.tint.b,
                baseColor.a
            );
        }

        Material Get(Material source, AreaTheme theme, bool doubleSided)
        {
            // GetEntityId() replaces the obsolete GetInstanceID()
            string key =
                source.GetEntityId() +
                (theme != null ? ":" + theme.area : ":-") +
                (doubleSided ? ":2" : ":1");

            Material m;

            if (cache.TryGetValue(key, out m))
                return m;

            m = new Material(source);

            m.name = source.name +
                     (theme != null ? " (" + theme.area + ")" : "");

            if (theme != null)
            {
                foreach (string prop in ColorProps)
                {
                    if (!m.HasProperty(prop))
                        continue;

                    Color c = m.GetColor(prop);

                    m.SetColor(
                        prop,
                        new Color(
                            c.r * theme.tint.r,
                            c.g * theme.tint.g,
                            c.b * theme.tint.b,
                            c.a
                        )
                    );

                    break;
                }
            }

            if (doubleSided)
            {
                foreach (string prop in CullProps)
                {
                    if (m.HasProperty(prop))
                        m.SetFloat(prop, 0f);
                }

                m.doubleSidedGI = true;
            }

            cache[key] = m;
            return m;
        }
    }
}