1. Pazar (`ECONOMY.md` 2):
   1. AI otomatik alıp satar, fiyat ve yol ücreti toplamı en düşük tekliften başlar; eşitlikte en yakını seçer.
   2. AI ülkesi yalnızca elinde tutacağından fazlasını satar; stoğu bunun altına inerse satılmamış malını geri çeker. Tuttuğu miktar:
      1. Gıda ve yakıt: barışta 1 yıllık, savaşta 2 yıllık tüketimi.
      2. Mühimmat: barışta bütün ordusunun 90 günlük savaş sarfı; savaşta 180 günlük.
      3. Tüfek, teçhizat ve araçlar: barışta ordusunu bir kez baştan donatacak kadarı; savaşta iki kez.
      4. Öbür ürünler: 9 aylık tüketimi.
      5. İnşaat malzemeleri (çelik, çimento, makine): her malzemeden, onu en çok isteyen tesisi 2 kez kuracak kadarı; 1.2.4'teki miktar daha büyükse o.
   3. AI ülkesi barışta 30, savaşta 90 günlük ihtiyacına kadar satın alır. Askeri ürünler her gün harcanmadığı için onlarda ayrıca ordusunun yedeğini tamamlar:
      1. Tüfek, teçhizat ve araçlar: ordusunu bir kez baştan donatacak kadarı.
      2. Mühimmat: bütün ordusunun 10 günlük savaş sarfı. Mühimmat pahalı olduğu için satarken tuttuğu 90 günlük miktara kadar almaz.
      3. Yedek alırken hazinede en az 90 günlük vergi geliri bırakır.
      4. Yedek için bulamadığı mal, tesis kurdurmaz (2.5.1).
   4. AI satış listesini haftada bir günceller; ülkeler farklı günlere dağılır. O gün elinde tutacağından fazlasının tamamını satışa koyar, stoğu bunun altına inmişse satılmamış malını geri çeker. Satın alma her gün sürer.
   5. AI ülkesi piyasa fiyatının en fazla 1,5 katını öder, yol ücreti hariç. Daha pahalı teklif satılmadan bekler.
