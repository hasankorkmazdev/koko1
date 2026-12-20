using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Savaştayken görülen düşman birlikleri: docs/WAR.md 9. Yalnızca birliğin varlığı görülür; sayısı ve türü bilinmez.
    public static class EnemySightings
    {
        // Ülkenin şehirlerine komşu, içinde birlik duran düşman şehirleri; şehir sırasıyla.
        public static void Collect(WorldState world, int country, List<int> cities)
        {
            cities.Clear();
            for (int enemy = 0; enemy < world.CountryCount; enemy++)
            {
                if (!world.CountryAtWar[country * world.CountryCount + enemy])
                {
                    continue;
                }

                foreach (MilitaryUnit unit in world.CountryUnits[enemy])
                {
                    if (unit.March == null && unit.Battle == null && !cities.Contains(unit.City) && IsNextTo(world, country, unit.City))
                    {
                        cities.Add(unit.City);
                    }
                }
            }

            cities.Sort();
        }

        private static bool IsNextTo(WorldState world, int country, int city)
        {
            for (int i = world.CityNeighborStart[city]; i < world.CityNeighborStart[city + 1]; i++)
            {
                if (world.CityOwner[world.CityNeighbors[i]] == country)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
