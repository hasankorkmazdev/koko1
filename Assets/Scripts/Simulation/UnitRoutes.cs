using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Birliklerin kara yolu: komşu şehirden komşu şehre, il merkezleri arasındaki mesafeyle en kısa yol.
    public static class UnitRoutes
    {
        private const int NoCity = WorldState.NoCity;

        // Yalnızca ülkenin kendi şehirlerinden geçer. İlk şehir başlangıç, son şehir hedeftir; yol yoksa null.
        // Eşit uzaklıkta listede önce gelen şehir seçilir: sonuç her cihazda aynı kalır.
        public static int[] Find(WorldState world, int country, int from, int to)
        {
            if (world.CityOwner[from] != country || world.CityOwner[to] != country)
            {
                return null;
            }

            var distance = new int[world.CityCount];
            var previous = new int[world.CityCount];
            var done = new bool[world.CityCount];
            Array.Fill(distance, int.MaxValue);
            distance[from] = 0;
            previous[from] = NoCity;

            for (int city = from; city != NoCity; city = Nearest(world, country, distance, done))
            {
                if (city == to)
                {
                    return Path(previous, to);
                }

                done[city] = true;
                for (int i = world.CityNeighborStart[city]; i < world.CityNeighborStart[city + 1]; i++)
                {
                    int next = world.CityNeighbors[i];
                    int through = distance[city] + world.CityNeighborKm[i];
                    if (world.CityOwner[next] == country && through < distance[next])
                    {
                        distance[next] = through;
                        previous[next] = city;
                    }
                }
            }

            return null;
        }

        // Yolun bütün uzunluğu.
        public static int Km(WorldState world, int[] route)
        {
            int km = 0;
            for (int i = 1; i < route.Length; i++)
            {
                km += KmBetween(world, route[i - 1], route[i]);
            }

            return km;
        }

        // Komşu iki şehrin arası.
        public static int KmBetween(WorldState world, int city, int neighbor)
        {
            for (int i = world.CityNeighborStart[city]; i < world.CityNeighborStart[city + 1]; i++)
            {
                if (world.CityNeighbors[i] == neighbor)
                {
                    return world.CityNeighborKm[i];
                }
            }

            throw new ArgumentException("Şehirler komşu değil: " + city + ", " + neighbor);
        }

        // Ülkelerin şehir sayısı azdır; sıralı yapı tutmak yerine liste taranır.
        private static int Nearest(WorldState world, int country, int[] distance, bool[] done)
        {
            int nearest = NoCity;
            for (int i = world.CountryCityStart[country]; i < world.CountryCityStart[country + 1]; i++)
            {
                int city = world.CountryCities[i];
                if (!done[city] && distance[city] != int.MaxValue && (nearest == NoCity || distance[city] < distance[nearest]))
                {
                    nearest = city;
                }
            }

            return nearest;
        }

        private static int[] Path(int[] previous, int to)
        {
            var path = new List<int>();
            for (int city = to; city != NoCity; city = previous[city])
            {
                path.Add(city);
            }

            path.Reverse();
            return path.ToArray();
        }
    }
}
