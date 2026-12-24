using System;
using System.Collections.Generic;

namespace GeoWar.Map
{
    // Adın yazılacağı yer, harita biriminde: ortası, yazı yönündeki boşluğu, yüksekliği ve eğimi.
    // Eğim derecedir: artı değerde yazı sağa doğru yükselir, eksi değerde alçalır.
    public readonly struct LabelSpan
    {
        public readonly float X;
        public readonly float Y;
        public readonly float Width;
        public readonly float Height;
        public readonly float Angle;

        // Yerlerin karşılaştırıldığı ölçü; uzunluk birimindedir.
        public readonly float Size;

        public LabelSpan(float x, float y, float width, float height, float angle, float size)
        {
            Size = size;
            X = x;
            Y = y;
            Width = width;
            Height = height;
            Angle = angle;
        }
    }

    // İlin veya ülkenin içinde, yazının sığdığı en geniş aralığı bulur.
    // Şekil yazı yönünde satırlara bölünür; yazının yüksekliği kadar satırda kesintisiz kalan en geniş aralık seçilir.
    public sealed class LabelSpanFinder
    {
        private const int Rows = 48;
        private const float RowMiddle = 0.5f;

        // Komşu illerin ortak sınırındaki yuvarlama farkı ülkeyi ikiye bölmesin; deniz bundan geniştir.
        private const float SeamGap = 0.5f;

        // Eğim önce kaba adımla aranır, sonra en iyisinin iki yanına ince adımla bakılır.
        private const float CoarseStep = 10f;
        private const float FineStep = 5f;

        // Şehirde yazının en büyük sığdığı yer aranır. Ülkede uzunluk ağır basar: ad kalın ama kısa yere değil, ülkenin boyunca yazılır.
        private const float CityLengthWeight = 0f;
        private const float CountryLengthWeight = 1f;

        private readonly struct Range
        {
            public readonly float From;
            public readonly float To;

            public Range(float from, float to)
            {
                From = from;
                To = to;
            }
        }

        private readonly MapData _map;

        // Her aramada yeniden kullanılır.
        private readonly List<Range>[] _rows = new List<Range>[Rows];
        private readonly List<float>[] _crossings = new List<float>[Rows];

        // Ülkenin çevresindeki kıyı kenarları (MapData.CoastLines içindeki yerleri) ve satırları kestikleri noktalar.
        private readonly List<int> _coast = new List<int>();
        private readonly List<float>[] _coastCrossings = new List<float>[Rows];
        private IReadOnlyList<int> _provinces;
        private List<Range> _open = new List<Range>();
        private List<Range> _next = new List<Range>();

        // Haritanın yazı yönüne çevrilmesi ve satırların yeri.
        private float _cos;
        private float _sin;
        private float _minY;
        private float _step;

        public LabelSpanFinder(MapData map)
        {
            _map = map;
            for (int row = 0; row < Rows; row++)
            {
                _rows[row] = new List<Range>();
                _crossings[row] = new List<float>();
                _coastCrossings[row] = new List<float>();
            }
        }

        // Yatay ve karada kalan yer.
        // heightRatio: yazının yüksekliğinin genişliğine oranı. Küçüldükçe basık ama daha geniş yerler seçilir.
        public LabelSpan Find(IReadOnlyList<int> provinces, float heightRatio)
        {
            _provinces = provinces;
            _coast.Clear();
            return FindAt(heightRatio, 0f, CityLengthWeight);
        }

        // Şehrin satırlara bölünmüş şekli; içine simge yerleştirmek için saklanır.
        public CityShape Shape(int province)
        {
            _provinces = new[] { province };
            _coast.Clear();
            _cos = 1f;
            _sin = 0f;
            Slice();
            var rows = new float[Rows][];
            for (int row = 0; row < Rows; row++)
            {
                rows[row] = new float[_rows[row].Count * 2];
                for (int i = 0; i < _rows[row].Count; i++)
                {
                    rows[row][i * 2] = _rows[row][i].From;
                    rows[row][i * 2 + 1] = _rows[row][i].To;
                }
            }

            return new CityShape(rows, _minY, _step);
        }

        // Eğilebilen ve ülkenin iki parçası arasındaki denizin üstünden geçebilen yer.
        // Yatay yazıya göre en az minGain katı yer kazandırmayan eğim kullanılmaz.
        public LabelSpan FindTilted(IReadOnlyList<int> provinces, float heightRatio, float maxAngle, float minGain)
        {
            _provinces = provinces;
            CollectCoast();
            LabelSpan flat = FindAt(heightRatio, 0f, CountryLengthWeight);
            LabelSpan best = flat;
            for (float angle = CoarseStep; angle <= maxAngle; angle += CoarseStep)
            {
                best = Larger(best, FindAt(heightRatio, angle, CountryLengthWeight));
                best = Larger(best, FindAt(heightRatio, -angle, CountryLengthWeight));
            }

            float coarse = best.Angle;
            foreach (float angle in new[] { coarse - FineStep, coarse + FineStep })
            {
                if (Math.Abs(angle) <= maxAngle)
                {
                    best = Larger(best, FindAt(heightRatio, angle, CountryLengthWeight));
                }
            }

            return best.Size >= flat.Size * minGain ? best : flat;
        }

