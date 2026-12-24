using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // AI ülkesinin satmayıp elinde tuttuğu stok. Kurallar docs/AI.md 1.2'dedir.
    public static class MarketReserves
    {
        public const long NotForSale = long.MaxValue;

        // Silah ve mühimmat her gün tüketilmez; onlarda ölçü günlük sarf değil, ordunun ihtiyacıdır.
        public static long KeepMilli(EconomyDefinition definition, MilitaryDefinition military, WorldState world, int country, int resource, bool atWar)
        {
            BalanceData balance = definition.Balance;
            if (military != null)
            {
                if (resource == definition.Ammunition)
                {
                    return atWar ? NotForSale : ArmyAmmoMilli(military, world, country) * balance.MarketKeepAmmoBattleDays;
                }

                int equipment = Array.IndexOf(military.EquipmentResources, resource);
                if (equipment >= 0)
                {
                    return atWar ? NotForSale : ArmyEquipmentMilli(military, world, country, equipment) * balance.MarketKeepEquipmentSets;
                }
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

        // Satın alma hedefi: barışta 30, savaşta 90 günlük ihtiyaç (docs/AI.md 1.3).
        public static long TargetMilli(EconomyDefinition definition, WorldState world, int country, int resource, bool atWar)
        {
            int index = country * world.ResourceCount + resource;
            int days = atWar ? definition.Balance.MarketWarTargetDays : definition.Balance.MarketTargetDays;
            return (world.DailyConsumed[index] + world.DailyShortage[index]) * days;
        }

        // Ülkenin satmadan elinde tuttuğu miktar: satın alma hedefi ile tutma miktarının büyüğü.
        public static long HoldMilli(EconomyDefinition definition, MilitaryDefinition military, WorldState world, int country, int resource, bool atWar)
        {
            return Math.Max(TargetMilli(definition, world, country, resource, atWar), KeepMilli(definition, military, world, country, resource, atWar));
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
