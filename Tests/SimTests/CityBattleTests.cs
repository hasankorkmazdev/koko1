using System;
using System.Collections.Generic;
using System.Linq;
using GeoWar.Simulation;

namespace GeoWar.Tests
{
    // Düşman şehrine giriş ve şehir savaşı: docs/WAR.md 3-9.
    public static class CityBattleTests
    {
        private const int Player = 0;
        private const int Enemy = 1;

        // Oyuncunun iki, düşmanın üç şehri var. Cephe yalnızca Hedef'e komşudur; Hedef'in arkasında Yakın (40 km) ve Uzak (50 km) durur.
        private const int Home = 0;
        private const int Front = 1;
        private const int Target = 2;
        private const int Far = 3;
        private const int Near = 4;

        private const int Soldiers = 1000;
        private const int GarrisonSoldiers = 300;
        private const int Rifle = 0;
        private const int FullEndurance = (int)EconomyDefinition.Million;
        private const long CityPeople = 1000000;
        private const long Unit = EconomyDefinition.MilliPerUnit;

        private static EconomyDefinition _economy;
        private static MilitaryDefinition _military;
        private static Action<string, bool> _check;

        public static void Run(Action<string, bool> check, EconomyDefinition economy, MilitaryDefinition data)
        {
            _check = check;
            _economy = economy;
            _military = UnitTests.SmallDefinition(economy);

            EnemyCityIsEnteredOnlyAtWar();
            NeighborsAttackAtOnce();
            DistantUnitsAttackFromTheBorder();
            MarchFollowsTheOwnerOfTheTarget();
            FightingUnitsStayBehind();
            EqualForcesFavorTheDefender();
            StrongerAttackerTakesTheCity();
            SurroundedUnitDissolves();
            TakingMostOfThePeopleFellsTheCountry();
            RetreatCostsMoreButKeepsEndurance();
            BonusesAddToTheDefense();
            GarrisonFightsAndRecovers();
            SupplyDecidesTheStrength();
            ReinforcementsJoinTheSameBattle();
            UnitsRestInTheirOwnCity();
            LostSoldiersDoNotEatOrFight();
            EnemyUnitsAreSeenNextToTheBorder();
            LeadIsTheOnlyThingTold();
            BeatenUnitsLeaveLoot();
            SmallCountsLeaveLootToo();
            RetreatLeavesMoreLoot();
            AmmunitionIsTakenFromTheStock();
            CityTakesItsShareOfTheStock();
            DefeatedUnitsAreCounted();
            RebellionCanEndTheBattle();
            RebelCityCanBeTaken();
            BattleEntersChecksum();
            FramesDoNotChangeTheBattle(data);
            DataIsComplete(data);
        }

        private static void EnemyCityIsEnteredOnlyAtWar()
        {
            WorldState world = NewWorld(false);
            List<MilitaryUnit> units = Add(world, Player, Front, 1);
            _check("şehir savaşı: barıştaki ülkeye girilmez", Block(world, units, Target) == MarchBlock.NoEntry);

            WarCommands.TryDeclare(world, Player, Enemy);
            MarchPlan plan = UnitMarchCommands.Plan(_military, world, Player, units, Target);
            _check("şehir savaşı: komşu düşman şehrine yürümeden saldırılır", plan.Block == MarchBlock.None && plan.IsAttack && plan.Km == 0 && plan.Days == 0
                && plan.Route.SequenceEqual(new[] { Front, Target }));
            _check("şehir savaşı: şehir atlanmaz", Block(world, units, Near) == MarchBlock.NoRoad);

            List<MilitaryUnit> far = Add(world, Player, Home, 1);
            MarchPlan walk = UnitMarchCommands.Plan(_military, world, Player, far, Target);
            _check("şehir savaşı: içerideki birlik sınırdaki şehre kadar yürür", walk.IsAttack && walk.Km == 100 && walk.Days == 4 && walk.Route.SequenceEqual(new[] { Home, Front, Target }));
            _check("şehir savaşı: kendi şehrine giden yol saldırı değildir", !UnitMarchCommands.Plan(_military, world, Player, far, Front).IsAttack);
        }

        private static void NeighborsAttackAtOnce()
        {
            WorldState world = NewWorld();
            List<MilitaryUnit> defenders = Add(world, Enemy, Target, 2);
            defenders[1].TrainingDays = 5;
            List<MilitaryUnit> attackers = Add(world, Player, Front, 2);
            Start(world, attackers, Target);
            CityBattle battle = CityBattles.At(world, Target);
            _check("şehir savaşı: komşu şehre emir verilince hemen başlar", battle != null && battle.Days == 0 && battle.Attacker == Player && battle.Defender == Enemy && battle.Attackers.Count == 2);
            _check("şehir savaşı: saldıran kendi şehrinde kalır", attackers.All(unit => unit.Battle == battle && unit.March == null && unit.City == Front) && world.CountryMarches[Player].Count == 0);
            _check("şehir savaşı: eğitimi bitmemiş birlik savunmaz", battle.Defenders.Single().Unit == defenders[0] && defenders[1].Battle == null);
            _check("şehir savaşı: savaşan birlik şehrinin kutusunda görünür", UnitPlaces.Of(world, Player).Single().City == Front && UnitPlaces.Of(world, Player)[0].Count == 2);
            _check("şehir savaşı: savaşan birliğe yürüyüş emri verilmez", Block(world, attackers, Home) == MarchBlock.InBattle);

            long people = world.Population[Target];
            Day(world);
            _check("şehir savaşı: her gün hesaplanır", battle.Days == 1 && attackers[0].EndurancePerMillion < FullEndurance && defenders[0].EndurancePerMillion < FullEndurance);
            _check("şehir savaşı: şehrin nüfusu azalır", world.Population[Target] == people - people * 2000 / EconomyDefinition.Million);
        }

