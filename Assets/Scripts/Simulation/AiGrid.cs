using System;

namespace GeoWar.Simulation
{
    // AI ülkesinin şebeke kararı: docs/AI.md 2.8. İş uzun sürdüğü için kapasite dolmadan başlar.
    public static class AiGrid
    {
        private const int Permille = EconomyDefinition.Permille;

        // Malzeme bu kadar karar aralığında sırası gelecek şehirler için önden alınır; pazardan gelen mal yolda gün geçirir.
        private const int PlansAhead = 2;

        // İş sürüyor veya üretim kapasiteye yaklaştı.
        public static bool Wants(EconomyDefinition definition, WorldState world, int country)
        {
            if (world.CountryPlayerControlled[country] || EnergyCommands.IsGridAtMax(definition, world, country))
            {
                return false;
            }

            long produced = world.EnergyProducedMilli[country] + world.PlannedEnergyMilli[country];
            return GridUpgrades.IsRunning(world, country)
                || (produced > 0 && produced >= world.GridCapacityMilli[country] * definition.Balance.AiGridStartPermille / Permille);
        }

        // Sıradaki şehirler için elinde tutacağı miktar; pazarda satmaz.
        public static long HoldMilli(EconomyDefinition definition, WorldState world, int country, int resource)
        {
            long cityNeed = GridUpgrades.CityNeedMilli(definition, world, country, resource);
            return cityNeed > 0 && Wants(definition, world, country) ? cityNeed * CitiesAhead(definition, world, country) : 0;
        }

        public static void Plan(EconomyDefinition definition, WorldState world, int country)
        {
            if (!Wants(definition, world, country))
            {
                return;
            }

            // Hazinede kalması gereken para işe harcanmaz.
            long cityMoney = GridUpgrades.CityMoneyMilli(definition, world, country);
            long budget = world.Money[country] - AiFacilities.ReserveMilli(definition, world, country) - cityMoney;
            if (budget < 0)
            {
                return;
            }

            GridUpgrades.TryStart(definition, world, country);
            int next = world.GridLevel[country];
            for (int i = definition.GridMaterialStart[next]; i < definition.GridMaterialStart[next + 1]; i++)
            {
                int resource = definition.GridMaterialResource[i];
                AiFacilities.BuyMaterial(definition, world, country, resource, HoldMilli(definition, world, country, resource), ref budget);
            }
        }

        private static long CitiesAhead(EconomyDefinition definition, WorldState world, int country)
        {
            int cities = GridUpgrades.CityCount(world, country);
            long days = definition.Balance.AiPlanningIntervalDays * PlansAhead;
            long ahead = 1 + days * cities / Math.Max(1, GridUpgrades.TotalDays(definition, world, country));
            return Math.Min(ahead, cities - world.GridWorkPaidCities[country]);
        }
    }
}
