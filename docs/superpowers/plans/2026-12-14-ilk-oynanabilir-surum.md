# İlk Oynanabilir Sürüm Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Birinci şahıs sinema oyununun, renkli kutularla baştan sona oynanan ve Windows'ta tek başına açılan ilk sürümü.

**Architecture:** Oyun kuralları (gün akışı, memnuniyet, para, sorun zamanı) Unity'ye bağımlı olmayan `Cinema.Core` içinde, testlidir. `Cinema.Game` içindeki ince MonoBehaviour'lar bu kuralları sahneye bağlar. Sahne ve prefablar editör koduyla üretilir; her nesnenin görüntüsü ayrı bir `Visual` alt nesnesidir, böylece kutu modelle değişince davranış bozulmaz.

**Tech Stack:** Unity 6000.3.29f1, URP 17.3.0, C#, Input System 1.20.1, AI Navigation 2.0.16, UI Toolkit, Unity Test Framework 1.6.0

**Spec:** `docs/superpowers/specs/2026-12-14-ilk-oynanabilir-surum-design.md`

## Global Constraints

- Unity projesi `Game/` klasöründe, git kökü `Cinema Simulator/`. Yollarda boşluk var, hep tırnak içinde yazılır.
- Kod `Game/Assets/_Project/` altında, ad alanı `Cinema.*`. Kod ve commit İngilizce; oyuncuya görünen metin yalnızca dil tablosunda, Türkçe ve İngilizce.
- `.unity` ve `.prefab` dosyaları elle düzenlenmez, editör kodundan üretilir.
- Denge sayıları yalnızca `GameConfig` içinde durur.
- Oyuncunun elinde aynı anda tek eşya. Zıplama, eğilme, ölüm, oyun sonu yok.
- Tek kişilik. Gerçek film, marka veya afiş yok.
- 1 birim = 1 metre. Pivot taban ortasında, kapılarda menteşede.
- Üçüncü taraf her şey ticari kullanıma açık olur ve `CREDITS.md` dosyasına yazılır.
- 24 müşteriyle 1080p'de en az 60 FPS (RTX 4050).
- Unity editörü açıkken batch komutu çalıştırılmaz. Geliştirici Unity editörünü hatırlamıyor: elle yapılacak her iş tıklama tıklama anlatılır.

## Review Focus

1. **Salon kapısı kapalıyken film başlatmak:** film başlamaz, "Önce salon kapısını aç" yazar. → Task 7
2. **Aleti köşeye, müşterinin yoluna veya dünya dışına bırakmak:** alet erişilebilir kalır, müşteriyi durdurmaz, düşerse depoya döner. → Task 5
3. **Müşterinin kapıda ya da oyuncunun arkasında takılması:** 5 sn ilerleyemeyen müşteri yolunu yeniler, yine olmazsa hedefe taşınır. → Task 6
4. **Film tamir veya sorun sürerken biterse:** tamir ekranı kapanır, sorun temizlenir, kontroller geri gelir. → Task 8
5. **Sabrı o anda biten müşteriye bilet vermek:** ya satış olur ya müşteri gider; ikisi birden olmaz, kişi başı tek yorum yazılır. → Task 6

## Plan düzeyinde kararlar

Tasarımın yapana bıraktığı noktalar:

- Projektör bozukken film saati işlemeye devam eder.
- "Yakın" = 2,0 m. Film başına en fazla bir projektör arızası olur.
- Film başlayınca bilet sırasındakiler bir yıldızla gider; büfe sırasındakiler mısırsız salona girer.
- Film bitince mısır alan her ikinci müşteri koltuğunda kir bırakır; seans arasında temizlenecek iş buradan çıkar.
- Dışarı çıkarma yalnızca film sırasında oturana ve biletsize yapılabilir.
- Biletsiz giren yorum yazmaz. Salon doluysa (24) hiç gelmez.
- Yarım dolu kova yere bırakılırsa kaybolur; aletler kalır.

## File Structure

