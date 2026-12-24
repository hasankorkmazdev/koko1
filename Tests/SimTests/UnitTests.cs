using System;
using System.Collections.Generic;
using System.Linq;
using GeoWar.Simulation;

namespace GeoWar.Tests
{
    // Birlik kurma ve ekipman tamamlama: docs/MILITARY.md 4 ve 6.
    public static class UnitTests
    {
        private const int Player = 0;
        private const int Other = 1;
        private const int Capital = 0;
        private const int SmallCity = 1;
        private const int ForeignCity = 2;
        private const int Garrison = 0;
        private const int Armored = 1;
        private const int Rifle = 0;
        private const int Kit = 1;
        private const int Tank = 2;
        private const long Unit = EconomyDefinition.MilliPerUnit;
        private const long CapitalPeople = 1000000;

        private static EconomyDefinition _economy;
        private static MilitaryDefinition _military;
        private static Action<string, bool> _check;

        public static void Run(Action<string, bool> check, EconomyDefinition economy, MilitaryDefinition data)
        {
            string[] equipment = { "rifle", "infantryKit", "tank", "artillery", "armoredVehicle", "supplyTruck" };
            check("kaynak bilgisi: silah, teçhizat ve araç birlik ekipmanıdır", equipment.All(key => ProductionReport.IsUnitEquipment(data, economy.ResourceIndex(key)))
                && !ProductionReport.IsUnitEquipment(data, economy.ResourceIndex("steel")));

            _check = check;
            _economy = economy;
            _military = SmallDefinition(economy);

            AiBuysTheArmyReserve(data);
            UnitsAreNumberedPerTemplate();
            SoldiersLeaveTheCity();
            BadOrdersAreRejected();
            EquipmentComesFromTheStock();
            OlderUnitIsFilledFirst();
            HalfProductStaysInTheStock();
            ScoresFollowTheEquipment();
            TrainingEndsInTime();
            UnitKeepsTheOldTemplate();
            UnitLeavesTheLostCity();
            DisbandReturnsPeopleAndEquipment();
            DisbandNeedsAStandingUnit();
            PlacesFollowTheUnits();
            ChecksumSeesTheUnit();
            FramesDoNotChangeTheResult(data);
            DataIsComplete(data);
        }

        private const string OtherColor = "#5F8FB0";

        private static void PlacesFollowTheUnits()
        {
            WorldState world = NewWorld();
            _check("birlik: birliksiz ülkenin haritada kutusu yoktur", UnitPlaces.Of(world, Player).Count == 0);

            UnitTemplate second = Template("Dağ", 1, 0);
            second.Icon = "beret";
            second.Color = OtherColor;
            UnitTemplateCommands.TryAdd(_military, world, Player, second);
            Raise(world, Armored, SmallCity, 1);
            Raise(world, Armored, Capital, 1);
            Raise(world, 2, Capital, 1);
            List<UnitPlace> places = UnitPlaces.Of(world, Player);
            _check("birlik: aynı şehirdekiler tek kutuda toplanır", places.Select(place => place.City).SequenceEqual(new[] { SmallCity, Capital })
                && places.Select(place => place.Count).SequenceEqual(new[] { 1, 2 }));
            _check("birlik: eşitlikte önce kurulanın simgesi görünür", places[1].Icon == "infantry");

            Raise(world, 2, Capital, 1);
            _check("birlik: kutuda sayısı en çok olan şemanın simgesi görünür", UnitPlaces.Of(world, Player)[1].Icon == "beret" && UnitPlaces.Of(world, Player)[1].Count == 3);
            _check("birlik: kutunun rengi de o şemanındır", UnitPlaces.Of(world, Player)[1].Color == OtherColor && UnitPlaces.Of(world, Player)[0].Color != OtherColor);
            _check("birlik: başka ülkenin birliği karışmaz", UnitPlaces.Of(world, Other).Count == 0);
        }

