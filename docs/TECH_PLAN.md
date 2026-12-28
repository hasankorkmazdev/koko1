1. Performans:
   1. Yapılacak: bugünkü harita telefonda, oyun da orta seviye telefonda ve uzun süreli kullanımda ölçülecek. Tüm dünya haritası için telefonda ayrıntı seviyesi ve sadeleştirilmiş sınır çizgileri gerekecek.
2. Harita:
   1. İller veri dosyasından üçgenlenip tek mesh olarak çizilir.
   2. Kaydırma ve yakınlaştırma sadece kamerayı hareket ettirir.
   3. Uzakta ülkeler, yakında iller görünür.
   4. İl seçimi noktanın hangi ilde olduğunu hesaplayarak yapılır.
   5. Sınır politikası: tek kaynak Natural Earth, fiili kontrol geçerlidir. Kırım Rusya'da, Golan'ın çoğu ve Kudüs'ün tamamı İsrail'de, Kuzey Kıbrıs ayrı ülkedir (KKTC); kaynak onu tek il saydığı için 2000'deki beş ilçesine içeriden bölünür, iç sınırlar yaklaşıktır. Akrotiri ve Dhekelia Kıbrıs'ın illerine katılır. İsrail'in başkenti Tel Aviv'dir.
   6. Her ülkenin harita rengi bayrağının soluk tonudur (`ui.json`, `MapColor`). Hiçbir iki ülkenin rengi birbirine yakın olmaz, testler denetler. Haritadaki ülke adları soluk gri ve yarı saydamdır; şehir adları açık zeminde okunsun diye dolu açık renkte ve koyu kenarlıdır. Oyuncunun savaştığı ülkenin çevresi, kıyısı dahil soluk kiremit renkli bantla çizilir. İttifakın rengi henüz belirlenmedi. Yaklaşınca bütün ülkeler ortak toprak rengine döner; ülke rengi sınırın iç tarafında bant olarak kalır, şehir el değiştirince bant yeniden hesaplanır. Ekonomi ve Kaynak görünümlerinde renk her zoomda doludur.
   7. Arazi gölgesi hazır bir görselden okunur (Natural Earth SR_HR), yakınlaştıkça hafifler. Ekonomi ve Kaynak görünümlerinde kapanır.
   8. Göl ve nehirler ayrı dosyadadır (`map_water.bytes`, Natural Earth) ve yalnızca görüntüdür. Üç kademedir: uzakta büyük göller ve ana nehirler, yakınlaştıkça küçükler. Ekonomi ve Kaynak görünümlerinde soluklaşır. Göllerdeki adalar çizilmez. Kaynakta olmayan üç baraj nehri (Manavgat, Arahthos, Enguri) elle eklidir (`ExtraRivers.cs`).
   9. Ormanlar hazır bir yoğunluk görselinden okunur (Natural Earth I) ve ülke rengine hafif koyu yeşil karışır. Yakınlaşınca ormanlara ağaç grupları serpilir (`map_trees.bytes`); türü enleme ve engebeye göre yaklaşıktır. Yalnızca görüntüdür. Ekonomi ve Kaynak görünümlerinde kapanır.
   10. Yapımı biten her baraj, yakınlaşınca nehrin üstünde çizilir; yıkılınca kalkar. Yerleri `map_dams.json` dosyasındadır: gerçek barajın, şehrin içinde çizili en yakın suya oturtulmuş hali.
   11. Deniz bölgeleri (kural: `MECHANICS.md` 23) `map_sea.bytes` dosyasındadır: denizin hangi ile bağlı olduğu bir kez hesaplanır (`SeaBuilder.cs`), şehir el değiştirince yalnızca renkler ve çizgiler yenilenir. İtalya anakaraya harita dışından bağlandığı için elle anakara sayılır.
