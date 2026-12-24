using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // AI ülkesinin satmayıp elinde tuttuğu stok. Kurallar docs/AI.md 1.2'dedir.
    public static class MarketReserves
    {
        // Silah ve mühimmat her gün tüketilmez; onlarda ölçü günlük sarf değil, ordunun ihtiyacıdır.
        public static long KeepMilli(EconomyDefinition definition, MilitaryDefinition military, WorldState world, int country, int resource, bool atWar)
        {
            BalanceData balance = definition.Balance;
            if (IsArmyGood(definition, military, resource))
            {
                // Savaşta da sınır vardır; yoksa AI satacak malı çıkmadığı için silah fabrikalarını hiç durdurmaz.
                return ArmyStockMilli(definition, military, world, country, resource, balance.MarketKeepAmmoBattleDays) * (atWar ? balance.MarketWarKeepArmyFactor : 1);
            }

            int index = country * world.ResourceCount + resource;
            int days = balance.MarketKeepDays;
            if (resource == definition.Food || resource == definition.Fuel)
            {
                days = atWar ? balance.MarketWarKeepSupplyDays : balance.MarketKeepSupplyDays;
            }

            // İnşaat malzemesi her gün tüketilmez; AI kuracağı tesisler ve şebeke için elinde tutar.
            return Math.Max((world.DailyConsumed[index] + world.DailyShortage[index]) * days, definition.MaterialKeepMilli[resource])
                + AiGrid.HoldMilli(definition, world, country, resource);
        }

        // Satın alma hedefi: barışta 30, savaşta 90 günlük ihtiyaç; askeri ürünlerde en az ordunun yedeği (docs/AI.md 1.3).
        public static long TargetMilli(EconomyDefinition definition, MilitaryDefinition military, WorldState world, int country, int resource, bool atWar)
        {
            int index = country * world.ResourceCount + resource;
            int days = atWar ? definition.Balance.MarketWarTargetDays : definition.Balance.MarketTargetDays;
            long target = (world.DailyConsumed[index] + world.DailyShortage[index]) * days;
            return IsArmyGood(definition, military, resource)
                ? Math.Max(target, ArmyStockMilli(definition, military, world, country, resource, military.Battle.CarriedAmmoDays))
                : target;
        }

        // Ülkenin satmadan elinde tuttuğu miktar: satın alma hedefi ile tutma miktarının büyüğü.
        public static long HoldMilli(EconomyDefinition definition, MilitaryDefinition military, WorldState world, int country, int resource, bool atWar)
        {
            return Math.Max(TargetMilli(definition, military, world, country, resource, atWar), KeepMilli(definition, military, world, country, resource, atWar));
        }

        public static bool IsArmyGood(EconomyDefinition definition, MilitaryDefinition military, int resource)
        {
            return military != null && (resource == definition.Ammunition || Array.IndexOf(military.EquipmentResources, resource) >= 0);
        }

        // Ordunun yedeği: ekipmanda orduyu baştan donatacak kadarı, mühimmatta verilen gün sayısının savaş sarfı.
        // Mühimmat pahalıdır: satarken çok daha fazlası tutulur ama yalnızca birliklerin taşıdığı kadarı satın alınır.
        private static long ArmyStockMilli(EconomyDefinition definition, MilitaryDefinition military, WorldState world, int country, int resource, int ammoDays)
        {
            return resource == definition.Ammunition
                ? ArmyAmmoMilli(military, world, country) * ammoDays
                : ArmyEquipmentMilli(military, world, country, Array.IndexOf(military.EquipmentResources, resource)) * definition.Balance.MarketKeepEquipmentSets;
        }

        // Bütün birlikler aynı gün savaşsa harcanacak mühimmat.
        private static long ArmyAmmoMilli(MilitaryDefinition military, WorldState world, int country)
        {
            long ammo = 0;
            List<MilitaryUnit> units = world.CountryUnits[country];
            for (int i = 0; i < units.Count; i++)
            {
                ammo += military.AmmoMilliOf(units[i]);
            }

            return ammo;
        }

        // Bütün birlikleri baştan donatacak miktar.
        private static long ArmyEquipmentMilli(MilitaryDefinition military, WorldState world, int country, int equipment)
        {
            long amount = 0;
            List<MilitaryUnit> units = world.CountryUnits[country];
            for (int i = 0; i < units.Count; i++)
            {
                amount += military.EquipmentOf(units[i].Template.Counts, equipment);
            }

            return amount * EconomyDefinition.MilliPerUnit;
        }
    }
}
