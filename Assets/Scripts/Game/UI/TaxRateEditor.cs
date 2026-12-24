using System;
using GeoWar.Simulation;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Vergi oranı ayarı: eksi ve artı düğmeleri, terazi, gelir ve memnuniyet etkisi. Şehrin vergi penceresi ve Hazine ekranı kullanır.
    public sealed class TaxRateEditor
    {
        private const int PercentDivisor = 10;
        private const string MinusSign = "−";
        private const string PlusSign = "+";
        private const string ChangeArrow = " → ";

        private readonly GameSession _session;
        private readonly Label _schedule;
        private readonly Label _rate;
        private readonly TaxScale _scale;
        private readonly GameButton _minus;
        private readonly GameButton _plus;
        private readonly Label _income;
        private readonly Label _penalty;

        // onStep: artıda true, ekside false.
        public TaxRateEditor(VisualElement parent, GameSession session, Action<bool> onStep)
        {
            _session = session;
            _schedule = UiBuilder.Text(parent, "", "gw-info-text", "gw-muted", "gw-tax-schedule");

            VisualElement stepper = UiBuilder.Passive(parent, "gw-tax-stepper");
            _minus = AddStepButton(stepper, MinusSign, () => onStep(false));
            _rate = UiBuilder.Text(stepper, "", "gw-tax-rate", "gw-f-oswald-700");
            _plus = AddStepButton(stepper, PlusSign, () => onStep(true));

            _scale = new TaxScale(parent, session.Icons);
            VisualElement effects = UiBuilder.Passive(parent, "gw-tax-effects");
            _income = AddEffect(effects, "Günlük gelir");
            _penalty = AddEffect(effects, "Memnuniyet etkisi");
        }

        // percent seçilen orandır; lowest ve highest gösterilen şehirlerde bugün uygulanan oranların uçlarıdır.
        public void Show(int percent, int lowest, int highest, long nowMilli, long nextMilli)
        {
            BalanceData balance = _session.Definition.Balance;
            bool isChanging = lowest != percent || highest != percent;
            string now = lowest == highest ? "%" + lowest : "%" + lowest + "–" + highest;

            _schedule.text = "Şu an " + now + " · Yeni oranın başlangıcı: 1 " + _session.Ui.Months[0] + " " + TaxCommands.NextChangeYear(_session.World);
            _rate.text = "%" + percent;
            _scale.Show(TaxCommands.ScaleTiltPermille(balance, percent));
            _minus.SetAvailable(percent > 0);
            _plus.SetAvailable(percent < balance.TaxMaxPercent);

            _income.text = Change(NumberFormat.Amount(nowMilli), NumberFormat.Amount(nextMilli), isChanging);
            _penalty.text = Change(PenaltyText(balance, highest), PenaltyText(balance, percent), isChanging);
            _penalty.style.color = percent > 0 ? UiColors.Warn : UiColors.Text;
        }

        private static GameButton AddStepButton(VisualElement parent, string text, Action onClick)
        {
            var button = new GameButton(ButtonSize.Large, ButtonTone.Metal, onClick);
            button.AddToClassList("gw-tax-step");
            button.AddText(text);
            parent.Add(button);
            return button;
        }

        // Kefesinin altında durur: solda gelir, sağda memnuniyet.
        private static Label AddEffect(VisualElement parent, string caption)
        {
            VisualElement box = UiBuilder.Passive(parent, "gw-tax-effect");
            UiBuilder.Text(box, caption, "gw-stat-caption");
            return UiBuilder.Text(box, "", "gw-tax-effect-value", "gw-f-700");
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
    }
}
