1. Ülkelerin oyuna neyle başladığı `Assets/Data/Resources/InitialData` klasöründedir.
2. `default.json` her ülke içindir.
3. Ülkenin kendi dosyası ülke kodunu taşır (ör. `TR.json`) ve yalnızca farklı olanı yazar; yazılmayan her şey `default.json` dosyasından gelir.
4. Alanlar:
   1. Money: hazine.
   2. StockUnits: askeri ürünler dışındaki her kaynaktan stok.
   3. Stock: stoğu farklı olan kaynaklar (Key, Units); askeri ürün de yazılabilir.
   4. Templates: birlik şemaları; garnizon şeması da buradadır.
   5. Units: birlikler (Template, City, Count). City il kodudur (ör. `TR-06`) veya `capital`.
   6. Facilities: tesisler (City, Building, Recipe, Level). Recipe yazılmazsa tesisin ilk ürünü, Level yazılmazsa 1. seviye geçerlidir.
5. Ülkenin yazdığı stok ve şemalar ortak olanların üstüne biner: aynı kaynak veya aynı adlı şema değişir, yenisi eklenir.
6. Units ve Facilities yazılmışsa listenin tamamı ülkenin dosyasından gelir. Birliksiz başlayacak ülkede Count 0 yazılır.
7. Facilities boşsa ülkenin tesisleri şimdilik rastgele dağıtılır. Listesi olan ülke: Türkiye (`TR.json`).
8. Para ve stok 1'lik yazılır; oyun çarpanla büyütür (`RESOURCES.md` 13).
9. Başlangıç birliğinin eğitimi bitmiş, ekipmanı tamdır; askerleri nüfustan, ekipmanı stoktan düşmez.
10. Başlangıç tesisi devletindir, kurulmuş ve çalışır haldedir; şehrin slotu, yatağı ve kıyısı uymalıdır.
11. Türkiye'nin listesi:
   1. Tesisler gerçek sanayi illerine göre yazılır; ilde gerçekte olan en büyük sanayiler seçilir, küçük iller boş kalır.
   2. Kömür ve doğalgaz santralinin seviyesi ildeki kurulu güçten gelir: 1.500 MW üstü 3, 600 MW üstü 2, altı 1.
   3. Diğer seviyeler ilin o sanayideki ağırlığına göre 1-3 verilir.
   4. Askeri ürünlerin her birinden 1. seviye tek fabrika vardır.
   5. Tarlalar tarım ağırlığı yüksek ve boş yeri olan 14 ildedir; toplam üretim nüfusun günlük gıdasını yaklaşık %9 aşar.
12. Yanlış yazılmış veri oyunu açılışta durdurur; hata hangi dosyada neyin yanlış olduğunu söyler.
