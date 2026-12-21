using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Koşulsuz teslimiyet: docs/DIPLOMACY.md 4.3. Kazanan, alacağı şehirleri tek tek seçer; seçim şehir sayısı uzunluğunda bir dizidir.
    public static class SurrenderCommands
    {
        public static bool CanDemand(BalanceData balance, WorldState world, int winner, int loser)
        {
            return world.CountryAtWar[winner * world.CountryCount + loser]
                && WarScore.Of(balance, world, winner, loser) >= balance.SurrenderMinScore;
        }

        // Bu savaşta ondan alınmış ve hâlâ elde olan şehir.
        public static bool IsHeld(WorldState world, int winner, int loser, int city)
        {
            return world.CityOwner[city] == winner && world.CityLegalOwner[city] == loser;
        }

        // Masadaki şehir: yenilenin elindekiler ve ondan alınanlar.
        public static bool IsOffered(WorldState world, int winner, int loser, int city)
        {
            return world.CityOwner[city] == loser || IsHeld(world, winner, loser, city);
        }

        // Verilen seçimle hangi şehirler alınabilir: eldekiler, toprağa veya ona bağlı seçilmiş bir şehre komşu olanlar ve karadan hiç ulaşılamayanlar.
        public static bool[] Reachable(WorldState world, int winner, int loser, bool[] selected)
        {
            bool[] joined = Spread(world, winner, loser, selected, true);
            bool[] land = Spread(world, winner, loser, selected, false);
            var reachable = new bool[world.CityCount];
            for (int city = 0; city < world.CityCount; city++)
            {
                reachable[city] = IsOffered(world, winner, loser, city)
                    && (IsHeld(world, winner, loser, city) || !land[city] || HasNeighborIn(world, city, joined));
            }

            return reachable;
        }

        // Seçimden, toprakla bağı kopan şehirleri çıkarır.
        public static void DropUnreachable(WorldState world, int winner, int loser, bool[] selected)
        {
            bool[] reachable = Reachable(world, winner, loser, selected);
            for (int city = 0; city < world.CityCount; city++)
            {
                selected[city] &= reachable[city];
            }
        }

        // En az bir şehir seçilmiş olmalıdır. Masadaki bütün şehirler seçildiyse ülke düşer; seçilmeyenler yenilende kalır, eldeyse geri verilir.
        public static bool TrySign(EconomyDefinition definition, WorldState world, int winner, int loser, bool[] selected)
        {
            if (!CanDemand(definition.Balance, world, winner, loser) || !IsValid(world, winner, loser, selected))
            {
                return false;
            }

            if (IsWholeCountry(world, winner, loser, selected))
            {
                CountryFalls.Fall(definition, world, loser, winner);
            }
            else
            {
                Divide(definition, world, winner, loser, selected);
            }

            // Devirler barışla oldu: günün sonunda ülke düştü mü diye yeniden bakılmaz.
            world.CountryLostTo[winner] = WorldState.NoCountry;
            world.CountryLostTo[loser] = WorldState.NoCountry;
            CityOwnership.Refresh(world);
            return true;
        }

        public static bool IsWholeCountry(WorldState world, int winner, int loser, bool[] selected)
        {
            for (int city = 0; city < world.CityCount; city++)
            {
                if (!selected[city] && IsOffered(world, winner, loser, city))
                {
                    return false;
                }
            }

            return true;
        }

        // Alınınca memnuniyeti isyan eşiğinin altında başlayacak şehir.
        public static bool IsRestless(BalanceData balance, WorldState world, int city)
        {
            return Math.Min(world.Satisfaction[city], balance.HandoverSatisfactionPermille) < balance.RebellionThresholdPermille;
        }

        private static bool IsValid(WorldState world, int winner, int loser, bool[] selected)
        {
            bool[] reachable = Reachable(world, winner, loser, selected);
            bool any = false;
            for (int city = 0; city < world.CityCount; city++)
            {
                if (selected[city] && !reachable[city])
                {
                    return false;
                }

                any |= selected[city];
            }

            return any;
        }

        private static void Divide(EconomyDefinition definition, WorldState world, int winner, int loser, bool[] selected)
        {
            CityBattles.StopAllOf(world, loser);
            world.CountryUnits[loser].Clear();
            world.CountryMarches[loser].Clear();

            var taken = new List<int>();
            var returned = new List<int>();
            for (int city = 0; city < world.CityCount; city++)
            {
                if (selected[city] && world.CityOwner[city] == loser)
                {
                    taken.Add(city);
                }
                else if (!selected[city] && IsHeld(world, winner, loser, city))
                {
                    returned.Add(city);
                }
            }

            CityLoot.Take(definition, world, loser, winner, taken, EconomyDefinition.Permille);
            foreach (int city in taken)
            {
                CityHandover.TakeOver(definition, world, city, winner);
            }

            foreach (int city in returned)
            {
                CityHandover.TakeOver(definition, world, city, loser);
            }

            PeaceCommands.EndWar(definition.Balance, world, winner, loser);
        }

        // Kazananın toprağından başlayıp masadaki şehirlerden geçerek varılan yerler. onlySelected ise yalnızca seçilmişlerden geçilir.
        private static bool[] Spread(WorldState world, int winner, int loser, bool[] selected, bool onlySelected)
        {
            var reached = new bool[world.CityCount];
            var queue = new Queue<int>();
            for (int city = 0; city < world.CityCount; city++)
            {
                bool isGivenBack = onlySelected && !selected[city] && IsHeld(world, winner, loser, city);
                if (world.CityOwner[city] == winner && !isGivenBack)
                {
                    reached[city] = true;
                    queue.Enqueue(city);
                }
            }

            while (queue.Count > 0)
            {
                int city = queue.Dequeue();
                for (int i = world.CityNeighborStart[city]; i < world.CityNeighborStart[city + 1]; i++)
                {
                    int next = world.CityNeighbors[i];
                    if (!reached[next] && (selected[next] || !onlySelected) && IsOffered(world, winner, loser, next))
                    {
                        reached[next] = true;
                        queue.Enqueue(next);
                    }
                }
            }

            return reached;
        }

        private static bool HasNeighborIn(WorldState world, int city, bool[] cities)
        {
            for (int i = world.CityNeighborStart[city]; i < world.CityNeighborStart[city + 1]; i++)
            {
                if (cities[world.CityNeighbors[i]])
                {
                    return true;
                }
            }

            return false;
        }
    }
}
