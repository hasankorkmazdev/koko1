1. Enerji tesisleri şehirlere kurulur ve slot kaplar.
2. Tesis türleri:
   1. Kömür santrali: 1 kömür → 4 enerji, 1 gün
   2. Doğalgaz santrali: 1 doğalgaz → 5 enerji, 1 gün
   3. Güneş enerjisi santrali: 1 enerji, 1 gün; yakıt gerektirmez
   4. Rüzgar enerjisi santrali: 3 enerji, 2 gün (günde 1,5); yakıt gerektirmez. En zayıf akarsudaki barajdan az üretir
   5. Baraj: 2 enerji × akarsuyun gücü, 1 gün; yakıt gerektirmez. Yalnızca akarsuyu olan ile, il başına bir tane kurulur ([BALANCE.md](BALANCE.md) 11).
3. Güneş ve rüzgar santrallerinin üretimi şehre göre değişmez.
4. Enerjiyi halk ve fabrikalar tüketir:
   1. Halk: milyon kişi başına günde 1,2.
   2. Fabrika: 1. seviyede günde 1,7; üretim hızı gibi her seviyede %25 artar ([MECHANICS.md](MECHANICS.md) 18.7). İnşaattaki, yıkılan ve AR-GE'deki fabrika da aynı enerjiyi harcar; durdurulan fabrika ile üretimi duran şehrin fabrikası harcamaz. Çıkarma tesisleri ve santraller enerji kullanmaz.
5. Enerji yetmezse:
   1. Halkın memnuniyeti düşer: karşılanmayan her %10 için 2,5 puan.
   2. Fabrikalar enerji ihtiyacının karşılanan oranı kadar hızla üretir (ör. enerjinin %60'ı varsa %60 hızla).
6. Elektrik şebekesi:
   1. Şebeke hatları oyun başında hazırdır.
   2. Şebekenin ülke genelinde tek bir seviyesi vardır; seviye yükselince tüm hatlar birlikte gelişir.
   3. Geliştirme şehir şehir ilerler; oyuncu tek kararla bütün ülke için başlatır:
      1. Süre: (180 gün + şehir başına 3 gün) × seviyenin süre çarpanı. Şehirler bu süreye eşit dağılır.
      2. Bedel şehir başınadır: nakit, çelik, çimento, demir, kimyasal ve krom. Her şehrin bedeli sırası gelince hazineden ve genel stoktan düşer.
      3. Sıradaki şehrin bedeli yetmiyorsa iş bekler, yetince kaldığı yerden sürer.
      4. Kapasite ve kayıp, biten şehirlerin oranında yeni seviyeye yaklaşır; son şehir bitince seviye çıkar.
      5. Aynı anda tek geliştirme yapılır. Şehir sayısı işin başındaki sayıdır, sonradan değişmez.
      6. İsyancı devlet ana ülkenin bitmiş seviyesiyle başlar, süren geliştirme ona geçmez.
   4. Şebeke seviyeleri (sayılar denge aşamasında ayarlanır):
      1. Seviye 1: kapasite 1.000, kayıp %20. Her ülke buradan başlar.
      2. Seviye 2: kapasite 2.000, kayıp %15; süre ×1; şehir başına 500 nakit, 20 çelik, 20 çimento, 10 demir, 6 kimyasal, 3 krom
      3. Seviye 3: kapasite 4.000, kayıp %10; süre ×1,5; bedel 2. seviyenin 2 katı
      4. Seviye 4: kapasite 8.000, kayıp %7; süre ×2; bedel 4 katı
      5. Seviye 5: kapasite 16.000, kayıp %5; süre ×3; bedel 8 katı
   5. Önce kapasitenin üstündeki enerji boşa gider, sonra kalanından kayıp düşülür.
   6. Bu dosyanın 5. maddesindeki enerji yeterliliği, halka ve fabrikalara ulaşan enerjiye göre hesaplanır.
7. Enerji dağıtımı:
   1. Oyuncu fabrikalara ve halka verilecek enerji oranını ülke genelinde tek bir ayarla belirler.
   2. Normal şartlarda ikisi de %100 alır.
   3. Enerji yetmediğinde üç seçenek vardır:
      1. Eşit: İkisi de aynı oranda alır.
      2. Önce fabrika: Fabrikalar tam alır, kalanı halka gider.
      3. Önce halk: Halk tam alır, kalanı fabrikalara gider.
   4. Oyun eşit ayarla başlar.
8. Birim: oyunda görünen 1 enerji 1 MW'tır, 1.000 MW'tan sonrası GW yazılır. Bu dosyadaki sayılar 1'liktir, oyun 20 ile çarpar ([RESOURCES.md](RESOURCES.md) 11): kömür santrali 80 MW, fabrika 34 MW.
