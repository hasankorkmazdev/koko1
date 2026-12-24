using GeoWar.Simulation;
using UnityEngine;

namespace GeoWar.Game
{
    // Ekonomi görünümünde ülkelerin rengi: ekonomik index sırası, en yüksek yeşil, en düşük kırmızı.
    public sealed class EconomyMapColors
    {
        // Ülke sırasıyla; isyancı devletler de içindedir.
        public readonly Color32[] Colors;

        private readonly GameSession _session;
        private readonly long[] _values;
        private readonly int[] _ranks;

        public EconomyMapColors(GameSession session)
        {
            _session = session;
            int countries = session.World.CountryCount;
            Colors = new Color32[countries];
            _values = new long[countries];
            _ranks = new int[countries];
        }

        // Rengi değişen ülke varsa true döner.
        public bool Refresh()
        {
            int count = EconomicIndex.Rank(_session.Definition, _session.World, _values, _ranks);
            bool isChanged = false;
            for (int country = 0; country < Colors.Length; country++)
            {
                Color32 color = _ranks[country] == EconomicIndex.NoRank ? MapPalette.Land : MapPalette.Rank(_ranks[country], count);
                isChanged |= !color.Equals(Colors[country]);
                Colors[country] = color;
            }

            return isChanged;
        }
    }
}
