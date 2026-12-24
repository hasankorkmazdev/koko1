using System;
using System.Collections.Generic;

namespace GeoWar.Map
{
    // Harita biriminde, kenarları eksenlere paralel dikdörtgen.
    public readonly struct MapBox
    {
        public readonly float MinX;
        public readonly float MinY;
        public readonly float MaxX;
        public readonly float MaxY;

        public MapBox(float minX, float minY, float maxX, float maxY)
        {
            MinX = minX;
            MinY = minY;
            MaxX = maxX;
            MaxY = maxY;
        }
    }

    // Bir şehrin satırlara bölünmüş şekli. Verilen boydaki kutuya şehrin sınırları içinde boş yer arar.
    public sealed class CityShape
    {
        private const float Half = 0.5f;

        // Her satırda şehrin içinde kalan aralıklar: başı, sonu, başı, sonu...
        private readonly float[][] _rows;
        private readonly float _minY;
        private readonly float _step;

        // Her aramada yeniden kullanılır.
        private List<float> _open = new List<float>();
        private List<float> _next = new List<float>();

        public CityShape(float[][] rows, float minY, float step)
        {
            _rows = rows;
            _minY = minY;
            _step = step;
        }

        // Dolu yerlere değmeden sığan yerlerden istenen noktaya en yakın olanının ortasını verir.
        public bool TryFit(float width, float height, float nearX, float nearY, IReadOnlyList<MapBox> taken, out float x, out float y)
        {
            x = nearX;
            y = nearY;
            float best = float.MaxValue;
            int count = Math.Max(1, (int)Math.Ceiling(height / _step));
            for (int first = 0; first + count <= _rows.Length; first++)
            {
                float middle = _minY + (first + count * Half) * _step;
                float distanceY = (middle - nearY) * (middle - nearY);
                if (distanceY >= best || !Open(first, count, width))
                {
                    continue;
                }

                for (int i = 0; i < taken.Count; i++)
                {
                    if (taken[i].MinY < middle + height * Half && taken[i].MaxY > middle - height * Half)
                    {
                        Cut(taken[i].MinX, taken[i].MaxX, width);
                    }
                }

                for (int i = 0; i < _open.Count; i += 2)
                {
                    float center = Math.Max(_open[i] + width * Half, Math.Min(_open[i + 1] - width * Half, nearX));
                    float distance = (center - nearX) * (center - nearX) + distanceY;
                    if (distance < best)
                    {
                        best = distance;
                        x = center;
                        y = middle;
                    }
                }
            }

            return best < float.MaxValue;
        }

        // Art arda satırların hepsinde şehrin içinde kalan, yeterince geniş aralıklar.
        private bool Open(int first, int count, float width)
        {
            _next.Clear();
            for (int i = 0; i < _rows[first].Length; i += 2)
            {
                AddIfWide(_rows[first][i], _rows[first][i + 1], width);
            }

            Swap();
            for (int row = first + 1; row < first + count && _open.Count > 0; row++)
            {
                Intersect(_rows[row], width);
            }

            return _open.Count > 0;
        }

        private void Intersect(float[] row, float width)
        {
            _next.Clear();
            for (int i = 0; i < _open.Count; i += 2)
            {
                for (int j = 0; j < row.Length; j += 2)
                {
                    AddIfWide(Math.Max(_open[i], row[j]), Math.Min(_open[i + 1], row[j + 1]), width);
                }
            }

            Swap();
        }

        private void Cut(float from, float to, float width)
        {
            _next.Clear();
            for (int i = 0; i < _open.Count; i += 2)
            {
                if (to <= _open[i] || from >= _open[i + 1])
                {
                    AddIfWide(_open[i], _open[i + 1], width);
                    continue;
                }

                AddIfWide(_open[i], from, width);
                AddIfWide(to, _open[i + 1], width);
            }

            Swap();
        }

        private void AddIfWide(float from, float to, float width)
        {
            if (to - from >= width)
            {
                _next.Add(from);
                _next.Add(to);
            }
        }

        private void Swap()
        {
            List<float> open = _open;
            _open = _next;
            _next = open;
        }
    }
}
