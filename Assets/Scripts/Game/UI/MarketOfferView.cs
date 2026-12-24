using System;
using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Pazarda bir kaynağa dokununca açılan pencere. Satın Al sekmesinden ülkelerin teklifleriyle, Sat sekmesinden stok ve oyuncunun teklifiyle açılır.
    // Oyuncu teklifi kendi seçer, en fazla o teklifin miktarı kadar alır. Sattığı mal teklif olur, para alıcı çıkınca gelir.
    // Satın alınan mal yola çıkar: pencere ulaşım türünü, süreyi ve yoldaki malları gösterir.
    public sealed class MarketOfferView : WindowBase
    {
        private const int MarketPricePermille = EconomyDefinition.Permille;
        private const int PermillePerPercent = 10;
        private const float ActionGap = 6f;
        private const int NoResource = -1;
        private const int NoSeller = -1;
        private const int PermilleToMilliPercent = 100;
        private const string NoValue = "—";
        private const string PickAmountText = "MİKTAR SEÇ";

        private static readonly Color Muted = UiColors.Hex("#B5AE92");
        private static readonly Color RowFill = UiColors.Hex("#14130C");
        private static readonly Color RowFillSelected = UiColors.Hex("#3D3B2A");
        private static readonly Color RowBorder = UiColors.Hex("#3A392A");
        private static readonly Color RowBorderSelected = UiColors.Hex("#CFAB52");

        private sealed class OfferRow
        {
            public int Seller;
            public MetalPanel Root;
            public Label Name;
            public Label Distance;
            public Label Amount;
            public Label Fee;
            public Label Cost;
        }

        private sealed class TransitRow
        {
            public VisualElement Root;
            public Label Name;
            public Label Note;
            public Label Amount;
        }

        private readonly GameSession _session;
        private readonly ResourceDetailView _detail;
        private readonly Action _traded;
        private readonly ScrollView _scroll;
        private readonly Label _marketPrice;
        private readonly Label _basePrice;
        private readonly Label _stock;
        private readonly VisualElement _buyPart;
        private readonly VisualElement _sellPart;
        private readonly Label _offersTitle;
        private readonly VisualElement _offerRows;
        private readonly Label _noOffers;
        private readonly VisualElement _ownBox;
        private readonly Label _ownText;
        private readonly Label _amount;
        private readonly SliderBar _amountSlider;
        private readonly VisualElement _pricePart;
        private readonly Label _ownPrice;
        private readonly Label _priceChange;
        private readonly SliderBar _priceSlider;
        private readonly GameButton _buyButton;
        private readonly GameButton _sellButton;
        private readonly Label _buyLabel;
        private readonly Label _sellLabel;
        private readonly Label _transitTitle;
        private readonly VisualElement _transitRows;
        private readonly List<OfferRow> _rows = new List<OfferRow>();
        private readonly List<TransitRow> _transit = new List<TransitRow>();
        private readonly List<int> _sellers = new List<int>();
        private readonly List<Shipment> _shipments = new List<Shipment>();

        private int _resource = NoResource;
        private int _seller = NoSeller;
        private bool _isSelling;

        public MarketOfferView(VisualElement frame, GameSession session, ResourceDetailView detail, Action traded)
            : base(frame, session, WindowKind.Popup, "", "gw-info")
        {
            _session = session;
            _detail = detail;
            _traded = traded;

            _scroll = UiBuilder.VerticalScroll(Root, "gw-resource-scroll");
            VisualElement content = _scroll.contentContainer;

            VisualElement prices = UiBuilder.Passive(content, "gw-market-prices");
            _marketPrice = AddPrice(prices, "Piyasa");
            _basePrice = AddPrice(prices, "· Taban");
            _stock = UiBuilder.Text(content, "", "gw-info-text");

            _buyPart = UiBuilder.Passive(content);
            _offersTitle = UiBuilder.Text(_buyPart, "", "gw-resource-group", "gw-f-oswald-600");
            ResourceRow.AddHeader(_buyPart, "Ülke", "Miktar", "Yol", "Birim").AddToClassList("gw-table-header-inner");
            _offerRows = UiBuilder.Passive(_buyPart, "gw-info-cities");
            _noOffers = UiBuilder.Text(_buyPart, "Bu kaynakta satış teklifi yok.", "gw-info-text", "gw-muted");

            _transitTitle = UiBuilder.Text(_buyPart, "", "gw-resource-group", "gw-f-oswald-600");
            _transitRows = UiBuilder.Passive(_buyPart, "gw-info-cities");

            _sellPart = UiBuilder.Passive(content);
            UiBuilder.Text(_sellPart, "Nakit, alıcı çıkınca gelir.", "gw-info-text", "gw-muted");
            _ownBox = UiBuilder.Passive(_sellPart, "gw-market-own");
            _ownText = UiBuilder.Text(_ownBox, "", "gw-info-text");
            var withdraw = new GameButton(ButtonSize.Normal, ButtonTone.Metal, OnWithdraw);
            withdraw.AddText("Geri çek");
            _ownBox.Add(withdraw);

            MetalPanel footer = new MetalPanel().WithGradient(UiBuilder.PanelTop, UiColors.HeaderBottom);
            footer.AddToClassList("gw-builder-footer");
            Root.Add(footer);

            _pricePart = UiBuilder.Passive(footer, "gw-market-slider");
            VisualElement ownPrice = UiBuilder.Passive(_pricePart, "gw-market-prices");
            _ownPrice = AddPrice(ownPrice, "Birim fiyatın");
            _priceChange = UiBuilder.Text(ownPrice, "", "gw-market-price-text", "gw-f-courier-700");
            StepRange range = session.Ui.MarketPrice;
            _priceSlider = new SliderBar(range, value => RefreshSell());
            _priceSlider.AddMark(range.Min, PriceText(range.Min));
            _priceSlider.AddMark(MarketPricePermille, PriceText(MarketPricePermille));
            _priceSlider.AddMark(range.Max, PriceText(range.Max));
            _pricePart.Add(_priceSlider);

            VisualElement amountPart = UiBuilder.Passive(footer, "gw-market-slider");
            VisualElement amountLine = UiBuilder.Passive(amountPart, "gw-market-prices");
            _amount = UiBuilder.Text(amountLine, "", "gw-market-price-text", "gw-f-courier-700");
            StepRange share = session.Ui.MarketAmount;
            int half = (share.Min + share.Max) / 2;
            _amountSlider = new SliderBar(share, value => RefreshActions());
            _amountSlider.AddMark(share.Min, PercentText(share.Min));
            _amountSlider.AddMark(half, PercentText(half));
            _amountSlider.AddMark(share.Max, "Tümü");
            amountPart.Add(_amountSlider);

            VisualElement actions = UiBuilder.Passive(footer, "gw-builder-actions");

            var info = new GameButton(ButtonSize.Normal, ButtonTone.Metal, OpenDetail);
            info.AddToClassList("gw-btn-fill");
            info.style.marginRight = ActionGap;
            info.AddText("Bilgi");
            actions.Add(info);

            _sellButton = new GameButton(ButtonSize.Normal, ButtonTone.Gold, OnSell);
            _sellButton.AddToClassList("gw-btn-fill");
            _sellLabel = _sellButton.AddText("");
            actions.Add(_sellButton);

            _buyButton = new GameButton(ButtonSize.Normal, ButtonTone.Gold, OnBuy);
            _buyButton.AddToClassList("gw-btn-fill");
            _buyLabel = _buyButton.AddText("");
            actions.Add(_buyButton);
        }

        private static string PercentText(int permille)
        {
            return "%" + permille / PermillePerPercent;
        }

        // Piyasaya göre fark: "-%20", "Piyasa", "+%20".
        private static string PriceText(int permille)
        {
            int percent = (permille - MarketPricePermille) / PermillePerPercent;
            return percent == 0 ? "Piyasa" : (percent > 0 ? "+%" : "-%") + Math.Abs(percent);
        }

        private Label AddPrice(VisualElement parent, string caption)
        {
            UiBuilder.Text(parent, caption, "gw-market-price-text", "gw-f-courier-700");
            VisualElement icon = _session.Icons.CreateMoneyIcon();
            icon.AddToClassList("gw-market-price-icon");
            parent.Add(icon);
            return UiBuilder.Text(parent, "", "gw-market-price-text", "gw-f-courier-700");
        }

        public void OpenBuy(int resource)
        {
            Open(resource, false);
        }

        public void OpenSell(int resource)
        {
            Open(resource, true);
        }

        private void Open(int resource, bool isSelling)
        {
            _resource = resource;
            _isSelling = isSelling;
            Root.EnableInClassList("gw-market-sell", isSelling);
            SetShown(_buyPart, !isSelling);
            SetShown(_buyButton, !isSelling);
            SetShown(_sellPart, isSelling);
            SetShown(_pricePart, isSelling);
            _priceSlider.SetValue(MarketPricePermille);
            _amountSlider.SetValue(_session.Ui.MarketAmountStartPermille);
            SetShown(_sellButton, isSelling);
            _seller = NoSeller;
            Show();
            _scroll.scrollOffset = Vector2.zero;

            ShowResourceTitle(resource);
            SetSubtitle(isSelling ? "Sat" : "Satın Al");

            Refresh();
            Debug.Log("GeoWarUi market " + (isSelling ? "sell=" : "offers=") + _session.Definition.ResourceKeys[resource]);
        }

        protected override void OnClosing()
        {
            _resource = NoResource;
        }

        // Gün bitince ve her işlemden sonra çağrılır; her karede değil.
        protected override void RefreshContent()
        {
            WorldState world = _session.World;
            _marketPrice.text = NumberFormat.Amount(world.PriceMilli[_resource]);
            _basePrice.text = NumberFormat.Amount(_session.Definition.BasePriceMilli[_resource]);

            long net = StockReport.NetMilli(world, _session.Player, _resource);
            _stock.text = "Stoğun " + NumberFormat.Amount(_session.PlayerStockMilli(_resource)) + " · Net/gün " + NumberFormat.SignedAmount(net);

            if (_isSelling)
            {
                RefreshOwnOffer();
            }
            else
            {
                RefreshOffers();
                RefreshTransit();
            }

            RefreshActions();
        }

        private static void SetShown(VisualElement element, bool shown)
        {
            element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // Çubuğun sağ ucu: teklifin tamamı, para yetmezse paranın yettiği kadarı.
        private long BuyAmountMilli
        {
            get
            {
                return _seller == NoSeller
                    ? 0
                    : MarketCommands.ShareMilli(MarketCommands.MaxBuyMilli(_session.Definition, _session.World, _session.Player, _seller, _resource), _amountSlider.Value);
            }
        }

        private long SellAmountMilli
        {
            get { return MarketCommands.ShareMilli(_session.PlayerStockMilli(_resource), _amountSlider.Value); }
        }

        private int PricePermille
        {
            get { return _priceSlider.Value; }
        }

        private void RefreshOffers()
        {
            WorldState world = _session.World;
            MarketCommands.CollectOffers(_session.Definition, world, _session.Player, _resource, _sellers);

            int count = _sellers.Count;
            _offersTitle.text = "Satış teklifleri (" + count + ")";
            _noOffers.style.display = count == 0 ? DisplayStyle.Flex : DisplayStyle.None;

            // En yakın teklif hazır seçilir; seçili teklif bittiyse sıradakine geçilir.
            if (!_sellers.Contains(_seller))
            {
                _seller = count > 0 ? _sellers[0] : NoSeller;
            }

            while (_rows.Count < count)
            {
                _rows.Add(MakeRow());
            }

            for (int i = 0; i < _rows.Count; i++)
            {
                bool used = i < count;
                _rows[i].Root.style.display = used ? DisplayStyle.Flex : DisplayStyle.None;
                if (used)
                {
                    FillRow(_rows[i], _sellers[i]);
                }
            }
        }

        private OfferRow MakeRow()
        {
            var row = new OfferRow();
            row.Root = new MetalPanel().WithGradient(RowFill, RowFill).WithClick(() => PickSeller(row.Seller));
            row.Root.AddToClassList("gw-table-row");
            _offerRows.Add(row.Root);

            VisualElement text = UiBuilder.Passive(row.Root, "gw-info-row-text");
            row.Name = UiBuilder.Text(text, "", "gw-info-city", "gw-f-600");
            row.Distance = UiBuilder.Text(text, "", "gw-info-note", "gw-muted");
            row.Amount = UiBuilder.Text(row.Root, "", "gw-table-value", "gw-f-600");
            row.Fee = UiBuilder.Text(row.Root, "", "gw-table-value", "gw-f-600");
            row.Cost = ResourceRow.AddMoneyValue(row.Root, _session, "gw-f-700");
            return row;
        }

        private void FillRow(OfferRow row, int seller)
        {
            EconomyDefinition definition = _session.Definition;
            WorldState world = _session.World;
            int buyer = _session.Player;

            row.Seller = seller;
            row.Name.text = _session.CountryTitle(seller);
            row.Amount.text = NumberFormat.Amount(MarketCommands.OfferMilli(world, seller, _resource));
            row.Fee.style.color = Muted;

            string km = NumberFormat.Compact(world.CountryDistanceKm[buyer * world.CountryCount + seller]) + " km";
            int transport = CountryRoutes.Route(definition, world, buyer, seller);
            if (transport == CountryRoutes.NoRoute)
            {
                row.Distance.text = km + (world.CountryAtWar[buyer * world.CountryCount + seller] ? " · Savaştasınız" : " · Yol yok");
                row.Distance.style.color = UiColors.Warn;
                row.Fee.text = NoValue;
                row.Cost.text = NoValue;
                ResourceRow.SetMoneyIconVisible(row.Cost, false);
            }
            else
            {
                row.Distance.text = km + " · " + _session.TransportName(transport) + " · " + CountryRoutes.TransitDays(definition, world, buyer, seller, transport) + " gün";
                row.Distance.style.color = Muted;
                row.Fee.text = "+%" + NumberFormat.Milli(MarketCommands.RoadFeePermille(definition, world, buyer, seller) * PermilleToMilliPercent);
                row.Cost.text = NumberFormat.Amount(MarketCommands.UnitCostMilli(definition, world, buyer, seller, _resource));
                ResourceRow.SetMoneyIconVisible(row.Cost, true);
            }

            bool selected = seller == _seller;
            Color fill = selected ? RowFillSelected : RowFill;
            row.Root.WithGradient(fill, fill);
            UiBuilder.SetBorder(row.Root, selected ? RowBorderSelected : RowBorder);
        }

        private void RefreshOwnOffer()
        {
            long own = _session.PlayerOfferMilli(_resource);
            _ownBox.style.display = own > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (own > 0)
            {
                WorldState world = _session.World;
                bool accepted = MarketCommands.AiAcceptsPrice(_session.Definition, world, _session.Player, _resource);
                _ownText.text = "Pazardaki teklifin: " + NumberFormat.Amount(own)
                    + "\nBirim fiyatı: " + NumberFormat.Amount(MarketCommands.SellerPriceMilli(world, _session.Player, _resource))
                    + (accepted ? "" : " · Pahalı, alıcı yok");
                _ownText.style.color = accepted ? UiColors.Text : UiColors.Warn;
            }
        }

        private void RefreshTransit()
        {
            Shipments.CollectFor(_session.World, _session.Player, _resource, _shipments);

            int count = _shipments.Count;
            _transitTitle.text = "Yolda (" + count + ")";
            _transitTitle.style.display = count > 0 ? DisplayStyle.Flex : DisplayStyle.None;

            while (_transit.Count < count)
            {
                _transit.Add(MakeTransitRow());
            }

            for (int i = 0; i < _transit.Count; i++)
            {
                bool used = i < count;
                _transit[i].Root.style.display = used ? DisplayStyle.Flex : DisplayStyle.None;
                if (used)
                {
                    FillTransitRow(_transit[i], _shipments[i]);
                }
            }
        }

        private TransitRow MakeTransitRow()
        {
            VisualElement root = UiBuilder.Passive(_transitRows, "gw-info-row");
            VisualElement text = UiBuilder.Passive(root, "gw-info-row-text");
            return new TransitRow
            {
                Root = root,
                Name = UiBuilder.Text(text, "", "gw-info-city", "gw-f-600"),
                Note = UiBuilder.Text(text, "", "gw-info-note", "gw-muted"),
                Amount = UiBuilder.Text(root, "", "gw-info-amount", "gw-f-700")
            };
        }

        private void FillTransitRow(TransitRow row, Shipment shipment)
        {
            WorldState world = _session.World;
            long trip = _session.Definition.TripMilli(shipment.Transport, shipment.Resource);
            int days = shipment.ArrivalDay - world.Day;

            string note = _session.TransportName(shipment.Transport) + " · " + (days <= 0 ? "bugün" : days + " gün");
            if (shipment.RemainingMilli > trip)
            {
                note += " · seferde " + NumberFormat.Amount(trip);
            }

            row.Name.text = _session.CountryTitle(shipment.Seller);
            row.Note.text = note;
            row.Amount.text = NumberFormat.Amount(shipment.RemainingMilli);
        }

        private void RefreshActions()
        {
            long amount = _isSelling ? SellAmountMilli : BuyAmountMilli;
            _amount.text = "Miktar " + NumberFormat.Amount(amount) + " · " + PercentText(_amountSlider.Value);

            if (_isSelling)
            {
                RefreshSell();
            }
            else
            {
                RefreshBuy();
            }
        }

        private void RefreshSell()
        {
            _ownPrice.text = NumberFormat.Amount(MarketCommands.ListPriceMilli(_session.World, _resource, PricePermille));
            _priceChange.text = "· " + PriceText(PricePermille);
            long sell = SellAmountMilli;
            _sellButton.SetAvailable(sell > 0);
            _sellLabel.text = sell > 0 ? "SAT " + NumberFormat.Amount(sell) : _session.PlayerStockMilli(_resource) > 0 ? PickAmountText : "STOK YOK";
        }

        private void RefreshBuy()
        {
            WorldState world = _session.World;
            long amount = BuyAmountMilli;
            bool canBuy = amount > 0;

            _buyButton.SetAvailable(canBuy);
            if (canBuy)
            {
                long cost = MarketCommands.BuyCostMilli(_session.Definition, world, _session.Player, _seller, _resource, amount);
                _buyLabel.text = "AL " + NumberFormat.Amount(amount) + " · " + NumberFormat.Compact(cost / EconomyDefinition.MilliPerUnit);
            }
            else
            {
                _buyLabel.text = BuyBlockText(BuyBlock());
            }
        }

        // Alınacak miktar sıfırken nedeni: tek birim bile alınamıyorsa engel, alınabiliyorsa çubuk sıfırdadır.
        private TradeBlock BuyBlock()
        {
            if (_seller == NoSeller)
            {
                return TradeBlock.NoOffer;
            }

            long least = Math.Min(EconomyDefinition.MilliPerUnit, MarketCommands.OfferMilli(_session.World, _seller, _resource));
            TradeBlock block = MarketCommands.CheckBuy(_session.Definition, _session.World, _session.Player, _seller, _resource, least);
            return block == TradeBlock.None ? TradeBlock.NoAmount : block;
        }

        private static string BuyBlockText(TradeBlock block)
        {
            switch (block)
            {
                case TradeBlock.AtWar: return "SAVAŞTASINIZ";
                case TradeBlock.NoRoute: return "YOL YOK";
                case TradeBlock.NoAmount: return PickAmountText;
                case TradeBlock.NoMoney: return "NAKİT YETMİYOR";
                default: return "TEKLİF YOK";
            }
        }

        private void PickSeller(int seller)
        {
            _seller = seller;
            Refresh();
        }

        private void OpenDetail()
        {
            _detail.Open(_resource);
        }

        private void OnBuy()
        {
            long amount = BuyAmountMilli;
            if (_seller != NoSeller && _session.BuyOffer(_seller, _resource, amount))
            {
                Debug.Log("GeoWarUi market buy=" + _session.Definition.ResourceKeys[_resource] + " seller=" + _session.CountryKey(_seller) + " amount=" + amount);
                _traded();
            }
        }

        private void OnSell()
        {
            long amount = SellAmountMilli;
            if (_session.ListForSale(_resource, amount, PricePermille))
            {
                Debug.Log("GeoWarUi market list=" + _session.Definition.ResourceKeys[_resource] + " amount=" + amount + " price=" + PricePermille);
                _traded();
            }
        }

        private void OnWithdraw()
        {
            if (_session.WithdrawOffer(_resource))
            {
                Debug.Log("GeoWarUi market withdraw=" + _session.Definition.ResourceKeys[_resource]);
                _traded();
            }
        }
    }
}
