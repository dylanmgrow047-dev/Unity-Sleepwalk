using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Sleepwalk.Dream
{
    /// <summary>A full-screen black fade used when falling asleep and waking up.</summary>
    public class ScreenFader : MonoBehaviour
    {
        Image image;

        void Awake()
        {
            GameObject canvasGo = new GameObject("Fade Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;

            GameObject imageGo = new GameObject("Black", typeof(RectTransform));
            imageGo.transform.SetParent(canvasGo.transform, false);
            image = imageGo.AddComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0f);
            image.raycastTarget = false;
            RectTransform rt = image.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        /// <summary>Jump straight to a fade level (0 = clear, 1 = black).</summary>
        public void SetAlpha(float alpha)
        {
            if (image == null) Awake();
            image.color = new Color(0f, 0f, 0f, alpha);
        }

        public IEnumerator FadeTo(float alpha, float seconds)
        {
            float start = image.color.a;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                float a = Mathf.Lerp(start, alpha, Mathf.Clamp01(t / seconds));
                image.color = new Color(0f, 0f, 0f, a);
                yield return null;
            }
            image.color = new Color(0f, 0f, 0f, alpha);
        }
    }
}
