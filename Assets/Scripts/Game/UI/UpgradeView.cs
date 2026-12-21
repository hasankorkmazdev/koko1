using System;
using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // GELİŞTİR düğmelerinden açılan küçük pencere: yeni seviye, üretim, süre ve harcanacaklar. Yükseltme yalnızca buradaki düğmeyle başlar.
    // Şehir panelinden tek tesisle, Fabrikalar ekranından türün hazır tesislerinin tümüyle açılır; ikisi de aynı hesabı kullanır.
    public sealed class UpgradeView : WindowBase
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
        private readonly Label _count;
        private readonly Label _level;
        private readonly VisualElement _rateRow;
        private readonly Label _rateCaption;
        private readonly VisualElement _rateIconHolder;
        private readonly Label _rate;
        private readonly Label _days;
        private readonly VisualElement _costs;
        private readonly Label _shortage;
        private readonly MetalPanel _confirm;
        private readonly IconElement _confirmIcon;
        private readonly Label _confirmLabel;

        // İlk bedel paradır; gerisi tesisin malzemeleri, veri dosyasındaki sırayla.
        private readonly List<Label> _needLabels = new List<Label>();
        private readonly List<Label> _stockLabels = new List<Label>();

        private readonly List<int> _ready = new List<int>();
        private readonly List<int> _paid = new List<int>();

        private int _building = WorldState.NoBuilding;

        // Tek tesis için açıldıysa o tesis; türün tümü için açıldıysa NoSlot.
        private int _slot = NoSlot;

        public UpgradeView(VisualElement frame, GameSession session, FacilityText text, Action changed)
            : base(frame, session, WindowKind.Popup, "GELİŞTİR", "gw-tax")
        {
            _session = session;
            _text = text;
            _changed = changed;

            VisualElement body = UiBuilder.Passive(Root, "gw-tax-body");
            _count = AddRow(body, "Hazır tesis");
            _level = AddRow(body, "Seviye");

            _rateRow = UiBuilder.Passive(body, "gw-tax-row");
            _rateCaption = UiBuilder.Text(_rateRow, "", "gw-tax-row-caption", "gw-muted");
            _rateIconHolder = UiBuilder.Passive(_rateRow);
            _rate = UiBuilder.Text(_rateRow, "", "gw-f-700");

            _days = AddRow(body, "Süre");
            _costs = UiBuilder.Passive(body, "gw-upgrade-costs");
            _shortage = UiBuilder.Text(body, "", "gw-info-text", "gw-advice-shortage");

            _confirm = UiBuilder.GoldButton().WithClick(OnConfirm);
            _confirm.AddToClassList("gw-tax-all");
            body.Add(_confirm);
            _confirmIcon = UiBuilder.AddButtonIcon(_confirm, session, UpgradeIcon);
            _confirmLabel = UiBuilder.Text(_confirm, "", "gw-f-oswald-700");
        }

        public void Open(int slot)
        {
            Open(_session.World.FacilityBuilding[slot], slot);
        }

        // Türün hazır tesislerinin tümü; nakit ve malzeme hepsine yetmiyorsa yettiği kadarı.
        public void OpenAll(int building)
        {
            Open(building, NoSlot);
        }

        private void Open(int building, int slot)
        {
            _building = building;
            _slot = slot;
            CollectReady();
            if (_ready.Count == 0)
            {
                return;
            }

            SetBuildingIcon(building);
            SetSubtitle(_session.BuildingViews[building].Name);
            BuildRateIcon(_ready[0]);
            BuildCosts(building);

            Show();
            Refresh();
            Debug.Log("GeoWarUi upgrade open building=" + _session.Definition.BuildingKeys[building] + " ready=" + _ready.Count + " paid=" + _paid.Count);
        }

        private void CollectReady()
        {
            FacilityCommands.CollectReady(_session.Definition, _session.World, _session.Player, _building, _ready);
            if (_slot != NoSlot)
            {
                _ready.RemoveAll(slot => slot != _slot);
            }

            FacilityCommands.CollectAffordable(_session.Definition, _session.World, _session.Player, _ready, _paid);
        }

        // Gün bitince çağrılır; stok ve hazine her gün değişir.
        protected override void RefreshContent()
        {
            CollectReady();
            if (_ready.Count == 0)
            {
                Close();
                return;
            }

            EconomyDefinition definition = _session.Definition;
            WorldState world = _session.World;
            _count.text = _ready.Count.ToString();
            SetRowVisible(_count, _ready.Count > 1);

            // Yazılan bedel, düğmeye basınca harcanacak olandır; hiçbirine yetmiyorsa hepsinin bedeli görünür.
            List<int> shown = _paid.Count > 0 ? _paid : _ready;
            ShowLevelsAndDays(shown);
            RefreshRate(shown);

            var lacking = new List<string>();
            long money = world.Money[_session.Player];
            ShowCost(0, OrderCosts.UpgradeMoneyMilli(definition, world, shown), money);
            AddLacking(lacking, "Nakit", OrderCosts.UpgradeMoneyMilli(definition, world, _ready), money);

            int stockBase = _session.Player * world.ResourceCount;
            int first = definition.BuildingMaterialStart[_building];
            for (int i = first; i < definition.BuildingMaterialStart[_building + 1]; i++)
            {
                int resource = definition.BuildingMaterialResource[i];
                long have = world.Stock[stockBase + resource];
                ShowCost(i - first + 1, OrderCosts.UpgradeMaterialMilli(definition, world, shown, i), have);
                AddLacking(lacking, _session.ResourceViews[resource].Name, OrderCosts.UpgradeMaterialMilli(definition, world, _ready, i), have);
            }

            bool canPay = _paid.Count > 0;
            bool isPartial = canPay && _paid.Count < _ready.Count;
            _shortage.style.display = isPartial ? DisplayStyle.Flex : DisplayStyle.None;
            _shortage.text = string.Join(" ve ", lacking) + " " + _paid.Count + " tesise yetiyor, " + (_ready.Count - _paid.Count) + " tesis bekler.";

            Color color = canPay ? UiColors.DarkText : Muted;
            UiBuilder.ApplyGold(_confirm, canPay);
            _confirmIcon.style.display = canPay ? DisplayStyle.Flex : DisplayStyle.None;
            _confirmLabel.style.color = color;
            _confirmLabel.text = canPay ? _paid.Count > 1 ? _paid.Count + " TESİSİ GELİŞTİR" : "GELİŞTİR"
                : lacking.Contains("Nakit") ? "NAKİT YETMİYOR" : "MALZEME EKSİK";
        }

        private static void AddLacking(List<string> lacking, string name, long needMilli, long haveMilli)
        {
            if (needMilli > haveMilli)
            {
                lacking.Add(lacking.Count == 0 ? name : NumberFormat.Lower(name));
            }
        }

        // Farklı seviyeler birlikte yükselirse aralık yazılır: "I-II → II-III".
        private void ShowLevelsAndDays(List<int> slots)
        {
            WorldState world = _session.World;
            int lowest = int.MaxValue;
            int highest = 0;
            foreach (int slot in slots)
            {
                lowest = Mathf.Min(lowest, world.FacilityLevel[slot]);
                highest = Mathf.Max(highest, world.FacilityLevel[slot]);
            }

            int city = world.FacilityCity[slots[0]];
            _level.text = Range(NumberFormat.Roman(lowest), NumberFormat.Roman(highest)) + ChangeArrow + Range(NumberFormat.Roman(lowest + 1), NumberFormat.Roman(highest + 1));
            _days.text = Range(
                OrderCosts.UpgradeDays(_session.Definition, world, city, _building, lowest).ToString(),
                OrderCosts.UpgradeDays(_session.Definition, world, city, _building, highest).ToString()) + " gün";
        }

        private static string Range(string from, string to)
        {
            return from == to ? from : from + "-" + to;
        }

        private static void SetRowVisible(Label value, bool visible)
        {
            value.parent.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // Üretim artışı tek tesiste yazılır; türün tesisleri farklı ürün yapabilir.
        private void RefreshRate(List<int> slots)
        {
            WorldState world = _session.World;
            int slot = slots[0];
            int recipe = world.FacilityRecipe[slot];
            bool hasRate = _ready.Count == 1 && recipe != WorldState.NoRecipe;
            _rateRow.style.display = hasRate ? DisplayStyle.Flex : DisplayStyle.None;
            if (!hasRate)
            {
                return;
            }

            int level = world.FacilityLevel[slot];
            int deposit = FacilityCommands.DepositPermille(world, world.FacilityCity[slot], _building);
            _rateCaption.text = _text.RateCaption(recipe);
            _rate.text = _text.DailyAmount(recipe, level, deposit) + ChangeArrow + _text.DailyAmount(recipe, level + 1, deposit);
        }

        private void BuildRateIcon(int slot)
        {
            _rateIconHolder.Clear();
            int resource = _text.ProductResource(_session.World.FacilityRecipe[slot]);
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
            AddCost(_session.Icons.CreateMoneyIcon(), "Nakit");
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
            _stockLabels[index].text = NumberFormat.Compact(haveMilli / EconomyDefinition.MilliPerUnit);
        }

        private static Label AddRow(VisualElement parent, string caption)
        {
            VisualElement row = UiBuilder.Passive(parent, "gw-tax-row");
            UiBuilder.Text(row, caption, "gw-tax-row-caption", "gw-muted");
            return UiBuilder.Text(row, "", "gw-f-700");
        }

        private void OnConfirm()
        {
            if (_session.Upgrade(_paid))
            {
                Debug.Log("GeoWarUi upgrade building=" + _session.Definition.BuildingKeys[_building] + " count=" + _paid.Count);
                Close();
                _changed();
            }
        }
    }
}
