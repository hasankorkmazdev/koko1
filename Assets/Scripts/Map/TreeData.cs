using System.IO;

namespace GeoWar.Map
{
    // Ormanlardaki ağaç gruplarının yeri. Yalnızca görüntüdür, oyun kurallarını etkilemez.
    // Gruplar bölgelere ayrılır, ekranda olmayan bölge çizilmez. Bölge içinde kuzeyden güneye sıralıdır: güneydeki grup öndedir.
    public sealed class TreeData
    {
        public const byte Conifer = 0;
        public const byte Broadleaf = 1;

        private const int FormatVersion = 1;

        // Harita biriminde.
        public float[] X;
        public float[] Y;
        public byte[] Kind;

        // Bir bölgenin grupları ChunkStart[i] ile ChunkStart[i + 1] arasındadır.
        public int[] ChunkStart;

        public void WriteTo(Stream stream)
        {
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(FormatVersion);
                writer.Write(X.Length);
                for (int i = 0; i < X.Length; i++)
                {
                    writer.Write(X[i]);
                    writer.Write(Y[i]);
                    writer.Write(Kind[i]);
                }

                writer.Write(ChunkStart.Length);
                foreach (int start in ChunkStart)
                {
                    writer.Write(start);
                }
            }
        }

        public static TreeData ReadFrom(Stream stream)
        {
            using (var reader = new BinaryReader(stream))
            {
                int version = reader.ReadInt32();
                if (version != FormatVersion)
                {
                    throw new InvalidDataException("Ağaç dosyası sürümü desteklenmiyor: " + version);
                }

                int count = reader.ReadInt32();
                var trees = new TreeData { X = new float[count], Y = new float[count], Kind = new byte[count] };
                for (int i = 0; i < count; i++)
                {
                    trees.X[i] = reader.ReadSingle();
                    trees.Y[i] = reader.ReadSingle();
                    trees.Kind[i] = reader.ReadByte();
                }

                trees.ChunkStart = new int[reader.ReadInt32()];
                for (int i = 0; i < trees.ChunkStart.Length; i++)
                {
                    trees.ChunkStart[i] = reader.ReadInt32();
                }

                return trees;
            }
        }
    }
}
