using System;
using System.Collections.Generic;
using Cinema.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Cinema.Game
{
    /// <summary>Owns the rule objects, ticks the day and reacts to phase changes.</summary>
    [DefaultExecutionOrder(-100)]
    public class CinemaGame : MonoBehaviour
    {
        [SerializeField] private InputActionAsset controls;

        [SerializeField] private CustomerSpawner spawner;
        public CustomerSpawner Spawner => spawner;
        public float PreviousAverage => Career.PreviousAverage;
        public static string SaveFolderOverride;
        public static bool MenuEnabled = true;
        private static bool newGameOnLoad;
        private SaveStore saveStore;
        private readonly HashSet<string> hintsSeen = new HashSet<string>();
        private int writeWarningDay = -1;
        private bool started, reloading;
        public Career Career { get; private set; }
        public Balance Balance { get; private set; }
        public LoadResult LoadResult { get; private set; }
        public DayEndRecord DayEndRecord { get; private set; }
        public bool WaitingInMenu { get; private set; }
        /// <summary>Raised each morning in Start (execution order -100), including the first.
        /// Listeners must subscribe in Awake. The save is written before this event; customers start afterwards.</summary>
        public event Action DayStarted;
        public event Action GameContinued;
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
        public bool EscapeConsumed { get; private set; }
        public void ConsumeEscape() => EscapeConsumed = true;
        private void DispatchEscape() { EscapeConsumed = false; EscapePressed?.Invoke(); }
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
            saveStore = new SaveStore(SaveFolderOverride ?? SaveStore.DefaultFolder);
            bool fresh = newGameOnLoad;
            newGameOnLoad = false;
            SaveData saved = null;
            LoadResult = fresh ? LoadResult.None : saveStore.Load(out saved);
            Career = saved == null ? new Career(Config) : Career.FromSave(saved, Config);
            Balance = new Balance(Config, Career);
            hintsSeen.UnionWith(saved?.HintsSeen ?? Array.Empty<string>());
            DayEndRecord = saved?.DayEnd;
            Flow = new DayFlow(Config, Career.Day, saved?.AtDayEnd ?? false);
            Ledger = new DayLedger(Config);
            Review = new DayReview(Config);
            Career.Changed += OnCareerChanged;
            Flow.PhaseChanged += OnPhaseChanged;
            GameLayers.ApplyCollisionRules();
            controls.FindActionMap("Gameplay").Enable();
            WaitingInMenu = MenuEnabled && !fresh;
            if (WaitingInMenu) { LockInput(this); SetPaused(true); }
            ApplyCursor();
        }

        private void Start() { if (!WaitingInMenu) StartLoadedGame(); }

        private void StartLoadedGame()
        {
            if (started) return;
            started = true;
            if (Flow.Phase != DayPhase.Summary) BeginMorning();
            GameContinued?.Invoke();
        }

        public void ContinueGame()
        {
            if (!WaitingInMenu || reloading) return;
            WaitingInMenu = false;
            UnlockInput(this);
            SetPaused(false);
            StartLoadedGame();
        }

        public void NewGame()
        {
            if (reloading) return;
            reloading = true;
            saveStore.Clear();
            newGameOnLoad = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void OnCareerChanged() { if (started && !WaitingInMenu) SaveNow(); }

        public bool SaveNow()
        {
            if (WaitingInMenu || reloading) return false;
            var saved = Career.ToSave();
            saved.HintsSeen = new string[hintsSeen.Count];
            hintsSeen.CopyTo(saved.HintsSeen);
            Array.Sort(saved.HintsSeen, StringComparer.Ordinal);
            saved.DayEnd = DayEndRecord ?? new DayEndRecord();
            bool written = saveStore.Write(saved);
            if (!written && writeWarningDay != Career.Day)
            {
                writeWarningDay = Career.Day;
                ShowMessage("msg.save_failed");
            }
            return written;
        }

        // Hints join the next normal save point; showing one does not interrupt play with disk IO.
        internal bool MarkHintSeen(string key) => hintsSeen.Add(key);

        private void BeginMorning()
        {
            var dirt = new List<Dirt>(Dirt.All);
            foreach (var patch in dirt)
            {
                patch.gameObject.SetActive(false);
                Destroy(patch.gameObject);
            }
            Ledger.PayWages(Career.BeginDay());
            SaveNow();
            spawner.ClearDepartures();
            DayStarted?.Invoke();
            bool clerk = Career.IsHired(StaffRole.Clerk) && !Career.WorksToday(StaffRole.Clerk);
            bool cleaner = Career.IsHired(StaffRole.Cleaner) && !Career.WorksToday(StaffRole.Cleaner);
            if (clerk || cleaner) ShowMessage(clerk && cleaner ? "msg.staff_both_absent"
                : clerk ? "msg.staff_clerk_absent" : "msg.staff_cleaner_absent");
            BeginBoxOffice();
        }

        private void BeginBoxOffice()
        {
            int seats = Math.Min(Balance.Seats, spawner.Layout.ActiveSeats.Length);
            int count = Demand.CustomersFor(Balance.BaseCustomers(Flow.Session), PreviousAverage, seats, Config);
            if (Flow.Day != 1 || Flow.Session != 0) count = Demand.SessionCustomers(count, Random, seats, Config);
            spawner.BeginSession(count);
        }

        private void OnDestroy()
        {
            if (Flow != null) Flow.PhaseChanged -= OnPhaseChanged;
            if (Career != null) Career.Changed -= OnCareerChanged;
            if (controls != null) controls.Disable();
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        private void Update()
        {
            if (reloading) return;
            if (WaitingInMenu)
            {
                if (controls.FindActionMap("Gameplay")["Pause"].WasPressedThisFrame()) DispatchEscape();
                return;
            }
            if (controls.FindActionMap("Gameplay")["Pause"].WasPressedThisFrame())
            {
                if (InputLocked) DispatchEscape();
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
            {
                Ledger.ChargeDirt(Dirt.All.Count);
                Career.EndDay(Ledger.Profit + Ledger.Wages, Review.Average);
                var picked = Review.PickComments(Config.DayEndComments, Random);
                var keys = new string[picked.Count];
                for (int i = 0; i < picked.Count; i++)
                    keys[i] = CommentKeys.Pick(picked[i].reason, picked[i].stars, Random, Config);
                DayEndRecord = new DayEndRecord
                {
                    Day = Career.Day, TicketIncome = Ledger.TicketIncome, PopcornIncome = Ledger.PopcornIncome,
                    Expenses = Ledger.Expenses, Profit = Ledger.Profit, Sneakers = Ledger.Sneakers,
                    Average = Review.Average, CommentKeys = keys, Wages = Ledger.Wages,
                    NightCleaning = Ledger.NightCleaning
                };
                SaveNow();
                foreach (var tool in HeldTool.All.ToArray())
                    if (tool.TryGetComponent<Bucket>(out var bucket)) bucket.Consume();
            }
            if (phase == DayPhase.BoxOffice)
            {
                if (Flow.Session == 0)
                {
                    Career.NextDay();
                    Ledger = new DayLedger(Config);
                    Review = new DayReview(Config);
                    BeginMorning();
                }
                else BeginBoxOffice();
            }
            foreach (HeldTool tool in HeldTool.All.ToArray())
                tool.ReturnHomeIfUnreachable(Config.ToolReachMeters);
        }
    }
}