2. Tesisler:
   1. AI ülkesi tesis kararlarını 10 günde bir verir; ülkeler farklı günlere dağılır. Oyuncunun kurallarıyla kurar: para, malzeme, boş slot, yatak ve 120 gün.
   2. Eksik:
      1. Bir kaynağın üretimi tüketimine yetmiyorsa ve stoğu, yoldaki ve pazarda satılmadan bekleyen malıyla birlikte elinde tutmak istediği miktarın (1.2) altındaysa o kaynak eksiktir.
      2. Üretime inşaatı süren ve durdurulmuş tesislerin üretimi de sayılır; aynı eksik için ikinci tesis kurulmaz.
      3. Enerji, talep teslim edilen enerjiyi aşınca eksiktir; inşaatı süren santrallerin üretimi de sayılır.
   3. Kurma sırası:
      1. Halkın ihtiyaçları: enerji, gıda, ilaç ve yakıt. Enerji eksiği bunların içinde en önce gelir.
      2. Fabrikaların eksikleri: girdi, makine ve yedek parça.
      3. Ordunun eksikleri: mühimmat ve ekipman.
      4. Eksiklerden kurulabilecek tesis yoksa pazar için üretim (2.5).
      5. Aynı sıradakilerden stoğu en önce bitecek olan önce gelir.
   4. Kurmadan önce bakılanlar:
      1. Tesis kâr etmeli: ürünün pazar değeri, girdisinin, yedek parçasının ve makinesinin günlük payından yüksek olmalı. Santralde aranmaz, enerji satılmaz.
      2. Girdisi ülkenin stoğunda, kendi üretiminde veya pazarda olmalı. Hiçbir yerde yoksa önce girdiyi üreten tesis kurulur.
      3. Fabrika kurulmadan önce enerji yeni fabrikaya da yetmeli; yetmiyorsa önce santral kurulur. Üretim şebekenin kapasitesini doldurmuşsa santral kurulmaz, şebekenin gelişmesi beklenir (2.8).
      4. Kurulumdan ve malzeme alımından sonra hazinede en az 90 günlük vergi geliri kalmalı.
      5. Malzemesi eksikse pazardan alınır; tesis malzeme geldikten sonraki kararda kurulur.
      6. Tesis en çok üreteceği şehre kurulur: yatağın yoğunluğu, entegre bağlantısı ve memnuniyet belirler.
      7. Bir kararda en çok 1 tesis kurulur.
   5. Pazar için üretim:
      1. Yalnızca pazarda karşılanmayan talep varsa kurulur: son gün AI ülkelerinin isteyip alamadığı miktar. Ordunun yedeği (1.3) bir kez dolduğu için bu sayıya girmez. Fiyatın yüksek olması yetmez.
      2. Bu talepten, dünyada o kaynak için inşaatı süren tesislerin üretimi düşülür; kalan, yeni tesisin bir günlük üretimini karşılamalıdır.
      3. Adaylardan en kârlısı kurulur.
   6. Kurulu tesisler:
      1. Pazarda satılmadan bekleyen malı, o ürünü yapan tesislerin 30 günlük üretimini geçerse AI tesislerden birini durdurur; önce seviyesi en düşük olanı. AI yalnızca elinde tutacağından fazlasını sattığı için (1.2) bu, stoğun dolu olduğunu da gösterir.
      2. Satılmadan bekleyen mal, o ürünü yapan tesislerin 30 günlük üretiminin yarısının altına inerse durdurduğu tesislerden birini yeniden başlatır; önce seviyesi en yüksek olanı. Stoğu azalan AI önce pazardaki malını geri çektiği için bu, ihtiyaç doğduğunu da gösterir.
      3. Birden çok ürün yapabilen tesisin ürünü zarar ettiriyorsa ve ülkede o ürünün eksiği yoksa, girdisi bulunan en kârlı ürüne geçer.
      4. Santrallerin enerjisi stoğa girmediği için santraller durdurulmaz.
      5. Durdurma ve başlatma oyuncununkiyle aynı kuraldır (`MECHANICS.md` 13.7).
   7. Sayılar economy.json dosyasının `Balance` bölümündedir.
   8. Şebeke:
      1. Santrallerin üretimi, inşaattakilerle birlikte kapasitenin %80'ine gelince şebeke geliştirmesi başlatılır; iş uzun sürdüğü için kapasitenin dolması beklenmez.
      2. Bedel ve süre oyuncununkiyle aynıdır (`ENERGY.md` 6.3).
      3. Sırası yaklaşan şehirlerin (iki karar aralığı) malzemesi önden alınır ve pazarda satılmaz.
      4. İşi başlatırken ve malzeme alırken hazinede en az 90 günlük vergi geliri kalır. Başlayan işte sırası gelen şehir, elde para ve malzeme oldukça ödenir.
3. AI ülkesi ekonomik olaylarda cevabını otomatik seçer (`ECONOMY.md` 4).
4. İsyan (`REBELLION.md`):
   1. AI ülkesi isyana hemen cevap verir: parası yetiyorsa yardım paketi, yetmiyorsa taviz.
   2. İsyancı devleti AI yönetir.
5. Diplomasi (`DIPLOMACY.md`):
   1. İlişki puanı ve doğal ilişki AI ülkeleri arasında da geçerlidir.
   2. Çok güçlenen ülkeye karşı diğer ülkeler ittifak kurabilir.
6. Henüz karar verilmedi:
   1. AI ülkelerinin ne zaman savaş ilan edeceği ve nasıl saldıracağı.
7. AI ülkesi şimdilik tesis geliştirmez, kaynak aramaz, tesis yıkmaz, vergisini değiştirmez, birlik kurmaz, savaş ilan etmez ve barış teklif etmez. Birlikleri yalnızca durdukları şehri savunur.
