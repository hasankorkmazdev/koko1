using System;
using System.Collections.Generic;
using System.Linq;
using GeoWar.Game;
using GeoWar.Map;
using GeoWar.Simulation;
using GeoWar.Tools;

namespace GeoWar.Tests
{
    // Ülke bazlı başlangıç: docs/INITIAL_DATA.md.
    public static class InitialDataTests
    {
        private const int First = 0;
        private const int Second = 1;
        private const int CitiesPerCountry = 4;
        private const int Factor = 100;
        private const long Unit = EconomyDefinition.MilliPerUnit;

        // docs/INITIAL_DATA.md 12.4
        private const int SyriaMinEnergyPermille = 850;
        private static readonly string[] Countries = { "AA", "BB" };

        private static Action<string, bool> _check;
        private static EconomyDefinition _economy;
        private static MilitaryDefinition _military;

        public static void Run(Action<string, bool> check)
        {
            _check = check;
            _economy = EconomyJsonLoader.Load(Factor);
            _military = EconomyJsonLoader.LoadMilitary(_economy);

            FilesFitTheMap();
            MoneyAndStockFollowTheCountry();
            TaxAndSatisfactionFollowTheCountry();
            OnlyWrittenValuesChange();
            UnitsStartReady();
            CoreCitiesAreWrittenByCode();
            OnlyWrittenFacilitiesAreBuilt();
            PortsCanBeWritten();
            WrongDataIsAnError();
        }

        private static void FilesFitTheMap()
        {
            MapData map = PopulationTests.LoadMap();
            UiData ui = UiTests.Load();
            int[] cities = Enumerable.Range(0, map.Countries.Length).Select(country => map.ProvinceCountry.Count(owner => owner == country)).ToArray();
            WorldState world = WorldGenerator.Create(_economy, new WorldGeneratorSettings
            {
                CitiesPerCountry = cities,
                CityPopulations = PopulationTable.ForCities(PopulationTests.LoadData(), map.ProvinceIds, cities.Sum()),
                CountryGrowthPerMillionPerYear = PopulationTable.GrowthForCountries(PopulationTests.LoadData(), map.Countries),
                DepositPermille = DepositTable.ForCities(_economy, DepositTests.LoadData(), map.Countries, map.ProvinceCountry, map.ProvinceIds, cities.Sum()),
                FacilitiesPerCity = 0
            });
            for (int country = 0; country < map.Countries.Length; country++)
            {
                CountryViewData view = ui.Countries.Find(item => item.Key == map.Countries[country]);
                world.CountryCapital[country] = Array.IndexOf(map.ProvinceIds, view.Capital);
            }

            MarkCoast(world, map);
            Dictionary<string, InitialCountryData> files = EconomyJsonLoader.LoadInitial();
            InitialCountryData[] data = InitialData.ForCountries(files, map.Countries);
            InitialData.Apply(_economy, _military, world, map.Countries, map.ProvinceIds, data);

            IEnumerable<int> countries = Enumerable.Range(0, map.Countries.Length);
            _check("başlangıç: her şehir %20 vergi ve %70 memnuniyetle başlar", world.CityTaxPercent.All(tax => tax == 20) && world.Satisfaction.All(value => value == 700));
            _check("başlangıç: her ülkenin parası ve stoğu var", countries.All(country => world.Money[country] > 0 && Stock(world, country, "food") > 0));
            IEnumerable<int> withoutStock = countries.Where(country => data[country].Stock.Count == 0);
            _check("başlangıç: stok yazmayan ülkenin askeri ürünü yok", withoutStock.All(country => Stock(world, country, "rifle") == 0 && Stock(world, country, "tank") == 0));
            _check("başlangıç: her ülkenin tek garnizon şeması var", countries.All(country => world.CountryTemplates[country].Count(template => template.IsGarrison) == 1));
            _check("başlangıç: şemaların rengi seçilebilir", countries.All(country => world.CountryTemplates[country].All(template => ui.UnitColors.Contains(template.Color))));
            _check("başlangıç: şemaların simgesi seçilebilir", countries.All(country => world.CountryTemplates[country].All(template => ui.UnitIcons.Contains(template.Icon))));
            IEnumerable<int> withSharedUnits = countries.Where(country => data[country].Units == files[InitialData.SharedName].Units);
            _check("başlangıç: birlik yazmayan ülkenin başkentinde üç tugay var", withSharedUnits.Any() && withSharedUnits.All(country =>
                world.CountryUnits[country].Count == 3 && world.CountryUnits[country].All(unit => unit.City == world.CountryCapital[country])));
            _check("başlangıç: her ülkenin başladığı şehirler çekirdek toprağıdır", countries.All(country =>
                Enumerable.Range(0, world.CityCount).All(city => world.IsCore(country, city) == (world.CityOwner[city] == country))));
            _check("başlangıç: Türkiye ve Suriye'nin çekirdek toprağı yazılıdır", files["TR"].Core.Distinct().Count() == 81 && files["SY"].Core.Distinct().Count() == 12);
            _check("başlangıç: Türkiye savaşa yetecek mühimmatla başlar", Stock(world, Array.IndexOf(map.Countries, "TR"), "ammunition") > 0);
            EveryCountryStartsWithItsOwnFacilities(world, map, files);
            _check("başlangıç: savaşta başlayan ülkelerin mühimmatı var", ui.StartingWars.Count > 0 && ui.StartingWars.All(war =>
                files[war.A].Stock.Any(stock => stock.Key == "ammunition" && stock.Units > 0) && files[war.B].Stock.Any(stock => stock.Key == "ammunition" && stock.Units > 0)));
            SyriaGuardsTheTurkishBorder(world, map);
            SyriaStartsWithItsOwnFacilities(world, Array.IndexOf(map.Countries, "SY"), files["SY"]);
            TurkeyStartsWithItsOwnFacilities(world, Array.IndexOf(map.Countries, "TR"), files["TR"]);
            EnergyPriorityIsARealChoiceForTurkey(world, Array.IndexOf(map.Countries, "TR"));
            TurkeyMakesPowerAsIn2000(world, Array.IndexOf(map.Countries, "TR"));
        }

