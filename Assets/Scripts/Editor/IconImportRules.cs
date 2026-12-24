using System;
using UnityEditor;
using UnityEngine;

namespace GeoWar.EditorTools
{
    // Kaynak ikonlarının içe aktarma ayarları: yeni görsel elle ayar gerektirmeden doğru gelir.
    // Şeffaf piksellerin rengi kenarlara sızmaz, küçük gösterimde küçültülmüş sürümler kullanılır.
    public sealed class IconImportRules : AssetPostprocessor
    {
        private const string IconRoot = "Assets/Art/Resources/Icons/";
        private const string UnitIconRoot = IconRoot + "Military/";
        private const string StatusIconRoot = IconRoot + "Status/";
        private const string ActionIconRoot = IconRoot + "Actions/";
        private const uint RulesVersion = 1;

        // Kural değişince artırılır; görseller kendiliğinden yeniden içe aktarılır.
        public override uint GetVersion()
        {
            return RulesVersion;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(IconRoot, StringComparison.Ordinal))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
        }

        // Birlik, tesis durumu ve düğme simgeleri tek renklidir, oyunda boyanır: oyuna beyaz girer, dosyanın kendisi değişmez.
        private void OnPostprocessTexture(Texture2D texture)
        {
            if (!assetPath.StartsWith(UnitIconRoot, StringComparison.Ordinal)
                && !assetPath.StartsWith(StatusIconRoot, StringComparison.Ordinal)
                && !assetPath.StartsWith(ActionIconRoot, StringComparison.Ordinal))
            {
                return;
            }

            for (int mip = 0; mip < texture.mipmapCount; mip++)
            {
                Color32[] pixels = texture.GetPixels32(mip);
                for (int i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, pixels[i].a);
                }

                texture.SetPixels32(pixels, mip);
            }
        }
    }
}
