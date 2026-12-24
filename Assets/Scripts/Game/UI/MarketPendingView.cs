using System;
using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Pazar ekranının üst bölümü, yan yana iki kolon: solda satın alınıp yolda olan mallar, sağda satılmayı bekleyenler. İkisi de boşsa bölüm görünmez.
    // Ücret, kalan malın tutarıdır: alımda fiyat ve yol masrafı, satışta kendi fiyatın (yolu alıcı öder).
    // Satıra dokununca o kaynağın satış veya alım penceresi açılır.
    public sealed class MarketPendingView
    {
        private const float IconStroke = 2f;
        private const float ColumnGap = 6f;
        private const int NoResource = -1;

        private static readonly Color RowFill = UiColors.Hex("#14130C");
        private static readonly Color Muted = UiColors.Hex("#B5AE92");

        private sealed class Row
        {
            public int Resource = NoResource;
            public MetalPanel Root;
            public VisualElement Icon;
            public Label Name;
            public Label Note;
            public Label Amount;
            public Label Cost;
        }

        private sealed class Section
        {
            public Label Title;
            public VisualElement List;
            public Label Empty;
            public Action<int> Picked;
            public readonly List<Row> Rows = new List<Row>();
        }

        private readonly GameSession _session;
        private readonly VisualElement _root;
        private readonly VisualElement _titles;
        private readonly VisualElement _columns;
        private readonly Section _purchases;
        private readonly Section _sales;
        private readonly List<int> _offered = new List<int>();
        private readonly List<Shipment> _shipments = new List<Shipment>();

        public MarketPendingView(VisualElement parent, GameSession session, Action<int> openSell, Action<int> openBuy)
        {
            _session = session;
            _root = UiBuilder.Passive(parent, "gw-market-pending");
            _titles = UiBuilder.Passive(_root, "gw-market-columns");
            ScrollView scroll = UiBuilder.VerticalScroll(_root, "gw-market-pending-scroll");
            _columns = UiBuilder.Passive(scroll.contentContainer, "gw-market-columns");
            _purchases = AddSection(openBuy, "Yolda mal yok.", 0f);
            _sales = AddSection(openSell, "Satış bekleyen mal yok.", ColumnGap);
        }

        public void Refresh()
        {
            RefreshPurchases();
            RefreshSales();
            SetShown(_root, _offered.Count + _shipments.Count > 0);
        }

        private void RefreshSales()
        {
            _offered.Clear();
            for (int resource = 0; resource < _session.Definition.ResourceCount; resource++)
            {
                if (_session.PlayerOfferMilli(resource) > 0)
                {
                    _offered.Add(resource);
                }
            }

            SetCount(_sales, "Satış Bekleyenler", _offered.Count);
            for (int i = 0; i < _offered.Count; i++)
            {
                int resource = _offered[i];
                bool accepted = MarketCommands.AiAcceptsPrice(_session.Definition, _session.World, _session.Player, resource);
                long amount = _session.PlayerOfferMilli(resource);
                string note = "Birim fiyatı " + NumberFormat.Amount(MarketCommands.SellerPriceMilli(_session.World, _session.Player, resource));
                Fill(_sales.Rows[i], resource, accepted ? note : note + " · Pahalı, alıcı yok", accepted ? Muted : UiColors.Warn,
                    amount, MarketCommands.SaleIncomeMilli(_session.World, _session.Player, resource, amount));
            }
        }

        private void RefreshPurchases()
        {
            Shipments.CollectAll(_session.World, _session.Player, _shipments);
            SetCount(_purchases, "Satın Alınanlar", _shipments.Count);
            for (int i = 0; i < _shipments.Count; i++)
            {
                Shipment shipment = _shipments[i];
                int days = shipment.ArrivalDay - _session.World.Day;
                string note = _session.CountryTitle(shipment.Seller) + " · " + (days <= 0 ? "bugün" : days + " gün");
                Fill(_purchases.Rows[i], shipment.Resource, note, Muted, shipment.RemainingMilli, shipment.CostMilli);
            }
        }

        private Section AddSection(Action<int> picked, string emptyText, float marginLeft)
        {
            var section = new Section { Picked = picked };
            VisualElement head = UiBuilder.Passive(_titles, "gw-market-column");
            head.style.marginLeft = marginLeft;
            section.Title = UiBuilder.Text(head, "", "gw-resource-group", "gw-f-oswald-600");
            VisualElement header = UiBuilder.Passive(head, "gw-market-pending-line", "gw-market-pending-header");
            UiBuilder.Text(header, "Kaynak", "gw-table-header-name");
            UiBuilder.Text(header, "Miktar", "gw-table-header-value", "gw-market-pending-value");
            UiBuilder.Text(header, "Ücret", "gw-table-header-value", "gw-market-pending-value");
            section.List = UiBuilder.Passive(_columns, "gw-market-column");
            section.List.style.marginLeft = marginLeft;
            section.Empty = UiBuilder.Text(section.List, emptyText, "gw-info-text", "gw-muted");
            return section;
        }

        // Kolonun adını ve sayısını yazar, eksik satırları kurar, fazlasını gizler.
        private void SetCount(Section section, string title, int count)
        {
            section.Title.text = title + " (" + count + ")";
            SetShown(section.Empty, count == 0);
            while (section.Rows.Count < count)
            {
                section.Rows.Add(MakeRow(section));
            }

            for (int i = 0; i < section.Rows.Count; i++)
            {
                SetShown(section.Rows[i].Root, i < count);
            }
        }

        private static Row MakeRow(Section section)
        {
            var row = new Row();
            row.Root = new MetalPanel().WithGradient(RowFill, RowFill).WithClick(() => section.Picked(row.Resource));
            row.Root.AddToClassList("gw-table-row");
            row.Root.AddToClassList("gw-market-pending-row");
            section.List.Add(row.Root);

            VisualElement line = UiBuilder.Passive(row.Root, "gw-market-pending-line");
            row.Icon = UiBuilder.Passive(line, "gw-table-icon");
            row.Name = UiBuilder.Text(line, "", "gw-market-pending-name", "gw-f-600");
            row.Amount = UiBuilder.Text(line, "", "gw-table-value", "gw-market-pending-value", "gw-f-600");
            row.Cost = UiBuilder.Text(line, "", "gw-table-value", "gw-market-pending-value", "gw-f-600");
            row.Note = UiBuilder.Text(row.Root, "", "gw-info-note");
            return row;
        }

        private void Fill(Row row, int resource, string note, Color noteColor, long amountMilli, long costMilli)
        {
            if (row.Resource != resource)
            {
                row.Resource = resource;
                ResourceViewData view = _session.ResourceViews[resource];
                row.Name.text = view.Name;
                row.Icon.Clear();
                VisualElement icon = _session.Icons.CreateResourceIcon(view, IconStroke);
                icon.style.width = Length.Percent(100f);
                icon.style.height = Length.Percent(100f);
                row.Icon.Add(icon);
            }

            row.Note.text = note;
            row.Note.style.color = noteColor;
            row.Amount.text = NumberFormat.Amount(amountMilli);
            row.Cost.text = NumberFormat.Amount(costMilli);
        }

        private static void SetShown(VisualElement element, bool shown)
        {
            element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
