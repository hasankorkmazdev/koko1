using System;
using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Şehir panelindeki YÜKSELT düğmesinden açılan küçük pencere: yeni seviye, üretim, süre ve harcanacaklar.
    // Yükseltme yalnızca buradaki düğmeyle başlar.
    public sealed class UpgradeView
    {
        private const int NoSlot = -1;
        private const int NoResource = FacilityText.NoResource;
        private const float IconStroke = 2f;
        private const string ChangeArrow = " → ";
        private const string UpgradeIcon = "upgrade";

        private static readonly Color Muted = UiColors.Hex("#B5AE92");

        private readonly GameSession _session;
        private readonly FacilityText _text;
        private readonly Action _changed;
        private readonly VisualElement _scrim;
        private readonly MetalPanel _window;
        private readonly Label _name;
        private readonly Label _level;
        private readonly VisualElement _rateRow;
        private readonly Label _rateCaption;
        private readonly VisualElement _rateIconHolder;
        private readonly Label _rate;
        private readonly Label _days;
        private readonly VisualElement _costs;
        private readonly MetalPanel _confirm;
        private readonly IconElement _confirmIcon;
        private readonly Label _confirmLabel;

        // İlk bedel paradır; gerisi tesisin malzemeleri, veri dosyasındaki sırayla.
        private readonly List<Label> _needLabels = new List<Label>();
        private readonly List<Label> _stockLabels = new List<Label>();

        private int _slot = NoSlot;

        public UpgradeView(VisualElement frame, GameSession session, FacilityText text, Action changed)
        {
            _session = session;
            _text = text;
            _changed = changed;

            _scrim = new MetalPanel().WithGradient(UiColors.Clear, UiColors.Clear).WithClick(Close);
            _scrim.AddToClassList("gw-scrim");
            _scrim.style.display = DisplayStyle.None;
            frame.Add(_scrim);

            _window = new MetalPanel().WithGradient(UiBuilder.PanelTop, UiBuilder.PanelBottom).WithRivets();
            _window.AddToClassList("gw-tax");
            _window.style.display = DisplayStyle.None;
            frame.Add(_window);

            VisualElement header = UiBuilder.Passive(_window, "gw-info-header");
            VisualElement title = UiBuilder.Passive(header, "gw-panel-title");
            UiBuilder.Text(title, "YÜKSELT", "gw-tag", "gw-tag-small");
            _name = UiBuilder.Text(title, "", "gw-panel-sub");
            UiBuilder.CloseButton(header, session, Close);

            VisualElement body = UiBuilder.Passive(_window, "gw-tax-body");
            _level = AddRow(body, "Seviye");

            _rateRow = UiBuilder.Passive(body, "gw-tax-row");
            _rateCaption = UiBuilder.Text(_rateRow, "", "gw-tax-row-caption", "gw-muted");
            _rateIconHolder = UiBuilder.Passive(_rateRow);
            _rate = UiBuilder.Text(_rateRow, "", "gw-f-700");

            _days = AddRow(body, "Süre");
            _costs = UiBuilder.Passive(body, "gw-upgrade-costs");

            _confirm = UiBuilder.GoldButton().WithClick(OnConfirm);
            _confirm.AddToClassList("gw-tax-all");
            _confirm.AddToClassList("gw-upgrade-button");
            body.Add(_confirm);
            _confirmIcon = new IconElement(session.Icons.Get(UpgradeIcon), UiColors.DarkText, 0f, true);
            _confirmIcon.AddToClassList("gw-upgrade-icon");
            _confirm.Add(_confirmIcon);
            _confirmLabel = UiBuilder.Text(_confirm, "", "gw-f-oswald-700");
        }

        public bool IsOpen
        {
            get { return _slot != NoSlot; }
        }

        public void Open(int slot)
        {
            if (!FacilityCommands.IsReadyToUpgrade(_session.Definition, _session.World, slot))
            {
                return;
            }

            _slot = slot;
            int building = _session.World.FacilityBuilding[slot];
            _name.text = _session.BuildingViews[building].Name;
            BuildRateIcon();
            BuildCosts(building);

            _scrim.BringToFront();
            _window.BringToFront();
            _scrim.style.display = DisplayStyle.Flex;
            _window.style.display = DisplayStyle.Flex;
            Refresh();
            Debug.Log("GeoWarUi upgrade open slot=" + slot);
        }

        public void Close()
        {
            if (_slot == NoSlot)
            {
                return;
            }

            _slot = NoSlot;
            _scrim.style.display = DisplayStyle.None;
            _window.style.display = DisplayStyle.None;
        }

        // Gün bitince çağrılır; stok ve hazine her gün değişir.
        public void Refresh()
        {
            if (_slot == NoSlot)
            {
                return;
            }

            EconomyDefinition definition = _session.Definition;
            WorldState world = _session.World;
            if (!FacilityCommands.IsReadyToUpgrade(definition, world, _slot))
            {
                Close();
                return;
            }

            int building = world.FacilityBuilding[_slot];
            int level = world.FacilityLevel[_slot];
            _level.text = level + ChangeArrow + (level + 1);
            _days.text = FacilityCommands.UpgradeDays(definition, building, level) + " gün";
            RefreshRate(building, level);

            long money = world.Money[_session.Player];
            long moneyNeed = FacilityCommands.UpgradeMoneyMilli(definition, building, level);
            ShowCost(0, moneyNeed, money);

            int stockBase = _session.Player * world.ResourceCount;
            int first = definition.BuildingMaterialStart[building];
            for (int i = first; i < definition.BuildingMaterialStart[building + 1]; i++)
            {
                long have = world.Stock[stockBase + definition.BuildingMaterialResource[i]];
                ShowCost(i - first + 1, FacilityCommands.UpgradeMaterialMilli(definition, i, level), have);
            }

            bool canPay = FacilityCommands.CanPayUpgrade(definition, world, _session.Player, _slot);
            Color color = canPay ? UiColors.DarkText : Muted;
            UiBuilder.ApplyGold(_confirm, canPay);
            _confirmIcon.style.display = canPay ? DisplayStyle.Flex : DisplayStyle.None;
            _confirmLabel.style.color = color;
            _confirmLabel.text = canPay ? "YÜKSELT" : money < moneyNeed ? "PARA YETMİYOR" : "MALZEME EKSİK";
        }

        private void RefreshRate(int building, int level)
        {
            WorldState world = _session.World;
            int recipe = world.FacilityRecipe[_slot];
            bool hasRate = recipe != WorldState.NoRecipe;
            _rateRow.style.display = hasRate ? DisplayStyle.Flex : DisplayStyle.None;
            if (!hasRate)
            {
                return;
            }

            int deposit = FacilityCommands.DepositPermille(world, world.FacilityCity[_slot], building);
            _rateCaption.text = _text.RateCaption(recipe);
            _rate.text = _text.CycleAmount(recipe, level, deposit) + ChangeArrow + _text.CycleAmount(recipe, level + 1, deposit);
        }

        private void BuildRateIcon()
        {
            _rateIconHolder.Clear();
            int resource = _text.ProductResource(_session.World.FacilityRecipe[_slot]);
            if (resource != NoResource)
            {
                VisualElement icon = _session.Icons.CreateResourceIcon(_session.ResourceViews[resource], IconStroke);
                icon.AddToClassList("gw-upgrade-rate-icon");
                _rateIconHolder.Add(icon);
            }
        }

        private void BuildCosts(int building)
        {
            _costs.Clear();
            _needLabels.Clear();
            _stockLabels.Clear();

            EconomyDefinition definition = _session.Definition;
            AddCost(_session.Icons.CreateMoneyIcon(), "Para");
            for (int i = definition.BuildingMaterialStart[building]; i < definition.BuildingMaterialStart[building + 1]; i++)
            {
                ResourceViewData view = _session.ResourceViews[definition.BuildingMaterialResource[i]];
                AddCost(_session.Icons.CreateResourceIcon(view, IconStroke), view.Name);
            }
        }

        private void AddCost(VisualElement icon, string name)
        {
            VisualElement cell = UiBuilder.Passive(_costs, "gw-upgrade-cost");
            icon.AddToClassList("gw-upgrade-cost-icon");
            cell.Add(icon);
            UiBuilder.Text(cell, name, "gw-stat-caption");
            _needLabels.Add(UiBuilder.Text(cell, "", "gw-upgrade-cost-value", "gw-f-700"));
            _stockLabels.Add(UiBuilder.Text(cell, "", "gw-stat-caption"));
        }

        private void ShowCost(int index, long needMilli, long haveMilli)
        {
            Color color = haveMilli < needMilli ? UiColors.Warn : UiColors.Text;
            _needLabels[index].text = NumberFormat.Amount(needMilli);
            _needLabels[index].style.color = color;
            _stockLabels[index].text = "Elde " + NumberFormat.Compact(haveMilli / EconomyDefinition.MilliPerUnit);
        }

        private static Label AddRow(VisualElement parent, string caption)
        {
            VisualElement row = UiBuilder.Passive(parent, "gw-tax-row");
            UiBuilder.Text(row, caption, "gw-tax-row-caption", "gw-muted");
            return UiBuilder.Text(row, "", "gw-f-700");
        }

        private void OnConfirm()
        {
            int slot = _slot;
            if (slot != NoSlot && _session.Upgrade(slot))
            {
                Debug.Log("GeoWarUi upgrade slot=" + slot);
                Close();
                _changed();
            }
        }
    }
}
