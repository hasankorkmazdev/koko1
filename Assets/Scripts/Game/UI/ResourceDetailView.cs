using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Kaynak kartına dokununca açılan pencere: kaynağın bilgileri ve hangi şehirde ne kadar üretildiği.
    public sealed class ResourceDetailView : WindowBase
    {
        private const string ListSeparator = ", ";
        private const string NoteSeparator = " · ";
        private const int NoResource = -1;
        private const int FirstLevel = 1;

        private static readonly Color Muted = UiColors.Hex("#B5AE92");

        private sealed class Row
        {
            public VisualElement Root;
            public Label City;
            public Label Note;
            public Label Amount;
        }

        private readonly GameSession _session;
        private readonly FacilityText _text;
        private readonly ScrollView _scroll;
        private readonly ResourceStats _stats;
        private readonly Label _price;
        private readonly ResourceAdviceParts _advice;
        private readonly VisualElement _makes;
        private readonly Label _uses;
        private readonly Label _citiesTitle;
        private readonly Label _noCities;
        private readonly VisualElement _cities;
        private readonly List<Row> _rows = new List<Row>();
        private readonly List<CityProduction> _production = new List<CityProduction>();
        private readonly List<int> _recipes = new List<int>();

        private int _resource = NoResource;

        public ResourceDetailView(VisualElement frame, GameSession session, System.Action<int, Advice> act)
            : base(frame, session, WindowKind.Popup, "", "gw-info")
        {
            _session = session;
            _text = new FacilityText(session);

            _scroll = UiBuilder.VerticalScroll(Root, "gw-resource-scroll");
            VisualElement content = _scroll.contentContainer;

            _stats = new ResourceStats(content, session);
            _price = UiBuilder.Text(content, "", "gw-resource-outlook", "gw-f-courier-700");
            _advice = new ResourceAdviceParts(content, session, act);

            UiBuilder.Text(content, "Nasıl üretilir", "gw-resource-group", "gw-f-oswald-600");
            _makes = UiBuilder.Passive(content, "gw-info-makes");

            UiBuilder.Text(content, "Nerede kullanılır", "gw-resource-group", "gw-f-oswald-600");
            _uses = UiBuilder.Text(content, "", "gw-info-text");

            _citiesTitle = UiBuilder.Text(content, "", "gw-resource-group", "gw-f-oswald-600");
            _noCities = UiBuilder.Text(content, "Hiçbir şehirde üretilmiyor.", "gw-info-text", "gw-muted");
            _cities = UiBuilder.Passive(content, "gw-info-cities");
        }

        public void Open(int resource)
        {
            _resource = resource;
            Show();
            _scroll.scrollOffset = Vector2.zero;

            ShowResourceTitle(resource);

            BuildMakers();
            RefreshUses();
            Refresh();
            Debug.Log("GeoWarUi resource detail=" + _session.Definition.ResourceKeys[resource]);
        }

        protected override void OnClosing()
        {
            _resource = NoResource;
        }

        // Gün bitince çağrılır; her karede değil.
        protected override void RefreshContent()
        {
            _stats.Refresh(_resource);
            _price.text = "Piyasa fiyatı " + NumberFormat.Amount(_session.World.PriceMilli[_resource])
                + NoteSeparator + "Taban " + NumberFormat.Amount(_session.Definition.BasePriceMilli[_resource]);
            _advice.Refresh(_resource);
            RefreshCities();
        }

        // Kaynağı üreten her reçete: üstte tesisin adı, altında üretim satırı. Miktarlar seviye 1 ve normal yatak içindir.
        private void BuildMakers()
        {
            _makes.Clear();
            EconomyDefinition definition = _session.Definition;
            ProductionReport.CollectMakers(definition, _resource, _recipes);
            if (_recipes.Count == 0)
            {
                UiBuilder.Text(_makes, "Üretilmiyor, pazardan alınır.", "gw-info-text");
                return;
            }

            foreach (int recipe in _recipes)
            {
                int building = definition.RecipeBuilding[recipe];
                UiBuilder.Text(_makes, _session.BuildingViews[building].Name, "gw-info-text", "gw-muted");
                new RecipeLine(_makes, _session, _text).ShowRecipe(building, recipe, FirstLevel, EconomyDefinition.Permille);
            }
        }

        private void RefreshUses()
        {
            EconomyDefinition definition = _session.Definition;
            var names = new List<string>();

            ProductionReport.CollectUsers(definition, _resource, _recipes);
            foreach (int recipe in _recipes)
            {
                names.Add(definition.Kinds[recipe] == RecipeKind.Energy
                    ? _session.BuildingViews[definition.RecipeBuilding[recipe]].Name
                    : _session.ResourceViews[definition.OutputResource[definition.OutputStart[recipe]]].Name);
            }

            if (ProductionReport.IsPeopleNeed(definition, _resource))
            {
                names.Add("Halk tüketimi");
            }

            if (ProductionReport.IsArmyNeed(definition, _resource))
            {
                names.Add("Ordu tüketimi");
            }

            if (ProductionReport.IsUnitEquipment(_session.Military, _resource))
            {
                names.Add("Birlik konuşlandırma");
            }

            if (ProductionReport.IsFactoryUpkeep(definition, _resource))
            {
                names.Add("Fabrika bakımı");
            }

            if (ProductionReport.IsBuildMaterial(definition, _resource))
            {
                names.Add("Tesis inşaatı");
            }

            bool unused = names.Count == 0;
            _uses.text = unused ? "Hiçbir yerde kullanılmıyor." : string.Join(ListSeparator, names);
            _uses.style.color = unused ? UiColors.Warn : UiColors.Text;
        }

        private void RefreshCities()
        {
            ProductionReport.CollectCities(_session.Definition, _session.World, _session.Player, _resource, _production);

            int count = _production.Count;
            _citiesTitle.text = "Üretilen şehirler (" + count + ")" + NoteSeparator + "günlük";
            _noCities.style.display = count == 0 ? DisplayStyle.Flex : DisplayStyle.None;

            while (_rows.Count < count)
            {
                _rows.Add(MakeRow());
            }

            for (int i = 0; i < _rows.Count; i++)
            {
                bool used = i < count;
                _rows[i].Root.style.display = used ? DisplayStyle.Flex : DisplayStyle.None;
                if (used)
                {
                    FillRow(_rows[i], _production[i]);
                }
            }
        }

        private Row MakeRow()
        {
            VisualElement root = UiBuilder.Passive(_cities, "gw-info-row");
            VisualElement text = UiBuilder.Passive(root, "gw-info-row-text");
            return new Row
            {
                Root = root,
                City = UiBuilder.Text(text, "", "gw-info-city", "gw-f-600"),
                Note = UiBuilder.Text(text, "", "gw-info-note"),
                Amount = UiBuilder.Text(root, "", "gw-info-amount", "gw-f-700")
            };
        }

        private void FillRow(Row row, CityProduction production)
        {
            row.City.text = _session.Map.ProvinceNames[production.City];
            row.Note.text = NoteText(production);
            row.Note.style.color = production.Stopped > 0 ? UiColors.Warn : Muted;

            bool producing = production.ProducedMilli > 0;
            row.Amount.text = producing ? NumberFormat.SignedAmount(production.ProducedMilli) : "0";
            row.Amount.style.color = producing ? UiColors.Good : Muted;
        }

        private static string NoteText(CityProduction production)
        {
            var parts = new List<string>();
            if (production.Working > 0)
            {
                parts.Add(production.Working + " tesis");
            }

            if (production.Stopped > 0)
            {
                parts.Add(production.Stopped + " durdu");
            }

            if (production.Upgrading > 0)
            {
                parts.Add(production.Upgrading + " AR-GE'de");
            }

            if (production.Building > 0)
            {
                parts.Add(production.Building + " inşaatta");
            }

            if (production.Demolishing > 0)
            {
                parts.Add(production.Demolishing + " yıkılıyor");
            }

            return string.Join(NoteSeparator, parts);
        }
    }
}
