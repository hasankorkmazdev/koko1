using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using GeoWar.Simulation;

namespace GeoWar.Tools.Wiki
{
    // Ülke sayfaları: oyunun başındaki hali, InitialData ve haritadan.
    public sealed class CountryPages
    {
        private const string Section = "Ülkeler";
        private const double Million = 1000000;

        private readonly WikiData _data;
        private readonly WikiSite _site;
        private readonly MapSvg _map;

        public CountryPages(WikiData data, WikiSite site, MapSvg map)
        {
            _data = data;
            _site = site;
            _map = map;
        }

        public void AddAll()
        {
            int[] order = Enumerable.Range(0, _data.Map.Countries.Length).OrderByDescending(Population).ToArray();
            string table = Html.Table(new[] { "Ülke", "Nüfus", "Şehir", "Bina yeri", "Tesis", "Birlik" }, order.Select(country => new[]
            {
                _site.CountryLink(_data.Map.Countries[country]), Html.Number(Population(country)), _data.Cities(country).Count().ToString(),
                _data.Cities(country).Sum(Slots).ToString(), _data.Initial[country].Facilities.Count.ToString(), _data.Initial[country].Units.Sum(unit => unit.Count).ToString()
            }), 1, 2, 3, 4, 5);
            _site.Add(new WikiPage
            {
                File = "ulkeler.html", Title = "Ülkeler", Section = Section,
                Lead = "Oyundaki " + order.Length + " ülke ve 1 Ocak " + _data.Ui.StartYear + " günündeki halleri. Oyuncunun ülkesi: " + Html.Text(_data.Ui.Countries.Find(c => c.Key == _data.Ui.PlayerCountry).Title) + ".",
                Body = table
            });
            foreach (int country in order)
            {
                AddCountry(country);
            }
        }

        private void AddCountry(int country)
        {
            CountryView view = _data.Country(country);
            InitialCountryData initial = _data.Initial[country];
            int capital = Array.IndexOf(_data.Map.ProvinceIds, view.Capital);
            var body = new StringBuilder();
            body.Append(Html.Facts(
                ("Başkent", Html.Text(_data.Map.ProvinceNames[capital])),
                ("Nüfus", Html.Number(Population(country))),
                ("Yıllık nüfus artışı", GrowthText(view.Key)),
                ("Şehir", _data.Cities(country).Count().ToString()),
                ("Hazine", Html.Number(initial.Money * _data.Economy.QuantityBase))));
            List<string> enemies = _data.Ui.StartingWars.Where(war => war.A == view.Key || war.B == view.Key).Select(war => _site.CountryLink(war.A == view.Key ? war.B : war.A)).ToList();
            if (enemies.Count > 0)
            {
                body.Append("<p class=\"note\">Oyuna savaşta başlar: ").Append(string.Join(", ", enemies)).Append("</p>\n");
            }

            ILookup<string, InitialFacility> facilities = initial.Facilities.ToLookup(facility => facility.City == InitialData.CapitalCity ? view.Capital : facility.City);
            body.Append("<figure class=\"country\"><div class=\"over\">").Append(_map.Country(country, Pins)).Append("<div class=\"zoom\"><button type=\"button\" data-zoom=\"in\" aria-label=\"Yakınlaştır\">+</button><button type=\"button\" data-zoom=\"out\" aria-label=\"Uzaklaştır\">−</button></div><div class=\"cards\">")
                .Append(string.Concat(_data.Cities(country).Select(city => Card(city, initial, view, facilities[_data.Map.ProvinceIds[city]].ToList()))))
                .Append("</div></div><figcaption>Simgeler şehrin bilinen kaynaklarıdır, ×2 iki kat üretir. Şehrin kartını açmak için üstüne tıkla. Açık renkli şehir başkenttir.</figcaption></figure>\n");
            body.Append("<h2>Ordu</h2>\n").Append(Army(country, initial));
            body.Append("<h2>Tesisler</h2>\n").Append(Facilities(initial));
            body.Append("<h2>Başlangıç stoğu</h2>\n").Append(Stock(country, initial));
            body.Append("<h2>Şehirler</h2>\n").Append(Cities(country, facilities, view));
            PopulationSourceData source = _data.Population.Sources.Find(item => item.Country == view.Key);
            if (source != null)
            {
                body.Append("<p class=\"source\">Nüfus: ").Append(Html.Text(source.Source)).Append("</p>\n");
            }

            _site.Add(new WikiPage { File = WikiSite.CountryFile(view), Title = view.Title, Section = Section, Icon = _site.Flag(view.Key, "hero"), Body = body.ToString() });
        }

