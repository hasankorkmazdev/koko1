using System;
using System.Collections.Generic;
using GeoWar.Simulation;

namespace GeoWar.Game
{
    // Oyuncuyu ilgilendiren değişiklikleri bulup olay akışına yazar: el değiştiren şehir, çıkan isyan, geliştirmeye hazır tesis, düşen ülke.
    // Bir önceki durumu hatırladığı için her değişiklik bir kez yazılır.
    // Aynı gün aynı türden olanlar tek satırda toplanır: bir günde 40 tesis birden hazır olabiliyor, akış onlarla dolmasın.
    public sealed class EventWatcher
    {
        private readonly EconomyDefinition _definition;
        private readonly WorldState _world;
        private readonly int _player;
        private readonly EventLog _log;
        private readonly string[] _cityNames;
        private readonly string[] _countryTitles;
        private readonly string[] _buildingNames;

        private readonly int[] _owners;
        private readonly bool[] _rebelling;
        private readonly bool[] _ready;
        private readonly List<int> _newReady = new List<int>();
        private readonly List<int> _cities = new List<int>();
        private int _seenOwnersVersion;

        // Ülke adları oyun sırasında değişebilir (isyancı devlet kurulur); dizi oyununkiyle ortaktır.
        public EventWatcher(EconomyDefinition definition, WorldState world, int player, EventLog log, string[] cityNames, string[] countryTitles, string[] buildingNames)
        {
            _definition = definition;
            _world = world;
            _player = player;
            _log = log;
            _cityNames = cityNames;
            _countryTitles = countryTitles;
            _buildingNames = buildingNames;
            _owners = (int[])world.CityOwner.Clone();
            _rebelling = new bool[world.CityCount];
            _ready = new bool[world.FacilityBuilding.Length];
            _seenOwnersVersion = world.OwnersVersion;

            // Oyunun başında zaten hazır olanlar olay sayılmaz.
            CollectReady();
            CollectRebellions();
        }

        // Gün bitince ve şehirler el değiştirince çağrılır. En son yazılan akışta en üstte durur.
        public void Scan()
        {
            WriteReadyFacilities();
            WriteRebellions();
            WriteOwnerChanges();
        }

        public void AddFalls(List<CountryFall> falls)
        {
            foreach (CountryFall fall in falls)
            {
                string conqueror = _countryTitles[fall.Conqueror] + " yönetimine geçti";
                if (fall.Country == _player)
                {
                    Add(GameEventKind.PlayerFell, "Ülken düştü", conqueror);
                }
                else if (fall.Conqueror == _player)
                {
                    string what = fall.Cities > 0 ? "Kalan " + fall.Cities + " şehri" : "Hazinesi ve stoğu";
                    Add(GameEventKind.CountryConquered, _countryTitles[fall.Country] + " düştü", what + " sana geçti");
                }
                else
                {
                    Add(GameEventKind.CountryFell, _countryTitles[fall.Country] + " düştü", conqueror);
                }
            }
        }

        private void WriteReadyFacilities()
        {
            CollectReady();
            for (int building = 0; _newReady.Count > 0 && building < _definition.BuildingCount; building++)
            {
                _cities.Clear();
                foreach (int slot in _newReady)
                {
                    int city = _world.FacilityCity[slot];
                    if (_world.FacilityBuilding[slot] == building && !_cities.Contains(city))
                    {
                        _cities.Add(city);
                    }
                }

                if (_cities.Count > 0)
                {
                    Add(GameEventKind.FacilityReady, _buildingNames[building] + " geliştirilebilir", CityList());
                }
            }
        }

        // Yeni alınan şehirdeki hazır tesis sonradan hazır olmuş sayılmaz.
        private void CollectReady()
        {
            _newReady.Clear();
            int end = _world.CountryFacilityStart[_player + 1];
            for (int i = _world.CountryFacilityStart[_player]; i < end; i++)
            {
                int slot = _world.CountrySlots[i];
                bool isReady = FacilityCommands.IsReadyToUpgrade(_definition, _world, slot);
                if (isReady && !_ready[slot] && _owners[_world.FacilityCity[slot]] == _player)
                {
                    _newReady.Add(slot);
                }

                _ready[slot] = isReady;
            }
        }

        private void WriteRebellions()
        {
            CollectRebellions();
            if (_cities.Count == 1)
            {
                Add(GameEventKind.Rebellion, "İsyan çıktı: " + _cityNames[_cities[0]], _world.CityRebellionDays[_cities[0]] + " gün içinde cevap bekliyor");
            }
            else if (_cities.Count > 1)
            {
                Add(GameEventKind.Rebellion, _cities.Count + " şehirde isyan çıktı", CityList());
            }
        }

        private void CollectRebellions()
        {
            _cities.Clear();
            for (int city = 0; city < _rebelling.Length; city++)
            {
                bool isRebelling = _world.CityRebellionDays[city] > 0 && _world.CityOwner[city] == _player;
                if (isRebelling && !_rebelling[city])
                {
                    _cities.Add(city);
                }

                _rebelling[city] = isRebelling;
            }
        }

        private void WriteOwnerChanges()
        {
            if (_seenOwnersVersion == _world.OwnersVersion)
            {
                return;
            }

            _seenOwnersVersion = _world.OwnersVersion;
            for (int country = 0; country < _world.CountryCount; country++)
            {
                if (country != _player)
                {
                    WriteCities(GameEventKind.CityTaken, country, _player, country, "alındı", "Eski sahibi ");
                    WriteCities(GameEventKind.CityLost, _player, country, country, "kaybedildi", "Yeni sahibi ");
                }
            }

            Array.Copy(_world.CityOwner, _owners, _owners.Length);
        }

        private void WriteCities(GameEventKind kind, int from, int to, int other, string what, string role)
        {
            _cities.Clear();
            for (int city = 0; city < _owners.Length; city++)
            {
                if (_owners[city] == from && _world.CityOwner[city] == to)
                {
                    _cities.Add(city);
                }
            }

            if (_cities.Count == 1)
            {
                Add(kind, "Şehir " + what + ": " + _cityNames[_cities[0]], role + _countryTitles[other]);
            }
            else if (_cities.Count > 1)
            {
                Add(kind, _cities.Count + " şehir " + what, CityList());
            }
        }

        // "Sivas", "Sivas, Malatya", "Sivas ve 6 şehir daha": akışın ikinci satırına sığar.
        private string CityList()
        {
            string first = _cityNames[_cities[0]];
            switch (_cities.Count)
            {
                case 1: return first;
                case 2: return first + ", " + _cityNames[_cities[1]];
                default: return first + " ve " + (_cities.Count - 1) + " şehir daha";
            }
        }

        private void Add(GameEventKind kind, string title, string detail)
        {
            _log.Add(new GameEvent(kind, _world.Day, title, detail));
        }
    }
}
