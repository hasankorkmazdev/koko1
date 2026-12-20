using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Haritadaki birlik kutusuna dokununca haritanın solunda açılan ince tablo: o şehirdeki veya o yürüyüşteki birlikler.
    // Satıra dokununca birlik seçilir; harita açık kalır ve seçili birlikler için haritadan hedef şehir seçilir.
    public sealed class CityUnitsView : WindowBase
    {
        private const float RowHeight = 30f;

        // Daha çok satır kaydırılarak görülür.
        private const int MaxVisibleRows = 10;

        // Satırın sağında durur; ne işe yarayacağı henüz belirlenmedi, satırın kendisi gibi birliği seçer.
        private const string MoreText = "···";

        private const string HeaderIcon = "infantry";
        private const string BattleIcon = "swords";
        private const float BattleIconStroke = 2.6f;

        private const string SelectedClass = "gw-units-line-on";

        // Tablonun haritanın solundan kapladığı genişlik; GeoWar.uss içindeki gw-units-table ölçüsüyle aynıdır.
        public const float CoveredWidth = 184f;

        private sealed class Row
        {
            public MilitaryUnit Unit;
            public MetalPanel Box;
            public VisualElement Battle;
            public Label Endurance;
        }

        private readonly GameSession _session;
        private readonly Label _sub;
        private readonly MetalPanel _head;
        private readonly ScrollView _list;
        private readonly List<Row> _rows = new List<Row>();
        private readonly HashSet<MilitaryUnit> _selected = new HashSet<MilitaryUnit>();

        private readonly System.Action _selectionChanged;
        private int _city;

        // Şehirde duran birlikler listelenirken null.
        private UnitMarch _march;

        // Tablo kapanınca da seçim boşalır ve selectionChanged çağrılır.
        public CityUnitsView(VisualElement frame, GameSession session, System.Action selectionChanged)
            : base(frame, session, WindowKind.Side, "BİRLİKLER", "gw-units-table")
        {
            _session = session;
            _selectionChanged = selectionChanged;
            SetIcon(session.Icons.CreateUnitIcon(HeaderIcon));

            _sub = UiBuilder.Text(Root, "", "gw-units-sub");

            _head = AddLine(Root, ToggleAll);
            _head.AddToClassList("gw-units-head");
            UiBuilder.Text(_head, "Tümünü seç", "gw-units-name", "gw-f-600");

            _list = UiBuilder.VerticalScroll(Root, "gw-units-list");
        }

        public bool HasSelection
        {
            get { return _selected.Count > 0; }
        }

        // Seçili birlikler, tablodaki sırayla.
        public List<MilitaryUnit> Selection()
        {
            var units = new List<MilitaryUnit>();
            foreach (Row row in _rows)
            {
                if (_selected.Contains(row.Unit))
                {
                    units.Add(row.Unit);
                }
            }

            return units;
        }

        public bool IsOpenFor(int city, UnitMarch march)
        {
            return IsOpen && _march == march && (march != null || _city == city);
        }

        // Yürüyen birlikler için march verilir; o zaman city hedef şehirdir. Tablo bütün birlikler seçili açılır.
        public void Open(int city, UnitMarch march)
        {
            _city = city;
            _march = march;
            _rows.Clear();
            _selected.Clear();
            _list.scrollOffset = Vector2.zero;
            Show();
            Refresh();
            SelectAll();
            ShowSelection();
            Debug.Log("GeoWarUi units open city=" + city + " marching=" + (march != null) + " count=" + _rows.Count);
        }

        protected override void OnClosing()
        {
            _march = null;
            _selected.Clear();
            _selectionChanged();
        }

        // Gün bitince çağrılır. Birlik gelip gidince satırlar yeniden dizilir; son birlik de gidince veya hedefe varınca tablo kapanır.
        protected override void RefreshContent()
        {
            List<MilitaryUnit> units = _session.Units.FindAll(unit => unit.March == _march && (_march != null || unit.City == _city));
            if (units.Count == 0)
            {
                Close();
                return;
            }

            if (!IsSame(units))
            {
                Rebuild(units);
            }

            ShowSelection();
        }

        private bool IsSame(List<MilitaryUnit> units)
        {
            if (units.Count != _rows.Count)
            {
                return false;
            }

            for (int i = 0; i < units.Count; i++)
            {
                if (units[i] != _rows[i].Unit)
                {
                    return false;
                }
            }

            return true;
        }

        private void Rebuild(List<MilitaryUnit> units)
        {
            _rows.Clear();
            _list.contentContainer.Clear();
            foreach (MilitaryUnit unit in units)
            {
                _rows.Add(AddRow(unit));
            }

            // Şehirden ayrılan birlik seçili kalmaz.
            _selected.IntersectWith(units);
            _list.style.height = Mathf.Min(units.Count, MaxVisibleRows) * RowHeight;
        }

        private Row AddRow(MilitaryUnit unit)
        {
            MetalPanel box = AddLine(_list.contentContainer, () => Toggle(unit));
            VisualElement icon = _session.Icons.CreateUnitIcon(unit.Template.Icon);
            icon.AddToClassList("gw-units-icon");
            box.Add(icon);
            UiBuilder.Text(box, _session.UnitTitle(unit), "gw-units-name");
            var battle = new IconElement(_session.Icons.Get(BattleIcon), UiColors.Warn, BattleIconStroke);
            battle.AddToClassList("gw-units-battle");
            box.Add(battle);
            Label endurance = UiBuilder.Text(box, "", "gw-units-endurance", "gw-f-600");
            UiBuilder.Text(box, MoreText, "gw-units-more", "gw-f-700");
            return new Row { Unit = unit, Box = box, Battle = battle, Endurance = endurance };
        }

        private static MetalPanel AddLine(VisualElement parent, System.Action click)
        {
            MetalPanel line = new MetalPanel().WithGradient(UiColors.Clear, UiColors.Clear).WithClick(click);
            line.AddToClassList("gw-units-line");
            parent.Add(line);
            return line;
        }

        private void Toggle(MilitaryUnit unit)
        {
            if (!_selected.Remove(unit))
            {
                _selected.Add(unit);
            }

            ShowSelection();
            _selectionChanged();
        }

        // Hepsi seçiliyken dokunmak seçimi kaldırır.
        private void ToggleAll()
        {
            bool wasAll = _selected.Count == _rows.Count;
            _selected.Clear();
            if (!wasAll)
            {
                SelectAll();
            }

            ShowSelection();
            _selectionChanged();
        }

        private void SelectAll()
        {
            foreach (Row row in _rows)
            {
                _selected.Add(row.Unit);
            }
        }

        private void ShowSelection()
        {
            foreach (Row row in _rows)
            {
                MarkSelected(row.Box, _selected.Contains(row.Unit));
                row.Battle.style.display = row.Unit.Battle != null ? DisplayStyle.Flex : DisplayStyle.None;
                row.Endurance.text = BattleText.Endurance(row.Unit);
            }

            MarkSelected(_head, _selected.Count == _rows.Count);
            string city = _session.Map.ProvinceNames[_city];
            string state = _march == null
                ? _rows.Count + " birlik"
                : UnitMarchCommands.DaysLeft(_session.World, _session.Player, _march) + " gün";
            _sub.text = (_march == null ? city : city + " yolunda") + " · "
                + (_selected.Count > 0 ? _selected.Count + " / " + _rows.Count + " seçili" : state);
        }

        private static void MarkSelected(MetalPanel line, bool selected)
        {
            Color fill = selected ? UnitUiParts.SelectedFill : UiColors.Clear;
            line.WithGradient(fill, fill);
            line.EnableInClassList(SelectedClass, selected);
        }
    }
}
