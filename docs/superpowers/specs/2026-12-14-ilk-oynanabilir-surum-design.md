# Sinema Simulator: İlk Oynanabilir Sürüm Tasarımı

Tarih: 2026-12-14
Durum: onaylandı (2026-12-14)

**[Öneri]** işaretli maddeler konuşmada senden gelmedi; Claude'un kararıdır, değiştirilebilir. Bütün sayılar başlangıç değeridir ve oynayarak ayarlanacaktır.

## 1. Amaç

Birinci şahıs 3D bir sinema işletme oyunu. Oyuncu bilet satar, müşterileri film izletir ve salonda çıkan sorunları kendi eliyle çözer.

- **Neden:** Steam'de yayınlamak, reklamını yapmak ve para kazanmak.
- **Başarı:** Oynanış akıcı ve eğlenceli olunca yayın aşamasına geçilir.
- **Bu sürümün tek sorusu:** Temel döngü eğlenceli mi?

**Nasıl ölçeceğiz [Öneri]:** Oyunu bilmeyen 3-5 kişiye oynatırız. Çoğu ilk günü yardım almadan bitirip kendi isteğiyle ikinci güne başlıyorsa sonraki aşamaya geçeriz.

## 2. Kapsam

**Var:** tek salon, gişe, mısır büfesi, projeksiyon odası, temizlik, 4 sorun türü, gün sonu hesabı, Türkçe ve İngilizce metin.

**Yok, sonraki sürümlerde:** film seçimi, fiyat ve seans ayarı, stok, kayıt, personel, yeni salonlar, yükseltme, dekorasyon, özel geceler, içecek.

**Hiç planlanmayan [Öneri]:** co-op ve çok oyunculu.

**Kaçınılacaklar:**
- Oyuncunun boş boş beklediği uzun anlar.
- Oyuncunun yetişmesinin imkânsız olduğu, haksız hissettiren yığılmalar.
- Gerçek film adı, afişi veya markası kullanmak.

## 3. Yaklaşımlar

| Yol | Artısı | Eksisi |
|---|---|---|
| **Önce kutularla (seçildi)** | Eğlence en erken test edilir, boşa model yapılmaz | Başta çirkin görünür |
| Önce assetler | İlk günden güzel görünür | Oynanış değişirse modeller çöpe gider |
| Valley of Wizards üstüne | Hazır kod var | Gereksiz çok oyunculu altyapı taşır |

Kullanıcı birinci yolu seçti.

## 4. Mekân

```
┌───────────────────────────────┐
│             PERDE             │
│      SALON: 4 sıra x 6        │
│         = 24 koltuk           │
├────────┬──────────────────────┤
│PROJEK- │     salon kapısı     │
│SİYON   │                      │
├────────┤       FUAYE          │
│ DEPO   │                      │
│(aletler)│  GİŞE       BÜFE    │
└────────┴───── giriş ──────────┘
```

Gişeden salonun en uzak köşesine koşarak yaklaşık 8 saniyede varılır. **[Öneri]**

## 5. Bir gün

Bir günde 3 seans vardır ve gün yaklaşık 15 dakika sürer. Müşteri sayısı seanslara göre artar: 6, 10, 14. Gişeye ve büfeye tek kişi baktığı için daha fazlası ilk sürümde yetişilmez olur. **[Öneri]**

| Aşama | Süre | Oyuncu ne yapar | Nasıl biter |
|---|---|---|---|
| Gişe açık | 90 sn | Bilet keser, mısır verir, kapıyı açar | Oyuncu filmi başlatır |
| Film | 150 sn | Salonda dolaşır, sorun çözer | Film biter |
| Seans arası | 60 sn | Işıkları açar, salonu temizler | Sonraki gişe açılır |
| Gün sonu | sınırsız | Hesabı okur | "Sonraki gün" düğmesi |

- Film saati gelince otomatik başlamaz. Oyuncu projeksiyon odasında başlatır; gecikilen her 10 saniye içerideki herkesin memnuniyetinden 3 düşürür. Erken de başlatılabilir.
- Film başlayınca gişe kapanır, sıradaki müşteriler gider.
- Seans arasında temizlenmeyen pislik kalır ve sonraki seansın müşterilerini rahatsız eder.
- Para bu sürümde skordur; harcanacak yer 2. ve 3. aşamada gelir.

## 6. Oyuncu

