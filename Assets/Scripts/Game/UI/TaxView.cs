using System;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // İl panelindeki vergi kutusundan açılan pencere: docs/ECONOMY.md 1.2.
    // Seçilen oran 1 Ocak'ta yürürlüğe girer; o güne kadar değiştirilebilir. Tek düğme aynı oranı tüm şehirlere yazar.
    // Ülkenin tamamı Hazine ekranından ayarlanır (TreasuryView).
    public sealed class TaxView : WindowBase
    {
        private readonly GameSession _session;
        private readonly Action _changed;
        private readonly TaxRateEditor _editor;
        private readonly Label _note;
        private readonly GameButton _allButton;
        private readonly Label _allLabel;

        private int _city = WorldState.NoCity;

        public TaxView(VisualElement frame, GameSession session, Action changed)
            : base(frame, session, WindowKind.Popup, "VERGİ", "gw-tax")
        {
            _session = session;
            _changed = changed;
            SetIcon(session.Icons.CreateMoneyIcon());

            VisualElement body = UiBuilder.Passive(Root, "gw-tax-body");
            _editor = new TaxRateEditor(body, session, OnStep);
            _note = UiBuilder.Text(body, "", "gw-info-text", "gw-tax-note");

            _allButton = new GameButton(ButtonSize.Large, ButtonTone.Gold, OnApplyAll);
            _allButton.AddToClassList("gw-btn-bottom");
            body.Add(_allButton);
            _allLabel = _allButton.AddText("");
        }

        public void Open(int city)
        {
            _city = city;
            SetSubtitle(_session.Map.ProvinceNames[city]);
            Show();
            Refresh();
            Debug.Log("GeoWarUi tax open city=" + _session.Map.ProvinceIds[city]);
        }

        protected override void OnClosing()
        {
            _city = WorldState.NoCity;
        }

        // Gün bitince ve oran değişince çağrılır; her karede değil.
        protected override void RefreshContent()
        {
            WorldState world = _session.World;
            BalanceData balance = _session.Definition.Balance;
            int percent = world.CityNextTaxPercent[_city];

            // Tavizli şehirden vergi alınmaz.
            int effective = TaxCommands.EffectivePercent(world, _city);
            long people = world.Population[_city];
            _editor.Show(percent, effective, effective, TaxCommands.DailyIncomeMilli(balance, people, effective), TaxCommands.DailyIncomeMilli(balance, people, percent));

            int concession = world.CityConcessionDays[_city];
            _note.style.display = concession > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _note.text = "Taviz sürüyor: " + concession + " gün bu şehirden vergi alınmaz.";

            bool isApplied = TaxCommands.AllCitiesAt(world, _session.Player, percent);
            _allButton.SetAvailable(!isApplied);
            _allLabel.text = (isApplied ? "TÜM ŞEHİRLER %" : "TÜM ŞEHİRLERE UYGULA · %") + percent;
        }

        private void OnStep(bool isUp)
        {
            int current = _session.World.CityNextTaxPercent[_city];
            int next = TaxCommands.Stepped(_session.Definition.Balance, current, isUp);
            if (next != current && _session.SetCityTax(_city, next))
            {
                Debug.Log("GeoWarUi tax city=" + _session.Map.ProvinceIds[_city] + " percent=" + next);
                Refresh();
                _changed();
            }
        }

        private void OnApplyAll()
        {
            int percent = _session.World.CityNextTaxPercent[_city];
            int changed = _session.SetAllTaxes(percent);
            if (changed > 0)
            {
                Debug.Log("GeoWarUi tax all percent=" + percent + " cities=" + changed);
                Refresh();
                _changed();
            }
        }
    }
}