        // AI ordusunun yedeğini pazardan tamamlar; hazinesinde vergi payı kalmıyorsa almaz.
        private static void AiBuysTheArmyReserve(MilitaryDefinition data)
        {
            const int soldiers = 1000;
            int rifle = _economy.ResourceIndex("rifle");
            int ammo = _economy.Ammunition;
            WorldState world = ReserveWorld(data, soldiers);
            long rifles = soldiers * (long)EconomyDefinition.MilliPerUnit;
            long shots = data.AmmoMilliOf(world.CountryUnits[0][0]) * data.Battle.CarriedAmmoDays;
            EconomySimulator.FinishDay(_economy, world, data);
            _check("AI yedeği: orduyu baştan donatacak tüfeği alır", world.InTransitMilli[rifle] + world.Stock[rifle] == rifles);
            _check("AI yedeği: taşınan gün kadar mühimmat alır", shots > 0 && world.InTransitMilli[ammo] + world.Stock[ammo] == shots);

            EconomySimulator.FinishDay(_economy, world, data);
            _check("AI yedeği: dolunca almaz", world.InTransitMilli[rifle] + world.Stock[rifle] == rifles);

            WorldState poor = ReserveWorld(data, soldiers);
            poor.Money[0] = 1000 * EconomyDefinition.MilliPerUnit;
            poor.CountryTaxIncomeMilli[0] = poor.Money[0];
            EconomySimulator.FinishDay(_economy, poor, data);
            _check("AI yedeği: vergi payına dokunmaz", poor.InTransitMilli[rifle] + poor.Stock[rifle] == 0);

            WorldState empty = ReserveWorld(data, soldiers);
            Array.Clear(empty.OfferMilli, 0, empty.OfferMilli.Length);
            EconomySimulator.FinishDay(_economy, empty, data);
            _check("AI yedeği: bulunamayan yedek fabrika kurdurmaz", empty.MarketUnmetMilli[rifle] == 0 && empty.MarketUnmetMilli[ammo] == 0);
        }

        // İkinci ülke askeri ürün satar; ilk ülkenin tek tugayı vardır, yedeği yoktur.
        private static WorldState ReserveWorld(MilitaryDefinition data, int soldiers)
        {
            WorldState world = WorldGenerator.Create(_economy, new WorldGeneratorSettings { CountryCount = 2, CityCount = 2, FacilitiesPerCity = 0 });
            world.CountryManualTrade[1] = true;
            Array.Clear(world.Stock, 0, world.Stock.Length);
            var template = new UnitTemplateData { Name = "Piyade", Type = "brigade", Icon = "infantry", Color = "#6F7A45", Parts = new List<UnitPartAmount> { new UnitPartAmount { Key = "soldier", Amount = soldiers } } };
            UnitTemplateCommands.AddStarting(data, world, 0, new List<UnitTemplateData> { template });
            UnitCommands.AddReady(data, world, 0, 0, 0);
            world.OfferMilli[world.ResourceCount + _economy.ResourceIndex("rifle")] = 1000000 * EconomyDefinition.MilliPerUnit;
            world.OfferMilli[world.ResourceCount + _economy.Ammunition] = 1000000000000L;
            return world;
        }

        private static void UnitsAreNumberedPerTemplate()
        {
            WorldState world = NewWorld();
            UnitTemplateCommands.TryAdd(_military, world, Player, Template("Dağ", 100, 0));
            _check("birlik: kurulur", Raise(world, Armored, Capital, 2) && world.CountryUnits[Player].Count == 2);
            Raise(world, 2, Capital, 1);
            Raise(world, Armored, SmallCity, 1);
            _check("birlik: numara her şemada 1'den başlar", world.CountryUnits[Player].Select(unit => unit.Number).SequenceEqual(new[] { 1, 2, 1, 3 }));
            _check("birlik: istenen şehirde durur", world.CountryUnits[Player][3].City == SmallCity);
            _check("birlik: şemaya göre sayılır", UnitCommands.CountOf(world, Player, Armored) == 3 && UnitCommands.CountOf(world, Player, 2) == 1 && UnitCommands.CountOf(world, Player, Garrison) == 0);
            _check("birlik: başka ülkede kurulmaz", world.CountryUnits[Other].Count == 0);
        }

        private static void SoldiersLeaveTheCity()
        {
            WorldState world = NewWorld();
            long country = world.CountryPopulation[Player];
            Raise(world, Armored, Capital, 3);
            _check("birlik: askerler şehrin nüfusundan düşer", world.Population[Capital] == CapitalPeople - 300);
            _check("birlik: ülke nüfusu da azalır", world.CountryPopulation[Player] == country - 300);
        }

