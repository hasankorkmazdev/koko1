using System.IO;

namespace GeoWar.Map
{
    // Çizime hazır göl ve nehirler. Yalnızca görüntüdür: il seçimini ve oyun kurallarını etkilemez.
    // Kademeler önem sırasındadır: 0 büyük göller ve ana nehirler, sonrakiler yakınlaştıkça açılan ayrıntı.
    public sealed class WaterData
    {
        private const int FormatVersion = 1;

        public WaterTier[] Tiers;

        public void WriteTo(Stream stream)
        {
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(FormatVersion);
                writer.Write(Tiers.Length);
                foreach (WaterTier tier in Tiers)
                {
                    WriteFloats(writer, tier.LakeX);
                    WriteFloats(writer, tier.LakeY);
                    WriteInts(writer, tier.LakeStart);
                    WriteInts(writer, tier.LakeTriangles);
                    WriteFloats(writer, tier.RiverX);
                    WriteFloats(writer, tier.RiverY);
                    WriteInts(writer, tier.RiverStart);
                }
            }
        }

        public static WaterData ReadFrom(Stream stream)
        {
            using (var reader = new BinaryReader(stream))
            {
                int version = reader.ReadInt32();
                if (version != FormatVersion)
                {
                    throw new InvalidDataException("Su dosyası sürümü desteklenmiyor: " + version);
                }

                var water = new WaterData { Tiers = new WaterTier[reader.ReadInt32()] };
                for (int i = 0; i < water.Tiers.Length; i++)
                {
                    water.Tiers[i] = new WaterTier
                    {
                        LakeX = ReadFloats(reader),
                        LakeY = ReadFloats(reader),
                        LakeStart = ReadInts(reader),
                        LakeTriangles = ReadInts(reader),
                        RiverX = ReadFloats(reader),
                        RiverY = ReadFloats(reader),
                        RiverStart = ReadInts(reader)
                    };
                }

                return water;
            }
        }

        private static void WriteInts(BinaryWriter writer, int[] values)
        {
            writer.Write(values.Length);
            foreach (int value in values)
            {
                writer.Write(value);
            }
        }

        private static int[] ReadInts(BinaryReader reader)
        {
            var values = new int[reader.ReadInt32()];
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = reader.ReadInt32();
            }

            return values;
        }

        private static void WriteFloats(BinaryWriter writer, float[] values)
        {
            writer.Write(values.Length);
            foreach (float value in values)
            {
                writer.Write(value);
            }
        }

        private static float[] ReadFloats(BinaryReader reader)
        {
            var values = new float[reader.ReadInt32()];
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = reader.ReadSingle();
            }

            return values;
        }
    }

    // Koordinatlar harita birimindedir. Bir gölün veya nehrin köşeleri Start[i] ile Start[i + 1] arasındadır.
    public sealed class WaterTier
    {
        public float[] LakeX;
        public float[] LakeY;
        public int[] LakeStart;
        public int[] LakeTriangles;
        public float[] RiverX;
        public float[] RiverY;
        public int[] RiverStart;
    }
}
