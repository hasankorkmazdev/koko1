using GeoWar.Simulation;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Birlikler tablosunun bir satırı: simge, ad, yeri, gücü ve ekipman doluluğu. Gün bitince yalnızca yazıları yenilenir.
    public sealed class UnitRow
    {
        private const int PercentDivisor = 10;

        private readonly GameSession _session;
        private readonly MilitaryUnit _unit;
        private readonly Label _place;
        private readonly Label _attack;
        private readonly Label _defense;
        private readonly Label _fill;

        public UnitRow(VisualElement parent, GameSession session, MilitaryUnit unit)
        {
            _session = session;
            _unit = unit;
            MetalPanel row = new MetalPanel().WithGradient(UiColors.Well, UiColors.Well);
            row.AddToClassList("gw-table-row");
            parent.Add(row);

            VisualElement icon = session.Icons.CreateUnitIcon(unit.Template.Icon);
            icon.AddToClassList("gw-unit-line-icon");
            row.Add(icon);
            VisualElement text = UiBuilder.Passive(row, "gw-unit-line-text");
            UiBuilder.Text(text, session.UnitTitle(unit), "gw-table-name", "gw-f-600");
            _place = UiBuilder.Text(text, "", "gw-unit-line-place");
            _attack = UiBuilder.Text(row, "", "gw-table-value", "gw-f-600");
            _defense = UiBuilder.Text(row, "", "gw-table-value", "gw-f-600");
            _fill = UiBuilder.Text(row, "", "gw-table-value", "gw-f-600");
            Refresh();
        }

        public void Refresh()
        {
            UnitStats stats = _session.Military.StatsOf(_unit);
            int fill = _session.Military.FillPermille(_unit);
            _place.text = Place();
            _place.style.color = _unit.Battle != null ? UiColors.Warn : _unit.TrainingDays > 0 ? UiColors.Gold : UnitUiParts.Muted;
            _attack.text = UnitUiParts.Score(stats.AttackMilli);
            _defense.text = UnitUiParts.Score(stats.DefenseMilli);
            _fill.text = "%" + fill / PercentDivisor;
            _fill.style.color = fill < EconomyDefinition.Permille ? UiColors.Warn : UiColors.Good;
        }

        private string Place()
        {
            string[] cities = _session.Map.ProvinceNames;
            if (_unit.March != null)
            {
                return cities[_unit.March.Target] + " yolunda · " + UnitMarchCommands.DaysLeft(_session.World, _session.Player, _unit.March) + " gün";
            }

            if (_unit.Battle != null)
            {
                return cities[_unit.Battle.City] + " savaşında · dayanıklılık %" + BattleText.EndurancePercent(_unit);
            }

            string endurance = BattleText.Endurance(_unit);
            return _unit.TrainingDays > 0 ? cities[_unit.City] + " · eğitim " + _unit.TrainingDays + " gün"
                : endurance.Length > 0 ? cities[_unit.City] + " · dayanıklılık " + endurance
                : cities[_unit.City];
        }
    }
}
