1. Ülkelerin oyuna neyle başladığı `Assets/Data/Resources/InitialData` klasöründedir.
2. `default.json` her ülke içindir.
3. Ülkenin kendi dosyası ülke kodunu taşır (ör. `TR.json`) ve yalnızca farklı olanı yazar; yazılmayan her şey `default.json` dosyasından gelir.
4. Alanlar:
   1. Money: hazine.
   2. StockPerMillion: milyon kişi başına stok (Key, Units). Kaynak kaynak farklıdır; yazılmayan kaynağın stoğu yoktur. Herkese aynı miktar verilmez.
   3. Stock: miktarı ülkeye özel yazılan kaynaklar (Key, Units); nüfusa bakılmaz, StockPerMillion'daki miktarın yerine geçer. Askeri ürünlerin başlangıç stoğu da buraya yazılır; miktarlar denge aşamasında belirlenecek, o zamana kadar yazılmayan askeri ürün 0'dır.
   4. Templates: birlik şemaları; garnizon şeması da buradadır.
   5. Units: birlikler (Template, City, Count). City il kodudur (ör. `TR-06`) veya `capital`.
   6. Facilities: tesisler (City, Building, Recipe, Level, Progress). Recipe yazılmazsa tesisin ilk ürünü, Level yazılmazsa 1. seviye geçerlidir. Progress sonraki seviyeye ilerlemedir, yüzdedir; yazılmazsa 0'dır.
   7. Core: ülkenin çekirdek toprağı, il kodlarıyla. Yazılmazsa ülkenin başladığı şehirlerdir. Ülkenin başlangıçta elinde olmayan bir şehir de yazılabilir.
   8. TaxPercent ve SatisfactionPercent: ülkenin bütün şehirlerinin başlangıç vergisi ve memnuniyeti, yüzdeyle. Bütün ülkeler %20 vergi ve %70 memnuniyetle başlar. Vergi 5'in katı olmalıdır. Memnuniyet sonra şehrin koşullarına göre değişir.
5. Ülkenin yazdığı stok ve şemalar ortak olanların üstüne biner: aynı kaynak veya aynı adlı şema değişir, yenisi eklenir.
6. Units ve Facilities yazılmışsa listenin tamamı ülkenin dosyasından gelir. Birliksiz başlayacak ülkede Count 0 yazılır.
7. Oyundaki her ülkenin tesis listesi kendi dosyasındadır. Liste şarttır: Facilities boş bırakılırsa oyun açılışta hata verir, rastgele tesis dağıtılmaz.
8. Para ve stok 1'lik yazılır; oyun çarpanla büyütür (`RESOURCES.md` 11).
9. Başlangıç birliğinin eğitimi bitmiş, ekipmanı tamdır; askerleri nüfustan, ekipmanı stoktan düşmez.
10. Başlangıç tesisi kurulmuş ve çalışır haldedir; şehrin slotu, yatağı ve kıyısı uymalıdır.
11. Türkiye'nin listesi:
   1. Türkiye'nin tesisleri gerçek sanayi illerine göre yazılır; ilde gerçekte olan en büyük sanayiler seçilir, küçük iller boş kalır.
   2. Türkiye'deki kömür ve doğalgaz santralinin seviyesi santralin kurulu gücünden gelir: 1.500 MW üstü 3, 600 MW ve üstü 2, altı 1.
   3. Türkiye'de elektriğin kaynaklara dağılımı Dünya Bankası'nın 2000 verisine yakındır: baraj %25, kömür %31, doğalgaz ve petrol %44. Oyunda petrol santrali olmadığı için payı doğalgazdadır. Santraller ihtiyacın yaklaşık %80'ini karşılar; açığı oyuncu kapatır.
   4. Türkiye'deki diğer tesislerin seviyesi ilin o sanayideki ağırlığına göre 1-3 verilir. İlerlemeler (Progress) tahmindir; tesisler aynı gün topluca hazır olmasın diye farklıdır.
   5. Türkiye 24 fabrikayla başlar; kişi başına fabrikası azdır. Tank dışındaki askeri ürünlerin her birinden 1. seviye tek fabrika vardır; ülke 2000'de tank üretmiyordu.
   6. Türkiye'nin çiftlikleri tarım ağırlığı yüksek ve boş yeri olan illerdedir; toplam üretim halkın ve ordunun günlük gıdasını yaklaşık %8 aşar.
   7. Türkiye'nin ordusu 15 tugaydır: 5 Zırhlı, 6 Mekanize, 3 Komando, 1 Piyade. Şehirleri gerçek garnizonlardan seçilir; kaynak 2008 tarihli listedir.
   8. Türkiye'nin askeri ürün stoğu vardır: 6.000 tüfek, 6.000 teçhizat, 10.000 mühimmat, 40 tank, 24 topçu, 40 zırhlı araç, 40 tedarik kamyonu.
   9. Türkiye'nin çekirdek toprağı 81 ilidir.
   10. Türkiye'nin stoğu ülkeye özel yazılıdır ve öbür ülkelerden azdır: ilaç, yakıt, doğalgaz, petrol, çelik ve yedek parça yaklaşık 6 ay yeter. Bunların hepsinde günlük üretim tüketimin altındadır; oyuncu fabrika kurar veya pazardan alır.
