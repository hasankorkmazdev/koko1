using System;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // İl panelindeki vergi kutusundan açılan pencere: docs/ECONOMY.md 1.2.
    // Seçilen oran 1 Ocak'ta yürürlüğe girer; o güne kadar değiştirilebilir. Tek düğme aynı oranı tüm şehirlere yazar,
    // büyük ülkede şehirler tek tek ayarlanmaz.
    public sealed class TaxView : WindowBase
    {
        private const int PercentDivisor = 10;
        private const string MinusSign = "−";
        private const string PlusSign = "+";
        private const string ChangeArrow = " → ";

        private static readonly Color Muted = UiColors.Hex("#B5AE92");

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
            int effective = TaxCommands.EffectivePercent(world, _city);

            _schedule.text = "Şu an %" + effective + " · Yeni oranın başlangıcı: 1 " + _session.Ui.Months[0] + " " + TaxCommands.NextChangeYear(world);
            _rate.text = "%" + percent;
            _scale.Show(TaxCommands.ScaleTiltPermille(balance, percent));
            _minusLabel.style.color = percent > 0 ? UiColors.Text : Muted;
            _plusLabel.style.color = percent < balance.TaxMaxPercent ? UiColors.Text : Muted;

            long people = world.Population[_city];
            _income.text = Change(
                NumberFormat.Amount(TaxCommands.DailyIncomeMilli(balance, people, effective)),
                NumberFormat.Amount(TaxCommands.DailyIncomeMilli(balance, people, percent)),
                effective != percent);
            _penalty.text = Change(PenaltyText(balance, effective), PenaltyText(balance, percent), effective != percent);
            _penalty.style.color = percent > 0 ? UiColors.Warn : UiColors.Text;

            int concessionDays = world.CityConcessionDays[_city];
            _note.style.display = concessionDays > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _note.text = "Taviz sürüyor: " + concessionDays + " gün bu şehirden vergi alınmaz.";

            bool isApplied = TaxCommands.AllCitiesAt(world, _session.Player, percent);
            UiBuilder.ApplyGold(_allButton, !isApplied);
            _allLabel.style.color = isApplied ? Muted : UiColors.DarkText;
            _allLabel.text = (isApplied ? "TÜM ŞEHİRLER %" : "TÜM ŞEHİRLERE UYGULA · %") + percent;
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
