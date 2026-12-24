using System;
using System.Linq;
using GeoWar.Simulation;

namespace GeoWar.Tests
{
    // Ülkenin düşmesi: docs/MECHANICS.md 1.
    public static class CountryFallTests
    {
        private const int Player = 0;
        private const int Enemy = 1;
        private const int Other = 2;

        // Oyuncunun iki, düşmanın üç, üçüncü ülkenin iki şehri var. Düşmanın nüfusunun tam %85'i Large'dadır.
        private const int PlayerCity = 0;
        private const int Large = 2;
        private const int Middle = 3;
        private const int Small = 4;
        private const int OtherCity = 5;
        private const int OtherSecondCity = 6;
        private const long Million = EconomyDefinition.Million;
        private const long Unit = EconomyDefinition.MilliPerUnit;

        private static EconomyDefinition _definition;
        private static Action<string, bool> _check;

        public static void Run(Action<string, bool> check, EconomyDefinition definition)
        {
            _check = check;
            _definition = definition;

            PeopleDecideNotCityCount();
            ConqueredLandIsNotCounted();
            CapitalMovesToTheLargestCity();
            ConquerorTakesEverything();
            ArmyDissolvesAndWarsEnd();
            RebellionCanFellTheCountry();
            RebelStateFallsAndCanReturn();
            TwoCountriesFallOnTheSameDay();
            DataIsComplete();
        }

        private static void PeopleDecideNotCityCount()
        {
            WorldState world = NewWorld();
            Take(world, Large, Player);
            _check("düşme: nüfusun %85'i tek şehirle gidince ülke düşer", CountryReport.CityCount(world, Enemy) == 0 && Owns(world, Player, Large, Middle, Small));
            _check("düşme: haberi yazılır", world.FallNews.Count == 1 && world.FallNews[0].Country == Enemy && world.FallNews[0].Conqueror == Player && world.FallNews[0].Cities == 2);

            world = NewWorld();
            world.Population[Large] -= Million / 10;
            Take(world, Large, Player);
            _check("düşme: %85'in altında düşmez", CountryReport.CityCount(world, Enemy) == 2 && world.FallNews.Count == 0);

            world = NewWorld();
            Take(world, Middle, Player);
            Take(world, Small, Player);
            _check("düşme: çok şehir az nüfusla gidince düşmez", Owns(world, Enemy, Large) && world.FallNews.Count == 0);

            Take(world, Large, Player);
            _check("düşme: son şehir de alınınca düşer", world.FallNews.Count == 1 && world.FallNews[0].Cities == 0);
        }

        private static void ConqueredLandIsNotCounted()
        {
            WorldState world = NewWorld();
            Take(world, Large, Player);
            Take(world, Large, Other);
            _check("düşme: fethedilen şehri kaybetmek düşürmez", CountryReport.CityCount(world, Player) == 4 && world.FallNews.Count == 1);

            world = NewWorld();
            world.Population[OtherCity] = 20 * Million;
            Take(world, OtherCity, Enemy);
            world.FallNews.Clear();
            Take(world, Large, Player);
            _check("düşme: elindeki fetihler ülkeyi ayakta tutar", world.FallNews.Count == 0 && Owns(world, Enemy, OtherCity, Middle, Small));
        }

        private static void CapitalMovesToTheLargestCity()
        {
            WorldState world = NewWorld();
            world.Population[Large] = 2 * Million;
            world.Population[Small] = Million * 9 / 10;
            world.CountryCapital[Enemy] = Large;
            Take(world, Large, Player);
            _check("başkent: alınınca kalan en kalabalık şehir başkent olur", world.CountryCapital[Enemy] == Middle && world.FallNews.Count == 0);

            Take(world, Middle, Player);
            _check("başkent: yenisi de alınınca sıradaki seçilir", world.CountryCapital[Enemy] == Small && world.FallNews.Count == 0);

            Take(world, Small, Player);
            _check("başkent: düşen ülkenin başkenti olmaz", world.CountryCapital[Enemy] == WorldState.NoCity);
        }

