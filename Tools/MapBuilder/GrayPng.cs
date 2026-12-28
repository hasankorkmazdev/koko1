using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace GeoWar.Tools
{
    // 8 bit gri, taramasız PNG okur; arazi görselleri bu biçimdedir.
    public sealed class GrayPng
    {
        private const int SignatureLength = 8;
        private const int ChunkOverhead = 12;
        private const int HeaderDepthOffset = 8;

        public int Width;
        public int Height;
        public byte[] Pixels;

        public static GrayPng Read(string path)
        {
            byte[] file = File.ReadAllBytes(path);
            var image = new GrayPng();
            using (var packed = new MemoryStream())
            {
                for (int at = SignatureLength; at < file.Length;)
                {
                    int length = BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(at));
                    string type = Encoding.ASCII.GetString(file, at + 4, 4);
                    int data = at + 8;
                    if (type == "IHDR")
                    {
                        image.Width = BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(data));
                        image.Height = BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(data + 4));
                        if (file[data + HeaderDepthOffset] != 8 || file[data + HeaderDepthOffset + 1] != 0 || file[data + HeaderDepthOffset + 4] != 0)
                        {
                            throw new InvalidDataException("8 bit gri, taramasız PNG bekleniyor: " + path);
                        }
                    }
                    else if (type == "IDAT")
                    {
                        packed.Write(file, data, length);
                    }

                    at += length + ChunkOverhead;
                }

                packed.Position = 0;
                using (var unpacked = new ZLibStream(packed, CompressionMode.Decompress))
                {
                    image.ReadRows(unpacked);
                }
            }

            return image;
        }

        private void ReadRows(Stream stream)
        {
            Pixels = new byte[Width * Height];
            var row = new byte[Width + 1];
            for (int y = 0; y < Height; y++)
            {
                stream.ReadExactly(row);
                int start = y * Width;
                for (int x = 0; x < Width; x++)
                {
                    int left = x > 0 ? Pixels[start + x - 1] : 0;
                    int up = y > 0 ? Pixels[start + x - Width] : 0;
                    int upLeft = x > 0 && y > 0 ? Pixels[start + x - Width - 1] : 0;
                    Pixels[start + x] = (byte)(row[x + 1] + Predict(row[0], left, up, upLeft));
                }
            }
        }

        private static int Predict(byte filter, int left, int up, int upLeft)
        {
            switch (filter)
            {
                case 0: return 0;
                case 1: return left;
                case 2: return up;
                case 3: return (left + up) / 2;
                case 4:
                    int guess = left + up - upLeft;
                    int toLeft = Math.Abs(guess - left);
                    int toUp = Math.Abs(guess - up);
                    int toUpLeft = Math.Abs(guess - upLeft);
                    return toLeft <= toUp && toLeft <= toUpLeft ? left : toUp <= toUpLeft ? up : upLeft;
                default: throw new InvalidDataException("Bilinmeyen PNG süzgeci: " + filter);
            }
        }
    }
}
