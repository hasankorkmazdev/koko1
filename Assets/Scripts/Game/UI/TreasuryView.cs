using System;
using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Üst bardaki Hazine'den açılan tam ekran: üstte bütün şehirlere yazılan vergi oranı, altında şehirlerin vergisi, çok verenden aza.
    // Kurallar docs/ECONOMY.md 1.2'dedir.
    public sealed class TreasuryView : WindowBase
    {
        private const string Separator = " · ";
        private const string ChangeArrow = " → ";
        private const string PerDay = " / gün";

        private static readonly Color Muted = UiColors.Hex("#B5AE92");

        private sealed class CityRow
        {
            public VisualElement Root;
            public Label Name;
            public Label State;
            public Label Income;
        }

        private readonly GameSession _session;
        private readonly Action _changed;
        private readonly TaxRateEditor _editor;
        private readonly Label _note;
        private readonly GameButton _allButton;
        private readonly Label _allLabel;
        private readonly Label _citiesTitle;
        private readonly VisualElement _cityList;
        private readonly List<CityTax> _cities = new List<CityTax>();
        private readonly List<CityRow> _rows = new List<CityRow>();

        public TreasuryView(VisualElement frame, GameSession session, Action changed)
            : base(frame, session, WindowKind.Screen, "HAZİNE")
        {
            _session = session;
            _changed = changed;
            SetIcon(session.Icons.CreateTreasuryIcon());

            VisualElement page = UiBuilder.VerticalScroll(Root, "gw-builder-scroll").contentContainer;
            VisualElement box = UiBuilder.Passive(page, "gw-energy-box");
            _editor = new TaxRateEditor(box, session, OnStep);
            _note = UiBuilder.Text(box, "", "gw-info-text", "gw-tax-note");
            _allButton = new GameButton(ButtonSize.Large, ButtonTone.Gold, OnApplyAll);
            _allButton.AddToClassList("gw-btn-bottom");
            box.Add(_allButton);
            _allLabel = _allButton.AddText("");

            _citiesTitle = UiBuilder.Text(page, "", "gw-resource-group", "gw-f-oswald-600");
            _cityList = UiBuilder.Passive(page, "gw-treasury-cities");
        }

        public void Open()
        {
            Show();
            Refresh();
            Debug.Log("GeoWarUi treasury open cities=" + _cities.Count);
        }

        // Gün bitince ve oran değişince çağrılır; her karede değil.
        protected override void RefreshContent()
        {
            TaxReport.CollectCities(_session.Definition, _session.World, _session.Player, _cities);
            if (_cities.Count > 0)
            {
                RefreshRate();
            }

            RefreshCities();
        }

        private void RefreshRate()
        {
            BalanceData balance = _session.Definition.Balance;
            int percent = SelectedPercent();
            int lowest = int.MaxValue;
            int highest = 0;
            int concessions = 0;
            long nowMilli = 0;
            long nextMilli = 0;
            foreach (CityTax city in _cities)
            {
                lowest = Math.Min(lowest, city.Percent);
                highest = Math.Max(highest, city.Percent);
                nowMilli += city.IncomeMilli;
                nextMilli += TaxCommands.DailyIncomeMilli(balance, city.People, percent);
                concessions += city.ConcessionDays > 0 ? 1 : 0;
            }

            _editor.Show(percent, lowest, highest, nowMilli, nextMilli);
            _citiesTitle.text = "ŞEHİRLER" + Separator + "TOPLAM " + NumberFormat.SignedAmount(nowMilli) + PerDay;

            Display(_note, concessions > 0);
            _note.text = "Taviz sürüyor: " + concessions + " şehirden vergi alınmaz.";

            // Düğme yalnızca kararlar şehirden şehre farklıyken gerekir; artı ve eksi zaten hepsine yazar.
            Display(_allButton, !TaxCommands.AllCitiesAt(_session.World, _session.Player, percent));
            _allLabel.text = "TÜM ŞEHİRLERE UYGULA" + Separator + "%" + percent;
        }

        private void RefreshCities()
        {
            while (_rows.Count < _cities.Count)
            {
                _rows.Add(AddRow());
            }

            for (int i = 0; i < _rows.Count; i++)
            {
                bool isUsed = i < _cities.Count;
                Display(_rows[i].Root, isUsed);
                if (isUsed)
                {
                    ShowCity(_rows[i], _cities[i]);
                }
            }
        }

        private CityRow AddRow()
        {
            VisualElement root = UiBuilder.Passive(_cityList, "gw-energy-plant");
            VisualElement text = UiBuilder.Passive(root, "gw-energy-plant-text");
            return new CityRow
            {
                Root = root,
                Name = UiBuilder.Text(text, "", "gw-energy-plant-name", "gw-f-700"),
                State = UiBuilder.Text(text, "", "gw-energy-plant-state"),
                Income = UiBuilder.Text(root, "", "gw-energy-plant-output", "gw-f-700")
            };
        }

        private void ShowCity(CityRow row, CityTax city)
        {
            bool isConceded = city.ConcessionDays > 0;
            row.Name.text = _session.Map.ProvinceNames[city.City];
            row.State.text = "Nüfus " + NumberFormat.Compact(city.People) + Separator + RateText(city, isConceded);
            row.State.style.color = isConceded ? UiColors.Warn : Muted;
            row.Income.text = NumberFormat.SignedAmount(city.IncomeMilli);
            row.Income.style.color = city.IncomeMilli > 0 ? UiColors.Good : Muted;
        }

        private static string RateText(CityTax city, bool isConceded)
        {
            if (isConceded)
            {
                return "Taviz, " + city.ConcessionDays + " gün";
            }

            string now = "Vergi %" + city.Percent;
            return city.NextPercent != city.Percent ? now + ChangeArrow + "%" + city.NextPercent : now;
        }

        // Ayarda görünen oran başkentin kararıdır; başkent elden çıktıysa en çok vergi veren şehrinki.
        private int SelectedPercent()
        {
            WorldState world = _session.World;
            int capital = world.CountryCapital[_session.Player];
            bool hasCapital = capital != WorldState.NoCity && world.CityOwner[capital] == _session.Player;
            return world.CityNextTaxPercent[hasCapital ? capital : _cities[0].City];
        }

        private static void Display(VisualElement element, bool visible)
        {
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void OnStep(bool isUp)
        {
            if (_cities.Count == 0)
            {
                return;
            }

            int current = SelectedPercent();
            int next = TaxCommands.Stepped(_session.Definition.Balance, current, isUp);
            if (next != current)
            {
                SetAll(next);
            }
        }

        private void OnApplyAll()
        {
            SetAll(SelectedPercent());
        }

        private void SetAll(int percent)
        {
            int changed = _session.SetAllTaxes(percent);
            if (changed > 0)
            {
                Debug.Log("GeoWarUi treasury percent=" + percent + " cities=" + changed);
                Refresh();
                _changed();
            }
        }
    }
}
