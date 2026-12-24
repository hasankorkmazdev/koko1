using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Assets/Data/Resources/military.json dosyasının karşılığı: birlik parçaları ve türleri. Kurallar docs/MILITARY.md dosyasındadır.
    [Serializable]
    public sealed class MilitaryData
    {
        public List<string> UnitTypes;
        public int MaxNameLength;

        // Duran birlik, hareket halindeki yakıtın bu kadarını harcar.
        public int IdleFuelPermille;

        // Yeni kurulan birliğin eğitim süresi ve bir seferde kurulabilecek en çok birlik.
        public int TrainingDays;
        public int MaxUnitsPerOrder;

        // Terhis edilen birliğin elindeki ekipmanın stoğa dönen kısmı.
        public int DisbandEquipmentPermille;
        public BattleData Battle;
        public List<UnitPartData> Parts;

        // Yeni şema ekranı bu değerlerle açılır.
        public UnitTemplateData NewTemplate;
    }

    // Şehir savaşının sayıları: docs/WAR.md 4.
    [Serializable]
    public sealed class BattleData
    {
        // Bir taraf her gün karşı tarafın skorunun bu kadarı dayanıklılık kaybeder.
        public int DailyDamagePermille;

        // Dayanıklılığı biten birliğin asker kaybı; yarısı gittiyse kaybı da yarısıdır.
        public int DefeatLossPermille;

        // Geri çekilen birliğin savaş boyunca toplam asker kaybı.
        public int RetreatLossPermille;

        // Yok olan ekipman ve mühimmat: dayanıklılığı biten ve geri çekilen birlikte bu kadar, yarısı gidende yarısı.
        public int EquipmentWearPermille;

        // Yenilenin ve geri çekilenin karşı tarafa bıraktığı ekipman ve mühimmat.
        public int DefeatCapturePermille;
        public int RetreatCapturePermille;

        // Birlik bu kadar günlük savaş mühimmatı taşıyor sayılır; mühimmat ülkenin stoğundadır.
        public int CarriedAmmoDays;

        // Kendi şehrinde duran birliğin her gün geri kazandığı dayanıklılık ve asker; garnizon da bu hızla dolar.
        public int RestPermillePerDay;
        public int PopulationLossPerMillionPerDay;
        public List<BattleBonusData> Bonuses;
    }

    // Savaşan tarafın skoruna eklenen oran. Koşulu BattleBonuses.cs dosyasındadır, anahtarla bulunur.
    [Serializable]
    public sealed class BattleBonusData
    {
        public string Key;
        public int AttackPermille;
        public int DefensePermille;
    }

    // Şemaya konan bir asker veya araç. Skorlar ve günlük ihtiyaçlar tek parça içindir, Milli olanlar binde birimle yazılır.
    [Serializable]
    public sealed class UnitPartData
    {
        public string Key;
        public int AttackMilli;
        public int DefenseMilli;
        public int EnduranceMilli;
        public int SpeedKmPerDay;

        // Parçanın yediği gıda, kaç sivilinkine denk olduğuyla yazılır.
        public int FoodCivilians;

        // Hareket halindeki günlük yakıt ve savaştaki günlük mühimmat.
        public int FuelMilli;
        public int AmmoMilli;

        public int Step;
        public int Max;

        // Birlik kurulurken şehrin nüfusundan düşen kişi.
        public int People;

        // Parçanın birlik kurulurken genel stoktan istediği ürünler; anahtarlar economy.json kaynaklarıdır.
        public List<UnitPartAmount> Equipment;
    }

    [Serializable]
    public sealed class UnitPartAmount
    {
        public string Key;
        public int Amount;
    }

    [Serializable]
    public sealed class UnitTemplateData
    {
        public string Name;
        public string Type;
        public string Icon;
        public string Color;
        public bool IsGarrison;
        public List<UnitPartAmount> Parts;
    }
}
