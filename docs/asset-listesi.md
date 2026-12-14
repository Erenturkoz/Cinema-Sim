# Asset listesi

Blender oturumuna verilir. Ölçüler metre, "G x D x Y" = genişlik (x) x derinlik (z) x yükseklik (y). 1 birim = 1 metre.
Yön: eşyanın önü **+Z**. Gişe ve büfede +Z çalışan (oyuncu) tarafıdır, -Z müşteri tarafı.
Pivot: aksi yazılmadıkça **taban ortası**. Kapıda menteşe.
Dosya adı tablodaki ad olmalı (büyük/küçük harf dahil). Oyun adı tabloda olmayan dosyayı almaz ve "unknown" diye bildirir.

Teslim: `Customer/` ve `Props/` klasörleri. Oyuna alma: `tools/unity.ps1 -Method Cinema.Editor.VisualImporter.ImportFromCommandLine -ExtraArgs '-assetSource','<klasör>'`. Aynı komut güncellemede de çalışır.
Tablonun kodu: `Scripts/Editor/VisualImporter.cs` (`Table`). Yeni ad eklemek orada bir satırdır.

Durum: **bitti** = oyunda kullanılıyor, **teslim edildi** = oyuna alındı ama henüz bağlanmadı, **sırada** = henüz yok.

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
| PopcornMachine | 2.10 x 0.90 x 1.90 | PopcornMachine/Visual | 4 | teslim edildi |
| Bucket | 0.30 x 0.30 x 0.28 (içi boş) | Bucket/Visual; müşterinin elinde de bu | 4 | bitti (müşteri elinde), teslim edildi (oyuncu aleti) |
| PopcornFill | birim ölçü, kodda (0.236, 0.22, 0.236) | Bucket/Content | 4 | bitti (müşteri elinde), teslim edildi (oyuncu aleti) |
| BucketStack | 0.50 x 0.53 x 0.90 | BucketStack/Visual | 4 | teslim edildi |
| PopcornSpill | 0.77 x 0.66 x 0.05 | Dirt/Visual | 4 | teslim edildi |
| Projector | 0.88 x 0.73 x 1.63, mercek +Z | Projector/Visual | 5 | teslim edildi |
| ProjectorReel | çap 0.37, pivot mil merkezi | projektörün iki makarası | 5 | teslim edildi |
| FilmScreen | 8.31 x 0.15 x 4.31 | FilmScreen çerçevesi | 7 | teslim edildi |
| FilmSurface | 8 x 4 düzlem, yüzü -Z | FilmScreen yüzeyi (kendi malzemesi) | 7 | teslim edildi |
| ScreenCurtains | 11.70 x 0.36 x 5.48 | süs: perde, saçak, kaide | 7 | teslim edildi |
| Mop | 0.30 x 1.25 x 0.12, uzun yön Z | Mop/Visual | 6 | sırada |
| Flashlight | 0.09 x 0.26 x 0.09, uzun yön Z | Flashlight/Visual | 6 | sırada |
| RepairKit | 0.35 x 0.15 x 0.26 | RepairKit/Visual | 6 | sırada |
| HallDoor | 1.20 x 0.10 x 2.20, pivot menteşede (x = 0 kenar) | HallDoor/Visual | 7 | sırada |
| LightSwitch | 0.15 x 0.04 x 0.25 | LightSwitch/Visual | 7 | sırada |

## Sonraki

Yapı parçaları (duvar, kapı çerçevesi, tavan) ve oyuncu kolları. Ad ve ölçü kararlaştırılınca tabloya eklenir.
