1. Ülkeler arası üç ilişki durumu vardır: barış, savaş, ittifak.
2. Oyun başında ülkeler barış durumundadır. Tartışmalı toprağı olan ülke çiftleri savaşta başlar; liste veri dosyasındadır (`ui.json`, `StartingWars`).
3. Savaş ilanı ve savaş: [WAR.md](WAR.md)
4. Barış, savaş puanına göre yapılır ([WAR.md](WAR.md) 11):
   1. Puan 20'nin altındaysa AI barış yapmaz, savaş sürer.
   2. Puan 20 ve üstündeyse önde olan haraç ister, savaş biter:
      1. Savaş başladıktan en az 30 gün sonra istenebilir.
      2. Yenilen, günlük vergi gelirinin puanın yarısı kadar yüzdesini 180 gün öder (20 puanda %10, 60 puanda %30). Hazinesi yetmezse elindekini verir.
      3. Şehirler o anda kimin elindeyse onda kalır.
      4. İki ülke yeniden savaşırsa haraç kesilir.
      5. Düşmanın puanı 20 ve üstündeyse oyuncu haraç ödeyip barış yapabilir; ödeyip ödememek oyuncuya kalır.
   3. Puan 80 ve üstündeyse koşulsuz teslimiyet istenebilir; 30 gün beklenmez:
      1. Alınacak şehirler haritada tek tek seçilir, sayı sınırı yoktur. Savaşta alınan şehirler seçili gelir; seçimi kaldırılan geri verilir.
      2. Seçilen şehir kendi toprağına veya seçilmiş başka bir şehre komşu olmalıdır. Karadan ulaşılamayan yerlerde (adalar) bu aranmaz.
      3. Seçilen şehirlerin ürettiği kaynaklardaki payı stoktan kayıpsız geçer.
      4. Hepsi seçilirse ülke düşer (`MECHANICS.md` 1.3-1.5). Bir kısmı seçilirse ülke kalan şehirleri ve hazinesiyle sürer.
      5. Teslim olan ülkenin ordusu dağılır.
      6. Oyuncunun ülkesi teslim alınmaz; oyun yalnızca ülke düşünce biter.
   4. Barıştan sonra 30 oyun günü tekrar savaş ilan edilemez.
   5. Barışta bırakılan şehir artık eski sahibinin toprağı sayılmaz (`MECHANICS.md` 1.1).
   6. Haraç ve ilhak dışındaki şartlar:
      1. Silahsızlandırma (40 puan): ordu dağılır, 360 gün yeni birlik kurulamaz, haraç da ödenir.
      2. Kukla devlet (60 puan): ülke haritada kalır, gelirinin %30'unu süresiz öder, bağlı olduğu ülkeye savaş açamaz, savaşta alınan şehirleri geri alır. Oyunun amacı için ele geçirilmiş sayılır; 360 gün sonra ilhak edilebilir.
5. İttifak:
   1. Müttefikler birbirine saldıramaz.
   2. Müttefikler ortak düşmana karşı birlikte savaşır.
   3. İttifak bozulabilir; bozan ülkeyle diğer ülkelerin ilişki puanı düşer.
6. İlişki puanı:
   1. Her ülkenin diğer her ülkeye karşı -100 ile +100 arasında bir ilişki puanı vardır.
   2. İttifak teklifinin kabul edilip edilmemesi ilişki puanına bağlıdır; barışınki savaş puanına bağlıdır (4).
   3. Olaylar (savaş, ticaret, ihanet, yardım) ilişki puanını değiştirir.
   4. İlişki puanı zamanla yavaşça doğal ilişki değerine geri döner.
7. Doğal ilişki:
   1. Her ülke çiftinin olumlu veya olumsuz bir doğal ilişki değeri vardır; veri dosyasında tanımlıdır (ör. Türkiye–Azerbaycan yüksek olumlu).
   2. Oyun başında ilişki puanı doğal ilişki değerinden başlar.
   3. Doğal ilişki değerleri tek bir ölçüte dayanır: tarihi ve kültürel bağlar, mevcut ittifaklar.
8. İlişki puanı ve doğal ilişki AI ülkeleri arasında da geçerlidir.
9. Çok güçlenen ülkeye karşı diğer ülkeler ittifak kurabilir.
