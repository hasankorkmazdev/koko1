1. Bilinen yataklar rastgele dağıtılmaz, gerçek dağılıma yakın verilir.
2. Tarım dışındaki kaynaklar az ilde ve yoğun bulunur; her ilde kaynak olmaz. Tarımda yoğunluk yoktur.
3. Yatak hesabı:
   1. Dünya kapasitesi = günlük talep × 0,8
   2. Ülke kapasitesi = dünya kapasitesi × ülkenin payı
   3. Yoğunluk = ülke kapasitesi ÷ (yatak sayısı × taban hız); küsüratsızdır, en yakın tam sayıya yuvarlanır ve en az 1'dir.
   4. İlin üretimi = taban hız × yoğunluk × seviye çarpanı
4. Milyon kişi başına günlük talep: gıda 4, petrol 0,6, doğalgaz 0,7, kömür 0,6 (enerji payları varsayımdır).
5. Dünya kapasitesi (1. seviye, günlük): petrol 300, doğalgaz 350, kömür 350, demir 120, kireçtaşı 70, krom 40, titanyum 10, altın 5.
6. Demir, krom ve kireçtaşı talebi inşaattan gelir. Altın şimdilik tüketilmez, titanyumu yalnızca tank üretimi harcar. Yapılacak: ordu artık oyunda olduğu için titanyum ve altın kapasitesi yeniden hesaplanacak.
7. Ülke payları ve yatak illeri veri dosyasındadır: `Assets/Data/Resources/deposits.json` (il adları dosyada yazılıdır).
8. Paylar gerçek sıralamaya yakın tutulur, denge için elle ayarlanır. Türkiye'nin kömür ve demir payı %10'dur. Azerbaycan petrolde Türkiye'den fazla üretir. Kıbrıs ile KKTC'nin doğalgaz payı %1'er (yoğunluk 1) olup Rusya'nın payından ayrılmıştır; KKTC'ninki denge içindir, orada bilinen gerçek bir keşif yoktur.
9. Gizli yatakların üretimi bilinen payların üstüne eklenir. Suudi Arabistan'da Kuzey Sınır gizli petrol yatağı adayıdır.
10. Ülke dengesi tarım hariç ölçülür: tarım dışı yatakların günlük değeri ÷ nüfusun gıda dışı günlük ham ihtiyacının değeri. Bu ölçü ileride denge ayarında kullanılacak.
11. Akarsular (baraj yerleri) da yataktır ve aynı hesapla çalışır:
   1. Gerçekte en az 250 MW barajı olan iller akarsuludur; barajı 2000'den sonra yapılan iller de sayılır, oyuncu orada kendisi kurar.
   2. Her 450 MW bir yoğunluktur, en yakın tam sayıya yuvarlanır ve en az 1'dir (ör. Asvan ×6).
   3. Türkiye'de 2000'de barajı olan ilin gücü o günkü barajlarındandır. Türkiye'nin akarsuları denge için dörtte bir azaltılmıştır (ör. Şanlıurfa ×5, Artvin ×3).
   4. Kaynaklar: Türkiye için Vikipedi baraj listesi, diğer ülkeler için WRI Global Power Plant Database (CC BY 4.0). Pompaj depolamalı santraller sayılmaz. Rusya'da veritabanında eksik olan Sayano-Şuşenskaya (6.400 MW) elle eklendi.