        private static void MarkCoast(WorldState world, MapData map)
        {
            for (int city = 0; city < world.CityCount; city++)
            {
                int start = map.VertexStart[city];
                int end = map.VertexStart[city + 1];
                world.CityCoastal[city] = map.CoastLines.Where((_, i) => i % 2 == 0).Any(vertex => vertex >= start && vertex < end);
            }
        }

        // docs/INITIAL_DATA.md 7 ve 13
        private static void EveryCountryStartsWithItsOwnFacilities(WorldState world, MapData map, Dictionary<string, InitialCountryData> files)
        {
            _check("başlangıç: her ülkenin tesis listesi var", map.Countries.All(key => files.ContainsKey(key) && files[key].Facilities.Count > 0));
            _check("başlangıç: her ülkenin tesisleri listeden gelir", Enumerable.Range(0, map.Countries.Length).All(country =>
                SlotsOf(world, country).Count(slot => world.FacilityBuilding[slot] != WorldState.NoBuilding) == files[map.Countries[country]].Facilities.Count));

            int port = _economy.BuildingIndex("port");
            string[] withoutPort = Enumerable.Range(0, map.Countries.Length)
                .Where(country => SlotsOf(world, country).All(slot => world.FacilityBuilding[slot] != port)).Select(country => map.Countries[country]).ToArray();
            _check("başlangıç: limansız başlayanlar bilinen üç ülke", new HashSet<string>(withoutPort).SetEquals(new[] { "AM", "SY", "TR" }));

            int ammunition = _economy.RecipeIndex("ammunition");
            _check("başlangıç: KKTC dışında her ülke mühimmat üretir", Enumerable.Range(0, map.Countries.Length)
                .All(country => SlotsOf(world, country).Any(slot => world.FacilityRecipe[slot] == ammunition) == (map.Countries[country] != "KKTC")));

            for (int country = 0; country < map.Countries.Length; country++)
            {
                EconomySimulator.AdvanceCountry(_economy, world, country, _military);
            }

            _check("başlangıç: her ülkenin enerjisi en az %80", Enumerable.Range(0, map.Countries.Length).All(country => world.EnergyRatioPermille[country] >= 800));
        }

