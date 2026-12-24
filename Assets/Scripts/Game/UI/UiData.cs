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
        public string ResearchIcon;
        public string ConstructionStatusIcon;
        public string ResearchStatusIcon;
        public string DemolishStatusIcon;
        public string SelectAllIcon;
        public string DisbandIcon;
        public string CapitalIcon;
        public string AlarmIcon;
        public string RebellionIcon;
        public string DemolishIcon;
        public string ScaleStandIcon;
        public string ScaleBeamIcon;
        public string ScalePanIcon;
        public string BuildingIconFolder;

        // Birlik şemasında seçilen tek renk simgeler; stok ürünlerinin boyalı görsellerinden ayrıdır.
        public string UnitIconFolder;
        public List<string> UnitIcons;

        // Birlik simgesinin seçilebilir renkleri; ilki varsayılandır.
        public List<string> UnitColors;
        public List<UnitBranchViewData> UnitBranches;
        public List<UnitTypeViewData> UnitTypes;
        public List<UnitPartViewData> UnitParts;
        public List<IconData> Icons;
        public List<ResourceGroupData> ResourceGroups;
        public List<TabViewData> Tabs;
        public List<string> BuildMaterials;

        // Alım satım miktarı: stoğun veya alınabilecek en çok miktarın bindesi; pencere başlangıç değeriyle açılır.
        public StepRange MarketAmount;
        public int MarketAmountStartPermille;

        // Satış fiyatı aralığı: piyasa fiyatının bindesi.
        public StepRange MarketPrice;
        public int MarketWarningDays;

        // Üst bardaki kutu, kaynağı bu kadar gün içinde bitecekse kırmızı çerçeveyle yanıp söner.
        public int BarWarningDays;

        // Olay akışında saklanan ve kaydırmadan görünen satır sayısı.
        public int EventLogLimit;
        public int EventLogVisible;

        // Bir olay satırının ekranda en çok kaldığı süre (gerçek saniye).
        public int EventLogSeconds;
        public List<TransportViewData> Transports;
        public List<MapViewData> MapViews;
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

        // Stok ekranında Kaynak yerine Savunma sekmesinde durur.
        public bool IsMilitary;
        public string IconFolder;
        public List<string> Keys;
    }

    [Serializable]
    public sealed class TransportViewData
    {
        public string Key;
        public string Name;
    }

    // Haritanın sağ altındaki görünüm düğmesi.
    [Serializable]
    public sealed class MapViewData
    {
        public string Key;
        public string Icon;
    }

    [Serializable]
    public sealed class TabViewData
    {
        public string Label;
        public List<BuildGroupViewData> Groups;
    }

    // Tesis Kur sekmesindeki alt başlık. Anahtar, economy.json dosyasında tesisin Tab değeridir; sekmede tek grup varsa başlığı boştur.
    // Not, seçilen tesisin altında; ipucu başlığın sağında yazar.
    [Serializable]
    public sealed class BuildGroupViewData
    {
        public string Key;
        public string Label;
        public string Hint;
        public string Note;
    }

    // Tesis türünün görünümü. Produces yalnızca reçetesi olmayan tesiste yazılır; diğerlerinde üretim satırı reçeteden kurulur.
    // ProducesIcon, ürünü kaynak olmayan tesisin (enerji, sevkiyat) üretim satırındaki simgesidir.
    [Serializable]
    public sealed class BuildingViewData
    {
        public string Key;
        public string Name;
        public string Icon;
        public string Deposit;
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

    // Birlik türü: listede adı, birlik adında iyelik hali yazar (ör. "1. Zırhlı Tugayı").
    // Birlikler ekranındaki kara, hava ve deniz sekmesi. IsReady değilse sekme yalnızca notunu gösterir.
    [Serializable]
    public sealed class UnitBranchViewData
    {
        public string Key;
        public string Name;
        public bool IsReady;
        public string Note;
    }

    [Serializable]
    public sealed class UnitTypeViewData
    {
        public string Key;
        public string Name;
        public string Possessive;
    }

    // Şemadaki asker veya araç satırı. Simgesi boş olan, nüfus görseliyle çizilir.
    [Serializable]
    public sealed class UnitPartViewData
    {
        public string Key;
        public string Name;
        public string Note;
        public string Resource;
    }

    [Serializable]
    public sealed class CountryViewData
    {
        public string Key;
        public string Name;
        public string Title;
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
