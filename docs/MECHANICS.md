1. Oyunun amacı tüm ülkeleri ele geçirmek ve görevleri tamamlamak.
   1. Bir ülke, nüfusunun %85'i alınınca düşer; şehir sayısına bakılmaz.
      1. Alınan nüfus: ülkenin oyuna başladığı şehirlerden başkasının elinde olanlar. İsyanla gidenler de sayılır.
      2. Ülkenin nüfusu: alınan nüfus ve bugün elindeki bütün şehirler. Fethettiği şehri kaybetmek ülkeyi düşürmez.
      3. İsyancı devlette başladığı şehirler yerine isyanla aldığı şehirler sayılır.
      4. Barışla bırakılan şehir sayılmaz; ülke kalan topraklarına göre ölçülür.
   2. Başkenti alınan ülkenin kalan en kalabalık şehri yeni başkent olur.
   3. Ülke düşünce kalan şehirleri, ülkeyi düşüren şehri alan ülkeye geçer.
   4. Düşen ülkenin kalan hazinesi, stoğu, pazardaki ve yoldaki malları da bu ülkeye geçer.
   5. Düşen ülkenin ordusu dağılır, savaşları biter.
   6. Oyuncunun ülkesi düşünce oyun biter.
2. Zaman:
   1. Oyun durdurulabilir.
   2. Oyun hızı: 1x, 2x, 3x.
   3. 1x hızda bir oyun günü 5 saniye sürer.
   4. Oyun kapalıyken zaman akmaz.
3. Savaş ve şehir ele geçirme: [WAR.md](WAR.md)
4. Bina slotu:
   1. Her şehrin sınırlı sayıda bina slotu vardır.
   2. Slot sayısı şehrin nüfusu ve ülkenin zenginliğiyle birlikte belirlenir; sayılar denge aşamasında ayarlanır.
5. İnşaat maliyeti:
   1. Bina kurmak para ve malzeme (ör. çelik, çimento, makine) gerektirir.
   2. Malzeme üretilebilir veya diğer ülkelerden satın alınabilir.
   3. Her binanın inşaatı 120 gün sürer; süre oyun zamanıyla akar.
   4. Kurulumda gereken makine:
      1. Maden, petrol ve doğalgaz kuyusu, güneş enerjisi santrali: 1
      2. Rüzgar enerjisi santrali: 2
      3. Kömür ve doğalgaz santrali: 3
      4. Baraj: 4
      5. Tarla makine istemez.
6. Bina türleri:
   1. Kaynak çıkarma: maden, petrol kuyusu, doğalgaz kuyusu, tarla
   2. Sanayi: çelik fabrikası, rafineri, çimento fabrikası, enerji tesisleri, ilaç fabrikası, kimya tesisi, makine fabrikası
   3. Askeri: her askeri ürün grubu için ayrı bina (silah ve ekipman, paletli araç, tekerlekli araç); uçak fabrikası, hava savunma ve radar sonra
   4. Ulaşım: liman, havaalanı
7. Kaynaklar: [RESOURCES.md](RESOURCES.md)
8. Diplomasi: [DIPLOMACY.md](DIPLOMACY.md)
9. Ekonomi: [ECONOMY.md](ECONOMY.md)
10. Memnuniyet:
    1. Her şehrin bir memnuniyet değeri vardır.
    2. Yüksek vergi memnuniyeti düşürür.
    3. Memnuniyet düşükse şehirde üretim yavaşlar.
    4. Memnuniyeti eşiğin altına düşen şehirde her gün isyan çıkma ihtimali vardır; memnuniyet düştükçe ihtimal artar.
    5. Şehir el değiştirince memnuniyeti düşük başlar.
    6. Oyuncunun şehirlerinin rengi memnuniyet düştükçe yavaş yavaş kararır.
