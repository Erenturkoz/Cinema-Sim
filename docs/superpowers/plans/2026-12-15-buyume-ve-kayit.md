# Growth and Save Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (through the project's `cinema-task` skill) to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Money carries over between days, buys upgrades and staff that change the cinema, and survives closing the game.

**Architecture:** A plain C# `Career` in `Cinema.Core` owns day, cash, upgrades and staff; `Balance` derives the effective numbers from `GameConfig` plus the owned upgrades. `CinemaGame` holds one `Career`, a `SaveStore` writes its `SaveData` as JSON. Scene objects for upgrades exist from the start and are switched on each morning.

**Tech Stack:** Unity 6000.3.29f1, URP, C#, UI Toolkit, AI Navigation, NUnit.

**Spec:** `docs/superpowers/specs/2026-12-15-buyume-ve-kayit-design.md`

## Global Constraints

- The Global Constraints of `docs/superpowers/plans/2026-12-14-ilk-oynanabilir-surum.md` apply.
- Starts after the gameplay requests (spec section 13) are committed. Use the ticket sale call and seat naming that exist then.
- Base numbers stay in `GameConfig` and are never changed at run time by upgrades. Texts in `loc.csv`, Turkish and English. Prices in $.
- Prices: popcorn machine 300, sign 450, projector 600, seats 900, fifth row 1200. Wages per day: clerk 80, cleaner 60.
- Effects: bucket fill 1.5 s; +3 base customers; half the chance of the projector problem and 2 repair hits; start mood 75; +6 seats and +6 base customers.
- Cash starts at 0 and never goes below 0. Leftover dirt costs 5 $ each at day end.
- Tests never read or write the player's real save. No full-day simulation test.
- Workers do not run Unity, commit, push or switch branches.

## Review Focus

- Quit on the day-end screen, reopen, press next day: the profit is added once. (Task 3)
- Save file cut in half or from a newer version: the backup or a new game opens, the bad file is kept. (Task 2)
- Clerk and player at the desk together: one customer never gets two tickets and is never charged twice. (Task 6)
- Fifth row bought: the names of seats, the ticket screen and where people sit still agree. (Task 5)
- Cash is too low for wages in the morning: the day still starts and the player is told who stayed home. (Task 3)

---

### Task 1: Career rules (Core) — GPT Sol

**Files:** Create `Scripts/Core/{Upgrade,StaffRole,Career,Balance}.cs`; modify `Core/{GameConfig,Demand,DayLedger,DayFlow}.cs`; test `Tests/EditMode/Core/{CareerTests,BalanceTests}.cs` and the existing Demand, DayFlow and Ledger tests.

**Interfaces — Produces:**
- `enum Upgrade { FastPopcorn, Sign, SturdyProjector, ComfySeats, FifthRow }`, `enum StaffRole { Clerk, Cleaner }`
- `Career(GameConfig config)`; `int Day`, `int Cash`, `float PreviousAverage`, `bool Owns(Upgrade)`, `bool IsHired(StaffRole)`, `bool WorksToday(StaffRole)`
- `int PriceOf(Upgrade)`, `int MissingFor(Upgrade)`, `bool TryBuy(Upgrade)`, `void SetHired(StaffRole, bool)`, `int WageOf(StaffRole)`
- `int BeginDay()` pays wages, clerk first, and returns the amount paid; `void EndDay(int profitWithoutWages, float average)`; `void NextDay()`
- `Balance(GameConfig, Career)`: `float PopcornFillSeconds`, `int BaseCustomers(int session)`, `int Seats`, `float StartMood`, `int RepairRequiredHits`, `float ProjectorProblemWeight`
- `DayLedger.PayWages(int)`, `DayLedger.ChargeDirt(int count)`, properties `Wages`, `NightCleaning`; both are part of `Expenses`
- `DayFlow(GameConfig config, int startDay = 1, bool atSummary = false)`
- `Demand.CustomersFor(int baseCount, float averageStars, int seats, GameConfig config)`

- [ ] Write failing tests with these assertions: a new career has day 1 and cash 0; `TryBuy` fails at 299 $ and works at 300 $, leaving 0; buying twice fails; a loss larger than the cash leaves 0; wages 80 + 60 with 100 $ in cash pay only the clerk and leave 20; with 60 $ in cash only the cleaner comes; an absent helper stays hired and returns when there is money; wages leave the cash once, in `BeginDay`, while the ledger's profit still shows them; `Balance` gives each effect above with the upgrade and the base value without it; `GameConfig` values are unchanged after all purchases; session 1 of day 1 keeps 6 customers; the fifth row gives 30 seats and the demand cap follows; `DayFlow` started at day 7 at the summary reaches day 8 with `StartNextDay`.
- [ ] Run `dotnet test tools/core-tests --nologo -v q`; expect failures for the missing types.
- [ ] Implement. An upgrade or hiring made at day end counts from the next `BeginDay`; `Career` keeps "owned" and "active today" apart.
- [ ] Run again; expect all to pass. Conductor commits `feat: add career, upgrades and staff rules`.

