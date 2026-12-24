using System;

namespace GeoWar.Simulation
{
    // Şebeke geliştirmesi: docs/ENERGY.md 6. İş şehir şehir ilerler; her şehrin bedeli sırası gelince ödenir,
    // kapasite ve kayıp biten şehirlerin oranında iyileşir. Bedel ödenemezse iş bekler.
    public static class GridUpgrades
    {
        public const int NothingMissing = -1;
        public const int MoneyMissing = -2;

        public static bool IsRunning(WorldState world, int country)
        {
            return world.GridWorkCities[country] > 0;
        }

        // İş sürerken işin başındaki sayıdır: arada kazanılan veya kaybedilen şehir süren işi değiştirmez.
        public static int CityCount(WorldState world, int country)
        {
            return IsRunning(world, country)
                ? world.GridWorkCities[country]
                : world.CountryCityStart[country + 1] - world.CountryCityStart[country];
        }

        public static int FinishedCities(WorldState world, int country)
        {
            return IsRunning(world, country)
                ? (int)((long)world.GridWorkDays[country] * world.GridWorkCities[country] / world.GridWorkTotalDays[country])
                : 0;
        }

        public static int TotalDays(EconomyDefinition definition, WorldState world, int country)
        {
            return IsRunning(world, country)
                ? world.GridWorkTotalDays[country]
                : OrderCosts.GridDays(definition, world, country, world.GridLevel[country], CityCount(world, country));
        }

        // Bekleme yoksa işin bitmesine kalan gün.
        public static int DaysLeft(WorldState world, int country)
        {
            return world.GridWorkTotalDays[country] - world.GridWorkDays[country];
        }

        // Bir şehrin bu kaynaktan istediği miktar. Son seviyede sıfırdır.
        public static long CityNeedMilli(EconomyDefinition definition, WorldState world, int country, int resource)
        {
            if (EnergyCommands.IsGridAtMax(definition, world, country))
            {
                return 0;
            }

            int next = world.GridLevel[country];
            for (int i = definition.GridMaterialStart[next]; i < definition.GridMaterialStart[next + 1]; i++)
            {
                if (definition.GridMaterialResource[i] == resource)
                {
                    return OrderCosts.GridMaterialMilli(definition, world, country, i);
                }
            }

            return 0;
        }

        public static long CityMoneyMilli(EconomyDefinition definition, WorldState world, int country)
        {
            return EnergyCommands.IsGridAtMax(definition, world, country)
                ? 0
                : OrderCosts.GridMoneyMilli(definition, world, country, world.GridLevel[country]);
        }

        // Sıradaki şehrin ödenemeyen ilk bedeli: kaynak, MoneyMissing veya NothingMissing.
        public static int MissingForCity(EconomyDefinition definition, WorldState world, int country)
        {
            int stockBase = country * world.ResourceCount;
            int next = world.GridLevel[country];
            for (int i = definition.GridMaterialStart[next]; i < definition.GridMaterialStart[next + 1]; i++)
            {
                int resource = definition.GridMaterialResource[i];
                if (world.Stock[stockBase + resource] < OrderCosts.GridMaterialMilli(definition, world, country, i))
                {
                    return resource;
                }
            }

            return world.Money[country] < CityMoneyMilli(definition, world, country) ? MoneyMissing : NothingMissing;
        }

        // Süren iş sıradaki şehrin bedelini bekliyorsa eksik olan; beklemiyorsa NothingMissing.
        public static int WaitingFor(EconomyDefinition definition, WorldState world, int country)
        {
            return IsRunning(world, country) && NeedsPayment(world, country) ? MissingForCity(definition, world, country) : NothingMissing;
        }

        public static bool CanStart(EconomyDefinition definition, WorldState world, int country)
        {
            return !EnergyCommands.IsGridAtMax(definition, world, country)
                && !IsRunning(world, country)
                && CityCount(world, country) > 0
                && MissingForCity(definition, world, country) == NothingMissing;
        }

        // Başlarken yalnızca ilk şehrin bedeli ödenir.
        public static bool TryStart(EconomyDefinition definition, WorldState world, int country)
        {
            if (!CanStart(definition, world, country))
            {
                return false;
            }

            int days = TotalDays(definition, world, country);
            world.GridWorkCities[country] = CityCount(world, country);
            world.GridWorkTotalDays[country] = days;
            PayCity(definition, world, country);
            return true;
        }

        public static void AdvanceDay(EconomyDefinition definition, WorldState world, int country)
        {
            if (!IsRunning(world, country))
            {
                return;
            }

            // Şehri kalmayan ülkenin işi yarıda kalır.
            if (world.CountryCityStart[country + 1] == world.CountryCityStart[country])
            {
                EnergyCommands.SetGridLevel(definition, world, country, world.GridLevel[country]);
                return;
            }

            if (NeedsPayment(world, country))
            {
                if (MissingForCity(definition, world, country) != NothingMissing)
                {
                    return;
                }

                PayCity(definition, world, country);
            }

            world.GridWorkDays[country]++;
            if (world.GridWorkDays[country] >= world.GridWorkTotalDays[country])
            {
                EnergyCommands.SetGridLevel(definition, world, country, world.GridLevel[country] + 1);
                return;
            }

            ApplyProgress(definition, world, country);
        }

        public static void Clear(WorldState world, int country)
        {
            world.GridWorkCities[country] = 0;
            world.GridWorkTotalDays[country] = 0;
            world.GridWorkDays[country] = 0;
            world.GridWorkPaidCities[country] = 0;
        }

        private static bool NeedsPayment(WorldState world, int country)
        {
            return world.GridWorkPaidCities[country] <= FinishedCities(world, country);
        }

        private static void PayCity(EconomyDefinition definition, WorldState world, int country)
        {
            int stockBase = country * world.ResourceCount;
            int next = world.GridLevel[country];
            for (int i = definition.GridMaterialStart[next]; i < definition.GridMaterialStart[next + 1]; i++)
            {
                world.Stock[stockBase + definition.GridMaterialResource[i]] -= OrderCosts.GridMaterialMilli(definition, world, country, i);
            }

            world.Money[country] -= CityMoneyMilli(definition, world, country);
            world.GridWorkPaidCities[country]++;
        }

        private static void ApplyProgress(EconomyDefinition definition, WorldState world, int country)
        {
            int next = world.GridLevel[country];
            int current = next - 1;
            int finished = FinishedCities(world, country);
            int cities = world.GridWorkCities[country];
            world.GridCapacityMilli[country] = definition.GridCapacityMilli[current]
                + (definition.GridCapacityMilli[next] - definition.GridCapacityMilli[current]) * finished / cities;
            world.GridLossPermille[country] = definition.GridLossPermille[current]
                - (definition.GridLossPermille[current] - definition.GridLossPermille[next]) * finished / cities;
        }
    }
}
