using System.IO;

namespace GeoWar.Map
{
    // Deniz bölgeleri: denizin her yeri bir kıyı iline bağlıdır; sahibi o ilin sahibidir, il el değiştirince deniz de geçer.
    // Hangi ilin denizi olduğu haritayla birlikte üretilir ve oyunda değişmez.
    public sealed class SeaData
    {
        public const ushort NoProvince = ushort.MaxValue;
        private const int FormatVersion = 1;

        // Kapladığı alan, harita biriminde.
        public float MinX;
        public float MinY;
        public float MaxX;
        public float MaxY;

        // Alttan üste satır satır. Karada ilin kendisi, denizde bağlı olduğu il. Yakınlık kıyıda ve karada 255, kıyıdan uzaklaştıkça 0'a iner.
        public int Width;
        public int Height;
        public ushort[] Province;
        public byte[] Nearness;

        // İki bölgenin arasındaki sınırlar; çizginin köşeleri LineStart[i] ile LineStart[i + 1] arasındadır. Açık deniz tarafı NoProvince'tir.
        public float[] LineX;
        public float[] LineY;
        public int[] LineStart;
        public ushort[] LineSideA;
        public ushort[] LineSideB;

        public ushort ProvinceAt(float x, float y)
        {
            int column = (int)((x - MinX) / (MaxX - MinX) * Width);
            int row = (int)((y - MinY) / (MaxY - MinY) * Height);
            return x < MinX || y < MinY || column >= Width || row >= Height ? NoProvince : Province[row * Width + column];
        }

        public void WriteTo(Stream stream)
        {
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(FormatVersion);
                writer.Write(MinX);
                writer.Write(MinY);
                writer.Write(MaxX);
                writer.Write(MaxY);
                writer.Write(Width);
                writer.Write(Height);
                WriteRuns(writer, Province.Length, i => Province[i]);
                WriteRuns(writer, Nearness.Length, i => Nearness[i]);
                writer.Write(LineStart.Length);
                foreach (int start in LineStart)
                {
                    writer.Write(start);
                }

                for (int i = 0; i < LineSideA.Length; i++)
                {
                    writer.Write(LineSideA[i]);
                    writer.Write(LineSideB[i]);
                }

                for (int i = 0; i < LineX.Length; i++)
                {
                    writer.Write(LineX[i]);
                    writer.Write(LineY[i]);
                }
            }
        }

        public static SeaData ReadFrom(Stream stream)
        {
            using (var reader = new BinaryReader(stream))
            {
                int version = reader.ReadInt32();
                if (version != FormatVersion)
                {
                    throw new InvalidDataException("Deniz dosyası sürümü desteklenmiyor: " + version);
                }

                var sea = new SeaData
                {
                    MinX = reader.ReadSingle(),
                    MinY = reader.ReadSingle(),
                    MaxX = reader.ReadSingle(),
                    MaxY = reader.ReadSingle(),
                    Width = reader.ReadInt32(),
                    Height = reader.ReadInt32()
                };
                sea.Province = new ushort[sea.Width * sea.Height];
                sea.Nearness = new byte[sea.Province.Length];
                ReadRuns(reader, sea.Province.Length, (i, value) => sea.Province[i] = value);
                ReadRuns(reader, sea.Nearness.Length, (i, value) => sea.Nearness[i] = (byte)value);
                sea.LineStart = new int[reader.ReadInt32()];
                for (int i = 0; i < sea.LineStart.Length; i++)
                {
                    sea.LineStart[i] = reader.ReadInt32();
                }

                sea.LineSideA = new ushort[sea.LineStart.Length - 1];
                sea.LineSideB = new ushort[sea.LineSideA.Length];
                for (int i = 0; i < sea.LineSideA.Length; i++)
                {
                    sea.LineSideA[i] = reader.ReadUInt16();
                    sea.LineSideB[i] = reader.ReadUInt16();
                }

                sea.LineX = new float[sea.LineStart[sea.LineStart.Length - 1]];
                sea.LineY = new float[sea.LineX.Length];
                for (int i = 0; i < sea.LineX.Length; i++)
                {
                    sea.LineX[i] = reader.ReadSingle();
                    sea.LineY[i] = reader.ReadSingle();
                }

                return sea;
            }
        }

        // Yan yana aynı değerler tek kayıttır: değer ve kaç kez tekrarlandığı.
        private static void WriteRuns(BinaryWriter writer, int length, System.Func<int, ushort> valueAt)
        {
            int start = 0;
            for (int i = 1; i <= length; i++)
            {
                if (i == length || valueAt(i) != valueAt(start))
                {
                    writer.Write(valueAt(start));
                    writer.Write(i - start);
                    start = i;
                }
            }
        }

        private static void ReadRuns(BinaryReader reader, int length, System.Action<int, ushort> set)
        {
            int i = 0;
            while (i < length)
            {
                ushort value = reader.ReadUInt16();
                for (int end = i + reader.ReadInt32(); i < end; i++)
                {
                    set(i, value);
                }
            }
        }
    }
}