        private static void SyriaGuardsTheTurkishBorder(WorldState world, MapData map)
        {
            int syria = Array.IndexOf(map.Countries, "SY");
            int turkey = Array.IndexOf(map.Countries, "TR");
            MapRoutes.CityNeighbors(map, world.CityCount, out int[] start, out int[] neighbors);
            int[] border = Enumerable.Range(0, world.CityCount)
                .Where(city => world.CityOwner[city] == syria && Enumerable.Range(start[city], start[city + 1] - start[city]).Any(i => world.CityOwner[neighbors[i]] == turkey))
                .ToArray();
            List<MilitaryUnit> units = world.CountryUnits[syria];
            int vehicle = _military.PartIndex("armored_vehicle");
            _check("başlangıç: Suriye'nin her Türkiye sınır şehrinde bir birlik var", border.Length == 5 && border.All(city => units.Count(unit => unit.City == city) == 1));
            _check("başlangıç: Suriye'nin sınır birlikleri araçlı ve hazır", units.Where(unit => border.Contains(unit.City))
                .All(unit => unit.Template.Counts[vehicle] > 0 && unit.TrainingDays == 0 && _military.FillPermille(unit) == EconomyDefinition.Permille));
            _check("başlangıç: Suriye'nin yedek ekipmanı var", Enumerable.Range(0, _economy.ResourceCount)
                .Where(_economy.IsDefenseProduct).All(resource => world.Stock[syria * world.ResourceCount + resource] > 0));
        }

        private static void SyriaStartsWithItsOwnFacilities(WorldState world, int syria, InitialCountryData file)
        {
            int[] slots = SlotsOf(world, syria).Where(slot => world.FacilityBuilding[slot] != WorldState.NoBuilding).ToArray();
            _check("başlangıç: Suriye'nin tesisleri listeden gelir", slots.Length > 0 && slots.Length == file.Facilities.Count);

            EconomySimulator.AdvanceCountry(_economy, world, syria, _military);
            int food = syria * world.ResourceCount + _economy.Food;
            _check("başlangıç: Suriye ordusuyla birlikte yediğinden çok gıda üretir", world.DailyConsumed[food] > 0 && world.DailyProduced[food] > world.DailyConsumed[food]);
            _check("başlangıç: Suriye'nin enerjisi en az %85", world.EnergyRatioPermille[syria] >= SyriaMinEnergyPermille);
            int gas = syria * world.ResourceCount + Array.IndexOf(_economy.ResourceKeys, "gas");
            _check("başlangıç: Suriye yaktığı doğalgazı kendisi çıkarır", world.DailyConsumed[gas] > 0 && world.DailyProduced[gas] >= world.DailyConsumed[gas]);
            _check("başlangıç: Suriye'nin Fırat üstünde iki barajı var", slots.Count(slot => world.FacilityBuilding[slot] == _economy.BuildingIndex("dam")) == 2);
        }

        // Türkiye enerji açığıyla başlar: docs/INITIAL_DATA.md 11.3. Oyuncu açığı kapatana kadar kimin öncelikli olacağını seçer.
        // Fabrikaların talebi küçük kalırsa "Önce fabrika" halka bir şey kaybettirmez: docs/ENERGY.md 4.
        private static void EnergyPriorityIsARealChoiceForTurkey(WorldState world, int turkey)
        {
            EconomySimulator.AdvanceCountry(_economy, world, turkey, _military);
            long delivered = world.EnergyDeliveredMilli[turkey];
            long people = world.EnergyPeopleDemandMilli[turkey];
            long factories = world.EnergyFactoryDemandMilli[turkey];
            long percent = delivered * 100 / (people + factories);
            _check("enerji dengesi: Türkiye enerjisinin yaklaşık beşte biri eksik başlar", percent >= 78 && percent <= 84);

            long shortDelivery = (people + factories) * 2 / 3;
            EnergyCommands.Share(EnergyPriority.Equal, shortDelivery, people, factories, out int equalPeople, out int equalFactories);
            EnergyCommands.Share(EnergyPriority.Factories, shortDelivery, people, factories, out int lastPeople, out _);
            EnergyCommands.Share(EnergyPriority.People, shortDelivery, people, factories, out _, out int lastFactories);
            _check("enerji dengesi: Türkiye'de talebin yaklaşık üçte biri fabrikaların", factories * 10 > (people + factories) * 3 && factories < people);
            _check("enerji dengesi: açıkta önce fabrika halkın payını belirgin düşürür", equalPeople - lastPeople > 150);
            _check("enerji dengesi: açıkta önce halk fabrikaları durdurmaz", lastFactories > 0 && lastFactories < equalFactories);
        }

