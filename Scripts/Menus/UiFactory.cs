using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

namespace Sleepwalk.Menus
{
    /// <summary>
    /// Small helpers that build UI elements in code.
    /// Uses TextMeshPro for sharp, high-quality text rendering.
    /// </summary>
    public static class UiFactory
    {
        public static readonly Color Bone =
            new Color(0.914f, 0.882f, 0.812f, 1f);

        public static readonly Color Gold =
            new Color(0.847f, 0.722f, 0.416f, 1f);

        public static readonly Color Ink =
            new Color(0.043f, 0.039f, 0.055f, 1f);

        public static readonly Color Blood =
            new Color(0.639f, 0.071f, 0.122f, 1f);


        // Font used for all normal UI text.
        // TitleMenu assigns this to the font you choose.
        public static TMP_FontAsset BaseFont { get; set; }


        /// <summary>
        /// Creates a TextMeshPro text object.
        /// </summary>
        public static TMP_Text CreateText(
            Transform parent,
            string name,
            string content,
            float size,
            Color color,
            TextAlignmentOptions align =
                TextAlignmentOptions.MidlineLeft,
            FontStyles style = FontStyles.Normal,
            bool useMono = false)
        {
            GameObject go =
                new GameObject(
                    name,
                    typeof(RectTransform)
                );

            go.transform.SetParent(
                parent,
                false
            );


            TextMeshProUGUI text =
                go.AddComponent<TextMeshProUGUI>();


            // Use the assigned base font for normal UI.
            text.font =
                BaseFont;


            text.text =
                content;

            text.fontSize =
                size;

            text.color =
                color;

            text.alignment =
                align;

            text.fontStyle =
                style;


            // Keep text crisp and prevent unwanted wrapping.
            text.textWrappingMode =
                TextWrappingModes.NoWrap;

            text.overflowMode =
                TextOverflowModes.Overflow;

            text.raycastTarget =
                false;


            // Improve small-text rendering.
            text.extraPadding =
                true;


            return text;
        }


        public static Canvas CreateCanvas(
            string name,
            int sortingOrder)
        {
            GameObject go =
                new GameObject(
                    name,
                    typeof(RectTransform)
                );


            Canvas canvas =
                go.AddComponent<Canvas>();

            canvas.renderMode =
                RenderMode.ScreenSpaceOverlay;

            canvas.sortingOrder =
                sortingOrder;


            CanvasScaler scaler =
                go.AddComponent<CanvasScaler>();

            scaler.uiScaleMode =
                CanvasScaler.ScaleMode.ScaleWithScreenSize;

            scaler.referenceResolution =
                new Vector2(1920f, 1080f);

            scaler.screenMatchMode =
                CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

            scaler.matchWidthOrHeight =
                0.5f;


            go.AddComponent<GraphicRaycaster>();


            return canvas;
        }


        public static RectTransform CreateRect(
            Transform parent,
            string name)
        {
            GameObject go =
                new GameObject(
                    name,
                    typeof(RectTransform)
                );

            go.transform.SetParent(
                parent,
                false
            );


            return go.GetComponent<RectTransform>();
        }


        public static void Stretch(
            RectTransform rt)
        {
            rt.anchorMin =
                Vector2.zero;

            rt.anchorMax =
                Vector2.one;

            rt.offsetMin =
                Vector2.zero;

            rt.offsetMax =
                Vector2.zero;
        }


        public static void Place(
            RectTransform rt,
            Vector2 anchor,
            Vector2 pos,
            Vector2 size)
        {
            rt.anchorMin =
                anchor;

            rt.anchorMax =
                anchor;

            rt.pivot =
                anchor;

            rt.anchoredPosition =
                pos;

            rt.sizeDelta =
                size;
        }


        public static Image CreatePanel(
            Transform parent,
            string name,
            Color color)
        {
            RectTransform rt =
                CreateRect(
                    parent,
                    name
                );


            Image image =
                rt.gameObject.AddComponent<Image>();

            image.color =
                color;


            return image;
        }


        /// <summary>
        /// Creates a TextMeshPro button.
        /// </summary>
        public static Button CreateButton(
            Transform parent,
            string name,
            string label,
            UnityAction onClick)
        {
            Image background =
                CreatePanel(
                    parent,
                    name,
                    new Color(
                        Ink.r,
                        Ink.g,
                        Ink.b,
                        0.55f
                    )
                );


            Outline outline =
                background.gameObject.AddComponent<Outline>();

            outline.effectColor =
                new Color(
                    Gold.r,
                    Gold.g,
                    Gold.b,
                    0.55f
                );

            outline.effectDistance =
                new Vector2(
                    2f,
                    -2f
                );


            Button button =
                background.gameObject.AddComponent<Button>();

            button.targetGraphic =
                background;


            ColorBlock colors =
                button.colors;

            colors.normalColor =
                Color.white;

            colors.highlightedColor =
                new Color(
                    1f,
                    0.95f,
                    0.8f,
                    1f
                );

            colors.pressedColor =
                new Color(
                    0.8f,
                    0.75f,
                    0.6f,
                    1f
                );

            colors.selectedColor =
                Color.white;

            colors.fadeDuration =
                0.15f;

            button.colors =
                colors;


            if (onClick != null)
            {
                button.onClick.AddListener(
                    onClick
                );
            }


            TMP_Text text =
                CreateText(
                    background.transform,
                    "Label",
                    label.ToUpperInvariant(),
                    24f,
                    Bone,
                    TextAlignmentOptions.Center
                );


            Stretch(
                text.rectTransform
            );


            return button;
        }


        /// <summary>
        /// Menus need an EventSystem to receive mouse clicks.
        /// Creates one if the scene has none.
        /// </summary>
        public static void EnsureEventSystem()
        {
            if (
                Object.FindFirstObjectByType<EventSystem>()
                != null
            )
            {
                return;
            }


            GameObject go =
                new GameObject(
                    "EventSystem",
                    typeof(EventSystem)
                );


#if ENABLE_INPUT_SYSTEM

            UnityEngine.InputSystem.UI.InputSystemUIInputModule module =
                go.AddComponent<
                    UnityEngine.InputSystem.UI.InputSystemUIInputModule
                >();

            module.AssignDefaultActions();

#else

            go.AddComponent<StandaloneInputModule>();

#endif
        }
    }
}