        private static void DistantUnitsAttackFromTheBorder()
        {
            WorldState world = NewWorld();
            MilitaryUnit unit = Add(world, Player, Home, 1)[0];
            Start(world, new List<MilitaryUnit> { unit }, Target);
            Days(world, 3);
            _check("şehir savaşı: sınırdaki şehre varmadan başlamaz", world.Battles.Count == 0 && unit.March.LegKm == 90 && UnitMarchCommands.DaysLeft(world, Player, unit.March) == 1);

            Day(world);
            _check("şehir savaşı: sınırdaki şehre varınca başlar", CityBattles.At(world, Target) != null && unit.Battle != null && unit.March == null && unit.City == Front);
        }

        private static void MarchFollowsTheOwnerOfTheTarget()
        {
            WorldState world = NewWorld();
            MilitaryUnit unit = Add(world, Player, Home, 1)[0];
            Start(world, new List<MilitaryUnit> { unit }, Target);
            Day(world);
            world.CityOwner[Target] = Player;
            CityOwnership.RebuildCountryLists(world);
            Days(world, 4);
            _check("şehir savaşı: yoldayken alınan hedefe girilir", world.Battles.Count == 0 && unit.March == null && unit.City == Target);

            world = NewWorld();
            world.CityOwner[Target] = Player;
            CityOwnership.RebuildCountryLists(world);
            unit = Add(world, Player, Front, 1)[0];
            Start(world, new List<MilitaryUnit> { unit }, Target);
            world.CityOwner[Target] = Enemy;
            CityOwnership.RebuildCountryLists(world);
            Day(world);
            _check("şehir savaşı: yoldayken düşmana geçen hedefe saldırılır", unit.Battle != null && unit.City == Front);
        }

        private static void FightingUnitsStayBehind()
        {
            WorldState world = NewWorld();
            Add(world, Enemy, Target, 1);
            MilitaryUnit fighting = Begin(world, 1).Attackers[0].Unit;
            MilitaryUnit idle = Add(world, Player, Front, 1)[0];
            MarchPlan plan = UnitMarchCommands.Plan(_military, world, Player, new List<MilitaryUnit> { fighting, idle }, Home);
            _check("şehir savaşı: birlikte seçilenlerden savaşan kalır, diğeri gider", plan.Block == MarchBlock.None && plan.Units.Single() == idle && plan.InBattle == 1);
        }

        private static void EqualForcesFavorTheDefender()
        {
            WorldState world = NewWorld();
            MilitaryUnit defender = Add(world, Enemy, Target, 1)[0];
            MilitaryUnit attacker = Add(world, Player, Front, 1)[0];
            int days = FightToTheEnd(world, attacker);

            _check("şehir savaşı: eşit güçte savunan kazanır", world.CityOwner[Target] == Enemy && days >= 12 && days <= 13);
            _check("şehir savaşı: yenilen saldırdığı şehirde kalır", attacker.City == Front && attacker.Battle == null && attacker.EndurancePerMillion == 0);
            _check("şehir savaşı: yenilen %15 kaybeder", attacker.People == Soldiers * 85 / 100 && attacker.Equipment[Rifle] == Soldiers * 85 / 100);

            // Kayıp, giden dayanıklılıkla orantılıdır.
            long expected = Soldiers - Soldiers * 15L * (FullEndurance - defender.EndurancePerMillion) / 100 / FullEndurance;
            _check("şehir savaşı: kazanan yıprandığı kadar kaybeder", defender.People < Soldiers && Math.Abs(defender.People - expected) <= 1);
            _check("şehir savaşı: kazanan serbest kalır", defender.Battle == null && defender.City == Target && world.Battles.Count == 0);

            BattleNews news = world.BattleNews.Single();
            _check("şehir savaşı: sonuç yalnızca oyuncuya yazılır", news.Country == Player && news.City == Target && news.Outcome == BattleOutcome.AttackFailed
                && news.LostPeople == Soldiers * 15 / 100 && news.LostEquipment[Rifle] == Soldiers * 15 / 100);
        }

