using System;
using GeoWar.Map;
using UnityEngine;

namespace GeoWar.Game
{
    // Ülkelerin haritadaki renkleri, veri dosyasından okunur. İsyancı devletlerin hepsi tek renktir.
    public sealed class CountryColors
    {
        // Açık ve koyu yazının eşit okunduğu parlaklık; zemin bundan koyuysa yazı açık olur.
        private const float DarkLuminance = 0.19f;
        private const float RedWeight = 0.2126f;
        private const float GreenWeight = 0.7152f;
        private const float BlueWeight = 0.0722f;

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

        public bool IsDark(int country)
        {
            Color color = ((Color)Of(country)).linear;
            return color.r * RedWeight + color.g * GreenWeight + color.b * BlueWeight < DarkLuminance;
        }

        public Color32 Of(int country)
        {
            return IsRebel(country) ? Rebel : _countries[country];
        }
    }
}
