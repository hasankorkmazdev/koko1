using System;
using UnityEditor;
using UnityEngine;

namespace GeoWar.EditorTools
{
    // Arazi gölgesi ve orman görsellerinin içe aktarma ayarları: renk değil sayı olarak okunurlar, telefonda küçük yer tutar.
    public sealed class ReliefImportRules : AssetPostprocessor
    {
        private const string ReliefRoot = "Assets/Art/Resources/Relief/";
        private const string AndroidPlatform = "Android";
        private const string IosPlatform = "iPhone";
        private const int MaxSize = 8192;
        private const uint RulesVersion = 1;

        // Kural değişince artırılır; görsel kendiliğinden yeniden içe aktarılır.
        public override uint GetVersion()
        {
            return RulesVersion;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ReliefRoot, StringComparison.Ordinal))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.sRGBTexture = false;
            importer.mipmapEnabled = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.maxTextureSize = MaxSize;
            SetPhoneFormat(importer, AndroidPlatform);
            SetPhoneFormat(importer, IosPlatform);
        }

        private static void SetPhoneFormat(TextureImporter importer, string platform)
        {
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = platform,
                overridden = true,
                maxTextureSize = MaxSize,
                format = TextureImporterFormat.ASTC_8x8
            });
        }
    }
}
