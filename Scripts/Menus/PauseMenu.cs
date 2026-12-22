using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Sleepwalk.Core;

namespace Sleepwalk.Menus
{
    /// <summary>
    /// Simple pause overlay: Resume or Quit to Title.
    /// Built entirely in code using TextMeshPro.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        Canvas canvas;

        void Awake()
        {
            Build();
            canvas.gameObject.SetActive(false);
        }

        void Build()
        {
            if (canvas != null)
                return;

            UiFactory.EnsureEventSystem();

            canvas = UiFactory.CreateCanvas(
                "Pause Canvas",
                110
            );

            canvas.transform.SetParent(
                transform,
                false
            );

            Image veil =
                UiFactory.CreatePanel(
                    canvas.transform,
                    "Veil",
                    new Color(
                        0.043f,
                        0.039f,
                        0.055f,
                        0.72f
                    )
                );

            UiFactory.Stretch(
                veil.rectTransform
            );

            TMP_Text title =
                UiFactory.CreateText(
                    canvas.transform,
                    "Paused",
                    "PAUSED",
                    90f,
                    UiFactory.Bone,
                    TextAlignmentOptions.Center
                );

            UiFactory.Place(
                title.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 150f),
                new Vector2(900f, 140f)
            );

            Button resume =
                UiFactory.CreateButton(
                    canvas.transform,
                    "Resume",
                    "Resume",
                    OnResume
                );

            UiFactory.Place(
                (RectTransform)resume.transform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 10f),
                new Vector2(420f, 70f)
            );

            Button quit =
                UiFactory.CreateButton(
                    canvas.transform,
                    "Quit To Title",
                    "Quit to Title",
                    OnQuit
                );

            UiFactory.Place(
                (RectTransform)quit.transform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -80f),
                new Vector2(420f, 70f)
            );
        }

        public void Show()
        {
            Build();

            canvas.gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (canvas != null)
                canvas.gameObject.SetActive(false);
        }

        void OnResume()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.Resume();
        }

        void OnQuit()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.QuitToTitle();
        }
    }
}