1. Önce kara savaşları gelir; hava ve deniz sonra eklenir.
2. Savaş ilanı:
   1. Bir ülkeye saldırmak için önce savaş ilan edilir.
   2. Savaş ilanı için ilişki durumu veya puanı aranmaz; karşı tarafın onayı gerekmez, savaş hemen başlar.
   3. Müttefike de savaş ilan edilebilir; ittifak o anda biter.
   4. Savaştaki iki ülke arasında ticaret durur (`ECONOMY.md` 3.7).
   5. Savaşın bitmesi: `DIPLOMACY.md` 4.
   6. Oyuncunun savaştığı ülkenin sınırları haritada soluk kiremit renkli bantla belirginleşir.
3. Düşman toprağına giriş:
   1. Birlik düşman şehrine hedef verilerek gönderilir; yürüyüş kuralları `MILITARY.md` 7'dedir.
   2. Birlik düşman şehrine girmeden, ona komşu kendi şehrinden saldırır. Zaten komşuysa savaş emir verilince hemen başlar; uzaktaysa önce en çabuk vardığı komşu şehre yürür, savaş orada başlar.
   3. Başka şehirlerden saldıran birlikler aynı savaşa katılır.
   4. Düşman topraklarında şehir atlanmaz: yalnızca kendi toprağına komşu düşman şehri hedef verilir.
   5. Bir şehirde başka bir ülke savaşıyorsa o şehre girilmez.
4. Şehir savaşı:
   1. Savaş otomatik hesaplanır.
   2. Her gün iki taraf da karşı tarafın skorunun %10'u kadar dayanıklılık kaybeder. Saldıran saldırı skoruyla, savunan savunma skoruyla vurur.
   3. Savunma skoru garnizonun, şehirdeki birliklerin ve savunma binalarının toplamıdır; bonuslar üstüne eklenir. Eğitimi bitmemiş birlik savaşmaz.
   4. Dayanıklılığı biten taraf yenilir. İki tarafınki aynı gün biterse şehir savunanda kalır.
   5. Dayanıklılığı biten birlik askerinin %15'ini kaybeder; dayanıklılığın yarısı gittiyse kayıp %7,5'tir. Kazanan da yıprandığı oranda kaybeder. Ekipman, mühimmat ve stok kaybı 10'dadır.
   6. Yenilen birlik yok olmaz, çekilir: saldıran, saldırdığı kendi şehrinde kalır; savunan kendi en yakın şehrine gider.
   7. Gidecek şehri kalmayan birlik dağılır.
   8. Geri çek: oyuncu birliklerini savaştan çeker. Toplam asker kaybı %20 olur ama birlik kalan dayanıklılığını korur. Savunan çekilirse garnizon savaşı sürdürür.
   9. Saldıran kazanırsa şehri alır; savaşan birlikleri şehre yerleşir.
5. Bonuslar `military.json` dosyasındaki listeden gelir:
   1. Savunan taraf: savunma +%2,5.
   2. Savunanın çekirdek toprağı: savunma +%2,5.
   3. Ülkelerin çekirdek toprakları `INITIAL_DATA.md` 4'tedir.
