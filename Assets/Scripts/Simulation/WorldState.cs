using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Oyun durumu düz dizilerde tutulur; ülke, şehir ve tesisler indeksle okunur.
    // Bir şehrin slotları dizide art arda durur. Bir ülkenin şehir ve slotları listelerden okunur: şehir el değiştirebilir.
    // Tesis dizileri slot başınadır: boş slotun tesisi yoktur, kurulan tesis slotun yerine yazılır, hiçbir şey kaymaz.
    public sealed class WorldState
    {
        public const byte AlarmNone = 0;
        public const byte AlarmActive = 1;
        public const byte AlarmStopped = 2;
        public const int NoBuilding = -1;
        public const int NoRecipe = -1;
        public const int NoCountry = -1;
        public const int NoCity = -1;

        private const int MinShipmentCapacity = 64;
        private const int ShipmentsPerStock = 4;
        private const ulong FnvOffset = 14695981039346656037UL;
        private const ulong FnvPrime = 1099511628211UL;

        // Ülke dizilerinin boyutu: oyuna başlayan ülkeler ve sonda duran boş isyancı devlet yerleri.
        public readonly int CountryCount;
        public readonly int BaseCountryCount;
        public readonly int CityCount;
        public readonly int FacilityCount;
        public readonly int ResourceCount;

        public int Day;

        // Oyunun başladığı tarih. Takvime bağlı kurallar bugünü bundan hesaplar.
        public DateTime StartDate;

        public DateTime Date
        {
            get { return StartDate.AddDays(Day); }
        }

        // Ülkelerin şehirleri: CountryCities[CountryCityStart[ülke] .. CountryCityStart[ülke + 1]]. Slotlar da aynı biçimde.
        // Oyun başında listeler sıralıdır; şehir el değiştirince yeniden kurulur.
        public readonly int[] CountryCityStart;
        public readonly int[] CountryFacilityStart;
        public readonly int[] CountryCities;
        public readonly int[] CountrySlots;

        // Şehir el değiştirince artar; görünüm haritayı buna bakarak yeniler.
        public int OwnersVersion;

        // Ülkeler
        public readonly long[] Money;
        public readonly long[] Stock;
        public readonly long[] DailyProduced;
        public readonly long[] DailyConsumed;

        // O gün stok yetmediği için karşılanamayan ihtiyaç. AI hedef stoğunu buna göre de hesaplar.
        public readonly long[] DailyShortage;

        // İnşaatı süren tesislerin birinci seviyedeki günlük üretimi: [ülke * kaynak sayısı + kaynak] ve santraller için ülke başına.
        // Ülkenin günlük hesabında yeniden yazılır; AI aynı eksik için ikinci tesis kurmasın diye okur.
        public readonly long[] PlannedOutputMilli;
        public readonly long[] PlannedEnergyMilli;

        // O gün stoktan alınanın nereye gittiği: [(ülke * kaynak sayısı + kaynak) * UseCount + kullanım]. Kullanımlar ResourceUses içindedir.
        public readonly int UseCount;
        public readonly long[] DailyUsed;
        public readonly long[] CountryPopulation;
        public readonly int[] EnergyRatioPermille;

        // Son biten günün enerji hesabı: enerji ekranı ve üretim buradan okur.
        public readonly int[] EnergyPeoplePermille;
        public readonly int[] EnergyFactoryPermille;
        public readonly long[] EnergyProducedMilli;
        public readonly long[] EnergyDeliveredMilli;
        public readonly long[] EnergyPeopleDemandMilli;
        public readonly long[] EnergyFactoryDemandMilli;
        public readonly EnergyPriority[] CountryEnergyPriority;

        public readonly int[] GridLevel;
        public readonly long[] GridCapacityMilli;
        public readonly int[] GridLossPermille;

        // Süren şebeke geliştirmesi: işin başındaki şehir sayısı (0: iş yok), toplam ve geçen gün, bedeli ödenen şehir.
        public readonly int[] GridWorkCities;
        public readonly int[] GridWorkTotalDays;
        public readonly int[] GridWorkDays;
        public readonly int[] GridWorkPaidCities;

        // Başkentler arası mesafe: [alıcı * ülke sayısı + satıcı].
        public readonly int[] CountryDistanceKm;

        // Her alıcı için ülkeler, en yakından uzağa: [alıcı * ülke sayısı + sıra]. AI bu sırayla alır.
        public readonly int[] NearestCountries;

        // Kara sınırı olan ülkeler ve savaş durumu: [a * ülke sayısı + b].
        public readonly bool[] CountryLandNeighbor;
        public readonly bool[] CountryAtWar;

        // Süren savaşın başladığı gün: [a * ülke sayısı + b]. Barıştaki çiftte anlamı yoktur.
        public readonly int[] WarStartDay;

        // Savaş puanının girdileri: [a * ülke sayısı + b]. a'nın bu savaşta yendiği b birlikleri ve a'nın savaş başındaki başkenti.
        public readonly int[] WarUnitsDefeated;
        public readonly int[] WarCapital;

        // Barış yapan çift bu güne kadar yeniden savaş ilan edemez: [a * ülke sayısı + b].
        public readonly int[] TruceEndDay;

        // Ödenmekte olan haraçlar, başlama sırasıyla.
        public readonly List<Tribute> Tributes = new List<Tribute>();

        // Ülkenin son hesaplanan günkü vergi geliri; haraç bundan ödenir.
        public readonly long[] CountryTaxIncomeMilli;

        // Günlük üretim değerinin ortalaması; ekonomik index bundan hesaplanır.
        public readonly long[] CountryAverageValueMilli;

        // Alıcı ile satıcı arasında kullanılan ulaşım türü: [alıcı * ülke sayısı + satıcı]. Yol yoksa NoRoute.
        public readonly int[] CountryRoute;

        // Ülkede çalışan ulaşım tesisi: [ülke * ulaşım türü sayısı + tür]. Rota hesabı doldurur.
        public bool[] CountryHasTransport;

        // Hava rotası hangi ülkelerin üstünden geçer: [(a * ülke sayısı + b) * ülke sayısı + c]. Harita yoksa boştur.
        public bool[] AirPathCrossings;

        // Tesis veya savaş durumu değişince rotalar yeniden hesaplanır.
        public bool RoutesDirty = true;
        public readonly bool[] RouteSeen;
        public readonly int[] RouteQueue;

        // Pazarda yalnızca elle alıp satan ülke: oyuncu. AI ülkeleri otomatik alıp satar.
        public readonly bool[] CountryManualTrade;
        public readonly ulong[] RandomState;

        // İsyana kendisi cevap veren ülke: oyuncu. AI ülkeleri hemen cevap verir.
        public readonly bool[] CountryPlayerControlled;

        // Gıda yettiğinde yıllık nüfus artışı; nüfusu azalan ülkede eksidir.
        public readonly int[] CountryGrowthPerMillionPerYear;

        // İsyancı devletin çıktığı ülke ve ülkeden çıkan isyancı devlet. Yoksa NoCountry.
        public readonly int[] RebelParent;
        public readonly int[] RebelStateOf;

        // Ülkenin başkenti olan şehir. Şehri olmayan ülkede NoCity.
        public readonly int[] CountryCapital;

        // Ülkede süren isyan sayısı, başlayan isyan toplamı, isyanla kaybedilen şehir toplamı ve kaybedilen son şehir.
        public readonly int[] CountryRebellionCount;
        public readonly int[] CountryRebellionsStarted;
        public readonly int[] CountryCitiesLost;
        public readonly int[] CountryLastLostCity;

        // O gün ülkeden en son şehir alan ülke; alan yoksa NoCountry. Ülke düştü mü diye bakılınca silinir.
        public readonly int[] CountryLostTo;

        // Ülkenin birlik şemaları; garnizon şeması da buradadır. Günlük hesapta okunmaz.
        public readonly List<UnitTemplate>[] CountryTemplates;

        // Ülkenin kurulmuş birlikleri, kuruluş sırasıyla.
        public readonly List<MilitaryUnit>[] CountryUnits;

        // Ülkenin yoldaki birlik grupları, yola çıkış sırasıyla.
        public readonly List<UnitMarch>[] CountryMarches;

        // Ordunun son günkü sarfının karşılanan oranları.
        public readonly ArmySupply[] CountrySupply;

        // Süren şehir savaşları, başlama sırasıyla.
        public readonly List<CityBattle> Battles = new List<CityBattle>();

        // Oyuncunun biten savaşları; arayüz okuyunca silinir, hesaba girmez.
        public readonly List<BattleNews> BattleNews = new List<BattleNews>();

        // Düşen ülkeler, düşme sırasıyla; arayüz okuyunca silinir, hesaba girmez.
        public readonly List<CountryFall> FallNews = new List<CountryFall>();

        // Şehirler
        public readonly long[] Population;
        public readonly int[] Satisfaction;
        public readonly int[] CitySlotStart;
        public readonly int[] CityOwner;

        // Şehrin savaştan önceki sahibi: savaşla alınan şehir barışa kadar eski sahibinin sayılır. Barışta bugünkü sahibiyle aynıdır.
        public readonly int[] CityLegalOwner;

        // Ülkelerin çekirdek toprakları: [ülke * şehir sayısı + şehir]. Şehrin bugünkü sahibine bağlı değildir.
        public readonly bool[] CoreCities;

        // Ülkenin oyuna başladığı, isyancı devletin isyanla aldığı şehirler: [ülke * şehir sayısı + şehir]. Ülkenin düşmesi bunlara göre ölçülür.
        public readonly bool[] HomeCities;

        // Garnizonun savaştan kalan kısmı, milyonda.
        public readonly int[] CityGarrisonPerMillion;

        // Şehrin yürürlükteki vergi oranı ve 1 Ocak'ta yürürlüğe girecek oran. Şehir el değiştirince yürürlükteki oran şehirle gider.
        public readonly int[] CityTaxPercent;
        public readonly int[] CityNextTaxPercent;

        // Keşfedilmiş kaynaklar: tesis türü indeksine göre bit.
        public readonly long[] CityDeposits;

        // Yatak yoğunluğu (binde): [şehir * DepositStride + tesis türü]. Yoğunluk verisi yoksa dizi boştur ve yatak normal yoğunluktadır.
        public int[] CityDepositPermille = new int[0];
        public int DepositStride;
        public readonly bool[] CityCoastal;

        // Komşu şehirler: CityNeighbors[CityNeighborStart[şehir] .. CityNeighborStart[şehir + 1]]. Harita yoksa boştur.
        public int[] CityNeighborStart;
        public int[] CityNeighbors;

        // Aynı sırayla, komşunun merkezine km.
        public int[] CityNeighborKm;

        // Sayaçlar gün olarak tutulur: isyanın kalan süresi, taviz süresi, yeniden isyan etmeyeceği süre, el değiştirince üretimsiz süre.
        public readonly int[] CityRebellionDays;
        public readonly int[] CityConcessionDays;
        public readonly int[] CityCalmDays;
        public readonly int[] CityStopDays;

        // Süren kaynak aramasının kalan günü; arama yoksa sıfırdır.
        public readonly int[] CitySurveyDays;

        // Şehrin isyandaki komşu sayısı; memnuniyet hedefini düşürür.
        public readonly int[] CityRebelNeighbors;

        // Tesisler (slot başına)
        public readonly int[] FacilityCity;
        public readonly int[] FacilityBuilding;
        public readonly int[] FacilityRecipe;
        public readonly int[] FacilityBuildDays;

        // Süren yıkımın kalan günü; yıkım yoksa sıfırdır. Slot yıkım bitince boşalır.
        public readonly int[] FacilityDemolishDays;
        public readonly int[] FacilityUpgradeDays;
        public readonly int[] FacilityLevel;
        public readonly long[] FacilityExperience;
        public readonly int[] FacilityMachineDays;
        public readonly int[] FacilityKombinaPermille;
        public readonly byte[] FacilityAlarm;

        // Tesisi durduran kaynak; yalnızca alarm AlarmActive iken geçerlidir. Durduğu anda yazılır: stok gün içinde sonradan dolabilir.
        public readonly int[] FacilityMissing;

        // Durdurulan tesis: başlatılana kadar üretmez, girdi ve enerji harcamaz, alarm vermez. AI da aynı kuralla durdurur: docs/AI.md 2.6.
        public readonly bool[] FacilityPaused;

        // Son biten gündeki üretim hızı: seviye, memnuniyet, enerji ve kombina dahil. Çalışmadıysa 0.
        public readonly int[] FacilityOutputSpeedPermille;

        // Pazar
        public readonly long[] PriceMilli;
        public readonly long[] MarketSupply;
        public readonly long[] MarketDemand;

        // Pazardaki satılmamış mallar: [satıcı * kaynak sayısı + kaynak]. Teklif sahibinin stoğundan çıkmıştır.
        public readonly long[] OfferMilli;

        // Teklifin sabit birim fiyatı, OfferMilli ile aynı sırada. 0 ise teklif o günkü piyasa fiyatındandır.
        public readonly long[] OfferPriceMilli;

        // Kaynak başına toplam teklif; pazar kapanırken hesaplanır, boş kaynakta satıcı aranmasın diye.
        public readonly long[] MarketOfferTotal;

        // Son gün AI ülkelerinin isteyip pazarda bulamadığı miktar, kaynak başına. AI pazar için tesis kurarken okur: docs/AI.md 2.5.
        public readonly long[] MarketUnmetMilli;

        // Yoldaki mallar. Dizi nadiren büyür; günlük hesapta bellek ayrılmaz.
        public Shipment[] ShipmentList;
        public int ShipmentCount;

        // Yolda olan toplam miktar: [alıcı * kaynak sayısı + kaynak]. AI hedef stoğuna sayar.
        public readonly long[] InTransitMilli;

        public WorldState(int baseCountryCount, int cityCount, int facilityCount, int resourceCount, int rebelStateSlots = 0)
        {
            int countryCount = baseCountryCount + rebelStateSlots;
            CountryCount = countryCount;
            BaseCountryCount = baseCountryCount;
            CityCount = cityCount;
            FacilityCount = facilityCount;
            ResourceCount = resourceCount;

            CountryCityStart = new int[countryCount + 1];
            CountryFacilityStart = new int[countryCount + 1];
            CountryCities = new int[cityCount];
            CountrySlots = new int[facilityCount];
            CountryPlayerControlled = new bool[countryCount];
            CountryGrowthPerMillionPerYear = new int[countryCount];
            RebelParent = new int[countryCount];
            RebelStateOf = new int[countryCount];
            CountryCapital = new int[countryCount];
            CountryRebellionCount = new int[countryCount];
            CountryRebellionsStarted = new int[countryCount];
            CountryCitiesLost = new int[countryCount];
            CountryLastLostCity = new int[countryCount];
            CountryLostTo = new int[countryCount];
            CountryTemplates = new List<UnitTemplate>[countryCount];
            CountryUnits = new List<MilitaryUnit>[countryCount];
            CountryMarches = new List<UnitMarch>[countryCount];
            CountrySupply = new ArmySupply[countryCount];
            CoreCities = new bool[countryCount * cityCount];
            HomeCities = new bool[countryCount * cityCount];
            CityGarrisonPerMillion = new int[cityCount];
            CityOwner = new int[cityCount];
            CityLegalOwner = new int[cityCount];
            CityTaxPercent = new int[cityCount];
            CityNextTaxPercent = new int[cityCount];
            CityNeighborStart = new int[cityCount + 1];
            CityNeighbors = new int[0];
            CityNeighborKm = new int[0];
            CityRebellionDays = new int[cityCount];
            CityConcessionDays = new int[cityCount];
            CityCalmDays = new int[cityCount];
            CitySurveyDays = new int[cityCount];
            CityStopDays = new int[cityCount];
            CityRebelNeighbors = new int[cityCount];
            Money = new long[countryCount];
            Stock = new long[countryCount * resourceCount];
            DailyProduced = new long[countryCount * resourceCount];
            DailyConsumed = new long[countryCount * resourceCount];
            DailyShortage = new long[countryCount * resourceCount];
            PlannedOutputMilli = new long[countryCount * resourceCount];
            PlannedEnergyMilli = new long[countryCount];
            UseCount = ResourceUses.Count(resourceCount);
            DailyUsed = new long[countryCount * resourceCount * UseCount];
            CountryPopulation = new long[countryCount];
            EnergyRatioPermille = new int[countryCount];
            EnergyPeoplePermille = new int[countryCount];
            EnergyFactoryPermille = new int[countryCount];
            EnergyProducedMilli = new long[countryCount];
            EnergyDeliveredMilli = new long[countryCount];
            EnergyPeopleDemandMilli = new long[countryCount];
            EnergyFactoryDemandMilli = new long[countryCount];
            CountryEnergyPriority = new EnergyPriority[countryCount];
            GridLevel = new int[countryCount];
            GridCapacityMilli = new long[countryCount];
            GridLossPermille = new int[countryCount];
            GridWorkCities = new int[countryCount];
            GridWorkTotalDays = new int[countryCount];
            GridWorkDays = new int[countryCount];
            GridWorkPaidCities = new int[countryCount];
            CountryDistanceKm = new int[countryCount * countryCount];
            NearestCountries = new int[countryCount * countryCount];
            CountryLandNeighbor = new bool[countryCount * countryCount];
            CountryAtWar = new bool[countryCount * countryCount];
            WarStartDay = new int[countryCount * countryCount];
            WarUnitsDefeated = new int[countryCount * countryCount];
            WarCapital = new int[countryCount * countryCount];
            TruceEndDay = new int[countryCount * countryCount];
            CountryTaxIncomeMilli = new long[countryCount];
            CountryAverageValueMilli = new long[countryCount];
            CountryRoute = new int[countryCount * countryCount];
            RouteSeen = new bool[countryCount];
            RouteQueue = new int[countryCount];
            CountryManualTrade = new bool[countryCount];
            RandomState = new ulong[countryCount];

            Population = new long[cityCount];
            Satisfaction = new int[cityCount];
            CitySlotStart = new int[cityCount + 1];
            CityDeposits = new long[cityCount];
            CityCoastal = new bool[cityCount];

            FacilityCity = new int[facilityCount];
            FacilityBuilding = new int[facilityCount];
            FacilityRecipe = new int[facilityCount];
            FacilityBuildDays = new int[facilityCount];
            FacilityDemolishDays = new int[facilityCount];
            FacilityUpgradeDays = new int[facilityCount];
            FacilityLevel = new int[facilityCount];
            FacilityExperience = new long[facilityCount];
            FacilityMachineDays = new int[facilityCount];
            FacilityKombinaPermille = new int[facilityCount];
            FacilityAlarm = new byte[facilityCount];
            FacilityMissing = new int[facilityCount];
            FacilityPaused = new bool[facilityCount];
            FacilityOutputSpeedPermille = new int[facilityCount];

            PriceMilli = new long[resourceCount];
            MarketSupply = new long[resourceCount];
            MarketDemand = new long[resourceCount];
            OfferMilli = new long[countryCount * resourceCount];
            OfferPriceMilli = new long[countryCount * resourceCount];
            MarketOfferTotal = new long[resourceCount];
            MarketUnmetMilli = new long[resourceCount];
            ShipmentList = new Shipment[Math.Max(MinShipmentCapacity, countryCount * resourceCount * ShipmentsPerStock)];
            InTransitMilli = new long[countryCount * resourceCount];

            for (int slot = 0; slot < facilityCount; slot++)
            {
                FacilityBuilding[slot] = NoBuilding;
                FacilityRecipe[slot] = NoRecipe;
                CountrySlots[slot] = slot;
            }

            for (int city = 0; city < cityCount; city++)
            {
                CountryCities[city] = city;
                CityGarrisonPerMillion[city] = (int)EconomyDefinition.Million;
            }

            for (int country = 0; country < countryCount; country++)
            {
                RebelParent[country] = NoCountry;
                RebelStateOf[country] = NoCountry;
                CountryCapital[country] = NoCity;
                CountryLastLostCity[country] = NoCity;
                CountryLostTo[country] = NoCountry;
                CountryTemplates[country] = new List<UnitTemplate>();
                CountryUnits[country] = new List<MilitaryUnit>();
                CountryMarches[country] = new List<UnitMarch>();
                CountrySupply[country] = ArmySupply.Full;
            }

            // Mesafe verilene kadar sıra ülke sırasıdır.
            for (int buyer = 0; buyer < countryCount; buyer++)
            {
                for (int i = 0; i < countryCount; i++)
                {
                    NearestCountries[buyer * countryCount + i] = i;
                }
            }
        }

        public bool IsCore(int country, int city)
        {
            return CoreCities[country * CityCount + city];
        }

        public int CountBuiltFacilities()
        {
            int count = 0;
            for (int slot = 0; slot < FacilityCount; slot++)
            {
                if (FacilityBuilding[slot] != NoBuilding)
                {
                    count++;
                }
            }

            return count;
        }

        // Aynı girdinin aynı sonucu verdiğini doğrulamak için tüm durumun özeti.
        public ulong Checksum()
        {
            ulong hash = FnvOffset;
            hash = Mix(hash, Money);
            hash = Mix(hash, Stock);
            hash = Mix(hash, OfferMilli);
            hash = Mix(hash, OfferPriceMilli);
            hash = Mix(hash, InTransitMilli);
            hash = Mix(hash, Population);
            hash = Mix(hash, PriceMilli);
            hash = Mix(hash, FacilityExperience);
            hash = Mix(hash, Satisfaction);
            hash = Mix(hash, CityOwner);
            hash = Mix(hash, CityTaxPercent);
            hash = Mix(hash, CityNextTaxPercent);
            hash = Mix(hash, GridLevel);
            hash = Mix(hash, GridWorkCities);
            hash = Mix(hash, GridWorkTotalDays);
            hash = Mix(hash, GridWorkDays);
            hash = Mix(hash, GridWorkPaidCities);
            for (int country = 0; country < CountryEnergyPriority.Length; country++)
            {
                hash = (hash ^ (byte)CountryEnergyPriority[country]) * FnvPrime;
            }
            hash = Mix(hash, CountryAverageValueMilli);
            hash = Mix(hash, CountryCapital);
            hash = Mix(hash, CityRebellionDays);
            hash = Mix(hash, CityConcessionDays);
            hash = Mix(hash, CityCalmDays);
            hash = Mix(hash, CityStopDays);
            hash = Mix(hash, CitySurveyDays);
            hash = Mix(hash, CountryAtWar);
            hash = Mix(hash, WarStartDay);
            hash = Mix(hash, WarUnitsDefeated);
            hash = Mix(hash, WarCapital);
            hash = Mix(hash, TruceEndDay);
            hash = Mix(hash, CityLegalOwner);
            hash = Mix(hash, HomeCities);
            hash = Mix(hash, CityGarrisonPerMillion);
            hash = Mix(hash, FacilityPaused);

            for (int slot = 0; slot < FacilityCount; slot++)
            {
                hash = (hash ^ (ulong)FacilityBuilding[slot]) * FnvPrime;
                hash = (hash ^ (ulong)FacilityRecipe[slot]) * FnvPrime;
                hash = (hash ^ (ulong)FacilityLevel[slot]) * FnvPrime;
                hash = (hash ^ (ulong)FacilityBuildDays[slot]) * FnvPrime;
                hash = (hash ^ (ulong)FacilityDemolishDays[slot]) * FnvPrime;
                hash = (hash ^ (ulong)FacilityUpgradeDays[slot]) * FnvPrime;
            }

            foreach (List<UnitTemplate> templates in CountryTemplates)
            {
                foreach (UnitTemplate template in templates)
                {
                    hash = (hash ^ (ulong)template.Type) * FnvPrime;
                    hash = Mix(hash, template.Counts);
                }
            }

            foreach (List<MilitaryUnit> units in CountryUnits)
            {
                foreach (MilitaryUnit unit in units)
                {
                    hash = (hash ^ (ulong)unit.Number) * FnvPrime;
                    hash = (hash ^ (ulong)unit.City) * FnvPrime;
                    hash = (hash ^ (ulong)unit.TrainingDays) * FnvPrime;
                    hash = (hash ^ (ulong)unit.People) * FnvPrime;
                    hash = (hash ^ (ulong)unit.EndurancePerMillion) * FnvPrime;
                    hash = Mix(hash, unit.Equipment);
                }
            }

            foreach (Tribute tribute in Tributes)
            {
                hash = (hash ^ (ulong)tribute.Payer) * FnvPrime;
                hash = (hash ^ (ulong)tribute.Receiver) * FnvPrime;
                hash = (hash ^ (ulong)tribute.Permille) * FnvPrime;
                hash = (hash ^ (ulong)tribute.DaysLeft) * FnvPrime;
            }

            foreach (CityBattle battle in Battles)
            {
                hash = (hash ^ (ulong)battle.City) * FnvPrime;
                hash = (hash ^ (ulong)battle.Attacker) * FnvPrime;
                hash = (hash ^ (ulong)battle.Days) * FnvPrime;
                hash = (hash ^ (ulong)battle.Attackers.Count) * FnvPrime;
                hash = (hash ^ (ulong)battle.Defenders.Count) * FnvPrime;
            }

            foreach (List<UnitMarch> marches in CountryMarches)
            {
                foreach (UnitMarch march in marches)
                {
                    hash = Mix(hash, march.Route);
                    hash = (hash ^ (ulong)march.Leg) * FnvPrime;
                    hash = (hash ^ (ulong)march.LegKm) * FnvPrime;
                    hash = (hash ^ (ulong)march.KmPerDay) * FnvPrime;
                    hash = (hash ^ (ulong)march.Units.Count) * FnvPrime;
                }
            }

            return hash;
        }

        private static ulong Mix(ulong hash, int[] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                hash = (hash ^ (ulong)values[i]) * FnvPrime;
            }

            return hash;
        }

        private static ulong Mix(ulong hash, bool[] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                hash = (hash ^ (values[i] ? 1UL : 0UL)) * FnvPrime;
            }

            return hash;
        }

        private static ulong Mix(ulong hash, long[] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                hash = (hash ^ (ulong)values[i]) * FnvPrime;
            }

            return hash;
        }
    }
}