        private static LabelSpan Larger(LabelSpan best, LabelSpan other)
        {
            return other.Size > best.Size ? other : best;
        }

        private LabelSpan FindAt(float heightRatio, float angle, float lengthWeight)
        {
            _cos = (float)Math.Cos(angle * Math.PI / 180);
            _sin = (float)Math.Sin(angle * Math.PI / 180);
            Slice();

            float bestFit = 0f;
            float bestX = 0f;
            float bestY = 0f;
            float bestWidth = 0f;
            float bestHeight = 0f;
            for (int first = 0; first < Rows; first++)
            {
                _open.Clear();
                _open.AddRange(_rows[first]);
                for (int last = first; last < Rows && _open.Count > 0; last++)
                {
                    if (last > first)
                    {
                        Intersect(_open, _rows[last], bestFit, _next);
                        List<Range> swap = _open;
                        _open = _next;
                        _next = swap;
                    }

                    float height = (last - first + 1) * _step;
                    foreach (Range range in _open)
                    {
                        float width = range.To - range.From;
                        float text = Math.Min(width, height / heightRatio);
                        float fit = (float)Math.Pow(Math.Pow(width, lengthWeight) * text, 1 / (lengthWeight + 1));

                        // Eşit genişlikte yüksek olan seçilir ki yazı dikeyde de ortada dursun.
                        if (fit > bestFit || (fit == bestFit && height > bestHeight))
                        {
                            bestFit = fit;
                            bestX = (range.From + range.To) / 2f;
                            bestY = _minY + (first + last + 1) * RowMiddle * _step;
                            bestWidth = width;
                            bestHeight = height;
                        }
                    }
                }
            }

            return new LabelSpan(bestX * _cos - bestY * _sin, bestX * _sin + bestY * _cos, bestWidth, bestHeight, angle, bestFit);
        }

        // Her satırda şeklin içinde kalan aralıklar, soldan sağa ve birleştirilmiş.
        private void Slice()
        {
            foreach (List<Range> row in _rows)
            {
                row.Clear();
            }

            float maxY = float.MinValue;
            _minY = float.MaxValue;
            foreach (int province in _provinces)
            {
                int end = _map.RingStart[_map.ProvinceRingStart[province + 1]];
                for (int i = _map.RingStart[_map.ProvinceRingStart[province]]; i < end; i++)
                {
                    float y = TurnedY(i);
                    _minY = Math.Min(_minY, y);
                    maxY = Math.Max(maxY, y);
                }
            }

            _step = (maxY - _minY) / Rows;
            foreach (int province in _provinces)
            {
                for (int ring = _map.ProvinceRingStart[province]; ring < _map.ProvinceRingStart[province + 1]; ring++)
                {
                    SliceRing(_map.RingStart[ring], _map.RingStart[ring + 1]);
                }
            }

            SliceCoast();
            for (int row = 0; row < Rows; row++)
            {
                Merge(_rows[row]);
                BridgeSea(_rows[row], _coastCrossings[row]);
            }
        }

        private void CollectCoast()
        {
            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minY = float.MaxValue;
            float maxY = float.MinValue;
            foreach (int province in _provinces)
            {
                minX = Math.Min(minX, _map.MinX[province]);
                maxX = Math.Max(maxX, _map.MaxX[province]);
                minY = Math.Min(minY, _map.MinY[province]);
                maxY = Math.Max(maxY, _map.MaxY[province]);
            }

            _coast.Clear();
            for (int i = 0; i < _map.CoastLines.Length; i += 2)
            {
                float x = _map.VertexX[_map.CoastLines[i]];
                float y = _map.VertexY[_map.CoastLines[i]];
                if (x >= minX && x <= maxX && y >= minY && y <= maxY)
                {
                    _coast.Add(i);
                }
            }
        }

        private void SliceCoast()
        {
            foreach (List<float> row in _coastCrossings)
            {
                row.Clear();
            }

            foreach (int edge in _coast)
            {
                int a = _map.CoastLines[edge];
                int b = _map.CoastLines[edge + 1];
                AddCrossings(a, b, TurnedY(a), TurnedY(b), _coastCrossings);
            }

            foreach (List<float> row in _coastCrossings)
            {
                row.Sort();
            }
        }

