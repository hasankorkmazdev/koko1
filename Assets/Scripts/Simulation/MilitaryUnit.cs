namespace GeoWar.Simulation
{
    // Kurulmuş birlik. Kurallar docs/MILITARY.md 4, 6 ve 7 ile docs/WAR.md 4'tedir.
    public sealed class MilitaryUnit
    {
        // Kurulduğu günkü şema. Şema sonradan değişince yenisi yazılır, birlik bu haliyle kalır; yalnızca simgesi ve rengi yenilenir.
        public UnitTemplate Template;
        public int TemplateIndex;
        public int Number;

        // Bulunduğu şehir; yürüyorsa en son geçtiği, başka şehre saldırıyorsa geldiği şehir.
        public int City;

        // Yürümüyorsa null.
        public UnitMarch March;

        // Savaşmıyorsa null.
        public CityBattle Battle;

        // Kalan asker; savaşta azalır.
        public long People;

        // Kalan dayanıklılık, milyonda: savaşta azalır, dinlenince dolar.
        public int EndurancePerMillion;

        // Eğitimin bitmesine kalan gün; 0 ise birlik hazırdır.
        public int TrainingDays;

        // Elindeki ekipman, tam adet. Sıra MilitaryDefinition.EquipmentKeys ile aynıdır.
        public int[] Equipment;
    }
}
