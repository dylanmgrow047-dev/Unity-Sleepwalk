using UnityEngine;
using Sleepwalk.Player;
using Sleepwalk.Menus;

namespace Sleepwalk.Core
{
    public enum GamePhase { Title, Playing, Paused }

    /// <summary>
    /// Runs the top-level flow: Title screen -> Playing -> Pause.
    /// Also drives the slow camera sway behind the title screen, exactly like the original game.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Scene references (filled in by the Apartment Builder)")]
        public PlayerController player;
        public Camera playerCamera;
        public TitleMenu titleMenu;
        public PauseMenu pauseMenu;

        [Header("Where the player wakes up (Unity coordinates)")]
        public Vector3 spawnPosition = new Vector3(-3.2f, 0.02f, -1.8f);
        public float spawnYawDegrees = -63f;

        [Header("Title screen camera (from the original game)")]
        public Vector3 titleCameraCenter = new Vector3(-3.0f, 1.75f, -2.2f);
        public float titleSwayDistance = 0.4f;
        public float titleSwaySpeed = 0.35f;
        public Vector3 titleLookTarget = new Vector3(-6.5f, 1.2f, 0.5f);

        public GamePhase Phase { get; private set; }
        public SaveData Save { get; private set; }

        void Awake()
        {
            Instance = this;
            Save = SaveData.Load();
        }

        void Start()
        {
            if (titleMenu == null) titleMenu = GetComponent<TitleMenu>();
            if (pauseMenu == null) pauseMenu = GetComponent<PauseMenu>();
            ShowTitle();
        }

        void Update()
        {
            if (!GameInput.PausePressed()) return;
            if (Phase == GamePhase.Playing) Pause();
            else if (Phase == GamePhase.Paused) Resume();
        }

        void LateUpdate()
        {
            if (Phase != GamePhase.Title || playerCamera == null) return;
            float t = Time.time * titleSwaySpeed;
            Vector3 pos = titleCameraCenter + new Vector3(Mathf.Sin(t) * titleSwayDistance, 0f, 0f);
            playerCamera.transform.position = pos;
            playerCamera.transform.LookAt(titleLookTarget);
        }

        // ---------------------------------------------------------------- phases

        public void ShowTitle()
        {
            Phase = GamePhase.Title;
            if (player != null) player.InputEnabled = false;
            SetCursorLocked(false);
            if (pauseMenu != null) pauseMenu.Hide();
            if (titleMenu != null) titleMenu.Show(Save);
        }

        public void StartGame()
        {
            Phase = GamePhase.Playing;
            if (titleMenu != null) titleMenu.Hide();
            if (pauseMenu != null) pauseMenu.Hide();
            if (player != null)
            {
                player.Teleport(spawnPosition, spawnYawDegrees);
                player.InputEnabled = true;
            }
            SetCursorLocked(true);
        }

        public void Pause()
        {
            if (Phase != GamePhase.Playing) return;
            Phase = GamePhase.Paused;
            if (player != null) player.InputEnabled = false;
            SetCursorLocked(false);
            if (pauseMenu != null) pauseMenu.Show();
        }

        public void Resume()
        {
            if (Phase != GamePhase.Paused) return;
            Phase = GamePhase.Playing;
            if (pauseMenu != null) pauseMenu.Hide();
            if (player != null) player.InputEnabled = true;
            SetCursorLocked(true);
        }

        public void QuitToTitle()
        {
            ShowTitle();
        }

        static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
