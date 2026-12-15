# Asset listesi

15 Aralık 2026 teslimatı: kod hazır, asset kopyalama/import ve sahne üretimi conductor tarafından yapılacak. Aşağıdaki eski “bitti” durumları önceki teslimata aittir; yeni dosyalar bu görevde kopyalanmadı.

Yeni müşteri sözleşmesi: aynı iskelette `Customer_Hoodie`, `Customer_Ponytail`, `Customer_Curly`, `Customer_Cap`, `Customer_Elder`, `Customer_Bob`; doğarken yalnızca biri açık. A-J görünüm, Elder için E/J. Her gövdede Happy, Angry, Sad, Surprised, Bored, Blink, MouthOpen zorunlu. Eski dokuz klibe IdleCarry, WalkCarry, Take, IdleImpatient, WalkAngry, LaughSit, ClapSit, ScaredSit, AnnoyedSit eklendi; 18 klibin herhangi biri eksikse import engellenir. Customer_Mesh artık kullanılmaz.

PlayerArms: Generic, kamera altında sıfır konum/dönüş, HandAnchor korunur. Empty, HoldFlashlight, HoldMop, MopUse, HoldRepairKit, Repair, HoldBucket, PourBucket, GiveBucket, Interact zorunlu. Yerleşimler ve süreler kaynak README’lerinden alınır.

| Yeni/değişen dosya | G x D x Y (m) / pivot | Bu görevde bağlantı |
|---|---|---|
| CashDrawer | README boyut belirtmiyor; kasayla aynı kök | kasadan ayrı; +Z .16 m, .15/.5/.25 s |
| Flashlight | .09 x .31 x .09, taban orta | model, lens (.0,.045,.16) |
| Mop | .30 x 1.22 x .09, taban orta | model ve kol tutuşu |
| RepairKit | .35 x .16 x .25, taban orta | model ve kol tutuşu |
| HallDoor | 1.19 x .18 x 2.18, alt menteşe | tablo; bağlantı sonraki görev |
| LightSwitch | .15 x .07 x .25, taban orta | tablo; bağlantı sonraki görev |
| DoorFrame | 1.56 x .39 x 2.35, taban orta | tablo |
| LightSwitchToggle | .05 x .04 x .10 | tablo |
| ToolShelf | 5.20 x .60 x 1, taban orta | tablo |
| QueueRope | .30 x 5 x 1, taban orta | tablo |
| Bench | .49 x 1.98 x .45, taban orta | tablo |
| Plant | .73 x .76 x 1.15, taban orta | tablo |
| PosterFrame | 1.20 x .05 x 1.70, orta | tablo |
| PosterArt | 1.10 x 1.60 düzlem, orta | tablo |
| HallSign | 1.40 x .11 x .50, orta | tablo |
| EntranceSign | 4.26 x .86 x .97 | tablo |
| Poster_Space/Love/Monster/Desert.png | ayrı poster dokuları | tablo |
| CinemaProps.png | güncellenmiş ortak palet | conductor import edecek |

URP üretimi: Shadow Distance 25, Cascade Count 4. PlayerArms katmanı, oyuncunun kollarını ve tuttuğu eşyayı Render Objects ile dünya derinliğinin üstüne çizer; diğer kameralar kol görselini çizmez. Tezgâh/duvar yakınında ve HUD üstünde görsel kontrol conductor’da.

Blender oturumuna verilir. Ölçüler metre, "G x D x Y" = genişlik (x) x derinlik (z) x yükseklik (y). 1 birim = 1 metre.
Yön: eşyanın önü **+Z**. Gişe ve büfede +Z çalışan (oyuncu) tarafıdır, -Z müşteri tarafı.
Pivot: aksi yazılmadıkça **taban ortası**. Kapıda menteşe.
Dosya adı tablodaki ad olmalı (büyük/küçük harf dahil). Oyun adı tabloda olmayan dosyayı almaz ve "unknown" diye bildirir.

Teslim: `Customer/` ve `Props/` klasörleri. Oyuna alma: `tools/unity.ps1 -Method Cinema.Editor.VisualImporter.ImportFromCommandLine -ExtraArgs '-assetSource','<klasör>'`. Aynı komut güncellemede de çalışır.
Tablonun kodu: `Scripts/Editor/VisualImporter.cs` (`Table`). Yeni ad eklemek orada bir satırdır.

