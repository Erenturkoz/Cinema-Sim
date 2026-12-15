# Sinema Simulator: Büyüme ve Kayıt Tasarımı

Tarih: 2026-12-15
Durum: onaylandı (2026-12-15)

Yönü ("çalışan patron") ve dükkân listesini kullanıcı onayladı. **[Öneri]** işaretli maddeler Claude'un kararıdır. Sayılar başlangıç değeridir, oynayarak ayarlanır. İlk sürümün tasarımı geçerlidir; burada yalnızca değişenler yazar.

## 1. Amaç

Kazanılan para sinemayı gözle görülür biçimde büyütür, ilerleme saklanır. Oyuncu gün bitince "bir gün daha" demelidir.

**Başarı [Öneri]:** Oyunu ilk kez oynayan 3-5 kişinin çoğu kendi isteğiyle 3. güne başlar ve en az bir şey satın alır.

**İlke:** Oyuncu hep sahadadır. Çalışanlar tekrar eden işi alır, krizler (projektör, film sırasında dökülen mısır, telefoncu, biletsiz giren) oyuncuda kalır.

## 2. Kapsam

**Var:** kasa, gün sonunda dükkân, 5 yükseltme, 2 çalışan, otomatik kayıt, basit açılış ekranı.

**Yok:** film seçimi, fiyat ayarı, stok, ikinci salon, dekorasyon, kredi, birden çok kayıt yeri, çalışan geliştirme.

**Kaçınılacaklar:** oyuncuyu seyirciye çeviren otomasyon; kötü bir gün yüzünden toparlanamayan oyun; hissedilmeyen yükseltme.

## 3. Yaklaşımlar

| Yol | Artısı | Eksisi |
|---|---|---|
| **Çalışan patron (seçildi)** | Oyunun eğlenceli kısmı korunur, var olan işlerin üstüne kurulur | Strateji az |
| Koltuğunda patron | Daha derin yönetim | Elle yapılan işler, yani bugünkü oyun, geri planda kalır |

Alışveriş yeri için gün sonu ekranı seçildi. Fuayede gezilen bir bilgisayar daha hoş olurdu ama gün içinde zaman baskısı varken kullanılmaz. **[Öneri]**

## 4. Kasa

- Yeni oyun 0 $ ile başlar. Gün sonunda günün kazancı kasaya eklenir.
- Zarar edilen gün kasadan düşer, kasa 0 $ altına inmez. Oyun kaybedilmez. **[Öneri]**
- Gün bitince yerde kalan her kir için 5 $ gece temizliği kesilir ve sabah sinema temiz başlar. Bugün kir ertesi güne kalıyor; bu kural hem son seansın temizliğini anlamlı tutar hem kaydı basitleştirir. **[Öneri]**

Bugünkü kurallarla bir gün 3 yıldızda 255 $, 4,5 yıldızda 330 $ kazandırır.

## 5. Dükkân

Gün sonu hesabından sonra "Dükkân" düğmesiyle açılır. Her satırda ad, tek cümlelik etki, fiyat ve düğme vardır. Parası yetmeyenin ne kadar eksiği olduğu yazar. Alınan şey ertesi sabah sinemada görünür ve çalışır. Satış ve geri alma yoktur. Sıra zorunlu değildir.

| Yükseltme | Fiyat | Etki |
|---|---|---|
| Hızlı mısır makinesi | 300 $ | Kova 3 sn yerine 1,5 sn'de dolar |
| Dış tabela ve afişler | 450 $ | Her seansın temel müşterisi +3 |
| Sağlam projektör | 600 $ | Arıza seçilme olasılığı yarıya iner, tamir 3 yerine 2 isabet ister |
| Rahat koltuklar | 900 $ | Müşteri memnuniyeti 70 yerine 75 ile başlar |
| 5. sıra | 1.200 $ | +6 koltuk ve her seansın temel müşterisi +6 |

- **5. sıra neden müşteri de getirir:** Hesapta, yalnız koltuk eklemek hiçbir şey değiştirmiyordu; 24 koltuk zaten dolmuyor.
- Müşteri artışı puan çarpanından önce eklenir. 1. günün öğretici seansı değişmez.
- 5. sıra perdeye yakın boş alana, en öne kurulur. Müşteri yolları ve yürüme alanı bu sıra varken de yokken de çalışır.

**Beklenen hız** (çalışanlar 3. ve 5. gün dolayında tutulursa): ilk yükseltme 1-2. gün, hepsi 11-15. gün.

## 6. Çalışanlar

| Çalışan | Günlük | Ne yapar | Ne yapmaz |
|---|---|---|---|
| Gişe görevlisi | 80 $ | Gişe açıkken bilet keser, müşteri başına 3 sn (oyuncudan yavaş) | Mısır vermez, kapı açmaz |
| Temizlikçi | 60 $ | Gişe ve seans arası aşamalarında fuaye ve salondaki kirleri siler, kir başına 4 sn | Film sırasında çalışmaz, bekler |

