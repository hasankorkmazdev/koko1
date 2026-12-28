using System.IO;
using GeoWar.Map;
using UnityEngine;
using UnityEngine.Rendering;

namespace GeoWar.Game
{
    // Ormanlardaki ağaç grupları: yakınlaştıkça belirir. Her bölge ayrı mesh'tir, ekranda olmayan bölgeyi Unity çizmez.
    public sealed class TreeLayer
    {
        private const string TreeResource = "map_trees";
        private const string ShaderName = "GeoWarTrees";
        private const string ConiferTextureName = "Icons/Map/trees_conifer_group";
        // Geniş yapraklı grubun görseli gelene kadar iğne yapraklı durur.
        private const string BroadleafTextureName = ConiferTextureName;
        private const int CornersPerGroup = 4;
        private const int IndicesPerGroup = 6;

        // Kuzeydeki bölge kameradan biraz uzaktadır ki önce çizilsin; güneydeki grup onun önünde kalsın.
        private const float DepthPerUnit = 0.0001f;

        private static readonly int ConiferTextureId = Shader.PropertyToID("_ConiferTex");
        private static readonly int BroadleafTextureId = Shader.PropertyToID("_BroadleafTex");
        private static readonly int TreeSizeId = Shader.PropertyToID("_TreeSize");
        private static readonly int OpacityId = Shader.PropertyToID("_Opacity");

        private readonly GameObject _root;
        private readonly Material _material;

        public int VertexCount { get; private set; }
        public int TriangleCount { get; private set; }

        public TreeLayer(Transform parent, int order)
        {
            TreeData trees = Load();
            _root = new GameObject("Trees");
            _root.transform.SetParent(parent, false);
            _material = new Material(Resources.Load<Shader>(ShaderName));
            _material.SetTexture(ConiferTextureId, Resources.Load<Texture2D>(ConiferTextureName));
            _material.SetTexture(BroadleafTextureId, Resources.Load<Texture2D>(BroadleafTextureName));

            for (int chunk = 0; chunk + 1 < trees.ChunkStart.Length; chunk++)
            {
                AddChunk(BuildChunk(trees, trees.ChunkStart[chunk], trees.ChunkStart[chunk + 1]), order);
            }
        }

        public void SetView(float zoom, bool isTerrainShown)
        {
            float opacity = isTerrainShown ? MapPalette.TreeOpacity(zoom) : 0f;
            bool isVisible = opacity > 0f;
            if (_root.activeSelf != isVisible)
            {
                _root.SetActive(isVisible);
            }

            _material.SetFloat(OpacityId, opacity);
            _material.SetFloat(TreeSizeId, MapPalette.TreeSize(zoom) / zoom);
        }

        // Kodla kurulan mesh ve malzemeler nesneyle birlikte silinmez.
        public void Remove()
        {
            foreach (MeshFilter filter in _root.GetComponentsInChildren<MeshFilter>(true))
            {
                Object.Destroy(filter.sharedMesh);
            }

            Object.Destroy(_material);
            Object.Destroy(_root);
        }

        private static TreeData Load()
        {
            using (var stream = new MemoryStream(Resources.Load<TextAsset>(TreeResource).bytes))
            {
                return TreeData.ReadFrom(stream);
            }
        }

        private Mesh BuildChunk(TreeData trees, int start, int end)
        {
            int count = end - start;
            var vertices = new Vector3[count * CornersPerGroup];
            var corners = new Vector3[vertices.Length];
            var indices = new int[count * IndicesPerGroup];
            for (int i = 0; i < count; i++)
            {
                int first = i * CornersPerGroup;
                int group = start + i;
                float kind = trees.Kind[group];
                var position = new Vector3(trees.X[group], trees.Y[group], trees.Y[group] * DepthPerUnit);
                for (int corner = 0; corner < CornersPerGroup; corner++)
                {
                    vertices[first + corner] = position;
                }

                corners[first] = new Vector3(-0.5f, 0f, kind);
                corners[first + 1] = new Vector3(-0.5f, 1f, kind);
                corners[first + 2] = new Vector3(0.5f, 1f, kind);
                corners[first + 3] = new Vector3(0.5f, 0f, kind);

                int index = i * IndicesPerGroup;
                indices[index] = first;
                indices[index + 1] = first + 1;
                indices[index + 2] = first + 2;
                indices[index + 3] = first + 2;
                indices[index + 4] = first + 3;
                indices[index + 5] = first;
            }

            var mesh = new Mesh { name = "Trees", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, corners);
            mesh.SetIndices(indices, MeshTopology.Triangles, 0);

            // Grubu gölgelendirici büyütür; sınır kutusu da o kadar geniş olmalı ki kenardaki grup erken kaybolmasın.
            Bounds bounds = mesh.bounds;
            bounds.Expand(new Vector3(MapPalette.MaxTreeWorldSize, MapPalette.MaxTreeWorldSize, 0f) * 2f);
            mesh.bounds = bounds;
            mesh.UploadMeshData(true);
            VertexCount += vertices.Length;
            TriangleCount += count * 2;
            return mesh;
        }

        private void AddChunk(Mesh mesh, int order)
        {
            var child = new GameObject("TreeChunk");
            child.transform.SetParent(_root.transform, false);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            var meshRenderer = child.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = _material;
            meshRenderer.sortingOrder = order;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
        }
    }
}
