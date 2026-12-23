1. Altyapı:
   1. Oyun mantığı Unity'den bağımsız C# kütüphanesi olur: Assets/Scripts/Simulation.
   2. Denge ve reçete verileri Assets/Data içindeki JSON dosyalarında durur.
   3. Testler ve ölçüm araçları Unity'yi açmadan .NET ile çalışır: Tests, Tools.
   4. Unity projesi repo kökünde, Unity 6000.3.11f1 ile kurulur.
2. Ekonomi çekirdeği:
   1. Reçeteler, stok, enerji, memnuniyet, nüfus, vergi ve pazar günlük hesaplanır.
   2. Veri düz dizilerde tutulur, hesaplar tam sayıyla yapılır, her gün için bellek ayrılmaz.
   3. Aynı seed aynı sonucu verir.
   4. Hesap ülke başına çağrılabilir, böylece ülkeler karelere dağıtılabilir.
3. Performans bütçesi:
   1. 1x hızda bir gün 5 saniyedir (economy.json, SecondsPerDay); 3x hızda saniyede 0,6 gün hesaplanır. Ölçümler daha zorlu olan saniyede 3 günle yapıldı.
   2. Orta seviye telefonda bir gün, ülkelere dağıtıldığında kareyi bozmamalı; hedef 60 FPS.
   3. Ölçüm önce bilgisayarda, sonra gerçek telefonda yapılır.
   4. İlk bilgisayar ölçümü (tek çekirdek, Unity dışında): 20.000 tesiste gün başına 0,87 ms, 160.000 tesiste 4,08 ms, gün içinde bellek ayırma yok.
   5. Bu ölçümde tesis kurma, şirket kasası, AI'ın gerçek kararları, ordu ve savaş henüz yok.
   6. Unity içinde ilk ölçüm (Windows, Mono, 20.000 tesis, 102.522 köşe): 60 FPS sınırında, en yavaş kare 16,9 ms, gün 1,2-1,3 ms, karede hesap en kötü 0,14 ms, başlatma kodu 38 ms. Bu telefon sonucu değil.
   7. Telefon ölçümü, arayüzsüz (POCO F5 Pro, IL2CPP, 200 ülke, 20.000 tesis, yaklaşık 20 saniye): 60 FPS, kaçan kare yok, gün 2,7-4,8 ms, karede hesap en kötü 0,79 ms.
   8. Telefon ölçümü, arayüzle (9 ülke, 301.330 köşe, 178.053 üçgen, yaklaşık 2 dakika): 60 FPS, dokunulmazken kaçan kare çok nadir (5 saniyelik 23 dilimin birinde 3 kare), kaydırırken 5 saniyede bir kare 25-34 ms, başlatma kodu yaklaşık 145 ms, bellek yaklaşık 332 MB, ısınma uyarısı yok.
   9. Bu telefon üst sınıf bir işlemciye sahip (Snapdragon 8+ Gen 1); orta seviye telefon ve uzun süreli kullanım henüz ölçülmedi.
   10. Panel ve Tesis Kur ile 3 dakikalık elle kullanım: 60 FPS, 0 hata; dokunurken 5 saniyede 1-5 kare 25-58 ms. Bellek 332 MB'tan 507 MB'a çıktı, 329 MB'ı sınıflandırılamayan bölümde. Sızıntı olup olmadığı henüz bilinmiyor, ölçülecek.
   11. AI tesis kararlarıyla SimBenchmark (2026-12-22, bilgisayar): 20.000 tesiste gün 1,2 ms, 160.000 tesiste 6,4 ms; aynı makinede önceki commit 1,4 ve 6,8 ms. Bu dünyalarda bütün slotlar dolu olduğu için AI tesis kurmuyor, yalnızca durdurup başlatıyor; kurmanın maliyeti ölçülmedi.
