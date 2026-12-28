# GeoWar

Android ve iOS için harita tabanlı, gerçek zamanlı strateji oyunu. Oyuncu bir ülkeyi yönetir: şehirlere tesis kurar, ekonomiyi büyütür, ordu kurup savaşır.

- Oyun kuralları: `docs/MECHANICS.md`; diğer kural dosyalarına oradan gidilir.
- Teknik plan ve hangi özelliğin hazır olduğu: `docs/TECH_PLAN.md`.

## Teknoloji

- Unity 6000.3.11f1 (C#), 2D, IL2CPP. Arayüz UI Toolkit, dikey ekran.
- Kayıt henüz yok; önce yerel JSON gelecek, bulut sonra.

## Mimari İlkeler

- Oyun mantığı (`Simulation/`, `Map/`) saf C#'tır, Unity'ye bağlı değildir.
- Veri akışı tek yönlüdür: `WorldState` -> UI. UI durumu doğrudan değiştirmez, komut sınıflarını çağırır (`*Commands.cs`).
- Rastgelelik tek, seed'li RNG'den gelir (`DeterministicRandom`); aynı girdi aynı sonucu verir.
- Ekonomi her karede değil oyun gününde bir hesaplanır. Veri düz dizilerde, hesaplar tam sayıyladır; ülkeler karelere dağıtılır, AI seyrek karar verir, günlük hesap bellek ayırmaz.
- Hedef orta seviye telefonda 60 FPS; performans iddiaları gerçek telefonda ölçülür.
- Dokunma hedefleri en az ~48dp.

## Klasörler

```
docs/                       Kural ve plan dokümanları
Assets/Scripts/Simulation/  Oyun mantığı (Unity'siz)
Assets/Scripts/Map/         Harita verisi, üçgenleme, il bulma (Unity'siz)
Assets/Scripts/Game/        Unity tarafı: çizim, kamera, oyun döngüsü; sahne boştur, gerisini GameBootstrap kurar
Assets/Scripts/Game/UI/     Ekranlar kodla kurulur; stiller Assets/Art/Resources/UI/GeoWar.uss
Assets/Scripts/Editor/      Derleme ve proje ayarları
Assets/Data/Resources/      Oyun verisi (JSON), harita (map_region.bytes), ülke başlangıçları (InitialData/)
Assets/Art/Resources/       Gölgelendiriciler, yazı tipleri, ikonlar, arayüz stilleri
IconSources/                İkonların orijinal görselleri
Tests/SimTests/             Oyun mantığı testleri
Tools/                      Ölçüm, harita üretimi, derleme kontrolü, telefon ve ikon betikleri
```

## Kod Standartları

- Kod ve adlar İngilizce; yorumlar ve dokümanlar Türkçe olabilir.
- Sınıf/metot `PascalCase`, alan `_camelCase`, yerel değişken `camelCase`.
- Küçük, tek sorumluluklu sınıflar.
- Magic number kullanma. Denge değerleri (maliyet, süre, üretim, güç) koda değil veri dosyalarına yazılır.
- Yeni özellikte önce veri ve mantık, sonra UI.
- Her mantık değişikliğinde ilgili testi ekle/güncelle ve çalıştır.

## Çalışma Kuralları (Claude için)

- Büyük bir değişiklikten önce kısa bir plan sun; mimariyi değiştiren kararları sormadan verme.
- Mevcut yapıya uy; istenmeyen refactor yapma.
- Platforma özel kod `#if UNITY_ANDROID` / `#if UNITY_IOS` ile sınırlandırılır.
- Sınırlar ve tartışmalı bölgeler `docs/TECH_PLAN.md` 2.5'teki politikaya uyar.
- Resim dosyalarını (simgeler, kaynak görselleri, png/jpg vb.) asla silme; içerik kaldırılsa bile resim kalır. Gerekirse taşınabilir; üzerine yazmak için önce kullanıcıdan izin al.
- Oyun kuralı, reçete veya denge değeri eklendiğinde, değiştiğinde ya da kaldırıldığında aynı işte ilgili `docs/` dosyasını ve wikiyi de güncelle: anlatım metinlerini (`Tools/WikiBuilder/Pages`) düzelt, wikiyi yeniden üret.
- İstenen işin dışında fark ettiğin sorunları o an düzeltme; `docs/ISSUES.md` dosyasına yeni madde olarak yaz: sorun, nerede olduğu, nasıl görüldüğü. Kullanıcı istemeden maddeleri işleme. Düzelen veya geçersiz kalan maddeyi sil. Dosya düz numaralı listedir, başlık ve bölüm içermez.

## Komutlar

```
# Testler:              dotnet run --project Tests/SimTests -c Release
# Hesap ölçümü:         dotnet run --project Tools/SimBenchmark -c Release
# Unity derleme kontrolü: dotnet build Tools/UnityCompileCheck -c Release
# İkon üretimi:         powershell -ExecutionPolicy Bypass -File Tools/BuildIcons.ps1
# Harita üretimi:       dotnet run --project Tools/MapBuilder -c Release -- <admin1.geojson> Assets/Data/Resources/map_region.bytes region
# Haritada il bölme:   dotnet run --project Tools/MapBuilder -c Release -- <harita.bytes> <çıktı.bytes> split   (kaynak geojson gerekmez; bölünecekler ProvinceSplits.cs)
# Göl ve nehir üretimi: dotnet run --project Tools/MapBuilder -c Release -- <Natural Earth geojson klasörü> Assets/Data/Resources/map_water.bytes water Assets/Data/Resources/map_region.bytes
# Ağaç üretimi:        dotnet run --project Tools/MapBuilder -c Release -- Assets/Art/Resources/Relief Assets/Data/Resources/map_trees.bytes trees Assets/Data/Resources/map_region.bytes Assets/Data/Resources/map_water.bytes
# Deniz bölgeleri:    dotnet run --project Tools/MapBuilder -c Release -- Assets/Data/Resources/map_region.bytes Assets/Data/Resources/map_sea.bytes sea
# Wiki üretimi:         dotnet run --project Tools/WikiBuilder -c Release   (çıktı Build/Wiki/index.html; anlatım metinleri Tools/WikiBuilder/Pages)
# Oyunu aç (Windows):   powershell -ExecutionPolicy Bypass -File Tools/Run.ps1
# Oyunu aç (telefon):   powershell -ExecutionPolicy Bypass -File Tools/Run.ps1 -Phone
# Telefon bağlantısı:   powershell -ExecutionPolicy Bypass -File Tools/AdbWifi.ps1 [-Pair]
# Unity:                "C:\Program Files\Unity\Hub\Editor\6000.3.11f1\Editor\Unity.exe"
# adb:                  <Unity>\..\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe
# Build (Android):      <Unity> -batchmode -nographics -projectPath <repo> -buildTarget Android -executeMethod GeoWar.EditorTools.GeoWarBuild.BuildAndroid -logFile <log>
# Build (Windows):      <Unity> -batchmode -nographics -projectPath <repo> -buildTarget Win64 -executeMethod GeoWar.EditorTools.GeoWarBuild.BuildWindows -logFile <log>
# Windows testi:        Build/Windows/GeoWar.exe -geowarTestSeconds 22 -geowarScreenshot <png> -screen-width 390 -screen-height 844 -screen-fullscreen 0 -logFile <log>
#                       -geowarPerfTest eklenirse 200 ülke, 20.000 tesis, arayüzsüz
# Telefona kurma:       adb install -r Build/Android/GeoWar.apk
# Oyunu açma:           adb shell am start -n com.geowar.game/com.unity3d.player.UnityPlayerGameActivity
# Günlük:               GeoWarStartup, GeoWarPerf, GeoWarUi satırları; telefonda adb logcat -s Unity:I, hatalar adb logcat -s Unity:E
```

## Açık Kararlar

- Tek oyunculu mu, çok oyunculu (online) mi? Çok oyunculuysa sunucu mimarisi baştan planlanmalı.
- Monetizasyon: reklam, uygulama içi satın alma, ücretli?
