namespace GeoWar.Tools
{
    // Denizin paylaşım kuralı: docs/MECHANICS.md 23. Anakara ile ada karşı karşıyaysa aradaki deniz 75'e 25 bölünür, iki taraf aynı türdense tam ortadan.
    public static class SeaShare
    {
        public const double MainlandShare = 75;
        public const double IslandShare = 25;

        // 200 deniz mili.
        public const double MaxDistanceKm = 370.4;

        public enum Side
        {
            None,
            Mainland,
            Island
        }

        // En yakın anakara ve en yakın adanın uzaklığına göre denizin kime düştüğü. 200 milden uzaktaki kıyı hak iddia edemez.
        public static Side Of(double mainlandKm, double islandKm)
        {
            bool isMainlandNear = mainlandKm <= MaxDistanceKm;
            bool isIslandNear = islandKm <= MaxDistanceKm;
            if (isMainlandNear && isIslandNear)
            {
                return mainlandKm / MainlandShare <= islandKm / IslandShare ? Side.Mainland : Side.Island;
            }

            return isMainlandNear ? Side.Mainland : isIslandNear ? Side.Island : Side.None;
        }
    }
}