        // Dünya Bankası, 2000: baraj %24,7, kömür %30,6, doğalgaz %37 ve petrol %7,5. Oyunda petrol santrali yoktur, payı doğalgazdadır.
        private static void TurkeyMakesPowerAsIn2000(WorldState world, int turkey)
        {
            int[] plants = EnergyReport.EnergyBuildings(_economy);
            var rows = new EnergyPlantRow[plants.Length];
            EnergyReport.CollectPlants(_economy, world, turkey, plants, rows);
            long total = rows.Sum(row => row.ProducedMilli);
            long Share(string plant) => rows.First(row => row.Building == _economy.BuildingIndex(plant)).ProducedMilli * 100 / total;
            _check("enerji 2000: üretim santrallerin toplamıdır", total > 0 && total == world.EnergyProducedMilli[turkey]);
            _check("enerji 2000: baraj payı gerçeğe yakın", Math.Abs(Share("dam") - 25) <= 3);
            _check("enerji 2000: kömür payı gerçeğe yakın", Math.Abs(Share("coal_plant") - 31) <= 3);
            _check("enerji 2000: doğalgaz payı gerçeğe yakın", Math.Abs(Share("gas_plant") - 44) <= 3);
            _check("enerji 2000: güneş ve rüzgar yok", Share("solar_plant") == 0 && Share("wind_plant") == 0);
        }

        private static void TurkeyStartsWithItsOwnFacilities(WorldState world, int turkey, InitialCountryData file)
        {
            int[] slots = SlotsOf(world, turkey).Where(slot => world.FacilityBuilding[slot] != WorldState.NoBuilding).ToArray();
            _check("başlangıç: Türkiye'nin tesisleri listeden gelir", slots.Length > 0 && slots.Length == file.Facilities.Count);
            _check("başlangıç: Türkiye'nin tesisleri aynı gün hazır olmaz", slots.Select(slot => world.FacilityExperience[slot]).Distinct().Count() > 20
                && slots.All(slot => !FacilityCommands.IsReadyToUpgrade(_economy, world, slot)));
            _check("başlangıç: Türkiye'nin 15 tugayı hazır", world.CountryUnits[turkey].Count == 15
                && world.CountryUnits[turkey].All(unit => unit.TrainingDays == 0 && _military.FillPermille(unit) == EconomyDefinition.Permille));

            // Kurulumda kalan boş yer oyuncunundur: ülkenin en az üçte biri boş. 2000'de Türkiye tank üretmiyordu; öbür ürünlerin hepsinin fabrikası var.
            // Santraller sayılmaz: 2000'de güneş ve rüzgar santrali yoktu.
            int[] missing = Enumerable.Range(0, _economy.RecipeCount)
                .Where(recipe => _economy.Kinds[recipe] == RecipeKind.Factory && slots.All(slot => world.FacilityRecipe[slot] != recipe)).ToArray();
            _check("başlangıç: Türkiye tank dışında her fabrika ürününü üretir", missing.Length == 1 && _economy.RecipeKeys[missing[0]] == "tank");
            _check("başlangıç: Türkiye'de kuracak yer kalır", slots.Length * 3 <= SlotsOf(world, turkey).Count() * 2);

            EconomySimulator.AdvanceDay(_economy, world);
            int food = turkey * world.ResourceCount + _economy.Food;
            // Stok birkaç aylıktır: oyuncu yıl dolmadan ya fabrika kurar ya da pazardan alır.
            string[] lacking = { "medicine", "fuel", "gas", "oil", "steel", "spare" };
            _check("başlangıç: Türkiye'nin eksik kaynakları 4-8 ay yeter", lacking.All(key =>
            {
                int index = turkey * world.ResourceCount + _economy.ResourceIndex(key);
                long shortage = world.DailyConsumed[index] - world.DailyProduced[index];
                return shortage > 0 && world.Stock[index] / world.DailyConsumed[index] >= 120 && world.Stock[index] / world.DailyConsumed[index] <= 240;
            }));
            _check("başlangıç: Türkiye yediğinden çok gıda üretir", world.DailyConsumed[food] > 0 && world.DailyProduced[food] > world.DailyConsumed[food]);
        }

