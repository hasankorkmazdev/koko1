1. Para:
   1. Gelir vergi ve pazar satışlarıdır; gider ordu bakımıdır. Haraç alana gelir, ödeyene giderdir (`DIPLOMACY.md` 4.2).
   2. Vergi oranı şehir şehir veya toplu ayarlanır; 1 Ocak'ta yürürlüğe girer, yılda en fazla bir kez değişir.
   3. Vergi oranı %0-100 arasında 5'er 5'er değişir, oyun başında %20'dir. Seçilen oran 1 Ocak'a kadar değiştirilebilir.
   4. Şehir el değiştirince yürürlükteki vergi oranı şehirle gider, eski sahibinin bekleyen kararı düşer.
   5. Tavizdeki şehirde vergi alınmaz; süre bitince yürürlükteki oran geri gelir.
2. Ticaret:
   1. Ülkeler ortak pazardan istedikleri zaman alıp satar.
   2. Her kaynağın taban fiyatı veri dosyasındadır; alım fiyatı yükseltir, satış düşürür, fiyat zamanla tabana döner.
   3. Fabrika ürününün taban fiyatı, hammaddesinin taban fiyatla maliyetinin en az 1,5 katıdır. Pazar fiyatı arz ve taleple bunun altına inebilir.
   4. Satılan mal stoktan çıkıp o ülkenin teklifi olur; para alıcı çıkınca gelir, satılmayan mal geri çekilebilir.
   5. Alıcı satıcının fiyatını ve yol ücretini öder; satıcının fiyatı satıcıya gider. Oyuncu malını satarken fiyatı piyasa fiyatına göre seçer (%20 ucuzdan %50 pahalıya, %5'lik adımlarla). Fiyat o anda sabitlenir, piyasa oynasa da değişmez. Bir kaynakta tek fiyatı olur: yeni mal eklerse bekleyen mal da yeni fiyata geçer. AI ülkeleri o günkü piyasa fiyatından satar.
   6. Oyuncu yalnızca elle alıp satar; teklifi kendi seçer, en fazla teklifteki miktarı alır; tükenmek üzere olan teklif listede görünmez.
   7. Yol ücreti alıcının ve satıcının başkentleri arasındaki mesafeye göredir.
   8. Başkenti alınan ülkenin ticareti durmaz; yeni başkentiyle sürer (`MECHANICS.md` 1.2).
3. Sevkiyat:
   1. Yalnızca ülkeler arası ticarette vardır; mal alıcının genel stoğuna gelir.
   2. Ulaşım türleri (hız yol süresini, kapasite sefer başına miktarı, maliyet yol ücretini belirler):
      1. Karayolu: hız 1x, kapasite 1x, maliyet 1x; komşu şehirler arasında her zaman vardır.
      2. Demiryolu: hız 1,5x, kapasite 4x, maliyet 0,5x; inşa edilir (henüz oyunda yok).
      3. Deniz: hız 0,5x, kapasite 10x, maliyet 0,25x; iki uçta liman gerekir.
      4. Hava: hız 5x, kapasite 0,25x, maliyet 5x; iki uçta havaalanı gerekir.
   3. Liman ve havaalanı slot kaplar.
   4. Oyun kullanılabilir en ucuz türü kendisi seçer.
   5. Yol süresi başkentler arası mesafeye göredir (ör. karayolu günde 100 km); sayılar denge aşamasında ayarlanır.
   6. Para baştan ödenir, mal yol süresi sonunda gelir; kapasiteyi aşan miktar sonraki günlerde birer seferle gelir.
   7. Yol düşman ülkeden geçemez; savaştaki iki ülke birbirinden alım yapamaz. Pazar bunu "Yol yok" değil "Savaştasınız" diye yazar.
   8. Denizde şimdilik yalnızca düşman limanı kapalıdır; düşman suları ve abluka orduyla eklenir.
4. Ekonomik olaylar (henüz oyunda yok):
   1. Kuraklık (ülke): Gıda üretimi düşer. Destek öde (düşüş azalır) veya bekle.
   2. Sel (şehir): Tesisler bir süre durur. Para öde (hemen açılır) veya bekle.
   3. Bereketli hasat (ülke): Gıda üretimi artar.
   4. Grev (ülke): Bir sektör durur. Zam ver (para gider, grev biter), bastır (grev biter, memnuniyet düşer) veya bekle.
   5. İş kazası (şehir): Bir tesis durur. Tazminat öde veya bekle (memnuniyet düşer).
   6. Tesis yangını (şehir): Bir tesis onarılana kadar durur. Para ve malzemeyle hemen onar veya bekle (uzun sürer).
   7. Talep patlaması (dünya): Bir kaynağın fiyatı yükselir; fiyat tabanın çok altına inince gelir.
   8. Arz fazlası (dünya): Bir kaynağın fiyatı düşer; fiyat tabanın çok üstüne çıkınca gelir.
   9. Petrol krizi (dünya): Petrol ve yakıt pahalanır; rastgele gelir.
   10. Cevap verilmezse "bekle" sayılır.
   11. Şehir ve ülke olaylarının sıklığı ülke başınadır, şehir sayısıyla artmaz; ekonomik ve askeri index yükseldikçe artar.
5. Ekonomik index (`MECHANICS.md` 17):
   1. Index = yıllık üretim + yıllık vergi + tesisler ve şebeke + mallar + nakit
   2. Yıllık üretim: üretilen malların değeri eksi tesislerin harcadığı girdi, yakıt ve yedek parça; son 30 günün ortalaması × 365. Oyunun ilk 30 gününde geçen günlerin ortalamasıdır.
   3. Halka ulaşan elektrik üretime birimi 3 nakitten eklenir. Fabrikanın elektriği ürettiği malın içindedir, ayrıca eklenmez. Kaybolan ve ihtiyaçtan fazla elektrik sayılmaz.
   4. Tesisler ve şebeke: kurulum ve geliştirme için harcanan nakit ve malzeme.
   5. Mallar: stok, pazardaki ve yoldaki mallar. Askeri ürünlerin stoğu ve ordu sayılmaz; onlar askeri indexe girecek.
   6. Bütün mallar taban fiyatla hesaplanır; pazar fiyatı indexi değiştirmez.
   7. Haritanın Ekonomi görünümü ülkeleri index sırasına göre boyar: birinci yeşil, ortadakiler sarı, sonuncu kırmızı. Renk adımları eşittir, ülkeler arasındaki farkın büyüklüğünü göstermez. İsyancı devletler de sıraya girer.
