using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Assets/Data/Resources/military.json dosyasının karşılığı: birlik parçaları ve hazır şemalar. Kurallar docs/MILITARY.md dosyasındadır.
    [Serializable]
    public sealed class MilitaryData
    {
        public List<string> UnitTypes;
        public int MaxNameLength;

        // Duran birlik, hareket halindeki yakıtın bu kadarını harcar.
        public int IdleFuelPermille;
        public List<UnitPartData> Parts;

        // Yeni şema ekranı bu değerlerle açılır.
        public UnitTemplateData NewTemplate;
        public List<UnitTemplateData> StartingTemplates;
    }

    // Şemaya konan bir asker veya araç. Skorlar ve günlük ihtiyaçlar tek parça içindir, binde birimle yazılır.
    [Serializable]
    public sealed class UnitPartData
    {
        public string Key;
        public int AttackMilli;
        public int DefenseMilli;
        public int EnduranceMilli;
        public int SpeedKmPerDay;
        public int FoodMilli;
        public int FuelMilli;
        public int AmmoMilli;
        public int Step;
        public int Max;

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
        public bool IsGarrison;
        public List<UnitPartAmount> Parts;
    }
}