### Task 2: Save file — GPT Sol

**Files:** Create `Scripts/Core/SaveData.cs`, `Scripts/Game/SaveStore.cs`; test `Tests/EditMode/Core/SaveDataTests.cs`, `Tests/PlayMode/SaveStoreTests.cs`.

**Interfaces — Consumes:** `Career`. **Produces:**
- `[Serializable] class SaveData { int Version; int Day; int Cash; float PreviousAverage; string[] Upgrades; string[] Staff; string[] HintsSeen; bool AtDayEnd; DayEndRecord DayEnd; }`, `const int CurrentVersion = 1`; `DayEndRecord` holds the fields of `DayEndData`
- `SaveData Career.ToSave()`, `static Career Career.FromSave(SaveData, GameConfig)`
- `SaveStore(string folder)`: `LoadResult Load(out SaveData)`, `bool Write(SaveData)`, `void Clear()`; `enum LoadResult { None, Ok, FromBackup, Unreadable }`; `static string DefaultFolder` = `Application.persistentDataPath`

- [ ] Write failing tests: a round trip keeps every field; unknown upgrade names are ignored; negative cash and day 0 are corrected to 0 and 1; a half-written main file loads the backup and reports `FromBackup`; both broken reports `Unreadable` and leaves both files under a new name; a newer version reports `Unreadable` and is not overwritten; a failed write leaves the old save readable; an empty folder reports `None`.
- [ ] Implement: `JsonUtility`, files `save.json` and `save.bak`; write to `save.tmp`, flush, then `File.Replace` with the backup.
- [ ] Conductor runs the EditMode tests and PlayMode with `-Filter SaveStore`; expect all to pass; commits `feat: add save file with backup`.

### Task 3: Career in the running game — GPT Sol

**Files:** Modify `Game/CinemaGame.cs`, `Game/UI/DayEndPanel.cs` (data only), `Game/Customers/{CustomerSpawner,Customer}.cs`, `Game/Stations/PopcornMachine.cs`, `Game/Bucket.cs`, `Game/UI/RepairPanel.cs`, `Game/Problems/ProblemRunner.cs`, `Core/{PopcornFill,RepairGame,ProblemDirector,CustomerMood}.cs`, `Tests/PlayMode/PlayTestBase.cs`; test `Tests/PlayMode/CareerTests.cs`.

**Interfaces — Consumes:** Tasks 1 and 2. **Produces:** `CinemaGame.Career`, `CinemaGame.Balance`, `CinemaGame.SaveNow()`, `static string CinemaGame.SaveFolderOverride`, `event Action DayStarted` (raised each morning, also the first), `bool WaitingInMenu`, `void ContinueGame()`, `void NewGame()`.

- [ ] Write failing tests: profit of day 1 is in the cash on day 2; leftover dirt is gone in the morning and 5 $ each was charged; each of the four non-building upgrades changes its measured effect the next morning and not before; with too little cash the day starts and a message names the absent helper; reloading the scene at day end shows the same numbers, and next day adds nothing twice; reloading mid-day starts that day's morning with that morning's cash, wages not paid twice; a write failure shows a message and the game goes on.
- [ ] Implement: every rule that reads one of the six effective numbers takes it from `Balance`. Save when the summary opens, after each purchase or staff change, and after `BeginDay`. `PlayTestBase` points `SaveFolderOverride` to a temporary folder and skips the menu by default.
- [ ] Conductor runs the full EditMode and PlayMode suites; expect all to pass; commits `feat: carry money and upgrades between days`.

### Task 4: Shop and opening screen — Sonnet `cinema-implementer`

**Files:** Create `Game/UI/{ShopPanel,StartPanel}.cs` and their UXML; modify `DayEnd.uxml`, `Game/UI/{DayEndPanel,PausePanel}.cs`, `Cinema.uss`, `Editor/Greybox/GreyboxUi.cs`, `loc.csv`; test `Tests/PlayMode/ShopTests.cs`.

**Interfaces — Consumes:** `Career`, `CinemaGame.ContinueGame/NewGame/SaveNow/WaitingInMenu`.