11. İsyan:
    1. İsyan çıkınca şehirde üretim durur.
    2. Bir ülkede aynı anda çıkan isyan sayısı sınırlıdır.
    3. İsyan komşu şehirleri de etkiler; komşu şehirlerin memnuniyeti düşer.
    4. Oyuncuya isyanı bitirmek için seçenekler sunulur:
       1. Taviz: Yalnızca isyan eden şehre uygulanır; xx gün vergi %0 ve üretim %50 düşük.
       2. Askeri bastırma: Şehre asker gönderilir; isyan hemen biter ama asker kaybedilir ve memnuniyet daha da düşer.
       3. Yardım paketi: Para ödenir, memnuniyet hemen yükselir.
    5. Aynı anda süren isyanlar tek pencerede toplanır; hepsi tek seçimle çözülebilir.
    6. Pencere yalnızca ilk isyanda kendiliğinden açılır ve oyunu durdurur; sonraki isyanlar ve şehir kayıpları oyunu durdurmaz.
    7. İsyan çözülünce şehir belli bir süre yeniden isyan etmez.
    8. Oyuncu belli bir süre içinde seçenek seçmezse şehir elden çıkar ve isyancı bir devlet oluşur.
    9. Bir ülkeden en fazla bir isyancı devlet çıkar; o ülkede isyanla kaybedilen her şehir, komşu olmasa da bu devlete katılır.
    10. İsyancı devletin adı isyanın çıktığı ülkeye göre verilir: "<Ülke> İşçi Emekçi Devleti" (ör. Türkiye İşçi Emekçi Devleti).
    11. İsyancı devlet kurulunca ona geçenler:
       1. Ülkenin kaynaklarının belli bir kısmı
       2. Askerlerin belli bir kısmı
       3. Şehrin nüfusunun tamamı
    12. Başkent isyancı devlete geçerse ülkenin kalan en kalabalık şehri yeni başkent olur.
    13. İsyancı devlet haritada siyahtır.
12. Nüfus ve gıda:
    1. Şehirler nüfuslarına göre gıda tüketir.
    2. Gıda yetmezse memnuniyet düşer.
    3. Nüfus artış oranı:
       1. Her ülkenin yıllık artış oranı gerçek veriden gelir (1999-2002 ortalaması, `population.json`). Oranı eksi olan ülkenin nüfusu gıda yetse de azalır (ör. Rusya).
       2. Oran bir oyun çarpanıyla hızlandırılabilir; çarpan şimdilik 1'dir (`economy.json`, `GrowthSpeedPermille`).
       3. Gıda yetmezse nüfus günde milyonda 200 azalır. Gıda fazlasının artışı hızlandırması henüz oyunda yok.
       4. Şehir el değiştirince yeni sahibinin oranıyla büyür. İsyancı devlet ana ülkenin oranını alır.
       5. Savaşın nüfusa etkisi: `WAR.md` 8.
    4. Nüfus arttıkça vergi geliri artar.
    5. Halk tüketimi:
       1. Nüfus gıda dışında ilaç ve yakıt da tüketir.
       2. Bu ihtiyaçlar karşılanırsa memnuniyet ve vergi geliri artar, karşılanmazsa düşer.
