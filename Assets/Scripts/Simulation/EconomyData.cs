using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Assets/Data/Resources/economy.json dosyasının karşılığı. Denge değerleri koda değil bu veriye yazılır.
    // Unity'nin JsonUtility okuyucusuyla uyumlu olması için sözlük kullanılmaz.
    [Serializable]
    public sealed class EconomyData
    {
        // Bütün miktar ve paraların çarpanı; dosyadaki değerler 1'lik yazılır. Ayrıntısı QuantityScaler'dadır.
        public int QuantityBase;

        public List<ResourceData> Resources;
        public List<RecipeData> Recipes;
        public List<BuildingData> Buildings;
        public List<TransportData> Transport;
        public List<GridLevelData> GridLevels;
        public BalanceData Balance;
    }

    // Elektrik şebekesinin bir seviyesi: docs/ENERGY.md 6. Malzeme ve para o seviyeye çıkarken şehir başına ödenir, ilk seviyede yoktur.
    [Serializable]
    public sealed class GridLevelData
    {
        public long CapacityUnits;
        public int LossPermille;

        // İşin süresi: (GridBaseDays + şehir sayısı * GridDaysPerCity) bu oranla çarpılır.
        public int DaysPermille;
        public long Money;
        public List<RecipeAmount> Materials;
    }

    // Ulaşım türü: hız, kapasite ve maliyet karayoluna göre binde oranla yazılır. Tesis gerekiyorsa adı burada yazar.
    [Serializable]
    public sealed class TransportData
    {
        public string Key;
        public int SpeedPermille;
        public int CapacityPermille;
        public int CostPermille;
        public string Building;
    }

    // Şehre kurulan tesis türü. Birden fazla ürün üretebilir; maliyeti ve kurulum süresi burada yazar.
    [Serializable]
    public sealed class BuildingData
    {
        public string Key;
        public string Tab;
        public List<string> Recipes;
        public long Money;

        // Yükseltme süresinin tabanı: seviye ve UpgradeDaysPermillePerLevel ile çarpılır. Kurulum süresi BalanceData.BuildDays'tir.
        public int UpgradeBaseDays;
        public List<RecipeAmount> Materials;
        public bool Coastal;

        // Yalnızca yatağı olan şehre, şehir başına bir tane kurulur; üretimi yatağın yoğunluğuyla çarpılır (maden, kuyu, çiftlik, baraj).
        public bool NeedsDeposit;
        public bool Locked;

        // Her şehirde yatağı olan çıkarma tesisi (çiftlik); yoğunluğu yoktur.
        public bool EveryCity;

        // Savunma sanayi: ürünleri ordunundur, örnek dünyaya rastgele dağıtılmaz.
        public bool IsDefense;
    }

    [Serializable]
    public sealed class ResourceData
    {
        public string Key;
        public long BasePrice;

        // Tane ile sayılan ürün (makine, silah, araç): miktarı QuantityBase ile çarpılmaz.
        public bool Counted;
    }

    [Serializable]
    public sealed class RecipeAmount
    {
        public string Key;
        public int Amount;
    }

    [Serializable]
    public sealed class RecipeData
    {
        public string Key;
        public string Kind;
        public List<RecipeAmount> Inputs;
        public List<RecipeAmount> Outputs;
        public int EnergyOutput;
        public int Days;
    }

    [Serializable]
    public sealed class BalanceData
    {
        public int SecondsPerDay;

        public BalanceData Copy()
        {
            return (BalanceData)MemberwiseClone();
        }

        public int MinCitySlots;
        public int MaxCitySlots;
        public long PopulationPerSlot;

        // Kaynak arama: şehirde en çok kaç kaynak olabileceği, aramanın bedeli ve süresi.
        public int MaxCityDeposits;
        public long SurveyMoney;
        public int SurveyDays;

        // Kurulum ve yıkım süresi her tesiste aynıdır.
        public int BuildDays;
        public int DemolishDays;

        // Fabrikaya, girdisini üreten aynı şehirdeki her tesis için bonus ve toplam bonusun üst sınırı.
        public int KombinaPermillePerLink;
        public int KombinaMaxPermille;
        public int MaxFacilityLevel;
        public int ExperienceBaseDays;
        public int ExperienceGrowthPermille;
        public int UpgradeCostPermillePerLevel;
        public int UpgradeDaysPermillePerLevel;
        public int LevelBonusPermille;
        public long FactoryEnergyNeedMilli;
        public long FactorySpareMilli;
        public int MachineLifeDays;
        public long PopulationEnergyMilliPerMillion;
        public long FoodMilliPerMillion;
        public long GoodsMilliPerMillion;
        public int LowSatisfactionPermille;
        public int BaseSatisfactionPermille;
        public int SatisfactionStepDivisor;
        public int TaxSatisfactionPenaltyPerPercent;
        public long TaxIncomePerMillionPerPercent;
        public int TaxMaxPercent;
        public int TaxStepPercent;
        public long GrowthSpeedPermille;
        public long StarvationPerMillionPerDay;
        public int MarketTargetDays;
        public int MarketWarTargetDays;
        public int MarketKeepDays;
        public int MarketKeepSupplyDays;
        public int MarketWarKeepSupplyDays;
        public int MarketKeepAmmoBattleDays;
        public int MarketKeepEquipmentSets;

        // Savaştaki ülke barışta tuttuğu askeri stoğun bu kadar katını tutar.
        public int MarketWarKeepArmyFactor;

        // AI inşaat malzemesinin her birinden, onu en çok isteyen tesisi bu kadar kez kuracak miktarı elinde tutar.
        public int MarketKeepMaterialBuilds;
        // AI satış listesini bu kadar günde bir günceller: docs/AI.md 1.4.
        public int MarketListIntervalDays;

        // Taban fiyatla değeri bundan küçük teklif alıcıya gösterilmez.
        public int MarketMinOfferValue;

        // AI ülkesi piyasa fiyatının en fazla bu kadarını öder, yol ücreti hariç: docs/AI.md 1.5.
        public int MarketMaxPricePermille;
        public int RoadFeeStepKm;
        public int RoadFeePermillePerStep;
        public int RoadKmPerDay;
        public long RoadCapacityUnits;
        public int MarketReorderPermille;
        public int PriceMaxStepPermille;
        public int PriceReversionPermille;
        public int PriceFloorDivisor;
        public int PriceCeilingMultiplier;
        public int AiPlanningIntervalDays;

        // AI tesis kararları: docs/AI.md 2. Hazinede kalacak para günlük vergi gelirinin gün sayısıyla ölçülür.
        public int AiReserveIncomeDays;
        public int AiPauseOfferDays;
        public int AiBuildsPerPlan;

        // AI şebekeyi, üretim kapasitenin bu oranına gelince geliştirmeye başlar: iş uzun sürer.
        public int AiGridStartPermille;
        public int GridBaseDays;
        public int GridDaysPerCity;
        public int EventChancePerMillion;
        public int EventSatisfactionHitPermille;
        public int RebelStateSlots;
        public int RebellionThresholdPermille;
        public int RebellionChancePerMillion;
        public int MaxRebellionsPerCountry;
        public int RebellionDeadlineDays;
        public int RebellionCalmDays;
        public int RebellionAlertGapDays;
        public int RebellionNeighborPenaltyPermille;
        public int ConcessionDays;
        public int ConcessionProductionPermille;
        public long AidCostMilliPerMillion;
        public int AidSatisfactionGainPermille;
        public int HandoverSatisfactionPermille;
        public int HandoverStopDays;

        // Ülke, nüfusunun bu kadarı alınınca düşer: docs/MECHANICS.md 1.
        public int CountryFallPermille;

        // Savaşla alınan şehrin stoktan düşürdüğünün şehri alana geçen kısmı; kalanı yok olur: docs/WAR.md 10.6.
        public int CityLootPermille;

        // Savaş puanı: docs/WAR.md 11.
        public int WarPointsPerUnit;
        public int WarUnitPointsMax;
        public int WarCapitalPoints;

        // Barış: docs/DIPLOMACY.md 4. Haraç, savaş başladıktan bu kadar gün sonra istenebilir; teslimiyet beklemez.
        public int PeaceOfferWaitDays;
        public int TruceDays;
        public int TributeMinScore;
        public int TributePermillePerPoint;
        public int TributeDays;
        public int SurrenderMinScore;

        // Ekonomik index: docs/ECONOMY.md 5. Elektrik pazarda satılmaz; fiyatı yalnızca bu hesapta kullanılır.
        public int IndexAverageDays;
        public int IndexEnergyPrice;
    }
}
