using System;
using GeoWar.Map;
using UnityEngine;

namespace GeoWar.Game
{
    // Ülkelerin haritadaki renkleri, veri dosyasından okunur. İsyancı devletlerin hepsi tek renktir.
    public sealed class CountryColors
    {
        public readonly Color32 Rebel;

        private readonly Color32[] _countries;

        public CountryColors(MapData map, UiData ui)
        {
            Rebel = UiColors.Hex(ui.RebelMapColor);
            _countries = new Color32[map.Countries.Length];
            foreach (CountryViewData country in ui.Countries)
            {
                int index = Array.IndexOf(map.Countries, country.Key);
                if (index >= 0)
                {
                    _countries[index] = UiColors.Hex(country.MapColor);
                }
            }
        }

        public bool IsRebel(int country)
        {
            return country >= _countries.Length;
        }

        public Color32 Of(int country)
        {
            return IsRebel(country) ? Rebel : _countries[country];
        }
    }
}
