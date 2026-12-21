namespace GeoWar.Simulation
{
    // Birlik şeması: ad, tür, simge ve parça sayıları. Parça sayılarının sırası MilitaryDefinition.Parts ile aynıdır.
    public sealed class UnitTemplate
    {
        public string Name;
        public int Type;
        public string Icon;

        // Simgenin rengi, ui.json UnitColors listesinden (#RRGGBB).
        public string Color;

        // Ülkenin tek garnizon şeması; adı ve türü değişmez.
        public bool IsGarrison;
        public int[] Counts;

        // Bu şemadan en son kurulan birliğin numarası; yeni birlik bir sonrakini alır.
        public int LastNumber;

        public UnitTemplate Copy()
        {
            return new UnitTemplate { Name = Name, Type = Type, Icon = Icon, Color = Color, IsGarrison = IsGarrison, Counts = (int[])Counts.Clone(), LastNumber = LastNumber };
        }
    }

    // Bir şemanın toplam skorları ve günlük ihtiyaçları.
    public struct UnitStats
    {
        public long AttackMilli;
        public long DefenseMilli;
        public long EnduranceMilli;
        public int SpeedKmPerDay;
        public long FoodMilli;
        public long FuelMovingMilli;
        public long FuelIdleMilli;
        public long AmmoMilli;
    }
}