        private static void StrongerAttackerTakesTheCity()
        {
            WorldState world = NewWorld();
            world.CountryCapital[Enemy] = Target;
            world.CityNextTaxPercent[Target] = 40;
            MilitaryUnit defender = Add(world, Enemy, Target, 1)[0];
            MilitaryUnit recruit = Add(world, Enemy, Target, 1)[0];
            recruit.TrainingDays = 60;
            List<MilitaryUnit> attackers = Add(world, Player, Front, 3);
            int version = world.OwnersVersion;
            int days = FightToTheEnd(world, attackers);

            _check("şehir savaşı: üç tugay bir tugayı yener", world.CityOwner[Target] == Player && days >= 8 && days <= 9);
            _check("şehir savaşı: kazanan şehirde kalır", attackers.All(unit => unit.City == Target && unit.Battle == null && unit.People < Soldiers && unit.People > Soldiers * 85 / 100));
            _check("şehir savaşı: savunan en yakın şehrine çekilir", defender.City == Near && defender.Battle == null && defender.People == Soldiers * 85 / 100);
            _check("şehir savaşı: savaşmayan birlik kayıpsız çekilir", recruit.City == Near && recruit.People == Soldiers);
            _check("şehir savaşı: ülke listeleri ve başkent yenilenir", world.OwnersVersion == version + 1 && world.CountryCapital[Enemy] != Target
                && CountryReport.CityCount(world, Player) == 3 && CountryReport.CityCount(world, Enemy) == 2);
            _check("şehir savaşı: alınan şehrin memnuniyeti düşer, üretimi bir süre durur",
                world.Satisfaction[Target] == _economy.Balance.HandoverSatisfactionPermille && world.CityStopDays[Target] == _economy.Balance.HandoverStopDays);
            _check("şehir savaşı: şehrin halkı yeni sahibine geçer", world.CountryPopulation[Player] == 2 * CityPeople + world.Population[Target]);
            _check("şehir savaşı: kazanana haber gider", world.BattleNews.Single().Outcome == BattleOutcome.CityTaken);
            _check("şehir savaşı: alınan şehirden sonrakine gidilir", Block(world, attackers, Near) == MarchBlock.None);
        }

        private static void SurroundedUnitDissolves()
        {
            WorldState world = NewWorld();
            world.CityOwner[Near] = Player;
            world.CityOwner[Far] = Player;
            CityOwnership.RebuildCountryLists(world);
            Add(world, Enemy, Target, 1);
            FightToTheEnd(world, Add(world, Player, Front, 3));
            _check("şehir savaşı: gidecek şehri kalmayan birlik dağılır", world.CityOwner[Target] == Player && world.CountryUnits[Enemy].Count == 0);
        }

        private static void TakingMostOfThePeopleFellsTheCountry()
        {
            WorldState world = NewWorld();
            foreach (int city in new[] { Target, Near, Far })
            {
                world.HomeCities[Enemy * world.CityCount + city] = true;
            }

            world.Population[Target] = 18 * CityPeople;
            world.CountryPopulation[Enemy] = 20 * CityPeople;
            Add(world, Enemy, Target, 1);
            Add(world, Enemy, Far, 1);
            List<MilitaryUnit> attackers = Add(world, Player, Front, 3);
            FightToTheEnd(world, attackers);
            _check("şehir savaşı: halkın %85'ini alan ülkenin tamamını alır", CountryReport.CityCount(world, Player) == 5 && world.CountryUnits[Enemy].Count == 0);
            _check("şehir savaşı: düşen ülkeyle savaş biter", !WarCommands.IsAtWar(world, Player) && world.FallNews.Single().Cities == 2 && attackers.All(unit => unit.City == Target));
        }

        private static void RetreatCostsMoreButKeepsEndurance()
        {
            WorldState world = NewWorld();
            MilitaryUnit defender = Add(world, Enemy, Target, 1)[0];
            MilitaryUnit attacker = Add(world, Player, Front, 1)[0];
            _check("geri çek: savaş yoksa çekilinmez", !CityBattles.TryRetreat(_military, world, Player, Target));
            Start(world, new List<MilitaryUnit> { attacker }, Target);
            Days(world, 4);

            int endurance = attacker.EndurancePerMillion;
            _check("geri çek: düşmanın yerine çekilinmez", endurance > 0 && !CityBattles.TryRetreat(_military, world, 2, Target));
            _check("geri çek: emir verilir", CityBattles.TryRetreat(_military, world, Player, Target));
            _check("geri çek: toplam %20 kaybedilir", attacker.People == Soldiers * 80 / 100 && attacker.Equipment[Rifle] == Soldiers * 80 / 100);
            _check("geri çek: kalan dayanıklılık korunur", attacker.EndurancePerMillion == endurance && attacker.City == Front && attacker.Battle == null);
            _check("geri çek: saldıran çekilince savaş biter", world.Battles.Count == 0 && defender.Battle == null && world.CityOwner[Target] == Enemy);
            _check("geri çek: haber yazılır", world.BattleNews.Single().Outcome == BattleOutcome.Retreated && world.BattleNews[0].LostPeople == Soldiers * 20 / 100);

            Start(world, new List<MilitaryUnit> { attacker }, Target);
            _check("geri çek: birlik hemen yeniden saldırabilir", attacker.Battle != null);

            _check("geri çek: savunan da çekilir, garnizon sürdürür", CityBattles.TryRetreat(_military, world, Enemy, Target)
                && defender.City == Near && CityBattles.At(world, Target).Defenders.Count == 0);
        }

