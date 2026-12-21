namespace GeoWar.Simulation
{
    public enum PeaceBlock : byte
    {
        None,
        NotAtWar,
        LowScore,
        TooSoon
    }

    // Haraçlı barış: docs/DIPLOMACY.md 4.2. Teslimiyet SurrenderCommands içindedir.
    public static class PeaceCommands
    {
        // Önde olan ülke haraç isteyebilir mi? AI bu durumda hep kabul eder; oyuncu yenilen taraftaysa teklifi kendisi kabul eder.
        public static PeaceBlock CheckTribute(BalanceData balance, WorldState world, int winner, int loser)
        {
            if (!world.CountryAtWar[winner * world.CountryCount + loser])
            {
                return PeaceBlock.NotAtWar;
            }

            if (WarScore.Of(balance, world, winner, loser) < balance.TributeMinScore)
            {
                return PeaceBlock.LowScore;
            }

            return WarCommands.CanOfferPeace(balance, world, winner, loser) ? PeaceBlock.None : PeaceBlock.TooSoon;
        }

        // Yenilenin günlük vergi gelirinden ödeyeceği pay.
        public static int TributePermille(BalanceData balance, int score)
        {
            return score * balance.TributePermillePerPoint;
        }

        public static bool TryTributePeace(BalanceData balance, WorldState world, int winner, int loser)
        {
            if (CheckTribute(balance, world, winner, loser) != PeaceBlock.None)
            {
                return false;
            }

            int permille = TributePermille(balance, WarScore.Of(balance, world, winner, loser));
            EndWar(balance, world, winner, loser);
            Tributes.Start(world, loser, winner, permille, balance.TributeDays);
            return true;
        }

        // Şehirler kimin elindeyse onun olur, süren şehir savaşları kayıpsız biter, ateşkes başlar.
        public static void EndWar(BalanceData balance, WorldState world, int a, int b)
        {
            CityBattles.StopBetween(world, a, b);
            CedeCities(world, a, b);
            CedeCities(world, b, a);
            CountryRoutes.SetWar(world, a, b, false);
            world.TruceEndDay[a * world.CountryCount + b] = world.Day + balance.TruceDays;
            world.TruceEndDay[b * world.CountryCount + a] = world.Day + balance.TruceDays;
        }

        // Bırakılan şehir eski sahibinin toprağı sayılmaz; ülkenin düşmesi kalan toprağına göre ölçülür.
        private static void CedeCities(WorldState world, int from, int to)
        {
            for (int city = 0; city < world.CityCount; city++)
            {
                if (world.CityLegalOwner[city] == from && world.CityOwner[city] == to)
                {
                    world.CityLegalOwner[city] = to;
                    world.HomeCities[from * world.CityCount + city] = false;
                }
            }
        }
    }
}
