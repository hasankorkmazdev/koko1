using System;

namespace GeoWar.Simulation
{
    // Emirlerin bedeli ve süresi. Ekran da komutlar da sayıyı yalnızca buradan alır: yazan ile harcanan hep aynıdır.
    // Temel değerler veri dosyalarından gelir. Ülke ve şehir bonusları geldiğinde yalnızca buraya eklenir;
    // hesaplar şimdiden şehri bu yüzden alır, ülke şehrin sahibinden bulunur.
    public static class OrderCosts
    {
        private const int Permille = EconomyDefinition.Permille;

        public static int BuildDays(EconomyDefinition definition, WorldState world, int city, int building)
        {
            return definition.BuildingDays[building];
        }

        public static long BuildMoneyMilli(EconomyDefinition definition, WorldState world, int city, int building)
        {
            return definition.BuildingMoneyMilli[building];
        }

        // Malzeme, tesisin BuildingMaterialStart aralığındaki sırasıdır.
        public static long BuildMaterialMilli(EconomyDefinition definition, WorldState world, int city, int material)
        {
            return definition.BuildingMaterialMilli[material];
        }

        // Yükseltme, kurulumun seviyeyle büyüyen payıdır; kurulumu ucuzlatan bonus yükseltmeyi de ucuzlatır.
        public static int UpgradeDays(EconomyDefinition definition, WorldState world, int city, int building, int level)
        {
            long days = BuildDays(definition, world, city, building) * (long)level * definition.Balance.UpgradeDaysPermillePerLevel / Permille;
            return (int)Math.Max(1, days);
        }

        public static long UpgradeMoneyMilli(EconomyDefinition definition, WorldState world, int city, int building, int level)
        {
            return BuildMoneyMilli(definition, world, city, building) * UpgradeScalePermille(definition, level) / Permille;
        }

        public static long UpgradeMaterialMilli(EconomyDefinition definition, WorldState world, int city, int material, int level)
        {
            return BuildMaterialMilli(definition, world, city, material) * UpgradeScalePermille(definition, level) / Permille;
        }

        public static int SurveyDays(EconomyDefinition definition, WorldState world, int city)
        {
            return definition.Balance.SurveyDays;
        }

        public static long SurveyMoneyMilli(EconomyDefinition definition, WorldState world, int city)
        {
            return definition.Balance.SurveyMoney * EconomyDefinition.MilliPerUnit;
        }

        public static int TrainingDays(MilitaryDefinition military, WorldState world, int city)
        {
            return military.TrainingDays;
        }

        // Şebeke şehrin değil ülkenindir. Malzeme, seviyenin GridMaterialStart aralığındaki sırasıdır.
        public static long GridMaterialMilli(EconomyDefinition definition, WorldState world, int country, int material)
        {
            return definition.GridMaterialMilli[material];
        }

        private static int UpgradeScalePermille(EconomyDefinition definition, int level)
        {
            return level * definition.Balance.UpgradeCostPermillePerLevel;
        }
    }
}
