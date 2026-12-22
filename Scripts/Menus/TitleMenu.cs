using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Sleepwalk.Core;

namespace Sleepwalk.Menus
{
    /// <summary>
    /// The SLEEPWALK title screen.
    /// Built entirely in code using TextMeshPro.
    /// </summary>
    public class TitleMenu : MonoBehaviour
    {
        static readonly string[,] Controls =
        {
            { "WASD", " Move" },
            { "Mouse", " Look" },
            { "Shift", " Run" },

            { "C", " Crouch" },
            { "Space", " Jump" },
            { "E", " Interact" },

            { "X", " Use Charm" },
            { "Tab", " Inventory" },
            { "Esc", " Pause" },
        };


        [Header("Fonts")]

        [Tooltip("TextMeshPro font used for all normal UI text.")]
        [SerializeField]
        private TMP_FontAsset baseFont;

        [Tooltip("TextMeshPro font used only for SLEEPWALK.")]
        [SerializeField]
        private TMP_FontAsset titleFont;


        Canvas canvas;

        TMP_Text enterLabel;

        TMP_Text runsValue;
        TMP_Text escapedValue;
        TMP_Text bestValue;


        void Awake()
        {
            Build();
        }


        void Build()
        {
            if (canvas != null)
                return;


            // Give UiFactory the normal UI font.
            UiFactory.BaseFont =
                baseFont;


            UiFactory.EnsureEventSystem();


            canvas =
                UiFactory.CreateCanvas(
                    "Title Canvas",
                    100
                );

            canvas.transform.SetParent(
                transform,
                false
            );


            // --------------------------------------------------
            // DARK VEIL
            // --------------------------------------------------

            Image veil =
                UiFactory.CreatePanel(
                    canvas.transform,
                    "Veil",
                    new Color(
                        0.043f,
                        0.039f,
                        0.055f,
                        0.55f
                    )
                );

            UiFactory.Stretch(
                veil.rectTransform
            );

            veil.raycastTarget =
                false;


            // --------------------------------------------------
            // LOCATION
            // --------------------------------------------------

            TMP_Text stamp =
                UiFactory.CreateText(
                    canvas.transform,
                    "Location",
                    "APT 14B  —  NEW YORK  —  3:12 AM",
                    20f,
                    new Color(
                        UiFactory.Bone.r,
                        UiFactory.Bone.g,
                        UiFactory.Bone.b,
                        0.55f
                    ),
                    TextAlignmentOptions.TopLeft,
                    FontStyles.Normal,
                    true
                );


            UiFactory.Place(
                stamp.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(72f, -64f),
                new Vector2(1000f, 40f)
            );


            // --------------------------------------------------
            // TITLE
            // --------------------------------------------------

            TMP_Text title =
                UiFactory.CreateText(
                    canvas.transform,
                    "Title",
                    "SLEEPWALK",
                    150f,
                    new Color(
                        0.96f,
                        0.92f,
                        0.84f,
                        1f
                    ),
                    TextAlignmentOptions.MidlineLeft,
                    FontStyles.Normal
                );


            // Almendra ONLY for the title.
            if (titleFont != null)
            {
                title.font =
                    titleFont;
            }


            UiFactory.Place(
                title.rectTransform,
                new Vector2(0f, 0.5f),
                new Vector2(72f, 110f),
                new Vector2(1400f, 200f)
            );


            // --------------------------------------------------
            // ENTER BUTTON
            // --------------------------------------------------

            Button enter =
                UiFactory.CreateButton(
                    canvas.transform,
                    "Enter Button",
                    "Enter Apartment",
                    OnEnterClicked
                );


            UiFactory.Place(
                (RectTransform)enter.transform,
                new Vector2(0f, 0.5f),
                new Vector2(80f, -50f),
                new Vector2(440f, 72f)
            );


            enterLabel =
                enter.GetComponentInChildren<TMP_Text>();


            // --------------------------------------------------
            // STATS
            // --------------------------------------------------

            runsValue =
                BuildStat(
                    "Runs Attempted",
                    0
                );

            escapedValue =
                BuildStat(
                    "Dreams Escaped",
                    1
                );

            bestValue =
                BuildStat(
                    "Best Time",
                    2
                );


            // --------------------------------------------------
            // CONTROLS
            // --------------------------------------------------

            Color dim =
                new Color(
                    UiFactory.Bone.r,
                    UiFactory.Bone.g,
                    UiFactory.Bone.b,
                    0.6f
                );


            for (
                int i = 0;
                i < Controls.GetLength(0);
                i++
            )
            {
                int col =
                    i % 3;

                int row =
                    i / 3;


                // KEY
                TMP_Text key =
                    UiFactory.CreateText(
                        canvas.transform,
                        "Key " + Controls[i, 0],
                        Controls[i, 0],
                        20f,
                        UiFactory.Gold,
                        TextAlignmentOptions.MidlineLeft,
                        FontStyles.Normal,
                        true
                    );


                UiFactory.Place(
                    key.rectTransform,
                    new Vector2(1f, 0f),
                    new Vector2(
                        -800f + col * 300f,
                        150f - row * 38f
                    ),
                    new Vector2(
                        110f,
                        30f
                    )
                );


                // ACTION
                TMP_Text what =
                    UiFactory.CreateText(
                        canvas.transform,
                        "Action " + Controls[i, 1],
                        Controls[i, 1].ToUpperInvariant(),
                        18f,
                        dim,
                        TextAlignmentOptions.MidlineLeft,
                        FontStyles.Normal
                    );


                UiFactory.Place(
                    what.rectTransform,
                    new Vector2(1f, 0f),
                    new Vector2(
                        -620f + col * 300f,
                        150f - row * 38f
                    ),
                    new Vector2(
                        180f,
                        30f
                    )
                );
            }
        }


