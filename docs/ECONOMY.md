1. Para:
   1. Gelir vergi ve pazar satışlarıdır; gider ordu bakımıdır. Haraç alana gelir, ödeyene giderdir (`DIPLOMACY.md` 4.2).
   2. Vergi oranı şehir şehir veya toplu ayarlanır; 1 Ocak'ta yürürlüğe girer, yılda en fazla bir kez değişir.
2. Ticaret:
   1. Ülkeler ortak pazardan istedikleri zaman alıp satar.
   2. Her kaynağın taban fiyatı veri dosyasındadır; alım fiyatı yükseltir, satış düşürür, fiyat zamanla tabana döner.
   3. Satılan mal stoktan çıkıp o ülkenin teklifi olur; para alıcı çıkınca gelir, satılmayan mal geri çekilebilir.
   4. Alıcı piyasa fiyatını ve yol ücretini öder; piyasa fiyatı satıcıya gider.
   5. Oyuncu yalnızca elle alıp satar; teklifi kendi seçer, en fazla teklifteki miktarı alır; tükenmek üzere olan teklif listede görünmez. AI otomatik alıp satar, en yakın tekliften başlar.
   6. Yol ücreti alıcının ve satıcının başkentleri arasındaki mesafeye göredir.
   7. Başkenti alınan ülkenin ticareti durmaz; yeni başkentiyle sürer (`MECHANICS.md` 1.2).
   8. AI ülkesi yalnızca elinde tutacağından fazlasını satar; stoğu bunun altına inerse satılmamış malını geri çeker. Tuttuğu miktar:
      1. Gıda ve yakıt: barışta 1 yıllık, savaşta 2 yıllık tüketimi.
      2. Mühimmat: barışta bütün ordusunun 60 günlük savaş sarfı; savaşta hiç satmaz.
      3. Tüfek, teçhizat ve araçlar: barışta ordusunu bir kez baştan donatacak kadarı; savaşta hiç satmaz.
      4. Öbür ürünler: 9 aylık tüketimi.
   9. AI ülkesi barışta 30, savaşta 90 günlük ihtiyacına kadar satın alır.
3. Sevkiyat:
   1. Yalnızca ülkeler arası ticarette vardır; mal alıcının genel stoğuna gelir.
   2. Ulaşım türleri (hız yol süresini, kapasite sefer başına miktarı, maliyet yol ücretini belirler):
      1. Karayolu: hız 1x, kapasite 1x, maliyet 1x; komşu şehirler arasında her zaman vardır.
      2. Demiryolu: hız 1,5x, kapasite 4x, maliyet 0,5x; inşa edilir.
      3. Deniz: hız 0,5x, kapasite 10x, maliyet 0,25x; iki uçta liman gerekir.
      4. Hava: hız 5x, kapasite 0,25x, maliyet 5x; iki uçta havaalanı gerekir.
   3. Liman ve havaalanı slot kaplar.
   4. Oyun kullanılabilir en ucuz türü kendisi seçer.
   5. Yol süresi başkentler arası mesafeye göredir (ör. karayolu günde 100 km); sayılar denge aşamasında ayarlanır.
   6. Para baştan ödenir, mal yol süresi sonunda gelir; kapasiteyi aşan miktar sonraki günlerde birer seferle gelir.
   7. Yol düşman ülkeden geçemez; savaştaki iki ülke birbirinden alım yapamaz.
   8. Denizde şimdilik yalnızca düşman limanı kapalıdır; düşman suları ve abluka orduyla eklenir.
4. Ekonomik olaylar:
   1. Kuraklık (ülke): Gıda üretimi düşer. Destek öde (düşüş azalır) veya bekle.
   2. Sel (şehir): Tesisler bir süre durur. Para öde (hemen açılır) veya bekle.
   3. Bereketli hasat (ülke): Gıda üretimi artar.
   4. Grev (ülke): Bir sektör durur. Zam ver (para gider, grev biter), bastır (grev biter, memnuniyet düşer) veya bekle.
   5. İş kazası (şehir): Bir tesis durur. Tazminat öde veya bekle (memnuniyet düşer).
   6. Tesis yangını (şehir): Bir tesis onarılana kadar durur. Para ve malzemeyle hemen onar veya bekle (uzun sürer).
   7. Talep patlaması (dünya): Bir kaynağın fiyatı yükselir; fiyat tabanın çok altına inince gelir.
   8. Arz fazlası (dünya): Bir kaynağın fiyatı düşer; fiyat tabanın çok üstüne çıkınca gelir.
   9. Petrol krizi (dünya): Petrol ve yakıt pahalanır; rastgele gelir.
   10. Cevap verilmezse "bekle" sayılır; AI otomatik seçer.
   11. Şehir ve ülke olaylarının sıklığı ülke başınadır, şehir sayısıyla artmaz; ekonomik ve askeri index yükseldikçe artar.
5. Özel sektör:
   1. Şirketler tesisi kendiliğinden açmaz, boş slotlar için teklif getirir; savunma sanayi devlete aittir.
   2. Teklif için boş slot, düşük vergi ve yüksek memnuniyet gerekir; çıkarma tesisi için kaynak keşfedilmiş olmalıdır.
   3. Şirket en kârlı ürünü (satış fiyatı − girdi maliyeti) ve kombina bonusu alacağı şehri seçer.
   4. Teklifte şehir, tesis, ürün ve toplam maliyet yazar.
   5. Oyuncu devlet payını seçer (%0, %25, %50) veya reddeder; devlet yatırımın bu kadarını öder, çıktının bu kadarını genel stoğa alır.
   6. Şirketin kâr edemeyeceği seçenek sunulmaz, hazinenin veya şirketin parasının yetmediği kapalıdır; açık seçenek yoksa teklif gelmez.
   7. Teklif birkaç gün bekler, cevap verilmezse düşer; sonuç ne olursa olsun ülkeye bir süre (ör. 30 gün) yeni teklif gelmez.
   8. AI ülkeleri teklifleri otomatik cevaplar.
   9. Şirket girdisini pazardan alır, devlet payı dışındaki çıktıyı pazara satar; pazardaki teklifi bulunduğu ülkeye ait sayılır.
   10. Şirket girdi, vergi ve yatırımı kendi kasasından öder.
   11. Şehir el değiştirince (fetih veya isyan):
       1. Şirket tesisi işletmeye devam eder; vergisi ve devlet payı yeni sahibe geçer.
       2. Fetihte şirket tesislerinin bir kısmı (ör. %25) kapanır ve slotları boşalır; isyanda kapanmaz.
       3. Kalan tesisler birkaç gün üretim yapmaz.
       4. Memnuniyet toparlanana kadar o şehre yeni teklif gelmez.
   12. Her ülkede 4-5 şirket vardır; adları kurgusaldır, gerçekleri çağrıştırır (ör. Ford Endüstri yerine Kord Endüstri).
   13. Şirketler oyuna tesissiz, ülkenin zenginliğine göre bir parayla başlar.
   14. Parası biten şirketin tesisleri durur ve şirket batar; slotları boşalır, bir süre sonra yerine yeni şirket kurulur.