- Dükkândan tutulur ve bırakılır; karar ertesi sabah geçerli olur.
- Maaş sabah kasadan peşin kesilir, o günün hesabında "Maaşlar" satırında görünür. Kasa yetmezse çalışan o gün gelmez ve oyuncuya söylenir; para yetince kendiliğinden döner. **[Öneri]**
- İki maaşa birden yetmiyorsa önce gişe görevlisi gelir. **[Öneri]**
- Oyuncu gişede yine bilet kesebilir. Aynı anda tek bilet basılır; kim başladıysa o bitirir.
- Çalışana uyarma ve çıkarma uygulanmaz, çalışan puan vermez, müşteri sayılmaz.

## 7. Kayıt

- Tek kayıt vardır. Gün sonu hesabı açılınca, her alışverişten sonra ve "Sonraki gün"e basınca kendiliğinden yazılır.
- Gün ortasında çıkılırsa o gün baştan oynanır. Duraklatma ekranındaki çıkışta bu açıkça yazar.
- Saklananlar: sürüm numarası, gün, kasa, önceki günün puanı, yükseltmeler, çalışanlar, gösterilmiş ipuçları. Dil, ses ve fare ayarı bugünkü yerinde kalır.
- Yazma yarıda kesilirse eski kayıt bozulmaz; bir önceki kayıt yedek olarak durur. Kayıt okunamazsa yedek denenir. O da okunamazsa oyuncuya söylenir, bozuk dosya silinmez, yeni oyun açılır.
- Gün sonu ekranında çıkılırsa oyun aynı gün sonu ekranından devam eder; kazanç ikinci kez eklenmez.

## 8. Açılış ekranı

Arka planda sinemanın fuayesi, üstünde: **Devam et** (kayıt varsa; gün ve kasa yazar), **Yeni oyun** (kayıt varsa silineceğini sorar), **Dil**, **Çık**. Ayrıntılı ana menü yayın aşamasına kalır.

## 9. Görünüm ve modeller

Önce kutularla ve renk değişimiyle yapılır, modeller geldikçe `asset-intake` ile takılır. Blender'dan beklenenler, öncelik sırasıyla:
1. Çalışan kıyafeti: `Customer` modeli için 2 doku (gişe, temizlik)
2. Dış tabela ve 3 uydurma film afişi
3. Hızlı mısır makinesi ve sağlam projektör (bugünkü modellerin belirgin farklı hâli)
4. Rahat koltuk

Alınan her şey uzaktan bakınca fark edilmelidir. Alışveriş ve ilk sabah görünüşü kısa bir sesle desteklenir.

## 10. Teknik

- Kasa, dükkân, çalışan kuralları ve kayıt içeriği `Cinema.Core` içindedir ve testleri vardır. Dosyaya yazma `Cinema.Game` içindedir.
- Yükseltmeler `GameConfig` değerlerini değiştirmez. Etkili değer, temel değer ve alınan yükseltmelerden hesaplanır.
- Metinler Türkçe ve İngilizce, fiyatlar $ iledir.
- Tam gün testi yazılmaz; kullanıcı isterse yapılır.

## 11. Bitti sayılması için

1. Para günden güne taşınır, hesap ekranındaki toplamla kasa tutar.
2. Yedi satırın her biri alınabilir ve ertesi sabah hem görünür hem etkisi ölçülür.
3. Gişe görevlisi en kalabalık seansın sırasını tek başına, kimse sabrı bitip gitmeden eritir.
4. Oyun kapatılıp açılınca aynı gün, kasa ve sinemayla sürer. Bozuk kayıt oyunu çökertmez.
5. Hiçbir müşteri ya da çalışan 5. sıra varken ya da yokken takılmaz.
6. 30 koltuk doluyken oyun akıcıdır; kare hızı bu aşamada ölçülür (hedef: 1080p'de en az 60).

## 12. Yapana bırakılanlar

Ekran yerleşimi, çalışanların duracağı yerler, sesler, kayıt dosyasının biçimi.

## 13. Oynanış değişiklikleri (kullanıcının isteği, 2026-12-15)

İlk oynayıştan sonra istendi ve büyümeden önce yapılır. İlk sürüm tasarımındaki ilgili kuralların yerine geçer.

- **Bilet ekranı:** Sıranın önündeki müşteri boş bir koltuk söyler ("D4 olsun lütfen"). Oyuncu gişe bilgisayarında salon planından o koltuğu seçip bileti keser. Yanlış koltukta satış olmaz, müşteri 5 memnuniyet kaybeder. Ekran açıkken zaman durmaz. Gişe görevlisi aynı satışı ekransız yapar.
- **Eşya bırakma:** `G` eşyayı bakılan yüzeye koyar; yeri önceden gösterilir.
- **Mısır depolama:** Kovalar doluluğunu koruyarak bırakılır, aynı günün sonraki seanslarında satılır, gün sonunda atılır. Büfede 8 kovalık raf vardır, ortada en çok 12 kova durur.
- **Koltuklar:** Müşteriler sırayla değil rastgele koltuklara oturur.
- **Geliş:** Seansın müşteri sayısı beklenenin %30 altı ile üstü arasında değişir; müşteriler düzensiz aralıklarla, tek tek ya da 2-4 kişilik gruplarla gelir. İlk günün ilk seansında sayı sabittir.
- **Gişe görevlisinin hızı** (bölüm 6 ve 11) bu düzensiz gelişe göre yeniden ölçülür.
