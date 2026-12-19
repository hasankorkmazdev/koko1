using System;
using System.IO;
using System.Text.Json;
using GeoWar.Simulation;

namespace GeoWar.Tools
{
    // Unity dışı araçlar için economy.json ve military.json okuyucu.
    public static class EconomyJsonLoader
    {
        private const string EconomyPath = "Assets/Data/Resources/economy.json";
        private const string MilitaryPath = "Assets/Data/Resources/military.json";

        public static EconomyDefinition Load()
        {
            return EconomyDefinition.Build(Read<EconomyData>(EconomyPath));
        }

        public static MilitaryDefinition LoadMilitary()
        {
            return new MilitaryDefinition(Read<MilitaryData>(MilitaryPath));
        }

        private static T Read<T>(string relativePath)
        {
            string json = File.ReadAllText(FindDataFile(relativePath));
            return JsonSerializer.Deserialize<T>(json, new JsonSerializerOptions { IncludeFields = true });
        }

        private static string FindDataFile(string relativePath)
        {
            string directory = AppContext.BaseDirectory;
            while (directory != null)
            {
                string candidate = Path.Combine(directory, relativePath);
                if (File.Exists(candidate))
                {
                    return candidate;
                }

                directory = Path.GetDirectoryName(directory);
            }

            throw new FileNotFoundException("Veri dosyası bulunamadı: " + relativePath);
        }
    }
}