        private static void BonusesAddToTheDefense()
        {
            WorldState world = NewWorld();
            Add(world, Enemy, Target, 1);
            CityBattle battle = Begin(world, 1);
            long plain = Soldiers * 40;
            _check("bonus: savunan %2,5 alır", CityBattles.DefenseScore(_military, world, battle) == plain * 1025 / 1000);
            world.CoreCities[Enemy * world.CityCount + Target] = true;
            _check("bonus: çekirdek toprakta %2,5 daha alır", CityBattles.DefenseScore(_military, world, battle) == plain * 1050 / 1000);
            world.CoreCities[Player * world.CityCount + Target] = true;
            _check("bonus: saldırana savunma bonusu işlemez", CityBattles.AttackScore(_military, world, battle) == Soldiers * 20);
            _check("bonus: bilinmeyen bonus hatadır", Fails(() => BattleBonuses.KindOf("moon")));
        }

        private static void GarrisonFightsAndRecovers()
        {
            WorldState world = NewWorld();
            AddGarrison(world);
            CityBattle battle = Begin(world, 1);
            _check("garnizon: birliksiz şehri de savunur", battle.Defenders.Count == 0 && CityBattles.DefenseScore(_military, world, battle) == GarrisonSoldiers * 40 * 1025 / 1000);

            Day(world);
            int left = world.CityGarrisonPerMillion[Target];
            _check("garnizon: savaştıkça erir", left < FullEndurance && left > 0 && CityBattles.DefenseScore(_military, world, battle) < GarrisonSoldiers * 40);
            _check("garnizon: savaşta dolmaz, başka şehirde eksilmez", world.CityGarrisonPerMillion[Near] == FullEndurance);

            CityBattles.TryRetreat(_military, world, Player, Target);
            Day(world);
            _check("garnizon: savaş bitince her gün %10 dolar", world.CityGarrisonPerMillion[Target] == Math.Min(FullEndurance, left + FullEndurance / 10));

            world = NewWorld();
            AddGarrison(world);
            FightToTheEnd(world, Add(world, Player, Front, 3));
            _check("garnizon: alınan şehirde baştan kurulur", world.CityOwner[Target] == Player && world.CityGarrisonPerMillion[Target] == FullEndurance / 10);
        }

        private static void SupplyDecidesTheStrength()
        {
            WorldState world = NewWorld();
            AddGarrison(world);
            _check("savaş sarfı: barışta mühimmat harcanmaz", UnitSupply.DailyNeeds(_military, world, Enemy).AmmoMilli == 0);

            CityBattle battle = Begin(world, 1);
            int scale = _economy.ResourceScale[_economy.Ammunition];
            _check("savaş sarfı: savaşan birlik mühimmat harcar", UnitSupply.DailyNeeds(_military, world, Player).AmmoMilli == Soldiers * 5 * scale);
            _check("savaş sarfı: garnizon da harcar", UnitSupply.DailyNeeds(_military, world, Enemy).AmmoMilli == GarrisonSoldiers * 5 * scale);

            int ammo = Player * world.ResourceCount + _economy.Ammunition;
            world.Stock[ammo] = Soldiers * 5 * scale / 2;
            world.Stock[Player * world.ResourceCount + _economy.Food] = 1000 * Unit;
            EconomySimulator.AdvanceCountry(_economy, world, Player, _military);
            _check("savaş sarfı: stoktan alınır", world.Stock[ammo] == 0 && world.CountrySupply[Player].AmmoPermille == 500);
            _check("savaş sarfı: yarım mühimmatla yarım güç", CityBattles.AttackScore(_military, world, battle) == Soldiers * 20 / 2);

            EconomySimulator.AdvanceCountry(_economy, world, Player, _military);
            _check("savaş sarfı: mühimmatsız birlik vuramaz", CityBattles.AttackScore(_military, world, battle) == 0);

            CityBattles.TryRetreat(_military, world, Player, Target);
            EconomySimulator.AdvanceCountry(_economy, world, Player, _military);
            _check("savaş sarfı: mühimmatsız ülke ilk gün de vuramaz", CityBattles.AttackScore(_military, world, Begin(world, 1)) == 0);
            CityBattles.TryRetreat(_military, world, Player, Target);
            world.Stock[ammo] = 1000 * Unit;
            EconomySimulator.AdvanceCountry(_economy, world, Player, _military);
            _check("savaş sarfı: stoğu olan ülke ilk gün tam vurur, barışta harcamaz", CityBattles.AttackScore(_military, world, Begin(world, 1)) == Soldiers * 20 && world.Stock[ammo] == 1000 * Unit);

            var tanks = new ArmySupply { FoodPermille = 1000, FuelPermille = 600, AmmoPermille = 1000 };
            _check("savaş sarfı: yakıt yalnızca aracı etkiler", _military.StatsOf(new[] { 100, 10 }, tanks).AttackMilli == 100 * 20 + 10 * 1000 * 6 / 10);
            _check("savaş sarfı: dayanıklılık düşmez", _military.StatsOf(new[] { 100, 10 }, new ArmySupply()).EnduranceMilli == 100 * 50 + 10 * 600);
        }

        private static void ReinforcementsJoinTheSameBattle()
        {
            WorldState world = NewWorld();
            Add(world, Enemy, Target, 1);
            CityBattle battle = Begin(world, 1);
            Day(world);

            List<MilitaryUnit> second = Add(world, Player, Front, 1);
            List<MilitaryUnit> help = Add(world, Enemy, Near, 1);
            Start(world, second, Target);
            UnitMarchCommands.TryStart(_military, world, Enemy, help, Target);
            Days(world, 2);
            _check("takviye: saldıran aynı savaşa katılır", world.Battles.Single() == battle && battle.Attackers.Count == 2 && second[0].Battle == battle);
            _check("takviye: savunanın gelen birliği katılır", battle.Defenders.Count == 2 && help[0].Battle == battle && help[0].City == Target);
        }

