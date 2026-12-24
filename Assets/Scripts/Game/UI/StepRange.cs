using System;

namespace GeoWar.Game
{
    // Kaydırma çubuğunun aralığı: değerler Min'den Max'a Step aralıklarla gider.
    [Serializable]
    public sealed class StepRange
    {
        public int Min;
        public int Max;
        public int Step;

        // Çubuktaki yer (0-1) en yakın adıma oturur.
        public int ValueAt(float fraction)
        {
            float clamped = Math.Max(0f, Math.Min(1f, fraction));
            int steps = (int)Math.Round(clamped * (Max - Min) / Step, MidpointRounding.AwayFromZero);
            return Math.Min(Max, Min + steps * Step);
        }

        public float FractionOf(int value)
        {
            return (float)(value - Min) / (Max - Min);
        }
    }
}
