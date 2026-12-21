using System;
using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Stok ekranı: ülkenin genel stoğu, günlük değişimi ve stoğun kaç gün yeteceği. Kaynaklar ve askeri ürünler ayrı sekmededir. Satıra dokununca bilgi penceresi açılır.
    public sealed class StockView : WindowBase
    {
        private const int TabResources = 0;
        private const int TabMilitary = 1;
        private const float TabGap = 3f;
        private const int ColumnStock = 0;
        private const int ColumnNet = 1;
        private const int ColumnDays = 2;
        private const string NoEnd = "—";

        private static readonly Color Muted = UiColors.Hex("#B5AE92");
        private static readonly string[] TabNames = { "Kaynak", "Savunma" };

        private readonly GameSession _session;
        private readonly ResourceDetailView _detail;
        private readonly Action _closed;
        private readonly MetalPanel[] _tabs = new MetalPanel[TabNames.Length];
        private readonly Label[] _tabLabels = new Label[TabNames.Length];
        private readonly ScrollView[] _pages = new ScrollView[TabNames.Length];
        private readonly List<ResourceRow>[] _rows = new List<ResourceRow>[TabNames.Length];
        private readonly List<int> _shrinking = new List<int>();

        private int _tab = TabResources;

        public StockView(VisualElement frame, GameSession session, ResourceDetailView detail, Action closed)
            : base(frame, session, WindowKind.Screen, "GENEL STOK")
        {
            _session = session;
            _detail = detail;
            _closed = closed;
            SetIcon("box");

            VisualElement tabs = UiBuilder.Passive(Root, "gw-builder-tabs");
            for (int i = 0; i < TabNames.Length; i++)
            {
                int index = i;
                MetalPanel tab = new MetalPanel().WithHitOutset(0f, UiBuilder.SmallButtonHitOutset).WithClick(() => SelectTab(index));
                tab.AddToClassList("gw-builder-tab");
                tab.style.marginLeft = i == 0 ? 0f : TabGap;
                tabs.Add(tab);
                _tabs[i] = tab;
                _tabLabels[i] = UiBuilder.Text(tab, TabNames[i], "gw-f-700");
            }

            ResourceRow.AddHeader(Root, "Ürün", "Stok", "Net/gün", "Yeter");

            for (int i = 0; i < TabNames.Length; i++)
            {
                _pages[i] = UiBuilder.VerticalScroll(Root, "gw-builder-scroll");
                _rows[i] = new List<ResourceRow>();
            }

            foreach (ResourceGroupData group in session.Ui.ResourceGroups)
            {
                int tab = group.IsMilitary ? TabMilitary : TabResources;
                VisualElement page = _pages[tab].contentContainer;
                UiBuilder.Text(page, group.Name, "gw-resource-group", "gw-f-oswald-600");
                foreach (string key in group.Keys)
                {
                    var row = new ResourceRow(page, session, OpenDetail);
                    row.SetResource(session.Definition.ResourceIndex(key));
                    _rows[tab].Add(row);
                }
            }
        }

        public void Open()
        {
            Show();
            Refresh();
            Debug.Log("GeoWarUi stock open");
        }

        protected override void OnClosing()
        {
            _detail.Close();
            _closed();
        }

        // Gün bitince çağrılır; her karede değil.
        protected override void RefreshContent()
        {
            WorldState world = _session.World;
            StockReport.CollectShrinking(world, _session.Player, _shrinking);
            long value = StockReport.TotalValueMilli(world, _session.Player) / EconomyDefinition.MilliPerUnit;
            SetSubtitle("Stok değeri " + NumberFormat.Compact(value) + " · " + _shrinking.Count + " kaynak azalıyor");

            for (int i = 0; i < _tabs.Length; i++)
            {
                UiBuilder.StyleChoice(_tabs[i], _tabLabels[i], i == _tab);
                _pages[i].style.display = i == _tab ? DisplayStyle.Flex : DisplayStyle.None;
            }

            foreach (ResourceRow row in _rows[_tab])
            {
                FillRow(row);
            }
        }

        private void SelectTab(int tab)
        {
            _tab = tab;
            Refresh();
        }

        private void OpenDetail(int resource)
        {
            _detail.Open(resource);
        }

        private void FillRow(ResourceRow row)
        {
            WorldState world = _session.World;
            int resource = row.Resource;
            long stock = _session.PlayerStockMilli(resource);
            long net = StockReport.NetMilli(world, _session.Player, resource);

            // Hiç üretilmemiş askeri ürün eksik sayılmaz; kırmızı yalnızca ihtiyaç varken çıkar.
            bool isUnused = stock == 0
                && _session.Definition.ResourceStartsEmpty[resource]
                && world.DailyShortage[_session.Player * world.ResourceCount + resource] == 0;
            row.SetValue(ColumnStock, NumberFormat.Amount(stock), isUnused ? Muted : stock == 0 ? UiColors.Warn : UiColors.Text);
            row.SetValue(ColumnNet, NumberFormat.SignedAmount(net), net == 0 ? Muted : ResourceStats.NetColor(net));

            if (stock == 0)
            {
                row.SetValue(ColumnDays, isUnused ? NoEnd : "Yok", isUnused ? Muted : UiColors.Warn);
                return;
            }

            long days = StockReport.DaysLeft(world, _session.Player, resource);
            if (days == StockReport.NeverEnds)
            {
                row.SetValue(ColumnDays, NoEnd, Muted);
                return;
            }

            bool soon = days < _session.Definition.Balance.MarketTargetDays;
            row.SetValue(ColumnDays, days == 0 ? "<1 gün" : NumberFormat.Compact(days) + " gün", soon ? UiColors.Warn : UiColors.Text);
        }
    }
}