        TMP_Text BuildStat(
            string label,
            int index)
        {
            float x =
                72f + index * 290f;


            TMP_Text l =
                UiFactory.CreateText(
                    canvas.transform,
                    label + " label",
                    label.ToUpperInvariant(),
                    15f,
                    new Color(
                        UiFactory.Bone.r,
                        UiFactory.Bone.g,
                        UiFactory.Bone.b,
                        0.45f
                    ),
                    TextAlignmentOptions.BottomLeft,
                    FontStyles.Normal,
                    true
                );


            UiFactory.Place(
                l.rectTransform,
                new Vector2(0f, 0f),
                new Vector2(
                    x,
                    118f
                ),
                new Vector2(
                    280f,
                    26f
                )
            );


            TMP_Text v =
                UiFactory.CreateText(
                    canvas.transform,
                    label + " value",
                    "0",
                    48f,
                    UiFactory.Bone,
                    TextAlignmentOptions.TopLeft
                );


            UiFactory.Place(
                v.rectTransform,
                new Vector2(0f, 0f),
                new Vector2(
                    x,
                    60f
                ),
                new Vector2(
                    280f,
                    60f
                )
            );


            return v;
        }


        public void Show(
            SaveData save)
        {
            Build();


            runsValue.text =
                save.runsAttempted.ToString();

            escapedValue.text =
                save.dreamsEscaped.ToString();

            bestValue.text =
                save.BestTimeLabel;


            enterLabel.text =
                (
                    save.IsReturningPlayer
                        ? "Continue"
                        : "Enter Apartment"
                ).ToUpperInvariant();


            canvas.gameObject.SetActive(
                true
            );
        }


        public void Hide()
        {
            if (canvas != null)
                canvas.gameObject.SetActive(
                    false
                );
        }


        void OnEnterClicked()
        {
            if (
                GameManager.Instance != null
            )
            {
                GameManager.Instance.StartGame();
            }
        }
    }
}