        private static void BadOrdersAreRejected()
        {
            WorldState world = NewWorld();
            ulong before = world.Checksum();
            _check("birlik: garnizon şemasından kurulmaz", Check(world, Garrison, Capital, 1) == UnitBlock.NoTemplate);
            _check("birlik: olmayan şemadan kurulmaz", Check(world, 2, Capital, 1) == UnitBlock.NoTemplate && Check(world, -1, Capital, 1) == UnitBlock.NoTemplate);
            _check("birlik: sayı sınırı var", Check(world, Armored, Capital, 0) == UnitBlock.NoTemplate && Check(world, Armored, Capital, 6) == UnitBlock.NoTemplate);
            _check("birlik: yabancı şehirde kurulmaz", Check(world, Armored, ForeignCity, 1) == UnitBlock.NotOwnCity && Check(world, Armored, -1, 1) == UnitBlock.NotOwnCity);
            _check("birlik: nüfusu yetmeyen şehirde kurulmaz", Check(world, Armored, SmallCity, 2) == UnitBlock.NoPeople && Check(world, Armored, SmallCity, 1) == UnitBlock.None);

            _check("birlik: reddedilen emir bir şey değiştirmez", !Raise(world, Armored, SmallCity, 2) && !Raise(world, Garrison, Capital, 1) && world.Checksum() == before);
            world.CityRebellionDays[Capital] = 5;
            _check("birlik: isyandaki şehirde kurulmaz", Check(world, Armored, Capital, 1) == UnitBlock.CityInRebellion);
        }

        private static void EquipmentComesFromTheStock()
        {
            WorldState world = NewWorld();
            SetStock(world, "rifle", 60 * Unit);
            SetStock(world, "tank", 25 * Unit);
            Raise(world, Armored, Capital, 1);
            MilitaryUnit unit = world.CountryUnits[Player][0];
            _check("birlik: stokta olan kadar ekipman alır", unit.Equipment.SequenceEqual(new[] { 60, 0, 10 }));
            _check("birlik: aldığı stoktan düşer", Stock(world, "rifle") == 0 && Stock(world, "tank") == 15 * Unit);

            SetStock(world, "rifle", 100 * Unit);
            SetStock(world, "infantryKit", 30 * Unit);
            UnitCommands.AdvanceDay(_military, world);
            _check("birlik: eksiği stok geldikçe tamamlanır", unit.Equipment.SequenceEqual(new[] { 100, 30, 10 }));
            _check("birlik: gerekenden fazlasını almaz", Stock(world, "rifle") == 60 * Unit && Stock(world, "tank") == 15 * Unit);
        }

        private static void OlderUnitIsFilledFirst()
        {
            WorldState world = NewWorld();
            Raise(world, Armored, Capital, 2);
            SetStock(world, "tank", 13 * Unit);
            UnitCommands.AdvanceDay(_military, world);
            _check("birlik: önce kurulan önce tamamlanır", world.CountryUnits[Player][0].Equipment[Tank] == 10 && world.CountryUnits[Player][1].Equipment[Tank] == 3);
        }

        private static void HalfProductStaysInTheStock()
        {
            WorldState world = NewWorld();
            SetStock(world, "tank", 2 * Unit + 700);
            Raise(world, Armored, Capital, 1);
            _check("birlik: bitmemiş tank verilmez", world.CountryUnits[Player][0].Equipment[Tank] == 2 && Stock(world, "tank") == 700);
        }

        private static void ScoresFollowTheEquipment()
        {
            WorldState world = NewWorld();
            Raise(world, Armored, Capital, 1);
            MilitaryUnit unit = world.CountryUnits[Player][0];
            UnitStats full = _military.StatsOf(unit.Template.Counts);
            _check("birlik: ekipmansız birliğin gücü yoktur", _military.StatsOf(unit).AttackMilli == 0 && _military.FillPermille(unit) == 0);

            unit.Equipment = new[] { 100, 0, 8 };
            UnitStats part = _military.StatsOf(unit);
            _check("birlik: 10 tankın 8'i varsa katkısı %80'dir", part.AttackMilli == 10 * 1000 * 8 / 10 + 100 * 20 / 2);
            _check("birlik: teçhizatı olmayan asker yarım sayılır", part.DefenseMilli == 10 * 500 * 8 / 10 + 100 * 40 / 2 && part.EnduranceMilli == 10 * 600 * 8 / 10 + 100 * 50 / 2);
            _check("birlik: hız ekipmana bakmaz", part.SpeedKmPerDay == full.SpeedKmPerDay);
            _check("birlik: doluluk ürünlerin ortalamasıdır", _military.FillPermille(unit) == 600);

            unit.Equipment = new[] { 100, 100, 10 };
            UnitStats ready = _military.StatsOf(unit);
            _check("birlik: eksiksiz birlik şemanın skorunu verir", ready.AttackMilli == full.AttackMilli && ready.DefenseMilli == full.DefenseMilli
                && ready.EnduranceMilli == full.EnduranceMilli && _military.FillPermille(unit) == 1000);
        }