Durum: **bitti** = oyunda kullanılıyor, **sırada** = henüz yok.
Güncellemede: doğrulamadan geçmeyen yeni dosya oyuna girmez. Eski dosya geri konur (ilk teslimse kaldırılır), oyun kutuyu ya da eski modeli kullanmaya devam eder ve komut hata koduyla biter. Eksik klip sadece uyarıdır: model kullanılır, o klip yerine Idle oynar.

## Müşteri (sıra 1)

| Ad | Ölçü | Pivot ve yön | Durum |
|---|---|---|---|
| Customer | boy 1.69, T-pozunda 1.60 x 0.50 (kollar yanda yaklaşık 0.85) | iki ayağın arası, yerde, önü +Z | bitti |
| Customer_A ... Customer_E | 256 x 256 doku, aynı model, 5 görünüm | | bitti |

Humanoid rig, 9 klip: Idle, Walk (0.99 m/s), Sit, SitIdle, StandUp, Eat, Angry, PhoneSit, Sneak. Hepsi yerinde, kök hareketi yok.
`LeftHandSlot` ve `RightHandSlot` kemikleri olmalı. Sneak henüz oyunda kullanılmıyor.

## Eşyalar (hepsi `CinemaProps.png` dokusunu paylaşır)

| Ad | Ölçü G x D x Y | Yerine geçtiği | Sıra | Durum |
|---|---|---|---|---|
| Seat | 0.81 x 0.64 x 0.90 (minder üstü 0.35) | Seat/Visual | 2 | bitti |
| TicketDesk | 3.30 x 0.90 x 1.05 | TicketDesk/Visual | 3 | bitti |
| CashRegister | 0.48 x 0.46 x 0.42 | gişe üstü, (0.62, 1.05, 0.05) | 3 | bitti |
| TicketPrinter | 0.34 x 0.32 x 0.25 | gişe üstü, (-0.80, 1.05, 0.05) | 3 | bitti |
| Ticket | 0.10 x 0.01 x 0.17, dik, pivot alt orta | yazıcıdan çıkar, (-0.80, 1.10 -> 1.215, 0.142) | 3 | bitti |
| PopcornMachine | 2.10 x 0.90 x 1.90 | PopcornMachine/Visual | 4 | bitti |
| Bucket | 0.30 x 0.30 x 0.28 (içi boş) | Bucket/Visual; müşterinin elinde de bu | 4 | bitti |
| PopcornFill | birim ölçü, kodda (0.236, 0.22, 0.236) | Bucket/Content | 4 | bitti |
| BucketStack | 0.50 x 0.53 x 0.90 | BucketStack/Visual | 4 | bitti |
| PopcornSpill | 0.77 x 0.66 x 0.05 | Dirt/Visual | 4 | bitti |
| Projector | 0.88 x 0.73 x 1.63, mercek +Z | Projector/Visual | 5 | bitti |
| ProjectorReel | çap 0.37, pivot mil merkezi | projektörün iki makarası, film sürerken döner, bozulunca durur | 5 | bitti |
| FilmScreen | 8.17 x 0.11 x 4.17 | FilmScreen çerçevesi | 7 | bitti |
| FilmSurface | 8 x 4 düzlem | FilmScreen yüzeyi (kendi malzemesi), film dik ve aynasız görünür | 7 | bitti |
| HallPanel | 1.96 x 0.08 x 3.20, pivot duvar yüzünde alt orta | salon yan duvar ses paneli (y = 1.0) | 7 | bitti |
| HallWallLight | 0.10 x 0.07 x 0.60 | salon duvar ışığı (y = 2.2), parlak malzeme | 7 | bitti |
| Mop | 0.30 x 1.25 x 0.12, uzun yön Z | Mop/Visual | 6 | sırada |
| Flashlight | 0.09 x 0.26 x 0.09, uzun yön Z | Flashlight/Visual | 6 | sırada |
| RepairKit | 0.35 x 0.15 x 0.26 | RepairKit/Visual | 6 | sırada |
| HallDoor | 1.20 x 0.10 x 2.20, pivot menteşede (x = 0 kenar) | HallDoor/Visual | 7 | sırada |
| LightSwitch | 0.15 x 0.04 x 0.25 | LightSwitch/Visual | 7 | sırada |

Salon yüzeyleri (duvar #2E3037, zemin #26272D, tavan #1A1B1F) ve ışıklar oyunda kodla kurulur, ayrı model değildir. Perde iptal edildi, projeden kaldırıldı.

## Sonraki

Yapı parçaları (duvar, kapı çerçevesi, tavan) ve oyuncu kolları. Ad ve ölçü kararlaştırılınca tabloya eklenir.