        private static void MoneyAndStockFollowTheCountry()
        {
            WorldState world = Applied(new InitialCountryData
            {
                Money = 7,
                Stock = new List<InitialStock> { new InitialStock { Key = "steel", Units = 9 }, new InitialStock { Key = "tank", Units = 2 } }
            });
            _check("başlangıç: para çarpanla büyür", world.Money[First] == 7 * Factor * Unit && world.Money[Second] == 50 * Factor * Unit);
            _check("başlangıç: yazılan stok geçerlidir", Stock(world, First, "steel") == 9 * Factor * Unit && Stock(world, First, "iron") == 0);
            _check("başlangıç: yazılmayan stok nüfusa göredir", world.CountryPopulation[Second] > 1000000 && Stock(world, Second, "steel") == 5 * world.CountryPopulation[Second] / 1000000 * Factor * Unit);
            _check("başlangıç: tane ile sayılan çarpılmaz", Stock(world, First, "tank") == 2 * Unit && Stock(world, First, "machine") == 3 * world.CountryPopulation[First] / 1000000 * Unit);
            _check("başlangıç: askeri ürün yazılmadıysa boştur", Stock(world, First, "rifle") == 0 && Stock(world, Second, "tank") == 0);
        }

        private static void TaxAndSatisfactionFollowTheCountry()
        {
            WorldState world = Applied(new InitialCountryData { TaxPercent = 0, SatisfactionPercent = 45 });
            int own = world.CountryCities[world.CountryCityStart[First]];
            int other = world.CountryCities[world.CountryCityStart[Second]];
            _check("başlangıç: vergi ve memnuniyet ülkenin dosyasından gelir", world.CityTaxPercent[own] == 0 && world.CityNextTaxPercent[own] == 0 && world.Satisfaction[own] == 450);
            _check("başlangıç: yazmayan ülke ortak vergi ve memnuniyetle başlar", world.CityTaxPercent[other] == 30 && world.CityNextTaxPercent[other] == 30 && world.Satisfaction[other] == 600);
            _check("başlangıç: adıma uymayan vergi hatadır", Fails(() => Applied(new InitialCountryData { TaxPercent = 23 })));
            _check("başlangıç: %100'ü aşan memnuniyet hatadır", Fails(() => Applied(new InitialCountryData { SatisfactionPercent = 101 })));
        }

        private static void OnlyWrittenValuesChange()
        {
            InitialCountryData shared = Shared();
            shared.Stock = new List<InitialStock> { new InitialStock { Key = "gold", Units = 1 } };
            InitialCountryData merged = InitialData.Merge(shared, new InitialCountryData
            {
                StockPerMillion = new List<InitialStock> { new InitialStock { Key = "steel", Units = 0 } },
                Stock = new List<InitialStock> { new InitialStock { Key = "steel", Units = 3 } },
                Templates = new List<UnitTemplateData> { Template("Piyade", false, 500), Template("Dağ", false, 100) }
            });
            _check("başlangıç: yazılmayan değer ortak dosyadan gelir", merged.Money == shared.Money && merged.Units == shared.Units);
            _check("başlangıç: nüfusa göre stokta sıfır da yazılabilir", merged.StockPerMillion.Single(stock => stock.Key == "steel").Units == 0 && merged.StockPerMillion.Count == shared.StockPerMillion.Count);
            _check("başlangıç: stok maddeleri üst üste biner", merged.Stock.Select(stock => stock.Key).SequenceEqual(new[] { "gold", "steel" }));
            _check("başlangıç: aynı adlı şema değişir, yenisi eklenir",
                merged.Templates.Select(template => template.Name).SequenceEqual(new[] { "Garnizon", "Piyade", "Dağ" }) && merged.Templates[1].Parts[0].Amount == 500);
            _check("başlangıç: ortak veri değişmez", shared.Stock.Count == 1 && shared.Templates.Count == 2 && shared.Templates[1].Parts[0].Amount == 1000);
        }

