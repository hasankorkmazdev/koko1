using System;
using GeoWar.Simulation;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Birlikler tablosunun bir satırı: simge, altında dayanıklılık barı ve ekipman doluluğu; ad, gücü ve sağda konumu. Gün bitince yalnızca yazıları ve barı yenilenir. Satıra dokununca birliğin terhis penceresi açılır.
    public sealed class UnitRow
    {
        private const int PercentDivisor = 10;
        private const string ScoreClass = "gw-unit-line-score";
        private const string PlaceClass = "gw-unit-line-place";
        private const string OpenClass = "gw-unit-line-open";
        private const string OpenIcon = "back";

        private readonly GameSession _session;
        private readonly MilitaryUnit _unit;
        private readonly EnduranceBar _endurance;
        private readonly Label _place;
        private readonly Label _attack;
        private readonly Label _defense;
        private readonly Label _fill;

        public UnitRow(VisualElement parent, GameSession session, MilitaryUnit unit, Action open)
        {
            _session = session;
            _unit = unit;
            MetalPanel row = new MetalPanel().WithGradient(UiColors.Well, UiColors.Well).WithClick(open);
            row.AddToClassList("gw-table-row");
            parent.Add(row);

            VisualElement emblem = UiBuilder.Passive(row, "gw-unit-line-emblem");
            VisualElement icon = session.Icons.CreateUnitIcon(unit.Template.Icon, unit.Template.Color);
            icon.AddToClassList("gw-unit-line-icon");
            emblem.Add(icon);
            _endurance = new EnduranceBar(icon);
            _fill = UiBuilder.Text(emblem, "", "gw-unit-line-fill", "gw-f-600");

            UiBuilder.Text(row, session.UnitTitle(unit), "gw-table-name", "gw-unit-line-name", "gw-f-600");
            _attack = UiBuilder.Text(row, "", "gw-table-value", ScoreClass, "gw-f-600");
            _defense = UiBuilder.Text(row, "", "gw-table-value", ScoreClass, "gw-f-600");
            _place = UiBuilder.Text(row, "", "gw-table-value", PlaceClass);
            var chevron = new IconElement(session.Icons.Get(OpenIcon), UiColors.Text, FactoryRow.IconStroke);
            chevron.AddToClassList(OpenClass);
            row.Add(chevron);
            Refresh();
        }

        // Başlığın sütunları satırınkilerle aynı genişliktedir.
        public static VisualElement AddHeader(VisualElement parent)
        {
            VisualElement header = ResourceRow.AddHeader(parent, "Birlik", "Saldırı", "Savunma", "Konum");
            header[1].AddToClassList(ScoreClass);
            header[2].AddToClassList(ScoreClass);
            header[3].AddToClassList(PlaceClass);
            UiBuilder.Passive(header, OpenClass);
            return header;
        }

        public void Refresh()
        {
            UnitStats stats = _session.Military.StatsOf(_unit);
            int fill = _session.Military.FillPermille(_unit);
            _endurance.Show(BattleText.EndurancePercent(_unit));
            _place.text = Place();
            _place.style.color = _unit.Battle != null ? UiColors.Warn : _unit.TrainingDays > 0 ? UiColors.Gold : UnitUiParts.Muted;
            _attack.text = UnitUiParts.Score(stats.AttackMilli);
            _defense.text = UnitUiParts.Score(stats.DefenseMilli);
            _fill.text = "%" + fill / PercentDivisor;
            _fill.style.color = fill < EconomyDefinition.Permille ? UiColors.Warn : UiColors.Good;
        }

        // Konum sütunu dardır: şehir üstte, kalan süre altta yazar.
        private string Place()
        {
            string[] cities = _session.Map.ProvinceNames;
            if (_unit.March != null)
            {
                return cities[_unit.March.Target] + " yolunda\n" + UnitMarchCommands.DaysLeft(_session.World, _session.Player, _unit.March) + " gün";
            }

            if (_unit.Battle != null)
            {
                return cities[_unit.Battle.City] + " savaşında";
            }

            return _unit.TrainingDays > 0 ? cities[_unit.City] + "\neğitim " + _unit.TrainingDays + " gün" : cities[_unit.City];
        }
    }
}
