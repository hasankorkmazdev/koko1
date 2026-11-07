using System;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Enerji ekranı: üretim ve talep, enerji dağıtımı, şebeke geliştirme ve santraller. Kurallar docs/ENERGY.md dosyasındadır.
    // Ayarlar ülke genelidir; büyük ülkede şehir şehir uğraştırmaz.
    public sealed class EnergyView
    {
        private const int PercentDivisor = 10;
        private const int FullPermille = EconomyDefinition.Permille;
        private const int HundredPercent = 100;
        private const float ChoiceGap = 3f;
        private const float StrokeIcon = 1.6f;
        private const string ChangeArrow = " → ";
        private const string MinusSign = "−";
        private const string PlusSign = "+";
        private const string NoOutput = "—";
        private const string Separator = " · ";

        private static readonly Color Muted = UiColors.Hex("#B5AE92");
        private static readonly string[] PriorityNames = { "Eşit", "Önce fabrika", "Önce halk" };
        private static readonly string[] PriorityNotes =
        {
            "Enerji yetmezse halk ve fabrikalar aynı oranda alır.",
            "Enerji yetmezse önce fabrikalar tam alır, kalanı halka gider.",
            "Enerji yetmezse önce halk tam alır, kalanı fabrikalara gider."
        };

        private sealed class CostRow
        {
            public int Resource;
            public VisualElement Root;
            public Label Value;
        }

        private sealed class PlantRow
        {
            public Label State;
            public Label Output;
        }

        private readonly GameSession _session;
        private readonly Action _closed;
        private readonly Action _changed;
        private readonly ScreenFrame _screen;

        private readonly Label _ratio;
        private readonly VisualElement _fill;
        private readonly Label _effect;

        private readonly Label _produced;
        private readonly VisualElement _wastedRow;
        private readonly Label _wasted;
        private readonly Label _lostCaption;
        private readonly Label _lost;
        private readonly Label _delivered;
        private readonly Label _peopleDemand;
        private readonly Label _factoryDemand;

        private readonly MetalPanel[] _priorityButtons = new MetalPanel[PriorityNames.Length];
        private readonly Label[] _priorityLabels = new Label[PriorityNames.Length];
        private readonly Label _priorityNote;

        private readonly Label _gridLevel;
        private readonly Label _gridCapacity;
        private readonly Label _gridLoss;
        private readonly CostRow[] _costRows;
        private readonly MetalPanel _upgradeButton;
        private readonly Label _upgradeLabel;
        private readonly Label _gridNote;

        private readonly int[] _plantBuildings;
        private readonly EnergyPlantRow[] _plantData;
        private readonly PlantRow[] _plantRows;

        public bool IsOpen { get; private set; }

        public EnergyView(VisualElement frame, GameSession session, Action closed, Action changed)
        {
            _session = session;
            _closed = closed;
            _changed = changed;
            _screen = new ScreenFrame(frame, session, "ENERJİ", Close);

            ScrollView scroll = UiBuilder.VerticalScroll(_screen.Root, "gw-builder-scroll");
            VisualElement body = scroll.contentContainer;

            VisualElement status = UiBuilder.Passive(body, "gw-energy-status");
            VisualElement statusTop = UiBuilder.Passive(status, "gw-energy-status-top");
            UiBuilder.Text(statusTop, "Karşılanan talep", "gw-energy-caption", "gw-muted");
            _ratio = UiBuilder.Text(statusTop, "", "gw-energy-ratio", "gw-f-oswald-700");
            VisualElement bar = UiBuilder.Passive(status, "gw-energy-bar");
            _fill = UiBuilder.Passive(bar, "gw-bar-fill");
            _effect = UiBuilder.Text(status, "", "gw-info-text", "gw-energy-effect");

            AddSection(body, "GÜNLÜK ENERJİ");
            _produced = AddRow(body, "Santrallerin üretimi");
            _wastedRow = UiBuilder.Passive(body, "gw-energy-row");
            UiBuilder.Text(_wastedRow, "Kapasiteyi aşıp boşa giden", "gw-energy-row-caption", "gw-muted");
            _wasted = UiBuilder.Text(_wastedRow, "", "gw-f-700");
            VisualElement lostRow = UiBuilder.Passive(body, "gw-energy-row");
            _lostCaption = UiBuilder.Text(lostRow, "", "gw-energy-row-caption", "gw-muted");
            _lost = UiBuilder.Text(lostRow, "", "gw-f-700");
            _delivered = AddRow(body, "Halka ve fabrikalara ulaşan");
            _peopleDemand = AddRow(body, "Halkın talebi");
            _factoryDemand = AddRow(body, "Fabrikaların talebi");

            AddSection(body, "DAĞITIM");
            VisualElement choices = UiBuilder.Passive(body, "gw-energy-choices");
            for (int i = 0; i < PriorityNames.Length; i++)
            {
                var priority = (EnergyPriority)i;
                MetalPanel button = new MetalPanel().WithClick(() => OnPriority(priority));
                button.AddToClassList("gw-energy-choice");
                button.style.marginLeft = i == 0 ? 0f : ChoiceGap;
                choices.Add(button);
                _priorityButtons[i] = button;
                _priorityLabels[i] = UiBuilder.Text(button, PriorityNames[i], "gw-f-700");
            }

            _priorityNote = UiBuilder.Text(body, "", "gw-info-text", "gw-muted", "gw-energy-note");

            AddSection(body, "ŞEBEKE");
            _gridLevel = AddRow(body, "Seviye");
            _gridCapacity = AddRow(body, "Kapasite");
            _gridLoss = AddRow(body, "Kayıp");
            _costRows = BuildCostRows(body);
            _upgradeButton = UiBuilder.GoldButton().WithClick(OnUpgrade);
            _upgradeButton.AddToClassList("gw-energy-upgrade");
            body.Add(_upgradeButton);
            _upgradeLabel = UiBuilder.Text(_upgradeButton, "", "gw-f-oswald-700");
            _gridNote = UiBuilder.Text(body, "", "gw-info-text", "gw-muted", "gw-energy-note");

            AddSection(body, "SANTRALLER");
            _plantBuildings = EnergyReport.EnergyBuildings(session.Definition);
            _plantData = new EnergyPlantRow[_plantBuildings.Length];
            _plantRows = new PlantRow[_plantBuildings.Length];
            for (int i = 0; i < _plantBuildings.Length; i++)
            {
                _plantRows[i] = AddPlantRow(body, _plantBuildings[i]);
            }

            UiBuilder.Text(body, "Yeni santral, şehir panelindeki Tesis Kur'dan kurulur.", "gw-info-text", "gw-muted", "gw-energy-note");
        }

        private static void AddSection(VisualElement parent, string title)
        {
            UiBuilder.Text(parent, title, "gw-resource-group", "gw-f-oswald-600");
        }

        private static Label AddRow(VisualElement parent, string caption)
        {
            VisualElement row = UiBuilder.Passive(parent, "gw-energy-row");
            UiBuilder.Text(row, caption, "gw-energy-row-caption", "gw-muted");
            return UiBuilder.Text(row, "", "gw-f-700");
        }

        // Geliştirmede kullanılan her kaynağa bir satır; yalnızca sıradaki seviyenin istedikleri görünür.
        private CostRow[] BuildCostRows(VisualElement parent)
        {
            EconomyDefinition definition = _session.Definition;
            var resources = new System.Collections.Generic.List<int>();
            foreach (int resource in definition.GridMaterialResource)
            {
                if (!resources.Contains(resource))
                {
                    resources.Add(resource);
                }
            }

            var rows = new CostRow[resources.Count];
            for (int i = 0; i < rows.Length; i++)
            {
                ResourceViewData view = _session.ResourceViews[resources[i]];
                VisualElement root = UiBuilder.Passive(parent, "gw-energy-row");
                VisualElement icon = _session.Icons.CreateResourceIcon(view, StrokeIcon);
                icon.AddToClassList("gw-energy-cost-icon");
                root.Add(icon);
                UiBuilder.Text(root, view.Name, "gw-energy-row-caption", "gw-muted");
                rows[i] = new CostRow { Resource = resources[i], Root = root, Value = UiBuilder.Text(root, "", "gw-f-700") };
            }

            return rows;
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
                State = UiBuilder.Text(text, "", "gw-energy-plant-state", "gw-muted"),
                Output = UiBuilder.Text(root, "", "gw-energy-plant-output", "gw-f-700")
            };
        }

        public void Open()
        {
            IsOpen = true;
            _screen.SetVisible(true);
            Refresh();
            Debug.Log("GeoWarUi energy open");
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            _screen.SetVisible(false);
            _closed();
        }

        // Gün bitince ve ayar değişince çağrılır; her karede değil.
        public void Refresh()
        {
            if (!IsOpen)
            {
                return;
            }

            RefreshStatus();
            RefreshFlow();
            RefreshPriority();
            RefreshGrid();
            RefreshPlants();
        }

        private void RefreshStatus()
        {
            WorldState world = _session.World;
            int country = _session.Player;
            int ratio = Percent(world.EnergyRatioPermille[country]);
            bool isFull = world.EnergyRatioPermille[country] >= FullPermille;

            _ratio.text = "%" + ratio;
            _ratio.style.color = isFull ? UiColors.Good : UiColors.Warn;
            _fill.style.width = Length.Percent(Mathf.Min(ratio, HundredPercent));
            _fill.style.backgroundColor = isFull ? UiColors.Good : UiColors.Warn;
            _effect.text = isFull
                ? "Enerji yetiyor: halk ve fabrikalar tam alıyor."
                : "Enerji yetmiyor: fabrikalar %" + Percent(world.EnergyFactoryPermille[country])
                    + " hızla çalışıyor, halkın talebinin %" + Percent(world.EnergyPeoplePermille[country]) + " kadarı karşılanıyor.";

            _screen.Subtitle.text = "Şebeke seviye " + world.GridLevel[country] + Separator + "Kayıp %" + Percent(world.GridLossPermille[country]);
        }

        private void RefreshFlow()
        {
            WorldState world = _session.World;
            int country = _session.Player;
            long wasted = EnergyReport.WastedMilli(world, country);

            _produced.text = NumberFormat.Amount(world.EnergyProducedMilli[country]);
            _wastedRow.style.display = wasted > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _wasted.text = MinusSign + NumberFormat.Amount(wasted);
            _wasted.style.color = UiColors.Warn;
            _lostCaption.text = "Şebeke kaybı (%" + Percent(world.GridLossPermille[country]) + ")";
            _lost.text = MinusSign + NumberFormat.Amount(EnergyReport.LostMilli(world, country));
            _delivered.text = NumberFormat.Amount(world.EnergyDeliveredMilli[country]);
            SetDemand(_peopleDemand, world.EnergyPeopleDemandMilli[country], world.EnergyPeoplePermille[country]);
            SetDemand(_factoryDemand, world.EnergyFactoryDemandMilli[country], world.EnergyFactoryPermille[country]);
        }

        private static void SetDemand(Label label, long demand, int served)
        {
            label.text = NumberFormat.Amount(demand) + Separator + "%" + Percent(served);
            label.style.color = served >= FullPermille ? UiColors.Text : UiColors.Warn;
        }

        private void RefreshPriority()
        {
            int active = (int)_session.World.CountryEnergyPriority[_session.Player];
            for (int i = 0; i < _priorityButtons.Length; i++)
            {
                ScreenFrame.StyleChoice(_priorityButtons[i], _priorityLabels[i], i == active);
            }

            _priorityNote.text = PriorityNotes[active];
        }

        private void RefreshGrid()
        {
            EconomyDefinition definition = _session.Definition;
            WorldState world = _session.World;
            int country = _session.Player;
            int level = world.GridLevel[country];
            bool isMax = EnergyCommands.IsGridAtMax(definition, world, country);
            int index = level - EnergyCommands.FirstGridLevel;

            _gridLevel.text = level + " / " + definition.GridLevelCount;
            _gridCapacity.text = NumberFormat.Amount(definition.GridCapacityMilli[index]);
            _gridLoss.text = "%" + Percent(definition.GridLossPermille[index]);
            if (!isMax)
            {
                _gridCapacity.text += ChangeArrow + NumberFormat.Amount(definition.GridCapacityMilli[index + 1]);
                _gridLoss.text += ChangeArrow + "%" + Percent(definition.GridLossPermille[index + 1]);
            }

            int stockBase = country * world.ResourceCount;
            foreach (CostRow row in _costRows)
            {
                long need = EnergyCommands.UpgradeNeedMilli(definition, world, country, row.Resource);
                long have = world.Stock[stockBase + row.Resource];
                row.Root.style.display = need > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                row.Value.text = NumberFormat.Amount(need) + Separator + "stok " + NumberFormat.Amount(have);
                row.Value.style.color = have >= need ? UiColors.Text : UiColors.Warn;
            }

            bool canUpgrade = EnergyCommands.CanUpgradeGrid(definition, world, country);
            _upgradeButton.style.display = isMax ? DisplayStyle.None : DisplayStyle.Flex;
            UiBuilder.ApplyGold(_upgradeButton, canUpgrade);
            _upgradeLabel.style.color = canUpgrade ? UiColors.DarkText : Muted;
            _upgradeLabel.text = "GELİŞTİR" + Separator + "SEVİYE " + (level + EnergyCommands.FirstGridLevel);

            _gridNote.style.display = isMax || !canUpgrade ? DisplayStyle.Flex : DisplayStyle.None;
            _gridNote.text = isMax ? "Şebeke en üst seviyede." : "Eksik malzeme üretilebilir veya pazardan alınabilir.";
        }

        private void RefreshPlants()
        {
            EnergyReport.CollectPlants(_session.Definition, _session.World, _session.Player, _plantBuildings, _plantData);
            for (int i = 0; i < _plantRows.Length; i++)
            {
                EnergyPlantRow data = _plantData[i];
                PlantRow row = _plantRows[i];
                row.State.text = PlantState(data);
                row.State.style.color = data.Stopped > 0 ? UiColors.Warn : Muted;
                row.Output.text = data.ProducedMilli > 0 ? PlusSign + NumberFormat.Amount(data.ProducedMilli) : NoOutput;
                row.Output.style.color = data.ProducedMilli > 0 ? UiColors.Good : Muted;
            }
        }

        private static string PlantState(EnergyPlantRow data)
        {
            string text = "";
            text = AddPart(text, data.Working, " çalışıyor");
            text = AddPart(text, data.Stopped, " duruyor");
            text = AddPart(text, data.UnderConstruction, " inşaatta");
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
                Debug.Log("GeoWarUi energy grid level=" + _session.World.GridLevel[_session.Player]);
                Refresh();
                _changed();
            }
        }
    }
}
