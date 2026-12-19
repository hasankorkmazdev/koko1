namespace GeoWar.Simulation
{
    // Kurulmuş birlik. Kurallar docs/MILITARY.md 4, 6 ve 8'dedir.
    public sealed class MilitaryUnit
    {
        // Kurulduğu günkü şema. Şema sonradan değişince yenisi yazılır, birlik bu haliyle kalır.
        public UnitTemplate Template;
        public int TemplateIndex;
        public int Number;

        // Bulunduğu şehir; yürüyorsa en son geçtiği şehir.
        public int City;

        // Yürümüyorsa null.
        public UnitMarch March;

        // Eğitimin bitmesine kalan gün; 0 ise birlik hazırdır.
        public int TrainingDays;

        // Elindeki ekipman, tam adet. Sıra MilitaryDefinition.EquipmentKeys ile aynıdır.
        public int[] Equipment;
    }
}