        private static void UnitsStartReady()
        {
            WorldState plain = NewWorld();
            WorldState world = Applied(new InitialCountryData { Units = new List<InitialUnit> { Units("Piyade", "AA-2", 2), Units("Piyade", InitialData.CapitalCity, 1) } });
            List<MilitaryUnit> units = world.CountryUnits[First];
            int second = Array.IndexOf(CityIds(), "AA-2");
            _check("başlangıç: birlikler yazılan şehirdedir", units.Select(unit => unit.City).SequenceEqual(new[] { second, second, world.CountryCapital[First] }));
            _check("başlangıç: eğitim bitmiş, ekipman tam", units.All(unit => unit.TrainingDays == 0 && _military.FillPermille(unit) == EconomyDefinition.Permille));
            _check("başlangıç: numaralar sırayla", units.Select(unit => unit.Number).SequenceEqual(new[] { 1, 2, 3 }));
            _check("başlangıç: birlik nüfustan ve stoktan düşmez", world.Population.SequenceEqual(plain.Population) && Stock(world, First, "rifle") == 0);
            _check("başlangıç: diğer ülke ortak listeyi alır", world.CountryUnits[Second].Count == 3 && world.CountryUnits[Second][0].Template != units[0].Template);

            UnitCommands.TryRaise(_military, world, First, 1, world.CountryCapital[First], 1);
            _check("başlangıç: yeni birlik numaraya kaldığı yerden devam eder", units.Count == 4 && units[3].Number == 4);
        }

        private static void CoreCitiesAreWrittenByCode()
        {
            WorldState world = Applied(new InitialCountryData { Core = new List<string> { "AA-1", "BB-2" } });
            string[] ids = CityIds();
            _check("çekirdek: yalnızca yazılan şehirler", Enumerable.Range(0, world.CityCount).Where(city => world.IsCore(First, city)).Select(city => ids[city]).SequenceEqual(new[] { "AA-1", "BB-2" }));
            _check("çekirdek: yazmayan ülkenin başladığı şehirler", Enumerable.Range(0, world.CityCount).All(city => world.IsCore(Second, city) == (world.CityOwner[city] == Second)));
            _check("çekirdek: bilinmeyen şehir hatadır", Fails(() => Applied(new InitialCountryData { Core = new List<string> { "AA-99" } })));
        }

        private static void OnlyWrittenFacilitiesAreBuilt()
        {
            WorldState world = Applied(new InitialCountryData
            {
                Facilities = new List<InitialFacility>
                {
                    Facility("AA-1", "steel_factory", null, 0),
                    Facility("AA-1", "machine_factory", "machine", 3),
                    Facility("AA-2", "gold_mine", null, 1),
                    new InitialFacility { City = "AA-3", Building = "weapon_equipment_factory", Recipe = "ammunition", Level = 2, Progress = 40 }
                }
            });
            int[] slots = SlotsOf(world, First).Where(slot => world.FacilityBuilding[slot] != WorldState.NoBuilding).ToArray();
            _check("başlangıç: yalnızca yazılan tesisler kalır", slots.Select(slot => _economy.BuildingKeys[world.FacilityBuilding[slot]])
                .SequenceEqual(new[] { "steel_factory", "machine_factory", "gold_mine", "weapon_equipment_factory" }));
            _check("başlangıç: seviye ve ürün yazıldığı gibidir", slots.Select(slot => world.FacilityLevel[slot]).SequenceEqual(new[] { 1, 3, 1, 2 })
                && slots.Select(slot => _economy.RecipeKeys[world.FacilityRecipe[slot]]).SequenceEqual(new[] { "steel", "machine", "gold_mine", "ammunition" }));
            _check("başlangıç: ilerleme yüzdeyle yazılır", world.FacilityExperience[slots[0]] == 0
                && world.FacilityExperience[slots[3]] == FacilityCommands.ExperienceNeeded(_economy, 2) * 40 / 100);
            _check("başlangıç: tesis kurulmuş ve çalışır haldedir", slots.All(slot => world.FacilityBuildDays[slot] == 0 && world.FacilityMachineDays[slot] > 0));
            int links = FacilityCommands.LinkCount(_economy, world, 0, world.FacilityRecipe[slots[1]]);
            _check("başlangıç: kombina hesaplanır", links > 0 && world.FacilityKombinaPermille[slots[1]] == links * _economy.Balance.KombinaPermillePerLink);
            _check("başlangıç: diğer ülkede de yalnızca kendi listesi kurulur", SlotsOf(world, Second).Count(slot => world.FacilityBuilding[slot] != WorldState.NoBuilding) == 1);
        }

