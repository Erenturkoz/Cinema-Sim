using System;
using System.Collections.Generic;
using Cinema.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cinema.Game
{
    /// <summary>Owns the rule objects, ticks the day and reacts to phase changes.</summary>
    [DefaultExecutionOrder(-100)]
    public class CinemaGame : MonoBehaviour
    {
        [SerializeField] private InputActionAsset controls;

        [SerializeField] private CustomerSpawner spawner;
        public CustomerSpawner Spawner => spawner;
        public float PreviousAverage { get; private set; }
        public System.Random Random { get; private set; } = new System.Random();
        public int Seed { set => Random = new System.Random(value); }

        private readonly HashSet<object> inputLocks = new HashSet<object>();

        public const string SensitivityPref = "sensitivity";
        public static CinemaGame Instance { get; private set; }

        public GameConfig Config { get; private set; }
        public DayFlow Flow { get; private set; }
        public DayLedger Ledger { get; private set; }
        public DayReview Review { get; private set; }
        public bool Paused { get; private set; }
        public bool InputLocked => inputLocks.Count > 0;
        /// <summary>True while the mouse cursor is free: paused or a panel holds the input lock.</summary>
        public bool CursorFree => Paused || InputLocked;
        public InputActionAsset Controls => controls;
        public event Action<bool> PauseChanged;
        /// <summary>Raised instead of toggling pause when Esc is pressed while input is locked (a panel is open).</summary>
        public event Action EscapePressed;
        public event Action<object> InputLockAdded;
        public void RestoreCursor(CursorLockMode mode, bool visible)
        { if (!CursorFree) { Cursor.lockState = mode; Cursor.visible = visible; } }
        public event Action<string> MessageShown;
        public void ShowMessage(string key) => MessageShown?.Invoke(key);

        private void Awake()
        {
            Instance = this;
            Dirt.ResetRegistry();
            HeldTool.All.Clear();
            Config = new GameConfig();
            if (PlayerPrefs.HasKey(SensitivityPref))
                Config.MouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityPref), Config.MouseSensitivityMin, Config.MouseSensitivityMax);
            Flow = new DayFlow(Config);
            PreviousAverage = Config.NeutralStars;
            Ledger = new DayLedger(Config);
            Review = new DayReview(Config);
            Flow.PhaseChanged += OnPhaseChanged;
            GameLayers.ApplyCollisionRules();
            controls.FindActionMap("Gameplay").Enable();
            ApplyCursor();
        }

        private void Start() => BeginBoxOffice();

        private void BeginBoxOffice()
        {
            int count = Demand.CustomersFor(Config.BaseCustomers[Flow.Session], PreviousAverage, Config);
            if (Flow.Day != 1 || Flow.Session != 0) count = Demand.SessionCustomers(count, Random, Config);
            spawner.BeginSession(count);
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
            if (controls.FindActionMap("Gameplay")["Pause"].WasPressedThisFrame())
            {
                if (InputLocked) EscapePressed?.Invoke();
                else SetPaused(!Paused);
            }
            if (!Paused) Flow.Tick(Time.deltaTime);
        }

        public void LockInput(object owner)
        {
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            if (inputLocks.Add(owner)) { InputLockAdded?.Invoke(owner); ApplyCursor(); }
        }

        public void UnlockInput(object owner)
        {
            if (owner != null && inputLocks.Remove(owner)) ApplyCursor();
        }

        /// <summary>Sets and remembers the look sensitivity, kept inside the range the pause screen offers.</summary>
        public void SetSensitivity(float value)
        {
            Config.MouseSensitivity = Mathf.Clamp(value, Config.MouseSensitivityMin, Config.MouseSensitivityMax);
            PlayerPrefs.SetFloat(SensitivityPref, Config.MouseSensitivity);
        }

        public void SetPaused(bool paused)
        {
            if (Paused == paused) return;
            Paused = paused;
            if (!paused) PlayerPrefs.Save();
            Time.timeScale = paused ? 0f : 1f;
            ApplyCursor();
            PauseChanged?.Invoke(paused);
        }

        /// <summary>The only place that touches the cursor: free while paused or input is locked.</summary>
        private void ApplyCursor()
        {
            bool free = CursorFree;
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
        }

        private void OnPhaseChanged(DayPhase phase)
        {
            if (phase == DayPhase.Summary)
                foreach (var tool in HeldTool.All.ToArray())
                    if (tool.TryGetComponent<Bucket>(out var bucket)) bucket.Consume();
            if (phase == DayPhase.BoxOffice)
            {
                if (Flow.Session == 0)
                {
                    PreviousAverage = Review.Average;
                    Ledger = new DayLedger(Config);
                    Review = new DayReview(Config);
                }
                BeginBoxOffice();
            }
            foreach (HeldTool tool in HeldTool.All.ToArray())
                tool.ReturnHomeIfUnreachable(Config.ToolReachMeters);
        }
    }
}
