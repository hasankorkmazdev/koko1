namespace GeoWar.Simulation
{
    public enum SurveyBlock : byte
    {
        None,
        NotOwnCity,
        InProgress,
        CityFull,
        NoMoney
    }

    // Şehirde kaynak arama: docs/RESOURCES.md 6. Bedeli baştan ödenir, süre gün gün işler.
    // Gizli yatak verisi henüz olmadığı için arama şimdilik hiçbir kaynak bulmaz.
    public static class SurveyCommands
    {
        public static SurveyBlock CheckStart(EconomyDefinition definition, WorldState world, int country, int city)
        {
            if (city < 0 || city >= world.CityCount || world.CityOwner[city] != country)
            {
                return SurveyBlock.NotOwnCity;
            }

            if (world.CitySurveyDays[city] > 0)
            {
                return SurveyBlock.InProgress;
            }

            if (KnownDeposits(definition, world, city) >= definition.Balance.MaxCityDeposits)
            {
                return SurveyBlock.CityFull;
            }

            return world.Money[country] < OrderCosts.SurveyMoneyMilli(definition, world, city) ? SurveyBlock.NoMoney : SurveyBlock.None;
        }

        public static bool TryStart(EconomyDefinition definition, WorldState world, int country, int city)
        {
            if (CheckStart(definition, world, country, city) != SurveyBlock.None)
            {
                return false;
            }

            world.Money[country] -= OrderCosts.SurveyMoneyMilli(definition, world, city);
            world.CitySurveyDays[city] = OrderCosts.SurveyDays(definition, world, city);
            return true;
        }

        public static void AdvanceDay(WorldState world)
        {
            for (int city = 0; city < world.CityCount; city++)
            {
                if (world.CitySurveyDays[city] > 0)
                {
                    world.CitySurveyDays[city]--;
                }
            }
        }

        // Her şehirde olan tarım arazisi sınıra sayılmaz.
        private static int KnownDeposits(EconomyDefinition definition, WorldState world, int city)
        {
            int count = 0;
            for (int building = 0; building < definition.BuildingCount; building++)
            {
                if (!definition.BuildingEveryCity[building] && FacilityCommands.HasDeposit(world, city, building))
                {
                    count++;
                }
            }

            return count;
        }
    }
}
