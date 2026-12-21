using System;
using System.Linq;
using GeoWar.Simulation;

namespace GeoWar.Tests
{
    // Savaş puanı ve haraçlı barış: docs/WAR.md 11 ve docs/DIPLOMACY.md 4.
    public static class WarScoreTests
    {
        private const int Player = 0;
        private const int Enemy = 1;
        private const int Other = 2;

        // Düşmanın nüfusunun %50'si başkentinde, %30'u Second'da, %20'si Third'dedir.
        private const int PlayerCity = 0;
        private const int Capital = 1;
        private const int Second = 2;
        private const int Third = 3;
        private const int OtherCity = 4;
        private const long Million = EconomyDefinition.Million;

        private static EconomyDefinition _definition;
        private static BalanceData _balance;
        private static Action<string, bool> _check;

        public static void Run(Action<string, bool> check, EconomyDefinition definition)
        {
            _check = check;
            _definition = definition;
            _balance = definition.Balance;

            CitiesCountByPeople();
            CapitalAndUnitsAdd();
            BothSidesCount();
            NewWarStartsFromZero();
            TributeNeedsScoreAndTime();
            TributeIsPaidFromTaxes();
            PeaceLeavesCitiesWhereTheyAre();
            BeatenPlayerCanPay();
            ScoreEntersChecksum();
            DataIsComplete();
        }

        private static void CitiesCountByPeople()
        {
            WorldState world = NewWorld();
            _check("savaş puanı: savaş başında sıfırdır", Score(world) == 0);
            Take(world, Third, Player);
            _check("savaş puanı: alınan şehir nüfustaki payı kadar eder", Score(world) == 20 && WarScore.Of(_balance, world, Enemy, Player) == -20);
            Take(world, Third, Enemy);
            _check("savaş puanı: geri kaptırılan şehrin puanı gider", Score(world) == 0 && world.CityLegalOwner[Third] == Enemy);

            CountryRoutes.SetWar(world, Other, Enemy, true);
            Take(world, Second, Other);
            _check("savaş puanı: başkasının aldığı şehir sayılmaz", Score(world) == 0 && WarScore.Of(_balance, world, Other, Enemy) == 30);
            CountryRoutes.SetWar(world, Player, Other, true);
            Take(world, Second, Player);
            _check("savaş puanı: başkasından alınan düşman şehri düşmana karşı sayılır", Score(world) == 30 && WarScore.Of(_balance, world, Other, Enemy) == 0);
        }

        private static void CapitalAndUnitsAdd()
        {
            WorldState world = NewWorld();
            Take(world, Capital, Player);
            _check("savaş puanı: başkent 10 puan ekler, başkent taşınsa da kalır", Score(world) == 60 && world.CountryCapital[Enemy] == Second);

            WarScore.CountDefeated(world, Player, Enemy, 7);
            _check("savaş puanı: yenilen birlik başına 1", Score(world) == 67);
            WarScore.CountDefeated(world, Player, Enemy, 100);
            _check("savaş puanı: birliklerden en çok 25 gelir", Score(world) == 85);
            Take(world, Third, Player);
            _check("savaş puanı: 100'ü geçmez", Score(world) == 100);
        }

        private static void BothSidesCount()
        {
            WorldState world = NewWorld();
            Take(world, Second, Player);
            WarScore.CountDefeated(world, Enemy, Player, 12);
            _check("savaş puanı: karşı tarafınki düşülür", Score(world) == 18 && WarScore.Of(_balance, world, Enemy, Player) == -18);
        }

        private static void NewWarStartsFromZero()
        {
            WorldState world = NewWorld();
            Take(world, Capital, Player);
            WarScore.CountDefeated(world, Player, Enemy, 5);
            PeaceCommands.EndWar(_balance, world, Player, Enemy);
            _check("savaş puanı: barışta sıfırdır", Score(world) == 0);
            world.Day += _balance.TruceDays;
            _check("savaş puanı: yeni savaşta eski şehir, birlik ve başkent sayılmaz", WarCommands.TryDeclare(world, Player, Enemy) && Score(world) == 0);
        }

        private static void TributeNeedsScoreAndTime()
        {
            WorldState world = NewWorld();
            _check("haraç: barışta istenmez", PeaceCommands.CheckTribute(_balance, world, Player, Other) == PeaceBlock.NotAtWar);
            world.Day = 30;
            WarScore.CountDefeated(world, Player, Enemy, 19);
            _check("haraç: 20 puanın altında AI kabul etmez", PeaceCommands.CheckTribute(_balance, world, Player, Enemy) == PeaceBlock.LowScore
                && !PeaceCommands.TryTributePeace(_balance, world, Player, Enemy) && world.CountryAtWar[Player * world.CountryCount + Enemy]);

            WarScore.CountDefeated(world, Player, Enemy, 1);
            world.Day = 29;
            _check("haraç: 30 gün dolmadan istenmez", PeaceCommands.CheckTribute(_balance, world, Player, Enemy) == PeaceBlock.TooSoon);
            world.Day = 30;
            _check("haraç: 20 puanda ve 30. günde istenir", PeaceCommands.TryTributePeace(_balance, world, Player, Enemy));
            Tribute tribute = world.Tributes.Single();
            _check("haraç: 20 puan %10 eder, 180 gün sürer", tribute.Payer == Enemy && tribute.Receiver == Player && tribute.Permille == 100 && tribute.DaysLeft == 180);
            _check("haraç: 60 puan %30 eder", PeaceCommands.TributePermille(_balance, 60) == 300);
            _check("haraç: savaş biter, ateşkes başlar", !WarCommands.IsAtWar(world, Player) && WarCommands.TruceDaysLeft(world, Enemy, Player) == 30);
        }

