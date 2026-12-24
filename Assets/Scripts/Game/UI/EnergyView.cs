using System;
using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Enerji ekranı tek sayfadır: üstte durum ve dağıtım, altında şebeke, en altta santraller. Kurallar docs/ENERGY.md dosyasındadır.
    // Ayarlar ülke genelidir; büyük ülkede şehir şehir uğraştırmaz.
    public sealed class EnergyView : WindowBase
    {
        private const int PercentDivisor = 10;
        private const int FullPermille = EconomyDefinition.Permille;
        private const int HundredPercent = 100;
        private const float CellGap = 3f;
        private const float StrokeIcon = 1.6f;
        private const float StrokeCost = 2f;
        private const string ChangeArrow = " → ";
        private const string MinusSign = "−";
        private const string NoOutput = "—";
        private const string Separator = " · ";

        private static readonly Color Muted = UiColors.Hex("#B5AE92");
        private static readonly string[] PriorityNames = { "Eşit", "Önce fabrika", "Önce halk" };

        private sealed class CostCell
        {
            public int Resource;
            public Label Value;
        }

        private sealed class PlantRow
        {
            public VisualElement Root;
            public Label State;
            public Label Output;
        }

        private readonly GameSession _session;
        private readonly Action _closed;
        private readonly Action _changed;

        private readonly Label _ratio;
        private readonly VisualElement _fill;
        private readonly Label _produced;
        private readonly Label _lost;
        private readonly Label _delivered;
        private readonly Label _demand;
        private readonly Label _wasted;
        private readonly Label _people;
        private readonly Label _factories;
        private readonly MetalPanel[] _priorityButtons = new MetalPanel[PriorityNames.Length];
        private readonly Label[] _priorityLabels = new Label[PriorityNames.Length];

        private readonly Label _gridTitle;
        private readonly Label _gridCapacity;
        private readonly Label _gridLoss;
        private readonly Label _gridDays;
        private readonly VisualElement _costs;
        private readonly Label _money;
        private readonly CostCell[] _costCells;
        private readonly VisualElement _work;
        private readonly Label _workCities;
        private readonly Label _workDays;
        private readonly VisualElement _workFill;
        private readonly GameButton _upgradeButton;
        private readonly Label _upgradeLabel;
        private readonly Label _gridNote;

        private readonly int[] _plantBuildings;
        private readonly EnergyPlantRow[] _plantData;
        private readonly PlantRow[] _plantRows;

        public EnergyView(VisualElement frame, GameSession session, Action closed, Action changed)
            : base(frame, session, WindowKind.Screen, "ENERJİ")
        {
            _session = session;
            _closed = closed;
            _changed = changed;
            SetIcon("bolt", filled: true);

            VisualElement page = UiBuilder.VerticalScroll(Root, "gw-builder-scroll").contentContainer;

            VisualElement status = UiBuilder.Passive(page, "gw-energy-box");
            VisualElement statusTop = UiBuilder.Passive(status, "gw-energy-status-top");
            UiBuilder.Text(statusTop, "Karşılanan talep", "gw-energy-caption", "gw-muted");
            _ratio = UiBuilder.Text(statusTop, "", "gw-energy-ratio", "gw-f-oswald-700");
            _fill = AddBar(status);
            VisualElement flow = UiBuilder.Passive(status, "gw-costs");
            _produced = AddCell(flow, "Üretim");
            _lost = AddCell(flow, "Kayıp");
            _delivered = AddCell(flow, "Ulaşan");
            _demand = AddCell(flow, "Talep");
            _wasted = UiBuilder.Text(status, "", "gw-info-text", "gw-energy-note");
            _wasted.style.color = UiColors.Warn;
            VisualElement shares = UiBuilder.Passive(status, "gw-costs");
            _people = AddCell(shares, "Halkın talebi");
            _factories = AddCell(shares, "Fabrikaların talebi");

            VisualElement choices = UiBuilder.Passive(status, "gw-energy-choices");
            for (int i = 0; i < PriorityNames.Length; i++)
            {
                var priority = (EnergyPriority)i;
                MetalPanel button = new MetalPanel().WithClick(() => OnPriority(priority));
                button.AddToClassList("gw-energy-choice");
                button.style.marginLeft = i == 0 ? 0f : CellGap;
                choices.Add(button);
                _priorityButtons[i] = button;
                _priorityLabels[i] = UiBuilder.Text(button, PriorityNames[i], "gw-f-700");
            }

            _gridTitle = AddSection(page, "");
            VisualElement grid = UiBuilder.Passive(page, "gw-energy-box");
            VisualElement gridCells = UiBuilder.Passive(grid, "gw-costs", "gw-energy-first");
            _gridCapacity = AddCell(gridCells, "Kapasite");
            _gridLoss = AddCell(gridCells, "Kayıp");
            _gridDays = AddCell(gridCells, "Süre");
            _costs = UiBuilder.Passive(grid, "gw-costs");
            _money = AddCell(_costs, "Nakit", session.Icons.CreateMoneyIcon());
            _costCells = BuildCostCells(_costs);
            _work = UiBuilder.Passive(grid, "gw-energy-work");
            VisualElement workTop = UiBuilder.Passive(_work, "gw-energy-status-top");
            _workCities = UiBuilder.Text(workTop, "", "gw-info-text", "gw-f-700");
            _workDays = UiBuilder.Text(workTop, "", "gw-info-text", "gw-f-700");
            _workFill = AddBar(_work);
            _workFill.style.backgroundColor = UiColors.Gold;
            _gridNote = UiBuilder.Text(grid, "", "gw-info-text", "gw-muted", "gw-energy-note");
            _upgradeButton = new GameButton(ButtonSize.Large, ButtonTone.Gold, OnUpgrade);
            _upgradeButton.AddToClassList("gw-btn-bottom");
            grid.Add(_upgradeButton);
            _upgradeLabel = _upgradeButton.AddText("");

            AddSection(page, "SANTRALLER");
            VisualElement plants = UiBuilder.Passive(page, "gw-energy-plants");
            _plantBuildings = EnergyReport.EnergyBuildings(session.Definition);
            _plantData = new EnergyPlantRow[_plantBuildings.Length];
            _plantRows = new PlantRow[_plantBuildings.Length];
            for (int i = 0; i < _plantBuildings.Length; i++)
            {
                _plantRows[i] = AddPlantRow(plants, _plantBuildings[i]);
            }
        }

        private static Label AddSection(VisualElement parent, string title)
        {
            return UiBuilder.Text(parent, title, "gw-resource-group", "gw-f-oswald-600");
        }

        private static VisualElement AddBar(VisualElement parent)
        {
            return UiBuilder.Passive(UiBuilder.Passive(parent, "gw-energy-bar"), "gw-bar-fill");
        }

        private static Label AddCell(VisualElement parent, string caption, VisualElement icon = null)
        {
            VisualElement cell = UiBuilder.Passive(parent, "gw-cost", "gw-energy-cell");
            cell.style.marginLeft = parent.childCount == 1 ? 0f : CellGap;
            UiBuilder.Text(cell, caption, "gw-stat-caption");
            VisualElement value = UiBuilder.Passive(cell, "gw-value-row");
            if (icon != null)
            {
                icon.AddToClassList("gw-cost-icon");
                value.Add(icon);
            }

            return UiBuilder.Text(value, "", "gw-cost-value", "gw-f-700");
        }

        // Geliştirmede kullanılan her kaynağa bir kutu; her seviye aynı kaynakları ister.
        private CostCell[] BuildCostCells(VisualElement parent)
        {
            var resources = new List<int>();
            foreach (int resource in _session.Definition.GridMaterialResource)
            {
                if (!resources.Contains(resource))
                {
                    resources.Add(resource);
                }
            }

            var cells = new CostCell[resources.Count];
            for (int i = 0; i < cells.Length; i++)
            {
                ResourceViewData view = _session.ResourceViews[resources[i]];
                cells[i] = new CostCell { Resource = resources[i], Value = AddCell(parent, view.Name, _session.Icons.CreateResourceIcon(view, StrokeCost)) };
            }

            return cells;
        }

        private PlantRow AddPlantRow(VisualElement parent, int building)
        {
            BuildingViewData view = _session.BuildingViews[building];
            VisualElement root = UiBuilder.Passive(parent, "gw-energy-plant");
            VisualElement icon = _session.Icons.CreateBuildingIcon(view, UiColors.Text, StrokeIcon);
            icon.AddToClassList("gw-energy-plant-icon");
            root.Add(icon);

            VisualElement text = UiBuilder.Passive(root, "gw-energy-plant-text");
            UiBuilder.Text(text, view.Name, "gw-energy-plant-name", "gw-f-700");
            return new PlantRow
            {
                Root = root,
                State = UiBuilder.Text(text, "", "gw-energy-plant-state", "gw-muted"),
                Output = UiBuilder.Text(root, "", "gw-energy-plant-output", "gw-f-700")
            };
        }

        public void Open()
        {
            Show();
            Refresh();
            Debug.Log("GeoWarUi energy open");
        }

        protected override void OnClosing()
        {
            _closed();
        }

        // Gün bitince ve ayar değişince çağrılır; her karede değil.
        protected override void RefreshContent()
        {
            RefreshStatus();
            RefreshPriority();
            RefreshGrid();
            RefreshPlants();
        }

        private void RefreshStatus()
        {
            WorldState world = _session.World;
            int country = _session.Player;
            int ratio = Percent(world.EnergyRatioPermille[country]);
            Color color = world.EnergyRatioPermille[country] >= FullPermille ? UiColors.Good : UiColors.Warn;
            _ratio.text = "%" + ratio;
            _ratio.style.color = color;
            _fill.style.width = Length.Percent(Mathf.Min(ratio, HundredPercent));
            _fill.style.backgroundColor = color;

            long produced = world.EnergyProducedMilli[country];
            long people = world.EnergyPeopleDemandMilli[country];
            long factories = world.EnergyFactoryDemandMilli[country];
            long largest = Math.Max(produced, people + factories);
            long wasted = EnergyReport.WastedMilli(world, country);
            _produced.text = NumberFormat.Power(produced, largest);
            _lost.text = MinusSign + NumberFormat.Power(EnergyReport.LostMilli(world, country), largest);
            _delivered.text = NumberFormat.Power(world.EnergyDeliveredMilli[country], largest);
            _demand.text = NumberFormat.Power(people + factories, largest);
            _wasted.style.display = wasted > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _wasted.text = "Şebeke dolu: " + NumberFormat.Power(wasted, largest) + " boşa gidiyor.";
            SetShare(_people, people, largest, world.EnergyPeoplePermille[country]);
            SetShare(_factories, factories, largest, world.EnergyFactoryPermille[country]);
        }

        private static void SetShare(Label label, long demand, long largest, int served)
        {
            label.text = NumberFormat.Power(demand, largest) + Separator + "%" + Percent(served);
            label.style.color = served >= FullPermille ? UiColors.Text : UiColors.Warn;
        }

        private void RefreshPriority()
        {
            int active = (int)_session.World.CountryEnergyPriority[_session.Player];
            for (int i = 0; i < _priorityButtons.Length; i++)
            {
                UiBuilder.StyleChoice(_priorityButtons[i], _priorityLabels[i], i == active);
            }
        }

        private void RefreshGrid()
        {
            EconomyDefinition definition = _session.Definition;
            WorldState world = _session.World;
            int country = _session.Player;
            int next = world.GridLevel[country];
            bool isMax = EnergyCommands.IsGridAtMax(definition, world, country);
            bool isRunning = GridUpgrades.IsRunning(world, country);

            _gridTitle.text = "ŞEBEKE" + Separator + "SEVİYE " + next + " / " + definition.GridLevelCount;
            _gridCapacity.text = NumberFormat.Power(world.GridCapacityMilli[country]);
            _gridLoss.text = "%" + Percent(world.GridLossPermille[country]);
            if (!isMax)
            {
                _gridCapacity.text += ChangeArrow + NumberFormat.Power(definition.GridCapacityMilli[next]);
                _gridLoss.text += ChangeArrow + "%" + Percent(definition.GridLossPermille[next]);
            }

            Display(_gridDays.parent.parent, !isMax);
            Display(_costs, !isMax && !isRunning);
            Display(_upgradeButton, !isMax && !isRunning);
            Display(_work, isRunning);
            if (isMax)
            {
                _gridNote.text = "Şebeke en üst seviyede.";
                _gridNote.style.color = Muted;
                return;
            }

            _gridDays.text = GridUpgrades.TotalDays(definition, world, country) + " gün";
            if (isRunning)
            {
                RefreshWork();
            }
            else
            {
                RefreshCosts();
            }
        }

        // Bedel bütün şehirler içindir; stoğu yetmeyen uyarı rengindedir ama iş ilk şehrin bedeliyle başlayabilir.
        private void RefreshCosts()
        {
            EconomyDefinition definition = _session.Definition;
            WorldState world = _session.World;
            int country = _session.Player;
            int cities = GridUpgrades.CityCount(world, country);
            int stockBase = country * world.ResourceCount;
            SetCost(_money, GridUpgrades.CityMoneyMilli(definition, world, country) * cities, world.Money[country]);
            foreach (CostCell cell in _costCells)
            {
                SetCost(cell.Value, GridUpgrades.CityNeedMilli(definition, world, country, cell.Resource) * cities, world.Stock[stockBase + cell.Resource]);
            }

            int missing = GridUpgrades.MissingForCity(definition, world, country);
            bool canStart = GridUpgrades.CanStart(definition, world, country);
            _upgradeButton.SetAvailable(canStart);
            _upgradeLabel.text = "GELİŞTİR" + Separator + "SEVİYE " + (world.GridLevel[country] + 1);
            _gridNote.text = missing == GridUpgrades.NothingMissing
                ? "Bedel " + cities + " şehre bölünür, sırası gelen şehirde ödenir."
                : "İlk şehre yetmiyor: " + MissingText(missing) + ".";
            _gridNote.style.color = missing == GridUpgrades.NothingMissing ? Muted : UiColors.Warn;
        }

        private void RefreshWork()
        {
            WorldState world = _session.World;
            int country = _session.Player;
            int total = world.GridWorkTotalDays[country];
            _workCities.text = GridUpgrades.FinishedCities(world, country) + " / " + world.GridWorkCities[country] + " şehir";
            _workDays.text = GridUpgrades.DaysLeft(world, country) + " gün kaldı";
            _workFill.style.width = Length.Percent((float)world.GridWorkDays[country] * HundredPercent / total);

            int missing = GridUpgrades.WaitingFor(_session.Definition, world, country);
            _gridNote.text = missing == GridUpgrades.NothingMissing
                ? "Kapasite ve kayıp, biten her şehirle iyileşir."
                : "İş bekliyor: " + MissingText(missing) + ".";
            _gridNote.style.color = missing == GridUpgrades.NothingMissing ? Muted : UiColors.Warn;
        }

        // Sıradaki şehrin eksiği, ör. "800 çimento gerekli".
        private string MissingText(int missing)
        {
            EconomyDefinition definition = _session.Definition;
            WorldState world = _session.World;
            int country = _session.Player;
            return missing == GridUpgrades.MoneyMissing
                ? NumberFormat.Amount(GridUpgrades.CityMoneyMilli(definition, world, country)) + " nakit gerekli"
                : NumberFormat.Amount(GridUpgrades.CityNeedMilli(definition, world, country, missing)) + " " + NumberFormat.Lower(_session.ResourceViews[missing].Name) + " gerekli";
        }

        private static void SetCost(Label label, long need, long have)
        {
            label.text = NumberFormat.Amount(need);
            label.style.color = have >= need ? UiColors.Text : UiColors.Warn;
        }

        private static void Display(VisualElement element, bool visible)
        {
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void RefreshPlants()
        {
            EnergyReport.CollectPlants(_session.Definition, _session.World, _session.Player, _plantBuildings, _plantData);
            EnergyReport.SortByOutput(_plantData);

            // Birimi en çok üreten belirler: sıralı sayılar yan yana karşılaştırılır.
            foreach (EnergyPlantRow data in _plantData)
            {
                PlantRow row = _plantRows[Array.IndexOf(_plantBuildings, data.Building)];
                row.Root.BringToFront();
                row.State.text = PlantState(data);
                row.State.style.color = data.Stopped > 0 ? UiColors.Warn : Muted;
                row.Output.text = data.ProducedMilli > 0 ? NumberFormat.Power(data.ProducedMilli, _plantData[0].ProducedMilli) : NoOutput;
                row.Output.style.color = data.ProducedMilli > 0 ? UiColors.Good : Muted;
            }
        }

        private static string PlantState(EnergyPlantRow data)
        {
            string text = "";
            text = AddPart(text, data.Working, " çalışıyor");
            text = AddPart(text, data.Stopped, " duruyor");
            text = AddPart(text, data.Upgrading, " AR-GE'de");
            text = AddPart(text, data.UnderConstruction, " inşaatta");
            text = AddPart(text, data.Demolishing, " yıkılıyor");
            return text.Length > 0 ? text : "Kurulu değil";
        }

        private static string AddPart(string text, int count, string word)
        {
            if (count == 0)
            {
                return text;
            }

            return (text.Length > 0 ? text + Separator : text) + count + word;
        }

        private static int Percent(int permille)
        {
            return permille / PercentDivisor;
        }

        private void OnPriority(EnergyPriority priority)
        {
            _session.SetEnergyPriority(priority);
            Debug.Log("GeoWarUi energy priority=" + priority);
            Refresh();
        }

        private void OnUpgrade()
        {
            if (_session.UpgradeGrid())
            {
                Debug.Log("GeoWarUi energy grid work cities=" + _session.World.GridWorkCities[_session.Player]);
                Refresh();
                _changed();
            }
        }
    }
}
