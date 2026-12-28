using System;

namespace GeoWar.Map
{
    // Haritanın her noktasının, o yerin sahibi olan ülkenin sınırına veya kıyısına uzaklığı; ülke renkli bant bundan çizilir.
    // İllerin yeri bir kez hesaplanır, şehir el değiştirince yalnızca uzaklıklar yenilenir.
    public sealed class BorderDistance
    {
        private const int NoProvince = -1;

        // Uzaklıklar tam sayıyla toplanır; bir harita birimi bu kadar adımdır.
        private const int StepsPerUnit = 100;

        public readonly int Width;
        public readonly int Height;

        private readonly int[] _province;
        private readonly int[] _owner;
        private readonly int[] _distance;
        private readonly int _stepX;
        private readonly int _stepY;
        private readonly int _stepDiagonal;

        public BorderDistance(MapData map, float minX, float minY, float maxX, float maxY, int width, int height)
        {
            Width = width;
            Height = height;
            _province = new int[width * height];
            _owner = new int[_province.Length];
            _distance = new int[_province.Length];
            float cellX = (maxX - minX) / width;
            float cellY = (maxY - minY) / height;
            _stepX = (int)(cellX * StepsPerUnit);
            _stepY = (int)(cellY * StepsPerUnit);
            _stepDiagonal = (int)(Math.Sqrt(cellX * cellX + cellY * cellY) * StepsPerUnit);

            Array.Fill(_province, NoProvince);
            var crossings = new float[map.VertexX.Length];
            for (int province = 0; province < map.ProvinceCount; province++)
            {
                for (int ring = map.ProvinceRingStart[province]; ring < map.ProvinceRingStart[province + 1]; ring++)
                {
                    FillRing(map, ring, province, minX, minY, cellX, cellY, crossings);
                }
            }

            CloseGaps();
        }

        // Alttan üste satır satır yazar: 0 sınırda, 255 maxDistance ve ötesinde.
        public void Compute(int[] provinceOwner, float maxDistance, byte[] result)
        {
            for (int i = 0; i < _province.Length; i++)
            {
                _owner[i] = _province[i] == NoProvince ? NoProvince : provinceOwner[_province[i]];
            }

            MarkBorders();
            SpreadForward();
            SpreadBackward();

            float scale = byte.MaxValue / (maxDistance * StepsPerUnit);
            for (int i = 0; i < result.Length; i++)
            {
                result[i] = (byte)Math.Min(_distance[i] * scale, byte.MaxValue);
            }
        }

        private void FillRing(MapData map, int ring, int province, float minX, float minY, float cellX, float cellY, float[] crossings)
        {
            int start = map.RingStart[ring];
            int end = map.RingStart[ring + 1];
            float low = float.MaxValue;
            float high = float.MinValue;
            for (int i = start; i < end; i++)
            {
                low = Math.Min(low, map.VertexY[i]);
                high = Math.Max(high, map.VertexY[i]);
            }

            int firstRow = Math.Max((int)((low - minY) / cellY), 0);
            int lastRow = Math.Min((int)((high - minY) / cellY), Height - 1);
            for (int row = firstRow; row <= lastRow; row++)
            {
                float y = minY + (row + 0.5f) * cellY;
                int count = 0;
                for (int i = start, j = end - 1; i < end; j = i, i++)
                {
                    float iy = map.VertexY[i];
                    float jy = map.VertexY[j];
                    if (iy > y != jy > y)
                    {
                        crossings[count++] = map.VertexX[i] + (map.VertexX[j] - map.VertexX[i]) * (y - iy) / (jy - iy);
                    }
                }

                Array.Sort(crossings, 0, count);
                for (int i = 0; i + 1 < count; i += 2)
                {
                    int from = Math.Max((int)Math.Ceiling((crossings[i] - minX) / cellX - 0.5f), 0);
                    int to = Math.Min((int)Math.Floor((crossings[i + 1] - minX) / cellX - 0.5f), Width - 1);
                    for (int column = from; column <= to; column++)
                    {
                        _province[row * Width + column] = province;
                    }
                }
            }
        }

        // İllerin arasındaki ince boşluğa denk gelen hücre deniz sayılıp ülkenin ortasında sınır çizmesin.
        private void CloseGaps()
        {
            for (int row = 1; row < Height - 1; row++)
            {
                for (int column = 1; column < Width - 1; column++)
                {
                    int i = row * Width + column;
                    if (_province[i] != NoProvince)
                    {
                        continue;
                    }

                    if (_province[i - 1] != NoProvince && _province[i + 1] != NoProvince)
                    {
                        _province[i] = _province[i - 1];
                    }
                    else if (_province[i - Width] != NoProvince && _province[i + Width] != NoProvince)
                    {
                        _province[i] = _province[i - Width];
                    }
                }
            }
        }

        private void MarkBorders()
        {
            int half = Math.Min(_stepX, _stepY) / 2;
            for (int row = 0; row < Height; row++)
            {
                for (int column = 0; column < Width; column++)
                {
                    int i = row * Width + column;
                    int owner = _owner[i];
                    bool isBorder = (column > 0 && _owner[i - 1] != owner)
                        || (column < Width - 1 && _owner[i + 1] != owner)
                        || (row > 0 && _owner[i - Width] != owner)
                        || (row < Height - 1 && _owner[i + Width] != owner);
                    _distance[i] = isBorder ? half : int.MaxValue / 2;
                }
            }
        }

        private void SpreadForward()
        {
            for (int row = 0; row < Height; row++)
            {
                for (int column = 0; column < Width; column++)
                {
                    int i = row * Width + column;
                    int best = _distance[i];
                    if (column > 0)
                    {
                        best = Math.Min(best, _distance[i - 1] + _stepX);
                    }

                    if (row > 0)
                    {
                        best = Math.Min(best, _distance[i - Width] + _stepY);
                        if (column > 0)
                        {
                            best = Math.Min(best, _distance[i - Width - 1] + _stepDiagonal);
                        }

                        if (column < Width - 1)
                        {
                            best = Math.Min(best, _distance[i - Width + 1] + _stepDiagonal);
                        }
                    }

                    _distance[i] = best;
                }
            }
        }

        private void SpreadBackward()
        {
            for (int row = Height - 1; row >= 0; row--)
            {
                for (int column = Width - 1; column >= 0; column--)
                {
                    int i = row * Width + column;
                    int best = _distance[i];
                    if (column < Width - 1)
                    {
                        best = Math.Min(best, _distance[i + 1] + _stepX);
                    }

                    if (row < Height - 1)
                    {
                        best = Math.Min(best, _distance[i + Width] + _stepY);
                        if (column < Width - 1)
                        {
                            best = Math.Min(best, _distance[i + Width + 1] + _stepDiagonal);
                        }

                        if (column > 0)
                        {
                            best = Math.Min(best, _distance[i + Width - 1] + _stepDiagonal);
                        }
                    }

                    _distance[i] = best;
                }
            }
        }
    }
}
