using System;
using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Pazar ekranı iki sekmedir. Satın Al: kaynakların fiyatı ve pazardaki miktarı. Sat: oyuncunun stoğu ve satıştaki malı.
    // Sekmelerin üstünde iki kolonda yoldaki alımlar ve bekleyen satışlar durur (MarketPendingView).
    // Satıra dokununca o kaynağın penceresi sekmenin işiyle açılır.
    public sealed class MarketView : WindowBase
    {
        private const int TabBuy = 0;
        private const int TabSell = 1;
        private const float TabGap = 3f;
        private const int ColumnChange = 0;
        private const int ColumnOffered = 1;
        private const int ColumnStock = 0;
        private const int ColumnOwnOffer = 1;
        private const int ColumnPrice = 2;
        private const int FullPercent = 100;

        // GeoWar.uss içindeki .gw-table-warning geçiş süresiyle aynıdır.
        private const long WarningPulseMs = 600;

        private static readonly Color Muted = UiColors.Hex("#B5AE92");
        private static readonly string[] TabNames = { "Satın Al", "Sat" };

        private readonly GameSession _session;
        private readonly ResourceDetailView _detail;
        private readonly Action _closed;
        private readonly Action _changed;
        private readonly MarketOfferView _offers;
        private readonly MarketPendingView _pending;
        private readonly MetalPanel[] _tabs = new MetalPanel[TabNames.Length];
        private readonly Label[] _tabLabels = new Label[TabNames.Length];
        private readonly VisualElement[] _headers = new VisualElement[TabNames.Length];
        private readonly ScrollView[] _pages = new ScrollView[TabNames.Length];
        private readonly List<ResourceRow>[] _rows = new List<ResourceRow>[TabNames.Length];
        private readonly IVisualElementScheduledItem _warningPulse;

        private int _tab = TabBuy;
        private bool _warningDim;

        public MarketView(VisualElement frame, GameSession session, ResourceDetailView detail, Action closed, Action changed)
            : base(frame, session, WindowKind.Screen, "PAZAR")
        {
            _session = session;
            _detail = detail;
            _closed = closed;
            _changed = changed;
            SetIcon("chart");
            _offers = new MarketOfferView(frame, session, detail, OnTraded);
            _pending = new MarketPendingView(Root, session, _offers.OpenSell, _offers.OpenBuy);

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

            _headers[TabBuy] = ResourceRow.AddHeader(Root, "Kaynak", "Değişim", "Pazarda", "Fiyat");
            _headers[TabSell] = ResourceRow.AddHeader(Root, "Kaynak", "Stok", "Satışta", "Fiyat");
            AddPage(TabBuy, _offers.OpenBuy);
            AddPage(TabSell, _offers.OpenSell);

            // Uyarılar hep birlikte atar; ekran kapalıyken saat durur.
            _warningPulse = Root.schedule.Execute(PulseWarnings).Every(WarningPulseMs);
            _warningPulse.Pause();
        }

        // Önce teklif penceresi, sonra ekran kapanır.
        public override void GoBack()
        {
            if (_offers.IsOpen)
            {
                _offers.GoBack();
            }
            else
            {
                base.GoBack();
            }
        }

        public void Open()
        {
            Show();
            _tab = TabBuy;
            _warningPulse.Resume();
            Refresh();
            Debug.Log("GeoWarUi market open");
        }

        // Kaynak penceresinin önerisi: pazar, o kaynağın teklifleriyle açılır.
        public void OpenOffers(int resource)
        {
            Open();
            _offers.OpenBuy(resource);
        }

        protected override void OnClosing()
        {
            _warningPulse.Pause();
            _offers.Close();
            _detail.Close();
            _closed();
        }

        // Gün bitince ve her işlemden sonra çağrılır; her karede değil.
        protected override void RefreshContent()
        {
            int ownOffers = 0;
            foreach (ResourceRow row in _rows[_tab])
            {
                if (_tab == TabBuy)
                {
                    FillBuyRow(row);
                }
                else
                {
                    FillSellRow(row);
                }

                if (_session.PlayerOfferMilli(row.Resource) > 0)
                {
                    ownOffers++;
                }
            }

            int shipments = Shipments.CountFor(_session.World, _session.Player);
            SetSubtitle("Hazine " + NumberFormat.Compact(_session.PlayerMoney()) + " · " + ownOffers + " teklif · " + shipments + " sevkiyat yolda");
            for (int i = 0; i < TabNames.Length; i++)
            {
                DisplayStyle display = i == _tab ? DisplayStyle.Flex : DisplayStyle.None;
                UiBuilder.StyleChoice(_tabs[i], _tabLabels[i], i == _tab);
                _headers[i].style.display = display;
                _pages[i].style.display = display;
            }

            _pending.Refresh();
            _offers.Refresh();
        }

        private void AddPage(int tab, Action<int> picked)
        {
            _pages[tab] = UiBuilder.VerticalScroll(Root, "gw-builder-scroll");
            _rows[tab] = new List<ResourceRow>();
            VisualElement page = _pages[tab].contentContainer;
            foreach (ResourceGroupData group in _session.Ui.ResourceGroups)
            {
                UiBuilder.Text(page, group.Name, "gw-resource-group", "gw-f-oswald-600");
                foreach (string key in group.Keys)
                {
                    var row = new ResourceRow(page, _session, picked, ColumnPrice);
                    row.SetResource(_session.Definition.ResourceIndex(key));
                    _rows[tab].Add(row);
                }
            }
        }

        private void SelectTab(int tab)
        {
            _tab = tab;
            Refresh();
        }

        private void OnTraded()
        {
            Refresh();
            _changed();
        }

        private void PulseWarnings()
        {
            _warningDim = !_warningDim;
            foreach (ResourceRow row in _rows[_tab])
            {
                row.SetWarningDim(_warningDim);
            }
        }

        private void FillSellRow(ResourceRow row)
        {
            long stock = _session.PlayerStockMilli(row.Resource);
            long offered = _session.PlayerOfferMilli(row.Resource);
            row.SetValue(ColumnStock, NumberFormat.Amount(stock), stock > 0 ? UiColors.Text : Muted);
            row.SetValue(ColumnOwnOffer, NumberFormat.Amount(offered), offered > 0 ? UiColors.Good : Muted);
            row.SetValue(ColumnPrice, NumberFormat.Amount(_session.World.PriceMilli[row.Resource]), UiColors.Text);
            row.SetWarning(StockReport.RunsOutWithin(_session.World, _session.Player, row.Resource, _session.Ui.MarketWarningDays));
        }

        private void FillBuyRow(ResourceRow row)
        {
            WorldState world = _session.World;
            int resource = row.Resource;
            long price = world.PriceMilli[resource];
            long basePrice = _session.Definition.BasePriceMilli[resource];
            long percent = basePrice > 0 ? (price - basePrice) * FullPercent / basePrice : 0;

            row.SetValue(ColumnPrice, NumberFormat.Amount(price), UiColors.Text);

            // Pahalıysa turuncu, ucuzsa yeşil: satın alan gözüyle.
            if (percent == 0)
            {
                row.SetValue(ColumnChange, "%0", Muted);
            }
            else if (percent > 0)
            {
                row.SetValue(ColumnChange, "+%" + percent, UiColors.Warn);
            }
            else
            {
                row.SetValue(ColumnChange, "−%" + -percent, UiColors.Good);
            }

            long offered = MarketCommands.OthersOfferMilli(_session.Definition, world, _session.Player, resource);
            row.SetValue(ColumnOffered, NumberFormat.Amount(offered), offered > 0 ? UiColors.Text : UiColors.Warn);

            row.SetWarning(StockReport.RunsOutWithin(world, _session.Player, resource, _session.Ui.MarketWarningDays));
        }
    }
}