        private static void ConquerorTakesEverything()
        {
            WorldState world = NewWorld();
            int food = _definition.Food;
            Array.Clear(world.Stock, 0, world.Stock.Length);
            world.Money[Player] = 100 * Unit;
            world.Money[Enemy] = 40 * Unit;
            world.Stock[Enemy * world.ResourceCount + food] = 10 * Unit;
            world.OfferMilli[Enemy * world.ResourceCount + food] = 5 * Unit;
            CountryRoutes.SetLandNeighbors(world, Enemy, Other);
            Shipments.Start(_definition, world, Enemy, Other, food, 3 * Unit, Unit);
            world.CountryPlayerControlled[Enemy] = true;
            Rebellions.Start(_definition, world, Enemy, Middle);
            long people = world.CountryPopulation[Player] + world.CountryPopulation[Enemy];

            Take(world, Large, Player);
            _check("düşme: şehirler yeni sahibinin sayılır", world.CityLegalOwner.All(owner => owner != Enemy) && world.CityLegalOwner[Small] == Player);
            _check("düşme: hazine geçer", world.Money[Player] == 140 * Unit && world.Money[Enemy] == 0);
            _check("düşme: stok ve pazardaki mal geçer", world.Stock[Player * world.ResourceCount + food] == 15 * Unit && Goods(world, Enemy) == 0);
            _check("düşme: yoldaki mal yeni sahibine gelir", world.InTransitMilli[Player * world.ResourceCount + food] == 3 * Unit
                && Shipments.CountFor(world, Player) == 1 && Shipments.CountFor(world, Enemy) == 0);
            _check("düşme: halk geçer", world.CountryPopulation[Player] == people && world.CountryPopulation[Enemy] == 0);
            _check("düşme: kalan şehir alınmış sayılır", world.CityStopDays[Small] == _definition.Balance.HandoverStopDays && world.CityGarrisonPerMillion[Small] == 0
                && world.Satisfaction[Small] <= _definition.Balance.HandoverSatisfactionPermille);
            _check("düşme: kalan şehrin isyanı biter", world.CityRebellionDays[Middle] == 0 && world.CountryRebellionCount[Enemy] == 0 && world.CityRebelNeighbors[Small] == 0);
        }

        private static void ArmyDissolvesAndWarsEnd()
        {
            WorldState world = NewWorld();
            CountryRoutes.SetWar(world, Player, Enemy, true);
            CountryRoutes.SetWar(world, Other, Enemy, true);
            CountryRoutes.SetWar(world, Player, Other, true);
            MilitaryUnit defender = AddUnit(world, Enemy, Small);
            MilitaryUnit raider = AddUnit(world, Enemy, Small);
            MilitaryUnit attacker = AddUnit(world, Other, OtherCity);
            MilitaryUnit guard = AddUnit(world, Player, PlayerCity);
            AddBattle(world, Small, Other, Enemy, attacker, defender);
            AddBattle(world, PlayerCity, Enemy, Player, raider, guard);
            world.CountryMarches[Enemy].Add(new UnitMarch());

            Take(world, Large, Player);
            _check("düşme: ordu dağılır", world.CountryUnits[Enemy].Count == 0 && world.CountryMarches[Enemy].Count == 0);
            _check("düşme: savaşları biter, başka savaş sürer", !WarCommands.IsAtWar(world, Enemy) && world.CountryAtWar[Player * world.CountryCount + Other]);
            _check("düşme: süren şehir savaşları biter", world.Battles.Count == 0 && guard.Battle == null);
            _check("düşme: saldıran kendi şehrinde kalır", attacker.Battle == null && attacker.City == OtherCity && world.CountryUnits[Other].Contains(attacker));
        }

        private static void RebellionCanFellTheCountry()
        {
            WorldState world = NewWorld();
            Secede(world, Large);
            int rebel = world.RebelStateOf[Enemy];
            _check("düşme: nüfusun %85'i isyanla gidince de düşer", rebel != WorldState.NoCountry && Owns(world, rebel, Large, Middle, Small) && CountryReport.CityCount(world, Enemy) == 0);
            _check("düşme: düşen ülkenin isyancı devletle savaşı biter", !WarCommands.IsAtWar(world, rebel));
        }