        private static void UnitsRestInTheirOwnCity()
        {
            WorldState world = NewWorld();
            MilitaryUnit unit = Add(world, Player, Front, 1)[0];
            unit.EndurancePerMillion = 0;
            unit.People = 850;
            unit.Equipment[Rifle] = 850;
            world.Stock[Player * world.ResourceCount + _economy.ResourceIndex("rifle")] = 500 * Unit;

            Day(world);
            _check("dinlenme: günde %10 dayanıklılık", unit.EndurancePerMillion == FullEndurance / 10);
            _check("dinlenme: eksilen asker şehrin halkından gelir", unit.People == 950 && world.Population[Front] == CityPeople - 100);
            _check("dinlenme: ekipman stoktan tamamlanır", unit.Equipment[Rifle] == Soldiers);
            Days(world, 9);
            _check("dinlenme: 10 günde toparlanır", unit.EndurancePerMillion == FullEndurance && unit.People == Soldiers && world.Population[Front] == CityPeople - 150);

            unit.EndurancePerMillion = 0;
            Start(world, new List<MilitaryUnit> { unit }, Home);
            Day(world);
            _check("dinlenme: yürüyen birlik dinlenmez", unit.March != null && unit.EndurancePerMillion == 0);
        }

        private static void LostSoldiersDoNotEatOrFight()
        {
            WorldState world = NewWorld();
            MilitaryUnit unit = Add(world, Player, Front, 1)[0];
            long food = _military.FoodMilliOf(unit);
            unit.People = Soldiers / 2;
            _check("kayıp: ölen asker yemez", _military.FoodMilliOf(unit) == food / 2);
            _check("kayıp: tüfeği kalsa da ölen asker savaşmaz", _military.StatsOf(unit).AttackMilli == Soldiers / 2 * 20);
        }

        private static void EnemyUnitsAreSeenNextToTheBorder()
        {
            WorldState world = NewWorld(false);
            Add(world, Enemy, Target, 2);
            Add(world, Enemy, Near, 1);
            var seen = new List<int>();
            EnemySightings.Collect(world, Player, seen);
            _check("düşmanı görme: barışta görünmez", seen.Count == 0);

            WarCommands.TryDeclare(world, Player, Enemy);
            EnemySightings.Collect(world, Player, seen);
            _check("düşmanı görme: yalnızca komşu şehirdeki görünür", seen.SequenceEqual(new[] { Target }));
        }

        private static void LeadIsTheOnlyThingTold()
        {
            WorldState world = NewWorld();
            Add(world, Enemy, Target, 1);
            CityBattle battle = Begin(world, 1);
            _check("savaş durumu: zayıf saldıran geridedir", CityBattles.LeadOf(_military, world, battle) == BattleLead.Defender);

            // Dayanıklılıklar eşit; saldırı 20, savunma bonusla 41: saldıranın payı 20 / 61.
            _check("savaş durumu: skor güçlerin payıdır", CityBattles.AttackerSharePermille(_military, world, battle) == 328);
            world.CountrySupply[Player] = new ArmySupply();
            world.CountrySupply[Enemy] = new ArmySupply();
            _check("savaş durumu: ikisi de vuramıyorsa denktir", CityBattles.AttackerSharePermille(_military, world, battle) == 500 && CityBattles.LeadOf(_military, world, battle) == BattleLead.Even);

            world = NewWorld();
            Add(world, Enemy, Target, 1);
            _check("savaş durumu: güçlü saldıran öndedir", CityBattles.LeadOf(_military, world, Begin(world, 3)) == BattleLead.Attacker);
        }

        private static void CityTakesItsShareOfTheStock()
        {
            WorldState world = NewWorld();
            int recipe = Enumerable.Range(0, _economy.RecipeCount).First(item => _economy.Kinds[item] == RecipeKind.Factory);
            foreach (int city in new[] { Target, Near })
            {
                world.FacilityBuilding[city] = _economy.RecipeBuilding[recipe];
                world.FacilityRecipe[city] = recipe;
                world.FacilityOutputSpeedPermille[city] = city == Target ? 1000 : 3000;
            }

            int product = _economy.OutputResource[_economy.OutputStart[recipe]];
            int other = product == _economy.Food ? _economy.Fuel : _economy.Food;
            SetStock(world, Enemy, product, 400);
            SetStock(world, Enemy, other, 400);
            _check("şehir payı: ürettiği kaynağın üretimine göredir", ProductionReport.SharesPerMillion(_economy, world, Enemy, new[] { Target })[product] == 250000
                && ProductionReport.SharesPerMillion(_economy, world, Enemy, new[] { Target, Near })[product] == 1000000
                && ProductionReport.SharesPerMillion(_economy, world, Enemy, new[] { Far })[product] == 0);

            FightToTheEnd(world, Add(world, Player, Front, 1));
            _check("şehir payı: stoktan düşer, %75'i alana geçer", world.CityOwner[Target] == Player && Stock(world, Enemy, product) == 300 * Unit && Stock(world, Player, product) == 75 * Unit);
            _check("şehir payı: üretmediği kaynağa dokunulmaz", Stock(world, Enemy, other) == 400 * Unit && Stock(world, Player, other) == 0);
            _check("şehir payı: habere yazılır", world.BattleNews.Single().LootMilli[product] == 75 * Unit);
        }

