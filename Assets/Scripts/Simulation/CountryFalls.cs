namespace GeoWar.Simulation
{
    // Düşen ülkenin haberi.
    public struct CountryFall
    {
        public int Country;
        public int Conqueror;

        // Ülke düşünce savaşsız geçen şehir sayısı.
        public int Cities;
    }

    // Ülkenin düşmesi: docs/MECHANICS.md 1.
    public static class CountryFalls
    {
        private const int Permille = EconomyDefinition.Permille;

        // Şehirler el değiştirdikten sonra, ülke listeleri yenilenmeden önce çağrılır. Yalnızca o gün şehir kaybeden ülkelere bakılır.
        public static void Apply(EconomyDefinition definition, WorldState world)
        {
            for (int country = 0; country < world.CountryCount; country++)
            {
                int conqueror = world.CountryLostTo[country];
                world.CountryLostTo[country] = WorldState.NoCountry;
                if (conqueror != WorldState.NoCountry && conqueror != country && HasFallen(definition.Balance, world, country))
                {
                    Fall(definition, world, country, conqueror);
                }
            }
        }

        // Ülkenin nüfusu: elindeki şehirler ve kendi topraklarından başkasına geçenler. Fethettiği şehri kaybetmek ülkeyi düşürmez.
        public static bool HasFallen(BalanceData balance, WorldState world, int country)
        {
            long kept = 0;
            long taken = 0;
            int home = country * world.CityCount;
            for (int city = 0; city < world.CityCount; city++)
            {
                if (world.CityOwner[city] == country)
                {
                    kept += world.Population[city];
                }
                else if (world.HomeCities[home + city])
                {
                    taken += world.Population[city];
                }
            }

            return kept == 0 || taken * Permille >= (taken + kept) * balance.CountryFallPermille;
        }

        // Kalan şehirler, hazine ve mallar ülkeyi düşürene veya teslim alana geçer; ordu dağılır, savaşlar biter.
        public static void Fall(EconomyDefinition definition, WorldState world, int country, int conqueror)
        {
            CityBattles.StopAllOf(world, country);
            int cities = MoveCities(definition, world, country, conqueror);
            MoveTreasury(world, country, conqueror);
            world.CountryUnits[country].Clear();
            world.CountryMarches[country].Clear();
            for (int other = 0; other < world.CountryCount; other++)
            {
                if (world.CountryAtWar[country * world.CountryCount + other])
                {
                    CountryRoutes.SetWar(world, country, other, false);
                }

                // Düşen ülkenin aynı gün aldığı şehirler de yeni sahibindedir.
                if (world.CountryLostTo[other] == country)
                {
                    world.CountryLostTo[other] = conqueror;
                }
            }

            for (int city = 0; city < world.CityCount; city++)
            {
                if (world.CityLegalOwner[city] == country)
                {
                    world.CityLegalOwner[city] = world.CityOwner[city];
                }
            }

            Tributes.CancelAllOf(world, country);
            world.CountryLostTo[country] = WorldState.NoCountry;
            if (Rebellions.IsRebelState(world, country))
            {
                Rebellions.ReleaseRebelState(world, country);
            }

            world.FallNews.Add(new CountryFall { Country = country, Conqueror = conqueror, Cities = cities });
        }

        private static int MoveCities(EconomyDefinition definition, WorldState world, int country, int conqueror)
        {
            int moved = 0;
            for (int city = 0; city < world.CityCount; city++)
            {
                if (world.CityOwner[city] == country)
                {
                    CityHandover.TakeOver(definition, world, city, conqueror);
                    moved++;
                }
            }

            return moved;
        }

        // Pazardaki satılmamış mal önce stoğa döner; yoldaki mal yeni sahibine gelir.
        private static void MoveTreasury(WorldState world, int country, int conqueror)
        {
            for (int resource = 0; resource < world.ResourceCount; resource++)
            {
                MarketCommands.TryWithdraw(world, country, resource);
            }

            CityHandover.MoveStock(world, country, conqueror, Permille);
            Shipments.Redirect(world, country, conqueror);
            world.Money[conqueror] += world.Money[country];
            world.Money[country] = 0;
        }
    }
}
