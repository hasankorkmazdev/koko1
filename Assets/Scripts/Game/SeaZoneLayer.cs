using System.IO;
using GeoWar.Map;
using UnityEngine;
using UnityEngine.Rendering;

namespace GeoWar.Game
{
    // Deniz bölgeleri: kıyıda belirgin, açıkta hafif ülke tonu ve iki sahibin arasında kesik çizgi. Şehir el değiştirince yeniden boyanır.
    public sealed class SeaZoneLayer
    {
        private const string SeaResource = "map_sea";
        private const string ZoneShaderName = "GeoWarSeaZone";
        private const string LineShaderName = "GeoWarScreenLine";

        private static readonly int DashLengthId = Shader.PropertyToID("_DashLength");

        private readonly SeaData _sea;
        private readonly CountryColors _countryColors;
        private readonly GameObject _root;
        private readonly Material _zoneMaterial;
        private readonly Material _lineMaterial;
        private readonly Texture2D _texture;
        private readonly Color32[] _pixels;
        private readonly Mesh _quad;
        private readonly Mesh _lines;

        public SeaZoneLayer(Transform parent, CountryColors countryColors, int zoneOrder, int lineOrder)
        {
            _sea = Load();
            _countryColors = countryColors;
            _root = new GameObject("SeaZones");
            _root.transform.SetParent(parent, false);

            _texture = new Texture2D(_sea.Width, _sea.Height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            _pixels = new Color32[_sea.Province.Length];
            _zoneMaterial = new Material(Resources.Load<Shader>(ZoneShaderName)) { mainTexture = _texture };
            _quad = BuildQuad();
            AddRenderer("SeaZoneFill", _quad, _zoneMaterial, zoneOrder);

            _lineMaterial = new Material(Resources.Load<Shader>(LineShaderName));
            _lines = new Mesh { name = "SeaZoneLines", indexFormat = IndexFormat.UInt32 };
            AddRenderer("SeaZoneLines", _lines, _lineMaterial, lineOrder);
        }

        public void Refresh(int[] provinceOwner)
        {
            for (int i = 0; i < _pixels.Length; i++)
            {
                int owner = OwnerOf(_sea.Province[i], provinceOwner);
                _pixels[i] = owner == MapData.NoCountry ? default : MapPalette.SeaZone(_countryColors.Of(owner), _sea.Nearness[i]);
            }

            _texture.SetPixels32(_pixels);
            _texture.Apply(false);

            var builder = new LineMeshBuilder();
            for (int line = 0; line < _sea.LineSideA.Length; line++)
            {
                if (OwnerOf(_sea.LineSideA[line], provinceOwner) == OwnerOf(_sea.LineSideB[line], provinceOwner))
                {
                    continue;
                }

                float along = 0f;
                for (int i = _sea.LineStart[line] + 1; i < _sea.LineStart[line + 1]; i++)
                {
                    along = builder.AddDashed(_sea.LineX[i - 1], _sea.LineY[i - 1], _sea.LineX[i], _sea.LineY[i], MapPalette.SeaZoneLine, MapPalette.SeaZoneLineWidth, along);
                }
            }

            builder.WriteTo(_lines);
        }

        public void SetView(float zoom, bool isTerrainShown)
        {
            if (_root.activeSelf != isTerrainShown)
            {
                _root.SetActive(isTerrainShown);
            }

            _lineMaterial.SetFloat(DashLengthId, MapPalette.SeaZoneDash(zoom));
        }

        // Kodla kurulan mesh, görsel ve malzemeler nesneyle birlikte silinmez.
        public void Remove()
        {
            Object.Destroy(_quad);
            Object.Destroy(_lines);
            Object.Destroy(_texture);
            Object.Destroy(_zoneMaterial);
            Object.Destroy(_lineMaterial);
            Object.Destroy(_root);
        }

        private static int OwnerOf(ushort province, int[] provinceOwner)
        {
            return province == SeaData.NoProvince ? MapData.NoCountry : provinceOwner[province];
        }

        private static SeaData Load()
        {
            using (var stream = new MemoryStream(Resources.Load<TextAsset>(SeaResource).bytes))
            {
                return SeaData.ReadFrom(stream);
            }
        }

        private Mesh BuildQuad()
        {
            var mesh = new Mesh
            {
                name = "SeaZoneFill",
                vertices = new[] { new Vector3(_sea.MinX, _sea.MinY), new Vector3(_sea.MinX, _sea.MaxY), new Vector3(_sea.MaxX, _sea.MaxY), new Vector3(_sea.MaxX, _sea.MinY) },
                uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) }
            };
            mesh.SetIndices(new[] { 0, 1, 2, 2, 3, 0 }, MeshTopology.Triangles, 0);
            return mesh;
        }

        private void AddRenderer(string layerName, Mesh mesh, Material material, int order)
        {
            var child = new GameObject(layerName);
            child.transform.SetParent(_root.transform, false);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            var meshRenderer = child.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            meshRenderer.sortingOrder = order;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
        }
    }
}
