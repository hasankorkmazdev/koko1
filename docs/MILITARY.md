1. Önce kara savaşları gelir; hava ve deniz sonra eklenir.
2. Birlik:
   1. Her ülkenin çok sayıda birliği olabilir.
   2. Her birlik, oyuncunun belirlediği bir birlik şemasına göre kurulur.
   3. Birlikler ekranda kara, hava ve deniz diye üç sekmeye ayrılır; şemalar tek listededir.
   4. Haritada oyuncunun birliği olan her şehirde tek bir kutu durur: sayısı en çok olan şemanın simgesi ve şehirdeki birlik sayısı. Kutuya dokununca o şehrin birlikleri haritanın solunda ince bir tabloda, hepsi seçili olarak listelenir; birlikler tek tek veya hepsi birden seçilip bırakılabilir.
   5. Garnizon ve yabancı birlikler haritada gösterilmez; düşman ordusunun ne kadar görüneceği savaş kurallarıyla belirlenir.
3. Birlik şeması:
   1. Oyuncu şemaya ad ve simge verir, türünü listeden seçer (tümen, tugay, alay, tabur, bölük, birlik); asker, tank, topçu, zırhlı araç ve tedarik kamyonu sayısını belirler.
   2. Her parçanın saldırı, savunma, dayanıklılık ve hız değeri veri dosyasındadır.
   3. Birliğin saldırı, savunma ve dayanıklılık skoru parçalarının toplamıdır.
   4. Birliğin hızı en yavaş parçasının hızıdır.
   5. Sayılar değiştikçe skorlar ve ihtiyaçlar ekranda hemen görünür.
4. Ekipman:
   1. Birliğin ekipman ihtiyacı şemasından çıkar: tüfek (asker başına 1), piyade teçhizatı (asker başına 1), tank, topçu, zırhlı araç, tedarik kamyonu.
   2. Piyade teçhizatı kask, üniforma ve şarjörden oluşan tek üründür.
   3. Ekipman birlik kurulurken genel stoktan alınır; savaşta kaybedilen de genel stoktan tamamlanır.
   4. Ekipmanı eksik birlik de kurulur; her parça skorlara bulunduğu oranda katılır (ör. 50 tankın 40'ı varsa tankın katkısı %80'dir). Asker, tüfeği ve teçhizatının ortalaması kadar katılır.
   5. Eksik ekipman her gün genel stoktan tamamlanır; önce kurulan birlik önce alır.
5. Günlük sarf:
   1. Gıda: asker sayısına göre.
   2. Yakıt: paletli ve tekerlekli araç fabrikasından çıkan ekipmanın sayısına göre.
   3. Birlik dururken yakıt ihtiyacının %25'ini, hareket halinde veya savaşta %100'ünü harcar.
   4. Mühimmat: tüfek, tank, topçu ve zırhlı araç sayısına göre; savaşta çok, barışta az.
   5. Sarf yetmezse birlik karşılanan oranda güçle savaşır (ör. yakıtın %60'ı varsa araçlar %60 güçle savaşır).
6. Birlik kurma:
   1. Birlik, ülkenin istediği şehrinde kurulur; ayrı bir bina gerekmez. İsyandaki şehirde kurulmaz.
   2. Askerler o şehrin nüfusundan düşer.
   3. Eğitim 7 gün sürer.
   4. Birliğin adı numara, şemanın adı ve türüdür (ör. 1. Zırhlı Tugayı, 2. Dağ Alayı); numara her şemada 1'den başlar ve kurulan her birlikte artar.
   5. Aynı şemadan bir seferde en çok 20 birlik kurulur.
   6. Şema sonradan değişirse kurulmuş birlikler eski haliyle kalır, yeniler yeni şemayla kurulur.
   7. Şehri elden çıkan birlik başkente çekilir.
   8. Her ülke başkentinde 3 Piyade Tugayı ile başlar (tugay başına 1.000 asker); ülkeye göre değiştirmek `INITIAL_DATA.md` dosyasındadır.
7. Üretim:
   1. Silah ve ekipman fabrikası:
      1. 2 çelik → 20 tüfek, 1 gün
      2. 2 çelik + 1 kimyasal → 40 mühimmat, 1 gün
      3. 1 çelik + 1 kimyasal → 20 piyade teçhizatı, 1 gün
   2. Paletli araç fabrikası: 10 çelik + 1 makine + 2 titanyum → 1 tank, 5 gün
   3. Tekerlekli araç fabrikası:
      1. 6 çelik + 4 yedek parça → 1 topçu, 3 gün
      2. 8 çelik + 4 yedek parça → 1 zırhlı araç, 3 gün
      3. 3 çelik + 3 yedek parça → 1 tedarik kamyonu, 2 gün
   4. Bu fabrikalar devlete aittir; ürünleri genel stoğa gider.
   5. Askeri ürün stoğu sıfırdan başlar.
8. Hareket:
   1. Birliğe hedef şehir verilir; yolu oyun bulur, birlik komşu şehirden komşu şehre ilerler.
   2. Birkaç birlik birlikte seçilip aynı hedefe gönderilebilir; en yavaşının hızıyla gider ve aynı gün varırlar.
   3. Yol, il merkezleri arasındaki mesafeye ve birliğin hızına göre gün gün sürer; km olarak en kısa yol seçilir.
   4. Birlik seçiliyken haritada bir şehre dokununca yol okla çizilir; şehrin üstündeki küçük balonda mesafe, süre ve Gönder düğmesi vardır. Gidilemeyen şehirde hiçbir şey çıkmaz.
   5. Eğitimi bitmemiş birlik yola çıkamaz; birlikte seçilenlerden hazır olanlar gider.
   6. Yoldaki birliğe yeni hedef verilebilir; ileri gitmek veya geri dönmekten kısa olanı seçer.
   7. Yoldaki bir şehir elden çıkarsa birlik başka yol arar; yol kalmadıysa son geçtiği şehre döner.
   8. Birlik kendi, müttefik ve savaştaki düşman topraklarından geçer; barıştaki ülkeden geçemez.
   9. Düşman şehrine girince savaş başlar; kazanırsa şehri alır ve orada kalır.
   10. Düşman topraklarında şehir atlanmaz; yoldaki şehir alınmadan arkasına geçilemez.
9. Savaş:
   1. Saldıranın saldırı skoru savunanın savunma skoruyla her gün karşılaştırılır; savaş birkaç gün sürebilir.
   2. Şehrin savunma binaları savunmaya eklenir.
   3. İki taraf da asker ve ekipman kaybeder.
   4. Dayanıklılığı biten taraf geri çekilir.
10. Garnizon:
    1. Şehirlerin öz savunması garnizon şemasına göre kurulur.
    2. Ülkenin tek garnizon şeması vardır, tüm şehirlerinde aynıdır; ileride birkaç şema olur ve şehirlere toplu atanır.
    3. Garnizon şehirde sabit durur, saldırıya gönderilmez.
    4. Garnizonun savunması şehirdeki birliklerin savunmasıyla toplanır.
11. Sayılar denge aşamasında ayarlanır.