        private static void BeatenUnitsLeaveLoot()
        {
            WorldState world = NewWorld();
            int rifles = _military.EquipmentResources[Rifle];
            MilitaryUnit defender = Add(world, Enemy, Target, 1)[0];
            FightToTheEnd(world, Add(world, Player, Front, 1));
            _check("ganimet: yenilenin %5'i yenene geçer", Stock(world, Enemy, rifles) == Soldiers * 5 / 100 * Unit && Stock(world, Player, rifles) == 0);

            long expected = Soldiers - Soldiers * 10L * (FullEndurance - defender.EndurancePerMillion) / 100 / FullEndurance;
            _check("ganimet: kazananın ekipmanı yıprandığı kadar, en çok %10 gider", defender.Equipment[Rifle] < Soldiers && Math.Abs(defender.Equipment[Rifle] - expected) <= 1);
            _check("ganimet: kaybedenin haberinde ganimet yoktur", world.BattleNews.Single().LootMilli == null);

            world = NewWorld();
            AddGarrison(world);
            FightToTheEnd(world, Add(world, Player, Front, 3));
            _check("ganimet: garnizon ganimet vermez", world.CityOwner[Target] == Player && Stock(world, Player, rifles) == 0);
        }

        // Dörder tankı olan on tugay tek tek hesaplansa hiçbir şey kaybetmezdi.
        private static void SmallCountsLeaveLootToo()
        {
            const int tank = 2;
            WorldState world = NewWorld();
            world.CountryTemplates[Player][0].Counts = new[] { Soldiers, 4 };
            List<MilitaryUnit> units = Add(world, Player, Front, 10);
            Start(world, units, Target);
            CityBattles.TryRetreat(_military, world, Player, Target);
            _check("ganimet: az sayıdaki araç tarafın toplamından hesaplanır", units.Sum(unit => unit.Equipment[tank]) == 32
                && Stock(world, Enemy, _military.EquipmentResources[tank]) == 4 * Unit);
        }

        private static void RetreatLeavesMoreLoot()
        {
            WorldState world = NewWorld();
            Add(world, Enemy, Target, 1);
            MilitaryUnit attacker = Add(world, Player, Front, 1)[0];
            Start(world, new List<MilitaryUnit> { attacker }, Target);
            Days(world, 4);
            CityBattles.TryRetreat(_military, world, Player, Target);
            _check("ganimet: geri çekilenin %10'u yok olur, %10'u karşı tarafa geçer", attacker.Equipment[Rifle] == Soldiers * 80 / 100
                && Stock(world, Enemy, _military.EquipmentResources[Rifle]) == Soldiers * 10 / 100 * Unit);
        }

        private static void AmmunitionIsTakenFromTheStock()
        {
            int ammo = _economy.Ammunition;
            long carried = 10L * Soldiers * 5 * _economy.ResourceScale[ammo];
            WorldState world = NewWorld();
            Start(world, Add(world, Player, Front, 1), Target);
            world.Stock[Player * world.ResourceCount + ammo] = 2 * carried;
            CityBattles.TryRetreat(_military, world, Player, Target);
            _check("ganimet: geri çekilen 10 günlük mühimmatının %20'sini kaybeder, yarısı karşıya geçer",
                Stock(world, Player, ammo) == 2 * carried - carried / 5 && Stock(world, Enemy, ammo) == carried / 10);

            world = NewWorld();
            Add(world, Enemy, Target, 1);
            List<MilitaryUnit> units = Add(world, Player, Front, 1);
            world.Stock[Player * world.ResourceCount + ammo] = 2 * carried;
            FightToTheEnd(world, units);
            _check("ganimet: yenilen mühimmatının %15'ini kaybeder, üçte biri yenene geçer",
                Stock(world, Player, ammo) == 2 * carried - carried * 15 / 100 && Stock(world, Enemy, ammo) == carried / 20);

            world = NewWorld();
            Start(world, Add(world, Player, Front, 1), Target);
            world.Stock[Player * world.ResourceCount + ammo] = carried / 10;
            CityBattles.TryRetreat(_military, world, Player, Target);
            _check("ganimet: stokta ne varsa o kadar gider", Stock(world, Player, ammo) == 0 && Stock(world, Enemy, ammo) == carried / 20);
        }

