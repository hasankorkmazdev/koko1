using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Haritadaki birlik kutusuna dokununca haritanın solunda açılan tablo: o şehirdeki veya o yürüyüşteki birlikler.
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

        // İki küçük düğmenin arasındaki boşluğun yarısı.
        private const float ToolTouchMargin = 4f;

        // Tablo, soldaki boşluğuyla birlikte ekranın bu kadarını kaplar.
        private const float CoveredShare = 0.7f;

        // GeoWar.uss içindeki gw-units-table sol boşluğuyla aynıdır.
        private const float TableLeft = 8f;

        private sealed class Row
        {
            public MilitaryUnit Unit;
            public MetalPanel Box;
            public VisualElement Battle;
            public EnduranceBar Endurance;
        }

        private readonly GameSession _session;
        private readonly Label _sub;
        private readonly GameButton _selectAll;
        private readonly ScrollView _list;
        private readonly List<Row> _rows = new List<Row>();
        private readonly HashSet<MilitaryUnit> _selected = new HashSet<MilitaryUnit>();

        private readonly System.Action _selectionChanged;
        private readonly GameButton _disband;
        private int _city;

        // Şehirde duran birlikler listelenirken null.
        private UnitMarch _march;

        // Tablo kapanınca da seçim boşalır ve selectionChanged çağrılır. disband seçili birliklerle çağrılır.
        public CityUnitsView(VisualElement frame, GameSession session, System.Action selectionChanged, System.Action<List<MilitaryUnit>> disband)
            : base(frame, session, WindowKind.Side, "BİRLİKLER", "gw-units-table")
        {
            _session = session;
            _selectionChanged = selectionChanged;
            SetIcon(session.Icons.CreateUnitIcon(HeaderIcon));

            // Şehir ve seçim solda, bütün tabloyu ilgilendiren iki düğme sağda: tümünü seç ve terhis et.
            VisualElement tools = UiBuilder.Passive(Root, "gw-units-tools");
            _sub = UiBuilder.Text(tools, "", "gw-units-sub");
            _selectAll = AddTool(tools, ButtonTone.Metal, session.Icons.CreateSelectAllIcon(), ToggleAll);
            _disband = AddTool(tools, ButtonTone.Danger, session.Icons.CreateDisbandIcon(), () => disband(Selection()));

            _list = UiBuilder.VerticalScroll(Root, "gw-units-list");
        }

        // Tablonun haritanın solundan kapladığı genişlik.
        public static float CoveredWidth
        {
            get { return MapLayout.ViewWidth * CoveredShare; }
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
            Root.style.width = CoveredWidth - TableLeft;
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
            VisualElement icon = _session.Icons.CreateUnitIcon(unit.Template.Icon, unit.Template.Color);
            icon.AddToClassList("gw-units-icon");
            box.Add(icon);
            var endurance = new EnduranceBar(icon);
            UiBuilder.Text(box, _session.UnitTitle(unit), "gw-units-name");
            var battle = new IconElement(_session.Icons.Get(BattleIcon), UiColors.Warn, BattleIconStroke);
            battle.AddToClassList("gw-units-battle");
            box.Add(battle);
            UiBuilder.Text(box, MoreText, "gw-units-more", "gw-f-700");
            return new Row { Unit = unit, Box = box, Battle = battle, Endurance = endurance };
        }

        private static GameButton AddTool(VisualElement parent, ButtonTone tone, VisualElement icon, System.Action click)
        {
            GameButton button = new GameButton(ButtonSize.Xs, tone, click).AsSquare().WithTouchMargin(ToolTouchMargin, ToolTouchMargin);
            button.AddToClassList("gw-units-tool");
            button.AddFlatImage(icon);
            parent.Add(button);
            return button;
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
                row.Endurance.Show(BattleText.EndurancePercent(row.Unit));
            }

            // Yoldaki birlik terhis edilemez; seçim yokken düğme soluk durur.
            _selectAll.SetSelected(_selected.Count == _rows.Count);
            _disband.style.display = _march == null ? DisplayStyle.Flex : DisplayStyle.None;
            _disband.SetAvailable(_selected.Count > 0);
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
