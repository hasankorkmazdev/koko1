using System;
using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Fabrikalar ekranında bir türün sayfası: üstte eksik kaynaklar ve toplu geliştirme, altında türün şehirleri.
    // Şehre dokununca harita oraya gider ve tesis seçili gelir.
    public sealed class FactoryTypeView : WindowBase
    {
        private sealed class CityRow
        {
            public MetalPanel Root;
            public Label City;
            public Label Product;
            public VisualElement BuildingMark;
            public VisualElement UpgradingMark;
            public VisualElement DemolishingMark;
            public Label Level;
            public VisualElement Fill;
            public Label Status;
        }

        private readonly GameSession _session;
        private readonly FacilityText _text;
        private readonly Action<int> _upgradeAll;
        private readonly Action<int> _openMarket;
        private readonly Action<int> _openFacility;
        private readonly ScrollView _scroll;
        private readonly VisualElement _missingBox;
        private readonly FactoryRow _readyRow;
        private readonly VisualElement _cityBox;
        private readonly List<FactoryRow> _missingRows = new List<FactoryRow>();
        private readonly List<CityRow> _cityRows = new List<CityRow>();
        private readonly List<FacilityGroup> _groups = new List<FacilityGroup>();
        private readonly List<int> _slots = new List<int>();
        private readonly List<int> _ready = new List<int>();
        private readonly HashSet<int> _cities = new HashSet<int>();

        private int _building = WorldState.NoBuilding;

        // upgradeAll tesis türüyle, openMarket eksik kaynakla, openFacility slotla çağrılır. exit iki ekranı birden kapatır; geri oku listeye döner.
        public FactoryTypeView(VisualElement frame, GameSession session, FacilityText text, Action<int> upgradeAll, Action<int> openMarket, Action<int> openFacility, Action exit)
            : base(frame, session, WindowKind.Screen, "", exit: exit, hasBack: true)
        {
            _session = session;
            _text = text;
            _upgradeAll = upgradeAll;
            _openMarket = openMarket;
            _openFacility = openFacility;
            Title.AddToClassList("gw-tag-long");

            _scroll = UiBuilder.VerticalScroll(Root, "gw-builder-scroll");
            _missingBox = UiBuilder.Passive(_scroll.contentContainer);
            _readyRow = new FactoryRow(_scroll.contentContainer, session, () => _upgradeAll(_building));
            _readyRow.SetIcon(this, session.Icons.CreateMoneyIcon);
            UiBuilder.Text(_scroll.contentContainer, "Şehirler", "gw-resource-group", "gw-f-oswald-600");
            _cityBox = UiBuilder.Passive(_scroll.contentContainer);
        }

        public void Open(int building)
        {
            _building = building;
            SetBuildingIcon(building);
            Title.text = NumberFormat.Upper(_session.BuildingViews[building].Name);
            Show();
            Refresh();
            _scroll.scrollOffset = Vector2.zero;
            Debug.Log("GeoWarUi factories type=" + _session.Definition.BuildingKeys[building]);
        }

        // Gün bitince ve bir tesis değişince çağrılır; her karede değil.
        protected override void RefreshContent()
        {
            FacilityOverview.Collect(_session.Definition, _session.World, _session.Player, _groups);
            FacilityGroup group = _groups.Find(item => item.Building == _building);
            if (group == null)
            {
                // Türün son tesisi de elden çıktı.
                Close();
                return;
            }

            RefreshMissing(group);
            RefreshReady(group);
            RefreshCities();
            SetSubtitle(group.Total + " tesis · " + _cities.Count + " şehir");
        }

        private void RefreshMissing(FacilityGroup group)
        {
            while (_missingRows.Count < group.Missing.Count)
            {
                int index = _missingRows.Count;
                Action open = () => _openMarket(_groups.Find(item => item.Building == _building).Missing[index].Resource);
                var row = new FactoryRow(_missingBox, _session, open);
                row.ShowMarketButton(open);
                _missingRows.Add(row);
            }

            for (int i = 0; i < _missingRows.Count; i++)
            {
                bool used = i < group.Missing.Count;
                _missingRows[i].SetVisible(used);
                if (used)
                {
                    FacilityShortage shortage = group.Missing[i];
                    ResourceViewData view = _session.ResourceViews[shortage.Resource];
                    _missingRows[i].SetIcon(view, () => _session.Icons.CreateResourceIcon(view, FactoryRow.IconStroke));
                    _missingRows[i].SetText(view.Name + " yok", shortage.Facilities + " tesis duruyor", FactoryRow.BorderOf(true, false));
                }
            }
        }

        private void RefreshReady(FacilityGroup group)
        {
            _readyRow.SetVisible(group.Ready > 0);
            if (group.Ready > 0)
            {
                FacilityCommands.CollectReady(_session.Definition, _session.World, _session.Player, _building, _ready);
                string cost = NumberFormat.Amount(OrderCosts.UpgradeMoneyMilli(_session.Definition, _session.World, _ready));
                _readyRow.SetText(group.Ready + " tesis hazır", "Hepsi " + cost + " nakit", FactoryRow.BorderOf(false, true));
                _readyRow.ShowUpgradeButton(() => _upgradeAll(_building));
            }
        }

        private void RefreshCities()
        {
            FacilityOverview.CollectSlots(_session.Definition, _session.World, _session.Player, _building, _slots);
            _cities.Clear();
            while (_cityRows.Count < _slots.Count)
            {
                _cityRows.Add(MakeCityRow(_cityRows.Count));
            }

            for (int i = 0; i < _cityRows.Count; i++)
            {
                bool used = i < _slots.Count;
                _cityRows[i].Root.style.display = used ? DisplayStyle.Flex : DisplayStyle.None;
                if (used)
                {
                    FillCityRow(_cityRows[i], _slots[i]);
                    _cities.Add(_session.World.FacilityCity[_slots[i]]);
                }
            }
        }

        private CityRow MakeCityRow(int index)
        {
            MetalPanel root = FactoryRow.MakeBody(_cityBox, () => _openFacility(_slots[index]), "gw-factory-row");
            root.AddToClassList("gw-factory-city");
            VisualElement lines = UiBuilder.Passive(root, "gw-info-row-text");

            VisualElement top = UiBuilder.Passive(lines, "gw-factory-line");
            Label city = UiBuilder.Text(top, "", "gw-factory-name", "gw-f-600");
            Label product = UiBuilder.Text(top, "", "gw-factory-product");
            VisualElement buildingMark = AddStateMark(top, _session.Icons.CreateConstructionStatusIcon());
            VisualElement upgradingMark = AddStateMark(top, _session.Icons.CreateResearchStatusIcon());
            VisualElement demolishingMark = AddStateMark(top, _session.Icons.CreateDemolishStatusIcon());
            Label level = UiBuilder.Text(top, "", "gw-factory-level", "gw-f-700");

            VisualElement bottom = UiBuilder.Passive(lines, "gw-factory-line");
            VisualElement fill = UiBuilder.Passive(UiBuilder.Passive(bottom, "gw-xp-bar"), "gw-bar-fill");
            Label status = UiBuilder.Text(bottom, "", "gw-factory-status");

            FactoryRow.AddChevron(root, _session);
            return new CityRow { Root = root, City = city, Product = product, BuildingMark = buildingMark, UpgradingMark = upgradingMark, DemolishingMark = demolishingMark, Level = level, Fill = fill, Status = status };
        }

        private static VisualElement AddStateMark(VisualElement parent, VisualElement icon)
        {
            icon.AddToClassList("gw-factory-state");
            parent.Add(icon);
            return icon;
        }

        private void FillCityRow(CityRow row, int slot)
        {
            WorldState world = _session.World;
            int recipe = world.FacilityRecipe[slot];
            FacilityStatus status = _text.Status(slot);
            row.City.text = _session.Map.ProvinceNames[world.FacilityCity[slot]];
            row.Product.text = _text.ProductName(recipe);
            bool isDemolishing = world.FacilityDemolishDays[slot] > 0;
            bool isBuilding = world.FacilityBuildDays[slot] > 0 && !isDemolishing;
            row.BuildingMark.style.display = isBuilding ? DisplayStyle.Flex : DisplayStyle.None;
            row.UpgradingMark.style.display = FacilityCommands.IsUpgrading(world, slot) && !isDemolishing ? DisplayStyle.Flex : DisplayStyle.None;
            row.DemolishingMark.style.display = isDemolishing ? DisplayStyle.Flex : DisplayStyle.None;
            row.Level.text = "Seviye " + world.FacilityLevel[slot];
            row.Fill.style.width = Length.Percent(_text.ResearchPercent(slot));
            row.Fill.style.backgroundColor = _text.ResearchColor(slot);
            row.Status.text = status.Text;
            row.Status.style.color = status.TextColor;
            UiBuilder.SetBorder(row.Root, FactoryRow.BorderOf(
                world.FacilityAlarm[slot] == WorldState.AlarmActive,
                FacilityCommands.IsReadyToUpgrade(_session.Definition, world, slot)));
        }
    }
}