        // Aralığın iki ucu da kıyıysa ve arada başka kıyı yoksa orası yalnızca denizdir, ülkenin içi sayılır.
        // Araya başka ülkenin karası girerse onun da kıyısı veya sınırı kesilir; o aralık ayrı kalır.
        private static void BridgeSea(List<Range> row, List<float> coast)
        {
            int count = 0;
            int next = 0;
            for (int i = 0; i < row.Count; i++)
            {
                if (count == 0 || !IsSeaBetween(row[count - 1].To, row[i].From, coast, ref next))
                {
                    row[count++] = row[i];
                }
                else
                {
                    row[count - 1] = new Range(row[count - 1].From, row[i].To);
                }
            }

            row.RemoveRange(count, row.Count - count);
        }

        // next: coast sıralı olduğu için arama kaldığı yerden sürer.
        private static bool IsSeaBetween(float from, float to, List<float> coast, ref int next)
        {
            while (next < coast.Count && coast[next] < from - SeamGap)
            {
                next++;
            }

            bool startsAtCoast = false;
            bool endsAtCoast = false;
            for (int i = next; i < coast.Count && coast[i] <= to + SeamGap; i++)
            {
                bool isStart = coast[i] <= from + SeamGap;
                bool isEnd = coast[i] >= to - SeamGap;
                if (!isStart && !isEnd)
                {
                    return false;
                }

                startsAtCoast |= isStart;
                endsAtCoast |= isEnd;
            }

            return startsAtCoast && endsAtCoast;
        }

        private float TurnedY(int vertex)
        {
            return _map.VertexY[vertex] * _cos - _map.VertexX[vertex] * _sin;
        }

        private float TurnedX(int vertex)
        {
            return _map.VertexX[vertex] * _cos + _map.VertexY[vertex] * _sin;
        }

        private void SliceRing(int start, int end)
        {
            float lowest = float.MaxValue;
            float highest = float.MinValue;
            float yj = TurnedY(end - 1);
            for (int i = start, j = end - 1; i < end; j = i, i++)
            {
                float yi = TurnedY(i);
                AddCrossings(i, j, yi, yj, _crossings);
                lowest = Math.Min(lowest, yi);
                highest = Math.Max(highest, yi);
                yj = yi;
            }

            int lastRow = Math.Min(Rows - 1, RowBelow(highest) + 1);
            for (int row = RowBelow(lowest); row <= lastRow; row++)
            {
                List<float> xs = _crossings[row];
                xs.Sort();
                for (int i = 0; i + 1 < xs.Count; i += 2)
                {
                    _rows[row].Add(new Range(xs[i], xs[i + 1]));
                }

                xs.Clear();
            }
        }

        // Ortası y'nin altında kalan son satır; ilk satırdan aşağı inmez.
        private int RowBelow(float y)
        {
            return Math.Max(0, (int)((y - _minY) / _step - RowMiddle));
        }

        // Kenarın kestiği satırlara kesişme noktasını yazar.
        private void AddCrossings(int i, int j, float yi, float yj, List<float>[] crossings)
        {
            float top = Math.Max(yi, yj);
            for (int row = RowBelow(Math.Min(yi, yj)); row < Rows; row++)
            {
                float y = _minY + (row + RowMiddle) * _step;
                if (y >= top)
                {
                    return;
                }

                if ((yi > y) != (yj > y))
                {
                    float xi = TurnedX(i);
                    crossings[row].Add((TurnedX(j) - xi) * (y - yi) / (yj - yi) + xi);
                }
            }
        }

        private static void Merge(List<Range> row)
        {
            row.Sort((a, b) => a.From.CompareTo(b.From));
            int count = 0;
            for (int i = 0; i < row.Count; i++)
            {
                if (count > 0 && row[i].From <= row[count - 1].To + SeamGap)
                {
                    row[count - 1] = new Range(row[count - 1].From, Math.Max(row[count - 1].To, row[i].To));
                }
                else
                {
                    row[count++] = row[i];
                }
            }

            row.RemoveRange(count, row.Count - count);
        }

        // Bulunmuş en iyi yerden dar kalan aralık artık kazanamaz, taşınmaz.
        private static void Intersect(List<Range> open, List<Range> row, float minWidth, List<Range> result)
        {
            result.Clear();
            int i = 0;
            int j = 0;
            while (i < open.Count && j < row.Count)
            {
                float from = Math.Max(open[i].From, row[j].From);
                float to = Math.Min(open[i].To, row[j].To);
                if (to - from >= minWidth && to > from)
                {
                    result.Add(new Range(from, to));
                }

                if (open[i].To < row[j].To)
                {
                    i++;
                }
                else
                {
                    j++;
                }
            }
        }
    }
}