- Yürüme, koşma, bakma, etkileşim (`E`), eldekini kullanma (sol tık), eldekini bırakma (`G`). Eğilme ve zıplama yok.
- Elde aynı anda **tek eşya** olur: fener, paspas, mısır kovası veya tamir çantası. Aletler depodan alınır, her yere bırakılabilir.
- Bakılan nesnenin üstünde ne yapılacağı yazar: "Bilet ver", "Tamir et".
- Film sırasında salon karanlıktır; fener bu yüzden önemlidir.
- Can ve ölüm yoktur. Oyun kaybedilmez, kötü gün düşük puanla biter. **[Öneri]**

**İşlerin yapılışı**

| İş | Nasıl |
|---|---|
| Bilet kesme | Gişede müşteriye `E`, bilet basılır, tekrar `E` ile verilir |
| Mısır | Boş kova al, makinenin altında sol tıkı basılı tut, dolunca bırak, müşteriye ver. Fazla tutarsan taşar ve yere dökülür |
| Temizlik | Paspasla kirin üstünde sol tıkı 2 sn basılı tut |
| Tamir | Tamir çantasıyla zamanlama oyunu: ibre yeşile gelince bas, 3 isabet. Iskalamak yalnızca zaman kaybettirir |
| Uyarma / atma | Müşteriye bak, "Uyar" (`E`) veya "Dışarı çıkar" (`F`) |

## 7. Müşteri

**Akış:** girer → gişe sırası → (yarısı) büfe sırası → kapı açılana kadar fuayede bekler → koltuğuna oturur → izler → çıkar ve puan verir.

- **Sabır:** Her sırada 40 saniye. Yarısı geçince sinirlenir, bitince gider. Büfede sabrı biten müşteri mısırsız salona geçer.
- **Memnuniyet:** 0-100 arası, 70 ile başlar.

| Olay | Etki |
|---|---|
| Biletini 15 sn içinde almak | +10 |
| Mısırını almak | +10 |
| Mısırını alamamak | -15 |
| Çözülmemiş sorundan etkilenmek | saniyede -0,5 (sorun başına) |
| Kirli salona oturmak | -10 |
| Sorunun 15 sn içinde çözülmesi | etkilenenlere +5 |

- **Puan:** 0-19 bir yıldız, 20-39 iki, 40-59 üç, 60-79 dört, 80-100 beş. Biletini alamadan giden müşteri bir yıldız verir.
- Günün ortalaması ertesi günün müşteri sayısını belirler: 3 yıldız aynı, her tam yıldız farkı %15. Bir seans en fazla 24 kişi alır.

## 8. Sorunlar

| Sorun | Nasıl fark edilir | Kimi etkiler | Çözüm |
|---|---|---|---|
| **Projektör arızası** | Perde kararır, salon yuhalar | Herkesi | Projeksiyon odasında tamir |
| **Dökülen mısır** | Yerde kir, müşteri söylenir | Yakındaki koltukları | Paspas |
| **Telefonla konuşan** | Konuşma sesi, karanlıkta ekran ışığı | Yakındaki koltukları | Uyar veya çıkar |
| **Biletsiz giren** | Gişeye uğramadan kapıya sinsice yürür; salonda fener tutulunca yüzünü saklar | Kimseyi; bilet geliri kaçar | Çıkar, ya da kapıda yakala ve bilet sat |

**Seçimin bedeli**
- Telefoncuyu uyarınca %70 susar, %30 kısa süre sonra yeniden başlar. Çıkarınca sorun kesin biter ama kendisi bir yıldız verir.
- Suçsuz birini çıkarırsan o kişi bir yıldız verir, bilet parası iade edilir ve yanındakiler 10 memnuniyet kaybeder.

**Sıklık [Öneri]**
- Film başına sorun sayısı seanslara göre 2, 3, 4. Biletsiz giren gişe aşamasında gelir, bu sayıya dahil değildir ve seans başına en fazla bir tanedir.
- Aynı anda en fazla 2 sorun çıkar ve aralarında en az 15 saniye olur. Filmin ilk ve son 15 saniyesinde sorun çıkmaz.
- İlk günün ilk seansı öğreticidir: yalnızca bir dökülen mısır ve bir telefoncu.

Biletsiz giren en son yapılır; iş uzarsa ilk ondan vazgeçilir.

## 9. Gelir ve gün sonu

Bilet 10 $, mısır 6 $. Günlük sabit gider 120 $, dolan her mısır kovası 1 $. **[Öneri]**