13. Üretim:
    1. Girdisi eksik olan bina üretim yapmaz ve alarm durumuna geçer.
    2. Fabrikalar makineye ihtiyaç duyar.
    3. Makine üretilebilir veya pazardan satın alınabilir.
       1. Makinenin bir ömrü vardır. Yıllık yenileme geçici olarak kaldırıldı: ömür 365 yerine 1.000.000 gündür (`economy.json`, `MachineLifeDays`).
       2. Ömrü dolan makine çöp olur.
       3. Makinesi olmayan fabrika yeni makine gelene kadar üretim yapmaz ve alarm durumuna geçer.
    4. Fabrikalar makine dışında yan malzemelere de ihtiyaç duyar.
       1. Her fabrika, ne üretirse üretsin, çalıştığı her gün yedek parça harcar.
    5. Birden fazla ürün üretebilen binada oyuncu ne üretileceğini seçer; ürün sonradan bedelsiz değiştirilir, seviye ve deneyim kalır.
    6. Entegre bonusu:
       1. Fabrika, o an yaptığı ürünün girdisini üreten aynı şehirdeki her tesis için +%2,5 verim kazanır. Toplam bonus en çok %15'tir (`economy.json`, `KombinaMaxPermille`).
       2. Bonus tek yönlüdür: girdiyi kullanan fabrika alır, girdiyi veren almaz.
       3. Ürüne göredir. Örnek: şehirde 1 kimya tesisi ve 2 çelik fabrikası varsa silah fabrikası mühimmat ve piyade teçhizatında %7,5, tüfekte %5 kazanır; tüfek kimyasal kullanmaz.
       4. Girdiyi veren fabrika, maden veya kuyu olabilir; inşaatı bitmiş olmalıdır. Yatağın bulunması yetmez; maden ve santral bu bonusu almaz.
       5. Girdiyi veren fabrika aynı türden de olabilir: yedek parça yapan makine fabrikası, aynı şehirde makine yapan makine fabrikasına bonus verir; kendisi bonus almaz.
       6. Hangi tesisin hangisine bonus vereceğini reçeteler belirler: bir tesisin ürettiği, diğerinin reçetesinde girdi olarak geçiyorsa bonus verir (ör. çelik fabrikası tüfek yapan fabrikaya verir). Oyuncu bir tesisin ürününü değiştirince şehirdeki bonuslar hemen yeni ürüne göre değişir.
    7. Oyuncu tesisinin üretimini durdurup yeniden başlatabilir; bedelsizdir.
       1. Durdurulan tesis üretmez; girdi, enerji ve bakım malzemesi harcamaz, deneyim kazanmaz, alarm vermez.
       2. Süren yükseltme ve entegre bağlantısı devam eder.
       3. Şehir el değiştirince durdurulan tesisler yeniden çalışır.
    8. Oyuncu tesisini onay vererek yıkabilir; seviye ve deneyim silinir, harcanan para ve malzeme geri gelmez.
       1. Yıkım her tesiste 30 gün sürer; bu sürede tesis çalışmaz ama fabrika enerji harcamaya devam eder, slot yıkım bitince boşalır.
       2. Süren yıkım, şehir el değiştirince iptal olur.
14. Stok:
    1. Her ülkenin tek bir genel stoğu vardır; tesislerin üretimi buraya gider.
    2. Binalar girdilerini genel stoktan alır.
    3. Stoğun kapasite sınırı yoktur.
    4. Şehir savaşla alınınca stoğun bir kısmı el değiştirir, bir kısmı yok olur ([WAR.md](WAR.md) 10.6).
15. Enerji: [ENERGY.md](ENERGY.md)
16. Şehir ve tesis adları düzenlenebilir.
17. Her ülkenin bir ekonomik index ve bir askeri index değeri vardır.
18. Tesis seviyesi:
    1. Her tesisin kendi deneyimi ve seviyesi vardır.
    2. Yeni tesis seviye 1'de ve sıfır deneyimle başlar.
    3. Tesis ne kadar çalışırsa o kadar deneyim kazanır (ör. %60 hızla çalışıyorsa deneyimi de %60 hızla artar); duran tesis kazanmaz.
    4. Deneyim dolunca sonraki seviye açılır.
    5. Yükseltme (AR-GE) para, malzeme ve süre ister; maliyet seviye yükseldikçe artar.
       1. AR-GE sürerken tesis üretmez; girdi, enerji ve bakım malzemesi harcamaz, deneyim kazanmaz, alarm vermez. Kombina bağlantısı devam eder.
    6. Yükseltme tek tek veya toplu yapılır (ör. hazır olan tüm çelik fabrikaları).
    7. Seviye başına üretim hızı artar (ör. +%25); girdi ve enerji tüketimi de aynı oranda artar.
    8. Ele geçirilen tesis seviyesini ve deneyimini korur.
    9. Tesis kapanırsa seviyesi ve deneyimi de gider.
19. Şehir sayısı:
    1. Her ülkenin şehir sayısı büyüklüğüne ve nüfusuna göre belirlenir.
    2. Her ülkenin hangi idari seviyeyi şehir sayacağı veri dosyasında tanımlanır.
    3. Birimleri çok küçük olan ülkelerde küçük birimler birleştirilir (ör. Azerbaycan'ın rayonları).
    4. Birimleri çok büyük olan ülkelerde birimler daha ayrıntılı bir veri kaynağıyla bölünür.
20. Denge: [BALANCE.md](BALANCE.md)
21. Ordu: [MILITARY.md](MILITARY.md)
22. AI: [AI.md](AI.md)
