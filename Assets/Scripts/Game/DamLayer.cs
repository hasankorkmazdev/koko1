using UnityEngine;
using UnityEngine.Rendering;

namespace GeoWar.Game
{
    // Kurulmuş barajlar: nehrin üstünde durur, küçük nehirlerle aynı yakınlıkta belirir. Kurulan veya yıkılan baraj olunca mesh yenilenir.
    public sealed class DamLayer
    {
        private const string ShaderName = "GeoWarTrees";
        private const string TextureName = "Icons/Map/dam";
        private const int CornersPerDam = 4;
        private const int IndicesPerDam = 6;

        // Görselin ortası nehre oturur.
        private const float CenterAnchor = 0.5f;

        private static readonly int TextureId = Shader.PropertyToID("_ConiferTex");
        private static readonly int SizeId = Shader.PropertyToID("_TreeSize");
        private static readonly int AnchorId = Shader.PropertyToID("_Anchor");
        private static readonly int OpacityId = Shader.PropertyToID("_Opacity");

        private readonly GameObject _root;
        private readonly Material _material;
        private readonly Mesh _mesh;

        public DamLayer(Transform parent, int order)
        {
            _material = new Material(Resources.Load<Shader>(ShaderName));
            _material.SetTexture(TextureId, Resources.Load<Texture2D>(TextureName));
            _material.SetFloat(AnchorId, CenterAnchor);
            _mesh = new Mesh { name = "Dams" };

            _root = new GameObject("Dams");
            _root.transform.SetParent(parent, false);
            _root.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var meshRenderer = _root.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = _material;
            meshRenderer.sortingOrder = order;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
        }

        public void Show(Vector2[] points, bool[] isBuilt)
        {
            int count = 0;
            foreach (bool built in isBuilt)
            {
                count += built ? 1 : 0;
            }

            var vertices = new Vector3[count * CornersPerDam];
            var corners = new Vector3[vertices.Length];
            var indices = new int[count * IndicesPerDam];
            int dam = 0;
            for (int i = 0; i < points.Length; i++)
            {
                if (!isBuilt[i])
                {
                    continue;
                }

                int first = dam * CornersPerDam;
                for (int corner = 0; corner < CornersPerDam; corner++)
                {
                    vertices[first + corner] = points[i];
                }

                corners[first] = new Vector3(-0.5f, 0f, 0f);
                corners[first + 1] = new Vector3(-0.5f, 1f, 0f);
                corners[first + 2] = new Vector3(0.5f, 1f, 0f);
                corners[first + 3] = new Vector3(0.5f, 0f, 0f);

                int index = dam * IndicesPerDam;
                indices[index] = first;
                indices[index + 1] = first + 1;
                indices[index + 2] = first + 2;
                indices[index + 3] = first + 2;
                indices[index + 4] = first + 3;
                indices[index + 5] = first;
                dam++;
            }

            _mesh.Clear();
            _mesh.SetVertices(vertices);
            _mesh.SetUVs(0, corners);
            _mesh.SetIndices(indices, MeshTopology.Triangles, 0);

            // Barajı gölgelendirici büyütür; sınır kutusu da o kadar geniş olmalı ki kenardaki baraj erken kaybolmasın.
            Bounds bounds = _mesh.bounds;
            bounds.Expand(new Vector3(MapPalette.MaxDamWorldSize, MapPalette.MaxDamWorldSize, 0f));
            _mesh.bounds = bounds;
        }

        public void SetView(float zoom, bool isTerrainShown)
        {
            float opacity = isTerrainShown ? MapPalette.DamOpacity(zoom) : 0f;
            bool isVisible = opacity > 0f;
            if (_root.activeSelf != isVisible)
            {
                _root.SetActive(isVisible);
            }

            _material.SetFloat(OpacityId, opacity);
            _material.SetFloat(SizeId, MapPalette.DamSize(zoom) / zoom);
        }

        // Kodla kurulan mesh ve malzeme nesneyle birlikte silinmez.
        public void Remove()
        {
            Object.Destroy(_mesh);
            Object.Destroy(_material);
            Object.Destroy(_root);
        }
    }
}
