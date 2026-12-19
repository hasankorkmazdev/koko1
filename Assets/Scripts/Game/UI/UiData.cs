using System;
using System.Collections.Generic;

namespace GeoWar.Game
{
    // Assets/Data/Resources/ui.json dosyasının karşılığı: ikonlar, kaynak adları, ülkeler ve başlangıç görünümü.
    [Serializable]
    public sealed class UiData
    {
        public string PlayerCountry;
        public int StartYear;
        public int StartMonth;
        public int StartDay;
        public List<string> Months;
        public string TreasuryIcon;
        public string MoneyIcon;
        public string PopulationIcon;
        public string SatisfactionHighIcon;
        public string SatisfactionLowIcon;
        public string SurveyIcon;
        public string ScaleStandIcon;
        public string ScaleBeamIcon;
        public string ScalePanIcon;
        public string BuildingIconFolder;
        public List<IconData> Icons;
        public List<ResourceGroupData> ResourceGroups;
        public List<TabViewData> Tabs;
        public List<string> BuildMaterials;
        public List<int> MarketAmounts;
        public int MarketWarningDays;

        // Üst bardaki kutu, kaynağı bu kadar gün içinde bitecekse kırmızı çerçeveyle yanıp söner.
        public int BarWarningDays;
        public List<TransportViewData> Transports;
        public List<BuildingViewData> Buildings;
        public List<ResourceViewData> Resources;
        public List<string> StartBar;
        public List<CountryViewData> Countries;

        // Sınır anlaşmazlığı olan ülke çiftleri oyuna savaşta başlar.
        public List<CountryPairData> StartingWars;
        public List<SeaLabelData> SeaLabels;
        public List<FlagData> Flags;

        // İsyancı devletin adı ana ülkenin adıyla kurulur; bayrağı tektir.
        public string RebelStateTitle;
        public string RebelFlag;
        public string RebelMapColor;
    }

    [Serializable]
    public sealed class IconData
    {
        public string Key;
        public string Path;
    }

    [Serializable]
    public sealed class ResourceGroupData
    {
        public string Name;
        public string IconFolder;
        public List<string> Keys;
    }

    [Serializable]
    public sealed class TransportViewData
    {
        public string Key;
        public string Name;
    }

    [Serializable]
    public sealed class TabViewData
    {
        public string Key;
        public string Label;
        public string Note;
    }

    // Tesis türünün görünümü. Üretir yazısı boşsa reçetelerden çıkarılır.
    // ProducesIcon, ürünü kaynak olmayan tesisin (enerji, sevkiyat) yazısının önünde durur; ProducesFrom ondan önce, okla ayrılarak yazılır.
    [Serializable]
    public sealed class BuildingViewData
    {
        public string Key;
        public string Name;
        public string Icon;
        public string Deposit;
        public string ProducesFrom;
        public string Produces;
        public string ProducesIcon;
        public string Note;
    }

    [Serializable]
    public sealed class ResourceViewData
    {
        public string Key;
        public string Name;
        public string Icon;
        public string Tint;
        public int LowWarning;
    }

    [Serializable]
    public sealed class CountryViewData
    {
        public string Key;
        public string Name;
        public string Title;
        public float Lon;
        public float Lat;
        public string Relation;

        // Ülkenin haritadaki rengi, bayrağının soluk tonudur. Komşu iki ülke aynı rengi almaz; testler denetler.
        public string MapColor;
        public string Capital;
        public int Score;
    }

    [Serializable]
    public sealed class CountryPairData
    {
        public string A;
        public string B;
    }

    [Serializable]
    public sealed class SeaLabelData
    {
        public string Name;
        public float Lon;
        public float Lat;
        public int FontSize;
        public float LetterSpacing;
    }

    [Serializable]
    public sealed class FlagData
    {
        public string Key;
        public float Width;
        public float Height;
        public List<FlagLayerData> Layers;
    }

    [Serializable]
    public sealed class FlagLayerData
    {
        public string Path;
        public string Fill;
    }
}