        private static void TrainingEndsInTime()
        {
            WorldState world = NewWorld();
            Raise(world, Armored, Capital, 1);
            MilitaryUnit unit = world.CountryUnits[Player][0];
            _check("birlik: eğitimle başlar", unit.TrainingDays == 3);
            UnitCommands.AdvanceDay(_military, world);
            UnitCommands.AdvanceDay(_military, world);
            _check("birlik: eğitim gün gün sürer", unit.TrainingDays == 1);
            UnitCommands.AdvanceDay(_military, world);
            UnitCommands.AdvanceDay(_military, world);
            _check("birlik: eğitim biter ve eksiye düşmez", unit.TrainingDays == 0);
        }

        private static void UnitKeepsTheOldTemplate()
        {
            WorldState world = NewWorld();
            Raise(world, Armored, Capital, 1);
            UnitTemplate draft = world.CountryTemplates[Player][Armored].Copy();
            draft.Name = "Komando";
            draft.Counts[0] = 500;
            draft.LastNumber = 0;
            draft.Icon = "beret";
            draft.Color = OtherColor;
            UnitTemplateCommands.TryReplace(_military, world, Player, Armored, draft);
            MilitaryUnit old = world.CountryUnits[Player][0];
            _check("birlik: şema değişince kurulu birlik değişmez", old.Template.Name == "Zırhlı" && old.Template.Counts[0] == 100);
            _check("birlik: şemanın yeni simgesi ve rengi kurulu birlikte de görünür", old.Template.Icon == "beret" && old.Template.Color == OtherColor);

            Raise(world, Armored, Capital, 1);
            MilitaryUnit fresh = world.CountryUnits[Player][1];
            _check("birlik: yenisi yeni şemayla ve sıradaki numarayla kurulur", fresh.Template.Name == "Komando" && fresh.Number == 2);
            _check("birlik: ikisi de aynı şemaya sayılır", UnitCommands.CountOf(world, Player, Armored) == 2);

            UnitTemplate copied = Template("Dağ", 100, 0);
            copied.LastNumber = 7;
            UnitTemplateCommands.TryAdd(_military, world, Player, copied);
            _check("birlik: yeni şemanın numarası baştan başlar", world.CountryTemplates[Player][2].LastNumber == 0);
        }

        private static void UnitLeavesTheLostCity()
        {
            WorldState world = NewWorld();
            Raise(world, Armored, SmallCity, 1);
            world.CityOwner[SmallCity] = Other;
            UnitCommands.AdvanceDay(_military, world);
            _check("birlik: şehri elden çıkınca başkente çekilir", world.CountryUnits[Player][0].City == Capital);

            world.CityOwner[Capital] = Other;
            world.CountryCapital[Player] = WorldState.NoCity;
            UnitCommands.AdvanceDay(_military, world);
            _check("birlik: şehirsiz ülkede hata çıkmaz", world.CountryUnits[Player][0].City == Capital);
        }

        private static void DisbandReturnsPeopleAndEquipment()
        {
            WorldState world = NewWorld();
            long people = world.CountryPopulation[Player];
            SetStock(world, "rifle", 100 * Unit);
            SetStock(world, "infantryKit", 5 * Unit);
            SetStock(world, "tank", 10 * Unit);
            Raise(world, Armored, Capital, 1);
            Raise(world, Armored, Capital, 1);
            MilitaryUnit unit = world.CountryUnits[Player][0];
            _check("terhis: eğitimdeki birlik de dağıtılır", unit.TrainingDays > 0 && UnitCommands.TryDisband(_military, world, Player, unit));
            _check("terhis: askerlerin tamamı nüfusa döner", world.Population[Capital] == CapitalPeople - 100 && world.CountryPopulation[Player] == people - 100);
            _check("terhis: ekipmanın %70'i stoğa döner", Stock(world, "rifle") == 70 * Unit && Stock(world, "tank") == 7 * Unit);
            _check("terhis: küsurat kaybolmaz", Stock(world, "infantryKit") == 3500);
            _check("terhis: yalnızca o birlik gider", world.CountryUnits[Player].Count == 1 && world.CountryUnits[Player][0].Number == 2);
            _check("terhis: aynı birlik ikinci kez dağıtılmaz", !UnitCommands.TryDisband(_military, world, Player, unit) && world.Population[Capital] == CapitalPeople - 100);

            MilitaryUnit worn = world.CountryUnits[Player][0];
            worn.People = 40;
            UnitCommands.TryDisband(_military, world, Player, worn);
            _check("terhis: savaşta ölen asker dönmez", world.Population[Capital] == CapitalPeople - 60);
        }