6. Savaşta sarf ve ikmal:
   1. Mühimmat yalnızca savaşta harcanır. Günde: asker 0,1, tank 2, topçu 4, zırhlı araç 1 (oyunda çarpılarak görünür: `RESOURCES.md` 11).
   2. Garnizon da savaşta mühimmat harcar.
   3. Savaşan birlik yakıt ihtiyacının %100'ünü harcar.
   4. Savaş başladığında ülkenin stoğunda hiç mühimmat yoksa birlikleri ilk gün de vuramaz.
   5. Sarf yetmezse birlik karşılanan oranda güçle savaşır (ör. yakıtın %60'ı varsa araçlar %60 güçle savaşır). Dayanıklılık bundan düşmez.
7. Dinlenme:
   1. Birlik kendi şehrinde dururken günde %10 dayanıklılık kazanır; yürürken ve savaşırken kazanmaz.
   2. Kaybedilen asker, birliğin dinlendiği şehrin nüfusundan günde %10 tamamlanır.
   3. Kaybedilen ekipman genel stoktan tamamlanır; savaş sürerken tamamlanmaz.
   4. Garnizon savaştan sonra günde %10 dolar. Alınan şehirde yeni sahibinin garnizonu sıfırdan kurulur.
8. Savaşın şehre ve ülkeye etkisi:
   1. Savaş yaşanan şehirde nüfus her gün %0,2 azalır.
   2. Alınan şehirde memnuniyet düşük başlar, tesisler seviyesini korur (`MECHANICS.md` 10.5 ve 18.8). Stoktan ne gittiği bu dosyanın 10.6 maddesindedir.
   3. Savaşan şehir isyanla başka ülkeye geçerse savaş kayıpsız biter.
   4. Ülkenin düşmesi: `MECHANICS.md` 1.
9. Savaşta ne görünür:
   1. Oyuncunun toprağına komşu düşman şehirlerindeki birlikler haritada görünür; sayısı ve türü bilinmez. Kesin tespit ileride bonuslarla gelir.
   2. Savaş sürerken saldıran şehirden savaşılan şehre ok çizilir; ikisinin ortasında savaşın skoru durur. Skor 0-100 arasıdır: iki tarafın kalan dayanıklılığı ve vuruş gücü içinde oyuncunun payı. 50 denk, yükseği oyuncunun önde olduğudur; rengi de bunu söyler.
   3. Skora dokununca savaş penceresi açılır: kimin önde olduğu, oyuncunun kendi gücü, dayanıklılığı ve kaybı, Geri çek düğmesi. Düşmanın gücü ve savaşın ne kadar süreceği yazılmaz.
   4. Biten savaşın sonucu ve oyuncunun kaybı kısa bir haberle bildirilir.
10. Asker, ekipman, mühimmat ve stok kaybı:
   1. Savaşan iki taraf da yıprandığı oranda ekipmanının ve taşıdığı mühimmatın en çok %10'unu kaybeder; bu kısım yok olur.
   2. Yenilen birlik askerinin, ekipmanının ve taşıdığı mühimmatın en çok %15'ini kaybeder. Ekipman ve mühimmatın %5'i yenene geçer, %10'u yok olur; kaybedilen asker ölür, yenene geçmez.
   3. Geri çekilen birlik askerinin, ekipmanının ve taşıdığı mühimmatın %20'sini kaybeder. Ekipman ve mühimmatın %10'u karşı tarafa geçer, %10'u yok olur; kaybedilen asker ölür, karşı tarafa geçmez.
   4. Her birlik 10 günlük savaş mühimmatı taşıyor sayılır. Mühimmat birliğin üstünde durmaz, ülkenin stoğundan düşer; stokta ne varsa o kadar.
   5. Garnizonun ekipmanı stoktan gelmediği için ganimet vermez.
   6. Şehir savaşla alınınca ürettiği her kaynağa ayrı bakılır: eski sahibinin stoğundan, şehrin o kaynağın üretimindeki payı kadarı düşer. Bunun %75'i şehri alana geçer, %25'i yok olur. Şehrin üretmediği kaynağa dokunulmaz.
11. Savaş puanı:
   1. Savaştaki her ülke çiftinin ayrı puanı vardır: bir tarafın topladığından diğerininki çıkarılır, sonuç -100 ile +100 arasındadır. Savaş başlayınca sıfırdan başlar.
   2. Şehir: bu savaşta alınıp elde tutulan şehirler, düşman nüfusundaki payları kadar puan getirir (nüfusun %8'i 8 puan). Geri kaptırılan şehrin puanı gider.
   3. Birlik: yenilen veya geri çekilen her düşman birliği 1 puan getirir, en çok 25. Savaş bitene kadar silinmez.
   4. Başkent: düşmanın savaş başındaki başkentini elinde tutan 10 puan alır.
   5. Puanın neye yaradığı `DIPLOMACY.md` 4'tedir.