4. Harita:
   1. İller veri dosyasından üçgenlenip tek mesh olarak çizilir.
   2. Kaydırma ve yakınlaştırma sadece kamerayı hareket ettirir.
   3. Uzakta ülkeler, yakında iller görünür.
   4. İl seçimi noktanın hangi ilde olduğunu hesaplayarak yapılır.
   5. Her ülkenin hangi idari seviyeyi şehir sayacağı veri dosyasında tanımlanır.
   6. Türkiye ve komşularının dolgusu 102.522 köşe, 78.649 üçgen tutar; iller ham detayda, arka plan karası 0,04 derecelik ızgarada. Çizgilerle birlikte toplam 301.330 köşedir.
   7. Tüm dünya aynı detayda 907.317 köşe, 614.624 üçgen tutuyor; telefonda ayrıntı seviyesi şart, sınır çizgileri de sadeleştirilmeli.
   8. 18 ülke ve 376 şehirle dolgu 99.571 köşe, 90.838 üçgen; çizgilerle toplam 411.755 köşe, 246.930 üçgen. Rusya 133.158 ham köşeden 0,02 derecelik sadeleştirmeyle yaklaşık 21.600 köşeye indi; komşu iller ortak sınırda aynı köşeleri kullanır (`Tools/Shared/RingSimplifier.cs`). Bu harita telefonda henüz ölçülmedi.
   9. Sınır politikası: tek kaynak Natural Earth, fiili kontrol geçerlidir. Kırım Rusya'da, Golan'ın çoğu ve Kudüs'ün tamamı İsrail'de, Kuzey Kıbrıs ayrı ülkedir (KKTC). Akrotiri ve Dhekelia Kıbrıs'ın illerine katılır. İsrail'in başkenti Tel Aviv'dir.
   10. Toprağı tartışmalı ülke çiftleri savaşta başlar (`ui.json`, `StartingWars`): İsrail-Filistin, İsrail-Suriye, İsrail-Lübnan. Ukrayna oyunda olmadığı için Kırım'ın savaşı yoktur.
   11. Her ülkenin harita rengi bayrağının soluk tonudur (`ui.json`, `MapColor`). Hiçbir iki ülkenin rengi birbirine yakın olmaz, testler denetler. Haritadaki bütün adlar soluk gri ve yarı saydamdır. Oyuncunun savaştığı ülkenin çevresi, kıyısı dahil soluk kiremit renkli bantla çizilir (`MapView.cs`, `RefreshWarBorders`). İttifakın rengi henüz belirlenmedi.
