1. Önce kara birlikleri gelir; hava ve deniz sonra eklenir. Savaş kuralları: [WAR.md](WAR.md)
2. Birlik:
   1. Her ülkenin çok sayıda birliği olabilir.
   2. Her birlik, oyuncunun belirlediği bir birlik şemasına göre kurulur.
   3. Birlikler ekranda kara, hava ve deniz diye üç sekmeye ayrılır; şemalar tek listededir.
   4. Haritada oyuncunun birliği olan her şehirde tek bir kutu durur: sayısı en çok olan şemanın kendi rengindeki simgesi ve şehirdeki birlik sayısı. Kutuya dokununca o şehrin birlikleri haritanın solunda, ekranın %70'ini kaplayan bir tabloda, hepsi seçili olarak listelenir; birlikler tek tek veya hepsi birden seçilip bırakılabilir.
   5. Garnizon haritada gösterilmez. Yabancı birliklerden yalnızca savaşta olunan ülkeninkiler görünür: `WAR.md` 9.
   6. Oyuncunun birliğinin simgesinin altında, dayanıklılığı kadar dolan bir bar durur; sayı yazmaz. Haritadaki kutuda bar, kutudaki birliklerin ortalamasıdır. Düşman kutusunda bar yoktur.
3. Birlik şeması:
   1. Oyuncu şemaya ad, simge ve renk verir, türünü listeden seçer (tümen, tugay, alay, tabur, bölük, birlik); asker, tank, topçu, zırhlı araç ve tedarik kamyonu sayısını belirler.
   2. Her parçanın saldırı, savunma, dayanıklılık ve hız değeri veri dosyasındadır.
   3. Birliğin saldırı, savunma ve dayanıklılık skoru parçalarının toplamıdır.
   4. Birliğin hızı en yavaş parçasının hızıdır.
   5. Sayılar değiştikçe skorlar ve ihtiyaçlar ekranda hemen görünür.
4. Ekipman:
   1. Birliğin ekipman ihtiyacı şemasından çıkar: tüfek (asker başına 1), piyade teçhizatı (asker başına 1), tank, topçu, zırhlı araç, tedarik kamyonu.
   2. Piyade teçhizatı kask, üniforma ve şarjörden oluşan tek üründür.
   3. Ekipman birlik kurulurken genel stoktan alınır.
   4. Ekipmanı eksik birlik de kurulur; her parça skorlara bulunduğu oranda katılır (ör. 50 tankın 40'ı varsa tankın katkısı %80'dir). Asker, tüfeği ve teçhizatının ortalaması kadar katılır.
   5. Eksik ekipman her gün genel stoktan tamamlanır; önce kurulan birlik önce alır.
   6. Ekipmanın üretimi: [RESOURCES.md](RESOURCES.md) 7
5. Günlük sarf:
   1. Gıda: bir asker 10 sivil kadar yer.
   2. Yakıt: paletli ve tekerlekli araç fabrikasından çıkan ekipmanın sayısına göre; birliğin elinde olmayan araç yakıt harcamaz.
   3. Birlik dururken yakıt ihtiyacının %25'ini, hareket halinde %100'ünü harcar.
   4. Garnizon barışta yalnızca gıda harcar.
   5. Stok yetmezse önce ordu alır, eksik halkın payından düşer.
   6. Sarfın yetmemesi yürüyüş hızını değiştirmez.
   7. Savaştaki sarf ve mühimmat: `WAR.md` 6.
6. Birlik kurma (ekranda "Birlik Konuşlandır"):
   1. Birlik, ülkenin istediği şehrinde kurulur; ayrı bir bina gerekmez. İsyandaki şehirde kurulmaz.
   2. Askerler o şehrin nüfusundan düşer.
   3. Eğitim 7 gün sürer.
   4. Birliğin adı numara, şemanın adı ve türüdür (ör. 1. Zırhlı Tugayı, 2. Dağ Alayı); numara her şemada 1'den başlar ve kurulan her birlikte artar.
   5. Aynı şemadan bir seferde en çok 20 birlik kurulur.
   6. Şema sonradan değişirse kurulmuş birlikler eski haliyle kalır, yeniler yeni şemayla kurulur. Yalnızca simge ve renk kurulmuş birliklerde de değişir.
   7. Şehri elden çıkan birlik başkente çekilir.
   8. Her ülke başkentinde 3 Piyade Tugayı ile başlar (tugay başına 1.000 asker); ülkeye göre değiştirmek `INITIAL_DATA.md` dosyasındadır.
   9. Oyuncu birliği terhis edebilir (ekranda "Terhis Et"):
      1. Kalan askerlerin tamamı birliğin bulunduğu şehrin nüfusuna döner; savaşta ölen asker geri gelmez.
      2. Elindeki ekipmanın %70'i genel stoğa döner, kalanı yok olur.
      3. Birlik kendi şehrinde duruyor olmalıdır; savaşan veya yoldaki birlik terhis edilmez. Eğitimdeki birlik edilir.
      4. Hemen olur. Haritadaki birlik tablosunda seçilenler birlikte, Savunma ekranında birlikler tek tek terhis edilir; ikisinde de önce onay istenir.
7. Hareket:
   1. Birliğe hedef şehir verilir; yolu oyun bulur, birlik komşu şehirden komşu şehre ilerler.
   2. Birkaç birlik birlikte seçilip aynı hedefe gönderilebilir; en yavaşının hızıyla gider ve aynı gün varırlar.
   3. Yol, il merkezleri arasındaki mesafeye ve birliğin hızına göre gün gün sürer; km olarak en kısa yol seçilir.
   4. Birlik seçiliyken haritada bir şehre dokununca yol okla çizilir; şehrin üstündeki küçük balonda mesafe, süre ve Gönder düğmesi vardır. Gidilemeyen şehirde hiçbir şey çıkmaz.
   5. Eğitimi bitmemiş veya savaşan birlik yola çıkamaz; birlikte seçilenlerden hazır olanlar gider.
   6. Yoldaki birliğe yeni hedef verilebilir; ileri gitmek veya geri dönmekten kısa olanı seçer.
   7. Yoldaki bir şehir elden çıkarsa birlik başka yol arar; yol kalmadıysa son geçtiği şehre döner.
   8. Birlik kendi ve müttefik topraklarından geçer, savaştaki düşmanın şehrine saldırır; barıştaki ülkeden geçemez.
   9. Düşman toprağına giriş: `WAR.md` 3.
8. Garnizon:
   1. Şehirlerin öz savunması garnizon şemasına göre kurulur.
   2. Ülkenin tek garnizon şeması vardır, tüm şehirlerinde aynıdır; ileride birkaç şema olur ve şehirlere toplu atanır.
   3. Garnizon şehirde sabit durur, saldırıya gönderilmez.
   4. Garnizonun savaşta erimesi ve yeniden dolması: `WAR.md` 7.
9. Sayılar denge aşamasında ayarlanır.