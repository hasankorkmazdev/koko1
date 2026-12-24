using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using GeoWar.Map;
using GeoWar.Simulation;

namespace GeoWar.Tests
{
    // Yatak verisi ve yoğunluk testleri. Kurallar docs/BALANCE.md 3. ve docs/RESOURCES.md 2. kuraldadır.
    public static class DepositTests
    {
        private const string DepositFile = "Assets/Data/Resources/deposits.json";
        private const string RegionFile = "Assets/Data/Resources/map_region.bytes";
        private const int Permille = EconomyDefinition.Permille;
        private const long Unit = EconomyDefinition.MilliPerUnit;
        private const int MaxDepositsPerCity = 3;

        // Yoğunluk tam sayıya yuvarlandığı için illerin toplamı dünya kapasitesinden biraz sapar.
        private const int CapacityTolerancePercent = 10;
        private const int Percent = 100;

        // 300 × %26,1 × %90 ÷ günde 3 petrol = 23,49 → 23
        private const int EasternProvinceOilPermille = 23000;

        // 5 × %7 × %40 ÷ günde 0,2 altın = 0,7 → en az 1
        private const int KardzhaliGoldPermille = 1000;

        // 300 × %25,5 × %54 ÷ günde 3 petrol = 13,77 → 14
        private const int KhantyOilPermille = 14000;

        private const int DoubleDensity = 2000;
        private const int SampleCityPopulation = 1000000;

        private static EconomyDefinition _definition;
        private static Action<string, bool> _check;
        private static MapData _map;
        private static int _mapCityCount;

        public static void Run(Action<string, bool> check, EconomyDefinition definition)
        {
            _check = check;
            _definition = definition;
            _map = LoadMap();
            _mapCityCount = CountMapCities();

            DepositData data = LoadData();
            int[] densities = RealDataLoads(data);
            if (densities != null)
            {
                NamesMatchTheMap(data);
                DensityFollowsShares(densities);
                WorldCapacityAddsUp(data, densities);
                CitiesHoldAtMostThreeDeposits(densities);
            }

            BadSharesAreRejected();
            WrongProvinceIsRejected();
            DataWorldUsesDeposits();
            FarmFitsEveryCityButIsNotBuiltAtStart();
            DensityMultipliesExtraction();
            DamNeedsARiverAndFollowsItsSize();
        }

        private static int[] RealDataLoads(DepositData data)
        {
            try
            {
                int[] densities = Table(data);
                _check("yatak: gerçek veri haritayla uyuşuyor", true);
                return densities;
            }
            catch (InvalidOperationException error)
            {
                _check("yatak: gerçek veri haritayla uyuşuyor: " + error.Message, false);
                return null;
            }
        }

        private static void NamesMatchTheMap(DepositData data)
        {
            var wrong = new List<string>();
            foreach (DepositResourceData resource in data.Resources)
            {
                foreach (DepositCountryData country in resource.Countries)
                {
                    foreach (DepositProvinceData province in country.Provinces)
                    {
                        int city = Array.IndexOf(_map.ProvinceIds, province.Id);
                        if (_map.ProvinceNames[city] != province.Name)
                        {
                            wrong.Add(province.Id + " " + province.Name);
                        }
                    }
                }
            }

            _check(wrong.Count == 0 ? "yatak: il adları haritayla aynı" : "yatak: il adları haritayla aynı: " + string.Join(", ", wrong), wrong.Count == 0);
        }

        private static void DensityFollowsShares(int[] densities)
        {
            _check("yatak: Doğu Eyaleti petrolü aşağı yuvarlanır (×23)", densities[Index("SAU-1098", "oil_well")] == EasternProvinceOilPermille);
            _check("yatak: Hantı-Mansi petrolü yukarı yuvarlanır (×14)", densities[Index("RUS-2396", "oil_well")] == KhantyOilPermille);
            _check("yatak: küçük yatak en az ×1 olur", densities[Index("BGR-2237", "gold_mine")] == KardzhaliGoldPermille);
            _check("yatak: adanın iki tarafında da ×1 doğalgaz var", densities[Index("CYP-3463", "gas_well")] == Permille && densities[Index("CYN-IS", "gas_well")] == Permille);
            _check("yatak: payı olmayan ilde yatak yok", densities[Index("TR-34", "oil_well")] == 0);

            bool whole = true;
            foreach (int density in densities)
            {
                whole &= density % Permille == 0;
            }

            _check("yatak: yoğunluk küsüratsızdır", whole);
        }

        // İllerin 1. seviyedeki üretimi toplanınca dünya kapasitesi çıkar; yuvarlama payı küçüktür.
        private static void WorldCapacityAddsUp(DepositData data, int[] densities)
        {
            bool allMatch = true;
            foreach (DepositResourceData resource in data.Resources)
            {
                int building = _definition.BuildingIndex(resource.Building);
                long baseMilli = DepositTable.BaseMilliPerDay(_definition, building);
                long total = 0;
                for (int city = 0; city < _mapCityCount; city++)
                {
                    total += densities[city * _definition.BuildingCount + building] * baseMilli / Permille;
                }

                long target = resource.WorldCapacity * Unit;
                if (Math.Abs(total - target) > target * CapacityTolerancePercent / Percent)
                {
                    allMatch = false;
                }
            }

            _check("yatak: illerin toplamı dünya kapasitesini verir", allMatch);
        }

