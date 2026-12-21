using System;

namespace GeoWar.Simulation
{
    // Şehrin isyanla veya savaşla el değiştirmesi: docs/MECHANICS.md 10.5, 11 ve 14.4.
    // Ülke listeleri burada kurulmaz; günün bütün değişiklikleri bitince CityOwnership.Refresh çağrılır.
    public static class CityHandover
    {
        private const int Permille = EconomyDefinition.Permille;

        // sharePermille: eski sahibin stoğundan şehirle giden pay. Nüfusun tamamı ve yürürlükteki vergi oranı şehirle kalır.
        public static void Move(EconomyDefinition definition, WorldState world, int city, int newOwner, long sharePermille)
        {
            BalanceData balance = definition.Balance;
            int oldOwner = world.CityOwner[city];
            MoveStock(world, oldOwner, newOwner, sharePermille);
            world.CountryPopulation[oldOwner] -= world.Population[city];
            world.CountryPopulation[newOwner] += world.Population[city];

            world.CityOwner[city] = newOwner;
            TaxCommands.CancelDecision(world, city);
            FacilityCommands.ResumeCity(definition, world, city);
            world.CitySurveyDays[city] = 0;
            world.CityConcessionDays[city] = 0;
            world.CityCalmDays[city] = balance.RebellionCalmDays;
            world.CityStopDays[city] = balance.HandoverStopDays;
            world.Satisfaction[city] = Math.Min(world.Satisfaction[city], balance.HandoverSatisfactionPermille);
        }

        private static void MoveStock(WorldState world, int from, int to, long sharePermille)
        {
            int fromBase = from * world.ResourceCount;
            int toBase = to * world.ResourceCount;
            for (int resource = 0; resource < world.ResourceCount; resource++)
            {
                long moved = world.Stock[fromBase + resource] * sharePermille / Permille;
                world.Stock[fromBase + resource] -= moved;
                world.Stock[toBase + resource] += moved;
            }
        }
    }
}
