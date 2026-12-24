using System;
using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Tesis Kur ekranı: türe göre sekmeler, tesis kartları, reçete ve maliyet, KUR.
    public sealed class BuilderView : WindowBase
    {
        private const int ItemsPerRow = 3;
        private const float TabGap = 3f;
        private const float ItemGap = 4f;
        private const float CostGap = 3f;
        private const float StrokeItem = 1.8f;
        private const float StrokeCost = 2f;
        private const string BuildIcon = "factory";
        private const string NoCost = "—";
        private const int FirstLevel = 1;
        private const float KombinaPercentDivisor = 10f;

        private static readonly Color SelectedFill = UiColors.Hex("#3D3B2A");
        private static readonly Color SelectedBorder = UiColors.Hex("#CFAB52");
        private static readonly Color ItemBorder = UiColors.Hex("#3A392A");
        private static readonly Color LockedText = UiColors.Hex("#A39C82");
        private static readonly Color Muted = UiColors.Hex("#B5AE92");
        private static readonly Color DisabledFill = UiColors.Hex("#2C2B20");

        private readonly GameSession _session;
        private readonly FacilityText _text;
        private readonly Action<int> _built;
        private readonly Action _changed;

        private readonly List<MetalPanel> _tabViews = new List<MetalPanel>();
        private readonly List<Label> _tabLabels = new List<Label>();
        private readonly ScrollView _items;
        private readonly Label _detailName;
        private readonly Label _detailDays;
        private readonly VisualElement _products;
        private readonly RecipeLine _flow;
        private readonly Label _detailNote;
        private readonly Label _detailKombina;
        private readonly Label[] _costValues;
        private readonly int[] _costResources;
        private readonly GameButton _buildButton;
        private readonly IconElement _buildIcon;
        private readonly Label _buildLabel;

        private readonly List<MetalPanel> _itemViews = new List<MetalPanel>();
        private readonly List<int> _itemBuildings = new List<int>();

        // Seçili kartın kenarlığı altındır; kombina adayıysa mavi çerçeve onun içinde durur.
        private readonly List<VisualElement> _itemInnerFrames = new List<VisualElement>();

        // Şehirde yatağı bilinen çıkarma tesisleri.
        private readonly List<int> _cityDeposits = new List<int>();

        private int _city = -1;
        private int _tab;
        private int _picked = -1;

        // Çok ürünlü tesiste kurulunca üretilecek ürün; diğerlerinde tesisin tek reçetesi.
        private int _recipe = WorldState.NoRecipe;
        private readonly List<MetalPanel> _productViews = new List<MetalPanel>();
        private readonly List<VisualElement> _productInnerFrames = new List<VisualElement>();

        // Üretim satırının gösterdiği tesis: reçete değişmez, satır yalnızca seçim veya şehir değişince kurulur.
        private int _recipeBuilding = WorldState.NoBuilding;

        public BuilderView(VisualElement frame, GameSession session, FacilityText text, Action exit, Action<int> built, Action changed)
            : base(frame, session, WindowKind.Screen, "TESİS KUR", exit: exit, hasBack: true)
        {
            _session = session;
            _text = text;
            _built = built;
            _changed = changed;
            SetIcon(BuildIcon, filled: true);

            VisualElement tabs = UiBuilder.Passive(Root, "gw-builder-tabs");
            for (int i = 0; i < session.Ui.Tabs.Count; i++)
            {
                int index = i;
                MetalPanel tab = new MetalPanel().WithHitOutset(0f, UiBuilder.SmallButtonHitOutset).WithClick(() => SelectTab(index));
                tab.AddToClassList("gw-builder-tab");
                tab.style.marginLeft = i == 0 ? 0f : TabGap;
                tabs.Add(tab);
                _tabViews.Add(tab);
                _tabLabels.Add(UiBuilder.Text(tab, session.Ui.Tabs[i].Label, "gw-f-700"));
            }

            _items = UiBuilder.VerticalScroll(Root, "gw-builder-scroll");

            MetalPanel footer = new MetalPanel().WithGradient(UiBuilder.PanelTop, UiColors.HeaderBottom);
            footer.AddToClassList("gw-builder-footer");
            Root.Add(footer);

            VisualElement nameRow = UiBuilder.Passive(footer, "gw-detail-row");
            _detailName = UiBuilder.Text(nameRow, "", "gw-builder-name", "gw-f-oswald-700");
            _detailDays = UiBuilder.Text(nameRow, "", "gw-builder-days", "gw-f-700");
            _products = UiBuilder.Passive(footer, "gw-builder-products");
            _flow = new RecipeLine(footer, session, text);
            _detailNote = UiBuilder.Text(footer, "", "gw-builder-line", "gw-muted");
            _detailKombina = UiBuilder.Text(footer, "", "gw-builder-kombina", "gw-f-600");

            int materialCount = session.Ui.BuildMaterials.Count;
            _costValues = new Label[materialCount + 1];
            _costResources = new int[materialCount];
            VisualElement costs = UiBuilder.Passive(footer, "gw-costs");
            _costValues[0] = AddCost(costs, "Nakit", 0f, session.Icons.CreateMoneyIcon());
            for (int i = 0; i < materialCount; i++)
            {
                int resource = session.Definition.ResourceIndex(session.Ui.BuildMaterials[i]);
                _costResources[i] = resource;
                ResourceViewData view = session.ResourceViews[resource];
                _costValues[i + 1] = AddCost(costs, view.Name, CostGap, session.Icons.CreateResourceIcon(view, StrokeCost));
            }

            VisualElement actions = UiBuilder.Passive(footer, "gw-builder-actions");
            _buildButton = new GameButton(ButtonSize.Normal, ButtonTone.Gold, OnBuild);
            _buildButton.AddToClassList("gw-btn-fill");
            _buildIcon = _buildButton.AddIcon(session.Icons.Get(BuildIcon), 0f, true);
            _buildLabel = _buildButton.AddText("");
            actions.Add(_buildButton);
        }

        public void Open(int city)
        {
            _city = city;
            Show();
            _tab = 0;
            _picked = -1;
            _recipeBuilding = WorldState.NoBuilding;
            BuildItems();
            Refresh();
        }

        // Kaynak penceresinin önerisi: tesis ve ürünü seçili açılır.
        public void Open(int city, int building, int recipe)
        {
            Open(city);
            int tab = TabOf(building);
            if (tab != _tab)
            {
                SelectTab(tab);
            }

            if (_itemBuildings.Contains(building))
            {
                PickItem(building);
                if (_session.Definition.HasProductChoice(building))
                {
                    PickProduct(recipe);
                }
            }
        }

        protected override void OnClosing()
        {
            _city = -1;
        }

        // Gün bitince çağrılır; her karede değil.
        protected override void RefreshContent()
        {
            WorldState world = _session.World;
            SetSubtitle(_session.Map.ProvinceNames[_city] + " · Slot " + FacilityCommands.UsedSlots(world, _city) + "/" + FacilityCommands.SlotCount(world, _city));
            RefreshTabs();
            RefreshItems();
            RefreshDetail();
        }

        private static Label AddCost(VisualElement parent, string caption, float marginLeft, VisualElement icon)
        {
            VisualElement cell = UiBuilder.Passive(parent, "gw-cost");
            cell.style.marginLeft = marginLeft;
            UiBuilder.Text(cell, caption, "gw-stat-caption");

            VisualElement valueRow = UiBuilder.Passive(cell, "gw-value-row");
            icon.AddToClassList("gw-cost-icon");
            valueRow.Add(icon);
            return UiBuilder.Text(valueRow, "", "gw-cost-value", "gw-f-700");
        }

        private int TabOf(int building)
        {
            string key = _session.Definition.BuildingTabs[building];
            for (int tab = 0; tab < _session.Ui.Tabs.Count; tab++)
            {
                foreach (BuildGroupViewData group in _session.Ui.Tabs[tab].Groups)
                {
                    if (group.Key == key)
                    {
                        return tab;
                    }
                }
            }

            return 0;
        }

        private void SelectTab(int tab)
        {
            _tab = tab;
            _picked = -1;
            BuildItems();
            Refresh();
        }

        private void BuildItems()
        {
            _items.Clear();
            _itemViews.Clear();
            _itemBuildings.Clear();
            _itemInnerFrames.Clear();

            foreach (BuildGroupViewData group in _session.Ui.Tabs[_tab].Groups)
            {
                BuildGroup(group);
            }

            _picked = FirstOpenItem();
        }

        // Her grup yeni satırdan başlar: başlık, altında üçerli tesis kartları.
        private void BuildGroup(BuildGroupViewData group)
        {
            if (!string.IsNullOrEmpty(group.Label))
            {
                VisualElement heading = UiBuilder.Passive(_items.contentContainer, "gw-builder-group");
                UiBuilder.Text(heading, group.Label, "gw-builder-group-name", "gw-f-oswald-600");
                UiBuilder.Text(heading, group.Hint, "gw-builder-hint");
            }

            EconomyDefinition definition = _session.Definition;
            VisualElement row = null;
            int count = 0;
            for (int building = 0; building < definition.BuildingCount; building++)
            {
                // Maden, kuyu ve baraj yalnızca yatağı bulunan şehirde görünür.
                if (definition.BuildingTabs[building] != group.Key
                    || (definition.BuildingNeedsDeposit[building] && !FacilityCommands.HasDeposit(_session.World, _city, building)))
                {
                    continue;
                }

                int column = count % ItemsPerRow;
                if (column == 0)
                {
                    row = UiBuilder.Passive(_items.contentContainer, "gw-builder-row");
                }

                AddItem(row, building, column);
                count++;
            }

            FillLastRow(row, count);
        }

        private string GroupNote(string key)
        {
            return _session.Ui.Tabs[_tab].Groups.Find(group => group.Key == key).Note;
        }

        private void AddItem(VisualElement row, int building, int column)
        {
            int current = building;
            MetalPanel item = new MetalPanel().WithClick(() => PickItem(current));
            item.AddToClassList("gw-builder-item");
            item.style.marginLeft = column == 0 ? 0f : ItemGap;
            row.Add(item);

            BuildBlock block = FacilityCommands.CheckPlacement(_session.Definition, _session.World, _city, building);
            Color color = block == BuildBlock.None ? UiColors.Text : LockedText;

            BuildingViewData view = _session.BuildingViews[building];
            VisualElement icon = _session.Icons.CreateBuildingIcon(view, color, StrokeItem, block != BuildBlock.None);
            icon.AddToClassList("gw-builder-item-icon");
            item.Add(icon);

            Label name = UiBuilder.Text(item, view.Name, "gw-builder-item-name", "gw-f-600");
            name.style.color = color;

            string lockText = LockText(block);
            if (lockText != null)
            {
                UiBuilder.Text(item, lockText, "gw-builder-item-lock");
            }

            _itemViews.Add(item);
            _itemBuildings.Add(building);
            _itemInnerFrames.Add(AddInnerFrame(item));
        }

        private static VisualElement AddInnerFrame(VisualElement parent)
        {
            VisualElement frame = UiBuilder.Passive(parent, "gw-builder-item-frame");
            UiBuilder.SetBorder(frame, UiColors.FrameBlue);
            return frame;
        }

        private static void FillLastRow(VisualElement row, int count)
        {
            if (row == null)
            {
                return;
            }

            int remainder = count % ItemsPerRow;
            for (int i = remainder == 0 ? ItemsPerRow : remainder; i < ItemsPerRow; i++)
            {
                VisualElement spacer = UiBuilder.Passive(row, "gw-builder-item-spacer");
                spacer.style.marginLeft = ItemGap;
            }
        }

        private int FirstOpenItem()
        {
            foreach (int building in _itemBuildings)
            {
                if (FacilityCommands.CheckPlacement(_session.Definition, _session.World, _city, building) == BuildBlock.None)
                {
                    return building;
                }
            }

            return _itemBuildings.Count > 0 ? _itemBuildings[0] : -1;
        }

        private void PickItem(int building)
        {
            _picked = building;
            RefreshItems();
            RefreshDetail();
        }

        private void RefreshTabs()
        {
            for (int i = 0; i < _tabViews.Count; i++)
            {
                bool active = i == _tab;
                _tabViews[i]
                    .WithGradient(active ? UiColors.ActiveTop : UiColors.ButtonTop, active ? UiColors.ActiveBottom : UiColors.ButtonBottom)
                    .WithInsets(active ? UiColors.ActiveInset : UiColors.ButtonInset, UiColors.Clear);
                _tabLabels[i].style.color = active ? UiColors.DarkText : UiColors.Text;
            }
        }

        private void RefreshItems()
        {
            CountryReport.CollectDeposits(_session.Definition, _session.World, _city, _cityDeposits);
            for (int i = 0; i < _itemViews.Count; i++)
            {
                bool selected = _itemBuildings[i] == _picked;
                bool fitsCity = FacilityCommands.CheckPlacement(_session.Definition, _session.World, _city, _itemBuildings[i]) == BuildBlock.None
                    && HasKombina(_itemBuildings[i]);
                Color fill = selected ? SelectedFill : UiColors.Well;
                _itemViews[i].WithGradient(fill, fill);
                UiBuilder.SetBorder(_itemViews[i], selected ? SelectedBorder : fitsCity ? UiColors.FrameBlue : ItemBorder);
                _itemInnerFrames[i].style.display = selected && fitsCity ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        // Mavi çerçeve: tesisin ürünlerinden en az birinin girdisi bu şehirde üretiliyor. Hangisi olduğunu ürün düğmesinin çerçevesi gösterir.
        private bool HasKombina(int building)
        {
            EconomyDefinition definition = _session.Definition;
            for (int i = definition.BuildingRecipeStart[building]; i < definition.BuildingRecipeStart[building + 1]; i++)
            {
                if (KombinaLinks(definition.BuildingRecipes[i]) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        // Bonusu veren bağlantı sayısı; yalnızca şehirde kurulu ve bitmiş tesisler sayılır.
        private int KombinaLinks(int recipe)
        {
            return FacilityCommands.LinkCount(_session.Definition, _session.World, _city, recipe);
        }

        private void RefreshDetail()
        {
            if (_picked < 0)
            {
                ShowNothingToBuild();
                return;
            }

            EconomyDefinition definition = _session.Definition;
            WorldState world = _session.World;
            BuildingViewData view = _session.BuildingViews[_picked];

            _detailName.text = view.Name;
            int days = OrderCosts.BuildDays(definition, world, _city, _picked);
            _detailDays.text = definition.BuildingLocked[_picked] ? "" : days + " gün";
            RefreshRecipe(view);

            string note = !string.IsNullOrEmpty(view.Note) ? view.Note : GroupNote(definition.BuildingTabs[_picked]);
            _detailNote.text = note;
            _detailNote.style.display = string.IsNullOrEmpty(note) ? DisplayStyle.None : DisplayStyle.Flex;

            RefreshKombina();
            RefreshCosts();

            BuildBlock block = FacilityCommands.CheckBuild(definition, world, _session.Player, _city, _picked);
            bool canBuild = block == BuildBlock.None;
            ShowBuildButton(canBuild, BuildLabel(block, days));
        }

        // Simge yalnızca kurulabilirken görünür; engel varsa düğmede nedeni yazar.
        private void ShowBuildButton(bool canBuild, string text)
        {
            _buildButton.SetAvailable(canBuild);
            _buildIcon.style.display = canBuild ? DisplayStyle.Flex : DisplayStyle.None;
            _buildLabel.text = text;
        }

        private void RefreshRecipe(BuildingViewData view)
        {
            if (_recipeBuilding == _picked)
            {
                return;
            }

            _recipeBuilding = _picked;
            EconomyDefinition definition = _session.Definition;
            _recipe = definition.BuildingDefaultRecipe(_picked);
            BuildProducts();
            if (definition.HasProductChoice(_picked))
            {
                PickProduct(_recipe);
            }
            else if (_recipe == WorldState.NoRecipe)
            {
                _flow.ShowText(view.ProducesIcon, view.Produces);
            }
            else
            {
                ShowFlow();
            }
        }

        private void ShowFlow()
        {
            _flow.ShowRecipe(_picked, _recipe, FirstLevel, FacilityCommands.DepositPermille(_session.World, _city, _picked));
        }

        // Birden çok ürünü olan tesiste üretim satırının üstünde ürün düğmeleri durur.
        private void BuildProducts()
        {
            _products.Clear();
            _productViews.Clear();
            _productInnerFrames.Clear();
            EconomyDefinition definition = _session.Definition;
            bool hasChoice = definition.HasProductChoice(_picked);
            _products.style.display = hasChoice ? DisplayStyle.Flex : DisplayStyle.None;
            if (!hasChoice)
            {
                return;
            }

            for (int i = definition.BuildingRecipeStart[_picked]; i < definition.BuildingRecipeStart[_picked + 1]; i++)
            {
                AddProduct(definition.BuildingRecipes[i]);
            }
        }

        private void AddProduct(int recipe)
        {
            MetalPanel product = new MetalPanel().WithHitOutset(0f, UiBuilder.SmallButtonHitOutset).WithClick(() => PickProduct(recipe));
            product.AddToClassList("gw-builder-product");
            product.style.marginLeft = _productViews.Count == 0 ? 0f : ItemGap;
            _products.Add(product);
            _productViews.Add(product);

            ResourceViewData view = _session.ResourceViews[_text.ProductResource(recipe)];
            VisualElement icon = _session.Icons.CreateResourceIcon(view, StrokeItem);
            icon.AddToClassList("gw-builder-product-icon");
            product.Add(icon);
            UiBuilder.Text(product, view.Name, "gw-builder-product-name", "gw-f-600");
            UiBuilder.Text(product, _text.RateAmount(_picked, recipe, FirstLevel), "gw-stat-caption");
            _productInnerFrames.Add(AddInnerFrame(product));
        }

        // Üretim ve kombina satırları seçili ürününkidir.
        private void PickProduct(int recipe)
        {
            _recipe = recipe;
            EconomyDefinition definition = _session.Definition;
            int first = definition.BuildingRecipeStart[_picked];
            for (int i = 0; i < _productViews.Count; i++)
            {
                bool selected = definition.BuildingRecipes[first + i] == recipe;
                bool hasKombina = KombinaLinks(definition.BuildingRecipes[first + i]) > 0;
                Color fill = selected ? SelectedFill : UiColors.Well;
                _productViews[i].WithGradient(fill, fill);
                UiBuilder.SetBorder(_productViews[i], selected ? SelectedBorder : hasKombina ? UiColors.FrameBlue : ItemBorder);
                _productInnerFrames[i].style.display = selected && hasKombina ? DisplayStyle.Flex : DisplayStyle.None;
            }

            ShowFlow();
            RefreshKombina();
        }

        private void ShowNothingToBuild()
        {
            _products.style.display = DisplayStyle.None;
            _detailName.text = "Kurulacak tesis yok";
            _detailDays.text = "";
            _recipeBuilding = WorldState.NoBuilding;
            _flow.Hide();
            _detailNote.text = "Bu şehirde bilinen kaynak yok.";
            _detailNote.style.display = DisplayStyle.Flex;
            _detailKombina.text = "";
            ShowBuildButton(false, "KAYNAK YOK");
            for (int i = 0; i < _costValues.Length; i++)
            {
                _costValues[i].text = NoCost;
            }
        }

        private void RefreshKombina()
        {
            int links = KombinaLinks(_recipe);
            if (links > 0)
            {
                _detailKombina.text = "Entegre: " + LinkedNames() + " sayesinde " + ProductGain(links);
                _detailKombina.style.color = UiColors.Good;
                return;
            }

            List<string> boosted = BoostedNames(_recipe);
            if (boosted.Count > 0)
            {
                _detailKombina.text = "Entegre: " + string.Join(", ", boosted) + " +" + KombinaPercent(1) + " verim kazanır";
                _detailKombina.style.color = UiColors.Good;
                return;
            }

            // Hammaddenin yatağı var ama madeni bitmemiş: bonusun nasıl alınacağı yazar.
            List<string> mines = LocalMineNames();
            _detailKombina.text = mines.Count > 0
                ? "Bu şehirde " + string.Join(", ", mines) + " çalışırsa " + ProductGain(mines.Count)
                : "Bu şehirde entegre tesis yok";
            _detailKombina.style.color = Muted;
        }

        // Bonusu kurulacak tesisin ürünü alır; madenin kendisi değil. Ürünün adı bu yüzden yazılır.
        private string ProductGain(int links)
        {
            return _text.ProductName(_recipe) + " üretimi " + KombinaPercent(links) + " artar";
        }

        private string KombinaPercent(int links)
        {
            float percent = FacilityCommands.KombinaPermille(_session.Definition, links) / KombinaPercentDivisor;
            return "%" + percent.ToString("0.#").Replace('.', ',');
        }

        // Aynı türden birden çok tesis tek yazılır, başında sayısı durur: "2 Çelik fabrikası".
        private string LinkedNames()
        {
            EconomyDefinition definition = _session.Definition;
            WorldState world = _session.World;
            var names = new List<string>();
            var counts = new List<int>();
            for (int slot = world.CitySlotStart[_city]; slot < world.CitySlotStart[_city + 1]; slot++)
            {
                if (FacilityCommands.IsInService(world, slot) && definition.IsLinked(_recipe, world.FacilityRecipe[slot]))
                {
                    string name = _session.BuildingViews[world.FacilityBuilding[slot]].Name;
                    int index = names.IndexOf(name);
                    if (index < 0)
                    {
                        names.Add(name);
                        counts.Add(1);
                    }
                    else
                    {
                        counts[index]++;
                    }
                }
            }

            for (int i = 0; i < names.Count; i++)
            {
                names[i] = counts[i] > 1 ? counts[i] + " " + names[i] : names[i];
            }

            return string.Join(", ", names);
        }

        // Bu ürünü yapan tesis kurulunca şehirde bonusu artacak fabrikalar; üst sınıra varan sayılmaz.
        private List<string> BoostedNames(int recipe)
        {
            EconomyDefinition definition = _session.Definition;
            WorldState world = _session.World;
            var names = new List<string>();
            for (int slot = world.CitySlotStart[_city]; slot < world.CitySlotStart[_city + 1]; slot++)
            {
                if (definition.IsLinked(world.FacilityRecipe[slot], recipe) && world.FacilityKombinaPermille[slot] < definition.Balance.KombinaMaxPermille)
                {
                    string name = _session.BuildingViews[world.FacilityBuilding[slot]].Name;
                    if (!names.Contains(name))
                    {
                        names.Add(name);
                    }
                }
            }

            return names;
        }

        // Şehrin yataklarından, seçili ürüne bonus verebilecek madenler.
        private List<string> LocalMineNames()
        {
            EconomyDefinition definition = _session.Definition;
            var names = new List<string>();
            foreach (int deposit in _cityDeposits)
            {
                if (definition.IsLinked(_recipe, definition.BuildingDefaultRecipe(deposit)))
                {
                    names.Add(_session.BuildingViews[deposit].Name);
                }
            }

            return names;
        }

        private void RefreshCosts()
        {
            EconomyDefinition definition = _session.Definition;
            WorldState world = _session.World;

            long money = OrderCosts.BuildMoneyMilli(definition, world, _city, _picked);
            _costValues[0].text = money > 0 ? NumberFormat.Compact(money / EconomyDefinition.MilliPerUnit) : NoCost;
            _costValues[0].style.color = money > world.Money[_session.Player] ? UiColors.Warn : UiColors.Text;

            int stockBase = _session.Player * world.ResourceCount;
            for (int i = 0; i < _costResources.Length; i++)
            {
                long need = MaterialNeed(_costResources[i]);
                long have = world.Stock[stockBase + _costResources[i]];
                Label value = _costValues[i + 1];
                value.text = need > 0
                    ? NumberFormat.Compact(have / EconomyDefinition.MilliPerUnit) + "/" + NumberFormat.Compact(need / EconomyDefinition.MilliPerUnit)
                    : NoCost;
                value.style.color = need > have ? UiColors.Warn : UiColors.Text;
            }
        }

        private long MaterialNeed(int resource)
        {
            EconomyDefinition definition = _session.Definition;
            for (int i = definition.BuildingMaterialStart[_picked]; i < definition.BuildingMaterialStart[_picked + 1]; i++)
            {
                if (definition.BuildingMaterialResource[i] == resource)
                {
                    return OrderCosts.BuildMaterialMilli(definition, _session.World, _city, i);
                }
            }

            return 0;
        }

        private static string LockText(BuildBlock block)
        {
            switch (block)
            {
                case BuildBlock.Locked: return "Ordu tasarlanınca";
                case BuildBlock.NeedsCoast: return "Kıyı gerekir";
                case BuildBlock.AlreadyBuilt: return "Kurulu";
                default: return null;
            }
        }

        private static string BuildLabel(BuildBlock block, int days)
        {
            switch (block)
            {
                case BuildBlock.Locked: return "ORDU TASARLANINCA";
                case BuildBlock.NeedsCoast: return "KIYI GEREKİR";
                case BuildBlock.AlreadyBuilt: return "KURULU";
                case BuildBlock.NoDeposit: return "KAYNAK YOK";
                case BuildBlock.NoSlot: return "BOŞ SLOT YOK";
                case BuildBlock.NoMoney: return "NAKİT YETMİYOR";
                case BuildBlock.NoMaterials: return "MALZEME EKSİK";
                default: return "KUR · " + days + " GÜN";
            }
        }

        private void OnBuild()
        {
            if (_picked < 0)
            {
                return;
            }

            int slot = _session.Build(_city, _picked, _recipe);
            if (slot >= 0)
            {
                Debug.Log("GeoWarUi build building=" + _session.Definition.BuildingKeys[_picked] + " slot=" + slot);
                Close();
                _changed();
                _built(slot);
            }
        }
    }
}