5. Arayüz sırası (UI Toolkit, ölçüler onaylanan ekran tasarımından):
   1. Üst bar, hız kutusu, isyan düğmesi (yalnızca isyan varken sol üstte), alt şerit, renk açıklaması ve harita görünümü: hazır; düğmelerin açacağı pencereler sonraki adımlarda. Üst barda Hazine vergiyi, Enerji Enerji ekranını açar.
      1. Olay akışı sol üstte durur (`EventFeedView.cs`): alınan ve kaybedilen şehir, düşen ülke, oyuncunun isyan çıkan şehri ve geliştirmeye hazır hale gelen devlet tesisi. Olayları gün bitince `EventWatcher.cs` bir önceki günle karşılaştırarak bulur, `EventLog.cs` saklar; testlidir. Aynı gün aynı türden olanlar tek satırda toplanır. Saklanan ve görünen satır sayısı `ui.json` dosyasındadır (`EventLogLimit`, `EventLogVisible`).
      2. Harita görünümleri sağ alttadır (`MapViewButtons.cs`); düğmeler `ui.json` `MapViews` listesinden gelir, açık düğmeye tekrar dokunmak görünümü kapatır. Şimdilik yalnızca Kaynak vardır: oyuncunun şehirlerinde bilinen yataklar alt alta, simge ve yoğunluğuyla (ör. ×2) görünür (`DepositIconsView.cs`). Tarım arazisi her şehirde olduğu için gösterilmez. Siyasi, askeri, tedarik ve isyan görünümleri sonra eklenir.
   2. İl paneli, ülke paneli ve Tesis Kur: hazır; ülke panelinde savaş ilanı, savaş puanı, haraçlı barış ve teslimiyet çalışır, ittifak düğmeleri henüz bir şey yapmaz. Kaynak ara onay penceresi açar, parayı alır ve süreyi işletir; gizli yatak verisi olmadığı için henüz kaynak bulmaz.
      1. Vergi ayarı: il panelindeki kutudan veya üst bardaki Hazine'den açılan pencere; Hazine'den açılınca oran doğrudan tüm şehirlere yazılır. Seçilen oran 1 Ocak'ta yürürlüğe girer, tek düğme aynı kararı tüm şehirlere yazar. Penceredeki terazi seçilen orana göre eğilir; dengesi, verginin memnuniyeti tek başına düşük memnuniyet sınırına indirdiği orandır. Takvim simülasyondadır (`WorldState.StartDate`), başlangıç tarihi `ui.json`'dan gelir.
      2. Onay bekleyen varsayımlar: oran %0-100 arasında 5'er 5'er değişir (economy.json), başlangıç %20; karar 1 Ocak'a kadar değiştirilebilir; şehir el değiştirince yürürlükteki oran şehirle gider, eski sahibin kararı düşer; tavizdeki şehirde vergi alınmaz, süre bitince yürürlükteki oran geri gelir; AI vergisini değiştirmez.
      3. Haritaya dokununca ekranda adı yazan yer açılır: uzak görünümde yabancı ülkenin paneli açılır ve ülke çerçevelenir, yakında şehrin paneli açılır (`MapLabelsView.cs`, `IsCountryView`). Uzakta aynı ülkeye ikinci dokunuş altındaki şehri açar ve şehir adlarının göründüğü yakınlığa gelir; ülke paneli bunun için 0,3 saniye bekler (`GameUi.cs`, `SecondTapSeconds`). Yabancı şehir panelinin altındaki şerit ülke paneline geçirir. Oyuncunun toprağında her yakınlıkta şehir açılır.
      4. Teslimiyet ekranı (`SurrenderView.cs`) haritayı şehir seçme düzenine alır: oyun durur, dokunuş yalnızca şehir seçer veya bırakır, seçilen iller oyuncunun rengiyle boyanır (`MapView.cs`, `ShowOffer`). Şehrin seçilip seçilemeyeceğine simülasyon karar verir (`SurrenderCommands.cs`).
   3. Kaynak penceresi, raptiyeyle üst bara taşıma ve kaynak kartından açılan bilgi penceresi (fiyat, reçete, kullanım yerleri, şehir bazında üretim): hazır.
      1. Stok ekranı (Kaynak ve Savunma sekmeleri, kaç gün yeteceği) ve Pazar ekranı (fiyat, elle alım satım): hazır.
      2. Pazar ülkelerin sınırlı teklifleriyle çalışır; yol ücreti başkentler arası mesafeden hesaplanır. AI'ın elinde tuttuğu stok `MarketReserves.cs` dosyasında, süreleri `economy.json` dosyasının `Balance` bölümündedir (`docs/AI.md` 1.2 ve 1.3). AI satış listesini haftada bir, ülkeye göre kayan bir günde günceller (`MarketListIntervalDays`, `docs/AI.md` 1.4); satın alma her gün sürer.
      3. Sevkiyat: karayolu, deniz ve hava çalışır; rota, süre, kapasite ve yoldaki mallar koda geçti. Demiryolu kararla şimdilik yoktur.
      4. Hava rotasının geçtiği ülkeler harita ile oyun başında hesaplanır: ülke sayısının küpü kadar yer tutar, tüm dünya haritasında yöntem değişmelidir.
      5. Tesis Kur'daki "Eksiği al" düğmesi yeni pazar kuralına uymadığı için şimdilik kaldırıldı.
      6. Kaynak penceresi ve bilgi penceresi her kaynakta iki bölüm gösterir (`ResourceAdviceParts.cs`). "Nereye gidiyor" tüketimi kullanım yerine böler: her ürünün üretimi, santraller, halk, ordu ve fabrika bakımı (`ResourceUses.cs`, günlük hesap yazar). "Ne yapabilirsin" en fazla dört satırdır (`ResourceAdvice.cs`): önce eldeki tesisler (enerji eksiği, girdisi veya bakımı eksik duran tesisler, yükseltmeye hazır tesis), sonra boş slotlu şehirde en çok kazandıran yeni tesis, en son yolu açık en ucuz satıcı. Satırın düğmesi ilgili yere gider; "Kur" Tesis Kur'u o şehirde, tesis ve ürünü seçili açar. Kazanç son biten günün koşullarıyla günlük net artıştır; kaynağı kullanan fabrikalar da hızlanacağı için enerji önerisi yalnızca net artış varsa çıkar. Kalan süre gün, ay veya yıl yazılır; uyarı rengi `ui.json` `BarWarningDays` gününden kısa sürede çıkar.
   4. Şirket teklifi ve olay pencereleri. İsyan penceresi hazır; askeri bastırma düğmesi ordu gelene kadar kapalıdır.
   5. Enerji ekranında talep üsttedir, altında iki sekme vardır: Altyapı (şebeke geliştirme, dağıtım önceliği) ve Üretim (günlük üretim, santraller); hazır. Diplomasi ekranı sırada; alt şeritteki yerinde şimdilik Seçenekler düğmesi durur.
   6. Fabrikalar ekranı hazır (`FactoriesView.cs`): ülkenin bütün tesisleri şehir şehir değil tür tür listelenir; önce üretimi duranlar, sonra geliştirmeye hazır olanlar, sonra çalışanlar gelir. Alt şeritteki düğmesinden açılır; düğmenin köşelerinde duran (sağda) ve geliştirmeye hazır (solda) tesislerin sayısı yazar.
      1. Duran türün düğmesi Pazar'ı eksik kaynağın teklifleriyle açar. Eksik kaynak tesis durduğu anda yazılır (`WorldState.FacilityMissing`), çünkü stok gün içinde sonradan dolabilir.
      2. Geliştir düğmesi türün hazır tesislerinin tümünü tek onayla geliştirir; nakit ve malzeme yetmiyorsa sırayla yettiği kadarını (`FacilityCommands.CollectAffordable`). Pencere şehir panelindekiyle aynıdır (`UpgradeView.cs`).
      3. Satıra dokununca türün sayfası açılır (`FactoryTypeView.cs`): şehirler, ürünleri, seviyeleri ve durumları. Şehre dokunmak haritayı oraya götürür ve tesisi seçer. Özet `FacilityOverview.cs` dosyasındadır ve testlidir.
   7. Askeri ekranı: şema listesi, yeni şema ve şema düzenleme hazır. Birlikler sekmesi Kara, Hava ve Deniz diye ayrılır; Kara sekmesinde birlik kurulur ve kurulmuş birlikler yeri, eğitimi, gücü ve ekipman doluluğuyla tabloda listelenir. Haritadaki birlik kutuları hazır (`UnitPlaces.cs`, `MapLabelsView.cs`): birbirine yakın iki şehrin kutusu uzak zoomda üst üste binebilir. Kutunun açtığı tabloda (`CityUnitsView.cs`) birlik seçilir; seçili birlikler haritadan hedef alır (`MarchPopupView.cs`, `MarchLinesView.cs`). Satırdaki üç noktanın işi henüz belirlenmedi.
   8. Ana menü (`MainMenuView.cs`) hazır: alt şeritteki Seçenekler düğmesinden ve oyun bitti penceresinden açılır, açıkken oyun durur. "Yeni oyun" onay ister, sonra eski oturumu, haritayı ve arayüzü silip sonraki karede başlangıç verisiyle yenisini kurar (`GameRunner.cs`, `EndGame`, `StartGame`). Uygulama açılınca menü gelmez, oyun doğrudan başlar. Ülke seçimi, kayıt ve ayarlar sırada.
   9. Bütün pencereler ortak temelden türer (`WindowBase.cs`); çerçeve, başlık, kapatma, telefonun geri hareketi ve günlük yenileme oradadır, yeni pencere de oradan türetilir.
      1. Kapatma düğmesi her pencerede sağ üsttedir.
      2. Geri oku yalnızca başka bir pencerenin yerine açılanlarda vardır ve ona döner (ülke paneli, Tesis Kur, tesis türü, şema, Birlik Konuşlandır); bunlarda kapatma düğmesi öncekini de kapatır. Ülke paneli haritadan açılınca dönülecek şehir olmadığı için ok gizlenir.
      3. Adın solunda her pencerede bir simge durur; şehir ve ülke panelinde yerinde bayrak vardır.