```
┌────────── 1. GÜN BİTTİ ──────────┐
│ Bilet geliri              280 $  │
│ Mısır geliri               78 $  │
│ Giderler                 -133 $  │
│ KAZANÇ                    225 $  │
│                                  │
│ Puan  ★★★★☆  3,9                │
│ "Projektör bozuldu ama hemen     │
│  düzeldi, mısır efsane!"         │
│ "Yanımdaki tüm film konuştu."    │
│                                  │
│            [ Sonraki gün ]       │
└──────────────────────────────────┘
```

Yorumlar müşterinin gerçekten yaşadığı olaylardan seçilir. Böylece oyuncu neyi iyi, neyi kötü yaptığını görür.

## 10. Görünüm ve ses

- Hedef tarz KayKit benzeri: sade, düşük poligon, düz renkler, büyük kafalı karakterler. Modeller Blender oturumunda yapılır, özgün olur.
- Başta her şey renkli kutu ve kapsüldür. Müşterinin durumu başının üstündeki simgeyle gösterilir.
- Perdede uydurma film için basit, hareketli renkli sahneler döner.
- Sorunların sesi başından itibaren vardır, çünkü oyuncu sorunu çoğu zaman önce duyar. Geçici sesler yalnızca ticari kullanıma açık lisanslı olur ve kaynakları `CREDITS.md` dosyasına yazılır.

## 11. Assetlerin oyuna girişi

Kullanıcı bitmiş assetlerin klasörünü gösterir, Claude oyuna alır ve test eder.

- Oyundaki her nesnede davranış ile görüntü ayrıdır. Kutuyu modelle değiştirmek davranışı etkilemez.
- Eşya başına bir FBX, İngilizce ve sabit ad (`Seat`, `Projector`, `PopcornMachine`). 1 birim = 1 metre. Pivot taban ortasında, kapılarda menteşede.
- Müşteri yaklaşık 1,7 m, Unity Humanoid rig. Oyuncu için ayrı kol modeli.
- Her teslimde bakılacaklar: ölçek, yön, pivot, malzeme, animasyon ve koltuğa oturuş.

**Asset sırası [Öneri]:** temel müşteri → koltuk → gişe ve kasa → mısır makinesi ve kova → projektör → paspas, fener, tamir çantası → yapı parçaları → oyuncu kolları.

**Animasyonlar:** bekleme, yürüme, oturma, oturarak izleme, kalkma, yeme, kızma, oturarak telefonla konuşma, sinsi yürüme.

## 12. Teknik kararlar [Öneri]

- Unity 6000.3.29f1 (kurulu sürüm), URP, C#, Input System, AI Navigation.
- Yeni ve temiz proje: `Cinema Simulator/Game`. Sürüm takibi için git.
- Gün akışı, memnuniyet, para ve sorun zamanlaması Unity sahnesinden bağımsız C# sınıflarıdır ve otomatik testleri vardır.
- Bütün denge sayıları tek yerden ayarlanır, koda gömülmez.
- Metinler koda yazılmaz, baştan Türkçe ve İngilizce tablodan okunur.
- Hedef: geliştirme bilgisayarında (RTX 4050) 24 müşteriyle 1080p'de en az 60 FPS.

## 13. Bitti sayılması için

1. Bir gün baştan sona, hata vermeden ve takılmadan oynanır; ikinci gün başlar.
2. Dört sorun da çıkar, fark edilir ve çözülür (biletsiz giren çıkarıldıysa üç).
3. Hiçbir müşteri yolda veya kapıda sıkışıp kalmaz.
4. Gün sonu hesabı ve puan, o gün yaşananlarla tutarlıdır.
5. Windows sürümü Unity olmadan açılır.
6. 1. bölümdeki oyuncu testi yapılmaya hazırdır.

## 14. Yapana bırakılanlar

Kod yapısı, ekran yerleşiminin ayrıntıları, tam mekân ölçüleri, simgeler, yorum metinleri ve geçici seslerin seçimi.

## 15. Sonraki aşamalar

2. **Yönetim:** film seçimi ve pazarlığı, seans ve fiyat ayarı, stok, kayıt.
3. **Büyüme:** personel, yeni salonlar, yükseltme, dekorasyon.
4. **Yayın:** özel geceler, cila, Steam sayfası, ücretsiz demo, tanıtım videoları.

Her aşamanın kendi tasarımı yazılır. Steam sayfası, oynanış test edilip görsel kimlik oturunca erkenden açılır; istek listesi toplamak zaman ister.