```
Game/Assets/_Project/
  Scripts/Core/    GameConfig, DayFlow, Demand, Patience, CustomerMood,
                   DayReview, DayLedger, ProblemDirector, RepairGame, PopcornFill, LocTable
  Scripts/Game/    CinemaGame, Loc, AudioHub
    Player/        PlayerController, Interactor, IInteractable, Hand, HeldTool
    Customers/     Customer, CustomerSpawner, QueueLine, Seat, SeatMap
    Stations/      TicketDesk, PopcornMachine, HallDoor, Projector, LightSwitch, FilmScreen
    Problems/      ProblemRunner, Dirt, PhoneTalk, Sneaker
    UI/            Hud, RepairPanel, DayEndPanel, PausePanel
  Scripts/Editor/  ProjectSetup, GreyboxBuilder, VisualImporter, BuildScript
  Tests/EditMode/, Tests/PlayMode/
  Resources/loc.csv
  Art/             (kullanıcının assetleri)
  Scenes/Cinema.unity, Prefabs/   (üretilir)
tools/run-tests.ps1, tools/unity.ps1
```

`Cinema.Core` asmdef'inde `noEngineReferences: true`.

---

### Task 1: Proje iskeleti

**Files:** Create: `Game/` (Unity projesi), `.gitignore`, `.gitattributes`, `CLAUDE.md`, `CREDITS.md`, `tools/run-tests.ps1`, `tools/unity.ps1`, beş asmdef (`Cinema.Core`, `Cinema.Game`, `Cinema.Editor`, `Cinema.Tests.EditMode`, `Cinema.Tests.PlayMode`), `Scripts/Editor/ProjectSetup.cs`

**Interfaces:**
- Produces: `tools/run-tests.ps1 -Platform EditMode|PlayMode`; `tools/unity.ps1 -Method <Ad.Alan.Metot>` (batch `-executeMethod`, hata varsa çıkış kodu 1); `Cinema.Editor.ProjectSetup.Run()`

- [ ] **Step 1:** Git'i kur: `git init -b main`, `git lfs install --local`. `.gitignore` ve `.gitattributes` dosyalarını `C:/Dev/BuyucuArena`'dan al; kök `/` ile başlayan kalıpları `/Game/` ile başlat. Mevcut `docs/` ile birlikte ilk commit'i at, sonra `plan-1-first-playable` dalına geç.
- [ ] **Step 2:** `Unity.exe -batchmode -quit -createProject "<kök>\Game"` ile projeyi aç. `manifest.json` içine Tech Stack'teki paketleri ve sürümleri yaz (`com.unity.ugui` 2.0.0 ve standart modüllerle).
- [ ] **Step 3:** `ProjectSetup.Run()` yaz: URP asset'i oluşturup grafik ve kalite ayarlarına ata, Linear renk uzayı, yalnızca Input System, ürün adı `Cinema Simulator`, Direct3D11.
- [ ] **Step 4:** Betikleri `BuyucuArena/tools/run-tests.ps1` dosyasından uyarla. Proje yolu `Game/`. Açık editör kontrolü yalnızca bu projeyi açmış editöre baksın.
- [ ] **Step 5:** Sınama testi `SmokeTests.CoreAssemblyLoads` ekle (`Assert.Pass`).
  Run: `powershell -NoProfile -ExecutionPolicy Bypass -File tools/run-tests.ps1` — Expected: `total=1 passed=1 failed=0`
- [ ] **Step 6:** `CLAUDE.md`: komutlar, yukarıdaki kısıtlar, tasarım ve plan yolları. Commit: `chore: create Unity project skeleton`

### Task 2: Gün akışı, talep ve hesap

**Files:** Create: `Core/GameConfig.cs`, `Core/DayFlow.cs`, `Core/Demand.cs`, `Core/DayLedger.cs`; Test: `DayFlowTests.cs`, `DemandTests.cs`, `DayLedgerTests.cs`