12. Suriye'nin verisi:
   1. Suriye'nin Türkiye sınırındaki beş şehrinde birer tugay durur: Halep'te Zırhlı (20 tank), Lazkiye, İdlip, Rakka ve Hasiçi'de Sınır (topçu ve zırhlı araç). Şam'da 3 Piyade Tugayı vardır.
   2. Suriye'nin askeri ürün stoğu vardır: 3.000 tüfek, 3.000 teçhizat, 5.000 mühimmat, 20 tank, 12 topçu, 20 zırhlı araç, 20 tedarik kamyonu.
   3. Suriye'nin tesisleri gerçek sanayiye göre yazılır: Humus ve Banyas (Tartus) rafinerileri, Şam ve Halep ilaç fabrikaları, Hama çelik, Tartus çimento, Deyrizor petrolü, Humus doğalgazı.
   4. Suriye'nin santralleri ihtiyacın yaklaşık %86'sını karşılar, en az %85 olmalıdır. Doğalgaz ve kömür santraliyle Fırat'ın iki barajı (Rakka'da Tabka, Halep'te Tişrin) birlikte çalışır. Doğalgaz ve kömür santralleri az yer kaplasın diye 3. seviyedir. Suriye yaktığı doğalgazı kendi kuyusundan karşılar; kömür pazardan alınır.
   5. Suriye'nin çiftlikleri Hasiçi, Rakka, Halep ve Hama'dadır; toplam üretim halkın ve ordunun günlük gıdasını yaklaşık %19 aşar.
   6. Suriye'nin çekirdek toprağı, oyuna başladığı 12 ildir.
13. Diğer 16 ülkenin tesisleri:
   1. Bu 16 ülkenin tesisleri hesapla yazılmıştır: gıda, ilaç, yakıt ve enerji üretimi ülkenin ihtiyacına oranlanır, fabrikalar ülkenin sanayisine göre seçilir. Fabrikalar gerçek sanayi illerine göre değil, kalabalık şehirlere dağıtılmıştır; çiftlikler küçük şehirlerdedir.
   2. Bu 16 ülkede bilinen yatakların ve akarsuların hepsinde tesis vardır; İsrail'in ve KKTC'nin doğalgazı 2000'de çıkarılmadığı için kuyusu yoktur.
   3. Kıyısı olan her ülkenin bir limanı vardır. Ermenistan'ın kıyısı yoktur.
   4. KKTC'nin tesisleri gerçek yerlerine göredir: Ercan havaalanı Kuzey Lefkoşa'da, liman Gazimağusa'da, Teknecik santrali Girne'de, narenciye Güzelyurt'tadır. Teknecik petrolle çalışır; oyunda petrol santrali olmadığı için doğalgaz santralidir. Gaz gelmezse ülke elektriksiz kalmasın diye İskele'de güneş santrali vardır. İlaç fabrikası halkın ihtiyacı içindir. Tek çiftliği halkına fazlasıyla yeter.
   5. KKTC dışında her ülkenin mühimmat fabrikası vardır: Rusya'da 4, İran, Mısır ve İsrail'de 2, diğerlerinde 1.
   6. Savaşta başlayan üç ülkenin mühimmat stoğu vardır: İsrail 5.000, Filistin ve Lübnan 1.500. Üç Piyade Tugayı aynı anda savaşırsa günde 300 harcar; garnizonlar ayrıca harcar.
14. Yanlış yazılmış veri oyunu açılışta durdurur; hata hangi dosyada neyin yanlış olduğunu söyler.
15. Oyun 1 Ocak 2000'de başlar (`ui.json`, `StartYear`). Nüfuslar o yılındır (`population.json`):
   1. Sınırlar 2000'in değil bugünün fiili durumudur (ör. Kırım Rusya'dadır).
