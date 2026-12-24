1. Doğal kaynaklar: petrol, doğalgaz, kömür, demir, krom, titanyum, kireçtaşı, altın, tarım arazisi (her şehirde vardır, sınıra sayılmaz)
2. Her şehirde max 3 kaynak olabilir.
3. Kaynaklar tükenmez.
4. Bilinen gerçek yataklar baştan açıktır; gizli yataklar haritada görünmez.
5. Gizli yataklar her oyunda rastgele seçilir; şehrin veri dosyasındaki, jeolojisine uygun listeden gelir.
6. Kaynak arama bir şehirde para ve oyun zamanı harcar; kaynak çıkmayabilir.
7. Reçeteler:
   1. Çelik fabrikası: 3 demir + 2 kömür + 1 krom → 3 çelik, 1 gün
   2. Rafineri: 2 petrol → 2 yakıt, 1 gün
   3. Çimento fabrikası: 2 kireçtaşı → 2 çimento, 1 gün
   4. İlaç fabrikası: 1 kimyasal → 4 ilaç, 2 gün
   5. Kimya tesisi: 1 petrol + 1 doğalgaz → 2 kimyasal, 1 gün
   6. Makine fabrikası: 3 çelik + 1 krom → 4 yedek parça, 2 gün
   7. Makine fabrikası: 3 çelik + 2 yedek parça + 1 krom → 1 makine, 3 gün
   8. Enerji: [ENERGY.md](ENERGY.md)
   9. Silah ve ekipman fabrikası: 1 çelik + 1 yedek parça → 20 tüfek, 1 gün
   10. Silah ve ekipman fabrikası: 2 çelik + 1 kimyasal → 10 mühimmat, 1 gün
   11. Silah ve ekipman fabrikası: 1 çelik + 1 kimyasal → 20 piyade teçhizatı, 1 gün
   12. Paletli araç fabrikası: 10 çelik + 1 makine + 2 titanyum → 1 tank, 5 gün
   13. Tekerlekli araç fabrikası: 6 çelik + 4 yedek parça → 1 topçu, 3 gün
   14. Tekerlekli araç fabrikası: 8 çelik + 4 yedek parça → 1 zırhlı araç, 3 gün
   15. Tekerlekli araç fabrikası: 3 çelik + 3 yedek parça → 1 tedarik kamyonu, 2 gün
   16. Silah, paletli ve tekerlekli araç fabrikalarının ürünleri genel stoğa gider.
   17. Ülkeler askeri ürün stoğuyla başlar; miktarlar denge aşamasında belirlenir ve başlangıç verisine yazılır: `INITIAL_DATA.md` 4.
8. Bir şehirde her kaynak için tek çıkarma tesisi kurulur; çalışırken makine, yedek parça ve enerji kullanmaz. Kurulumda gereken makine: [MECHANICS.md](MECHANICS.md) 5.4.
9. Çıkarma tesisinin taban üretimi (yoğunluk ve seviye hesabı: [BALANCE.md](BALANCE.md)):
    1. Demir, kömür, petrol, doğalgaz: günde 3
    2. Kireçtaşı: günde 2
    3. Krom: günde 1
    4. Titanyum: 2 günde 1
    5. Altın: 5 günde 1
    6. Tarım arazisi: günde 20 gıda
10. Titanyum tank üretiminde kullanılır; altın yalnızca pazarda satılır.
11. Sayılar denge aşamasında ayarlanır.
12. Dokümanlardaki ve veri dosyalarındaki miktar ve paralar 1'lik yazılır; oyun hepsini tek çarpanla büyütür (`economy.json`, QuantityBase: 20). Çarpan 20'nin katı olmalıdır ki seviye başına %25 artış küsurat vermesin.
    1. Çarpılanlar: üretim, tüketim, inşaat, stok, enerji, vergi, hazine ve bütün bedeller. Süreler, oranlar ve nüfus çarpılmaz.
    2. Makine, silah, teçhizat ve araçlar tane ile sayılır: miktarları çarpılmaz, birim fiyatları çarpılır.