        private static void CitiesHoldAtMostThreeDeposits(int[] densities)
        {
            int most = 0;
            for (int city = 0; city < _mapCityCount; city++)
            {
                int count = 0;
                for (int building = 0; building < _definition.BuildingCount; building++)
                {
                    if (densities[city * _definition.BuildingCount + building] > 0)
                    {
                        count++;
                    }
                }

                most = Math.Max(most, count);
            }

            _check("yatak: bir ilde en fazla 3 kaynak", most <= MaxDepositsPerCity);
        }

        private static void BadSharesAreRejected()
        {
            _check("yatak: bine tamamlanmayan ülke payı reddedilir", Rejects(OneDeposit("TR", 500, "TR-72", Permille)));
            _check("yatak: bine tamamlanmayan il payı reddedilir", Rejects(OneDeposit("TR", Permille, "TR-72", 600)));
        }

        private static void WrongProvinceIsRejected()
        {
            _check("yatak: bilinmeyen il reddedilir", Rejects(OneDeposit("TR", Permille, "XX-1", Permille)));
            _check("yatak: başka ülkenin ili reddedilir", Rejects(OneDeposit("TR", Permille, "SAU-1098", Permille)));
            _check("yatak: bilinmeyen ülke reddedilir", Rejects(OneDeposit("XX", Permille, "TR-72", Permille)));
        }

        private static void DataWorldUsesDeposits()
        {
            WorldState world = DataWorld(0);
            int oil = _definition.BuildingIndex("oil_well");
            int farm = _definition.BuildingIndex("farm");

            _check("yatak: verideki yatak şehre konur", FacilityCommands.HasDeposit(world, 0, oil));
            _check("yatak: veride olmayan yatak konmaz", !FacilityCommands.HasDeposit(world, 1, oil));
            _check("yatak: yoğunluk şehre konur", FacilityCommands.DepositPermille(world, 0, oil) == DoubleDensity);
            _check("yatak: yatağı olmayan ile kuyu kurulmaz", FacilityCommands.CheckPlacement(_definition, world, 1, oil) == BuildBlock.NoDeposit);
            _check("çiftlik: her ilde kurulabilir", FacilityCommands.CheckPlacement(_definition, world, 1, farm) == BuildBlock.None);
            _check("çiftlik: yoğunluğu yoktur", FacilityCommands.DepositPermille(world, 1, farm) == Permille);

            var listed = new List<int>();
            CountryReport.CollectDeposits(_definition, world, 0, listed);
            _check("çiftlik: rezerv listesinde görünmez", listed.Count == 1 && listed[0] == oil);
        }

        private static void FarmFitsEveryCityButIsNotBuiltAtStart()
        {
            WorldState sample = WorldGenerator.Create(_definition, new WorldGeneratorSettings
            {
                CountryCount = 2,
                CityCount = 20,
                FacilitiesPerCity = 4,
                ExtractionPercent = Percent,
                Seed = 7
            });
            WorldState data = DataWorld(4);
            int farm = _definition.BuildingIndex("farm");

            bool everyCity = true;
            for (int city = 0; city < sample.CityCount; city++)
            {
                everyCity &= FacilityCommands.HasDeposit(sample, city, farm);
            }

            _check("çiftlik: örnek dünyada her şehirde tarım arazisi var", everyCity);
            _check("çiftlik: örnek dünyada başlangıçta kurulmaz", CountBuilt(sample, farm) == 0);
            _check("çiftlik: veri dünyasında başlangıçta kurulmaz", CountBuilt(data, farm) == 0);
        }

        private static void DensityMultipliesExtraction()
        {
            int oil = _definition.BuildingIndex("oil_well");
            int recipe = _definition.BuildingDefaultRecipe(oil);
            var world = new WorldState(1, 1, 1, _definition.ResourceCount);
            world.CountryCityStart[1] = 1;
            world.CountryFacilityStart[1] = 1;
            world.CitySlotStart[1] = 1;
            world.Satisfaction[0] = _definition.Balance.BaseSatisfactionPermille;
            world.EnergyRatioPermille[0] = Permille;
            world.EnergyFactoryPermille[0] = Permille;
            world.RandomState[0] = 1;
            world.CityDepositPermille = new int[_definition.BuildingCount];
            world.DepositStride = _definition.BuildingCount;
            world.CityDepositPermille[oil] = DoubleDensity;
            world.CityDeposits[0] = 1L << oil;
            world.FacilityBuilding[0] = oil;
            world.FacilityRecipe[0] = recipe;
            world.FacilityLevel[0] = 1;
            world.FacilityMachineDays[0] = _definition.Balance.MachineLifeDays;
            for (int resource = 0; resource < _definition.ResourceCount; resource++)
            {
                world.PriceMilli[resource] = _definition.BasePriceMilli[resource];
            }

            EconomySimulator.AdvanceCountry(_definition, world, 0);

            long expected = _definition.OutputMilliPerDay[_definition.OutputStart[recipe]] * DoubleDensity / Permille;
            _check("yatak: iki kat yoğun kuyu iki kat çıkarır", world.Stock[_definition.ResourceIndex("oil")] == expected);
            _check("yatak: üretim hızına yoğunluk dahildir", world.FacilityOutputSpeedPermille[0] == DoubleDensity);
        }

