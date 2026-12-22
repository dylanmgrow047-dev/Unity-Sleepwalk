using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Sleepwalk.Core;
using Sleepwalk.Menus;

namespace Sleepwalk.Interaction
{
    public enum ToastTone
    {
        Normal,
        Warning,
        Danger,
        Discovery
    }

    /// <summary>
    /// In-game interaction HUD:
    /// - Crosshair
    /// - Interaction key
    /// - Interaction label
    /// - Interaction sublabel
    /// - Toast messages
    /// </summary>
    public class InteractionHud : MonoBehaviour
    {
        const float ToastSeconds = 3.8f;
        const int MaxToasts = 4;
        const float ToastWidth = 560f;

        public static InteractionHud Instance { get; private set; }

        // ============================================================
        // POSITION SETTINGS
        // ============================================================

        [Header("Interaction HUD Positions")]

        [Tooltip("Position of the entire interaction prompt relative to the center of the screen.")]
        [SerializeField]
        private Vector2 promptPosition = new Vector2(0f, -70f);

        [Tooltip("Position of the E/key box inside the interaction prompt.")]
        [SerializeField]
        private Vector2 keyPosition = new Vector2(-100f, 0f);

        [Tooltip("Position of the interaction label.")]
        [SerializeField]
        private Vector2 labelPosition = new Vector2(0f, -3f);

        [Tooltip("Position of the interaction sublabel.")]
        [SerializeField]
        private Vector2 subTextPosition = new Vector2(0f, -44f);

        [Header("Interaction HUD Sizes")]

        [SerializeField]
        private Vector2 promptSize = new Vector2(900f, 90f);

        [SerializeField]
        private Vector2 keySize = new Vector2(34f, 34f);

        [SerializeField]
        private Vector2 labelSize = new Vector2(700f, 30f);

        [SerializeField]
        private Vector2 subTextSize = new Vector2(1000f, 34f);

        // ============================================================
        // TOAST SETTINGS
        // ============================================================

        [Header("Toast Settings")]

        [Tooltip("Starting position of toast messages.")]
        [SerializeField]
        private Vector2 toastStartPosition = new Vector2(-48f, -56f);

        [Tooltip("Vertical spacing between toast messages.")]
        [SerializeField]
        private float toastSpacing = 12f;

        // ============================================================

        class ToastEntry
        {
            public RectTransform rect;
            public CanvasGroup group;
            public float born;
            public float height;
        }

        Canvas canvas;

        Image dot;

        RectTransform promptRoot;
        RectTransform keyBox;

        TMP_Text keyText;
        TMP_Text labelText;
        TMP_Text subText;

        bool promptVisible;

        readonly List<ToastEntry> toasts =
            new List<ToastEntry>();

        // ============================================================
        // UNITY
        // ============================================================