6. Mekaniklerin koda geçiş sırası:
   1. Tesis kurma, inşaat süresi, kapatma, seviye, deneyim ve kombina: mantığı hazır, testli. Ürün Tesis Kur'da ve şehir panelindeki ÜRÜN penceresinde seçilir. Üretim şehir panelinden durdurulup başlatılır (`FacilityCommands.TrySetPaused`). Tesis de aynı panelden, onay penceresiyle yıkılır (`CloseFacilityView.cs`); kurulum 120, yıkım 30 gündür (`economy.json`, `BuildDays` ve `DemolishDays`).
      1. Slot sayısı oyun başında bir kez hesaplanır: 3 + nüfus / 1,5 milyon, en çok 14. Ülkenin zenginliği henüz katılmadı.
      2. Tesisler slot dizisinde sabit durur; boş slot bellek ve hesap maliyeti getirmez.
      3. Onay bekleyen varsayımlar: AR-GE sırasında tesis çalışır, en yüksek seviye 5, yükseltme bedeli kurulum bedelinin seviye başına %50'si, devlet şirket tesisini kapatamaz, liman kıyı ister, süren yıkım şehir el değiştirince iptal olur.
      4. Kurulum, yükseltme, kaynak arama, eğitim ve şebekenin bedeli ile süresi tek yerden okunur (`OrderCosts.cs`); ülke ve şehir bonusları geldiğinde yalnızca oraya eklenir.
      5. Miktar ve para çarpanı veri yüklenirken bir kez uygulanır (`QuantityScaler.cs`); günlük hesap çarpanı bilmez. Yeni bir para veya miktar alanı eklenirse oraya da yazılır.
      6. Ülkelerin başlangıç parası, stoğu, şemaları, birlikleri ve tesisleri `InitialData` klasöründen okunur (`InitialData.cs`); kurallar `docs/INITIAL_DATA.md` dosyasındadır.
   2. Şirketler ve kasaları.
   3. Olaylar ve isyan: isyan mantığı ve şehir sahipliği hazır, testli; olaylar henüz yok.
      1. Şehirler dizide sabit durur, sahibi CityOwner'dan okunur; ülkenin şehir ve slot listeleri yalnızca şehir el değiştirince yeniden kurulur. Fetih de bunu kullanacak.
      2. İsyancı devletler için dizilerin sonunda boş ülke yerleri ayrılır (economy.json, RebelStateSlots). Yer kalmazsa isyan söner, şehir ülkede kalır.
      3. Onay bekleyen varsayımlar: isyancı devlete şehrin nüfus payı kadar stok ve şebeke kapasitesi geçer, para geçmez; isyancı devlet ana ülkeyle savaşta başlar ve mesafeleri ana ülkeden kopyalanır; hazine vergilerden dolar.
      4. Askerlerin isyancı devlete geçmesi henüz yoktur; şehri elden çıkan birlik başkente çekilir. İsyancı devletin şehri savaşla geri alınır; garnizonu ana ülkeninki gibidir. AI pazarda alım satım yapar, isyana cevap verir ve tesis kurar (6.5).
      5. Onay bekleyen varsayım: isyan penceresi kendiliğinden açıldıktan sonra 30 gün yeniden açılmaz (economy.json, RebellionAlertGapDays). Bu süre olmazsa kıtlıkta cevap verilen isyanın yerine hemen yenisi çıkar ve pencere arka arkaya açılır.
      6. Kararma 16 kademelidir ve memnuniyet %40'ın altına inince başlar; renkler yalnızca kademe değişince gönderilir.
   4. Diplomasi: savaş ilanı hazır, testli (`WarCommands.cs`, kuralları `docs/WAR.md` 2); onay penceresinden başlar (`DeclareWarView.cs`). Savaş puanı (`WarScore.cs`), haraçlı barış (`PeaceCommands.cs`, `Tributes.cs`) ve koşulsuz teslimiyet (`SurrenderCommands.cs`) hazır, testli; kuralları `docs/DIPLOMACY.md` 4 ve `docs/WAR.md` 11, sayıları economy.json dosyasındadır. Haraç `TributeView.cs` penceresinden onaylanır. İttifak, ilişki puanı, silahsızlandırma ve kukla devlet henüz yoktur. AI savaş ilan etmez ve barış teklif etmez.
   5. AI kararları:
      1. Tesis kararları hazır, testli (`AiFacilities.cs`, kuralları `docs/AI.md` 2, sayıları economy.json `Balance` bölümündedir). Ülke kararını kendi günlük hesabının sonunda, 10 günde bir verir; oyuncunun komutlarını kullanır (`FacilityCommands`, `EnergyCommands`).
      2. İnşaatı süren tesislerin üretimi ülkenin günlük hesabında yazılır (`WorldState.PlannedOutputMilli`, `PlannedEnergyMilli`); pazarda karşılanmayan talep pazar kapanırken yazılır (`WorldState.MarketUnmetMilli`).
      3. AI'ın satışa çıkardığı miktar, çarpanla küçülmeyen en küçük miktardan azsa satışa çıkmaz (`EconomySimulator.TradeForCountry`). Bu olmadan durdurulan madenin kalan küsuru 1 ve 100 çarpanlı dünyalarda farklı günlerde tükeniyor, fiyatlar ayrışıyordu.
      4. AI şimdilik tesis geliştirmez, kaynak aramaz, tesis yıkmaz; savaş kararları sırada.
   6. Ordu ve savaş: ordunun kuralları `docs/MILITARY.md`, savaşınkiler `docs/WAR.md` dosyasındadır.
      1. Birlik şemaları hazır, testli: ülke başına `WorldState.CountryTemplates`; parça değerleri ve türler `military.json` dosyasından okunur. Oyun garnizon ve piyade şemasıyla başlar, kalanını oyuncu kurar. Değerler örnektir, denge ayarı yapılmadı.
      2. Ekipman üretimi hazır, testli: üç savunma fabrikası yedi ürünü genel stoğa koyar.
      3. Birlik kurma hazır, testli (`UnitCommands.cs`): ülke başına `WorldState.CountryUnits`. Eğitim ve ekipman tamamlama, gün kapanınca oyun saatinden çağrılır. Günlük gıda ve yakıt sarfı hazır, testli (`UnitSupply.cs`); karşılanan oran `WorldState.CountrySupply` dizisine yazılır ve savaşta gücü belirler. AI birlik kurmaz.
      4. Hareket ülke içinde hazır, testli (`UnitRoutes.cs`, `UnitMarchCommands.cs`): ülke başına `WorldState.CountryMarches`. Düşman hedefinde yol komşu şehirde biter, saldırı oradan başlar. Müttefik toprağından geçiş henüz yoktur.
      5. Onay bekleyen varsayımlar: eğitim 7 gün, bir seferde en çok 20 birlik, kurulmuş birlik şema değişikliğini izlemez, şehri elden çıkan birlik başkente çekilir.
      6. Şehir savaşı hazır, testli: süren savaşlar `WorldState.Battles` listesindedir (`CityBattles.cs`), ekipman ve mühimmat kaybı `BattleLosses.cs`, şehirle alınan stok `CityLoot.cs` dosyasındadır, sayılar ve bonuslar `military.json` dosyasının `Battle` bölümündedir. Şehrin el değiştirmesi isyanla ortaktır (`CityHandover.cs`). Ekranı: haritadaki skor (`MapLabelsView.cs`) ve saldırı oku (`MarchLinesView.cs`), savaş penceresi (`BattleView.cs`) ve haber (`BattleNewsView.cs`).
      7. Ülkenin düşmesi hazır, testli (`CountryFalls.cs`, kuralları `MECHANICS.md` 1): şehir el değiştirdiği gün bakılır, oran economy.json dosyasındadır (CountryFallPermille). Başka ülkenin düşmesi haberle, oyuncununki `GameOverView.cs` penceresiyle bildirilir; yeniden başlatma henüz yoktur.
      8. Savaşta eksik olanlar: savunma binaları, AI'ın saldırması. AI ülkesinin birlikleri yalnızca durdukları şehri savunur. Türkiye ve Suriye dışındaki ülkeler mühimmatsız başladığı için saldırıya karşılık veremez.
7. Telefon:
   1. APK üretiliyor (IL2CPP, ARM64, 26,4 MB, motor kodu kırpması kapalı); üst sınıf telefonda çalıştı, orta seviye telefonda ölçülecek.
   2. Sonuçlar hedefi tutmazsa önce Burst ve Job System devreye alınır.
   3. iOS, Android sürümü oturduktan sonra Unity Build Automation ile eklenir.
