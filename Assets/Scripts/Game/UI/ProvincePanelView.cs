using System;
using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Oyuncunun iline dokununca açılan panel: bayrak, kısa bilgi, rezervler, slotlar ve seçili tesis.
    public sealed class ProvincePanelView : WindowBase
    {
        private const float StrokeTile = 1.8f;
        private const int LowSatisfactionPercent = 50;
        private const string EmptySlotIcon = "plus";
        private const string UpgradeIcon = "upgrade";
        private const string BuildIcon = "factory";
        private const string EnergyIcon = "bolt";
        private const string PauseIcon = "pause";
        private const string ResumeIcon = "play";
        private const int TileRows = 2;
        private const int NoBar = -1;
        private const string TileMarkClass = "gw-tile-mark";
        private const string TilePausedClass = "gw-tile-paused";
        private const string TileBuildingClass = "gw-tile-building";
        private const string TileUpgradingClass = "gw-tile-upgrading";
        private const string TileDemolishingClass = "gw-tile-demolishing";
        private const string TileReadySelectedClass = "gw-tile-ready-selected";
        private const string TileReadyDimClass = "gw-tile-ready-dim";

        // GeoWar.uss içindeki .gw-tile-ready geçiş süresiyle aynıdır.
        private const long ReadyPulseMs = 600;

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
        private readonly Action<int> _openProduct;
        private readonly Action<int> _openUpgrade;
        private readonly CityInfoParts _info;

        private readonly Label _population;
        private readonly Label _satisfaction;
        private readonly VisualElement _satisfactionFill;
        private readonly Label _tax;
        private Label _taxIncome;
        private Label _taxPending;
        private readonly Label _slotCaption;
        private readonly VisualElement[] _tileRows = new VisualElement[TileRows];
        private readonly MetalPanel _detailCard;
        private readonly VisualElement _emptyDetail;
        private readonly VisualElement _builtDetail;
        private readonly VisualElement _detailHead;
        private VisualElement _detailIcon;
        private int _detailIconBuilding = WorldState.NoBuilding;
        private readonly Label _detailName;
        private readonly Label _detailLevel;
        private readonly RecipeLine _flow;
        private (int Building, int Recipe, int Level, int Deposit, int Kombina, bool HasProducts) _shownFlow = (WorldState.NoBuilding, WorldState.NoRecipe, 0, 0, 0, false);
        private readonly VisualElement _experienceFill;
        private readonly VisualElement _energyBar;
        private readonly VisualElement _energyFill;
        private readonly Label _status;
        private readonly MetalPanel _pause;
        private readonly GameButton _pauseButton;
        private readonly IconElement _pauseIcon;
        private readonly VisualElement _actions;
        private readonly GameButton _upgrade;
        private readonly GameButton _close;
        private readonly Label _survey;

        // Kutular görüntü sırasındadır; kutunun hangi slotu gösterdiği _tileSlots içindedir.
        private readonly List<int> _tileSlots = new List<int>();
        private readonly List<MetalPanel> _tileViews = new List<MetalPanel>();
        private readonly List<VisualElement> _tileReadyFrames = new List<VisualElement>();
        private readonly List<Label> _tileLevels = new List<Label>();
        private readonly List<int> _tileBuildings = new List<int>();
        private readonly List<VisualElement> _tileEnergyFills = new List<VisualElement>();
        private readonly List<VisualElement> _tileResearchFills = new List<VisualElement>();

        private readonly IVisualElementScheduledItem _readyPulse;
        private bool _readyDim;

        private int _city = -1;
        private int _selectedSlot = -1;

        public ProvincePanelView(VisualElement frame, GameSession session, FacilityText text, Action exit, Action openCountry, Action<int> openBuilder, Action<int> openTax, Action<int> openProduct, Action<int> openUpgrade, Action<int> openSurvey, Action<int> openClose, Action facilityChanged)
            : base(frame, session, WindowKind.Panel, "", "gw-province-panel", exit)
        {
            _session = session;
            _text = text;
            _openBuilder = openBuilder;
            _openTax = openTax;
            _openProduct = openProduct;
            _openUpgrade = openUpgrade;
            _info = new CityInfoParts(session);

            Title.RemoveFromClassList("gw-tag-small");
            _info.AddFlagButton(Lead, openCountry);

            _info.AddBrief(Root);

            // Tek sıra: nüfus ve memnuniyet, kaynaklar, vergi düğmesi.
            VisualElement row = UiBuilder.Passive(Root, "gw-city-row");
            VisualElement data = UiBuilder.Passive(row, "gw-city-box", "gw-city-data");
            _population = AddDataLine(data, "Nüfus");
            _satisfaction = AddDataLine(data, "Memnuniyet");
            VisualElement bar = UiBuilder.Passive(data, "gw-city-bar");
            _satisfactionFill = UiBuilder.Passive(bar, "gw-bar-fill");

            VisualElement resources = UiBuilder.Passive(row, "gw-city-box", "gw-city-resources");
            _info.AddDeposits(resources, "gw-deposit-list", showsUnknown: true);
            MetalPanel survey = UiBuilder.MetalButton().WithClick(() => openSurvey(_city));
            survey.AddToClassList("gw-city-survey");
            VisualElement surveyIcon = session.Icons.CreateSurveyIcon();
            surveyIcon.AddToClassList("gw-survey-icon");
            survey.Add(surveyIcon);
            _survey = UiBuilder.Text(survey, "", "gw-f-600");
            resources.Add(survey);

            _tax = AddTaxButton(row);

            VisualElement slots = UiBuilder.Passive(Root, "gw-slots");
            _slotCaption = UiBuilder.Text(slots, "", "gw-slots-caption");

            // Kutular iki satıra bölünür; sığmazsa iki satır birlikte yana kayar.
            VisualElement tileRows = UiBuilder.Passive(UiBuilder.HorizontalScroll(slots, "gw-slot-scroll").contentContainer, "gw-slot-rows");
            for (int i = 0; i < TileRows; i++)
            {
                _tileRows[i] = UiBuilder.Passive(tileRows, "gw-slot-row");
            }

            // Hazır tesislerin çerçeveleri birlikte atar; hazır tesis yokken ve panel kapalıyken saat durur.
            _readyPulse = Root.schedule.Execute(PulseReady).Every(ReadyPulseMs);
            _readyPulse.Pause();

            _detailCard = new MetalPanel().WithGradient(UiColors.Well, UiColors.Well);
            _detailCard.pickingMode = PickingMode.Ignore;
            _detailCard.AddToClassList("gw-detail-card");
            Root.Add(_detailCard);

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

            // Üretimi durdurur, durmuşsa başlatır. Dokunma alanı görünen düğmeden büyük, gerçek bir kutudur.
            _pause = new MetalPanel().WithGradient(UiColors.Clear, UiColors.Clear).WithClick(() =>
            {
                _session.SetPaused(_selectedSlot, !_session.World.FacilityPaused[_selectedSlot]);
                facilityChanged();
            });
            _pause.AddToClassList("gw-pause-hit");
            detailRow.Add(_pause);
            _pauseButton = new GameButton(ButtonSize.Xs, ButtonTone.Metal, UiBuilder.NoAction).AsSquare();
            _pauseButton.pickingMode = PickingMode.Ignore;
            _pauseIcon = _pauseButton.AddIcon(session.Icons.Get(PauseIcon), 0f, true);
            _pause.Add(_pauseButton);
            _flow = new RecipeLine(detailText, session, text);

            VisualElement experienceRow = UiBuilder.Passive(_builtDetail, "gw-xp-row");
            VisualElement researchIcon = session.Icons.CreateResearchIcon();
            researchIcon.AddToClassList("gw-xp-image");
            _experienceFill = AddBar(experienceRow, researchIcon);
            var energyIcon = new IconElement(session.Icons.Get(EnergyIcon), UiColors.Gold, 0f, true);
            energyIcon.AddToClassList("gw-xp-icon");
            _energyFill = AddBar(experienceRow, energyIcon);
            _energyFill.style.backgroundColor = UiColors.Energy;
            _energyBar = _energyFill.parent.parent;
            _status = UiBuilder.Text(experienceRow, "", "gw-xp-status", "gw-f-600");

            _actions = UiBuilder.Passive(_builtDetail, "gw-detail-actions");

            // Onayı açılan penceredir.
            _close = new GameButton(ButtonSize.Normal, ButtonTone.Danger, () => openClose(_selectedSlot));
            _close.AddToClassList("gw-demolish-button");
            _close.AddImage(session.Icons.CreateDemolishIcon());
            _close.AddText("BİNAYI YIK");
            _actions.Add(_close);

            // Bedel ve onay açılan penceredir; düğme malzeme eksikken de çalışır, eksik orada görünür.
            _upgrade = new GameButton(ButtonSize.Normal, ButtonTone.Gold, () => _openUpgrade(_selectedSlot));
            _upgrade.AddIcon(session.Icons.Get(UpgradeIcon), 0f, true);
            _upgrade.AddText("GELİŞTİR");
            _actions.Add(_upgrade);
        }

        // Yazısız bar: ne gösterdiğini solundaki küçük simge anlatır.
        private static VisualElement AddBar(VisualElement parent, VisualElement icon)
        {
            VisualElement group = UiBuilder.Passive(parent, "gw-xp-group");
            group.Add(icon);
            return UiBuilder.Passive(UiBuilder.Passive(group, "gw-xp-bar"), "gw-bar-fill");
        }

        public void Open(int city, int preferredSlot)
        {
            _city = city;
            Show();

            Title.text = NumberFormat.Upper(_session.Map.ProvinceNames[city]);

            _info.Show(city);
            BuildTiles();
            _selectedSlot = preferredSlot >= 0 ? preferredSlot : _tileSlots[0];
            Refresh();
        }

        protected override void OnClosing()
        {
            _readyPulse.Pause();
            _city = -1;
        }

        // Yeni tesis kurulunca paneli o tesise getirir.
        public void ShowSlot(int slot)
        {
            if (IsOpen)
            {
                _selectedSlot = slot;
                BuildTiles();
                Refresh();
            }
        }

        // Gün bitince çağrılır; her karede değil.
        protected override void RefreshContent()
        {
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
            if (TilesAreStale())
            {
                BuildTiles();
            }

            RefreshTiles();
            RefreshDetail();
        }

        // Yıkımı biten tesisin kutusu boş slota döner; kutular yalnızca o gün yeniden kurulur.
        private bool TilesAreStale()
        {
            for (int i = 0; i < _tileSlots.Count; i++)
            {
                if (_session.World.FacilityBuilding[_tileSlots[i]] != _tileBuildings[i])
                {
                    return true;
                }
            }

            return false;
        }

        // Şehir kodunun yerinde isyan veya taviz süresi yazar; tavizdeki şehrin vergisi sıfırdır.
        private void RefreshUnrest()
        {
            WorldState world = _session.World;
            int rebellionDays = world.CityRebellionDays[_city];
            int concessionDays = world.CityConcessionDays[_city];

            SetSubtitle(rebellionDays > 0 ? "İsyan · " + rebellionDays + " gün"
                : concessionDays > 0 ? "Taviz · " + concessionDays + " gün"
                : _session.Map.ProvinceIds[_city]);
            Subtitle.style.color = rebellionDays > 0 ? UiColors.Warn : concessionDays > 0 ? UiColors.Gold : DisabledText;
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

            VisualElement line = UiBuilder.Passive(button, "gw-city-line");
            VisualElement icon = _session.Icons.CreateMoneyIcon();
            icon.AddToClassList("gw-city-tax-icon");
            line.Add(icon);
            UiBuilder.Text(line, "Vergi", "gw-stat-caption", "gw-city-tax-caption");
            Label value = UiBuilder.Text(line, "", "gw-city-value", "gw-f-700");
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
            UiBuilder.Text(text, "Nakit ve malzeme harcayarak tesis kurabilirsin.", "gw-doc");

            var build = new GameButton(ButtonSize.Normal, ButtonTone.Gold, () => _openBuilder(_city));
            build.AddIcon(_session.Icons.Get(BuildIcon), 0f, true);
            build.AddText("TESİS KUR");
            row.Add(build);
        }

        private void BuildTiles()
        {
            foreach (VisualElement row in _tileRows)
            {
                row.Clear();
            }

            _tileViews.Clear();
            _tileReadyFrames.Clear();
            _tileLevels.Clear();
            _tileBuildings.Clear();
            _tileEnergyFills.Clear();
            _tileResearchFills.Clear();

            WorldState world = _session.World;
            SlotOrder.Collect(world, _city, _tileSlots);
            int perRow = (_tileSlots.Count + TileRows - 1) / TileRows;
            for (int i = 0; i < _tileSlots.Count; i++)
            {
                int slot = _tileSlots[i];
                MetalPanel tile = new MetalPanel().WithClick(() => SelectSlot(slot));
                tile.AddToClassList("gw-tile");
                VisualElement cell = UiBuilder.Passive(_tileRows[i / perRow], "gw-tile-cell");
                cell.Add(tile);
                _tileResearchFills.Add(AddTileBar(cell));
                _tileEnergyFills.Add(AddTileBar(cell));

                int building = world.FacilityBuilding[slot];
                bool isEmpty = building == WorldState.NoBuilding;
                VisualElement icon = isEmpty
                    ? new IconElement(_session.Icons.Get(EmptySlotIcon), TilePlusTint, StrokeTile)
                    : _session.Icons.CreateBuildingIcon(_session.BuildingViews[building], UiColors.Text, StrokeTile);
                icon.AddToClassList("gw-tile-icon");
                tile.Add(icon);

                // Çalışmayan tesiste soluk simgenin üstünde durumun işareti görünür; hangisi olduğunu kutunun sınıfı seçer.
                AddTileMark(tile, "gw-tile-mark-paused", new IconElement(_session.Icons.Get(PauseIcon), UiColors.Text, 0f, true));
                AddTileMark(tile, "gw-tile-mark-building", _session.Icons.CreateConstructionStatusIcon());
                AddTileMark(tile, "gw-tile-mark-upgrading", _session.Icons.CreateResearchStatusIcon());
                AddTileMark(tile, "gw-tile-mark-demolishing", _session.Icons.CreateDemolishStatusIcon());

                VisualElement readyFrame = UiBuilder.Passive(tile, "gw-tile-ready");
                UiBuilder.SetBorder(readyFrame, UiColors.FrameBlue);

                Label level = UiBuilder.Text(tile, "", "gw-tile-level");
                level.style.display = isEmpty ? DisplayStyle.None : DisplayStyle.Flex;

                _tileViews.Add(tile);
                _tileReadyFrames.Add(readyFrame);
                _tileLevels.Add(level);
                _tileBuildings.Add(building);
            }
        }

        private static void AddTileMark(VisualElement tile, string markClass, VisualElement icon)
        {
            icon.AddToClassList("gw-tile-mark-icon");
            UiBuilder.Passive(tile, TileMarkClass, markClass).Add(icon);
        }

        // Aynı anda tek işaret görünür: yıkım hepsinin önündedir; AR-GE sürerken durdurulan tesiste AR-GE öne geçer, durdurulduğu kartta yazar.
        private void RefreshTileMark(MetalPanel tile, int slot)
        {
            WorldState world = _session.World;
            bool isDemolishing = world.FacilityDemolishDays[slot] > 0;
            bool isUpgrading = FacilityCommands.IsUpgrading(world, slot) && !isDemolishing;
            tile.EnableInClassList(TileDemolishingClass, isDemolishing);
            tile.EnableInClassList(TileBuildingClass, world.FacilityBuildDays[slot] > 0 && !isDemolishing);
            tile.EnableInClassList(TileUpgradingClass, isUpgrading);
            tile.EnableInClassList(TilePausedClass, world.FacilityPaused[slot] && !isUpgrading && !isDemolishing);
        }

        // Kutunun altındaki ince barlar: üstte AR-GE, altta enerji. Gizlenen bar yerini korur, kutular oynamaz.
        private static VisualElement AddTileBar(VisualElement cell)
        {
            return UiBuilder.Passive(UiBuilder.Passive(cell, "gw-tile-bar"), "gw-bar-fill");
        }

        // İnşaattaki ve yıkılan tesisin barları boştur; AR-GE'deki tesisin yalnızca AR-GE barı vardır, enerji harcamaz.
        private void RefreshTileBars(int index, int slot)
        {
            bool isBuilt = _tileBuildings[index] != WorldState.NoBuilding && FacilityCommands.IsInService(_session.World, slot);
            int energy = isBuilt && _text.UsesEnergy(slot) ? _text.EnergyPercent() : NoBar;
            ShowTileBar(_tileEnergyFills[index], energy, UiColors.Energy);
            ShowTileBar(_tileResearchFills[index], isBuilt ? _text.ResearchPercent(slot) : NoBar, _text.ResearchColor(slot));
        }

        private static void ShowTileBar(VisualElement fill, int percent, Color color)
        {
            fill.parent.style.visibility = percent == NoBar ? Visibility.Hidden : Visibility.Visible;
            fill.style.width = Length.Percent(Mathf.Max(0, percent));
            fill.style.backgroundColor = color;
        }

        private void RefreshTiles()
        {
            WorldState world = _session.World;
            bool anyReady = false;
            for (int i = 0; i < _tileViews.Count; i++)
            {
                int slot = _tileSlots[i];
                bool selected = slot == _selectedSlot;
                bool isEmpty = _tileBuildings[i] == WorldState.NoBuilding;

                Color fill = selected ? TileSelectedFill : UiColors.Well;
                Color border = selected ? TileSelectedBorder : isEmpty ? TileEmptyBorder : _text.Status(slot).Accent;
                _tileViews[i].WithGradient(fill, fill);
                UiBuilder.SetBorder(_tileViews[i], border);
                RefreshTileMark(_tileViews[i], slot);

                // Seçili kutuda seçim çerçevesi dışta kalır, mavi çerçeve onun içinde yanıp söner.
                bool isReady = FacilityCommands.IsReadyToUpgrade(_session.Definition, world, slot);
                _tileReadyFrames[i].style.display = isReady ? DisplayStyle.Flex : DisplayStyle.None;
                _tileReadyFrames[i].EnableInClassList(TileReadySelectedClass, selected);
                anyReady |= isReady;

                if (!isEmpty)
                {
                    _tileLevels[i].text = world.FacilityLevel[slot].ToString();
                }

                RefreshTileBars(i, slot);
            }

            if (anyReady)
            {
                _readyPulse.Resume();
            }
            else
            {
                _readyPulse.Pause();
            }
        }

        // Atışın kendisi USS geçişidir; burada yalnızca yönü değişir.
        private void PulseReady()
        {
            _readyDim = !_readyDim;
            foreach (VisualElement frame in _tileReadyFrames)
            {
                frame.EnableInClassList(TileReadyDimClass, _readyDim);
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

        // Üretim satırı yalnızca gösterdiği değerler değişince yeniden kurulur.
        // Birden çok ürünü olan tesiste ürünün kendisi düğmedir, ürün seçme penceresini açar.
        private void ShowFlow(int building, int recipe, int level, int deposit, int kombina, bool hasProducts)
        {
            var flow = (building, recipe, level, deposit, kombina, hasProducts);
            if (flow == _shownFlow)
            {
                return;
            }

            _shownFlow = flow;
            if (recipe == WorldState.NoRecipe)
            {
                BuildingViewData view = _session.BuildingViews[building];
                _flow.ShowText(view.ProducesIcon, view.Produces);
            }
            else
            {
                _flow.ShowRecipe(building, recipe, level, deposit, hasProducts ? () => _openProduct(_selectedSlot) : (Action)null, kombina);
            }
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
            ShowFlow(building, world.FacilityRecipe[_selectedSlot], level, deposit, world.FacilityKombinaPermille[_selectedSlot], _session.CanChooseProduct(_selectedSlot));
            _experienceFill.style.width = Length.Percent(_text.ResearchPercent(_selectedSlot));
            _experienceFill.style.backgroundColor = status.BarColor;
            RefreshEnergy();
            _status.text = status.Text;
            _status.style.color = status.TextColor;

            _pause.style.display = _session.CanPause(_selectedSlot) ? DisplayStyle.Flex : DisplayStyle.None;
            bool isPaused = world.FacilityPaused[_selectedSlot];
            _pauseIcon.SetPath(_session.Icons.Get(isPaused ? ResumeIcon : PauseIcon));
            _pauseButton.SetSelected(isPaused);
            bool isReady = FacilityCommands.IsReadyToUpgrade(_session.Definition, world, _selectedSlot);
            _upgrade.style.display = isReady ? DisplayStyle.Flex : DisplayStyle.None;
            bool canClose = _session.CanClose(_selectedSlot);
            _close.style.display = canClose ? DisplayStyle.Flex : DisplayStyle.None;
            _actions.style.display = isReady || canClose ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // Enerji harcamayan tesiste bar görünmez: maden ve santral enerji eksiğinden yavaşlamaz.
        private void RefreshEnergy()
        {
            bool usesEnergy = _text.UsesEnergy(_selectedSlot);
            _energyBar.style.display = usesEnergy ? DisplayStyle.Flex : DisplayStyle.None;
            if (usesEnergy)
            {
                _energyFill.style.width = Length.Percent(_text.EnergyPercent());
            }
        }

        private void SelectSlot(int slot)
        {
            _selectedSlot = slot;
            RefreshTiles();
            RefreshDetail();
        }
    }

    // Başka ülkenin iline yakından dokununca açılan panel: bayrak, kısa bilgi, rezervler ve ülke şeridi. Savaş, barış ve ittifak şeritten açılan ülke panelindedir.
    public sealed class ForeignPanelView : WindowBase
    {
        private const int NoProvince = -1;

        // Bundan uzun şehir adı bayrak ve kapatma düğmesinin arasına küçük yazıyla sığar.
        private const int LongNameLength = 26;
        private const float StrokeArrow = 2.4f;

        private readonly GameSession _session;
        private readonly CityInfoParts _info;
        private readonly Label _country;
        private readonly VisualElement _relation;

        private int _province = NoProvince;

        public ForeignPanelView(VisualElement frame, GameSession session, Action exit, Action openCountry)
            : base(frame, session, WindowKind.Panel, "", "gw-foreign-panel", exit)
        {
            _session = session;
            _info = new CityInfoParts(session);

            _info.AddFlagButton(Lead, openCountry);

            _info.AddBrief(Root);

            VisualElement resources = UiBuilder.Passive(Root, "gw-resources");
            _info.AddDeposits(resources);

            MetalPanel strip = UiBuilder.MetalButton().WithClick(openCountry);
            strip.AddToClassList("gw-country-strip");
            Root.Add(strip);
            _country = UiBuilder.Text(strip, "", "gw-country-strip-name", "gw-f-oswald-600");
            _relation = UiBuilder.Passive(strip, "gw-status-chip");
            UiBuilder.Text(strip, "Ülkeyi aç", "gw-country-strip-action", "gw-f-600");
            var arrow = new IconElement(session.Icons.Get("back"), UiColors.Gold, StrokeArrow);
            arrow.AddToClassList("gw-country-strip-arrow");
            strip.Add(arrow);
        }

        public void Open(int province)
        {
            _province = province;
            Show();
            Title.text = NumberFormat.Upper(_session.Map.ProvinceNames[province]);
            Title.EnableInClassList("gw-tag-long", Title.text.Length > LongNameLength);
            _country.text = NumberFormat.Upper(_session.CountryTitle(_session.ProvinceOwner[province]));
            ShowRelation();
            _info.Show(province);
        }

        // İlişki değişince de çağrılır.
        public void ShowRelation()
        {
            if (IsOpen)
            {
                CountryPanelView.FillStatus(_relation, _session, _session.Relations[_session.ProvinceOwner[_province]]);
            }
        }

        protected override void OnClosing()
        {
            _province = NoProvince;
        }

        // Gün bitince çağrılır; her karede değil.
        protected override void RefreshContent()
        {
            _info.Refresh(_province);
        }
    }
}
