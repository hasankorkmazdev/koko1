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
        public const float ProvinceLineWidth = 0.7f;
        public const float CountryLineWidth = 1.6f;
        public const float WarBorderWidth = 5f;
        public const float CoastGlowWidth = 6f;
        public const float GridWidth = 1f;
        public const float SelectedLineWidth = 2.5f;

        // Arazi gölgesinin gücü: uzakta belirgin, yakında görsel bulanıklaştığı için hafif.
        private const float ReliefFarStrength = 0.7f;
        private const float ReliefNearStrength = 0.3f;
        private const float ReliefFadeStartZoom = 1.5f;

        public const float LakeShoreWidth = 1.2f;

        // Su kademeleri: 0 ana nehirler ve büyük göller. Sonrakiler bu zoomda belirmeye başlar.
        private const float WaterFadeZoom = 0.3f;

        // Rengin veya simgenin bilgi verdiği görünümlerde su soluklaşır.
        private const float FaintWaterOpacity = 0.35f;
        private static readonly float[] WaterStartZooms = { 0f, 0.9f, 1.6f };
        private static readonly float[] RiverWidths = { 1.8f, 1.3f, 0.9f };

        public static readonly Color32 Sea = new Color32(0x2B, 0x40, 0x45, 255);
        public static readonly Color32 Land = new Color32(0x4E, 0x4A, 0x38, 255);
        public static readonly Color32 CoastGlow = new Color32(0x3F, 0x5A, 0x5C, 255);
        public static readonly Color32 LakeShore = new Color32(0x1B, 0x2B, 0x30, 255);
        public static readonly Color32 River = new Color32(0x2F, 0x5F, 0x74, 255);
        public static readonly Color32 Grid = new Color32(255, 255, 255, 13);
        public static readonly Color32 CountryLine = new Color32(0x0A, 0x09, 0x06, 255);

        // Savaşılan ülkenin çevresi. Haritanın soluk renklerine uyan kiremit tonu; oyuncunun koyu kırmızısının yanında da ayırt edilir.
        public static readonly Color32 WarBorder = new Color32(0xD9, 0x8A, 0x6C, 255);
        public static readonly Color32 Selected = new Color32(0xCF, 0xAB, 0x52, 255);
        public static readonly Color32 SelectedLine = new Color32(0xF6, 0xEB, 0xC2, 255);

        // Sıralama görünümleri: en iyi, orta ve en kötü. Haritanın soluk tonlarına uyar.
        public static readonly Color32 RankBest = new Color32(0x4C, 0x86, 0x45, 255);
        public static readonly Color32 RankMiddle = new Color32(0xB0, 0x97, 0x3E, 255);
        public static readonly Color32 RankWorst = new Color32(0x9C, 0x36, 0x2C, 255);

        // Aynı ülkenin komşu illeri bu çarpanlarla ayrılır.
        private static readonly float[] Shades = { 1f, 0.94f };

        // Huzursuz şehir isyancı devletin siyahına bu kadar yaklaşır. Tam siyah, şehrin elden gittiğini gösterir.
        private const float UnrestMaxMix = 0.7f;

        private const float ProvinceLineShade = 0.6f;

        // Siyah şehirlerin arasında koyu çizgi görünmez.
        public static readonly Color32 RebelProvinceLine = new Color32(0x4A, 0x47, 0x42, 255);

        public static float RiverWidth(int tier)
        {
            return RiverWidths[tier];
        }

        public static float WaterOpacity(int tier, float zoom, bool isTerrainShown)
        {
            return Mathf.Clamp01((zoom - WaterStartZooms[tier]) / WaterFadeZoom) * (isTerrainShown ? 1f : FaintWaterOpacity);
        }

        public static float ReliefStrength(float zoom)
        {
            return Mathf.Lerp(ReliefFarStrength, ReliefNearStrength, Mathf.InverseLerp(ReliefFadeStartZoom, MapLayout.MaxZoom, zoom));
        }

        public static Color32 Fill(Color32 country, int tone)
        {
            return Shade(country, Shades[tone % Shades.Length]);
        }

        // Oyuncunun şehri huzursuzluk arttıkça isyancı devletin rengine doğru kararır.
        public static Color32 Unrest(Color32 fill, Color32 rebel, int unrest, int maxUnrest)
        {
            return Color32.Lerp(fill, rebel, UnrestMaxMix * unrest / maxUnrest);
        }

        // 0. sıra yeşil, son sıra kırmızı; aradakiler eşit adımlarla sarıdan geçer.
        public static Color32 Rank(int rank, int count)
        {
            float share = count > 1 ? (float)rank / (count - 1) : 0f;
            return share < 0.5f
                ? Color32.Lerp(RankBest, RankMiddle, share * 2f)
                : Color32.Lerp(RankMiddle, RankWorst, share * 2f - 1f);
        }

        public static Color32 ProvinceLine(Color32 country)
        {
            return Shade(country, ProvinceLineShade);
        }

        private static Color32 Shade(Color32 color, float shade)
        {
            return new Color32(Channel(color.r, shade), Channel(color.g, shade), Channel(color.b, shade), color.a);
        }

        private static byte Channel(byte value, float shade)
        {
            return (byte)Mathf.Min(Mathf.RoundToInt(value * shade), byte.MaxValue);
        }
    }
}
