using System;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // İl panelindeki vergi kutusundan veya üst bardaki Hazine'den açılan pencere: docs/ECONOMY.md 1.2.
    // Seçilen oran 1 Ocak'ta yürürlüğe girer; o güne kadar değiştirilebilir. Tek düğme aynı oranı tüm şehirlere yazar,
    // büyük ülkede şehirler tek tek ayarlanmaz. Hazine'den açılınca oran doğrudan tüm şehirlere yazılır.
    public sealed class TaxView : WindowBase
    {
        private const int PercentDivisor = 10;
        private const string MinusSign = "−";
        private const string PlusSign = "+";
        private const string ChangeArrow = " → ";

        private static readonly Color Muted = UiColors.Hex("#B5AE92");

        // Gösterilen şehirlerin vergi toplamı: şehir modunda tek şehir, ülke modunda oyuncunun tüm şehirleri.
        private struct Totals
        {
            public long NowMilli;
            public long NextMilli;
            public int Lowest;
            public int Highest;
            public int ConcessionCities;
            public int ConcessionDays;
        }

        private readonly GameSession _session;
        private readonly Action _changed;
        private readonly Label _schedule;
        private readonly Label _rate;
        private readonly TaxScale _scale;
        private readonly Label _minusLabel;
        private readonly Label _plusLabel;
        private readonly Label _income;
        private readonly Label _penalty;
        private readonly Label _note;
        private readonly MetalPanel _allButton;
        private readonly Label _allLabel;

        private int _city = WorldState.NoCity;
        private bool _isCountry;

        public TaxView(VisualElement frame, GameSession session, Action changed)
            : base(frame, session, WindowKind.Popup, "VERGİ", "gw-tax")
        {
            _session = session;
            _changed = changed;
            SetIcon(session.Icons.CreateMoneyIcon());

            VisualElement body = UiBuilder.Passive(Root, "gw-tax-body");
            _schedule = UiBuilder.Text(body, "", "gw-info-text", "gw-muted", "gw-tax-schedule");

            VisualElement stepper = UiBuilder.Passive(body, "gw-tax-stepper");
            _minusLabel = AddStepButton(stepper, MinusSign, false);
            _rate = UiBuilder.Text(stepper, "", "gw-tax-rate", "gw-f-oswald-700");
            _plusLabel = AddStepButton(stepper, PlusSign, true);

            _scale = new TaxScale(body, session.Icons);
            VisualElement effects = UiBuilder.Passive(body, "gw-tax-effects");
            _income = AddEffect(effects, "Günlük gelir");
            _penalty = AddEffect(effects, "Memnuniyet etkisi");
            _note = UiBuilder.Text(body, "", "gw-info-text", "gw-tax-note");

            _allButton = UiBuilder.GoldButton().WithClick(OnApplyAll);
            _allButton.AddToClassList("gw-tax-all");
            body.Add(_allButton);
            _allLabel = UiBuilder.Text(_allButton, "", "gw-f-oswald-700");
        }

        private Label AddStepButton(VisualElement parent, string text, bool isUp)
        {
            MetalPanel button = UiBuilder.MetalButton().WithClick(() => OnStep(isUp));
            button.AddToClassList("gw-tax-step");
            parent.Add(button);
            return UiBuilder.Text(button, text, "gw-f-oswald-700");
        }

        // Kefesinin altında durur: solda gelir, sağda memnuniyet.
        private static Label AddEffect(VisualElement parent, string caption)
        {
            VisualElement box = UiBuilder.Passive(parent, "gw-tax-effect");
            UiBuilder.Text(box, caption, "gw-stat-caption");
            return UiBuilder.Text(box, "", "gw-tax-effect-value", "gw-f-700");
        }

        public bool IsCountry
        {
            get { return _isCountry; }
        }

        public void Open(int city)
        {
            _city = city;
            _isCountry = false;
            SetSubtitle(_session.Map.ProvinceNames[city]);
            Show();
            Refresh();
            Debug.Log("GeoWarUi tax open city=" + _session.Map.ProvinceIds[city]);
        }

        public void OpenCountry()
        {
            _city = WorldState.NoCity;
            _isCountry = true;
            SetSubtitle("Tüm şehirler");
            Show();
            Refresh();
            Debug.Log("GeoWarUi tax open country");
        }

        protected override void OnClosing()
        {
            _city = WorldState.NoCity;
            _isCountry = false;
        }

        // Gün bitince ve oran değişince çağrılır; her karede değil.
        protected override void RefreshContent()
        {
            WorldState world = _session.World;
            BalanceData balance = _session.Definition.Balance;
            int percent = world.CityNextTaxPercent[ReferenceCity()];
            Totals totals = Sum(percent);
            bool isChanging = totals.Lowest != percent || totals.Highest != percent;
            string now = totals.Lowest == totals.Highest ? "%" + totals.Lowest : "%" + totals.Lowest + "–" + totals.Highest;

            _schedule.text = "Şu an " + now + " · Yeni oranın başlangıcı: 1 " + _session.Ui.Months[0] + " " + TaxCommands.NextChangeYear(world);
            _rate.text = "%" + percent;
            _scale.Show(TaxCommands.ScaleTiltPermille(balance, percent));
            _minusLabel.style.color = percent > 0 ? UiColors.Text : Muted;
            _plusLabel.style.color = percent < balance.TaxMaxPercent ? UiColors.Text : Muted;

            _income.text = Change(NumberFormat.Amount(totals.NowMilli), NumberFormat.Amount(totals.NextMilli), isChanging);
            _penalty.text = Change(PenaltyText(balance, totals.Highest), PenaltyText(balance, percent), isChanging);
            _penalty.style.color = percent > 0 ? UiColors.Warn : UiColors.Text;

            _note.style.display = totals.ConcessionCities > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _note.text = _isCountry
                ? "Taviz sürüyor: " + totals.ConcessionCities + " şehirden vergi alınmaz."
                : "Taviz sürüyor: " + totals.ConcessionDays + " gün bu şehirden vergi alınmaz.";

            bool isApplied = TaxCommands.AllCitiesAt(world, _session.Player, percent);
            UiBuilder.ApplyGold(_allButton, !isApplied);
            _allLabel.style.color = isApplied ? Muted : UiColors.DarkText;
            _allLabel.text = (isApplied ? "TÜM ŞEHİRLER %" : "TÜM ŞEHİRLERE UYGULA · %") + percent;
        }

        // Oranı gösterilen şehir: şehir modunda seçili şehir, ülke modunda başkent; başkent elden çıktıysa ilk şehir.
        private int ReferenceCity()
        {
            if (!_isCountry)
            {
                return _city;
            }

            WorldState world = _session.World;
            int player = _session.Player;
            int capital = world.CountryCapital[player];
            if (capital != WorldState.NoCity && world.CityOwner[capital] == player)
            {
                return capital;
            }

            return world.CountryCities[world.CountryCityStart[player]];
        }

        private Totals Sum(int percent)
        {
            var totals = new Totals { Lowest = int.MaxValue };
            if (!_isCountry)
            {
                AddCity(_city, percent, ref totals);
                return totals;
            }

            WorldState world = _session.World;
            int player = _session.Player;
            for (int i = world.CountryCityStart[player]; i < world.CountryCityStart[player + 1]; i++)
            {
                int city = world.CountryCities[i];
                if (world.CityOwner[city] == player)
                {
                    AddCity(city, percent, ref totals);
                }
            }

            return totals;
        }

        // Tavizli şehirden vergi alınmaz; yeni oran da o gün gelir getirmez.
        private void AddCity(int city, int percent, ref Totals totals)
        {
            WorldState world = _session.World;
            BalanceData balance = _session.Definition.Balance;
            int effective = TaxCommands.EffectivePercent(world, city);
            long people = world.Population[city];
            totals.NowMilli += TaxCommands.DailyIncomeMilli(balance, people, effective);
            totals.NextMilli += TaxCommands.DailyIncomeMilli(balance, people, percent);
            totals.Lowest = Math.Min(totals.Lowest, effective);
            totals.Highest = Math.Max(totals.Highest, effective);
            int concession = world.CityConcessionDays[city];
            if (concession > 0)
            {
                totals.ConcessionCities++;
                totals.ConcessionDays = Math.Max(totals.ConcessionDays, concession);
            }
        }

        private static string Change(string now, string next, bool isChanging)
        {
            return isChanging ? now + ChangeArrow + next : now;
        }

        private static string PenaltyText(BalanceData balance, int percent)
        {
            int penalty = TaxCommands.SatisfactionPenaltyPermille(balance, percent) / PercentDivisor;
            return penalty > 0 ? MinusSign + "%" + penalty : "%0";
        }

        private void OnStep(bool isUp)
        {
            int current = _session.World.CityNextTaxPercent[ReferenceCity()];
            int next = TaxCommands.Stepped(_session.Definition.Balance, current, isUp);
            if (next == current)
            {
                return;
            }

            bool changed = _isCountry ? _session.SetAllTaxes(next) > 0 : _session.SetCityTax(_city, next);
            if (changed)
            {
                Debug.Log("GeoWarUi tax " + (_isCountry ? "country" : "city=" + _session.Map.ProvinceIds[_city]) + " percent=" + next);
                Refresh();
                _changed();
            }
        }

        private void OnApplyAll()
        {
            int percent = _session.World.CityNextTaxPercent[ReferenceCity()];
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
