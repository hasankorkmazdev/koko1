using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using GeoWar.Map;
using GeoWar.Simulation;

namespace GeoWar.Tests
{
    public static class PopulationTests
    {
        private const string PopulationFile = "Assets/Data/Resources/population.json";
        private const string RegionFile = "Assets/Data/Resources/map_region.bytes";
        private const int MapCityCount = 380;

        public static void Run(Action<string, bool> check, EconomyDefinition definition)
        {
            PopulationData data = LoadData();
            MapData map = LoadMap();
            EveryMapCityHasOneRecord(check, data, map);
            KnownCitiesAreExact(check, data);
            CountryTotalsMatchTheirSources(check, data, map);
            EverySourceIsNamed(check, data, map);
            MissingCityIsAnError(check, data);
            GrowthFollowsTheCountry(check, data, map, definition);
            GeneratorUsesTheList(check, definition);
            GeneratorStaysRandomWithoutAList(check, definition);
        }

        private static void EveryMapCityHasOneRecord(Action<string, bool> check, PopulationData data, MapData map)
        {
            check("nüfus: haritada " + MapCityCount + " şehir", CountCities(map) == MapCityCount);
            check("nüfus: şehir başına bir kayıt", data.Cities.Count == MapCityCount);

            var ids = new HashSet<string>();
            bool allPositive = true;
            bool allOnMap = true;
            foreach (CityPopulationData city in data.Cities)
            {
                ids.Add(city.Id);
                allPositive &= city.Population > 0;
                allOnMap &= Array.IndexOf(map.ProvinceIds, city.Id) >= 0;
            }

            check("nüfus: kimlikler tekrar etmez", ids.Count == data.Cities.Count);
            check("nüfus: sıfır veya eksi yok", allPositive);
            check("nüfus: her kayıt haritadadır", allOnMap);

            long[] populations = PopulationTable.ForCities(data, map.ProvinceIds, MapCityCount);
            check("nüfus: şehir sırası il sırasıdır", populations[Array.IndexOf(map.ProvinceIds, "TR-34")] == 10018735);
        }

        private static void KnownCitiesAreExact(Action<string, bool> check, PopulationData data)
        {
            check("nüfus: İstanbul 2000", PopulationOf(data, "TR-34") == 10018735);
            check("nüfus: Ankara 2000", PopulationOf(data, "TR-06") == 4007860);
            check("nüfus: İzmir 2000", PopulationOf(data, "TR-35") == 3370866);
            check("nüfus: Bursa 2000", PopulationOf(data, "TR-16") == 2125140);
            check("nüfus: Antalya 2000", PopulationOf(data, "TR-07") == 1719751);
            check("nüfus: Bayburt 2000", PopulationOf(data, "TR-69") == 97358);
            check("nüfus: Tunceli 2000", PopulationOf(data, "TR-62") == 93584);
            check("nüfus: Bağdat 2000", PopulationOf(data, "IRQ-3063") == 5179618);
            check("nüfus: Tahran 2000", PopulationOf(data, "IRN-3216") == 11054972);
            check("nüfus: Halep 2000", PopulationOf(data, "SYR-137") == 3401164);
        }

        private static void CountryTotalsMatchTheirSources(Action<string, bool> check, PopulationData data, MapData map)
        {
            // Türkiye dışındakiler Dünya Bankası'nın 2000 yılı toplamlarıdır.
            check("toplam: Türkiye sayımı", TotalOf(data, map, "TR") == 67803927);
            check("toplam: Bulgaristan", TotalOf(data, map, "BG") == 8170172);
            check("toplam: Ermenistan", TotalOf(data, map, "AM") == 3221100);
            check("toplam: Irak", TotalOf(data, map, "IQ") == 24424056);
            check("toplam: İran", TotalOf(data, map, "IR") == 66418659);
            check("toplam: Yunanistan", TotalOf(data, map, "GR") == 10805808);
            check("toplam: Gürcistan", TotalOf(data, map, "GE") == 4077131);
            check("toplam: Suriye", TotalOf(data, map, "SY") == 16637888);
            check("toplam: Azerbaycan", TotalOf(data, map, "AZ") == 8048600);
            check("toplam: Rusya", TotalOf(data, map, "RU") == 146596869);
            check("toplam: Mısır", TotalOf(data, map, "EG") == 73083284);
            check("toplam: Suudi Arabistan", TotalOf(data, map, "SA") == 16177722);
            check("toplam: Ürdün", TotalOf(data, map, "JO") == 5386945);
            check("toplam: İsrail", TotalOf(data, map, "IL") == 6289000);
            check("toplam: Filistin", TotalOf(data, map, "PS") == 2922153);
            check("toplam: Lübnan", TotalOf(data, map, "LB") == 4329340);
            check("toplam: KKTC", TotalOf(data, map, "KKTC") == 221526);
            check("toplam: Kıbrıs ve KKTC adanın tamamıdır", TotalOf(data, map, "CY") + TotalOf(data, map, "KKTC") == 947667);
        }

        private static void EverySourceIsNamed(Action<string, bool> check, PopulationData data, MapData map)
        {
            foreach (string country in map.Countries)
            {
                PopulationSourceData source = data.Sources.Find(item => item.Country == country);
                check("kaynak: " + country + " yazılı", source != null && !string.IsNullOrEmpty(source.Source) && !string.IsNullOrEmpty(source.Date));
            }
        }

        private static void MissingCityIsAnError(Action<string, bool> check, PopulationData data)
        {
            bool failed = false;
            try
            {
                PopulationTable.ForCities(data, new[] { "TR-34", "XX-99" }, 2);
            }
            catch (InvalidOperationException)
            {
                failed = true;
            }

            check("nüfus: eksik şehir hata verir", failed);
        }

