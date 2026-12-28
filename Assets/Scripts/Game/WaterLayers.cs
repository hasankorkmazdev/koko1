using System.IO;
using GeoWar.Map;
using UnityEngine;
using UnityEngine.Rendering;

namespace GeoWar.Game
{
    // Göller ve nehirler: her kademe kendi mesh'leriyle çizilir, yakınlaştıkça belirir. Görünmeyen kademe hiç çizilmez.
    public sealed class WaterLayers
    {
        private const string WaterResource = "map_water";
        private const string FillShaderName = "GeoWarWater";
        private const string LineShaderName = "GeoWarScreenLine";
        private static readonly int OpacityId = Shader.PropertyToID("_Opacity");

        private readonly Tier[] _tiers;

        public int VertexCount { get; private set; }
        public int TriangleCount { get; private set; }

        private sealed class Tier
        {
            public GameObject Root;
            public Material Fill;
            public Material Line;
        }

        public WaterLayers(Transform parent, int riverOrder, int lakeOrder, int shoreOrder)
        {
            WaterData water = Load();
            var fillShader = Resources.Load<Shader>(FillShaderName);
            var lineShader = Resources.Load<Shader>(LineShaderName);
            _tiers = new Tier[water.Tiers.Length];
            for (int i = 0; i < _tiers.Length; i++)
            {
                WaterTier data = water.Tiers[i];
                var tier = new Tier { Root = new GameObject("Water" + i), Fill = new Material(fillShader), Line = new Material(lineShader) };
                tier.Root.transform.SetParent(parent, false);
                AddLines(tier, "Rivers", BuildRivers(data, MapPalette.RiverWidth(i)), riverOrder);
                AddRenderer(tier.Root, "Lakes", BuildLakes(data), tier.Fill, lakeOrder);
                AddLines(tier, "LakeShores", BuildShores(data), shoreOrder);
                _tiers[i] = tier;
            }
        }

        public void SetView(float zoom, bool isTerrainShown)
        {
            for (int i = 0; i < _tiers.Length; i++)
            {
                float opacity = MapPalette.WaterOpacity(i, zoom, isTerrainShown);
                bool isVisible = opacity > 0f;
                if (_tiers[i].Root.activeSelf != isVisible)
                {
                    _tiers[i].Root.SetActive(isVisible);
                }

                _tiers[i].Fill.SetFloat(OpacityId, opacity);
                _tiers[i].Line.SetFloat(OpacityId, opacity);
            }
        }

        // Kodla kurulan mesh ve malzemeler nesneyle birlikte silinmez.
        public void Remove()
        {
            foreach (Tier tier in _tiers)
            {
                foreach (MeshFilter filter in tier.Root.GetComponentsInChildren<MeshFilter>(true))
                {
                    Object.Destroy(filter.sharedMesh);
                }

                Object.Destroy(tier.Fill);
                Object.Destroy(tier.Line);
                Object.Destroy(tier.Root);
            }
        }

        private static WaterData Load()
        {
            using (var stream = new MemoryStream(Resources.Load<TextAsset>(WaterResource).bytes))
            {
                return WaterData.ReadFrom(stream);
            }
        }

        private static LineMeshBuilder BuildRivers(WaterTier data, float width)
        {
            var lines = new LineMeshBuilder();
            for (int river = 0; river + 1 < data.RiverStart.Length; river++)
            {
                for (int i = data.RiverStart[river] + 1; i < data.RiverStart[river + 1]; i++)
                {
                    lines.Add(data.RiverX[i - 1], data.RiverY[i - 1], data.RiverX[i], data.RiverY[i], MapPalette.River, width);
                }
            }

            return lines;
        }

        private static LineMeshBuilder BuildShores(WaterTier data)
        {
            var lines = new LineMeshBuilder();
            for (int lake = 0; lake + 1 < data.LakeStart.Length; lake++)
            {
                int start = data.LakeStart[lake];
                int end = data.LakeStart[lake + 1];
                for (int i = start, j = end - 1; i < end; j = i, i++)
                {
                    lines.Add(data.LakeX[j], data.LakeY[j], data.LakeX[i], data.LakeY[i], MapPalette.LakeShore, MapPalette.LakeShoreWidth);
                }
            }

            return lines;
        }

        private Mesh BuildLakes(WaterTier data)
        {
            var vertices = new Vector3[data.LakeX.Length];
            var colors = new Color32[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = new Vector3(data.LakeX[i], data.LakeY[i], 0f);
                colors[i] = MapPalette.Sea;
            }

            var mesh = new Mesh { name = "Lakes", indexFormat = IndexFormat.UInt32, vertices = vertices, colors32 = colors };
            mesh.SetIndices(data.LakeTriangles, MeshTopology.Triangles, 0);
            mesh.UploadMeshData(true);
            VertexCount += vertices.Length;
            TriangleCount += data.LakeTriangles.Length / 3;
            return mesh;
        }

        private void AddLines(Tier tier, string layerName, LineMeshBuilder lines, int order)
        {
            VertexCount += lines.VertexCount;
            TriangleCount += lines.TriangleCount;
            AddRenderer(tier.Root, layerName, lines.Build(layerName), tier.Line, order);
        }

        private static void AddRenderer(GameObject root, string layerName, Mesh mesh, Material material, int order)
        {
            var child = new GameObject(layerName);
            child.transform.SetParent(root.transform, false);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            var meshRenderer = child.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            meshRenderer.sortingOrder = order;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
        }
    }
}
