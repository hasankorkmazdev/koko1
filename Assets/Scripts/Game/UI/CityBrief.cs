namespace GeoWar.Game
{
    // Şehir panelindeki kısa bilgi: ülke içindeki yeri, nüfusu ve kıyısı.
    public static class CityBrief
    {
        public static string Text(string countryTitle, int countryCityCount, bool isCapital, long population, bool isCoastal)
        {
            string place = NumberFormat.Genitive(countryTitle) + (isCapital ? " başkenti" : " " + countryCityCount + " şehrinden biri");
            string coast = isCoastal ? "denize kıyısı var" : "denize kıyısı yok";
            return place + ". Nüfusu " + NumberFormat.Compact(population) + ", " + coast + ".";
        }
    }
}