        private static void PortsCanBeWritten()
        {
            WorldState world = NewWorld();
            world.CityCoastal[0] = true;
            ApplyTo(world, new InitialCountryData { Facilities = new List<InitialFacility> { Facility("AA-1", "port", null, 1) } });
            int slot = SlotsOf(world, First).Single(item => world.FacilityBuilding[item] != WorldState.NoBuilding);
            _check("başlangıç: liman yazılabilir", world.FacilityBuilding[slot] == _economy.BuildingIndex("port")
                && world.FacilityRecipe[slot] == WorldState.NoRecipe && FacilityCommands.IsInService(world, slot));
            _check("başlangıç: kıyısı olmayan şehre liman yazılamaz", Fails(() => AppliedFacilities(Facility("AA-1", "port", null, 1))));
            _check("başlangıç: limanın ürünü olmaz", Fails(() => AppliedFacilities(Facility("AA-1", "airport", "steel", 1))));
        }

        private static void WrongDataIsAnError()
        {
            Dictionary<string, InitialCountryData> unknown = FilesWith(new InitialCountryData());
            unknown.Add("XX", new InitialCountryData());
            _check("başlangıç: bilinmeyen ülke dosyası hatadır", Fails(() => InitialData.ForCountries(unknown, Countries)));
            Dictionary<string, InitialCountryData> unlisted = FilesWith(new InitialCountryData());
            _check("başlangıç: her ülkenin listesi varsa hata yok", !Fails(() => InitialData.ForCountries(unlisted, Countries)));
            unlisted[Countries[Second]].Facilities = new List<InitialFacility>();
            _check("başlangıç: tesis listesi boş ülke hatadır", Fails(() => InitialData.ForCountries(unlisted, Countries)));
            unlisted.Remove(Countries[Second]);
            _check("başlangıç: dosyası olmayan ülke hatadır", Fails(() => InitialData.ForCountries(unlisted, Countries)));
            _check("başlangıç: ortak dosya şarttır", Fails(() => InitialData.ForCountries(new Dictionary<string, InitialCountryData>(), Countries)));
            _check("başlangıç: yabancı şehir hatadır", Fails(() => Applied(new InitialCountryData { Units = new List<InitialUnit> { Units("Piyade", "BB-1", 1) } })));
            _check("başlangıç: garnizon birlik olmaz", Fails(() => Applied(new InitialCountryData { Units = new List<InitialUnit> { Units("Garnizon", "AA-1", 1) } })));
            _check("başlangıç: bilinmeyen stok hatadır", Fails(() => Applied(new InitialCountryData { Stock = new List<InitialStock> { new InitialStock { Key = "boron", Units = 1 } } })));
            _check("başlangıç: tesisin ürünü kendisinin olmalı", Fails(() => AppliedFacilities(Facility("AA-1", "steel_factory", "machine", 1))));
            _check("başlangıç: yatağı olmayan şehre maden kurulmaz", Fails(() => AppliedFacilities(Facility("AA-1", "gold_mine", null, 1))));
            _check("başlangıç: seviye sınırı aşılmaz", Fails(() => AppliedFacilities(Facility("AA-1", "steel_factory", null, _economy.Balance.MaxFacilityLevel + 1))));
            _check("başlangıç: ilerleme yüzdeyi aşmaz", Fails(() => AppliedFacilities(new InitialFacility { City = "AA-1", Building = "steel_factory", Level = 1, Progress = 101 })));
            InitialFacility[] tooMany = Enumerable.Repeat(Facility("AA-1", "steel_factory", null, 1), _economy.Balance.MaxCitySlots + 1).ToArray();
            _check("başlangıç: slottan fazla tesis hatadır", Fails(() => AppliedFacilities(tooMany)));
        }

