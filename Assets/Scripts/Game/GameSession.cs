using System;
using System.Collections.Generic;
using System.IO;
using GeoWar.Map;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Oyunun durumu: harita, ekonomi ve oyuncunun ülkesi. Arayüz durumu buradan okur, değişikliği buradan ister.
    // Haritadaki her il bir şehirdir: il ve şehir indeksi aynıdır. Şehir nüfusları, yataklar ve ülkelerin başlangıcı veriden gelir; dosyasında tesis yazmayan ülkenin tesisleri rastgele dağıtılır.
    public sealed class GameSession
    {
        private const string MapResource = "map_region";
        private const string EconomyResource = "economy";
        private const string UiResource = "ui";
        private const string PopulationResource = "population";
        private const string DepositResource = "deposits";
        private const string DamSiteResource = "map_dams";
        private const string MilitaryResource = "military";
        private const string InitialDataFolder = "InitialData";
        private const int PercentDivisor = 10;
        private const int WorldSeed = 1;
        private const int ShortMonthLength = 3;

        public readonly MapData Map;
        public readonly EconomyDefinition Definition;
        public readonly MilitaryDefinition Military;
        public readonly WorldState World;
        public readonly UiData Ui;
        public readonly IconLibrary Icons;
        public readonly int Player;
        public readonly CountryRelation[] Relations;
        public readonly CountryColors CountryColors;

        // İlin bugünkü sahibi. Haritadaki ülke oyun başındaki sahiptir; isyanla değişebilir.
        public readonly int[] ProvinceOwner;
        public readonly LabelSpan[] CitySpans;
        public readonly bool[] ProvinceAlarm;
        public readonly bool[] ProvinceRebellion;

        // Oyuncunun şehirlerinin huzursuzluk düzeyi; harita bu düzeye göre karartır. Başka ülkelerin ilinde sıfırdır.
        public readonly int[] ProvinceUnrest;

        // Oyuncunun isyan eden şehirleri, süresi en az kalandan başlayarak.
        public readonly List<int> RebellionCities = new List<int>();
        public readonly BuildingViewData[] BuildingViews;

        // Akarsulu şehirlerde barajın haritadaki yeri ve orada yapımı bitmiş baraj olup olmadığı.
        public readonly Vector2[] DamPoints;
        public readonly bool[] IsDamBuilt;
        private readonly int _damBuilding;
        private readonly int[] _damCities;
        public readonly ResourceViewData[] ResourceViews;
        public readonly UnitTypeViewData[] UnitTypeViews;
        public readonly UnitPartViewData[] UnitPartViews;
        public readonly ResourceBar Bar;

        // Sol üstteki akışın olayları.
        public readonly EventLog Events;

        private readonly SimulationClock _clock;
        private readonly DateTime _startDate;
        private readonly string[] _countryTitles;
        private readonly string[] _transportNames;
        private long _moneyAtDayStart;
        private readonly RebellionAlerts _rebellionAlerts = new RebellionAlerts();
        private readonly EventWatcher _eventWatcher;
        private int _seenOwnersVersion;
        private int _seenLostCities;
        private bool _ownersChanged;

        public long MoneyChangePerDay { get; private set; }
        // Fabrikalar düğmesinin üstündeki sayılar: girdisi eksik duran ve geliştirmeye hazır tesisler.
        public int StoppedFacilityCount { get; private set; }
        public int ReadyFacilityCount { get; private set; }

        public int Speed
        {
            get { return _clock.Speed; }
        }

        public float DayProgress
        {
            get { return _clock.DayProgress(World); }
        }

        private GameSession(MapData map, EconomyDefinition definition, MilitaryDefinition military, UiData ui, PopulationData population, DepositData deposits, DamSiteData damSites, Dictionary<string, InitialCountryData> initialFiles)
        {
            Map = map;
            Definition = definition;
            Military = military;
            Ui = ui;
            Icons = new IconLibrary(ui);
            Relations = BuildRelations(map, ui, definition.Balance.RebelStateSlots);
            CountryColors = new CountryColors(map, ui);
            Player = Array.IndexOf(map.Countries, ui.PlayerCountry);
            ProvinceOwner = StartingOwners(map);
            CitySpans = BuildCitySpans(map);
            _damBuilding = definition.BuildingIndex(damSites.Building);
            _damCities = DamSites.Cities(damSites, map.ProvinceIds);
            DamPoints = Array.ConvertAll(damSites.Dams.ToArray(), site => MapLayout.ToWorld(site.Lon, site.Lat));
            IsDamBuilt = new bool[_damCities.Length];
            ProvinceAlarm = new bool[map.ProvinceCount];
            ProvinceRebellion = new bool[map.ProvinceCount];
            ProvinceUnrest = new int[map.ProvinceCount];
            BuildingViews = MapBuildingViews(definition, ui);
            ResourceViews = MapResourceViews(definition, ui);
            UnitTypeViews = Array.ConvertAll(military.UnitTypes, key => ui.UnitTypes.Find(view => view.Key == key));
            UnitPartViews = Array.ConvertAll(military.Parts, part => ui.UnitParts.Find(view => view.Key == part.Key));
            Bar = new ResourceBar(MapStartBar(definition, ui));

            int[] citiesPerCountry = CountCities(map);
            int cityCount = Sum(citiesPerCountry);
            World = WorldGenerator.Create(definition, new WorldGeneratorSettings
            {
                CitiesPerCountry = citiesPerCountry,
                CityPopulations = PopulationTable.ForCities(population, map.ProvinceIds, cityCount),
                CountryGrowthPerMillionPerYear = PopulationTable.GrowthForCountries(population, map.Countries),
                DepositPermille = DepositTable.ForCities(definition, deposits, map.Countries, map.ProvinceCountry, map.ProvinceIds, cityCount),
                Seed = WorldSeed,
                FacilitiesPerCity = 0
            });
            MarkCoastalCities();

            // Oyuncu pazarda yalnızca elle alıp satar, isyana kendisi cevap verir; AI ülkeleri otomatik devam eder.
            World.CountryManualTrade[Player] = true;
            World.CountryPlayerControlled[Player] = true;
            _countryTitles = new string[World.CountryCount];
            _transportNames = MapTransportNames(definition, ui);
            ApplyCapitals();
            InitialData.Apply(definition, military, World, map.Countries, map.ProvinceIds, InitialData.ForCountries(initialFiles, map.Countries));
            ApplyBordersAndWars();

            _startDate = new DateTime(ui.StartYear, ui.StartMonth, ui.StartDay);
            World.StartDate = _startDate;
            _moneyAtDayStart = World.Money[Player];
            _clock = new SimulationClock(definition.Balance.SecondsPerDay, military) { Speed = 1 };
            Events = new EventLog(ui.EventLogLimit);
            _eventWatcher = new EventWatcher(definition, World, Player, Events, map.ProvinceNames, _countryTitles, Array.ConvertAll(BuildingViews, view => view.Name));
            RefreshDerived();
        }

        public static GameSession Load()
        {
            MapData map = LoadMap();
            var definition = EconomyDefinition.Build(JsonUtility.FromJson<EconomyData>(Resources.Load<TextAsset>(EconomyResource).text));
            var population = JsonUtility.FromJson<PopulationData>(Resources.Load<TextAsset>(PopulationResource).text);
            var deposits = JsonUtility.FromJson<DepositData>(Resources.Load<TextAsset>(DepositResource).text);
            var damSites = JsonUtility.FromJson<DamSiteData>(Resources.Load<TextAsset>(DamSiteResource).text);
            var military = new MilitaryDefinition(JsonUtility.FromJson<MilitaryData>(Resources.Load<TextAsset>(MilitaryResource).text), definition);
            return new GameSession(map, definition, military, LoadUi(), population, deposits, damSites, LoadInitialFiles());
        }

        // Yazılmayan alan ilk değerinde kalsın diye hazır nesnenin üstüne okunur; FromJson eksik alanı sıfırlayabilir.
        private static Dictionary<string, InitialCountryData> LoadInitialFiles()
        {
            var files = new Dictionary<string, InitialCountryData>(StringComparer.Ordinal);
            foreach (TextAsset asset in Resources.LoadAll<TextAsset>(InitialDataFolder))
            {
                var data = new InitialCountryData();
                JsonUtility.FromJsonOverwrite(asset.text, data);
                files.Add(asset.name, data);
            }

            return files;
        }

        public static MapData LoadMap()
        {
            using (var stream = new MemoryStream(Resources.Load<TextAsset>(MapResource).bytes))
            {
                return MapData.ReadFrom(stream);
            }
        }

        public static UiData LoadUi()
        {
            return JsonUtility.FromJson<UiData>(Resources.Load<TextAsset>(UiResource).text);
        }

        // Sonda isyancı devlet yerleri için de yer ayrılır; devlet kurulunca ilişkisi yazılır.
        public static CountryRelation[] BuildRelations(MapData map, UiData ui, int rebelStateSlots = 0)
        {
            var relations = new CountryRelation[map.Countries.Length + rebelStateSlots];
            for (int i = 0; i < relations.Length; i++)
            {
                relations[i] = CountryRelation.Peace;
                foreach (CountryViewData country in ui.Countries)
                {
                    if (i < map.Countries.Length && country.Key == map.Countries[i])
                    {
                        relations[i] = ParseRelation(country.Relation);
                    }
                }
            }

            return relations;
        }

        // Ad, şehrin içinde sığdığı en geniş yatay aralığa yazılır.
        private static LabelSpan[] BuildCitySpans(MapData map)
        {
            var finder = new LabelSpanFinder(map);
            var spans = new LabelSpan[map.ProvinceCount];
            var city = new int[1];
            for (int province = 0; province < spans.Length; province++)
            {
                if (map.ProvinceCountry[province] != MapData.NoCountry)
                {
                    city[0] = province;
                    spans[province] = finder.Find(city, MapLayout.CityTextHeight / (map.ProvinceNames[province].Length * MapLayout.CityCharWidth));
                }
            }

            return spans;
        }

        // Şehrin haritadaki yeri: adı, birlikleri ve işaretleri burada durur. Mesafe hesabı buna değil Map.CenterX ve CenterY'ye bakar.
        public Vector2 CityPoint(int city)
        {
            return new Vector2(CitySpans[city].X, CitySpans[city].Y);
        }

        public static int[] StartingOwners(MapData map)
        {
            var owners = new int[map.ProvinceCount];
            for (int province = 0; province < owners.Length; province++)
            {
                owners[province] = map.ProvinceCountry[province];
            }

            return owners;
        }

        // Biten gün sayısını döndürür.
        public int Advance(float seconds)
        {
            int finishedDays = _clock.Advance(Definition, World, seconds);
            if (finishedDays > 0)
            {
                long money = World.Money[Player];
                MoneyChangePerDay = (money - _moneyAtDayStart) / finishedDays;
                _moneyAtDayStart = money;
                ApplyWorldChanges();
            }

            return finishedDays;
        }

        // Oyuncunun ülkesi düşünce zaman bir daha akmaz.
        public void SetSpeed(int speed)
        {
            _clock.Speed = IsPlayerFallen ? 0 : speed;
        }

        // Düşen ülkenin şehri kalmaz.
        public bool IsPlayerFallen
        {
            get { return PlayerCityCount == 0; }
        }

        public bool IsOwnProvince(int province)
        {
            return ProvinceOwner[province] == Player;
        }

        public CountryViewData CountryView(int province)
        {
            return CountryViewAt(ProvinceOwner[province]);
        }

        // İsyancı devletin veri dosyasında görünümü yoktur.
        public CountryViewData CountryViewAt(int country)
        {
            if (country >= Map.Countries.Length)
            {
                return null;
            }

            string key = Map.Countries[country];
            foreach (CountryViewData view in Ui.Countries)
            {
                if (view.Key == key)
                {
                    return view;
                }
            }

            return null;
        }

        public string CountryKey(int country)
        {
            return country < Map.Countries.Length ? Map.Countries[country] : Ui.RebelFlag;
        }

        public FlagData CountryFlag(int country)
        {
            string key = CountryKey(country);
            foreach (FlagData flag in Ui.Flags)
            {
                if (flag.Key == key)
                {
                    return flag;
                }
            }

            return null;
        }

        public bool IsCapital(int province)
        {
            return World.CountryCapital[ProvinceOwner[province]] == province;
        }

        public string CapitalName(int country)
        {
            int capital = World.CountryCapital[country];
            return capital != WorldState.NoCity ? Map.ProvinceNames[capital] : "";
        }

        // İttifak şimdilik yalnızca oyuncuyla kurulur: oyuncunun müttefikleri veya müttefikse oyuncu.
        public void CollectAllies(int country, List<int> allies)
        {
            allies.Clear();
            if (country != Player)
            {
                if (Relations[country] == CountryRelation.Ally)
                {
                    allies.Add(Player);
                }

                return;
            }

            for (int other = 0; other < Relations.Length; other++)
            {
                if (Relations[other] == CountryRelation.Ally)
                {
                    allies.Add(other);
                }
            }
        }

        public bool CanDeclareWar(int country)
        {
            return WarCommands.CanDeclare(World, Player, country);
        }

        // Savaş ittifakı da bitirir.
        public bool DeclareWar(int country)
        {
            if (!WarCommands.TryDeclare(World, Player, country))
            {
                return false;
            }

            Relations[country] = CountryRelation.War;
            return true;
        }

        public int TruceDaysLeft(int country)
        {
            return WarCommands.TruceDaysLeft(World, Player, country);
        }

        // Savaşılan ülkeyle haraçlı barış için beklenecek gün.
        public int PeaceOfferDaysLeft(int country)
        {
            return WarCommands.PeaceOfferDaysLeft(Definition.Balance, World, Player, country);
        }

        // Oyuncunun o ülkeye karşı savaş puanı; gerideyse eksidir.
        public int WarScoreAgainst(int country)
        {
            return WarScore.Of(Definition.Balance, World, Player, country);
        }

        // Haraçlı barış yapılabilir mi? Oyuncu öndeyse haraç ister, gerideyse öder.
        public PeaceBlock CheckPeace(int country)
        {
            bool isAhead = WarScoreAgainst(country) > 0;
            return PeaceCommands.CheckTribute(Definition.Balance, World, isAhead ? Player : country, isAhead ? country : Player);
        }

        public bool MakeTributePeace(int country)
        {
            bool isAhead = WarScoreAgainst(country) > 0;
            if (!PeaceCommands.TryTributePeace(Definition.Balance, World, isAhead ? Player : country, isAhead ? country : Player))
            {
                return false;
            }

            Relations[country] = CountryRelation.Peace;
            return true;
        }

        public bool CanDemandSurrender(int country)
        {
            return SurrenderCommands.CanDemand(Definition.Balance, World, Player, country);
        }

        // Teslimiyette seçilebilecek bütün şehirler veya yalnızca bu savaşta alınmış olanlar.
        public bool[] SurrenderCities(int country, bool all)
        {
            var cities = new bool[World.CityCount];
            for (int city = 0; city < cities.Length; city++)
            {
                cities[city] = all
                    ? SurrenderCommands.IsOffered(World, Player, country, city)
                    : SurrenderCommands.IsHeld(World, Player, country, city);
            }

            return cities;
        }

        public bool SignSurrender(int country, bool[] cities)
        {
            if (!SurrenderCommands.TrySign(Definition, World, Player, country, cities))
            {
                return false;
            }

            ApplyWorldChanges();
            return true;
        }

        // Yatağın simgesi verdiği kaynağınkidir; akarsuyunki barajınkidir.
        public VisualElement CreateDepositIcon(int building, float strokeWidth)
        {
            int resource = CountryReport.DepositResource(Definition, building);
            return resource == CountryReport.NoResource
                ? Icons.CreateBuildingIcon(BuildingViews[building], UiColors.Gold, strokeWidth)
                : Icons.CreateResourceIcon(ResourceViews[resource], strokeWidth);
        }

        // Kurulan tesisin slotunu döndürür; kurulamazsa -1.
        public int Build(int city, int building, int recipe)
        {
            int slot = IsOwnProvince(city) ? FacilityCommands.TryBuild(Definition, World, Player, city, building, recipe) : -1;
            RefreshDerived();
            return slot;
        }

        // Ürün seçimi yalnızca çok ürünlü tesiste vardır.
        public bool CanChooseProduct(int slot)
        {
            int building = World.FacilityBuilding[slot];
            return building != WorldState.NoBuilding
                && Definition.HasProductChoice(building)
                && IsOwnProvince(World.FacilityCity[slot]);
        }

        public bool SetRecipe(int slot, int recipe)
        {
            bool changed = IsOwnProvince(World.FacilityCity[slot]) && FacilityCommands.TrySetRecipe(Definition, World, slot, recipe);
            RefreshDerived();
            return changed;
        }

        public bool CanPause(int slot)
        {
            return IsOwnProvince(World.FacilityCity[slot]) && FacilityCommands.CanPause(World, slot);
        }

        public bool SetPaused(int slot, bool paused)
        {
            bool changed = CanPause(slot) && FacilityCommands.TrySetPaused(World, slot, paused);
            RefreshDerived();
            return changed;
        }

        public bool CanClose(int slot)
        {
            return IsOwnProvince(World.FacilityCity[slot]) && FacilityCommands.CanClose(World, slot);
        }

        public bool CloseFacility(int slot)
        {
            bool closed = CanClose(slot) && FacilityCommands.TryClose(Definition, World, slot);
            RefreshDerived();
            return closed;
        }

        public bool Upgrade(List<int> slots)
        {
            bool started = false;
            foreach (int slot in slots)
            {
                started |= IsOwnProvince(World.FacilityCity[slot]) && FacilityCommands.TryUpgrade(Definition, World, Player, slot);
            }

            RefreshDerived();
            return started;
        }

        public SurveyBlock CheckSurvey(int city)
        {
            return SurveyCommands.CheckStart(Definition, World, Player, city);
        }

        public bool StartSurvey(int city)
        {
            return SurveyCommands.TryStart(Definition, World, Player, city);
        }

        // Oyuncunun birlik şemaları; garnizon şeması da buradadır.
        public List<UnitTemplate> Templates
        {
            get { return World.CountryTemplates[Player]; }
        }

        // Oyuncunun kurulmuş birlikleri, kuruluş sırasıyla.
        public List<MilitaryUnit> Units
        {
            get { return World.CountryUnits[Player]; }
        }

        public int UnitCount(int template)
        {
            return UnitCommands.CountOf(World, Player, template);
        }

        // "1. Zırhlı Tugayı"
        public string UnitTitle(MilitaryUnit unit)
        {
            return unit.Number + ". " + UnitName(unit.Template);
        }

        public UnitBlock CheckRaise(int template, int city, int count)
        {
            return UnitCommands.CheckRaise(Military, World, Player, template, city, count);
        }

        public DisbandBlock CheckDisband(MilitaryUnit unit)
        {
            return UnitCommands.CheckDisband(World, Player, unit);
        }

        public bool Disband(MilitaryUnit unit)
        {
            return UnitCommands.TryDisband(Military, World, Player, unit);
        }

        public bool RaiseUnits(int template, int city, int count)
        {
            return UnitCommands.TryRaise(Military, World, Player, template, city, count);
        }

        // Oyuncunun yoldaki birlik grupları.
        public List<UnitMarch> Marches
        {
            get { return World.CountryMarches[Player]; }
        }

        public MarchPlan PlanMarch(List<MilitaryUnit> units, int city)
        {
            return UnitMarchCommands.Plan(Military, World, Player, units, city);
        }

        public bool StartMarch(List<MilitaryUnit> units, int city)
        {
            return UnitMarchCommands.TryStart(Military, World, Player, units, city);
        }

        // Oyuncunun tarafı olduğu süren şehir savaşları.
        public void CollectBattles(List<CityBattle> battles)
        {
            battles.Clear();
            foreach (CityBattle battle in World.Battles)
            {
                if (battle.Attacker == Player || battle.Defender == Player)
                {
                    battles.Add(battle);
                }
            }
        }

        // Oyuncunun o şehirde savaşı yoksa null.
        public CityBattle BattleAt(int city)
        {
            CityBattle battle = CityBattles.At(World, city);
            return battle != null && (battle.Attacker == Player || battle.Defender == Player) ? battle : null;
        }

        // İçinde birlik görülen düşman şehirleri; kaç birlik olduğu bilinmez.
        public void CollectEnemyUnits(List<int> cities)
        {
            EnemySightings.Collect(World, Player, cities);
        }

        // Oyuncu öndeyse 1, gerideyse -1, denkse 0.
        public int LeadIn(CityBattle battle)
        {
            BattleLead lead = CityBattles.LeadOf(Military, World, battle);
            return lead == BattleLead.Even ? 0 : lead == BattleLead.Attacker == (battle.Attacker == Player) ? 1 : -1;
        }

        // Savaşın skoru, 0-100: 50 denk, yükseği oyuncu önde.
        public int ScoreIn(CityBattle battle)
        {
            int share = CityBattles.AttackerSharePermille(Military, World, battle);
            return (battle.Attacker == Player ? share : EconomyDefinition.Permille - share) / PercentDivisor;
        }

        public bool CanRetreat(int city)
        {
            return CityBattles.CanRetreat(World, Player, city);
        }

        public bool Retreat(int city)
        {
            return CityBattles.TryRetreat(Military, World, Player, city);
        }

        // Son sorudan beri biten savaşlar.
        public List<BattleNews> TakeBattleNews()
        {
            var news = new List<BattleNews>(World.BattleNews);
            World.BattleNews.Clear();
            return news;
        }

        // Son sorudan beri düşen ülkeler; olay akışına da burada yazılır.
        public List<CountryFall> TakeFallNews()
        {
            var news = new List<CountryFall>(World.FallNews);
            World.FallNews.Clear();
            _eventWatcher.AddFalls(news);
            return news;
        }

        public List<int> PlayerCitiesByPopulation()
        {
            var cities = new List<int>();
            for (int i = World.CountryCityStart[Player]; i < World.CountryCityStart[Player + 1]; i++)
            {
                cities.Add(World.CountryCities[i]);
            }

            cities.Sort((a, b) => World.Population[a] != World.Population[b] ? World.Population[b].CompareTo(World.Population[a]) : a.CompareTo(b));
            return cities;
        }

        public int PlayerCityCount
        {
            get { return World.CountryCityStart[Player + 1] - World.CountryCityStart[Player]; }
        }

        // "Zırhlı Tugayı", "Dağ Alayı"; garnizonun türü yazılmaz.
        public string UnitName(UnitTemplate template)
        {
            return template.IsGarrison ? template.Name : template.Name.Trim() + " " + UnitTypeViews[template.Type].Possessive;
        }

        // Sıra eksiyse yeni şema ekler.
        public bool SaveTemplate(int index, UnitTemplate template)
        {
            return index < 0
                ? UnitTemplateCommands.TryAdd(Military, World, Player, template)
                : UnitTemplateCommands.TryReplace(Military, World, Player, index, template);
        }

        public bool SetCityTax(int city, int percent)
        {
            return IsOwnProvince(city) && TaxCommands.TrySetCity(Definition, World, Player, city, percent);
        }

        public bool UpgradeGrid()
        {
            return GridUpgrades.TryStart(Definition, World, Player);
        }

        public void SetEnergyPriority(EnergyPriority priority)
        {
            EnergyCommands.SetPriority(World, Player, priority);
        }

        // Oranı değişen şehir sayısını döndürür.
        public int SetAllTaxes(int percent)
        {
            return TaxCommands.SetAll(Definition, World, Player, percent);
        }

        // Tek şehre veya tüm isyanlara cevap verir. Cevap verilen şehir sayısını döndürür.
        public int AnswerRebellion(int city, RebellionResponse response)
        {
            int answered = Rebellions.TryAnswer(Definition, World, city, response) ? 1 : 0;
            RefreshDerived();
            return answered;
        }

        public int AnswerAllRebellions(RebellionResponse response)
        {
            int answered = Rebellions.TryAnswerAll(Definition, World, Player, response);
            RefreshDerived();
            return answered;
        }

        // Görünüm sorar: baraj kurulduysa veya yıkıldıysa haritayı yeniler.
        public bool RefreshDams()
        {
            return DamSites.Refresh(World, _damBuilding, _damCities, IsDamBuilt);
        }

        // Görünüm sorar: şehir el değiştirdiyse haritayı yeniler.
        public bool TakeOwnersChange()
        {
            bool changed = _ownersChanged;
            _ownersChanged = false;
            return changed;
        }

        // Gün sonunda sorulur: isyan penceresi kendiliğinden açılmalı mı?
        public bool TakeRebellionAlert()
        {
            return _rebellionAlerts.ShouldOpen(Definition, World, Player);
        }

        // Kaybedilen şehir oyunu durdurmaz; pencere bir sonraki açılışında yazar.
        public bool HasUnreadLosses
        {
            get { return World.CountryCitiesLost[Player] != _seenLostCities; }
        }

        // Son sorudan beri isyanla kaybedilen şehir sayısı.
        public int TakeLostCities()
        {
            int lost = World.CountryCitiesLost[Player];
            int change = lost - _seenLostCities;
            _seenLostCities = lost;
            return change;
        }

        // Otomatik test bu ekranı açar: oyuncunun ilk şehirlerinde isyan başlatır.
        public void StartRebellionsForTest(int count)
        {
            int start = World.CountryCityStart[Player];
            for (int i = 0; i < count; i++)
            {
                Rebellions.Start(Definition, World, Player, World.CountryCities[start + i]);
            }

            ApplyWorldChanges();
        }

        // Otomatik test bu ekranı açar: oyuncunun ilk şehirleri isyancı devlete geçer.
        public void LoseCitiesForTest(int count)
        {
            int start = World.CountryCityStart[Player];
            for (int i = 0; i < count; i++)
            {
                int city = World.CountryCities[start + i];
                Rebellions.Start(Definition, World, Player, city);
                World.CityRebellionDays[city] = 1;
            }

            Rebellions.AdvanceDay(Definition, World);
            ApplyWorldChanges();
        }

        public bool BuyOffer(int seller, int resource, long amountMilli)
        {
            return MarketCommands.TryBuy(Definition, World, Player, seller, resource, amountMilli);
        }

        public bool ListForSale(int resource, long amountMilli, int pricePermille)
        {
            return MarketCommands.TryList(World, Player, resource, amountMilli, pricePermille);
        }

        public bool WithdrawOffer(int resource)
        {
            return MarketCommands.TryWithdraw(World, Player, resource);
        }

        public long PlayerOfferMilli(int resource)
        {
            return MarketCommands.OfferMilli(World, Player, resource);
        }

        public string CountryTitle(int country)
        {
            return _countryTitles[country];
        }

        public string TransportName(int transport)
        {
            return _transportNames[transport];
        }

        public long PlayerStock(int resource)
        {
            return World.Stock[Player * World.ResourceCount + resource] / EconomyDefinition.MilliPerUnit;
        }

        public long PlayerStockMilli(int resource)
        {
            return World.Stock[Player * World.ResourceCount + resource];
        }

        public long PlayerProducedMilli(int resource)
        {
            return World.DailyProduced[Player * World.ResourceCount + resource];
        }

        public long PlayerConsumedMilli(int resource)
        {
            return World.DailyConsumed[Player * World.ResourceCount + resource];
        }

        public long PlayerMoney()
        {
            return World.Money[Player] / EconomyDefinition.MilliPerUnit;
        }

        public int PlayerSatisfactionPercent()
        {
            int start = World.CountryCityStart[Player];
            int end = World.CountryCityStart[Player + 1];
            long total = 0;
            for (int i = start; i < end; i++)
            {
                total += World.Satisfaction[World.CountryCities[i]];
            }

            return end > start ? (int)(total / (end - start) / PercentDivisor) : 0;
        }

        public int PlayerEnergyPercent()
        {
            return World.EnergyRatioPermille[Player] / PercentDivisor;
        }

        public int CitySatisfactionPercent(int city)
        {
            return World.Satisfaction[city] / PercentDivisor;
        }

        public string DateText()
        {
            DateTime date = _startDate.AddDays(World.Day);
            return date.Day + " " + Ui.Months[date.Month - 1] + " " + date.Year;
        }

        // "4 May": olay akışındaki tarih.
        public string ShortDateText(int day)
        {
            DateTime date = _startDate.AddDays(day);
            return date.Day + " " + Ui.Months[date.Month - 1].Substring(0, ShortMonthLength);
        }

        private void ApplyWorldChanges()
        {
            if (_seenOwnersVersion != World.OwnersVersion)
            {
                _seenOwnersVersion = World.OwnersVersion;
                _ownersChanged = true;
                ApplyOwners();
                if (IsPlayerFallen)
                {
                    _clock.Speed = 0;
                }
            }

            RefreshDerived();
            _eventWatcher.Scan();
        }

        // Şehir el değiştirdi: illerin sahibi ve isyancı devletlerin adı yazılır. Savaş ilişkisi simülasyondan okunur:
        // isyancı devlet ana ülkeyle savaşta başlar, düşen ülkenin savaşları biter.
        private void ApplyOwners()
        {
            for (int city = 0; city < World.CityCount; city++)
            {
                ProvinceOwner[city] = World.CityOwner[city];
            }

            for (int country = World.BaseCountryCount; country < World.CountryCount; country++)
            {
                int parent = World.RebelParent[country];
                if (parent != WorldState.NoCountry)
                {
                    _countryTitles[country] = string.Format(Ui.RebelStateTitle, _countryTitles[parent]);
                }
            }

            for (int country = 0; country < World.CountryCount; country++)
            {
                if (World.CountryAtWar[Player * World.CountryCount + country])
                {
                    Relations[country] = CountryRelation.War;
                }
                else if (Relations[country] == CountryRelation.War)
                {
                    Relations[country] = CountryRelation.Peace;
                }
            }
        }

        private void RefreshDerived()
        {
            Array.Clear(ProvinceAlarm, 0, ProvinceAlarm.Length);
            Array.Clear(ProvinceRebellion, 0, ProvinceRebellion.Length);
            Rebellions.CollectCities(World, Player, RebellionCities);
            foreach (int city in RebellionCities)
            {
                ProvinceRebellion[city] = true;
            }

            Array.Clear(ProvinceUnrest, 0, ProvinceUnrest.Length);
            int cityEnd = World.CountryCityStart[Player + 1];
            for (int i = World.CountryCityStart[Player]; i < cityEnd; i++)
            {
                int city = World.CountryCities[i];
                ProvinceUnrest[city] = UnrestLevel.Of(Definition.Balance, World, city);
            }

            StoppedFacilityCount = 0;
            ReadyFacilityCount = 0;
            int end = World.CountryFacilityStart[Player + 1];
            for (int i = World.CountryFacilityStart[Player]; i < end; i++)
            {
                int slot = World.CountrySlots[i];
                if (World.FacilityAlarm[slot] == WorldState.AlarmActive)
                {
                    ProvinceAlarm[World.FacilityCity[slot]] = true;
                    StoppedFacilityCount++;
                }

                ReadyFacilityCount += FacilityCommands.IsReadyToUpgrade(Definition, World, slot) ? 1 : 0;
            }
        }

        // Ülke adları, başkentler ve yol ücretinin dayandığı başkentler arası mesafe veri dosyasından gelir.
        private void ApplyCapitals()
        {
            int count = Map.Countries.Length;
            var lat = new double[count];
            var lon = new double[count];
            for (int country = 0; country < count; country++)
            {
                _countryTitles[country] = Map.Countries[country];
                foreach (CountryViewData view in Ui.Countries)
                {
                    if (view.Key != Map.Countries[country])
                    {
                        continue;
                    }

                    _countryTitles[country] = view.Title;
                    int capital = Array.IndexOf(Map.ProvinceIds, view.Capital);
                    if (capital >= 0)
                    {
                        World.CountryCapital[country] = capital;
                        lat[country] = Map.CenterY[capital] / MapLayout.LatScale;
                        lon[country] = Map.CenterX[capital] / MapLayout.LonScale;
                    }
                }
            }

            CountryDistances.SetFromCapitals(World, lat, lon);

            var capitalX = new float[count];
            var capitalY = new float[count];
            for (int country = 0; country < count; country++)
            {
                capitalX[country] = (float)lon[country] * MapLayout.LonScale;
                capitalY[country] = (float)lat[country] * MapLayout.LatScale;
            }

            World.AirPathCrossings = MapRoutes.AirPathCrossings(Map, capitalX, capitalY, World.CountryCount);
        }

        // Şehir komşulukları ve kara sınırları haritadan gelir. Örnek dünyanın komşuluğu silinir, savaşlar veri dosyasından yazılır.
        private void ApplyBordersAndWars()
        {
            MapRoutes.CityNeighbors(Map, World.CityCount, out int[] start, out int[] neighbors);
            var lat = new double[World.CityCount];
            var lon = new double[World.CityCount];
            for (int city = 0; city < World.CityCount; city++)
            {
                lat[city] = Map.CenterY[city] / MapLayout.LatScale;
                lon[city] = Map.CenterX[city] / MapLayout.LonScale;
            }

            CityOwnership.SetCityNeighbors(World, start, neighbors, CountryDistances.NeighborKm(start, neighbors, lat, lon));
            CityOwnership.RebuildLandNeighbors(World);
            for (int country = 0; country < Relations.Length; country++)
            {
                if (Relations[country] == CountryRelation.War)
                {
                    CountryRoutes.SetWar(World, Player, country, true);
                }
            }

            foreach (CountryPairData war in Ui.StartingWars)
            {
                CountryRoutes.SetWar(World, Array.IndexOf(Map.Countries, war.A), Array.IndexOf(Map.Countries, war.B), true);
            }

            World.RoutesDirty = true;
        }

        private static string[] MapTransportNames(EconomyDefinition definition, UiData ui)
        {
            var names = new string[definition.TransportCount];
            foreach (TransportViewData view in ui.Transports)
            {
                names[Array.IndexOf(definition.TransportKeys, view.Key)] = view.Name;
            }

            return names;
        }

        // Kıyı kenarı olan il kıyıdadır. Liman bu bilgiyi ister.
        private void MarkCoastalCities()
        {
            int[] edges = Map.CoastLines;
            for (int province = 0; province < Map.ProvinceCount; province++)
            {
                if (Map.ProvinceCountry[province] == MapData.NoCountry)
                {
                    continue;
                }

                int start = Map.VertexStart[province];
                int end = Map.VertexStart[province + 1];
                for (int i = 0; i < edges.Length; i += 2)
                {
                    if (edges[i] >= start && edges[i] < end)
                    {
                        World.CityCoastal[province] = true;
                        break;
                    }
                }
            }
        }

        private static BuildingViewData[] MapBuildingViews(EconomyDefinition definition, UiData ui)
        {
            var views = new BuildingViewData[definition.BuildingCount];
            foreach (BuildingViewData view in ui.Buildings)
            {
                views[definition.BuildingIndex(view.Key)] = view;
            }

            return views;
        }

        private static ResourceViewData[] MapResourceViews(EconomyDefinition definition, UiData ui)
        {
            var views = new ResourceViewData[definition.ResourceCount];
            foreach (ResourceViewData view in ui.Resources)
            {
                views[definition.ResourceIndex(view.Key)] = view;
            }

            return views;
        }

        private static int[] MapStartBar(EconomyDefinition definition, UiData ui)
        {
            var items = new int[ui.StartBar.Count];
            for (int i = 0; i < items.Length; i++)
            {
                items[i] = definition.ResourceIndex(ui.StartBar[i]);
            }

            return items;
        }

        private static int[] CountCities(MapData map)
        {
            var cities = new int[map.Countries.Length];
            for (int province = 0; province < map.ProvinceCount; province++)
            {
                byte country = map.ProvinceCountry[province];
                if (country != MapData.NoCountry)
                {
                    cities[country]++;
                }
            }

            return cities;
        }

        private static int Sum(int[] values)
        {
            int total = 0;
            foreach (int value in values)
            {
                total += value;
            }

            return total;
        }

        private static CountryRelation ParseRelation(string relation)
        {
            switch (relation)
            {
                case "own": return CountryRelation.Own;
                case "ally": return CountryRelation.Ally;
                case "war": return CountryRelation.War;
                default: return CountryRelation.Peace;
            }
        }
    }
}