        private static void DefeatedUnitsAreCounted()
        {
            WorldState world = NewWorld();
            Add(world, Enemy, Target, 1);
            FightToTheEnd(world, Add(world, Player, Front, 1));
            _check("savaş puanı: püskürtülen birlik sayılır", Defeated(world, Enemy, Player) == 1 && Defeated(world, Player, Enemy) == 0);

            world = NewWorld();
            Add(world, Enemy, Target, 2);
            FightToTheEnd(world, Add(world, Player, Front, 6));
            _check("savaş puanı: alınan şehrin savunanları sayılır", world.CityOwner[Target] == Player && Defeated(world, Player, Enemy) == 2 && Defeated(world, Enemy, Player) == 0);

            world = NewWorld();
            Start(world, Add(world, Player, Front, 3), Target);
            CityBattles.TryRetreat(_military, world, Player, Target);
            _check("savaş puanı: geri çekilen birlik yenilmiş sayılır", Defeated(world, Enemy, Player) == 3);

            world = NewWorld();
            Add(world, Enemy, Target, 1);
            Begin(world, 1);
            CityBattles.StopBetween(world, Player, Enemy);
            _check("savaş puanı: barışla biten savaşta kimse yenilmez", world.Battles.Count == 0 && Defeated(world, Player, Enemy) == 0 && Defeated(world, Enemy, Player) == 0
                && world.CountryUnits[Player].Concat(world.CountryUnits[Enemy]).All(unit => unit.Battle == null && unit.People == Soldiers));
        }

        private static int Defeated(WorldState world, int winner, int loser)
        {
            return world.WarUnitsDefeated[winner * world.CountryCount + loser];
        }

        private static long Stock(WorldState world, int country, int resource)
        {
            return world.Stock[country * world.ResourceCount + resource];
        }

        private static void SetStock(WorldState world, int country, int resource, long units)
        {
            world.Stock[country * world.ResourceCount + resource] = units * Unit;
        }

        private static void RebellionCanEndTheBattle()
        {
            WorldState world = NewWorld();
            Add(world, Enemy, Target, 1);
            CityBattle battle = Begin(world, 1);
            MilitaryUnit attacker = battle.Attackers[0].Unit;
            MilitaryUnit defender = battle.Defenders[0].Unit;
            world.CityOwner[Target] = 2;
            CityOwnership.RebuildCountryLists(world);
            Day(world);
            _check("şehir savaşı: şehir başka ülkeye geçince kayıpsız biter", world.Battles.Count == 0 && attacker.City == Front && attacker.People == Soldiers
                && defender.Battle == null && world.CityOwner[defender.City] == Enemy);
        }

        private static void RebelCityCanBeTaken()
        {
            WorldState world = NewWorld();
            Rebellions.Start(_economy, world, Enemy, Target);
            if (world.CityRebellionDays[Target] == 0)
            {
                world.CountryPlayerControlled[Enemy] = true;
                Rebellions.Start(_economy, world, Enemy, Target);
            }

            FightToTheEnd(world, Add(world, Player, Front, 1));
            _check("şehir savaşı: alınan şehrin isyanı biter", world.CityOwner[Target] == Player && world.CityRebellionDays[Target] == 0
                && world.CountryRebellionCount[Enemy] == 0 && world.CityRebelNeighbors[Front] == 0);
        }

        private static void BattleEntersChecksum()
        {
            WorldState world = NewWorld();
            Add(world, Enemy, Target, 1);
            CityBattle battle = Begin(world, 1);
            ulong before = world.Checksum();
            battle.Days++;
            ulong later = world.Checksum();
            battle.Attackers[0].Unit.EndurancePerMillion--;
            _check("şehir savaşı: durum özetine girer", before != later && later != world.Checksum());
        }

        // Aynı savaş, günler tek karede biterse de karelere bölünürse de aynı sonucu verir.
        private static void FramesDoNotChangeTheBattle(MilitaryDefinition data)
        {
            const int days = 40;
            WorldState whole = PlayedWorld(data);
            WorldState split = PlayedWorld(data);
            new SimulationClock(1f, data) { Speed = 1 }.Advance(_economy, whole, days);
            var clock = new SimulationClock(1f, data) { Speed = 1 };
            for (int step = 0; step < days * 2; step++)
            {
                clock.Advance(_economy, split, 0.5f);
            }

            _check("şehir savaşı: oyun saatiyle sonuçlanır", whole.Day == days && whole.BattleNews.Count > 0 && whole.Battles.Count == 0);
            _check("şehir savaşı: karelere bölmek sonucu değiştirmez", split.Checksum() == whole.Checksum());
        }

        private static WorldState PlayedWorld(MilitaryDefinition data)
        {
            WorldState world = NewWorld();
            for (int country = 0; country < world.CountryCount; country++)
            {
                world.Stock[country * world.ResourceCount + _economy.Food] = 1000000 * Unit;
                world.Stock[country * world.ResourceCount + _economy.Ammunition] = 1000000 * Unit;
                UnitTemplate template = data.NewTemplate();
                template.Name = "Piyade";
                world.CountryTemplates[country].Clear();
                world.CountryTemplates[country].Add(template);
            }

            UnitCommands.AddReady(data, world, Enemy, 0, Target);
            for (int i = 0; i < 3; i++)
            {
                UnitCommands.AddReady(data, world, Player, 0, Front);
            }

            UnitMarchCommands.TryStart(data, world, Player, world.CountryUnits[Player].ToList(), Target);
            return world;
        }

