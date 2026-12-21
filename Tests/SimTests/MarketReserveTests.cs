using System;
using System.Linq;
using GeoWar.Simulation;

namespace GeoWar.Tests
{
    // AI ülkesinin elinde tuttuğu stok: docs/ECONOMY.md 2.8.
    public static class MarketReserveTests
    {
        private const long Unit = EconomyDefinition.MilliPerUnit;
        private const int Ai = 0;
        private const int Neighbor = 1;
        private const int Soldiers = 1000;
        private const int Tanks = 10;

        private static EconomyDefinition _economy;
        private static MilitaryDefinition _military;
        private static BalanceData _balance;
        private static Action<string, bool> _check;

        public static void Run(Action<string, bool> check, EconomyDefinition economy)
        {
            _check = check;
            _economy = economy;
            _military = UnitTests.SmallDefinition(economy);
            _balance = economy.Balance;

            PeaceKeepsOneYearOfFood();
            WarKeepsTwoYearsOfFood();
            OtherGoodsKeepNineMonths();
            PeaceKeepsAmmunitionForTheArmy();
            PeaceKeepsOneSpareSetOfWeapons();
            WarTakesWeaponsOffTheMarket();
            WarBuysForNinetyDays();
            PlayerStockIsLeftAlone();
            DataIsOrdered();
        }

        private static void PeaceKeepsOneYearOfFood()
        {
            WorldState world = MakeWorld();
            int food = _economy.Food;
            long keep = DailyFood() * _balance.MarketKeepSupplyDays;
            SetStock(world, food, keep + DailyFood() + 400 * Unit);

            NextDay(world);

            _check("stok tutma: barışta 1 yıllık gıdanın fazlası satılır", Offer(world, food) == 400 * Unit / _balance.MarketSellDivisor);
            SetStock(world, food, keep);
            world.OfferMilli[food] = 0;
            NextDay(world);
            _check("stok tutma: 1 yıllık gıdası olmayan satmaz", Offer(world, food) == 0);
        }

        private static void WarKeepsTwoYearsOfFood()
        {
            WorldState world = MakeWorld();
            int food = _economy.Food;
            long keep = DailyFood() * _balance.MarketWarKeepSupplyDays;
            WarCommands.TryDeclare(world, Neighbor, Ai);
            SetStock(world, food, keep);

            NextDay(world);

            _check("stok tutma: savaşta 2 yıllık gıdasını satmaz", Offer(world, food) == 0);
            SetStock(world, food, keep + DailyFood() + 400 * Unit);
            NextDay(world);
            _check("stok tutma: savaşta 2 yıllık gıdanın fazlası satılır", Offer(world, food) == 400 * Unit / _balance.MarketSellDivisor);
        }

        private static void OtherGoodsKeepNineMonths()
        {
            foreach (bool war in new[] { false, true })
            {
                WorldState world = MakeWorld();
                int medicine = _economy.ResourceIndex("medicine");
                world.Population[Ai] = 10 * EconomyDefinition.Million;
                if (war)
                {
                    WarCommands.TryDeclare(world, Neighbor, Ai);
                }

                SetStock(world, medicine, 100000000 * Unit);
                NextDay(world);

                long keep = world.DailyConsumed[medicine] * _balance.MarketKeepDays;
                long left = world.Stock[medicine] + Offer(world, medicine);
                _check("stok tutma: öbür ürünlerde 9 ay, " + (war ? "savaşta" : "barışta"), keep > 0 && Offer(world, medicine) == (left - keep) / _balance.MarketSellDivisor);
            }
        }

        private static void PeaceKeepsAmmunitionForTheArmy()
        {
            WorldState world = MakeWorld();
            int ammunition = _economy.Ammunition;
            long daily = world.CountryUnits[Ai].Sum(unit => _military.AmmoMilliOf(unit));
            SetStock(world, ammunition, daily * _balance.MarketKeepAmmoBattleDays);

            NextDay(world);
            _check("stok tutma: ordunun 60 günlük mühimmatı satılmaz", daily > 0 && Offer(world, ammunition) == 0);

            world.Stock[ammunition] += 400 * Unit;
            NextDay(world);
            _check("stok tutma: fazla mühimmat satılır", Offer(world, ammunition) == 400 * Unit / _balance.MarketSellDivisor);
        }

        private static void PeaceKeepsOneSpareSetOfWeapons()
        {
            WorldState world = MakeWorld();
            int rifle = _economy.ResourceIndex("rifle");
            int tank = _economy.ResourceIndex("tank");
            SetStock(world, rifle, Soldiers * Unit);
            SetStock(world, tank, (Tanks + 4) * Unit);

            NextDay(world);

            _check("stok tutma: orduyu bir kez donatacak tüfek satılmaz", Offer(world, rifle) == 0);
            _check("stok tutma: yedeğin fazlası tank satılır", Offer(world, tank) == 4 * Unit / _balance.MarketSellDivisor);
        }