**Interfaces:**
- Produces:
  - `class GameConfig` — public alanlar, varsayılanları tasarımdan: `BoxOfficeSeconds=90, FilmSeconds=150, CleanupSeconds=60, BaseCustomers={6,10,14}, Seats=24, TicketPrice=10, PopcornPrice=6, DailyCost=120, BucketCost=1, PatienceSeconds=40, FastTicketSeconds=15, FilmLateStep=10, FilmLatePenalty=3, StartMood=70, ProblemsPerFilm={2,3,4}, MaxActiveProblems=2, ProblemGap=15, FilmEdge=15, NearMeters=2, DemandPerStar=0.15f`
  - `enum DayPhase { BoxOffice, Film, Cleanup, Summary }`
  - `class DayFlow(GameConfig)`: `int Day` (1'den), `int Session` (0-2), `DayPhase Phase`, `float Elapsed`, `void Tick(float dt)`, `bool TryStartFilm()`, `void StartNextDay()`, `event Action<DayPhase> PhaseChanged`, `event Action FilmLateTick`
  - `static int Demand.CustomersFor(int baseCount, float averageStars, GameConfig)`
  - `class DayLedger(GameConfig)`: `SellTicket()`, `RefundTicket()`, `SellPopcorn()`, `FillBucket()`, `int TicketIncome, PopcornIncome, Expenses, Profit`

- [ ] **Step 1: Testler**

```csharp
// DayFlow
NewDay_StartsAtDay1Session0BoxOffice
BoxOffice_After500Seconds_IsStillBoxOffice          // film kendiliğinden başlamaz
FilmLateTick_FiresAt100And110Seconds                // 99'da 0, 100'de 1, 110'da 2 kez
TryStartFilm_At20Seconds_ReturnsTrueAndPhaseFilm    // erken başlatma serbest
TryStartFilm_DuringFilm_ReturnsFalse
Film_After150_GoesCleanup_After60_GoesBoxOfficeSession1
ThirdCleanupEnds_GoesSummary_AndTickKeepsSummary
StartNextDay_FromSummary_Day2Session0
Tick_WithHugeDt_FiresEachPhaseOnce                  // Tick(1000) filmde: önce Cleanup olayı
// Demand
Assert.AreEqual(10, Demand.CustomersFor(10, 3f, c));
Assert.AreEqual(13, Demand.CustomersFor(10, 5f, c));
Assert.AreEqual(7,  Demand.CustomersFor(10, 1f, c));
Assert.AreEqual(24, Demand.CustomersFor(40, 5f, c));
// DayLedger: 28 bilet, 13 mısır, 13 kova
Assert.AreEqual(280, l.TicketIncome); Assert.AreEqual(78, l.PopcornIncome);
Assert.AreEqual(133, l.Expenses);     Assert.AreEqual(225, l.Profit);
RefundTicket_ReducesTicketIncomeBy10
```

- [ ] **Step 2:** Testleri çalıştır, derleme hatasıyla düştüklerini gör.
- [ ] **Step 3:** Sınıfları yaz. Talep yuvarlaması `MidpointRounding.AwayFromZero`, sonuç 1 ile `Seats` arasında.
- [ ] **Step 4:** Testleri çalıştır — Expected: `failed=0`
- [ ] **Step 5:** Commit: `feat: add day flow, demand and ledger rules`

### Task 3: Sabır, memnuniyet ve yorumlar

**Files:** Create: `Core/Patience.cs`, `Core/CustomerMood.cs`, `Core/DayReview.cs`; Test: `PatienceTests.cs`, `CustomerMoodTests.cs`, `DayReviewTests.cs`

**Interfaces:**
- Consumes: `GameConfig`
- Produces:
  - `class Patience(float limit)`: `Tick(float)`, `bool IsAngry` (yarısı geçince), `bool IsExpired`, `float Elapsed`
  - `enum MoodReason { None, FastTicket, GotPopcorn, NoPopcorn, DirtyHall, FilmLate, ProjectorBroken, SpillNearby, PhoneNearby, FastFix, NeighbourEjected, QueueTooLong, EjectedUnfairly, EjectedPhone }`
  - `class CustomerMood(GameConfig)`: `float Value` (0-100), `void Apply(MoodReason)`, `void Suffer(MoodReason problem, float dt)`, `int Stars`, `MoodReason StrongestReason`, `void ForceOneStar(MoodReason)`
  - `class DayReview`: `void Add(int customerId, int stars, MoodReason reason)`, `float Average`, `int Count`, `IReadOnlyList<(int stars, MoodReason reason)> PickComments(int count, Random rng)`

Etkiler: FastTicket +10, GotPopcorn +10, NoPopcorn -15, DirtyHall -10, FilmLate -3, FastFix +5, NeighbourEjected -10; `Suffer` saniyede -0,5.

- [ ] **Step 1: Testler**

```csharp
Patience_40s_AngryAfter20_ExpiredAt40
Mood_StartsAt70_FourStars
Stars_Boundaries            // 19.9→1, 20→2, 40→3, 60→4, 80→5
Suffer_ProjectorFor20Seconds_Loses10
Value_NeverLeaves0To100
StrongestReason_ReturnsLargestTotalImpact   // FastTicket(+10) ve 40 sn telefon(-20) → PhoneNearby
ForceOneStar_OverridesLaterApply            // sonrasında Stars hep 1
Review_SameCustomerTwice_KeepsFirstOnly
Review_Empty_AverageIs3                     // ertesi gün talebi değişmez
PickComments_PrefersDistinctReasons_AndNeverExceedsCount
```

- [ ] **Step 2:** Düştüklerini gör. **Step 3:** Yaz. **Step 4:** `failed=0` gör.
- [ ] **Step 5:** Commit: `feat: add patience, mood and review rules`

### Task 4: Sorun zamanlaması, tamir ve mısır doldurma

**Files:** Create: `Core/ProblemDirector.cs`, `Core/RepairGame.cs`, `Core/PopcornFill.cs`; Test: aynı adlarla

**Interfaces:**
- Produces:
  - `enum ProblemType { Projector, Spill, Phone }`
  - `class ProblemDirector(GameConfig, Random)`: `void BeginFilm(int day, int session)`, `ProblemType? Tick(float filmTime, int activeCount)`, `bool WarnSucceeds()` (%70), `float PhoneResumeDelay()` (10-20 sn)
  - `class RepairGame`: `float Needle` (0-1 arası gidip gelir, saniyede 1,2), yeşil bölge `0.40-0.60`, `int Hits`, `Tick(float)`, `bool Press()`, `bool IsDone` (3 isabet)
  - `class PopcornFill`: `float Fill`, `bool IsFull` (3 sn'de 1.0), `bool Tick(float dt)` — 1.25'i aştığı anda bir kez `true` (taştı), `Reset()`

- [ ] **Step 1: Testler**

```csharp
Film_CountsBySession_2_3_4                      // 200 farklı tohumla
Film_AllTimesBetween15And135_GapAtLeast15       // 200 farklı tohumla
Film_AtMostOneProjectorFailure
Day1Session0_IsExactlyOneSpillAndOnePhone
Tick_WhenTwoActive_HoldsProblemUntilOneCloses
Tick_HeldProblemPast135_IsDropped
Repair_ThreeGreenPresses_IsDone; Repair_MissKeepsHits
Popcorn_FullAt3s; Popcorn_OverflowsExactlyOnce; Popcorn_ResetEmpties
```

- [ ] **Step 2:** Düştüklerini gör. **Step 3:** Yaz. **Step 4:** `failed=0` gör.
- [ ] **Step 5:** Commit: `feat: add problem, repair and popcorn rules`

### Task 5: Kutu sahne, oyuncu ve aletler

**Files:** Create: `Editor/GreyboxBuilder.cs`, `Game/Player/*`, `Game/CinemaGame.cs`, `Input/Controls.inputactions`; Test: `PlayMode/PlayerTests.cs`

**Interfaces:**
- Produces:
  - `interface IInteractable { string PromptKey(Interactor who); void Interact(Interactor who); string AltPromptKey(Interactor who); void AltInteract(Interactor who); }` (boş anahtar = yazı yok)
  - `enum ToolType { None, Flashlight, Mop, Bucket, RepairKit }`
  - `class Hand`: `ToolType Held`, `bool TryTake(HeldTool)`, `void Drop()`; `class HeldTool`: `ToolType Type`, `void ReturnHome()`
  - `class CinemaGame`: `static CinemaGame Instance`, `GameConfig Config`, `DayFlow Flow`, `DayLedger Ledger`, `DayReview Review`, `bool InputLocked`
  - `GreyboxBuilder.Build()` — `Scenes/Cinema.unity`, prefablar ve NavMesh
- Prefab kuralı: kök nesne (davranış, çarpışma) + `Visual` adlı alt nesne (yalnızca görüntü).

- [ ] **Step 1: PlayMode testleri:** `Player_WalksForward_ChangesPosition`; `Hand_SecondTool_IsRefused`; `DroppedTool_DoesNotBlockNavMeshAgents` (aletler `Tool` katmanında, müşteriyle çarpışmaz); `ToolBelowFloor_ReturnsHome` (y < -2); `Tools_OutOfReach_ReturnHomeOnPhaseChange` (NavMesh'e 1,5 m'den uzaksa)
- [ ] **Step 2:** `GreyboxBuilder.Build()` yaz: tasarımın 4. bölümündeki yerleşim, 4x6 koltuk, depo rafında fener, paspas, tamir çantası; büfede sınırsız boş kova yığını. Müşteri kapsülü 1,7 m, kapı 1,2 x 2,2 m, koridor en az 1,4 m. Her tür nesnenin ayrı rengi olsun.
- [ ] **Step 3:** Oyuncu: yürüme 3,5 m/sn, koşma 5,5 m/sn, göz 1,6 m, etkileşim mesafesi 2,2 m. Tuşlar: WASD, Shift, `E` etkileşim, `F` ikinci etkileşim, sol tık kullan, `G` bırak, Esc duraklat.
- [ ] **Step 4:** `tools/unity.ps1 -Method Cinema.Editor.GreyboxBuilder.Build`, ardından PlayMode testleri — Expected: `failed=0`
- [ ] **Step 5:** Gişeden en uzak koltuğa koşu süresini ölçen test: `BoxOfficeToFarSeat_RunsIn7To9Seconds` (NavMesh yol uzunluğu / 5,5). Tutmazsa mekân ölçüsünü ayarla.
- [ ] **Step 6:** Commit: `feat: add greybox cinema and first person player`

### Task 6: Müşteri, sıra, bilet ve koltuk

**Files:** Create: `Game/Customers/*`, `Game/Stations/TicketDesk.cs`; Test: `PlayMode/CustomerTests.cs`

**Interfaces:**
- Produces:
  - `enum CustomerState { Entering, TicketQueue, PopcornQueue, WaitingDoor, GoingToSeat, Seated, Leaving }`
  - `class Customer`: `int Id`, `CustomerState State`, `CustomerMood Mood`, `bool HasTicket, WantsPopcorn, HasPopcorn`, `Seat Seat`, `void GiveTicket()`, `void Leave(bool writeReview)`
  - `class QueueLine`: `bool TryJoin(Customer)`, `Customer Front`, `void Remove(Customer)`
  - `class SeatMap`: `bool TryReserve(Customer, out Seat)`, `IEnumerable<Customer> Near(Vector3, float meters)`, `IEnumerable<Customer> Seated`
  - `class TicketDesk : IInteractable` — ilk `E` basar, ikinci `E` verir
  - `class CustomerSpawner`: `void BeginSession(int count)` — müşteriler gişe aşamasının ilk 60 saniyesine yayılır

- [ ] **Step 1: PlayMode testleri:** `TicketSold_AddsTenAndReservesSeat`; `TicketWithin15Seconds_AddsFastTicketMood`; `PatienceExpired_LeavesWithOneStarQueueTooLong`; `TicketAtSameFrameAsExpiry_NeverBothSellsAndLeaves` (satış sayısı + giden sayısı = 1, yorum ≤ 1); `BlockedCustomer_Recovers` (yol 5 sn kapalıysa yol yenilenir, 10 sn'de hedefe taşınır); `TwentyFourCustomers_AllGetDistinctSeats`
- [ ] **Step 2:** Düştüklerini gör. **Step 3:** Yaz. Müşterinin yarısı (seans başına yuvarlanarak) mısır ister. Başının üstündeki simge: bilet, mısır, kızgın.
- [ ] **Step 4:** PlayMode — `failed=0`. **Step 5:** Commit: `feat: add customers, queues and ticket desk`

### Task 7: Mısır, kapı, film ve tam seans

**Files:** Create: `Game/Stations/PopcornMachine.cs`, `HallDoor.cs`, `Projector.cs`, `LightSwitch.cs`, `FilmScreen.cs`, `Game/Problems/Dirt.cs`; Modify: `CinemaGame.cs`, `Customer.cs`, `GreyboxBuilder.cs`; Test: `PlayMode/SessionTests.cs`

**Interfaces:**
- Produces: `HallDoor.IsOpen`; `Projector.TryStart()`, `bool IsBroken`, `void Break()`; `FilmScreen.Show(bool playing)`; `LightSwitch.On`; `Dirt.Spawn(Vector3)`, `static IReadOnlyList<Dirt> All`, `bool InHall`, `void Clean(float dt)` (2 sn)

- [ ] **Step 1: PlayMode testleri:** `FullBucketToCustomer_AddsSixAndMood`; `Overflow_SpawnsDirtAndKeepsBucket`; `ProjectorStart_WithClosedDoor_IsRefusedWithMessage`; `FilmStart_TicketQueueLeaves_PopcornQueueGoesInWithoutPopcorn`; `FilmLateTick_LowersMoodOfSeatedOnly`; `SeatedWithDirtInHall_GetsDirtyHallOnce`; `FilmEnd_EveryoneReviewsOnceAndLeaves`; `CleanupDirt_StaysIntoNextSession`
- [ ] **Step 2:** Düştüklerini gör. **Step 3:** Yaz. Film başlayınca salon ışıkları söner; film bitince oyuncu düğmeden açar. Kapı her yeni gişe aşamasında kapalı başlar.
- [ ] **Step 4:** PlayMode — `failed=0`. **Step 5:** Commit: `feat: add popcorn, hall door and full film session`
- [ ] **Step 6: İlk oynama.** Task 13'teki `BuildScript.BuildWindows` metodunu burada oluştur, `Builds/Windows/CinemaSimulator.exe` üret. Geliştirici bir seans oynar: bilet, mısır ve yürüyüş hissi nasıl? Gelen yoruma göre sayılar `GameConfig` içinde ayarlanır.

### Task 8: Salon sorunları

**Files:** Create: `Game/Problems/ProblemRunner.cs`, `PhoneTalk.cs`, `UI/RepairPanel.cs`; Modify: `Projector.cs`, `Dirt.cs`, `Customer.cs`; Test: `PlayMode/ProblemTests.cs`

**Interfaces:**
- Consumes: `ProblemDirector`, `RepairGame`, `SeatMap.Near`
- Produces: `class ProblemRunner`: `int ActiveCount`, `void Start(ProblemType)`, `void Solve(ProblemType, object source)`, `void EndAll()`; `Customer.Warn()`, `Customer.Eject()`

- [ ] **Step 1: PlayMode testleri:** `BrokenProjector_HurtsEveryone_HalfPointPerSecond`; `Spill_HurtsOnlyWithin2Meters`; `PhoneTalker_HurtsNeighboursNotSelf`; `FixedWithin15Seconds_GivesFastFixToAffected`; `Repair_NeedsRepairKit`; `WarnSuccess_StopsForGood` / `WarnFail_ResumesWhenFewerThanTwoActive`; `EjectPhoneTalker_OneStar_NoRefund`; `EjectInnocent_OneStar_Refund_NeighboursLose10`; `FilmEndsDuringRepair_ClosesPanelAndUnlocksInput`
- [ ] **Step 2:** Düştüklerini gör. **Step 3:** Yaz. Dökülen mısır dolu bir koltuğun yanında, telefon rastgele oturan bir müşteride çıkar. Telefon ekranı karanlıkta küçük bir ışık verir. Projektör bozulunca perde kararır.
- [ ] **Step 4:** PlayMode — `failed=0`. **Step 5:** Commit: `feat: add projector, spill and phone problems`

### Task 9: Ekranlar, dil ve gün sonu

**Files:** Create: `Core/LocTable.cs`, `Game/Loc.cs`, `Resources/loc.csv` (`key,tr,en`), `UI/Hud.cs`, `DayEndPanel.cs`, `PausePanel.cs` ve UXML/USS dosyaları; Test: `LocTableTests.cs`, `PlayMode/UiTests.cs`

**Interfaces:**
- Produces: `LocTable.Parse(string csv)`, `string Get(string key, string lang)` (eksikse `#key`); `Loc.T(string key)`, `Loc.SetLanguage("tr"|"en")`, `event Loc.Changed`

- [ ] **Step 1: Testler:** `EveryKey_HasTurkishAndEnglish`; `Parse_HandlesQuotedCommas`; `EveryMoodReason_HasAtLeastTwoComments` (`comment.<Reason>.1`, `.2`; `None` dahil); `DayEnd_ShowsLedgerAndAverage`; `NextDay_UsesAverageForCustomerCount`; `Pause_StopsTimeAndFreesCursor_ResumeRestores`; `LanguageSwitch_UpdatesOpenScreens`
- [ ] **Step 2:** Düştüklerini gör. **Step 3:** Yaz.
  - **HUD:** nişangâh ve işlem yazısı, saat, gün/seans, para, eldeki eşya. Geciken film kırmızı yazılır.
  - **Gün sonu:** tasarımın 9. bölümündeki yerleşim, en fazla 3 yorum, "Sonraki gün".
  - **Duraklatma:** devam, dil, fare hassasiyeti, çıkış. İlk dil sistem dilidir; Türkçe değilse İngilizce.
  - **İlk gün ipuçları:** tek satırlık "Gişeye geç ve bilet kes", "Salon kapısını aç", "Filmi başlat", "Işıkları aç ve temizle".
- [ ] **Step 4:** EditMode ve PlayMode — `failed=0`. **Step 5:** Commit: `feat: add HUD, day summary and localisation`

### Task 10: Ses ve perde

**Files:** Create: `tools/make_sfx.py`, `Audio/*.wav`, `Game/AudioHub.cs`; Modify: `FilmScreen.cs`, `CREDITS.md`; Test: `PlayMode/AudioTests.cs`

**Interfaces:** Produces: `enum Sfx { TicketPrint, Cash, PopcornPour, Overflow, DoorOpen, ProjectorHum, ProjectorBreak, Boo, PhoneChatter, Grumble, Mop, RepairHit, RepairMiss, Applause }`; `AudioHub.Play(Sfx, Vector3)`, `AudioHub.Loop(Sfx, Transform)`

- [ ] **Step 1: Testler:** `EverySfx_HasClip`; `ActiveProblem_HasSpatialLoop_StopsWhenSolved`; `Pause_SilencesLoops`
- [ ] **Step 2:** Sesleri `make_sfx.py` ile kendimiz üretiriz (lisans derdi olmaz). Sorun sesleri 3 boyutlu, salonun her yerinden yönü anlaşılır.
- [ ] **Step 3:** Perdede üç uydurma film döner; her biri renkli şekillerden basit, hareketli bir sahne: uzay, aşk, canavar.
- [ ] **Step 4:** PlayMode — `failed=0`. **Step 5:** Commit: `feat: add sounds and fake films`

### Task 11: Biletsiz giren (süre uzarsa çıkarılır)

**Files:** Create: `Game/Problems/Sneaker.cs`; Modify: `CustomerSpawner.cs`; Test: `PlayMode/SneakerTests.cs`

**Interfaces:** Produces: `Customer.IsSneaker`, `Sneaker.SellTicketAtDoor()`, `Sneaker.HidesFace`

- [ ] **Step 1: Testler:** `AtMostOnePerSession_AndNoneOnDay1Session0`; `FullHouse_NoSneaker`; `CaughtBeforeSeat_PaysTenAndActsNormal`; `FlashlightOnSneaker_HidesFace_NormalCustomerDoesNot`; `EjectSneaker_NoReviewNoRefund`; `Sneaker_NotCountedInActiveProblems`
- [ ] **Step 2:** Düştüklerini gör. **Step 3:** Yaz. Seans başına %60 olasılık, kapı açıldıktan sonra yarım hızda yürür. Fener ışığı 8 m ve 15 derece içindeyken yüzünü saklar.
- [ ] **Step 4:** PlayMode — `failed=0`. **Step 5:** Commit: `feat: add ticketless sneaker`

### Task 12: Asset alma hattı

İlk asset hazır olduğunda öne alınabilir; yalnızca Task 5'e bağlıdır.

**Files:** Create: `Editor/VisualImporter.cs`, `docs/asset-listesi.md`; Modify: `GreyboxBuilder.cs`; Test: `EditMode/VisualImporterTests.cs`

**Interfaces:** Produces: `VisualImporter.ImportFolder(string sourceFolder)` (batch'te `-assetSource "<klasör>"`), `static List<string> Validate(GameObject model, string assetName)`; `GreyboxBuilder`, `Art/Models/<Ad>.fbx` varsa kutu yerine onu `Visual` yapar.

- [ ] **Step 1: Testler:** `Validate_Reports_WrongScale` (beklenen boyuttan %25'ten fazla sapma); `Validate_Reports_PivotNotAtBase`; `UnknownName_IsReportedNotImported`; `MissingModel_KeepsGreybox`; `ModelSwap_KeepsColliderAndScripts`
- [ ] **Step 2:** Düştüklerini gör. **Step 3:** Yaz. Müşteri FBX'i Humanoid olarak alınır; kliplerin adları `Idle, Walk, Sit, SitIdle, StandUp, Eat, Angry, PhoneSit, Sneak`. Eksik klip raporlanır, yerine `Idle` oynar.
- [ ] **Step 4:** `docs/asset-listesi.md`: her assetin adı, beklenen ölçüsü (m) ve sırası, tasarımın 11. bölümüne göre. Bu dosya Blender oturumuna verilir.
- [ ] **Step 5:** EditMode — `failed=0`. Commit: `feat: add asset import pipeline`

### Task 13: Tam gün testi, performans ve teslim

**Files:** Create: `Tests/PlayMode/FullDayTests.cs`, `docs/oyun-testi.md`; Modify: `Editor/BuildScript.cs`

- [ ] **Step 1: Testler:** Oyuncunun yerine geçen, aynı genel metotları çağıran bir bot iki gün oynar (`Time.timeScale = 8`, 5 farklı tohum).

```csharp
TwoDays_FinishWithoutErrors
EverySession_EndsWithNoCustomerLeftInside
Ledger_MatchesCountedSales            // bilet, iade, mısır ve kova ayrı sayılır
Reviews_EqualCustomersMinusSneakers
IdlePlayer_WholeDay_ReachesSummary    // hiç bilet satmayan ama filmi başlatan oyuncu
```

- [ ] **Step 2:** Çıkan hataları düzelt, bütün testler — `failed=0`.
- [ ] **Step 3:** Windows sürümü üret. `-perf` argümanı: 24 oturan müşteri ve 2 aktif sorunla 60 sn ölçer, ortalama ve %1 en düşük FPS'i günlüğe yazar. Expected: 1080p'de ortalama ≥ 60.
- [ ] **Step 4:** `docs/oyun-testi.md`: 3-5 kişilik test için tek sayfa. Yardım edilmeyecek; not alınacaklar: nerede takıldı, ne zaman güldü, ne zaman sıkıldı, ikinci güne kendi isteğiyle geçti mi.
- [ ] **Step 5:** Geliştirici tam gün oynar; tasarımın 13. bölümündeki altı madde tek tek işaretlenir.
- [ ] **Step 6:** Commit: `feat: first playable build`. `main` dalına birleştirme geliştiricinin onayıyla yapılır.