        private static void GrowthFollowsTheCountry(Action<string, bool> check, PopulationData data, MapData map, EconomyDefinition definition)
        {
            int[] growth = PopulationTable.GrowthForCountries(data, map.Countries);
            check("artış: Türkiye yılda %1,27", growth[Array.IndexOf(map.Countries, "TR")] == 12700);
            check("artış: Rusya azalır", growth[Array.IndexOf(map.Countries, "RU")] < 0);

            bool failed = false;
            try
            {
                PopulationTable.GrowthForCountries(data, new[] { "XX" });
            }
            catch (InvalidOperationException)
            {
                failed = true;
            }

            check("artış: eksik ülke hata verir", failed);
            check("artış: hız çarpanı oranı büyütür", PopulationTable.DailyGrowth(3650000, 10000, 1000) == 100 && PopulationTable.DailyGrowth(3650000, 10000, 2000) == 200);
            check("artış: eksi oran aynı ölçüde azaltır", PopulationTable.DailyGrowth(3650000, -10000, 1000) == -100);

            var settings = new WorldGeneratorSettings
            {
                CitiesPerCountry = new[] { 1, 1, 1 },
                CityPopulations = new long[] { 3650000, 3650000, 3650000 },
                CountryGrowthPerMillionPerYear = new[] { 10000, 30000, -10000 },
                FacilitiesPerCity = 1,
                Seed = 4
            };
            WorldState world = WorldGenerator.Create(definition, settings);
            world.Stock[2 * world.ResourceCount + definition.Food] = 0;
            for (int country = 0; country < 3; country++)
            {
                EconomySimulator.AdvanceCountry(definition, world, country);
            }

            check("artış: her ülke kendi oranıyla büyür", world.Population[0] == 3650100 && world.Population[1] == 3650300);
            check("artış: gıda yoksa oran değil açlık geçerlidir", world.Population[2] == 3650000 - 3650000 * definition.Balance.StarvationPerMillionPerDay / EconomyDefinition.Million);
        }

        private static void GeneratorUsesTheList(Action<string, bool> check, EconomyDefinition definition)
        {
            var settings = new WorldGeneratorSettings
            {
                CitiesPerCountry = new[] { 2, 1 },
                CityPopulations = new long[] { 15754053, 82836, 1500000 },
                FacilitiesPerCity = 1,
                Seed = 4
            };

            WorldState world = WorldGenerator.Create(definition, settings);

            check("dünya: şehir verilen nüfusla başlar", world.Population[0] == 15754053 && world.Population[1] == 82836 && world.Population[2] == 1500000);
            check("dünya: ülke nüfusu şehirlerin toplamı", world.CountryPopulation[0] == 15754053 + 82836 && world.CountryPopulation[1] == 1500000);
            check("dünya: büyük şehirde çok slot", FacilityCommands.SlotCount(world, 0) == 13);
            check("dünya: küçük şehirde en az slot", FacilityCommands.SlotCount(world, 1) == definition.Balance.MinCitySlots);
            check("dünya: 1,5 milyonda bir slot artar", FacilityCommands.SlotCount(world, 2) == definition.Balance.MinCitySlots + 1);
        }

        private static void GeneratorStaysRandomWithoutAList(Action<string, bool> check, EconomyDefinition definition)
        {
            var settings = new WorldGeneratorSettings { CountryCount = 2, CityCount = 20, FacilitiesPerCity = 1, Seed = 4 };
            WorldState world = WorldGenerator.Create(definition, settings);

            bool inRange = true;
            bool varied = false;
            for (int city = 0; city < world.CityCount; city++)
            {
                inRange &= world.Population[city] >= settings.MinPopulation && world.Population[city] < settings.MaxPopulation;
                varied |= world.Population[city] != world.Population[0];
            }

            check("dünya: liste yoksa nüfus aralıkta rastgele", inRange && varied);
        }

        private static long PopulationOf(PopulationData data, string id)
        {
            CityPopulationData city = data.Cities.Find(item => item.Id == id);
            return city != null ? city.Population : -1;
        }

        private static long TotalOf(PopulationData data, MapData map, string countryKey)
        {
            int country = Array.IndexOf(map.Countries, countryKey);
            long total = 0;
            foreach (CityPopulationData city in data.Cities)
            {
                int province = Array.IndexOf(map.ProvinceIds, city.Id);
                if (province >= 0 && map.ProvinceCountry[province] == country)
                {
                    total += city.Population;
                }
            }

            return total;
        }

        private static int CountCities(MapData map)
        {
            int count = 0;
            for (int province = 0; province < map.ProvinceCount; province++)
            {
                if (map.ProvinceCountry[province] != MapData.NoCountry)
                {
                    count++;
                }
            }

            return count;
        }

        internal static PopulationData LoadData()
        {
            string json = File.ReadAllText(FindFile(PopulationFile));
            return JsonSerializer.Deserialize<PopulationData>(json, new JsonSerializerOptions { IncludeFields = true });
        }

        internal static MapData LoadMap()
        {
            using (FileStream stream = File.OpenRead(FindFile(RegionFile)))
            {
                return MapData.ReadFrom(stream);
            }
        }

        private static string FindFile(string relativePath)
        {
            string directory = AppContext.BaseDirectory;
            while (directory != null)
            {
                string candidate = Path.Combine(directory, relativePath);
                if (File.Exists(candidate))
                {
                    return candidate;
                }

                directory = Path.GetDirectoryName(directory);
            }

            throw new FileNotFoundException(relativePath);
        }
    }
}
