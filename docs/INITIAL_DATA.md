1. Ülkelerin oyuna neyle başladığı `Assets/Data/Resources/InitialData` klasöründedir.
2. `default.json` her ülke içindir.
3. Ülkenin kendi dosyası ülke kodunu taşır (ör. `TR.json`) ve yalnızca farklı olanı yazar; yazılmayan her şey `default.json` dosyasından gelir.
4. Alanlar:
   1. Money: hazine.
   2. StockUnits: askeri ürünler dışındaki her kaynaktan stok.
   3. Stock: stoğu farklı olan kaynaklar (Key, Units). Askeri ürünlerin başlangıç stoğu da buraya yazılır; miktarlar denge aşamasında belirlenecek, o zamana kadar yazılmayan askeri ürün 0'dır.
   4. Templates: birlik şemaları; garnizon şeması da buradadır.
   5. Units: birlikler (Template, City, Count). City il kodudur (ör. `TR-06`) veya `capital`.
   6. Facilities: tesisler (City, Building, Recipe, Level). Recipe yazılmazsa tesisin ilk ürünü, Level yazılmazsa 1. seviye geçerlidir.
   7. Core: ülkenin çekirdek toprağı, il kodlarıyla. Yazılmazsa ülkenin başladığı şehirlerdir. Ülkenin başlangıçta elinde olmayan bir şehir de yazılabilir.
5. Ülkenin yazdığı stok ve şemalar ortak olanların üstüne biner: aynı kaynak veya aynı adlı şema değişir, yenisi eklenir.
6. Units ve Facilities yazılmışsa listenin tamamı ülkenin dosyasından gelir. Birliksiz başlayacak ülkede Count 0 yazılır.
7. Facilities boşsa ülkenin tesisleri şimdilik rastgele dağıtılır. Listesi olan ülkeler: Türkiye (`TR.json`), Suriye (`SY.json`).
8. Para ve stok 1'lik yazılır; oyun çarpanla büyütür (`RESOURCES.md` 13).
9. Başlangıç birliğinin eğitimi bitmiş, ekipmanı tamdır; askerleri nüfustan, ekipmanı stoktan düşmez.
10. Başlangıç tesisi devletindir, kurulmuş ve çalışır haldedir; şehrin slotu, yatağı ve kıyısı uymalıdır.
11. Türkiye'nin listesi:
   1. Tesisler gerçek sanayi illerine göre yazılır; ilde gerçekte olan en büyük sanayiler seçilir, küçük iller boş kalır.
   2. Kömür ve doğalgaz santralinin seviyesi ildeki kurulu güçten gelir: 1.500 MW üstü 3, 600 MW üstü 2, altı 1.
   3. Diğer seviyeler ilin o sanayideki ağırlığına göre 1-3 verilir.
   4. Askeri ürünlerin her birinden 1. seviye tek fabrika vardır.
   5. Tarlalar tarım ağırlığı yüksek ve boş yeri olan 14 ildedir; toplam üretim nüfusun günlük gıdasını yaklaşık %9 aşar.
   6. 5.000 mühimmatla başlar; çekirdek toprağı 81 ilidir.
12. Suriye'nin verisi:
   1. Türkiye sınırındaki beş şehrinde birer tugay durur: Halep'te Zırhlı (20 tank), Lazkiye, İdlip, Rakka ve Hasiçi'de Sınır (topçu ve zırhlı araç). Şam'da 3 Piyade Tugayı vardır.
   2. Askeri ürün stoğu vardır: 3.000 tüfek, 3.000 teçhizat, 5.000 mühimmat, 20 tank, 12 topçu, 20 zırhlı araç, 20 tedarik kamyonu.
   3. Tesisler gerçek sanayiye göre yazılır: Humus ve Banyas (Tartus) rafinerileri, Şam ve Halep ilaç fabrikaları, Hama çelik, Tartus çimento, Deyrizor petrolü, Humus doğalgazı.
   4. Elektrik gerçekte olduğu gibi yetersizdir; santraller ihtiyacın yaklaşık üçte birini karşılar.
   5. Tarlalar Hasiçi, Rakka, Halep, Hama ve Dera'dadır; toplam üretim halkın ve ordunun günlük gıdasını yaklaşık %12 aşar.
   6. Çekirdek toprağı başladığı 12 ildir.
13. Yanlış yazılmış veri oyunu açılışta durdurur; hata hangi dosyada neyin yanlış olduğunu söyler.