        private static void DataIsComplete(MilitaryDefinition data)
        {
            BattleData battle = data.Battle;
            _check("savaş verisi: sayılar yazılı", battle.DailyDamagePermille > 0 && battle.RestPermillePerDay > 0 && battle.PopulationLossPerMillionPerDay > 0);
            _check("savaş verisi: geri çekilmek yenilmekten pahalıdır", battle.DefeatLossPermille > 0 && battle.RetreatLossPermille > battle.DefeatLossPermille);
            _check("savaş verisi: ekipmanın %10'u yok olur, yenilenin %5'i, çekilenin %10'u karşıya geçer", battle.EquipmentWearPermille == 100
                && battle.DefeatCapturePermille == 50 && battle.RetreatCapturePermille == 100 && battle.CarriedAmmoDays == 10 && _economy.Balance.CityLootPermille == 750);
            _check("savaş verisi: savunma ve çekirdek toprak bonusu var", data.BonusKinds.SequenceEqual(new[] { BattleBonus.Defender, BattleBonus.Core })
                && battle.Bonuses.All(bonus => bonus.DefensePermille == 25 && bonus.AttackPermille == 0));
        }

        // Verilen sayıda birlikle savaşı başlatır; ilk savaş günü henüz hesaplanmamıştır.
        private static CityBattle Begin(WorldState world, int attackers)
        {
            Start(world, Add(world, Player, Front, attackers), Target);
            return CityBattles.At(world, Target);
        }

        private static int FightToTheEnd(WorldState world, MilitaryUnit attacker)
        {
            return FightToTheEnd(world, new List<MilitaryUnit> { attacker });
        }

        // Savaşın sürdüğü gün sayısını döndürür. Son günden sonra birlikler dinlenmeye başlamadan durur.
        private static int FightToTheEnd(WorldState world, List<MilitaryUnit> attackers)
        {
            const int limit = 100;
            Start(world, attackers, Target);
            CityBattle battle = CityBattles.At(world, Target);
            for (int day = 0; day < limit && world.Battles.Count > 0; day++)
            {
                CityBattles.AdvanceDay(_economy, _military, world);
                if (world.Battles.Count > 0)
                {
                    UnitCommands.AdvanceDay(_military, world);
                }
            }

            return battle.Days;
        }

        private static void Day(WorldState world)
        {
            CityBattles.AdvanceDay(_economy, _military, world);
            UnitCommands.AdvanceDay(_military, world);
        }

        private static void Days(WorldState world, int days)
        {
            for (int day = 0; day < days; day++)
            {
                Day(world);
            }
        }

        private static MarchBlock Block(WorldState world, List<MilitaryUnit> units, int target)
        {
            return UnitMarchCommands.Plan(_military, world, Player, units, target).Block;
        }

        private static bool Start(WorldState world, List<MilitaryUnit> units, int target)
        {
            return UnitMarchCommands.TryStart(_military, world, Player, units, target);
        }

        private static List<MilitaryUnit> Add(WorldState world, int country, int city, int count)
        {
            for (int i = 0; i < count; i++)
            {
                UnitCommands.AddReady(_military, world, country, 0, city);
            }

            return world.CountryUnits[country].GetRange(world.CountryUnits[country].Count - count, count);
        }

        private static void AddGarrison(WorldState world)
        {
            foreach (int country in new[] { Player, Enemy })
            {
                world.CountryTemplates[country].Add(new UnitTemplate { Name = "Garnizon", Icon = "garrison", Color = "#6F7A45", IsGarrison = true, Counts = new[] { GarrisonSoldiers, 0 } });
            }
        }

        private static bool Fails(Action action)
        {
            try
            {
                action();
                return false;
            }
            catch (ArgumentException)
            {
                return true;
            }
        }

        // Garnizon şeması yoktur; isteyen test ekler. Her şehirde boş bir slot vardır.
        private static WorldState NewWorld(bool atWar = true)
        {
            var world = new WorldState(3, 5, 5, _economy.ResourceCount);
            world.CountryPlayerControlled[Player] = true;
            for (int city = 0; city < world.CityCount; city++)
            {
                world.CityOwner[city] = city <= Front ? Player : Enemy;
                world.CityLegalOwner[city] = world.CityOwner[city];
                world.Population[city] = CityPeople;
                world.Satisfaction[city] = EconomyDefinition.Permille;
                world.CountryPopulation[world.CityOwner[city]] += CityPeople;
                world.CitySlotStart[city + 1] = city + 1;
                world.FacilityCity[city] = city;
            }

            world.CountryCapital[Player] = Home;
            world.CountryCapital[Enemy] = Far;
            CityOwnership.RebuildCountryLists(world);
            for (int country = 0; country < world.CountryCount; country++)
            {
                world.CountryTemplates[country].Add(new UnitTemplate { Name = "Piyade", Icon = "infantry", Color = "#6F7A45", Counts = new[] { Soldiers, 0 } });
            }

            int[][] roads =
            {
                new[] { Home, Front, 100 },
                new[] { Front, Target, 30 },
                new[] { Target, Far, 50 },
                new[] { Target, Near, 40 }
            };
            var start = new List<int>();
            var neighbors = new List<int>();
            var km = new List<int>();
            for (int city = 0; city < world.CityCount; city++)
            {
                start.Add(neighbors.Count);
                foreach (int[] road in roads.Where(road => road[0] == city || road[1] == city))
                {
                    neighbors.Add(road[0] == city ? road[1] : road[0]);
                    km.Add(road[2]);
                }
            }

            start.Add(neighbors.Count);
            CityOwnership.SetCityNeighbors(world, start.ToArray(), neighbors.ToArray(), km.ToArray());
            if (atWar)
            {
                WarCommands.TryDeclare(world, Player, Enemy);
            }

            return world;
        }
    }
}