        private static void WarTakesWeaponsOffTheMarket()
        {
            WorldState world = MakeWorld();
            int tank = _economy.ResourceIndex("tank");
            int ammunition = _economy.Ammunition;
            SetStock(world, tank, 500 * Unit);
            SetStock(world, ammunition, 1000000000 * Unit);
            NextDay(world);
            bool sold = Offer(world, tank) > 0 && Offer(world, ammunition) > 0;

            WarCommands.TryDeclare(world, Neighbor, Ai);
            NextDay(world);

            _check("stok tutma: savaş çıkınca silah teklifleri geri çekilir", sold && Offer(world, tank) == 0 && world.Stock[tank] == 500 * Unit);
            _check("stok tutma: savaş çıkınca mühimmat teklifi geri çekilir", Offer(world, ammunition) == 0 && world.Stock[ammunition] == 1000000000 * Unit);

            // Satıcısı kalmayan ürünün pazar toplamı da düşer.
            _check("stok tutma: geri çekilen mal pazar toplamından düşer", world.MarketOfferTotal[tank] == 0);
        }

        private static void WarBuysForNinetyDays()
        {
            // Savaşılan ülkeyle ticaret olmaz; satıcı üçüncü ülkedir.
            WorldState world = MakeWorld();
            int food = _economy.Food;
            const int seller = 2;
            world.CountryManualTrade[seller] = true;
            world.OfferMilli[seller * world.ResourceCount + food] = 100000000 * Unit;
            WarCommands.TryDeclare(world, Neighbor, Ai);
            SetStock(world, food, DailyFood());

            NextDay(world);

            _check("stok tutma: savaşta 90 günlük ihtiyaç alınır", world.InTransitMilli[food] == DailyFood() * _balance.MarketWarTargetDays);
        }

        private static void PlayerStockIsLeftAlone()
        {
            WorldState world = MakeWorld();
            int tank = _economy.ResourceIndex("tank");
            world.CountryManualTrade[Ai] = true;
            world.OfferMilli[tank] = 5 * Unit;
            WarCommands.TryDeclare(world, Ai, Neighbor);

            NextDay(world);

            _check("stok tutma: oyuncunun teklifi geri çekilmez", Offer(world, tank) == 5 * Unit);
        }

        private static void DataIsOrdered()
        {
            _check("stok tutma: savaşta daha çok tutulur", _balance.MarketWarKeepSupplyDays > _balance.MarketKeepSupplyDays && _balance.MarketWarTargetDays > _balance.MarketTargetDays);
            _check("stok tutma: alım hedefi satış sınırını aşmaz", _balance.MarketTargetDays < _balance.MarketKeepDays && _balance.MarketWarTargetDays < _balance.MarketKeepDays);
            _check("stok tutma: ordu yedeği veride", _balance.MarketKeepAmmoBattleDays > 0 && _balance.MarketKeepEquipmentSets > 0);
        }

        private static void NextDay(WorldState world)
        {
            for (int country = 0; country < world.CountryCount; country++)
            {
                EconomySimulator.AdvanceCountry(_economy, world, country, _military);
            }

            EconomySimulator.FinishDay(_economy, world, _military);
        }

        // Üç komşu ülke, birer şehir; yalnızca ilkinin tek birliği vardır. Sivil yoktur: gıdayı birlik yer.
        private static WorldState MakeWorld()
        {
            const int countries = 3;
            var world = new WorldState(countries, countries, 0, _economy.ResourceCount);
            for (int country = 0; country < countries; country++)
            {
                world.CountryCityStart[country + 1] = country + 1;
                world.CountryCities[country] = country;
                world.CityOwner[country] = country;
                world.Money[country] = 1000000000 * Unit;
                world.EnergyRatioPermille[country] = EconomyDefinition.Permille;
                world.RandomState[country] = 1;
                world.Satisfaction[country] = _balance.BaseSatisfactionPermille;
            }

            for (int resource = 0; resource < _economy.ResourceCount; resource++)
            {
                world.PriceMilli[resource] = _economy.BasePriceMilli[resource];
            }

            CountryDistances.SetFromCapitals(world, new double[countries], new double[] { 0, 10, 20 });
            CountryRoutes.SetLandNeighbors(world, Ai, Neighbor);
            CountryRoutes.SetLandNeighbors(world, Ai, 2);

            UnitTemplate template = _military.TemplateOf(new UnitTemplateData
            {
                Name = "Zırhlı",
                Type = "brigade",
                Icon = "infantry", Color = "#6F7A45",
                Parts = new System.Collections.Generic.List<UnitPartAmount>
                {
                    new UnitPartAmount { Key = "soldier", Amount = Soldiers },
                    new UnitPartAmount { Key = "tank", Amount = Tanks }
                }
            });
            world.CountryUnits[Ai].Add(new MilitaryUnit
            {
                Template = template,
                Number = 1,
                City = Ai,
                People = Soldiers,
                EndurancePerMillion = (int)EconomyDefinition.Million,
                Equipment = _military.EquipmentKeys.Select((key, i) => (int)_military.EquipmentOf(template.Counts, i)).ToArray()
            });
            return world;
        }

        private static long DailyFood()
        {
            return _military.FoodMilliOf(MakeWorld().CountryUnits[Ai][0]);
        }

        private static void SetStock(WorldState world, int resource, long milli)
        {
            world.Stock[Ai * world.ResourceCount + resource] = milli;
        }

        private static long Offer(WorldState world, int resource)
        {
            return world.OfferMilli[Ai * world.ResourceCount + resource];
        }
    }
}