        private static void TributeIsPaidFromTaxes()
        {
            WorldState world = NewWorld();
            Array.Clear(world.Money, 0, world.Money.Length);
            world.CountryTaxIncomeMilli[Enemy] = 5000;
            world.Money[Enemy] = 600;
            Tributes.Start(world, Enemy, Player, 100, 3);
            Tributes.AdvanceDay(world);
            _check("haraç: günlük verginin payı ödenir", world.Money[Player] == 500 && world.Money[Enemy] == 100);
            Tributes.AdvanceDay(world);
            _check("haraç: hazine yetmezse kalanı verir", world.Money[Player] == 600 && world.Money[Enemy] == 0);
            Tributes.AdvanceDay(world);
            _check("haraç: süre dolunca biter", world.Tributes.Count == 0);

            Tributes.Start(world, Enemy, Player, 100, 3);
            Tributes.Start(world, Enemy, Other, 100, 3);
            CountryRoutes.SetWar(world, Enemy, Player, false);
            CountryRoutes.SetWar(world, Player, Enemy, true);
            _check("haraç: yeniden savaşılırsa kesilir, başkasınınki sürer", world.Tributes.Single().Receiver == Other);
            CountryFalls.Fall(_definition, world, Enemy, Player);
            _check("haraç: düşen ülkenin haracı biter", world.Tributes.Count == 0);

            world = NewWorld();
            Tributes.Start(world, Enemy, Player, 100, 3);
            EconomySimulator.AdvanceDay(_definition, world);
            long income = Enumerable.Range(Capital, 3).Sum(city => TaxCommands.DailyIncomeMilli(_balance, PeopleOf(city), world.CityTaxPercent[city]));
            _check("haraç: oyun günüyle ödenir", world.CountryTaxIncomeMilli[Enemy] == income && income > 0 && world.Tributes[0].DaysLeft == 2);
        }

        private static void PeaceLeavesCitiesWhereTheyAre()
        {
            WorldState world = NewWorld();
            CountryRoutes.SetWar(world, Other, Enemy, true);
            Take(world, Capital, Player);
            Take(world, Third, Other);
            world.Day = 30;
            bool signed = PeaceCommands.TryTributePeace(_balance, world, Player, Enemy);
            _check("barış: alınan şehir alanda kalır ve onun sayılır", signed && world.CityOwner[Capital] == Player && world.CityLegalOwner[Capital] == Player);
            _check("barış: bırakılan şehir ülkenin düşmesinde sayılmaz", !world.HomeCities[Enemy * world.CityCount + Capital] && world.HomeCities[Enemy * world.CityCount + Third]);
            _check("barış: başka savaş sürer", world.CountryAtWar[Other * world.CountryCount + Enemy] && world.CityLegalOwner[Third] == Enemy && WarScore.CityPoints(world, Other, Enemy) == 40);
        }

        // AI haraç istemez; oyuncu geride kaldığında barışı kendisi satın alabilir.
        private static void BeatenPlayerCanPay()
        {
            WorldState world = NewWorld();
            WarScore.CountDefeated(world, Enemy, Player, 25);
            world.Day = 30;
            _check("haraç: geride kalan isteyemez, ödeyebilir", !PeaceCommands.TryTributePeace(_balance, world, Player, Enemy)
                && PeaceCommands.TryTributePeace(_balance, world, Enemy, Player) && Tributes.Find(world, Player, Enemy).Permille == 125);
        }

        private static void ScoreEntersChecksum()
        {
            WorldState world = NewWorld();
            ulong start = world.Checksum();
            WarScore.CountDefeated(world, Player, Enemy, 1);
            ulong counted = world.Checksum();
            Tributes.Start(world, Enemy, Other, 100, 3);
            _check("savaş puanı: birlikler ve haraç durum özetine girer", start != counted && counted != world.Checksum());
        }

        private static void DataIsComplete()
        {
            _check("barış verisi: 20 puanda haraç, 80 puanda teslimiyet", _balance.TributeMinScore == 20 && _balance.SurrenderMinScore == 80 && _balance.TributeDays == 180
                && _balance.TributePermillePerPoint == 5 && _balance.TruceDays == 30);
            _check("barış verisi: birlik 1, en çok 25, başkent 10 puan", _balance.WarPointsPerUnit == 1 && _balance.WarUnitPointsMax == 25 && _balance.WarCapitalPoints == 10);
        }

        private static int Score(WorldState world)
        {
            return WarScore.Of(_balance, world, Player, Enemy);
        }

        private static void Take(WorldState world, int city, int newOwner)
        {
            CityHandover.TakeOver(_definition, world, city, newOwner);
            CityOwnership.Refresh(world);
        }

        private static long PeopleOf(int city)
        {
            return city == Capital ? 5 * Million : city == Second ? 3 * Million : city == Third ? 2 * Million : 10 * Million;
        }

        private static WorldState NewWorld()
        {
            WorldState world = WorldGenerator.Create(_definition, new WorldGeneratorSettings
            {
                CitiesPerCountry = new[] { 1, 3, 1 },
                CityPopulations = Enumerable.Range(PlayerCity, OtherCity + 1).Select(PeopleOf).ToArray(),
                FacilitiesPerCity = 0,
                TaxPercent = 20,
                Seed = 3
            });
            WarCommands.TryDeclare(world, Player, Enemy);
            return world;
        }
    }
}
