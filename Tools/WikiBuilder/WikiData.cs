using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using GeoWar.Map;
using GeoWar.Simulation;

namespace GeoWar.Tools.Wiki
{
    // ui.json dosyasının wikide kullanılan kısmı: oyunda ekranda yazan adlar.
    public sealed class UiNames
    {
        public string PlayerCountry;
        public int StartYear;
        public List<GroupView> ResourceGroups;
        public List<NamedView> Buildings;
        public List<NamedView> Resources;
        public List<NamedView> UnitTypes;
        public List<NamedView> UnitParts;
        public List<NamedView> Transports;
        public List<TabView> Tabs;
        public List<CountryView> Countries;
        public List<WarPair> StartingWars;
        public List<FlagView> Flags;
    }

    public sealed class NamedView
    {
        public string Key;
        public string Name;
        public string Possessive;
        public string Note;
        public string Produces;
    }

    public sealed class GroupView
    {
        public string Name;
        public string IconFolder;
        public List<string> Keys;
    }

    public sealed class TabView
    {
        public string Label;
        public List<TabGroup> Groups;
    }

    public sealed class TabGroup
    {
        public string Key;
        public string Label;
        public string Note;
    }

    public sealed class CountryView
    {
        public string Key;
        public string Title;
        public string MapColor;
        public string Capital;
    }

    public sealed class WarPair
    {
        public string A;
        public string B;
    }

    public sealed class FlagView
    {
        public string Key;
        public int Width;
        public int Height;
        public List<FlagLayer> Layers;
    }

    public sealed class FlagLayer
    {
        public string Path;
        public string Fill;
    }

    // Wikinin okuduğu bütün oyun verisi. Economy çarpılmış değerleri taşır: oyuncu ekranda ne görüyorsa o.
    public sealed class WikiData
    {
        public const string DataFolder = "Assets/Data/Resources";

        public readonly string Root;
        public readonly EconomyData Economy;
        public readonly EconomyDefinition Definition;
        public readonly MilitaryData Military;
        public readonly UiNames Ui;
        public readonly PopulationData Population;
        public readonly DepositData Deposits;
        public readonly MapData Map;
        public readonly int CityCount;
        public readonly long[] CityPopulation;
        public readonly int[] Density;
        public readonly InitialCountryData[] Initial;

        public WikiData(string root)
        {
            Root = root;
            var raw = Read<EconomyData>("economy.json");
            Economy = QuantityScaler.Apply(raw);
            Definition = EconomyDefinition.Build(raw);
            Military = Read<MilitaryData>("military.json");
            Ui = Read<UiNames>("ui.json");
            Population = Read<PopulationData>("population.json");
            Deposits = Read<DepositData>("deposits.json");
            using (FileStream stream = File.OpenRead(Path.Combine(root, DataFolder, "map_region.bytes")))
            {
                Map = MapData.ReadFrom(stream);
            }

            CityCount = Map.ProvinceCountry.Count(country => country != MapData.NoCountry);
            CityPopulation = PopulationTable.ForCities(Population, Map.ProvinceIds, CityCount);
            Density = DepositTable.ForCities(Definition, Deposits, Map.Countries, Map.ProvinceCountry, Map.ProvinceIds, CityCount);
            Initial = InitialData.ForCountries(EconomyJsonLoader.LoadInitial(), Map.Countries);
        }

        public BalanceData Balance
        {
            get { return Economy.Balance; }
        }

        public string ResourceName(string key)
        {
            return Name(Ui.Resources, key);
        }

        public string BuildingName(string key)
        {
            return Name(Ui.Buildings, key);
        }

        public RecipeData Recipe(string key)
        {
            return Economy.Recipes.First(recipe => recipe.Key == key);
        }

        public IEnumerable<int> Cities(int country)
        {
            return Enumerable.Range(0, CityCount).Where(city => Map.ProvinceCountry[city] == country);
        }

        // Şehirdeki yatağın yoğunluğu; 0 yatak yok demektir. Her şehirde olan çiftlik sayılmaz.
        public int DensityOf(int city, int building)
        {
            return Density[city * Definition.BuildingCount + building] / EconomyDefinition.Permille;
        }

        public CountryView Country(int index)
        {
            return Ui.Countries.First(country => country.Key == Map.Countries[index]);
        }

        public static string Name(List<NamedView> views, string key)
        {
            NamedView view = views.Find(item => item.Key == key);
            if (view == null)
            {
                throw new InvalidOperationException("ui.json içinde adı yok: " + key);
            }

            return view.Name;
        }

        private T Read<T>(string file)
        {
            string json = File.ReadAllText(Path.Combine(Root, DataFolder, file));
            return JsonSerializer.Deserialize<T>(json, new JsonSerializerOptions { IncludeFields = true });
        }
    }
}