        void Awake()
        {
            Instance = this;
            Build();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        // ============================================================
        // BUILD
        // ============================================================

        void Build()
        {
            if (canvas != null)
                return;

            canvas =
                UiFactory.CreateCanvas(
                    "Interaction HUD Canvas",
                    50
                );

            canvas.transform.SetParent(
                transform,
                false
            );

            // ========================================================
            // CROSSHAIR
            // ========================================================

            RectTransform dotRect =
                UiFactory.CreateRect(
                    canvas.transform,
                    "Crosshair"
                );

            dot =
                dotRect.gameObject.AddComponent<Image>();

            dot.sprite =
                MakeCircleSprite(32);

            dot.raycastTarget =
                false;

            UiFactory.Place(
                dotRect,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(8f, 8f)
            );

            // ========================================================
            // PROMPT ROOT
            // ========================================================

            promptRoot =
                UiFactory.CreateRect(
                    canvas.transform,
                    "Prompt"
                );

            UiFactory.Place(
                promptRoot,
                new Vector2(0.5f, 0.5f),
                promptPosition,
                promptSize
            );

            // ========================================================
            // KEY BOX
            // ========================================================

            Image keyBg =
                UiFactory.CreatePanel(
                    promptRoot,
                    "Key Box",
                    new Color(
                        0.043f,
                        0.039f,
                        0.055f,
                        0.5f
                    )
                );

            keyBg.raycastTarget =
                false;

            Outline outline =
                keyBg.gameObject.AddComponent<Outline>();

            outline.effectColor =
                new Color(
                    UiFactory.Gold.r,
                    UiFactory.Gold.g,
                    UiFactory.Gold.b,
                    0.6f
                );

            outline.effectDistance =
                new Vector2(
                    1.5f,
                    -1.5f
                );

            keyBox =
                keyBg.rectTransform;

            UiFactory.Place(
                keyBox,
                new Vector2(0.5f, 1f),
                keyPosition,
                keySize
            );

            keyText =
                UiFactory.CreateText(
                    keyBox,
                    "Key",
                    "E",
                    20f,
                    UiFactory.Gold,
                    TextAlignmentOptions.Center
                );

            UiFactory.Stretch(
                keyText.rectTransform
            );

            // ========================================================
            // LABEL
            // ========================================================

            labelText =
                UiFactory.CreateText(
                    promptRoot,
                    "Label",
                    "",
                    22f,
                    UiFactory.Bone,
                    TextAlignmentOptions.Left
                );

            UiFactory.Place(
                labelText.rectTransform,
                new Vector2(0.5f, 1f),
                labelPosition,
                labelSize
            );

            // ========================================================
            // SUBLABEL
            // ========================================================

            subText =
                UiFactory.CreateText(
                    promptRoot,
                    "Sublabel",
                    "",
                    26f,
                    new Color(
                        UiFactory.Bone.r,
                        UiFactory.Bone.g,
                        UiFactory.Bone.b,
                        0.65f
                    ),
                    TextAlignmentOptions.Center
                );

            UiFactory.Place(
                subText.rectTransform,
                new Vector2(0.5f, 1f),
                subTextPosition,
                subTextSize
            );

            promptRoot.gameObject.SetActive(false);

            ApplyDotLook();
        }

        // ============================================================
        // CROSSHAIR
        // ============================================================

        static Sprite MakeCircleSprite(int size)
        {
            Texture2D tex =
                new Texture2D(
                    size,
                    size,
                    TextureFormat.RGBA32,
                    false
                );

            tex.filterMode =
                FilterMode.Bilinear;

            float r =
                size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx =
                        x + 0.5f - r;

                    float dy =
                        y + 0.5f - r;

                    float d =
                        Mathf.Sqrt(
                            dx * dx +
                            dy * dy
                        );

                    float a =
                        Mathf.Clamp01(
                            r - d
                        );

                    tex.SetPixel(
                        x,
                        y,
                        new Color(
                            1f,
                            1f,
                            1f,
                            a
                        )
                    );
                }
            }

            tex.Apply();

            return Sprite.Create(
                tex,
                new Rect(
                    0f,
                    0f,
                    size,
                    size
                ),
                new Vector2(
                    0.5f,
                    0.5f
                ),
                100f
            );
        }

        // ============================================================
        // PROMPT
        // ============================================================

        public void ShowPrompt(Prompt prompt)
        {
            Build();

            promptVisible = true;

            promptRoot.gameObject.SetActive(true);

            keyText.text =
                string.IsNullOrEmpty(prompt.keyHint)
                    ? "E"
                    : prompt.keyHint;

            labelText.text =
                prompt.label == null
                    ? ""
                    : prompt.label.ToUpperInvariant();

            subText.text =
                prompt.sublabel ?? "";

            // Use the Inspector-controlled positions.
            keyBox.anchoredPosition =
                keyPosition;

            labelText.rectTransform.anchoredPosition =
                labelPosition;

            subText.rectTransform.anchoredPosition =
                subTextPosition;

            ApplyDotLook();
        }

        public void ClearPrompt()
        {
            if (canvas == null)
                return;

            promptVisible = false;

            promptRoot.gameObject.SetActive(false);

            ApplyDotLook();
        }

        void ApplyDotLook()
        {
            if (dot == null)
                return;

            dot.color =
                promptVisible
                    ? UiFactory.Gold
                    : new Color(
                        UiFactory.Bone.r,
                        UiFactory.Bone.g,
                        UiFactory.Bone.b,
                        0.7f
                    );

            dot.rectTransform.localScale =
                promptVisible
                    ? new Vector3(
                        2.2f,
                        2.2f,
                        1f
                    )
                    : Vector3.one;
        }

        // ============================================================
        // TOASTS
        // ============================================================

        public static void Toast(
            string message,
            ToastTone tone = ToastTone.Normal
        )
        {
            if (Instance != null)
                Instance.AddToast(
                    message,
                    tone
                );
            else
                Debug.Log(
                    "[Toast] " + message
                );
        }

