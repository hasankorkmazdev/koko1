using System;
using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Oyuncunun iline dokununca açılan panel: bayrak, kısa bilgi, rezervler, slotlar ve seçili tesis.
    public sealed class ProvincePanelView
    {
        private const float StrokeBold = 2.4f;
        private const float StrokeTile = 1.8f;
        private const int LowSatisfactionPercent = 50;
        private const float StatGap = 4f;
        private const string EmptySlotIcon = "plus";
        private const string UpgradeIcon = "upgrade";
        private const string BuildIcon = "factory";

        private static readonly Color TileEmptyBorder = UiColors.Hex("#5F5C44");
        private static readonly Color TileSelectedBorder = UiColors.Hex("#F6EBC2");
        private static readonly Color TileSelectedFill = UiColors.Hex("#3D3B2A");
        private static readonly Color TilePlusTint = UiColors.Hex("#8A8468");
        private static readonly Color DisabledFill = UiColors.Hex("#2C2B20");
        private static readonly Color DisabledText = UiColors.Hex("#B5AE92");

        private readonly GameSession _session;
        private readonly FacilityText _text;
        private readonly Action<int> _openBuilder;
        private readonly Action<int> _openTax;
        private readonly Action<int> _openUpgrade;
        private readonly CityInfoParts _info;

        private readonly MetalPanel _panel;
        private readonly Label _name;
        private readonly Label _sub;
        private readonly Label _population;
        private readonly Label _satisfaction;
        private readonly VisualElement _satisfactionFill;
        private readonly Label _tax;
        private Label _taxIncome;
        private Label _taxPending;
        private readonly Label _slotCaption;
        private readonly ScrollView _tiles;
        private readonly MetalPanel _detailCard;
        private readonly VisualElement _emptyDetail;
        private readonly VisualElement _builtDetail;
        private readonly VisualElement _detailHead;
        private VisualElement _detailIcon;
        private int _detailIconBuilding = WorldState.NoBuilding;
        private readonly Label _detailName;
        private readonly Label _detailLevel;
        private readonly VisualElement _detailInfo;
        private readonly Label _detailRate;
        private VisualElement _detailProductIcon;
        private int _detailProductResource = FacilityText.NoResource;
        private readonly Label _detailProduct;
        private readonly Label _detailOwner;
        private readonly VisualElement _experienceFill;
        private readonly Label _status;
        private readonly MetalPanel _product;
        private readonly MetalPanel _upgrade;
        private readonly Label _survey;

        private readonly List<MetalPanel> _tileViews = new List<MetalPanel>();
        private readonly List<Label> _tileLevels = new List<Label>();
        private readonly List<int> _tileBuildings = new List<int>();

        private int _city = -1;
        private int _selectedSlot = -1;

        public ProvincePanelView(VisualElement frame, GameSession session, FacilityText text, Action close, Action openCountry, Action<int> openBuilder, Action<int> openTax, Action<int> openProduct, Action<int> openUpgrade, Action<int> openSurvey)
        {
            _session = session;
            _text = text;
            _openBuilder = openBuilder;
            _openTax = openTax;
            _openUpgrade = openUpgrade;
            _info = new CityInfoParts(session);

            _panel = new MetalPanel().WithGradient(UiBuilder.PanelTop, UiBuilder.PanelBottom).WithRivets();
            _panel.AddToClassList("gw-panel");
            _panel.AddToClassList("gw-province-panel");
            _panel.style.display = DisplayStyle.None;
            frame.Add(_panel);

            VisualElement header = UiBuilder.Passive(_panel, "gw-panel-header");
            VisualElement title = UiBuilder.Passive(header, "gw-panel-title");
            _info.AddFlagButton(title, openCountry);
            _name = UiBuilder.Text(title, "", "gw-tag");
            _sub = UiBuilder.Text(title, "", "gw-panel-sub");
            UiBuilder.CloseButton(header, session, close);

            _info.AddBrief(_panel);

            // Tek sıra: nüfus ve memnuniyet, vergi düğmesi, kaynaklar.
            VisualElement row = UiBuilder.Passive(_panel, "gw-city-row");
            VisualElement data = UiBuilder.Passive(row, "gw-city-box", "gw-city-data");
            _population = AddDataLine(data, "Nüfus");
            _satisfaction = AddDataLine(data, "Memnuniyet");
            VisualElement bar = UiBuilder.Passive(data, "gw-city-bar");
            _satisfactionFill = UiBuilder.Passive(bar, "gw-bar-fill");

            _tax = AddTaxButton(row);

            VisualElement resources = UiBuilder.Passive(row, "gw-city-box", "gw-city-resources");
            _info.AddDeposits(resources, "gw-deposit-list", showsUnknown: true);
            MetalPanel survey = UiBuilder.MetalButton().WithClick(() => openSurvey(_city));
            survey.AddToClassList("gw-city-survey");
            VisualElement surveyIcon = session.Icons.CreateSurveyIcon();
            surveyIcon.AddToClassList("gw-survey-icon");
            survey.Add(surveyIcon);
            _survey = UiBuilder.Text(survey, "", "gw-f-600");
            resources.Add(survey);

            VisualElement slots = UiBuilder.Passive(_panel, "gw-slots");
            _slotCaption = UiBuilder.Text(slots, "", "gw-slots-caption");
            _tiles = UiBuilder.HorizontalScroll(slots, "gw-slot-scroll");

            _detailCard = new MetalPanel().WithGradient(UiColors.Well, UiColors.Well);
            _detailCard.pickingMode = PickingMode.Ignore;
            _detailCard.AddToClassList("gw-detail-card");
            _panel.Add(_detailCard);

            _emptyDetail = UiBuilder.Passive(_detailCard, "gw-detail");
            BuildEmptyDetail(_emptyDetail);

            _builtDetail = UiBuilder.Passive(_detailCard, "gw-detail");
            _detailHead = UiBuilder.Passive(_builtDetail, "gw-detail-head");
            _detailIcon = new IconElement(session.Icons.Get(EmptySlotIcon), UiColors.Text, StrokeTile);
            _detailIcon.AddToClassList("gw-detail-icon");
            _detailHead.Add(_detailIcon);

            VisualElement detailText = UiBuilder.Passive(_detailHead, "gw-detail-text");
            VisualElement detailRow = UiBuilder.Passive(detailText, "gw-detail-row");
            _detailName = UiBuilder.Text(detailRow, "", "gw-detail-name", "gw-f-oswald-700");
            _detailLevel = UiBuilder.Text(detailRow, "", "gw-detail-level", "gw-f-700");
            _detailInfo = UiBuilder.Passive(detailText, "gw-detail-info");
            _detailRate = UiBuilder.Text(_detailInfo, "", "gw-doc");
            _detailProductIcon = UiBuilder.Passive(_detailInfo, "gw-detail-product-icon");
            _detailProduct = UiBuilder.Text(_detailInfo, "", "gw-doc");
            _detailOwner = UiBuilder.Text(_detailInfo, "", "gw-doc");

            VisualElement experienceRow = UiBuilder.Passive(_builtDetail, "gw-xp-row");
            UiBuilder.Text(experienceRow, "Deneyim", "gw-xp-caption");
            VisualElement experienceBar = UiBuilder.Passive(experienceRow, "gw-xp-bar");
            _experienceFill = UiBuilder.Passive(experienceBar, "gw-bar-fill");
            _status = UiBuilder.Text(experienceRow, "", "gw-xp-status", "gw-f-600");

            // Yalnızca birden çok ürünü olan devlet tesisinde görünür.
            _product = UiBuilder.MetalButton().WithHitOutset(0f, UiBuilder.SmallButtonHitOutset).WithClick(() => openProduct(_selectedSlot));
            _product.AddToClassList("gw-product-button");
            UiBuilder.Text(_product, "ÜRÜN", "gw-f-oswald-700");
            experienceRow.Add(_product);

            // Bedel ve onay açılan penceredir; düğme malzeme eksikken de çalışır, eksik orada görünür.
            _upgrade = UiBuilder.GoldButton().WithHitOutset(0f, UiBuilder.SmallButtonHitOutset).WithClick(() => _openUpgrade(_selectedSlot));
            _upgrade.AddToClassList("gw-gold-button");
            _upgrade.style.marginLeft = StatGap * 2f;
            UiBuilder.AddButtonIcon(_upgrade, session, UpgradeIcon);
            Label upgradeLabel = UiBuilder.Text(_upgrade, "YÜKSELT", "gw-f-oswald-700");
            upgradeLabel.style.color = UiColors.DarkText;
            experienceRow.Add(_upgrade);
        }

        public void Show(int city, int preferredSlot)
        {
            _city = city;
            int first = _session.World.CitySlotStart[city];
            _selectedSlot = preferredSlot >= 0 ? preferredSlot : first;
            _panel.style.display = DisplayStyle.Flex;

            WorldState world = _session.World;
            _name.text = NumberFormat.Upper(_session.Map.ProvinceNames[city]);

            _info.Show(city);
            BuildTiles();
            Refresh();
        }

        public void Hide()
        {
            _city = -1;
            _panel.style.display = DisplayStyle.None;
        }

        // Yeni tesis kurulunca paneli o tesise getirir.
        public void ShowSlot(int slot)
        {
            if (_city >= 0)
            {
                _selectedSlot = slot;
                BuildTiles();
                Refresh();
            }
        }

        // Gün bitince çağrılır; her karede değil.
        public void Refresh()
        {
            if (_city < 0)
            {
                return;
            }

            WorldState world = _session.World;
            _info.Refresh(_city);
            _population.text = NumberFormat.Compact(world.Population[_city]);

            int satisfaction = _session.CitySatisfactionPercent(_city);
            Color satisfactionColor = satisfaction < LowSatisfactionPercent ? UiColors.Warn : UiColors.Good;
            _satisfaction.text = satisfaction.ToString();
            _satisfaction.style.color = satisfactionColor;
            _satisfactionFill.style.width = Length.Percent(satisfaction);
            _satisfactionFill.style.backgroundColor = satisfactionColor;
            RefreshUnrest();

            // Arama sürerken düğmede kalan gün yazar.
            int surveyDays = world.CitySurveyDays[_city];
            _survey.text = surveyDays > 0 ? surveyDays + " gün" : "Ara";
            _survey.style.color = surveyDays > 0 ? UiColors.Gold : UiColors.Text;

            _slotCaption.text = "Slot " + FacilityCommands.UsedSlots(world, _city) + "/" + FacilityCommands.SlotCount(world, _city);
            RefreshTiles();
            RefreshDetail();
        }

        // Şehir kodunun yerinde isyan veya taviz süresi yazar; tavizdeki şehrin vergisi sıfırdır.
        private void RefreshUnrest()
        {
            WorldState world = _session.World;
            int rebellionDays = world.CityRebellionDays[_city];
            int concessionDays = world.CityConcessionDays[_city];

            _sub.text = rebellionDays > 0 ? "İsyan · " + rebellionDays + " gün"
                : concessionDays > 0 ? "Taviz · " + concessionDays + " gün"
                : _session.Map.ProvinceIds[_city];
            _sub.style.color = rebellionDays > 0 ? UiColors.Warn : concessionDays > 0 ? UiColors.Gold : DisabledText;
            int percent = TaxCommands.EffectivePercent(world, _city);
            long income = TaxCommands.DailyIncomeMilli(_session.Definition.Balance, world.Population[_city], percent);
            _tax.text = "%" + percent;
            _taxIncome.text = (income > 0 ? "+" : "") + NumberFormat.Amount(income) + " / gün";
            _taxIncome.style.color = income > 0 ? UiColors.Good : DisabledText;

            // Son satır yalnızca bekleyen karar varsa görünür: oran ocakta değişecek.
            int next = world.CityNextTaxPercent[_city];
            bool isPending = next != world.CityTaxPercent[_city];
            _taxPending.style.display = isPending ? DisplayStyle.Flex : DisplayStyle.None;
            if (isPending)
            {
                _taxPending.text = _session.Ui.Months[0] + "'ta %" + next;
            }
        }

        // Vergi kutusu aynı zamanda ayar düğmesidir.
        private Label AddTaxButton(VisualElement parent)
        {
            MetalPanel button = UiBuilder.MetalButton().WithClick(() => _openTax(_city));
            button.AddToClassList("gw-city-tax");
            parent.Add(button);

            Label value = AddDataLine(button, "Vergi");
            _taxIncome = UiBuilder.Text(button, "", "gw-city-income", "gw-f-600");
            _taxPending = UiBuilder.Text(button, "", "gw-stat-caption");
            return value;
        }

        private static Label AddDataLine(VisualElement parent, string caption)
        {
            VisualElement line = UiBuilder.Passive(parent, "gw-city-line");
            UiBuilder.Text(line, caption, "gw-stat-caption");
            return UiBuilder.Text(line, "", "gw-city-value", "gw-f-700");
        }

        private void BuildEmptyDetail(VisualElement parent)
        {
            VisualElement row = UiBuilder.Passive(parent, "gw-empty-row");
            VisualElement text = UiBuilder.Passive(row, "gw-empty-text");
            UiBuilder.Text(text, "Boş slot", "gw-detail-name", "gw-f-oswald-700");
            UiBuilder.Text(text, "Para ve malzeme harcayarak tesis kurabilirsin.", "gw-doc");

            MetalPanel build = UiBuilder.GoldButton().WithHitOutset(0f, UiBuilder.SmallButtonHitOutset).WithClick(() => _openBuilder(_city));
            build.AddToClassList("gw-gold-button");
            UiBuilder.AddButtonIcon(build, _session, BuildIcon);
            Label label = UiBuilder.Text(build, "TESİS KUR", "gw-f-oswald-700");
            label.style.color = UiColors.DarkText;
            row.Add(build);
        }

        private void BuildTiles()
        {
            _tiles.Clear();
            _tileViews.Clear();
            _tileLevels.Clear();
            _tileBuildings.Clear();

            WorldState world = _session.World;
            for (int slot = world.CitySlotStart[_city]; slot < world.CitySlotStart[_city + 1]; slot++)
            {
                int current = slot;
                MetalPanel tile = new MetalPanel().WithClick(() => SelectSlot(current));
                tile.AddToClassList("gw-tile");
                _tiles.Add(tile);

                int building = world.FacilityBuilding[slot];
                bool isEmpty = building == WorldState.NoBuilding;
                VisualElement icon = isEmpty
                    ? new IconElement(_session.Icons.Get(EmptySlotIcon), TilePlusTint, StrokeTile)
                    : _session.Icons.CreateBuildingIcon(_session.BuildingViews[building], UiColors.Text, StrokeTile);
                icon.AddToClassList("gw-tile-icon");
                tile.Add(icon);

                Label level = UiBuilder.Text(tile, "", "gw-tile-level");
                level.style.display = isEmpty ? DisplayStyle.None : DisplayStyle.Flex;

                _tileViews.Add(tile);
                _tileLevels.Add(level);
                _tileBuildings.Add(building);
            }
        }

        private void RefreshTiles()
        {
            WorldState world = _session.World;
            int first = world.CitySlotStart[_city];
            for (int i = 0; i < _tileViews.Count; i++)
            {
                int slot = first + i;
                bool selected = slot == _selectedSlot;
                bool isEmpty = _tileBuildings[i] == WorldState.NoBuilding;

                Color fill = selected ? TileSelectedFill : UiColors.Well;
                Color border = selected ? TileSelectedBorder : isEmpty ? TileEmptyBorder : _text.Status(slot).Accent;
                _tileViews[i].WithGradient(fill, fill);
                UiBuilder.SetBorder(_tileViews[i], border);

                if (!isEmpty)
                {
                    _tileLevels[i].text = world.FacilityLevel[slot].ToString();
                }
            }
        }

        // Bu bölüm her gün yenilenir; ikon yalnızca seçili tesisin türü değişince yeniden kurulur.
        private void ShowDetailIcon(int building)
        {
            if (building == _detailIconBuilding)
            {
                return;
            }

            _detailIconBuilding = building;
            _detailIcon.RemoveFromHierarchy();
            _detailIcon = _session.Icons.CreateBuildingIcon(_session.BuildingViews[building], UiColors.Text, StrokeTile);
            _detailIcon.AddToClassList("gw-detail-icon");
            _detailHead.Insert(0, _detailIcon);
        }

        // Ürün simgesi yalnızca ürün değişince yeniden kurulur.
        private void ShowDetailProduct(int resource)
        {
            bool hasProduct = resource != FacilityText.NoResource;
            _detailProductIcon.style.display = hasProduct ? DisplayStyle.Flex : DisplayStyle.None;
            _detailProduct.style.display = hasProduct ? DisplayStyle.Flex : DisplayStyle.None;
            if (!hasProduct || resource == _detailProductResource)
            {
                return;
            }

            _detailProductResource = resource;
            ResourceViewData view = _session.ResourceViews[resource];
            int index = _detailInfo.IndexOf(_detailProductIcon);
            _detailProductIcon.RemoveFromHierarchy();
            _detailProductIcon = _session.Icons.CreateResourceIcon(view, StrokeTile);
            _detailProductIcon.AddToClassList("gw-detail-product-icon");
            _detailInfo.Insert(index, _detailProductIcon);
            _detailProduct.text = view.Name;
        }

        private void RefreshDetail()
        {
            WorldState world = _session.World;
            int building = world.FacilityBuilding[_selectedSlot];
            bool isEmpty = building == WorldState.NoBuilding;
            _emptyDetail.style.display = isEmpty ? DisplayStyle.Flex : DisplayStyle.None;
            _builtDetail.style.display = isEmpty ? DisplayStyle.None : DisplayStyle.Flex;
            if (isEmpty)
            {
                UiBuilder.SetBorder(_detailCard, TileEmptyBorder);
                return;
            }

            int level = world.FacilityLevel[_selectedSlot];
            FacilityStatus status = _text.Status(_selectedSlot);
            UiBuilder.SetBorder(_detailCard, status.Accent);
            ShowDetailIcon(building);
            _detailName.text = _session.BuildingViews[building].Name;
            _detailLevel.text = "Seviye " + level;
            int deposit = FacilityCommands.DepositPermille(world, world.FacilityCity[_selectedSlot], building);
            int recipe = world.FacilityRecipe[_selectedSlot];
            _detailRate.text = _text.RateAmount(building, recipe, level, deposit);
            ShowDetailProduct(_text.ProductResource(recipe));
            _detailOwner.text = "· " + _text.Owner(_selectedSlot);
            _experienceFill.style.width = Length.Percent(_text.ExperiencePercent(_selectedSlot));
            _experienceFill.style.backgroundColor = status.BarColor;
            _status.text = status.Text;
            _status.style.color = status.TextColor;

            _product.style.display = _session.CanChooseProduct(_selectedSlot) ? DisplayStyle.Flex : DisplayStyle.None;
            bool isReady = FacilityCommands.IsReadyToUpgrade(_session.Definition, world, _selectedSlot);
            _upgrade.style.display = isReady ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void SelectSlot(int slot)
        {
            _selectedSlot = slot;
            RefreshTiles();
            RefreshDetail();
        }
    }

    // Başka ülkenin iline dokununca açılan panel: bayrak, kısa bilgi ve rezervler. İlişki ve savaş bayraktan açılan ülke panelindedir.
    public sealed class ForeignPanelView
    {
        private const int NoProvince = -1;

        // Bundan uzun şehir adı bayrak ve kapatma düğmesinin arasına küçük yazıyla sığar.
        private const int LongNameLength = 26;

        private readonly GameSession _session;
        private readonly CityInfoParts _info;
        private readonly MetalPanel _panel;
        private readonly Label _name;
        private readonly Label _sub;

        private int _province = NoProvince;

        public ForeignPanelView(VisualElement frame, GameSession session, Action close, Action openCountry)
        {
            _session = session;
            _info = new CityInfoParts(session);

            _panel = new MetalPanel().WithGradient(UiBuilder.PanelTop, UiBuilder.PanelBottom).WithRivets();
            _panel.AddToClassList("gw-panel");
            _panel.AddToClassList("gw-foreign-panel");
            _panel.style.display = DisplayStyle.None;
            frame.Add(_panel);

            VisualElement header = UiBuilder.Passive(_panel, "gw-panel-header");
            VisualElement title = UiBuilder.Passive(header, "gw-panel-title");
            _info.AddFlagButton(title, openCountry);
            VisualElement column = UiBuilder.Passive(title, "gw-panel-title-column");
            _name = UiBuilder.Text(column, "", "gw-tag", "gw-tag-small");
            _sub = UiBuilder.Text(column, "", "gw-panel-sub-below");
            UiBuilder.CloseButton(header, session, close);

            _info.AddBrief(_panel);

            VisualElement resources = UiBuilder.Passive(_panel, "gw-resources");
            _info.AddDeposits(resources);
        }

        public void Show(int province)
        {
            _province = province;
            int country = _session.ProvinceOwner[province];
            _name.text = NumberFormat.Upper(_session.Map.ProvinceNames[province]);
            _name.EnableInClassList("gw-tag-long", _name.text.Length > LongNameLength);
            _sub.text = _session.CountryTitle(country) + " · " + CountryPanelView.RelationName(_session.Relations[country]);
            _info.Show(province);
            _panel.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            _province = NoProvince;
            _panel.style.display = DisplayStyle.None;
        }

        // Gün bitince çağrılır; her karede değil.
        public void Refresh()
        {
            if (_province != NoProvince)
            {
                _info.Refresh(_province);
            }
        }
    }
}