3. Arayüz (UI Toolkit, ölçüler onaylanan ekran tasarımından):
   1. Üst bar, hız kutusu, isyan düğmesi, alt şerit, renk açıklaması ve olay akışı: hazır.
      1. Harita görünümleri: Ekonomi ve Kaynak hazır. Siyasi, askeri, tedarik ve isyan görünümleri sonra eklenir.
   2. İl paneli, ülke paneli, Tesis Kur, vergi penceresi, Hazine ve teslimiyet ekranları: hazır.
      1. İttifak düğmeleri henüz bir şey yapmaz. Kaynak arama para ve süre harcar, ama gizli yatak verisi olmadığı için henüz kaynak bulmaz.
   3. Kaynak penceresi, bilgi penceresi, Stok ve Pazar ekranları: hazır.
      1. Kaynağın "Nereye gidiyor" ve "Ne yapabilirsin" bölümleri hazır. Öneriler sırayla eldeki tesisler, yeni tesis ve pazardır.
      2. Sevkiyat: karayolu, deniz ve hava hazır.
      3. Hava rotası hesabı ülke sayısının küpü kadar yer tutar; tüm dünya haritasında yöntem değişmelidir.
      4. Tesis Kur'daki "Eksiği al" düğmesi yeni pazar kuralına uymadığı için şimdilik kaldırıldı.
   4. Olay pencereleri. İsyan penceresi hazır; askeri bastırma düğmesi kapalıdır. Yapılacak: ordu artık oyunda olduğu için askeri bastırma eklenecek.
   5. Enerji ekranı: hazır. Diplomasi ekranı sırada; alt şeritteki yerinde şimdilik Seçenekler düğmesi durur.
   6. Fabrikalar ekranı: hazır.
   7. Savunma ekranı, haritadaki birlik kutuları, birlik tablosu ve savaş penceresi: hazır. Birbirine yakın iki şehrin kutusu uzak zoomda üst üste binebilir. Birlik satırındaki üç noktanın işi henüz belirlenmedi.
   8. Ana menü ve yeni oyun: hazır. Ülke seçimi, kayıt ve ayarlar sırada.
   9. Yeni pencere ortak temelden türetilir (`WindowBase.cs`). Kapatma düğmesi sağ üsttedir, adın solunda simge veya bayrak durur; geri oku yalnızca başka bir pencerenin yerine açılanlarda vardır.
4. Mekaniklerin koda geçişi:
   1. Tesisler:
      1. Ülke ve şehir bonusları geldiğinde bedel ve sürelere tek yerden eklenir (`OrderCosts.cs`).
      2. Yeni bir para veya miktar alanı eklenirse çarpanın uygulandığı yere de yazılır (`QuantityScaler.cs`).
   2. İsyan ve şehir sahipliği: hazır. Olaylar henüz yok.
      1. İsyancı devletin ülkelere mesafeleri ana ülkeden kopyalanır.
      2. Memnuniyeti düşen şehrin haritada kararması 16 kademede çizilir.
   3. Diplomasi: savaş ilanı, savaş puanı, haraçlı barış ve koşulsuz teslimiyet hazır. İttifak, ilişki puanı ve silahsızlandırma henüz yoktur.
   4. AI: pazar, isyana cevap ve tesis kararları hazır. Savaş kararları sırada.
      1. AI çok küçük miktarları satışa çıkarmaz; yoksa fiyatlar miktar çarpanına göre ayrışır.
   5. Ordu ve savaş: birlik şemaları, ekipman üretimi, birlik kurma ve terhis, günlük sarf, hareket, şehir savaşı ve ülkenin düşmesi hazır.
      1. Birlik parçalarının değerleri örnektir, denge ayarı yapılmadı.
      2. Eksik olanlar: savunma binaları, AI'ın saldırması, müttefik toprağından geçiş.
5. Telefon:
   1. APK üretiliyor (IL2CPP, ARM64, 26,4 MB, motor kodu kırpması kapalı); üst sınıf telefonda çalıştı, orta seviye telefonda ölçülecek.
   2. Sonuçlar hedefi tutmazsa önce Burst ve Job System devreye alınır.
   3. iOS, Android sürümü oturduktan sonra Unity Build Automation ile eklenir.