        void AddToast(
            string message,
            ToastTone tone
        )
        {
            Build();

            while (toasts.Count >= MaxToasts)
                RemoveToast(0);

            Color border =
                tone == ToastTone.Danger
                    ? new Color(
                        0.769f,
                        0.078f,
                        0.165f,
                        1f
                    )
                    : tone == ToastTone.Warning
                        ? new Color(
                            0.773f,
                            0.541f,
                            0.29f,
                            1f
                        )
                        : tone == ToastTone.Discovery
                            ? UiFactory.Gold
                            : new Color(
                                0.914f,
                                0.882f,
                                0.812f,
                                0.35f
                            );

            Image bg =
                UiFactory.CreatePanel(
                    canvas.transform,
                    "Toast",
                    new Color(
                        0.043f,
                        0.039f,
                        0.055f,
                        0.68f
                    )
                );

            bg.raycastTarget =
                false;

            RectTransform rt =
                bg.rectTransform;

            rt.anchorMin =
                rt.anchorMax =
                rt.pivot =
                    new Vector2(1f, 1f);

            TMP_Text text =
                UiFactory.CreateText(
                    rt,
                    "Text",
                    message,
                    28f,
                    UiFactory.Bone,
                    TextAlignmentOptions.TopRight
                );

            text.textWrappingMode =
                TextWrappingModes.Normal;

            text.overflowMode =
                TextOverflowModes.Overflow;

            float textWidth =
                ToastWidth - 44f;

            Vector2 preferred =
                text.GetPreferredValues(
                    message,
                    textWidth,
                    0f
                );

            float height =
                Mathf.Max(
                    48f,
                    preferred.y + 26f
                );

            rt.sizeDelta =
                new Vector2(
                    ToastWidth,
                    height
                );

            RectTransform tr =
                text.rectTransform;

            tr.anchorMin =
                Vector2.zero;

            tr.anchorMax =
                Vector2.one;

            tr.offsetMin =
                new Vector2(
                    16f,
                    12f
                );

            tr.offsetMax =
                new Vector2(
                    -28f,
                    -12f
                );

            Image bar =
                UiFactory.CreatePanel(
                    rt,
                    "Border",
                    border
                );

            bar.raycastTarget =
                false;

            RectTransform br =
                bar.rectTransform;

            br.anchorMin =
                new Vector2(
                    1f,
                    0f
                );

            br.anchorMax =
                new Vector2(
                    1f,
                    1f
                );

            br.pivot =
                new Vector2(
                    1f,
                    0.5f
                );

            br.sizeDelta =
                new Vector2(
                    4f,
                    0f
                );

            br.anchoredPosition =
                Vector2.zero;

            ToastEntry entry =
                new ToastEntry();

            entry.rect =
                rt;

            entry.group =
                bg.gameObject.AddComponent<CanvasGroup>();

            entry.group.blocksRaycasts =
                false;

            entry.born =
                Time.unscaledTime;

            entry.height =
                height;

            toasts.Add(entry);

            LayoutToasts();
        }

        void RemoveToast(int index)
        {
            if (index < 0 ||
                index >= toasts.Count)
                return;

            if (toasts[index].rect != null)
            {
                Destroy(
                    toasts[index].rect.gameObject
                );
            }

            toasts.RemoveAt(index);
        }

        void LayoutToasts()
        {
            float y =
                toastStartPosition.y;

            for (int i = 0; i < toasts.Count; i++)
            {
                toasts[i].rect.anchoredPosition =
                    new Vector2(
                        toastStartPosition.x,
                        y
                    );

                y -=
                    toasts[i].height +
                    toastSpacing;
            }
        }

        // ============================================================
        // UPDATE
        // ============================================================

        void Update()
        {
            if (dot != null)
            {
                bool playing =
                    GameManager.Instance != null &&
                    GameManager.Instance.Phase ==
                    GamePhase.Playing;

                if (dot.enabled != playing)
                    dot.enabled = playing;

                if (!playing &&
                    promptVisible)
                {
                    ClearPrompt();
                }
            }

            bool changed = false;

            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                float age =
                    Time.unscaledTime -
                    toasts[i].born;

                if (age >= ToastSeconds)
                {
                    RemoveToast(i);
                    changed = true;
                    continue;
                }

                float fadeIn =
                    Mathf.Clamp01(
                        age / 0.25f
                    );

                float fadeOut =
                    Mathf.Clamp01(
                        (ToastSeconds - age) /
                        0.5f
                    );

                toasts[i].group.alpha =
                    Mathf.Min(
                        fadeIn,
                        fadeOut
                    );
            }

            if (changed)
                LayoutToasts();
        }
    }
}