        private static void DisbandNeedsAStandingUnit()
        {
            WorldState world = NewWorld();
            Raise(world, Armored, Capital, 1);
            MilitaryUnit unit = world.CountryUnits[Player][0];
            _check("terhis: başka ülkenin birliği dağıtılmaz", UnitCommands.CheckDisband(world, Other, unit) == DisbandBlock.NoUnit);

            unit.March = new UnitMarch();
            _check("terhis: yoldaki birlik dağıtılmaz", UnitCommands.CheckDisband(world, Player, unit) == DisbandBlock.Marching);
            unit.March = null;
            unit.Battle = new CityBattle();
            _check("terhis: savaşan birlik dağıtılmaz", UnitCommands.CheckDisband(world, Player, unit) == DisbandBlock.Fighting);
            unit.Battle = null;
            unit.City = ForeignCity;
            _check("terhis: yabancı şehirdeki birlik dağıtılmaz", UnitCommands.CheckDisband(world, Player, unit) == DisbandBlock.NotOwnCity
                && !UnitCommands.TryDisband(_military, world, Player, unit) && world.CountryUnits[Player].Count == 1);
        }

        private static void ChecksumSeesTheUnit()
        {
            WorldState world = NewWorld();
            Raise(world, Armored, Capital, 1);
            ulong before = world.Checksum();
            world.CountryUnits[Player][0].Equipment[Rifle]++;
            ulong changed = world.Checksum();
            world.CountryUnits[Player][0].City = SmallCity;
            _check("birlik: durum özetine girer", changed != before && world.Checksum() != changed);
        }

        // Aynı oyun, günler tek karede biterse de karelere bölünürse de aynı sonucu verir.
        private static void FramesDoNotChangeTheResult(MilitaryDefinition data)
        {
            const int days = 12;
            WorldState whole = PlayedWorld(data);
            WorldState split = PlayedWorld(data);
            new SimulationClock(1f, data) { Speed = 1 }.Advance(_economy, whole, days);
            var clock = new SimulationClock(1f, data) { Speed = 1 };
            for (int step = 0; step < days * 2; step++)
            {
                clock.Advance(_economy, split, 0.5f);
            }

            MilitaryUnit unit = whole.CountryUnits[Player][0];
            _check("birlik: oyun saati eğitimi bitirir", whole.Day == days && unit.TrainingDays == 0);
            _check("birlik: oyun saati ekipmanı tamamlar", unit.Equipment[0] > 0 && unit.Equipment[0] == data.EquipmentOf(unit.Template.Counts, 0));
            _check("birlik: karelere bölmek sonucu değiştirmez", split.Day == days && split.Checksum() == whole.Checksum());
        }

        private static WorldState PlayedWorld(MilitaryDefinition data)
        {
            WorldState world = WorldGenerator.Create(_economy, new WorldGeneratorSettings { CountryCount = 4, CityCount = 12, FacilitiesPerCity = 1, Seed = 5 });
            UnitTemplate template = data.NewTemplate();
            template.Name = "Dağ";
            UnitTemplateCommands.TryAdd(data, world, Player, template);
            UnitCommands.TryRaise(data, world, Player, 0, world.CountryCities[0], 2);
            SetStock(world, "rifle", 1500 * Unit);
            return world;
        }

        private static void DataIsComplete(MilitaryDefinition data)
        {
            _check("askeri veri: terhiste ekipmanın %70'i döner", data.DisbandEquipmentPermille == 700);
            _check("askeri veri: eğitim süresi ve sayı sınırı var", data.TrainingDays > 0 && data.MaxUnitsPerOrder > 0);
            _check("askeri veri: yalnızca asker nüfustan düşer", data.Parts.Single(part => part.People > 0).Key == "soldier");
            _check("askeri veri: ekipman ekonomi kaynağıdır", data.EquipmentKeys.Select((key, i) => _economy.ResourceKeys[data.EquipmentResources[i]] == key).All(same => same));
        }