        private static void RebelStateFallsAndCanReturn()
        {
            WorldState world = NewWorld();
            Secede(world, Small);
            int rebel = world.RebelStateOf[Enemy];
            Take(world, Small, Player);
            _check("isyancı devlet: tek şehri alınınca düşer", world.FallNews.Single().Country == rebel && CountryReport.CityCount(world, rebel) == 0);
            _check("isyancı devlet: yeri boşalır", world.RebelStateOf[Enemy] == WorldState.NoCountry && !Rebellions.IsRebelState(world, rebel) && world.CountryTemplates[rebel].Count == 0);

            Secede(world, Middle);
            int again = world.RebelStateOf[Enemy];
            _check("isyancı devlet: yeni isyanda baştan kurulur", again != WorldState.NoCountry && world.CountryCapital[again] == Middle
                && world.CountryAtWar[Enemy * world.CountryCount + again] && Owns(world, again, Middle));

            world = NewWorld();
            world.Population[Middle] = 5 * Million;
            world.Population[Large] = 20 * Million;
            Secede(world, Middle);
            Secede(world, Small);
            Take(world, Middle, Player);
            _check("isyancı devlet: isyanla aldığı nüfusun %85'i gidince düşer", Owns(world, Player, Middle, Small) && Owns(world, Enemy, Large));
        }

        // Düşman üçüncü ülkenin halkının çoğunu aldığı gün kendisi de oyuncuya düşer: ikisinin şehirleri de oyuncuya geçer.
        private static void TwoCountriesFallOnTheSameDay()
        {
            WorldState world = NewWorld();
            world.Population[Large] = 20 * Million;
            world.Population[OtherCity] = Million / 10;
            world.Population[OtherSecondCity] = Million / 100;
            CityHandover.Move(_definition, world, OtherCity, Enemy);
            CityHandover.Move(_definition, world, Large, Player);
            CountryFalls.Apply(_definition, world);
            CityOwnership.Refresh(world);
            _check("düşme: aynı gün düşen iki ülke son alana geçer", CountryReport.CityCount(world, Player) == world.CityCount
                && world.FallNews.Count == 2 && world.FallNews.All(fall => fall.Conqueror == Player));
        }

        private static void DataIsComplete()
        {
            _check("düşme verisi: %85", _definition.Balance.CountryFallPermille == 850);
            _check("barış verisi: 30 gün", _definition.Balance.PeaceOfferWaitDays == 30);
        }

        // Savaşta şehir alınınca olanı yapar: devir, düşme, listeler.
        private static void Take(WorldState world, int city, int newOwner)
        {
            CityHandover.Move(_definition, world, city, newOwner);
            CountryFalls.Apply(_definition, world);
            CityOwnership.Refresh(world);
        }

        // Cevapsız kalan isyan: şehir isyancı devlete geçer.
        private static void Secede(WorldState world, int city)
        {
            int owner = world.CityOwner[city];
            world.CountryPlayerControlled[owner] = true;
            Rebellions.Start(_definition, world, owner, city);
            world.CityRebellionDays[city] = 1;
            Rebellions.AdvanceDay(_definition, world);
        }

        private static bool Owns(WorldState world, int country, params int[] cities)
        {
            return cities.All(city => world.CityOwner[city] == country);
        }

        private static long Goods(WorldState world, int country)
        {
            return Enumerable.Range(country * world.ResourceCount, world.ResourceCount).Sum(i => world.Stock[i] + world.OfferMilli[i] + world.InTransitMilli[i]);
        }

        private static MilitaryUnit AddUnit(WorldState world, int country, int city)
        {
            var unit = new MilitaryUnit { City = city, EndurancePerMillion = (int)Million, Equipment = new int[0] };
            world.CountryUnits[country].Add(unit);
            return unit;
        }

        private static void AddBattle(WorldState world, int city, int attacker, int defender, MilitaryUnit attacking, MilitaryUnit defending)
        {
            var battle = new CityBattle { City = city, Attacker = attacker, Defender = defender };
            battle.Attackers.Add(new BattleUnit { Unit = attacking, StartEquipment = new int[0] });
            battle.Defenders.Add(new BattleUnit { Unit = defending, StartEquipment = new int[0] });
            attacking.Battle = battle;
            defending.Battle = battle;
            world.Battles.Add(battle);
        }

        private static WorldState NewWorld()
        {
            return WorldGenerator.Create(_definition, new WorldGeneratorSettings
            {
                CitiesPerCountry = new[] { 2, 3, 2 },
                CityPopulations = new[] { 3 * Million, 3 * Million, 8500000, Million, 500000, 2 * Million, 2 * Million },
                FacilitiesPerCity = 0,
                Seed = 3
            });
        }
    }
}
