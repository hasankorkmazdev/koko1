using System;
using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Sabit ekran parçaları: üst bar, tarih ve hız kutusu, isyan düğmesi, renk açıklaması, yakınlaştırma ve alt şerit.
    public sealed class HudView
    {
        private const float StrokeThin = 1.8f;
        private const float StrokeMedium = 2f;
        private const float StrokeBold = 2.4f;
        private const float StrokeFit = 2.2f;
        private const float HeaderShadow = 8f;

        // GeoWar.uss içindeki .gw-cell-energy-hit taşmalarıyla aynıdır: basış o kutuda başlar, bırakış bu paylarla sayılır.
        private const float EnergyHitOutsetX = 5f;
        private const float EnergyHitOutsetTop = 3f;
        private const float EnergyHitOutsetBottom = 2f;
        private const float StockHitOutsetY = 8f;
        private const float SpeedHitOutsetX = 1f;
        private const float SpeedHitOutsetY = 9f;
        private const float AlertHitOutsetY = 8f;
        private const float ZoomHitOutsetX = 6f;
        private const float ZoomHitOutsetY = 2f;
        private const float StockGap = 2f;
        private const int StockRows = 2;
        private const float CellGap = 3f;
        private const float DockGap = 4f;
        private const float OpenCellBorder = 2f;
        private const int LowSatisfactionPercent = 50;
        private const string EnergyIcon = "bolt";
        private const string StockWarningClass = "gw-stock-warning";
        private const string StockWarningDimClass = "gw-stock-warning-dim";

        // GeoWar.uss içindeki .gw-stock-warning geçiş süresiyle aynıdır.
        private const long WarningPulseMs = 600;

        public const int NoDock = -1;
        public const int DockStock = 0;
        public const int DockFactories = 1;
        public const int DockMarket = 2;
        public const int DockEnergy = 3;
        public const int DockMilitary = 4;
        public const int DockOptions = 5;

        private static readonly string[] SpeedLabels = { "II", "1x", "2x", "3x" };

        private readonly GameSession _session;
        private readonly Action _openRebellions;
        private readonly Action<int> _openResource;
        private readonly Action _openStock;
        private readonly Action _openFactories;
        private readonly Action _openMarket;
        private readonly Action _openEnergy;
        private readonly Action _openMilitary;
        private readonly Action _openTax;
        private readonly Action _openMenu;
        private readonly List<MetalPanel> _dockButtons = new List<MetalPanel>();
        private readonly List<Label> _dockLabels = new List<Label>();
        private readonly List<IconElement> _dockIcons = new List<IconElement>();
        private readonly List<MetalPanel> _barCells = new List<MetalPanel>();
        private readonly List<Label> _barValues = new List<Label>();
        private readonly MetalPanel[] _speedButtons = new MetalPanel[SpeedLabels.Length];
        private readonly Label[] _speedLabels = new Label[SpeedLabels.Length];

        private Label _population;
        private Label _satisfaction;
        private VisualElement _satisfactionIcon;
        private Label _money;
        private Label _income;
        private Label _energy;
        private Label _date;
        private VisualElement _dayFill;
        private float _dayProgress = -1f;
        private Label _stoppedBadge;
        private Label _readyBadge;
        private Label _rebellionCount;
        private IVisualElementScheduledItem _warningPulse;
        private bool _warningDim;

        public HudView(
            VisualElement frame,
            GameSession session,
            Action zoomIn,
            Action zoomOut,
            Action fitCountry,
            Action openRebellions,
            Action<int> openResource,
            Action openStock,
            Action openFactories,
            Action openMarket,
            Action openEnergy,
            Action openMilitary,
            Action openTax,
            Action openMenu)
        {
            _session = session;
            _openResource = openResource;
            _openStock = openStock;
            _openFactories = openFactories;
            _openMarket = openMarket;
            _openEnergy = openEnergy;
            _openMilitary = openMilitary;
            _openTax = openTax;
            _openMenu = openMenu;
            _openRebellions = openRebellions;
            BuildRebellionButton(frame);
            BuildZoom(frame, zoomIn, zoomOut, fitCountry);
            BuildDock(frame);
            BuildSpeedBox(frame);
            BuildHeader(frame);
            Refresh();
            RefreshSpeed();
        }

        // Her karede çağrılır; yerleşimi bozmadan sadece çubuğu ölçekler, oyun duruyorsa hiçbir şey yapmaz.
        public void SetDayProgress(float progress)
        {
            if (progress != _dayProgress)
            {
                _dayProgress = progress;
                _dayFill.style.scale = new Scale(new Vector2(progress, 1f));
            }
        }

        // Gün bitince çağrılır; her karede değil.
        public void Refresh()
        {
            _population.text = NumberFormat.Compact(_session.World.CountryPopulation[_session.Player]);

            int satisfaction = _session.PlayerSatisfactionPercent();
            _satisfaction.text = satisfaction.ToString();
            bool isLowSatisfaction = satisfaction < LowSatisfactionPercent;
            _satisfaction.style.color = isLowSatisfaction ? UiColors.Warn : UiColors.Good;
            _session.Icons.ShowSatisfaction(_satisfactionIcon, isLowSatisfaction);

            _money.text = NumberFormat.Compact(_session.PlayerMoney());
            long income = _session.MoneyChangePerDay / EconomyDefinition.MilliPerUnit;
            _income.text = NumberFormat.Signed(income);
            _income.style.color = income < 0 ? UiColors.Warn : UiColors.Good;

            _energy.text = "%" + _session.PlayerEnergyPercent();
            _date.text = _session.DateText();

            RefreshBar();

            SetBadge(_stoppedBadge, _session.StoppedFacilityCount);
            SetBadge(_readyBadge, _session.ReadyFacilityCount);

            // İsyan düğmesi yalnızca isyan veya okunmamış şehir kaybı varken görünür.
            int rebellions = _session.RebellionCities.Count;
            _rebellionCount.text = rebellions.ToString();
            _rebellionCount.parent.style.display = rebellions > 0 || _session.HasUnreadLosses ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void BuildHeader(VisualElement frame)
        {
            MetalPanel header = new MetalPanel()
                .WithGradient(UiColors.HeaderTop, UiColors.HeaderBottom)
                .WithInsets(UiColors.Clear, UiColors.HeaderInset)
                .WithRivets()
                .WithShadow(HeaderShadow);
            header.AddToClassList("gw-header");
            frame.Add(header);

            VisualElement top = UiBuilder.Box(header, "gw-header-top");
            top.pickingMode = PickingMode.Ignore;
            AddFlag(top);

            VisualElement cells = UiBuilder.Box(top, "gw-header-cells");
            cells.pickingMode = PickingMode.Ignore;
            _population = AddIconCell(cells, "Nüfus", 0f, _session.Icons.CreatePopulationIcon());
            _satisfactionIcon = _session.Icons.CreateSatisfactionIcon();
            _satisfaction = AddIconCell(cells, "Memnuniyet", CellGap, _satisfactionIcon);
            AddMoneyCell(cells);
            AddEnergyCell(cells);

            // Bitmek üzere olan kaynakların çerçeveleri birlikte atar; uyarı yokken saat durur.
            _warningPulse = header.schedule.Execute(PulseWarnings).Every(WarningPulseMs);
            _warningPulse.Pause();

            AddStockCells(header);
        }

        private void AddFlag(VisualElement parent)
        {
            foreach (FlagData flag in _session.Ui.Flags)
            {
                if (flag.Key == _session.Ui.PlayerCountry)
                {
                    var element = new FlagElement(flag);
                    element.AddToClassList("gw-flag");
                    parent.Add(element);
                    return;
                }
            }
        }

        private static Label AddIconCell(VisualElement parent, string caption, float marginLeft, VisualElement icon)
        {
            VisualElement cell = UiBuilder.Box(parent, "gw-cell");
            cell.pickingMode = PickingMode.Ignore;
            cell.style.marginLeft = marginLeft;
            UiBuilder.Text(cell, caption, "gw-cell-caption");
            return AddIconValue(cell, icon);
        }

        private static Label AddIconValue(VisualElement cell, VisualElement icon)
        {
            VisualElement valueRow = UiBuilder.Passive(cell, "gw-value-row");
            icon.AddToClassList("gw-cell-icon");
            valueRow.Add(icon);
            return UiBuilder.Text(valueRow, "", "gw-cell-value", "gw-f-700");
        }

        private static MetalPanel AddClickCell(VisualElement parent, string widthClass, Action click)
        {
            MetalPanel cell = new MetalPanel().WithGradient(UiColors.Well, UiColors.Well).WithClick(click);
            cell.AddToClassList("gw-cell");
            cell.AddToClassList(widthClass);
            cell.style.marginLeft = CellGap;
            parent.Add(cell);
            return cell;
        }

        // Enerjiye dokununca Enerji ekranı açılır. Kutu dar olduğu için dokunma alanı üst barın sağ ve üst kenarına kadar uzanır.
        private void AddEnergyCell(VisualElement parent)
        {
            MetalPanel cell = AddClickCell(parent, "gw-cell-narrow", _openEnergy).WithHitOutset(EnergyHitOutsetX, EnergyHitOutsetTop, EnergyHitOutsetBottom);
            UiBuilder.Text(cell, "Enerji", "gw-cell-caption");
            var icon = new IconElement(_session.Icons.Get(EnergyIcon), UiColors.Gold, 0f, true);
            icon.AddToClassList("gw-cell-icon-bolt");
            _energy = AddIconValue(cell, icon);
            UiBuilder.Box(cell, "gw-cell-energy-hit");
        }

        private void AddMoneyCell(VisualElement parent)
        {
            // Hazineye dokununca ülkenin vergisi açılır.
            MetalPanel cell = AddClickCell(parent, "gw-cell-wide", _openTax);

            VisualElement captionRow = UiBuilder.Box(cell, "gw-cell-caption-row");
            captionRow.pickingMode = PickingMode.Ignore;
            UiBuilder.Text(captionRow, "Hazine", "gw-cell-caption");
            _income = UiBuilder.Text(captionRow, "", "gw-cell-income", "gw-f-600");

            _money = AddIconValue(cell, _session.Icons.CreateTreasuryIcon());
            _money.style.color = UiColors.Gold;
        }

        // Kutular satırlara eşit bölünür; dokunma alanı dış kenarlarda taşar, kutu araları ortadan ayrılır.
        private void AddStockCells(VisualElement parent)
        {
            int count = _session.Bar.Items.Length;
            int perRow = (count + StockRows - 1) / StockRows;
            float halfGap = StockGap * 0.5f;
            VisualElement row = null;

            for (int i = 0; i < count; i++)
            {
                int index = i;
                int rowIndex = i / perRow;
                bool startsRow = i % perRow == 0;
                if (startsRow)
                {
                    row = UiBuilder.Passive(parent, "gw-stock-row");
                }

                MetalPanel cell = new MetalPanel()
                    .WithGradient(UiColors.Well, UiColors.Well)
                    .WithHitOutset(
                        halfGap,
                        rowIndex == 0 ? StockHitOutsetY : halfGap,
                        rowIndex == StockRows - 1 ? StockHitOutsetY : halfGap)
                    .WithClick(() => _openResource(index));
                cell.AddToClassList("gw-stock");
                cell.style.marginLeft = startsRow ? 0f : StockGap;
                row.Add(cell);
                _barCells.Add(cell);
                _barValues.Add(null);
            }

            RebuildBar();
        }

        // Raptiyeyle kutunun kaynağı değişince kutular yeniden çizilir.
        public void RebuildBar()
        {
            for (int i = 0; i < _barCells.Count; i++)
            {
                MetalPanel cell = _barCells[i];
                cell.Clear();

                ResourceViewData view = _session.ResourceViews[_session.Bar.Items[i]];
                VisualElement icon = _session.Icons.CreateResourceIcon(view, StrokeMedium);
                icon.AddToClassList("gw-stock-icon");
                cell.Add(icon);

                _barValues[i] = UiBuilder.Text(cell, "", "gw-stock-value", "gw-f-600");
            }

            RefreshBar();
        }

        // Açık kaynak penceresinin kutusu altın çerçeveyle işaretlenir.
        public void SetOpenCell(int cellIndex)
        {
            for (int i = 0; i < _barCells.Count; i++)
            {
                if (i == cellIndex)
                {
                    UiBuilder.SetBorderWidth(_barCells[i], OpenCellBorder);
                    UiBuilder.SetBorder(_barCells[i], UiColors.SelectedBorder);
                }
                else
                {
                    ClearCellBorder(_barCells[i]);
                }
            }
        }

        private static void ClearCellBorder(VisualElement cell)
        {
            cell.style.borderTopWidth = StyleKeyword.Null;
            cell.style.borderBottomWidth = StyleKeyword.Null;
            cell.style.borderLeftWidth = StyleKeyword.Null;
            cell.style.borderRightWidth = StyleKeyword.Null;
            cell.style.borderTopColor = StyleKeyword.Null;
            cell.style.borderBottomColor = StyleKeyword.Null;
            cell.style.borderLeftColor = StyleKeyword.Null;
            cell.style.borderRightColor = StyleKeyword.Null;
        }

        private void RefreshBar()
        {
            bool anyWarning = false;
            for (int i = 0; i < _barValues.Count; i++)
            {
                int resource = _session.Bar.Items[i];
                long stock = _session.PlayerStock(resource);
                _barValues[i].text = NumberFormat.Compact(stock);
                _barValues[i].style.color = stock < _session.ResourceViews[resource].LowWarning ? UiColors.Warn : UiColors.Text;

                bool warning = StockReport.RunsOutWithin(_session.World, _session.Player, resource, _session.Ui.BarWarningDays);
                _barCells[i].EnableInClassList(StockWarningClass, warning);
                if (!warning)
                {
                    _barCells[i].RemoveFromClassList(StockWarningDimClass);
                }

                anyWarning |= warning;
            }

            if (anyWarning)
            {
                _warningPulse.Resume();
            }
            else
            {
                _warningPulse.Pause();
            }
        }

        // Atışın kendisi USS geçişidir; burada yalnızca yönü değişir.
        private void PulseWarnings()
        {
            _warningDim = !_warningDim;
            for (int i = 0; i < _barCells.Count; i++)
            {
                MetalPanel cell = _barCells[i];
                cell.EnableInClassList(StockWarningDimClass, _warningDim && cell.ClassListContains(StockWarningClass));
            }
        }

        private void BuildSpeedBox(VisualElement frame)
        {
            MetalPanel box = new MetalPanel()
                .WithGradient(UiColors.HeaderTop, UiColors.HeaderBottom)
                .WithRivets()
                .WithShadow(HeaderShadow);
            box.AddToClassList("gw-speed-box");
            frame.Add(box);

            VisualElement dateColumn = UiBuilder.Passive(box, "gw-date-column");
            _date = UiBuilder.Text(dateColumn, "", "gw-date", "gw-f-courier-700");
            VisualElement dayBar = UiBuilder.Passive(dateColumn, "gw-day-bar");
            _dayFill = UiBuilder.Passive(dayBar, "gw-day-fill");
            _dayFill.usageHints = UsageHints.DynamicTransform;
            SetDayProgress(_session.DayProgress);

            for (int i = 0; i < SpeedLabels.Length; i++)
            {
                int level = i;
                MetalPanel button = new MetalPanel()
                    .WithHitOutset(SpeedHitOutsetX, SpeedHitOutsetY)
                    .WithClick(() => SelectSpeed(level));
                button.AddToClassList("gw-speed");
                box.Add(button);
                _speedButtons[i] = button;
                _speedLabels[i] = UiBuilder.Text(button, SpeedLabels[i], "gw-speed-label", "gw-f-oswald-700");
            }
        }

        private void SelectSpeed(int level)
        {
            _session.SetSpeed(level);
            RefreshSpeed();
            Debug.Log("GeoWarUi speed=" + level);
        }

        // Oyun başka yerden durdurulunca da hız düğmeleri güncellenir.
        public void RefreshSpeed()
        {
            for (int i = 0; i < _speedButtons.Length; i++)
            {
                bool active = _session.Speed == i;
                _speedButtons[i]
                    .WithGradient(active ? UiColors.ActiveTop : UiColors.ButtonTop, active ? UiColors.ActiveBottom : UiColors.ButtonBottom)
                    .WithInsets(active ? UiColors.ActiveInset : UiColors.ButtonInset, UiColors.Clear);
                _speedLabels[i].style.color = active ? UiColors.DarkText : UiColors.Text;
            }
        }

        private void BuildRebellionButton(VisualElement frame)
        {
            MetalPanel button = UiBuilder.MetalButton().WithHitOutset(0f, AlertHitOutsetY).WithClick(_openRebellions);
            button.AddToClassList("gw-alert");
            frame.Add(button);

            var icon = new IconElement(_session.Icons.Get("rebel"), UiColors.Warn, 0f, true);
            icon.AddToClassList("gw-alert-icon");
            button.Add(icon);
            _rebellionCount = UiBuilder.Text(button, "", "gw-alert-count", "gw-f-700");
        }

        private void BuildZoom(VisualElement frame, Action zoomIn, Action zoomOut, Action fitCountry)
        {
            VisualElement zoom = UiBuilder.Box(frame, "gw-zoom");
            zoom.pickingMode = PickingMode.Ignore;
            AddZoomButton(zoom, "plus", StrokeBold, zoomIn);
            AddZoomButton(zoom, "minus", StrokeBold, zoomOut);
            AddZoomButton(zoom, "fit", StrokeFit, fitCountry);
        }

        private void AddZoomButton(VisualElement parent, string iconKey, float stroke, Action action)
        {
            MetalPanel button = UiBuilder.MetalButton().WithHitOutset(ZoomHitOutsetX, ZoomHitOutsetY).WithClick(action);
            button.AddToClassList("gw-zoom-button");
            parent.Add(button);

            var icon = new IconElement(_session.Icons.Get(iconKey), UiColors.Text, stroke);
            icon.AddToClassList("gw-zoom-icon");
            button.Add(icon);
        }

        private void BuildDock(VisualElement frame)
        {
            MetalPanel dock = new MetalPanel().WithGradient(UiColors.Well, UiColors.Well).WithRivets();
            dock.AddToClassList("gw-dock");
            frame.Add(dock);

            AddDockButton(dock, "box", "Stok", 0f, _openStock);
            MetalPanel factories = AddDockButton(dock, "factory", "Fabrikalar", DockGap, _openFactories);
            _readyBadge = UiBuilder.Text(factories, "", "gw-dock-badge", "gw-dock-badge-ready", "gw-f-700");
            _stoppedBadge = UiBuilder.Text(factories, "", "gw-dock-badge", "gw-dock-badge-stopped", "gw-f-700");
            AddDockButton(dock, "chart", "Pazar", DockGap, _openMarket);
            AddDockButton(dock, EnergyIcon, "Enerji", DockGap, _openEnergy);
            AddDockButton(dock, "shield", "Savunma", DockGap, _openMilitary);
            AddDockButton(dock, "gear", "Seçenekler", DockGap, _openMenu);
        }

        // Düğmenin köşesindeki sayı; sıfırken görünmez.
        private static void SetBadge(Label badge, int count)
        {
            badge.text = count.ToString();
            badge.style.display = count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private MetalPanel AddDockButton(VisualElement parent, string iconKey, string text, float marginLeft, Action action)
        {
            MetalPanel button = UiBuilder.MetalButton().WithClick(action);
            button.WithInsets(UiColors.ButtonInset, UiColors.ButtonInsetBottom);
            button.AddToClassList("gw-dock-button");
            button.style.marginLeft = marginLeft;
            parent.Add(button);

            var icon = new IconElement(_session.Icons.Get(iconKey), UiColors.Text, StrokeThin);
            icon.AddToClassList("gw-dock-icon");
            button.Add(icon);

            _dockButtons.Add(button);
            _dockIcons.Add(icon);
            _dockLabels.Add(UiBuilder.Text(button, text, "gw-dock-label", "gw-f-600"));
            return button;
        }

        // Açık ekranın düğmesi altın görünür.
        public void SetActiveDock(int dock)
        {
            for (int i = 0; i < _dockButtons.Count; i++)
            {
                bool active = i == dock;
                _dockButtons[i]
                    .WithGradient(active ? UiColors.ActiveTop : UiColors.ButtonTop, active ? UiColors.ActiveBottom : UiColors.ButtonBottom)
                    .WithInsets(active ? UiColors.ActiveInset : UiColors.ButtonInset, active ? UiColors.Clear : UiColors.ButtonInsetBottom);
                _dockLabels[i].style.color = active ? UiColors.DarkText : UiColors.Text;
                _dockIcons[i].SetColor(active ? UiColors.DarkText : UiColors.Text);
            }
        }

    }

    public static class UiBuilder
    {
        private const float HeaderIconStroke = 2.4f;

        // Küçük düğmelerin dokunma alanı görünenden geniştir.
        public const float SmallButtonHitOutset = 6f;

        public static readonly Color PanelTop = UiColors.Hex("#2D2C20");
        public static readonly Color PanelBottom = UiColors.Hex("#1C1B13");

        private static readonly Color GoldDisabled = UiColors.Hex("#2C2B20");

        public static void NoAction()
        {
        }

        public static MetalPanel MetalButton()
        {
            return new MetalPanel()
                .WithGradient(UiColors.ButtonTop, UiColors.ButtonBottom)
                .WithInsets(UiColors.ButtonInset, UiColors.Clear);
        }

        public static MetalPanel GoldButton()
        {
            return new MetalPanel()
                .WithGradient(UiColors.ActiveTop, UiColors.ActiveBottom)
                .WithInsets(UiColors.ActiveInset, UiColors.Clear);
        }

        // Geri alınamayan işin kırmızı düğmesi.
        public static MetalPanel DangerButton()
        {
            return new MetalPanel()
                .WithGradient(UiColors.DangerTop, UiColors.DangerBottom)
                .WithInsets(UiColors.DangerInset, UiColors.Clear);
        }

        // Altın düğmenin yazısının soluna simge koyar; yazı eklenmeden önce çağrılır.
        public static IconElement AddButtonIcon(MetalPanel button, GameSession session, string iconKey)
        {
            button.AddToClassList("gw-icon-label-button");
            var icon = new IconElement(session.Icons.Get(iconKey), UiColors.DarkText, 0f, true);
            icon.AddToClassList("gw-button-icon");
            button.Add(icon);
            return icon;
        }

        public static void ApplyGold(MetalPanel button, bool enabled)
        {
            if (enabled)
            {
                button.WithGradient(UiColors.ActiveTop, UiColors.ActiveBottom).WithInsets(UiColors.ActiveInset, UiColors.Clear);
            }
            else
            {
                button.WithGradient(GoldDisabled, GoldDisabled).WithInsets(UiColors.Clear, UiColors.Clear);
            }
        }

        public static void SetBorderWidth(VisualElement element, float width)
        {
            element.style.borderTopWidth = width;
            element.style.borderBottomWidth = width;
            element.style.borderLeftWidth = width;
            element.style.borderRightWidth = width;
        }

        public static void SetBorder(VisualElement element, Color color)
        {
            element.style.borderTopColor = color;
            element.style.borderBottomColor = color;
            element.style.borderLeftColor = color;
            element.style.borderRightColor = color;
        }

        // Dokunuşu tutmayan, yalnızca düzen kuran kutu.
        public static VisualElement Passive(VisualElement parent, params string[] classes)
        {
            VisualElement element = Box(parent, classes);
            element.pickingMode = PickingMode.Ignore;
            return element;
        }

        // Onay penceresinin yan yana duran düğmelerinden biri.
        public static MetalPanel AddPopupButton(VisualElement parent, MetalPanel button, Action click)
        {
            button.WithClick(click);
            button.AddToClassList("gw-tax-all");
            button.AddToClassList("gw-survey-button");
            parent.Add(button);
            return button;
        }

        // Pencere başlığının kapatma ve geri düğmesi.
        public static MetalPanel HeaderButton(VisualElement parent, GameSession session, string iconKey, string iconClass, Action click)
        {
            MetalPanel button = MetalButton().WithHitOutset(SmallButtonHitOutset, SmallButtonHitOutset).WithClick(click);
            button.AddToClassList("gw-icon-button");
            parent.Add(button);
            var icon = new IconElement(session.Icons.Get(iconKey), UiColors.Text, HeaderIconStroke);
            icon.AddToClassList(iconClass);
            button.Add(icon);
            return button;
        }

        // Sekme ve miktar düğmeleri: seçili olan altın görünür.
        public static void StyleChoice(MetalPanel button, Label label, bool active)
        {
            button
                .WithGradient(active ? UiColors.ActiveTop : UiColors.ButtonTop, active ? UiColors.ActiveBottom : UiColors.ButtonBottom)
                .WithInsets(active ? UiColors.ActiveInset : UiColors.ButtonInset, UiColors.Clear);
            label.style.color = active ? UiColors.DarkText : UiColors.Text;
        }

        public static ScrollView HorizontalScroll(VisualElement parent, string className)
        {
            return MakeScroll(parent, ScrollViewMode.Horizontal, className);
        }

        public static ScrollView VerticalScroll(VisualElement parent, string className)
        {
            return MakeScroll(parent, ScrollViewMode.Vertical, className);
        }

        private static ScrollView MakeScroll(VisualElement parent, ScrollViewMode mode, string className)
        {
            var scroll = new ScrollView(mode)
            {
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                verticalScrollerVisibility = ScrollerVisibility.Hidden,
                touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped
            };
            scroll.AddToClassList(className);
            parent.Add(scroll);
            return scroll;
        }

        public static VisualElement Box(VisualElement parent, params string[] classes)
        {
            var element = new VisualElement();
            foreach (string className in classes)
            {
                element.AddToClassList(className);
            }

            parent.Add(element);
            return element;
        }

        public static Label Text(VisualElement parent, string text, params string[] classes)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            foreach (string className in classes)
            {
                label.AddToClassList(className);
            }

            parent.Add(label);
            return label;
        }
    }
}
