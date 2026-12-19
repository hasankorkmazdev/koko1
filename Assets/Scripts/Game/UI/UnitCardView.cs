using GeoWar.Simulation;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Kurulmuş birliğin kartı: simge, ad, skorlar, ekipman ve kalan eğitim. Gün bitince yalnızca yazıları yenilenir.
    public sealed class UnitCardView
    {
        private const int PercentDivisor = 10;

        public readonly MetalPanel Card;

        private readonly GameSession _session;
        private readonly MilitaryUnit _unit;
        private readonly Label _city;
        private readonly Label _attack;
        private readonly Label _defense;
        private readonly Label _fill;
        private readonly Label _training;

        public UnitCardView(GameSession session, MilitaryUnit unit)
        {
            _session = session;
            _unit = unit;
            Card = UnitUiParts.NewCard(null);
            Card.AddToClassList("gw-unit-card-tall");
            UnitUiParts.AddCardIcon(session, Card, unit.Template.Icon);
            UiBuilder.Text(Card, session.UnitTitle(unit), "gw-unit-card-name", "gw-f-600");
            _city = UiBuilder.Text(Card, "", "gw-unit-card-sub");
            VisualElement scores = UiBuilder.Passive(Card, "gw-unit-card-scores");
            _attack = UnitUiParts.AddScore(session, scores, "swords");
            _defense = UnitUiParts.AddScore(session, scores, "shield");
            _fill = UiBuilder.Text(Card, "", "gw-unit-card-fill");
            _training = UiBuilder.Text(Card, "", "gw-unit-card-training", "gw-f-600");
            Refresh();
        }

        public void Refresh()
        {
            _city.text = _unit.March == null
                ? _session.Map.ProvinceNames[_unit.City]
                : _session.Map.ProvinceNames[_unit.March.Target] + " yolunda";
            UnitStats stats = _session.Military.StatsOf(_unit);
            int fill = _session.Military.FillPermille(_unit);
            _attack.text = UnitUiParts.Score(stats.AttackMilli);
            _defense.text = UnitUiParts.Score(stats.DefenseMilli);
            _fill.text = "Ekipman %" + fill / PercentDivisor;
            _fill.style.color = fill < EconomyDefinition.Permille ? UiColors.Warn : UiColors.Good;
            _training.text = _unit.TrainingDays > 0 ? "Eğitim " + _unit.TrainingDays + " gün" : "";
        }
    }
}
