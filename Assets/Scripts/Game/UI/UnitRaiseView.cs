using System;
using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Birlik kurma ekranı: docs/MILITARY.md 6. Oyuncu şemayı, şehri ve kaç birlik kurulacağını seçer.
    public sealed class UnitRaiseView
    {
        private readonly GameSession _session;
        private readonly MilitaryDefinition _military;
        private readonly Action _raised;
        private readonly ScreenFrame _screen;

        private readonly Label _cityNote;
        private readonly MetalPanel _cityButton;
        private readonly Label _cityName;
        private readonly DropdownPanel _cityDropdown;
        private readonly ScrollView _cityList;
        private readonly Label _minus;
        private readonly Label _countLabel;
        private readonly Label _plus;

        private readonly VisualElement _templatePage;
        private readonly List<VisualElement> _cards = new List<VisualElement>();
        private readonly List<int> _cardTemplates = new List<int>();

        private readonly Label _attack;
        private readonly Label _defense;
        private readonly Label _endurance;
        private readonly Label _speed;
        private readonly Label[] _equipment;
        private readonly MetalPanel _raiseButton;
        private readonly Label _raiseLabel;

        // Seçimler ekran kapanınca da durur: aynı birlikten yenisi kolayca kurulur.
        private int _template = -1;
        private int _city = WorldState.NoCity;
        private int _count = 1;

        public bool IsOpen { get; private set; }

        public UnitRaiseView(VisualElement frame, GameSession session, Action raised)
        {
            _session = session;
            _military = session.Military;
            _raised = raised;
            _screen = new ScreenFrame(frame, session, "BİRLİK KUR", Close);
            _screen.Subtitle.text = "Şemayı, şehri ve sayıyı seç";

            VisualElement choices = UiBuilder.Passive(_screen.Root, "gw-raise-choices");
            VisualElement cityRow = AddRow(choices, "Şehir", out _cityNote);
            _cityButton = UiBuilder.MetalButton().WithClick(OpenCities);
            _cityButton.AddToClassList("gw-raise-city");
            cityRow.Add(_cityButton);
            _cityName = UiBuilder.Text(_cityButton, "", "gw-raise-city-name", "gw-f-600");
            UnitUiParts.AddArrow(session, _cityButton);

            VisualElement countRow = AddRow(choices, "Birlik sayısı", out Label countNote);
            countNote.text = "Hepsi aynı şemadan kurulur";
            _minus = UnitUiParts.AddStepButton(countRow, UnitUiParts.MinusSign, () => SetCount(_count - 1));
            _countLabel = UiBuilder.Text(countRow, "", "gw-template-count", "gw-f-700");
            _plus = UnitUiParts.AddStepButton(countRow, UnitUiParts.PlusSign, () => SetCount(_count + 1));

            _templatePage = UiBuilder.VerticalScroll(_screen.Root, "gw-unit-scroll").contentContainer;

            MetalPanel footer = new MetalPanel().WithGradient(UiBuilder.PanelTop, UiBuilder.PanelBottom);
            footer.AddToClassList("gw-builder-footer");
            _screen.Root.Add(footer);
            UiBuilder.Text(footer, "Eksiksiz bir birliğin gücü", "gw-template-caption");
            VisualElement scores = UiBuilder.Passive(footer, "gw-template-stats");
            _attack = UnitUiParts.AddStat(scores, "Saldırı");
            _defense = UnitUiParts.AddStat(scores, "Savunma");
            _endurance = UnitUiParts.AddStat(scores, "Dayanıklılık");
            _speed = UnitUiParts.AddSpeed(scores, out _);
            _equipment = UnitUiParts.AddEquipment(session, footer, "Ekipman · stokta / gereken");
            UiBuilder.Text(footer, "Eksik ekipman birliği durdurmaz, stok geldikçe tamamlanır.", "gw-info-text", "gw-muted", "gw-raise-note");

            _raiseButton = UiBuilder.GoldButton().WithClick(OnRaise);
            _raiseButton.AddToClassList("gw-template-save");
            footer.Add(_raiseButton);
            _raiseLabel = UiBuilder.Text(_raiseButton, "", "gw-f-oswald-700");

            _cityDropdown = new DropdownPanel(_screen.Root, "gw-template-type-list", "gw-raise-city-list");
            _cityList = UiBuilder.VerticalScroll(_cityDropdown.Content, "gw-raise-city-scroll");
        }

        public void Open()
        {
            IsOpen = true;
            RebuildTemplates();
            KeepCityValid();
            _cityDropdown.Close();
            Refresh();
            _screen.Root.BringToFront();
            _screen.SetVisible(true);
            Debug.Log("GeoWarUi raise open templates=" + _cards.Count);
        }

        public void Close()
        {
            IsOpen = false;
            _screen.SetVisible(false);
        }

        // Önce şehir listesi, sonra ekran kapanır. Kapatacak bir şey yoksa false döner.
        public bool GoBack()
        {
            if (!IsOpen)
            {
                return false;
            }

            if (_cityDropdown.IsOpen)
            {
                _cityDropdown.Close();
            }
            else
            {
                Close();
            }

            return true;
        }

        // Gün bitince çağrılır: stok ve nüfus değişir, şehir elden çıkabilir.
        public void RefreshDay()
        {
            if (IsOpen)
            {
                KeepCityValid();
                Refresh();
            }
        }

        private static VisualElement AddRow(VisualElement parent, string name, out Label note)
        {
            VisualElement row = UiBuilder.Passive(parent, "gw-template-row");
            VisualElement text = UiBuilder.Passive(row, "gw-template-row-text");
            UiBuilder.Text(text, name, "gw-template-row-name", "gw-f-600");
            note = UiBuilder.Text(text, "", "gw-template-row-note");
            return row;
        }

        private void RebuildTemplates()
        {
            _templatePage.Clear();
            _cards.Clear();
            _cardTemplates.Clear();
            for (int i = 0; i < _session.Templates.Count; i++)
            {
                UnitTemplate template = _session.Templates[i];
                if (template.IsGarrison)
                {
                    continue;
                }

                int index = i;
                _cards.Add(UnitUiParts.TemplateCard(_session, template, NumberFormat.Grouped(_military.PeopleOf(template.Counts)) + " asker", () => OnTemplate(index)));
                _cardTemplates.Add(i);
            }

            if (!_cardTemplates.Contains(_template) && _cardTemplates.Count > 0)
            {
                _template = _cardTemplates[0];
            }

            UnitUiParts.LayCards(_templatePage, _cards);
        }

        private void KeepCityValid()
        {
            if (_city == WorldState.NoCity || !_session.IsOwnProvince(_city))
            {
                _city = _session.World.CountryCapital[_session.Player];
            }
        }

        private void Refresh()
        {
            if (_cardTemplates.Count == 0)
            {
                return;
            }

            for (int i = 0; i < _cards.Count; i++)
            {
                UnitUiParts.MarkSelected((MetalPanel)_cards[i], _cardTemplates[i] == _template, UnitUiParts.CardTop, UiColors.Well);
            }

            UnitTemplate template = _session.Templates[_template];
            UnitStats stats = _military.StatsOf(template.Counts);
            _attack.text = UnitUiParts.Score(stats.AttackMilli);
            _defense.text = UnitUiParts.Score(stats.DefenseMilli);
            _endurance.text = UnitUiParts.Score(stats.EnduranceMilli);
            _speed.text = stats.SpeedKmPerDay.ToString();
            for (int i = 0; i < _equipment.Length; i++)
            {
                long need = _military.EquipmentOf(template.Counts, i) * _count;
                long have = _session.PlayerStock(_military.EquipmentResources[i]);
                UnitUiParts.ShowEquipment(_equipment[i], NumberFormat.Compact(have) + " / " + NumberFormat.Compact(need), need > 0);
                _equipment[i].style.color = have < need ? UiColors.Warn : UiColors.Text;
            }

            UnitBlock block = _session.CheckRaise(_template, _city, _count);
            bool hasCity = _city != WorldState.NoCity;
            _cityName.text = hasCity ? _session.Map.ProvinceNames[_city] : "Şehir yok";
            _cityNote.text = hasCity
                ? NumberFormat.Grouped(_military.PeopleOf(template.Counts) * _count) + " asker · nüfus " + NumberFormat.Compact(_session.World.Population[_city])
                : "";
            _cityNote.style.color = block == UnitBlock.NoPeople ? UiColors.Warn : UnitUiParts.Muted;

            _countLabel.text = _count.ToString();
            _minus.style.color = _count > 1 ? UiColors.Text : UnitUiParts.Muted;
            _plus.style.color = _count < _military.MaxUnitsPerOrder ? UiColors.Text : UnitUiParts.Muted;

            bool canRaise = block == UnitBlock.None;
            UiBuilder.ApplyGold(_raiseButton, canRaise);
            _raiseLabel.style.color = canRaise ? UiColors.DarkText : UnitUiParts.Muted;
            _raiseLabel.text = RaiseLabel(block);
        }

        private string RaiseLabel(UnitBlock block)
        {
            switch (block)
            {
                case UnitBlock.None: return (_count == 1 ? "KUR" : _count + " BİRLİK KUR") + " · " + OrderCosts.TrainingDays(_military, _session.World, _city) + " GÜN EĞİTİM";
                case UnitBlock.NoPeople: return "ŞEHRİN NÜFUSU YETMİYOR";
                case UnitBlock.CityInRebellion: return "ŞEHİR İSYANDA";
                case UnitBlock.NotOwnCity: return "ŞEHİR SEÇ";
                default: return "ŞEMA SEÇ";
            }
        }

        private void OnTemplate(int index)
        {
            _template = index;
            Refresh();
        }

        private void SetCount(int count)
        {
            _count = Math.Max(1, Math.Min(_military.MaxUnitsPerOrder, count));
            Refresh();
        }

        // Liste her açılışta kurulur: şehirler ve nüfusları değişmiş olabilir. En kalabalık şehir üsttedir.
        private void OpenCities()
        {
            _cityList.contentContainer.Clear();
            foreach (int city in _session.PlayerCitiesByPopulation())
            {
                int picked = city;
                bool selected = city == _city;
                Color fill = selected ? UnitUiParts.SelectedFill : UiBuilder.PanelBottom;
                MetalPanel item = new MetalPanel().WithGradient(fill, fill).WithClick(() => OnCity(picked));
                item.AddToClassList("gw-template-type-item");
                item.AddToClassList("gw-raise-city-item");
                _cityList.contentContainer.Add(item);
                Label name = UiBuilder.Text(item, _session.Map.ProvinceNames[city], "gw-f-600");
                name.style.color = selected ? UiColors.Gold : UiColors.Text;
                UiBuilder.Text(item, NumberFormat.Compact(_session.World.Population[city]), "gw-raise-city-people");
            }

            _cityList.scrollOffset = Vector2.zero;
            _cityDropdown.Content.style.width = _cityButton.worldBound.width;
            _cityDropdown.Open(_cityButton);
        }

        private void OnCity(int city)
        {
            _city = city;
            _cityDropdown.Close();
            Refresh();
        }

        private void OnRaise()
        {
            if (!_session.RaiseUnits(_template, _city, _count))
            {
                return;
            }

            Debug.Log("GeoWarUi raise done count=" + _count + " units=" + _session.Units.Count);
            _count = 1;
            Close();
            _raised();
        }
    }
}
