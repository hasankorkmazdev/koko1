1. Enerji tesisleri şehirlere kurulur ve slot kaplar.
2. Tesis türleri:
   1. Kömür santrali: 1 kömür → 4 enerji, 1 gün
   2. Doğalgaz santrali: 1 doğalgaz → 5 enerji, 1 gün
   3. Güneş enerjisi santrali: 1 enerji, 1 gün; yakıt gerektirmez
   4. Rüzgar enerjisi santrali: 3 enerji, 2 gün (günde 1,5); yakıt gerektirmez. En zayıf akarsudaki barajdan az üretir
   5. Baraj: 2 enerji × akarsuyun gücü, 1 gün; yakıt gerektirmez. Yalnızca akarsuyu olan ile, il başına bir tane kurulur ([BALANCE.md](BALANCE.md) 12).
3. Güneş ve rüzgar santrallerinin üretimi şehre göre değişmez.
4. Enerjiyi halk ve fabrikalar tüketir:
   1. Halk: milyon kişi başına günde 1,2.
   2. Fabrika: günde 1,7. Çıkarma tesisleri ve santraller enerji kullanmaz.
5. Enerji yetmezse:
   1. Halkın memnuniyeti düşer: karşılanmayan her %10 için 2,5 puan.
   2. Fabrikalar enerji ihtiyacının karşılanan oranı kadar hızla üretir (ör. enerjinin %60'ı varsa %60 hızla).
6. Elektrik şebekesi:
   1. Şebeke hatları oyun başında hazırdır.
   2. Şebekenin ülke genelinde tek bir seviyesi vardır; seviye yükselince tüm hatlar birlikte gelişir.
   3. Geliştirme için çelik kullanılır; malzeme genel stoktan düşer ve şebeke hemen gelişir. Miktarlar veri dosyasındadır.
   4. Şebeke seviyeleri (sayılar denge aşamasında ayarlanır):
      1. Seviye 1: kapasite 1.000, kayıp %20
      2. Seviye 2: kapasite 2.000, kayıp %15
      3. Seviye 3: kapasite 4.000, kayıp %10
      4. Seviye 4: kapasite 8.000, kayıp %7
      5. Seviye 5: kapasite 16.000, kayıp %5
   5. Önce kapasitenin üstündeki enerji boşa gider, sonra kalanından kayıp düşülür.
   6. 5. kuraldaki enerji yeterliliği, halka ve fabrikalara ulaşan enerjiye göre hesaplanır.
7. Enerji dağıtımı:
   1. Oyuncu fabrikalara ve halka verilecek enerji oranını ülke genelinde tek bir ayarla belirler.
   2. Normal şartlarda ikisi de %100 alır.
   3. Enerji yetmediğinde üç seçenek vardır:
      1. Eşit: İkisi de aynı oranda alır.
      2. Önce fabrika: Fabrikalar tam alır, kalanı halka gider.
      3. Önce halk: Halk tam alır, kalanı fabrikalara gider.
   4. Oyun eşit ayarla başlar.
