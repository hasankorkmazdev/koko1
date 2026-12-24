using System;
using System.Linq;
using GeoWar.Simulation;

namespace GeoWar.Tests
{
    // Ekonomik index: docs/ECONOMY.md 5.
    public static class EconomicIndexTests
    {
        private const int Country = 0;
        private const int Other = 1;
        private const long Unit = EconomyDefinition.MilliPerUnit;
        private const long DaysPerYear = 365;

        private static EconomyDefinition _definition;
        private static Action<string, bool> _check;

        public static void Run(Action<string, bool> check, EconomyDefinition definition)
        {
            _check = check;
            _definition = definition;

            GoodsCountWhereverTheyAre();
            FacilitiesKeepTheirCost();
            GridKeepsItsCost();
            ProductionIsNetOfInputs();
            AverageFollowsDays();
            RankPutsTheRichestFirst();
        }

        private static void GoodsCountWhereverTheyAre()
        {
            WorldState world = NewWorld();
            long start = Index(world);
            int steel = _definition.ResourceIndex("steel");
            long value = 10 * _definition.BasePriceMilli[steel];
            world.Stock[steel] += 10 * Unit;
            _check("ekonomik index: stok taban fiyatla sayılır", Index(world) == start + value);

            world.PriceMilli[steel] *= 2;
            _check("ekonomik index: pazar fiyatı indexi değiştirmez", Index(world) == start + value);

            world.Stock[steel] -= 10 * Unit;
            world.OfferMilli[steel] += 4 * Unit;
            world.InTransitMilli[steel] += 6 * Unit;
            _check("ekonomik index: pazardaki ve yoldaki mal sayılır", Index(world) == start + value);

            world.Stock[_definition.ResourceIndex("tank")] += 10 * Unit;
            _check("ekonomik index: askeri ürün sayılmaz", Index(world) == start + value);

            world.Money[Country] += 5 * Unit;
            _check("ekonomik index: nakit sayılır", Index(world) == start + value + 5 * Unit);
        }

        private static void FacilitiesKeepTheirCost()
        {
            WorldState world = NewWorld();
            int factory = _definition.BuildingIndex("steel_factory");
            Fill(world);
            long before = Index(world);
            int slot = FacilityCommands.TryBuild(_definition, world, Country, 0, factory, _definition.BuildingDefaultRecipe(factory));
            _check("ekonomik index: tesis kurmak indexi değiştirmez", slot >= 0 && Index(world) == before);

            world.FacilityBuildDays[slot] = 0;
            world.FacilityExperience[slot] = long.MaxValue / 2;
            bool started = FacilityCommands.TryUpgrade(_definition, world, Country, slot);
            _check("ekonomik index: geliştirme başlatmak indexi değiştirmez", started && Index(world) == before);
            world.FacilityUpgradeDays[slot] = 0;
            world.FacilityLevel[slot]++;
            _check("ekonomik index: biten geliştirme değerini korur", Index(world) == before);
        }

        private static void GridKeepsItsCost()
        {
            WorldState world = NewWorld();
            Fill(world);
            long before = Index(world);
            bool started = GridUpgrades.TryStart(_definition, world, Country);
            _check("ekonomik index: şebeke geliştirmesi indexi değiştirmez", started && Index(world) == before);
        }

        private static void ProductionIsNetOfInputs()
        {
            WorldState world = NewWorld();
            int steel = _definition.ResourceIndex("steel");
            int iron = _definition.ResourceIndex("iron");
            world.DailyProduced[steel] = 3 * Unit;
            ResourceUses.Add(world, iron, steel, 2 * Unit);
            ResourceUses.Add(world, steel, ResourceUses.Special(world, ResourceUses.People), Unit);
            ResourceUses.Add(world, steel, ResourceUses.Special(world, ResourceUses.Army), Unit);
            world.EnergyPeopleDemandMilli[Country] = 10 * Unit;
            world.EnergyPeoplePermille[Country] = 500;
            EconomicIndex.AddDay(_definition, world, Country);

            long expected = 3 * _definition.BasePriceMilli[steel] - 2 * _definition.BasePriceMilli[iron] + 5 * Unit * _definition.Balance.IndexEnergyPrice;
            _check("ekonomik index: üretimden girdi düşer, halka ulaşan elektrik eklenir", world.CountryAverageValueMilli[Country] == expected);

            long before = Index(world);
            world.CountryAverageValueMilli[Country] += Unit;
            world.CountryTaxIncomeMilli[Country] += Unit;
            _check("ekonomik index: günlük üretim ve vergi yıllık sayılır", Index(world) == before + 2 * DaysPerYear * Unit);
        }

        private static void AverageFollowsDays()
        {
            WorldState world = NewWorld();
            int steel = _definition.ResourceIndex("steel");
            long price = _definition.BasePriceMilli[steel];
            world.EnergyPeopleDemandMilli[Country] = 0;
            world.DailyProduced[steel] = 2 * Unit;
            EconomicIndex.AddDay(_definition, world, Country);
            world.Day++;
            world.DailyProduced[steel] = 4 * Unit;
            EconomicIndex.AddDay(_definition, world, Country);
            _check("ekonomik index: ilk günlerde geçen günlerin ortalamasıdır", world.CountryAverageValueMilli[Country] == 3 * price);

            world.Day = 1000;
            world.DailyProduced[steel] = 0;
            EconomicIndex.AddDay(_definition, world, Country);
            _check("ekonomik index: tek gün ortalamayı az oynatır", world.CountryAverageValueMilli[Country] == 3 * price - 3 * price / _definition.Balance.IndexAverageDays);
        }

        private static void RankPutsTheRichestFirst()
        {
            WorldState world = NewWorld();
            var values = new long[world.CountryCount];
            var ranks = new int[world.CountryCount];
            world.Money[Other] += 1000000000 * Unit;
            int count = EconomicIndex.Rank(_definition, world, values, ranks);
            int[] living = Enumerable.Range(0, world.CountryCount).Where(country => CountryReport.CityCount(world, country) > 0).ToArray();
            _check("ekonomik index: en yüksek ülke birincidir", ranks[Other] == 0);
            _check("ekonomik index: her ülkenin ayrı sırası vardır", living.Select(country => ranks[country]).OrderBy(rank => rank).SequenceEqual(Enumerable.Range(0, count)));
            _check("ekonomik index: şehri olmayan ülke sıraya girmez", count == living.Length && count < world.CountryCount
                && Enumerable.Range(0, world.CountryCount).Except(living).All(country => ranks[country] == EconomicIndex.NoRank));
        }

        private static void Fill(WorldState world)
        {
            world.Money[Country] = 100000000 * Unit;
            for (int resource = 0; resource < world.ResourceCount; resource++)
            {
                world.Stock[resource] = 1000000 * Unit;
            }
        }

        private static long Index(WorldState world)
        {
            return EconomicIndex.OfMilli(_definition, world, Country);
        }

        private static WorldState NewWorld()
        {
            return WorldGenerator.Create(_definition, new WorldGeneratorSettings { CountryCount = 3, CityCount = 9, FacilitiesPerCity = 0 });
        }
    }
}