        private static bool Raise(WorldState world, int template, int city, int count)
        {
            return UnitCommands.TryRaise(_military, world, Player, template, city, count);
        }

        private static UnitBlock Check(WorldState world, int template, int city, int count)
        {
            return UnitCommands.CheckRaise(_military, world, Player, template, city, count);
        }

        private static void SetStock(WorldState world, string key, long milli)
        {
            world.Stock[Player * world.ResourceCount + _economy.ResourceIndex(key)] = milli;
        }

        private static long Stock(WorldState world, string key)
        {
            return world.Stock[Player * world.ResourceCount + _economy.ResourceIndex(key)];
        }

        private static UnitTemplate Template(string name, int soldiers, int tanks)
        {
            return new UnitTemplate { Name = name, Type = 0, Icon = "infantry", Color = "#6F7A45", Counts = new[] { soldiers, tanks } };
        }

        // Oyuncunun iki şehri var; küçük şehrin nüfusu yalnızca bir birliğe yeter. Üçüncü şehir yabancıdır.
        private static WorldState NewWorld()
        {
            var world = new WorldState(2, 3, 3, _economy.ResourceCount);
            world.CityOwner[ForeignCity] = Other;
            world.Population[Capital] = CapitalPeople;
            world.Population[SmallCity] = 150;
            world.Population[ForeignCity] = CapitalPeople;
            world.CountryPopulation[Player] = CapitalPeople + 150;
            world.CountryCapital[Player] = Capital;
            world.CountryCapital[Other] = ForeignCity;
            CityOwnership.RebuildCountryLists(world);
            UnitTemplateCommands.AddStarting(_military, world, Player, new List<UnitTemplateData>
            {
                new UnitTemplateData { Name = "Garnizon", Type = "brigade", Icon = "garrison", Color = "#6F7A45", IsGarrison = true, Parts = new List<UnitPartAmount> { new UnitPartAmount { Key = "soldier", Amount = 300 } } }
            });
            UnitTemplateCommands.TryAdd(_military, world, Player, Template("Zırhlı", 100, 10));
            return world;
        }

        private static List<UnitPartAmount> Items(params string[] keys)
        {
            return keys.Select(key => new UnitPartAmount { Key = key, Amount = 1 }).ToList();
        }

        internal static BattleData SmallBattle()
        {
            return new BattleData
            {
                DailyDamagePermille = 100,
                DefeatLossPermille = 150,
                RetreatLossPermille = 200,
                EquipmentWearPermille = 100,
                DefeatCapturePermille = 50,
                RetreatCapturePermille = 100,
                CarriedAmmoDays = 10,
                RestPermillePerDay = 100,
                PopulationLossPerMillionPerDay = 2000,
                Bonuses = new List<BattleBonusData>
                {
                    new BattleBonusData { Key = "defender", DefensePermille = 25 },
                    new BattleBonusData { Key = "core", DefensePermille = 25 }
                }
            };
        }

        internal static MilitaryDefinition SmallDefinition(EconomyDefinition economy)
        {
            return new MilitaryDefinition(new MilitaryData
            {
                UnitTypes = new List<string> { "brigade" },
                MaxNameLength = 10,
                IdleFuelPermille = 250,
                TrainingDays = 3,
                MaxUnitsPerOrder = 5,
                DisbandEquipmentPermille = 700,
                Battle = SmallBattle(),
                Parts = new List<UnitPartData>
                {
                    new UnitPartData { Key = "soldier", AttackMilli = 20, DefenseMilli = 40, EnduranceMilli = 50, SpeedKmPerDay = 30, FoodCivilians = 10, AmmoMilli = 5, Step = 100, Max = 1000, People = 1, Equipment = Items("rifle", "infantryKit") },
                    new UnitPartData { Key = "tank", AttackMilli = 1000, DefenseMilli = 500, EnduranceMilli = 600, SpeedKmPerDay = 60, FuelMilli = 400, AmmoMilli = 300, Step = 5, Max = 20, Equipment = Items("tank") }
                }
            }, economy);
        }
    }
}
