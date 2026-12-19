using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using GeoWar.Simulation;

namespace GeoWar.Tools
{
    // Unity dışı araçlar için economy.json, military.json ve InitialData okuyucu.
    public static class EconomyJsonLoader
    {
        private const string EconomyPath = "Assets/Data/Resources/economy.json";
        private const string MilitaryPath = "Assets/Data/Resources/military.json";
        private const string InitialDataPath = "Assets/Data/Resources/InitialData/" + InitialData.SharedName + ".json";

        public static EconomyDefinition Load()
        {
            return EconomyDefinition.Build(Read<EconomyData>(EconomyPath));
        }

        // Dosyadaki çarpan yerine verileni kullanır.
        public static EconomyDefinition Load(int quantityBase)
        {
            EconomyData data = Read<EconomyData>(EconomyPath);
            data.QuantityBase = quantityBase;
            return EconomyDefinition.Build(data);
        }

        public static MilitaryDefinition LoadMilitary(EconomyDefinition economy)
        {
            return new MilitaryDefinition(Read<MilitaryData>(MilitaryPath), economy);
        }

        // Dosya adı -> içerik.
        public static Dictionary<string, InitialCountryData> LoadInitial()
        {
            var files = new Dictionary<string, InitialCountryData>(StringComparer.Ordinal);
            foreach (string path in Directory.GetFiles(Path.GetDirectoryName(FindDataFile(InitialDataPath)), "*.json"))
            {
                files.Add(Path.GetFileNameWithoutExtension(path), Parse<InitialCountryData>(path));
            }

            return files;
        }

        private static T Read<T>(string relativePath)
        {
            return Parse<T>(FindDataFile(relativePath));
        }

        private static T Parse<T>(string path)
        {
            string json = File.ReadAllText(path);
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
