using UnityEngine;

namespace GeoWar.Game
{
    public enum CountryRelation : byte
    {
        Own,
        Ally,
        Peace,
        War
    }

    // Haritanın renkleri ve çizgi kalınlıkları. Değerler onaylanan ekran tasarımındandır.
    public static class MapPalette
    {
        public const float OwnLineWidth = 1f;
        public const float ForeignLineWidth = 0.7f;
        public const float CountryLineWidth = 1.6f;
        public const float WarBorderWidth = 5f;
        public const float CoastGlowWidth = 6f;
        public const float GridWidth = 1f;
        public const float SelectedLineWidth = 2.5f;

        public static readonly Color32 Sea = new Color32(0x2B, 0x40, 0x45, 255);
        public static readonly Color32 Land = new Color32(0x4E, 0x4A, 0x38, 255);
        public static readonly Color32 CoastGlow = new Color32(0x3F, 0x5A, 0x5C, 255);
        public static readonly Color32 Grid = new Color32(255, 255, 255, 13);
        public static readonly Color32 CountryLine = new Color32(0x0A, 0x09, 0x06, 255);

        // Savaşılan ülkenin çevresi. Haritanın soluk renklerine uyan kiremit tonu; oyuncunun koyu kırmızısının yanında da ayırt edilir.
        public static readonly Color32 WarBorder = new Color32(0xD9, 0x8A, 0x6C, 255);
        public static readonly Color32 Selected = new Color32(0xCF, 0xAB, 0x52, 255);
        public static readonly Color32 SelectedLine = new Color32(0xF6, 0xEB, 0xC2, 255);

        // Aynı ülkenin komşu illeri bu çarpanlarla ayrılır. Oyuncunun illeri dört, başka ülkelerin illeri iki tondur.
        private static readonly float[] OwnShades = { 1f, 0.94f, 1.06f, 0.89f };
        private static readonly float[] ForeignShades = { 1f, 0.94f };

        // Huzursuz şehir isyancı devletin siyahına bu kadar yaklaşır. Tam siyah, şehrin elden gittiğini gösterir.
        private const float UnrestMaxMix = 0.7f;

        private const float OwnLineShade = 0.25f;
        private const float ForeignLineShade = 0.6f;

        // Siyah şehirlerin arasında koyu çizgi görünmez.
        public static readonly Color32 RebelProvinceLine = new Color32(0x4A, 0x47, 0x42, 255);

        public static Color32 Fill(Color32 country, CountryRelation relation, int tone)
        {
            float[] shades = relation == CountryRelation.Own ? OwnShades : ForeignShades;
            return Shade(country, shades[tone % shades.Length]);
        }

        // Oyuncunun şehri huzursuzluk arttıkça isyancı devletin rengine doğru kararır.
        public static Color32 Unrest(Color32 fill, Color32 rebel, int unrest, int maxUnrest)
        {
            return Color32.Lerp(fill, rebel, UnrestMaxMix * unrest / maxUnrest);
        }

        public static Color32 ProvinceLine(Color32 country, CountryRelation relation)
        {
            return Shade(country, relation == CountryRelation.Own ? OwnLineShade : ForeignLineShade);
        }

        private static Color32 Shade(Color32 color, float shade)
        {
            return new Color32(Channel(color.r, shade), Channel(color.g, shade), Channel(color.b, shade), color.a);
        }

        private static byte Channel(byte value, float shade)
        {
            return (byte)Mathf.Min(Mathf.RoundToInt(value * shade), byte.MaxValue);
        }

        public static float ProvinceLineWidth(CountryRelation relation)
        {
            return relation == CountryRelation.Own ? OwnLineWidth : ForeignLineWidth;
        }
    }
}
