using System;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Şema kurma ve düzenleme ekranı: docs/MILITARY.md 3. Oyuncu taslağı değiştirir; kaydedince komutla oyuna yazılır, geri dönünce atılır.
    public sealed class TemplateEditorView
    {
        public const int NewTemplate = -1;

        private const string AmmoKey = "ammunition";
        private const int IconsPerRow = 4;
        private const string FoodKey = "food";
        private const string FuelKey = "fuel";
        private const string EmptyNameClass = "gw-template-name-empty";

        private sealed class PartRow
        {
            public Label Minus;
            public Label Count;
            public Label Plus;
        }

        private readonly GameSession _session;
        private readonly MilitaryDefinition _military;
        private readonly Action _saved;
        private readonly ScreenFrame _screen;

        private readonly MetalPanel _iconButton;
        private VisualElement _icon;
        private string _shownIcon;
        private readonly TextField _name;
        private readonly Label _fixedName;
        private readonly MetalPanel _typeButton;
        private readonly Label _typeLabel;
        private readonly Label _preview;
        private readonly MetalPanel[] _iconCells;
        private readonly PartRow[] _rows;

        private readonly Label _attack;
        private readonly Label _defense;
        private readonly Label _endurance;
        private readonly Label _speed;
        private readonly Label _speedUnit;
        private readonly Label _food;
        private readonly Label _fuel;
        private readonly Label _ammo;
        private readonly Label[] _equipment;
        private readonly MetalPanel _saveButton;
        private readonly Label _saveLabel;

        private readonly DropdownPanel _iconList;
        private readonly DropdownPanel _typeList;
        private readonly MetalPanel[] _typeItems;
        private readonly Label[] _typeItemLabels;

        private int _index;
        private UnitTemplate _draft;

        public TemplateEditorView(VisualElement frame, GameSession session, Action saved)
        {
            _session = session;
            _military = session.Military;
            _saved = saved;
            _screen = new ScreenFrame(frame, session, "", Close);

            VisualElement body = UiBuilder.VerticalScroll(_screen.Root, "gw-unit-scroll").contentContainer;

            VisualElement nameRow = UiBuilder.Passive(body, "gw-template-name-row");
            _iconButton = UiBuilder.MetalButton().WithClick(() => _iconList.Open(_iconButton));
            _iconButton.AddToClassList("gw-template-icon-button");
            nameRow.Add(_iconButton);
            UnitUiParts.AddArrow(session, _iconButton);

            _name = new TextField { maxLength = _military.MaxNameLength };
            _name.textEdition.placeholder = "Ad (ör. Zırhlı)";
            _name.textEdition.autoCorrection = false;
            _name.AddToClassList("gw-template-name");
            _name.RegisterValueChangedCallback(OnNameChanged);
            nameRow.Add(_name);
            _fixedName = UiBuilder.Text(nameRow, "", "gw-template-fixed-name", "gw-f-oswald-700");

            _typeButton = UiBuilder.MetalButton().WithClick(OpenTypes);
            _typeButton.AddToClassList("gw-template-type");
            nameRow.Add(_typeButton);
            _typeLabel = UiBuilder.Text(_typeButton, "", "gw-f-600");
            UnitUiParts.AddArrow(session, _typeButton);

            _preview = UiBuilder.Text(body, "", "gw-info-text", "gw-muted", "gw-template-preview");

            _rows = BuildRows(body);

            MetalPanel footer = new MetalPanel().WithGradient(UiBuilder.PanelTop, UiBuilder.PanelBottom);
            footer.AddToClassList("gw-builder-footer");
            _screen.Root.Add(footer);

            VisualElement scores = UiBuilder.Passive(footer, "gw-template-stats");
            _attack = UnitUiParts.AddStat(scores, "Saldırı");
            _defense = UnitUiParts.AddStat(scores, "Savunma");
            _endurance = UnitUiParts.AddStat(scores, "Dayanıklılık");
            _speed = UnitUiParts.AddSpeed(scores, out _speedUnit);

            VisualElement needs = UiBuilder.Passive(footer, "gw-template-stats");
            _food = UnitUiParts.AddStat(needs, "Günlük gıda", UnitUiParts.ResourceIcon(session, FoodKey));
            _fuel = UnitUiParts.AddStat(needs, "Yakıt · dururken / harekette", UnitUiParts.ResourceIcon(session, FuelKey), "gw-template-stat-wide");
            _ammo = UnitUiParts.AddStat(needs, "Mühimmat · savaşta", UnitUiParts.ResourceIcon(session, AmmoKey), "gw-template-stat-mid");
            _equipment = UnitUiParts.AddEquipment(session, footer, "Gereken ekipman");

            _saveButton = UiBuilder.GoldButton().WithClick(OnSave);
            _saveButton.AddToClassList("gw-template-save");
            footer.Add(_saveButton);
            _saveLabel = UiBuilder.Text(_saveButton, "", "gw-f-oswald-700");

            _iconList = new DropdownPanel(_screen.Root, "gw-template-type-list", "gw-template-icon-list");
            _iconCells = BuildIconCells(_iconList.Content);
            _typeList = new DropdownPanel(_screen.Root, "gw-template-type-list");
            _typeItems = new MetalPanel[session.UnitTypeViews.Length];
            _typeItemLabels = new Label[_typeItems.Length];
            for (int i = 0; i < _typeItems.Length; i++)
            {
                int type = i;
                _typeItems[i] = new MetalPanel().WithClick(() => OnType(type));
                _typeItems[i].AddToClassList("gw-template-type-item");
                _typeList.Content.Add(_typeItems[i]);
                _typeItemLabels[i] = UiBuilder.Text(_typeItems[i], session.UnitTypeViews[i].Name, "gw-f-600");
            }
        }

        public bool IsOpen
        {
            get { return _draft != null; }
        }

        public void Open(int index)
        {
            _index = index;
            _draft = index == NewTemplate ? _military.NewTemplate() : _session.Templates[index].Copy();
            _screen.Title.text = index == NewTemplate ? "YENİ ŞEMA" : _draft.IsGarrison ? "GARNİZON" : "ŞEMA";
            _screen.Subtitle.text = _draft.IsGarrison
                ? _session.PlayerCityCount + " şehirde kullanılır"
                : index == NewTemplate ? "Adını ve türünü seç" : _session.UnitCount(index) + " birlik kurdun · değişiklik yenilere işler";

            // Garnizonun adı ve türü değişmez, simgesi değişir.
            DisplayStyle named = _draft.IsGarrison ? DisplayStyle.None : DisplayStyle.Flex;
            _name.style.display = named;
            _typeButton.style.display = named;
            _preview.style.display = named;
            _fixedName.style.display = _draft.IsGarrison ? DisplayStyle.Flex : DisplayStyle.None;
            _fixedName.text = _draft.Name;
            _name.SetValueWithoutNotify(_draft.Name);

            CloseLists();
            Refresh();
            _screen.Root.BringToFront();
            _screen.SetVisible(true);
            Debug.Log("GeoWarUi template open index=" + index);
        }

        public void Close()
        {
            if (_draft == null)
            {
                return;
            }

            _draft = null;
            _name.Blur();
            _screen.SetVisible(false);
        }

        // Önce açık liste, sonra ekran kapanır. Kapatacak bir şey yoksa false döner.
        public bool GoBack()
        {
            if (!IsOpen)
            {
                return false;
            }

            if (_iconList.IsOpen || _typeList.IsOpen)
            {
                CloseLists();
            }
            else
            {
                Close();
            }

            return true;
        }

        private MetalPanel[] BuildIconCells(VisualElement parent)
        {
            VisualElement row = null;
            var cells = new MetalPanel[_session.Ui.UnitIcons.Count];
            for (int i = 0; i < cells.Length; i++)
            {
                if (i % IconsPerRow == 0)
                {
                    row = UiBuilder.Passive(parent, "gw-template-icons");
                }

                string key = _session.Ui.UnitIcons[i];
                MetalPanel cell = new MetalPanel().WithClick(() => OnIcon(key));
                cell.AddToClassList("gw-template-icon-cell");
                row.Add(cell);
                VisualElement icon = _session.Icons.CreateUnitIcon(key);
                icon.AddToClassList("gw-template-icon");
                cell.Add(icon);
                cells[i] = cell;
            }

            return cells;
        }

        // Düğmedeki simge yalnızca seçim değişince yeniden kurulur.
        private void ShowIcon(string key)
        {
            if (key == _shownIcon)
            {
                return;
            }

            _shownIcon = key;
            _icon?.RemoveFromHierarchy();
            _icon = _session.Icons.CreateUnitIcon(key);
            _icon.AddToClassList("gw-template-icon");
            _iconButton.Insert(0, _icon);
        }

        private PartRow[] BuildRows(VisualElement parent)
        {
            var rows = new PartRow[_military.Parts.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                int part = i;
                UnitPartViewData view = _session.UnitPartViews[i];
                VisualElement row = UiBuilder.Passive(parent, "gw-template-row");
                VisualElement icon = string.IsNullOrEmpty(view.Resource)
                    ? _session.Icons.CreatePopulationIcon()
                    : UnitUiParts.ResourceIcon(_session, view.Resource);
                icon.AddToClassList("gw-template-row-icon");
                row.Add(icon);

                VisualElement text = UiBuilder.Passive(row, "gw-template-row-text");
                UiBuilder.Text(text, view.Name, "gw-template-row-name", "gw-f-600");
                UiBuilder.Text(text, view.Note, "gw-template-row-note");

                rows[i] = new PartRow
                {
                    Minus = UnitUiParts.AddStepButton(row, UnitUiParts.MinusSign, () => OnStep(part, false)),
                    Count = UiBuilder.Text(row, "", "gw-template-count", "gw-f-700"),
                    Plus = UnitUiParts.AddStepButton(row, UnitUiParts.PlusSign, () => OnStep(part, true))
                };
            }

            return rows;
        }

        // Yalnızca taslak değişince çağrılır; her karede veya günde değil.
        private void Refresh()
        {
            _typeLabel.text = _session.UnitTypeViews[_draft.Type].Name;
            for (int i = 0; i < _typeItems.Length; i++)
            {
                bool selected = i == _draft.Type;
                Color fill = selected ? UnitUiParts.SelectedFill : UiBuilder.PanelBottom;
                _typeItems[i].WithGradient(fill, fill);
                _typeItemLabels[i].style.color = selected ? UiColors.Gold : UiColors.Text;
            }

            ShowIcon(_draft.Icon);
            for (int i = 0; i < _iconCells.Length; i++)
            {
                bool selected = _session.Ui.UnitIcons[i] == _draft.Icon;
                UnitUiParts.MarkSelected(_iconCells[i], selected, UiColors.Well, UiColors.Well);
            }

            for (int i = 0; i < _rows.Length; i++)
            {
                int count = _draft.Counts[i];
                _rows[i].Count.text = NumberFormat.Grouped(count);
                _rows[i].Minus.style.color = count > 0 ? UiColors.Text : UnitUiParts.Muted;
                _rows[i].Plus.style.color = count < _military.Parts[i].Max ? UiColors.Text : UnitUiParts.Muted;
            }

            UnitStats stats = _military.StatsOf(_draft.Counts);
            _attack.text = UnitUiParts.Score(stats.AttackMilli);
            _defense.text = UnitUiParts.Score(stats.DefenseMilli);
            _endurance.text = UnitUiParts.Score(stats.EnduranceMilli);
            _speed.text = _draft.IsGarrison ? "Sabit" : stats.SpeedKmPerDay.ToString();
            _speedUnit.style.display = _draft.IsGarrison ? DisplayStyle.None : DisplayStyle.Flex;
            _food.text = NumberFormat.Amount(stats.FoodMilli);
            _fuel.text = NumberFormat.Amount(stats.FuelIdleMilli) + " / " + NumberFormat.Amount(stats.FuelMovingMilli);
            _ammo.text = NumberFormat.Amount(stats.AmmoMilli);
            for (int i = 0; i < _equipment.Length; i++)
            {
                long count = _military.EquipmentOf(_draft.Counts, i);
                UnitUiParts.ShowEquipment(_equipment[i], NumberFormat.Grouped(count), count > 0);
            }

            RefreshName();
        }

        private void RefreshName()
        {
            _name.EnableInClassList(EmptyNameClass, string.IsNullOrEmpty(_draft.Name));
            bool hasName = UnitTemplateCommands.HasName(_draft);
            string unitName = hasName ? _session.UnitName(_draft) : "";
            _preview.text = hasName ? "Birliklerin adı: 1. " + unitName + ", 2. " + unitName + "…" : "Birliklerin adı buna göre oluşur.";

            bool canSave = UnitTemplateCommands.IsValid(_military, _draft);
            UiBuilder.ApplyGold(_saveButton, canSave);
            _saveLabel.style.color = canSave ? UiColors.DarkText : UnitUiParts.Muted;
            _saveLabel.text = !hasName ? "ÖNCE AD YAZ"
                : !UnitTemplateCommands.HasParts(_draft) ? "ASKER VEYA ARAÇ EKLE"
                : _index == NewTemplate ? "OLUŞTUR" : "KAYDET";
        }

        private void OnNameChanged(ChangeEvent<string> change)
        {
            if (_draft != null)
            {
                _draft.Name = change.newValue;
                RefreshName();
            }
        }

        private void OnStep(int part, bool isUp)
        {
            int next = UnitTemplateCommands.Stepped(_military, part, _draft.Counts[part], isUp);
            if (next != _draft.Counts[part])
            {
                _draft.Counts[part] = next;
                Refresh();
            }
        }

        private void OnIcon(string key)
        {
            _draft.Icon = key;
            CloseLists();
            Refresh();
        }

        private void OpenTypes()
        {
            _typeList.Content.style.width = _typeButton.worldBound.width;
            _typeList.Open(_typeButton);
        }

        private void CloseLists()
        {
            _iconList.Close();
            _typeList.Close();
        }

        private void OnType(int type)
        {
            _draft.Type = type;
            CloseLists();
            Refresh();
        }

        private void OnSave()
        {
            if (!_session.SaveTemplate(_index, _draft))
            {
                return;
            }

            Debug.Log("GeoWarUi template saved index=" + _index + " count=" + _session.Templates.Count);
            Close();
            _saved();
        }
    }
}
