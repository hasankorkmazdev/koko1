using System;

namespace GeoWar.Simulation
{
    // Şehrin isyanla, savaşla veya barışla el değiştirmesi: docs/MECHANICS.md 10.5 ve docs/REBELLION.md. Stoktan ne gideceğini çağıran belirler.
    // Ülke listeleri burada kurulmaz; günün bütün değişiklikleri bitince CityOwnership.Refresh çağrılır.
    public static class CityHandover
    {
        private const int Permille = EconomyDefinition.Permille;

        // Nüfusun tamamı ve yürürlükteki vergi oranı şehirle kalır.
        public static void Move(EconomyDefinition definition, WorldState world, int city, int newOwner)
        {
            BalanceData balance = definition.Balance;
            int oldOwner = world.CityOwner[city];
            world.CountryPopulation[oldOwner] -= world.Population[city];
            world.CountryPopulation[newOwner] += world.Population[city];

            world.CityLegalOwner[city] = LegalOwnerAfter(world, city, oldOwner, newOwner);
            world.CityOwner[city] = newOwner;
            world.CountryLostTo[oldOwner] = newOwner;
            TaxCommands.CancelDecision(world, city);
            FacilityCommands.ResumeCity(definition, world, city);
            world.CitySurveyDays[city] = 0;
            world.CityConcessionDays[city] = 0;
            world.CityCalmDays[city] = balance.RebellionCalmDays;
            world.CityStopDays[city] = balance.HandoverStopDays;
            world.Satisfaction[city] = Math.Min(world.Satisfaction[city], balance.HandoverSatisfactionPermille);
        }

        // Savaşla veya barışla geçen şehir: süren isyanı biter, garnizonu yeni sahibinde sıfırdan dolar.
        public static void TakeOver(EconomyDefinition definition, WorldState world, int city, int newOwner)
        {
            if (world.CityRebellionDays[city] > 0)
            {
                Rebellions.End(world, world.CityOwner[city], city);
            }

            Move(definition, world, city, newOwner);
            world.CityGarrisonPerMillion[city] = 0;
        }

        // Barışa kadar şehir, savaştaki eski sahibinin sayılır. Alan ülke onunla savaşta değilse şehir, kimden alındıysa onun sayılır.
        private static int LegalOwnerAfter(WorldState world, int city, int oldOwner, int newOwner)
        {
            int legal = world.CityLegalOwner[city];
            if (newOwner == legal || world.CountryAtWar[newOwner * world.CountryCount + legal])
            {
                return legal;
            }

            return world.CountryAtWar[newOwner * world.CountryCount + oldOwner] ? oldOwner : newOwner;
        }

        public static void MoveStock(WorldState world, int from, int to, long sharePermille)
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
