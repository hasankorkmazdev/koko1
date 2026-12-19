using System;
using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Oyuncunun ve başka ülkelerin şehir panellerinde ortak parçalar: ülkenin bayrağı, şehrin kısa bilgisi ve rezervleri.
    public sealed class CityInfoParts
    {
        private const float DepositIconStroke = 2f;

        // Bir şehirde en fazla bu kadar kaynak olur: docs/RESOURCES.md 2.
        private const int MaxCityDeposits = 3;
        private const string UnknownDeposit = "???";

        private readonly GameSession _session;
        private readonly List<int> _depositBuildings = new List<int>();

        private FlagElement _flag;
        private Label _brief;
        private VisualElement _deposits;
        private bool _showsUnknown;

        public CityInfoParts(GameSession session)
        {
            _session = session;
        }

        public void AddFlagButton(VisualElement parent, Action openCountry)
        {
            // Dokunma alanı görünen düğmeden büyük, gerçek bir kutudur; eksi boşlukları düzeni etkilemez.
            MetalPanel hitArea = new MetalPanel().WithGradient(UiColors.Clear, UiColors.Clear).WithClick(openCountry);
            hitArea.AddToClassList("gw-flag-hit");
            parent.Add(hitArea);

            MetalPanel button = UiBuilder.MetalButton();
            button.pickingMode = PickingMode.Ignore;
            button.AddToClassList("gw-flag-button");
            hitArea.Add(button);

            _flag = new FlagElement(null);
            _flag.AddToClassList("gw-flag-fill");
            button.Add(_flag);
        }

        public void AddBrief(VisualElement parent)
        {
            _brief = UiBuilder.Text(parent, "", "gw-doc", "gw-city-brief");
        }

        // Rezervler yan yana kutucuk veya alt alta satır olarak dizilir; görünüşü stil sınıfı belirler.
        // showsUnknown, bilinmeyen yerleri soru işaretiyle doldurur.
        public void AddDeposits(VisualElement parent, string className = "gw-chips", bool showsUnknown = false)
        {
            _deposits = UiBuilder.Passive(parent, className);
            _showsUnknown = showsUnknown;
        }

        // Şehir seçilince bir kez: bayrak ve rezervler gün içinde değişmez.
        public void Show(int city)
        {
            _flag.SetFlag(_session.CountryFlag(_session.ProvinceOwner[city]));
            BuildDeposits(city);
            Refresh(city);
        }

        // Nüfus değiştikçe kısa bilgi yenilenir.
        public void Refresh(int city)
        {
            WorldState world = _session.World;
            int country = _session.ProvinceOwner[city];
            _brief.text = CityBrief.Text(
                _session.CountryTitle(country),
                CountryReport.CityCount(world, country),
                _session.IsCapital(city),
                world.Population[city],
                world.CityCoastal[city]);
        }

        private void BuildDeposits(int city)
        {
            _deposits.Clear();
            EconomyDefinition definition = _session.Definition;
            CountryReport.CollectDeposits(definition, _session.World, city, _depositBuildings);
            foreach (int building in _depositBuildings)
            {
                ResourceViewData resource = _session.ResourceViews[CountryReport.DepositResource(definition, building)];
                VisualElement chip = UiBuilder.Passive(_deposits, "gw-chip");
                VisualElement icon = _session.Icons.CreateResourceIcon(resource, DepositIconStroke);
                icon.AddToClassList("gw-chip-icon");
                chip.Add(icon);
                string name = _session.BuildingViews[building].Deposit;
                int density = FacilityCommands.DepositPermille(_session.World, city, building);
                UiBuilder.Text(chip, density == EconomyDefinition.Permille ? name : name + " ×" + NumberFormat.Milli(density), "gw-f-600");
            }

            for (int i = _depositBuildings.Count; _showsUnknown && i < MaxCityDeposits; i++)
            {
                VisualElement chip = UiBuilder.Passive(_deposits, "gw-chip");
                UiBuilder.Text(chip, UnknownDeposit, "gw-f-600", "gw-muted");
            }
        }
    }
}