- [ ] Write failing tests with real clicks at 1920x1080: buying lowers the shown cash and marks the row "Alındı"; a row the player cannot afford shows how much is missing; hire and dismiss; new game with an existing save asks first, and cancelling keeps the save; continue shows day and cash and is absent without a save; an unreadable save is explained; every text exists in both languages and nothing overflows at 1280x720 and 21:9.
- [ ] Implement spec sections 5 and 8. Day end: "Dükkân" beside "Sonraki gün", the cash always visible, "Maaşlar" and "Gece temizliği" lines only when not 0. The shop shows five upgrades and two helpers without scrolling. The pause screen's quit button says the day will start again. The start screen lies over the real foyer, time does not run behind it.
- [ ] Conductor runs the suite, opens screenshots of both screens, commits `feat: add shop and opening screen`.

### Task 5: Upgrades in the scene, with the fifth row — GPT Astra

**Files:** Create `Game/World/UpgradeVisual.cs`, `Game/World/NavMeshSwitch.cs`; modify `Editor/Greybox/{GreyboxLayout,GreyboxHall,GreyboxBuilder,GreyboxPrefabs,GreyboxScenery}.cs`, `Game/Customers/SeatMap.cs`, `Game/SceneLayout.cs`; test `Tests/PlayMode/UpgradeSceneTests.cs`.

**Interfaces — Consumes:** `CinemaGame.DayStarted`, `Career.Owns`. **Produces:** `SceneLayout.ActiveSeats`; `UpgradeVisual` with fields `Upgrade upgrade`, `GameObject before`, `GameObject after`.

- [ ] Write failing tests: each upgrade switches its objects in the morning; without the fifth row its 6 seats cannot be reserved, seen or walked into; with it 30 customers all reach their seats and leave within a bounded time; names are unique, row A is nearest the screen in both states, and the ticket screen agrees; the sneaker's seat arithmetic uses the active seats.
- [ ] Implement. The fifth row stands in the free pit between today's front row and the screen, keeping a walkway of at least 1.5 m. Bake two NavMeshData assets and load the right one before the first customer of the day. Every consumer of `Layout.Seats` moves to `ActiveSeats`. Looks: the entrance sign and posters now exist from the start, so before the Sign upgrade the entrance sign is dark and the outer wall is bare, and after it the sign glows and posters hang outside; machine and projector in a clearly different colour, seats in a richer fabric colour.
- [ ] Conductor regenerates the scene, runs the suite, opens pictures of the hall with 4 and 5 rows, commits `feat: show upgrades and add the fifth row`.

### Task 6: Clerk and cleaner — GPT Astra

**Files:** Create `Game/Staff/{StaffMember,Clerk,Cleaner}.cs`; modify `Editor/Greybox/{GreyboxPrefabs,GreyboxBuilder}.cs`, `Game/Stations/TicketDesk.cs`, `Game/Problems/Dirt.cs`, `Core/GameConfig.cs` (`ClerkSeconds` 3, `CleanerSecondsPerDirt` 4); test `Tests/PlayMode/StaffTests.cs`.

**Interfaces — Consumes:** `Career.WorksToday`, the ticket sale call from spec section 13.

- [ ] Write failing tests: the clerk sells the named seat every 3 s during BoxOffice and at no other time; with the player at the screen a customer is sold one ticket; a full irregular session of 28 customers, with 3 schedules of different seeds, loses nobody to patience; the cleaner removes dirt in foyer and hall in BoxOffice and Cleanup, 4 s each, and stands still during the film; the player and the cleaner on the same dirt cause no error; staff cannot be warned or ejected, are not counted as customers and give no stars; an unpaid helper is not in the scene.
- [ ] Implement with the `Customer` model in a uniform colour, so the two textures can be fitted later. Staff never block customers or the player: the clerk stands beside the player's place at the desk, the cleaner avoids people.
- [ ] If the 28-customer test fails, lower `ClerkSeconds` in steps of .25 to the highest value that passes, and note it in the spec.
- [ ] Conductor runs the suite and commits `feat: add ticket clerk and cleaner`.

### Task 7: Measure, review, hand over — conductor

- [ ] Measure the frame rate in the build at 1080p with 30 seated customers and the film running: at least 60 fps. If lower, profile first, then fix the largest cause (the flashlight shadows are the first suspect).
- [ ] `cinema-reviewer` (Opus) reviews the whole branch against the spec; fix findings in one wave.
- [ ] Use the `playtest-build` skill and give the developer a short Turkish list of what to try.