        // Şehirdeki bilinen yataklar ve akarsu. Çiftlik her şehirde kurulabildiği için sayılmaz.
        private List<int> Deposits(int city)
        {
            return Enumerable.Range(0, _data.Definition.BuildingCount).Where(building => _data.DensityOf(city, building) > 0).ToList();
        }

        private List<(string, int)> Pins(int city)
        {
            return Deposits(city).ConvertAll(building =>
            {
                RecipeData recipe = _data.Recipe(_data.Definition.BuildingKeys[building]);
                string icon = recipe.Outputs == null ? "Facilities/" + recipe.Key : _site.ResourceIconPath(recipe.Outputs[0].Key);
                return (_site.IconFile(icon), _data.DensityOf(city, building));
            });
        }

        // Haritada şehre dokununca açılan kart; hepsi sayfada gizli durur, wiki.js seçileni gösterir.
        private string Card(int city, InitialCountryData initial, CountryView view, List<InitialFacility> facilities)
        {
            string id = _data.Map.ProvinceIds[city];
            var card = new StringBuilder("<section class=\"card\" id=\"c" + city + "\" hidden><button type=\"button\" class=\"close\" aria-label=\"Kapat\">×</button><h3>");
            card.Append(Html.Text(_data.Map.ProvinceNames[city])).Append("</h3>").Append(id == view.Capital ? "<p>Başkent</p>" : "")
                .Append(Html.Facts(("Nüfus", Html.Number(_data.CityPopulation[city])), ("Bina yeri", facilities.Count + " / " + Slots(city))));

            card.Append(CardList("Bilinen kaynaklar", "Bilinen yatağı yok.", Deposits(city).Select(building =>
            {
                string key = _data.Definition.BuildingKeys[building];
                RecipeData recipe = _data.Recipe(key);
                string name = recipe.Outputs == null ? _site.BuildingLink(key).Replace(Html.Text(_data.BuildingName(key)), DepositName(key)) : _site.ResourceLink(recipe.Outputs[0].Key);
                double perDay = (double)_data.DensityOf(city, building) * DepositTable.BaseMilliPerDay(_data.Definition, building) / EconomyDefinition.MilliPerUnit;
                return name + " <b>×" + _data.DensityOf(city, building) + "</b> <span>günde " + Html.Number(perDay) + "</span>";
            })));
            card.Append(CardList("Tesisler", "Tesisi yok.", facilities.Select(facility => _site.BuildingLink(facility.Building) + " <span>" + Math.Max(1, facility.Level) + ". seviye</span>")));
            IEnumerable<InitialUnit> units = initial.Units.Where(unit => unit.Count > 0 && (unit.City == id || (unit.City == InitialData.CapitalCity && id == view.Capital)));
            card.Append(CardList("Birlikler", "Birliği yok.", units.Select(unit =>
            {
                UnitTemplateData template = initial.Templates.Find(item => item.Name == unit.Template);
                return "<span class=\"item\">" + _site.Icon("Military/" + template.Icon) + Html.Text(template.Name + " " + _data.Ui.UnitTypes.Find(item => item.Key == template.Type).Possessive) + "</span> <b>" + unit.Count + "</b>";
            })));
            return card.Append("</section>\n").ToString();
        }

        private static string CardList(string title, string none, IEnumerable<string> items)
        {
            string list = string.Concat(items.Select(item => "<li>" + item + "</li>"));
            return "<h4>" + title + "</h4>" + (list.Length == 0 ? "<p>" + none + "</p>" : "<ul>" + list + "</ul>");
        }

        private string Army(int country, InitialCountryData initial)
        {
            var rows = initial.Units.Where(unit => unit.Count > 0).GroupBy(unit => unit.Template).Select(group =>
            {
                UnitTemplateData template = initial.Templates.Find(item => item.Name == group.Key);
                NamedView type = _data.Ui.UnitTypes.Find(item => item.Key == template.Type);
                return new[]
                {
                    "<span class=\"item\">" + _site.Icon("Military/" + template.Icon) + Html.Text(template.Name + " " + type.Possessive) + "</span>",
                    group.Sum(unit => unit.Count).ToString(),
                    string.Join(", ", template.Parts.Where(part => part.Amount > 0).Select(part => Html.Number(part.Amount) + " " + WikiData.Name(_data.Ui.UnitParts, part.Key).ToLowerInvariant())),
                    Score(template, part => part.AttackMilli), Score(template, part => part.DefenseMilli), Score(template, part => part.EnduranceMilli),
                    string.Join(", ", group.Select(unit => Html.Text(CityName(country, unit.City)) + (unit.Count > 1 ? " (" + unit.Count + ")" : "")))
                };
            });
            return Html.Table(new[] { "Birlik", "Sayı", "Birinin içeriği", "Saldırı", "Savunma", "Dayanıklılık", "Yeri" }, rows, 1, 3, 4, 5);
        }

