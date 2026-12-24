using System;
using System.Collections.Generic;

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
            return definition.Balance.BuildDays;
        }

        // Seviyeye ve inşaatın bitip bitmediğine bakılmaz. En az 1 gündür: 0, tesis yıkılmıyor demektir.
        public static int DemolishDays(EconomyDefinition definition, WorldState world, int city, int building)
        {
            return Math.Max(1, definition.Balance.DemolishDays);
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

        // Yükseltme süresi seviyeyle uzar; tabanı tesis türüne göredir, kurulum süresine bağlı değildir.
        public static int UpgradeDays(EconomyDefinition definition, WorldState world, int city, int building, int level)
        {
            long days = definition.BuildingUpgradeBaseDays[building] * (long)level * definition.Balance.UpgradeDaysPermillePerLevel / Permille;
            return (int)Math.Max(1, days);
        }

        // Yükseltme bedeli, kurulumun seviyeyle büyüyen payıdır; kurulumu ucuzlatan bonus yükseltmeyi de ucuzlatır.
        public static long UpgradeMoneyMilli(EconomyDefinition definition, WorldState world, int city, int building, int level)
        {
            return BuildMoneyMilli(definition, world, city, building) * UpgradeScalePermille(definition, level) / Permille;
        }

        public static long UpgradeMaterialMilli(EconomyDefinition definition, WorldState world, int city, int material, int level)
        {
            return BuildMaterialMilli(definition, world, city, material) * UpgradeScalePermille(definition, level) / Permille;
        }

        // Aynı türden tesislerin birlikte yükseltilmesi, her biri kendi seviyesinin bedeliyle.
        public static long UpgradeMoneyMilli(EconomyDefinition definition, WorldState world, List<int> slots)
        {
            long total = 0;
            foreach (int slot in slots)
            {
                total += UpgradeMoneyMilli(definition, world, world.FacilityCity[slot], world.FacilityBuilding[slot], world.FacilityLevel[slot]);
            }

            return total;
        }

        public static long UpgradeMaterialMilli(EconomyDefinition definition, WorldState world, List<int> slots, int material)
        {
            long total = 0;
            foreach (int slot in slots)
            {
                total += UpgradeMaterialMilli(definition, world, world.FacilityCity[slot], material, world.FacilityLevel[slot]);
            }

            return total;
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

        // Şebeke geliştirmenin bir şehirlik bedeli. Malzeme, seviyenin GridMaterialStart aralığındaki sırasıdır.
        public static long GridMaterialMilli(EconomyDefinition definition, WorldState world, int country, int material)
        {
            return definition.GridMaterialMilli[material];
        }

        // Dizin, çıkılacak seviyenin dizinidir.
        public static long GridMoneyMilli(EconomyDefinition definition, WorldState world, int country, int index)
        {
            return definition.GridMoneyMilli[index];
        }

        // İşin tamamının süresi, yukarı yuvarlanır. Bir günde birden çok şehir bitmez.
        public static int GridDays(EconomyDefinition definition, WorldState world, int country, int index, int cities)
        {
            BalanceData balance = definition.Balance;
            long days = balance.GridBaseDays + (long)cities * balance.GridDaysPerCity;
            return (int)Math.Max(cities, (days * definition.GridDaysPermille[index] + Permille - 1) / Permille);
        }

        private static int UpgradeScalePermille(EconomyDefinition definition, int level)
        {
            return level * definition.Balance.UpgradeCostPermillePerLevel;
        }
    }
}
