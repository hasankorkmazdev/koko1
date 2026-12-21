using System;
using System.Linq;
using GeoWar.Game;
using GeoWar.Simulation;

namespace GeoWar.Tests
{
    // Sol üstteki olay akışı: hangi değişiklik yazılır, kaç kez yazılır.
    public static class EventLogTests
    {
        private const int Player = 0;
        private const int Enemy = 1;
        private const int Other = 2;

        // Oyuncunun üç, düşmanın üç, üçüncü ülkenin bir şehri var.
        private const int Home = 0;
        private const int Second = 1;
        private const int Third = 2;
        private const int EnemyCity = 3;
        private const int EnemySecondCity = 4;
        private const int Limit = 4;
        private const long Million = EconomyDefinition.Million;

        private static readonly string[] CityNames = { "A", "B", "C", "D", "E", "F", "G" };

        private static EconomyDefinition _definition;
        private static Action<string, bool> _check;
        private static WorldState _world;
        private static EventLog _log;
        private static EventWatcher _watcher;

        public static void Run(Action<string, bool> check, EconomyDefinition definition)
        {
            _check = check;
            _definition = definition;

            LogKeepsTheNewest();
            ReadyFacilityIsWrittenOnce();
            SameDayFacilitiesShareALine();
            ReadyFacilityOfATakenCityIsNotNews();
            CityChangesAreWritten();
            RebellionIsWrittenOnce();
            FallsAreWritten();
            DataIsComplete();
        }

        private static void LogKeepsTheNewest()
        {
            var log = new EventLog(Limit);
            for (int day = 1; day <= Limit + 2; day++)
            {
                log.Add(new GameEvent(GameEventKind.Rebellion, day, "", ""));
            }

            _check("akış: sınır dolunca en eski silinir", log.Count == Limit && log.Total == Limit + 2);
            _check("akış: en yeni başta", Enumerable.Range(0, Limit).All(age => log.Newest(age).Day == Limit + 2 - age));
        }

        private static void ReadyFacilityIsWrittenOnce()
        {
            NewGame();
            int slot = AddFacility(Home, 0, "steel_factory");
            _watcher.Scan();
            _check("akış: hazır olmayan tesis yazılmaz", _log.Total == 0);

            MakeReady(slot);
            _watcher.Scan();
            _check("akış: hazır tesis adı ve şehriyle yazılır", _log.Total == 1 && IsNewest(GameEventKind.FacilityReady, "steel_factory geliştirilebilir", "A"));

            _watcher.Scan();
            _watcher.Scan();
            _check("akış: hazır tesis her gün tekrarlanmaz", _log.Total == 1);

            _world.FacilityExperience[slot] = 0;
            _watcher.Scan();
            MakeReady(slot);
            _watcher.Scan();
            _check("akış: tesis yeniden hazır olunca yeniden yazılır", _log.Total == 2);

            _watcher = NewWatcher();
            _watcher.Scan();
            _check("akış: oyunun başında hazır olan yazılmaz", _log.Total == 0);
        }

        private static void SameDayFacilitiesShareALine()
        {
            NewGame();
            MakeReady(AddFacility(Home, 0, "steel_factory"));
            MakeReady(AddFacility(Home, 1, "steel_factory"));
            MakeReady(AddFacility(Second, 0, "steel_factory"));
            _watcher.Scan();
            _check("akış: aynı gün hazır olan aynı tür tek satırdır", _log.Total == 1 && _log.Newest(0).Detail == "A, B");

            NewGame();
            MakeReady(AddFacility(Home, 0, "steel_factory"));
            MakeReady(AddFacility(Second, 0, "steel_factory"));
            MakeReady(AddFacility(Third, 0, "steel_factory"));
            MakeReady(AddFacility(Third, 1, "farm"));
            _watcher.Scan();
            string[] details = Enumerable.Range(0, _log.Count).Select(age => _log.Newest(age).Detail).ToArray();
            _check("akış: ayrı türler ayrı satırdır", _log.Total == 2 && details.Contains("C") && details.Contains("A ve 2 şehir daha"));
        }

        private static void ReadyFacilityOfATakenCityIsNotNews()
        {
            NewGame();
            MakeReady(AddFacility(EnemyCity, 0, "steel_factory"));
            _watcher.Scan();
            _check("akış: başka ülkenin tesisi yazılmaz", _log.Total == 0);

            Give(EnemyCity, Player);
            _watcher.Scan();
            _watcher.Scan();
            _check("akış: alınan şehrin hazır tesisi yazılmaz", _log.Total == 1 && _log.Newest(0).Kind == GameEventKind.CityTaken);
        }