        private static WorldState AppliedFacilities(params InitialFacility[] facilities)
        {
            return Applied(new InitialCountryData { Facilities = facilities.ToList() });
        }

        private static WorldState Applied(InitialCountryData own)
        {
            WorldState world = NewWorld();
            ApplyTo(world, own);
            return world;
        }

        private static void ApplyTo(WorldState world, InitialCountryData own)
        {
            InitialData.Apply(_economy, _military, world, Countries, CityIds(), InitialData.ForCountries(FilesWith(own), Countries));
        }

        // Tesis listesi şarttır: testin yazmadığı ülkeye tek fabrika verilir.
        private static Dictionary<string, InitialCountryData> FilesWith(InitialCountryData own)
        {
            own.Facilities = own.Facilities ?? new List<InitialFacility> { Facility("AA-1", "steel_factory", null, 1) };
            var other = new InitialCountryData { Facilities = new List<InitialFacility> { Facility("BB-1", "steel_factory", null, 1) } };
            return new Dictionary<string, InitialCountryData> { { InitialData.SharedName, Shared() }, { Countries[First], own }, { Countries[Second], other } };
        }

        // Yatak verisi yalnızca ikinci şehirde altın tanır.
        private static WorldState NewWorld()
        {
            var deposits = new int[Countries.Length * CitiesPerCountry * _economy.BuildingCount];
            deposits[_economy.BuildingCount + _economy.BuildingIndex("gold_mine")] = EconomyDefinition.Permille;
            return WorldGenerator.Create(_economy, new WorldGeneratorSettings
            {
                CountryCount = Countries.Length,
                CityCount = Countries.Length * CitiesPerCountry,
                DepositPermille = deposits,
                FacilitiesPerCity = 0
            });
        }

        private static IEnumerable<int> SlotsOf(WorldState world, int country)
        {
            return Enumerable.Range(0, world.FacilityCount).Where(slot => world.CityOwner[world.FacilityCity[slot]] == country);
        }

        private static string[] CityIds()
        {
            return Countries.SelectMany(country => Enumerable.Range(1, CitiesPerCountry).Select(number => country + "-" + number)).ToArray();
        }

        private static InitialCountryData Shared()
        {
            return new InitialCountryData
            {
                Money = 50,
                TaxPercent = 30,
                SatisfactionPercent = 60,
                StockPerMillion = new List<InitialStock> { new InitialStock { Key = "steel", Units = 5 }, new InitialStock { Key = "machine", Units = 3 } },
                Templates = new List<UnitTemplateData> { Template("Garnizon", true, 300), Template("Piyade", false, 1000) },
                Units = new List<InitialUnit> { Units("Piyade", InitialData.CapitalCity, 3) }
            };
        }

        private static UnitTemplateData Template(string name, bool isGarrison, int soldiers)
        {
            return new UnitTemplateData
            {
                Name = name,
                Type = "brigade",
                Icon = "infantry", Color = "#6F7A45",
                IsGarrison = isGarrison,
                Parts = new List<UnitPartAmount> { new UnitPartAmount { Key = "soldier", Amount = soldiers } }
            };
        }

        private static InitialUnit Units(string template, string city, int count)
        {
            return new InitialUnit { Template = template, City = city, Count = count };
        }

        private static InitialFacility Facility(string city, string building, string recipe, int level)
        {
            return new InitialFacility { City = city, Building = building, Recipe = recipe, Level = level };
        }

        private static long Stock(WorldState world, int country, string key)
        {
            return world.Stock[country * world.ResourceCount + _economy.ResourceIndex(key)];
        }

        private static bool Fails(Action action)
        {
            try
            {
                action();
                return false;
            }
            catch (InvalidOperationException)
            {
                return true;
            }
        }
    }
}
