using System;
using Cinema.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cinema.Game
{
    /// <summary>Owns the rule objects, ticks the day and reacts to phase changes.</summary>
    public class CinemaGame : MonoBehaviour
    {
        [SerializeField] private InputActionAsset controls;

        public static CinemaGame Instance { get; private set; }

        public GameConfig Config { get; private set; }
        public DayFlow Flow { get; private set; }
        public DayLedger Ledger { get; private set; }
        public DayReview Review { get; private set; }
        public bool InputLocked { get; set; }
        public bool Paused { get; private set; }
        public InputActionAsset Controls => controls;
        public event Action<bool> PauseChanged;

        private void Awake()
        {
            Instance = this;
            Config = new GameConfig();
            Flow = new DayFlow(Config);
            Ledger = new DayLedger(Config);
            Review = new DayReview(Config);
            Flow.PhaseChanged += OnPhaseChanged;
            GameLayers.ApplyCollisionRules();
            controls.FindActionMap("Gameplay").Enable();
        }

        private void OnDestroy()
        {
            if (Flow != null) Flow.PhaseChanged -= OnPhaseChanged;
            if (controls != null) controls.Disable();
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        private void Update()
        {
            if (controls.FindActionMap("Gameplay")["Pause"].WasPressedThisFrame()) SetPaused(!Paused);
            if (!Paused) Flow.Tick(Time.deltaTime);
        }

        public void SetPaused(bool paused)
        {
            if (Paused == paused) return;
            Paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;
            PauseChanged?.Invoke(paused);
        }

        private void OnPhaseChanged(DayPhase phase)
        {
            foreach (HeldTool tool in HeldTool.All.ToArray())
                tool.ReturnHomeIfUnreachable(Config.ToolReachMeters);
        }
    }
}