        private string Score(UnitTemplateData template, Func<UnitPartData, int> value)
        {
            double milli = template.Parts.Sum(item => (double)item.Amount * value(_data.Military.Parts.Find(part => part.Key == item.Key)));
            return Html.Number(milli / EconomyDefinition.MilliPerUnit);
        }

        private string Facilities(InitialCountryData initial)
        {
            var rows = initial.Facilities.GroupBy(facility => facility.Building)
                .OrderBy(group => _data.Economy.Buildings.FindIndex(building => building.Key == group.Key))
                .Select(group => new[]
                {
                    _site.BuildingLink(group.Key), group.Count().ToString(),
                    string.Join(", ", group.GroupBy(facility => Math.Max(1, facility.Level)).OrderBy(level => level.Key).Select(level => level.Count() + " tane " + level.Key + ". seviye"))
                });
            return Html.Table(new[] { "Tesis", "Sayı", "Seviye" }, rows, 1);
        }

        private string Stock(int country, InitialCountryData initial)
        {
            var amounts = new Dictionary<string, long>();
            foreach (InitialStock stock in initial.StockPerMillion)
            {
                amounts[stock.Key] = stock.Units * Population(country) / (long)Million;
            }

            foreach (InitialStock stock in initial.Stock)
            {
                amounts[stock.Key] = stock.Units;
            }

            var items = _data.Economy.Resources.Where(resource => amounts.TryGetValue(resource.Key, out long amount) && amount > 0).Select(resource =>
                "<li>" + _site.ResourceLink(resource.Key) + " <b>" + Html.Number(amounts[resource.Key] * _data.Definition.ResourceScale[_data.Definition.ResourceIndex(resource.Key)]) + "</b></li>");
            return "<ul class=\"stock\">" + string.Concat(items) + "</ul>\n";
        }

        private string Cities(int country, ILookup<string, InitialFacility> facilities, CountryView view)
        {
            var html = new StringBuilder("<div class=\"scroll\"><table><thead><tr><th>Şehir</th><th class=\"num\">Nüfus</th><th class=\"num\">Bina yeri</th><th>Yataklar</th><th>Tesisler</th></tr></thead><tbody>\n");
            foreach (int city in _data.Cities(country).OrderByDescending(city => _data.CityPopulation[city]))
            {
                string name = _data.Map.ProvinceNames[city];
                _site.AddPlace(WikiSite.CountryFile(view) + "#c" + city, name, view.Title);
                IEnumerable<string> deposits = Deposits(city).Select(building => DepositName(_data.Definition.BuildingKeys[building]) + " ×" + _data.DensityOf(city, building));
                IEnumerable<string> built = facilities[_data.Map.ProvinceIds[city]].Select(facility => Html.Text(_data.BuildingName(facility.Building)));
                html.Append("<tr><td><a href=\"#c").Append(city).Append("\">").Append(Html.Text(name)).Append("</a>").Append(_data.Map.ProvinceIds[city] == view.Capital ? " <b>(başkent)</b>" : "")
                    .Append("</td><td class=\"num\">").Append(Html.Number(_data.CityPopulation[city])).Append("</td><td class=\"num\">").Append(Slots(city))
                    .Append("</td><td>").Append(string.Join(", ", deposits)).Append("</td><td>").Append(string.Join(", ", built)).Append("</td></tr>\n");
            }

            return html.Append("</tbody></table></div>\n").ToString();
        }

        private string DepositName(string building)
        {
            RecipeData recipe = _data.Recipe(building);
            return recipe.Outputs == null ? "Akarsu" : Html.Text(_data.ResourceName(recipe.Outputs[0].Key));
        }

        private string CityName(int country, string id)
        {
            string code = id == InitialData.CapitalCity ? _data.Country(country).Capital : id;
            return _data.Map.ProvinceNames[Array.IndexOf(_data.Map.ProvinceIds, code)];
        }

        private string GrowthText(string country)
        {
            const double PerPercent = Million / 100;
            int growth = PopulationTable.GrowthForCountries(_data.Population, new[] { country })[0];
            return "%" + Html.Number(growth / PerPercent);
        }

        private long Population(int country)
        {
            return _data.Cities(country).Sum(city => _data.CityPopulation[city]);
        }

        private int Slots(int city)
        {
            return FacilityCommands.CitySlots(_data.Balance, _data.CityPopulation[city]);
        }
    }
}