        private static void CityChangesAreWritten()
        {
            NewGame();
            Give(EnemyCity, Player);
            _watcher.Scan();
            _check("akış: alınan şehir yazılır", _log.Total == 1 && IsNewest(GameEventKind.CityTaken, "Şehir alındı: D", "Eski sahibi Düşman"));

            Give(Home, Enemy);
            _watcher.Scan();
            _check("akış: kaybedilen şehir yazılır", _log.Total == 2 && IsNewest(GameEventKind.CityLost, "Şehir kaybedildi: A", "Yeni sahibi Düşman"));

            Give(EnemySecondCity, Other);
            _watcher.Scan();
            _check("akış: başkalarının şehri yazılmaz", _log.Total == 2);

            NewGame();
            Give(EnemyCity, Player);
            Give(EnemySecondCity, Player);
            _watcher.Scan();
            _check("akış: birlikte alınan şehirler tek satırdır", _log.Total == 1 && IsNewest(GameEventKind.CityTaken, "2 şehir alındı", "D, E"));
        }

        private static void RebellionIsWrittenOnce()
        {
            NewGame();
            _world.CountryPlayerControlled[Player] = true;
            Rebellions.Start(_definition, _world, Player, Second);
            _watcher.Scan();
            _watcher.Scan();
            string detail = _definition.Balance.RebellionDeadlineDays + " gün içinde cevap bekliyor";
            _check("akış: isyan bir kez yazılır", _log.Total == 1 && IsNewest(GameEventKind.Rebellion, "İsyan çıktı: B", detail));

            Rebellions.End(_world, Player, Second);
            _watcher.Scan();
            Rebellions.Start(_definition, _world, Player, Second);
            _watcher.Scan();
            _check("akış: aynı şehirde yeni isyan yeniden yazılır", _log.Total == 2);
        }

        private static void FallsAreWritten()
        {
            NewGame();
            _watcher.AddFalls(new[]
            {
                new CountryFall { Country = Enemy, Conqueror = Other, Cities = 1 },
                new CountryFall { Country = Enemy, Conqueror = Player, Cities = 2 },
                new CountryFall { Country = Player, Conqueror = Enemy, Cities = 1 }
            }.ToList());
            _check("akış: oyuncunun düşmesi", IsNewest(GameEventKind.PlayerFell, "Ülken düştü", "Düşman yönetimine geçti"));
            GameEvent conquered = _log.Newest(1);
            _check("akış: oyuncunun düşürdüğü ülke", conquered.Kind == GameEventKind.CountryConquered && conquered.Title == "Düşman düştü" && conquered.Detail == "Kalan 2 şehri sana geçti");
            _check("akış: başkasının düşürdüğü ülke", _log.Newest(2).Kind == GameEventKind.CountryFell && _log.Newest(2).Detail == "Üçüncü yönetimine geçti");
        }

        private static void DataIsComplete()
        {
            UiData ui = UiTests.Load();
            _check("akış: satır sayıları veride", ui.EventLogVisible > 0 && ui.EventLogLimit >= ui.EventLogVisible);
            _check("akış: satır süresi veride", ui.EventLogSeconds > 0);
        }

        private static bool IsNewest(GameEventKind kind, string title, string detail)
        {
            GameEvent item = _log.Newest(0);
            return item.Kind == kind && item.Title == title && item.Detail == detail;
        }

        private static int AddFacility(int city, int index, string building)
        {
            int slot = _world.CitySlotStart[city] + index;
            _world.FacilityBuilding[slot] = _definition.BuildingIndex(building);
            _world.FacilityLevel[slot] = 1;
            return slot;
        }

        private static void MakeReady(int slot)
        {
            _world.FacilityExperience[slot] = FacilityCommands.ExperienceNeeded(_definition, _world.FacilityLevel[slot]);
        }

        private static void Give(int city, int newOwner)
        {
            CityHandover.TakeOver(_definition, _world, city, newOwner);
            CityOwnership.Refresh(_world);
        }

        private static void NewGame()
        {
            _world = WorldGenerator.Create(_definition, new WorldGeneratorSettings
            {
                CitiesPerCountry = new[] { 3, 3, 1 },
                CityPopulations = Enumerable.Repeat(3 * Million, CityNames.Length).ToArray(),
                FacilitiesPerCity = 0,
                Seed = 3
            });
            _watcher = NewWatcher();
        }

        private static EventWatcher NewWatcher()
        {
            _log = new EventLog(Limit);
            var titles = new string[_world.CountryCount];
            titles[Player] = "Oyuncu";
            titles[Enemy] = "Düşman";
            titles[Other] = "Üçüncü";
            string[] buildings = Enumerable.Range(0, _definition.BuildingCount).Select(building => _definition.BuildingKeys[building]).ToArray();
            return new EventWatcher(_definition, _world, Player, _log, CityNames, titles, buildings);
        }
    }
}