        // Baraj da maden gibi yatak ister: yalnızca akarsuyu olan şehre, şehir başına bir tane kurulur; enerjisi akarsuyun gücüyle çarpılır.
        private static void DamNeedsARiverAndFollowsItsSize()
        {
            int dam = _definition.BuildingIndex("dam");
            var densities = new int[2 * _definition.BuildingCount];
            densities[dam] = DoubleDensity;
            WorldState world = WorldGenerator.Create(_definition, new WorldGeneratorSettings
            {
                CitiesPerCountry = new[] { 2 },
                CityPopulations = new long[] { SampleCityPopulation, SampleCityPopulation },
                DepositPermille = densities,
                FacilitiesPerCity = 0,
                Seed = 3
            });
            _check("baraj: akarsusu olmayan şehre kurulmaz", FacilityCommands.CheckPlacement(_definition, world, 1, dam) == BuildBlock.NoDeposit);
            _check("baraj: akarsusu olan şehre kurulur", FacilityCommands.PlaceReady(_definition, world, 0, dam, _definition.BuildingDefaultRecipe(dam), 1, 0) == BuildBlock.None);
            _check("baraj: şehre ikincisi kurulmaz", FacilityCommands.CheckPlacement(_definition, world, 0, dam) != BuildBlock.None);

            EconomySimulator.AdvanceCountry(_definition, world, 0);
            long expected = DepositTable.BaseMilliPerDay(_definition, dam) * DoubleDensity / Permille;
            var rows = new EnergyPlantRow[1];
            EnergyReport.CollectPlants(_definition, world, 0, new[] { dam }, rows);
            _check("baraj: iki kat güçlü akarsu iki kat enerji verir", world.EnergyProducedMilli[0] == expected && rows[0].ProducedMilli == expected);
        }

        // İki şehirli tek ülke; yalnızca ilk şehirde iki kat yoğun petrol var.
        private static WorldState DataWorld(int facilitiesPerCity)
        {
            var densities = new int[2 * _definition.BuildingCount];
            densities[_definition.BuildingIndex("oil_well")] = DoubleDensity;
            return WorldGenerator.Create(_definition, new WorldGeneratorSettings
            {
                CitiesPerCountry = new[] { 2 },
                CityPopulations = new long[] { SampleCityPopulation, SampleCityPopulation },
                DepositPermille = densities,
                FacilitiesPerCity = facilitiesPerCity,
                ExtractionPercent = Percent,
                Seed = 3
            });
        }

        private static int CountBuilt(WorldState world, int building)
        {
            int count = 0;
            for (int slot = 0; slot < world.FacilityCount; slot++)
            {
                if (world.FacilityBuilding[slot] == building)
                {
                    count++;
                }
            }

            return count;
        }

        private static DepositData OneDeposit(string country, int countryShare, string province, int provinceShare)
        {
            return new DepositData
            {
                Resources = new List<DepositResourceData>
                {
                    new DepositResourceData
                    {
                        Building = "oil_well",
                        WorldCapacity = 300,
                        Countries = new List<DepositCountryData>
                        {
                            new DepositCountryData
                            {
                                Country = country,
                                SharePermille = countryShare,
                                Provinces = new List<DepositProvinceData> { new DepositProvinceData { Id = province, SharePermille = provinceShare } }
                            }
                        }
                    }
                }
            };
        }

        private static bool Rejects(DepositData data)
        {
            try
            {
                Table(data);
                return false;
            }
            catch (InvalidOperationException)
            {
                return true;
            }
        }

        private static int[] Table(DepositData data)
        {
            return DepositTable.ForCities(_definition, data, _map.Countries, _map.ProvinceCountry, _map.ProvinceIds, _mapCityCount);
        }

        private static int Index(string provinceId, string building)
        {
            return Array.IndexOf(_map.ProvinceIds, provinceId) * _definition.BuildingCount + _definition.BuildingIndex(building);
        }

        private static int CountMapCities()
        {
            int count = 0;
            for (int province = 0; province < _map.ProvinceCount; province++)
            {
                if (_map.ProvinceCountry[province] != MapData.NoCountry)
                {
                    count++;
                }
            }

            return count;
        }

        internal static DepositData LoadData()
        {
            string json = File.ReadAllText(FindFile(DepositFile));
            return JsonSerializer.Deserialize<DepositData>(json, new JsonSerializerOptions { IncludeFields = true });
        }

        private static MapData LoadMap()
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
