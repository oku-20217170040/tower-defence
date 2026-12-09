using UnityEngine;
using Frontline.Core;

namespace Frontline.Runtime
{
    /// <summary>
    /// Izgaradan prosedurel 3D arazi (spec bolum 3): TEK mesh, TEK draw call
    /// (+ su icin bir tane). Tile prefab / hucre basina GameObject YOK.
    ///
    ///   - Koridor hafif cukur toprak patika, serit duz cimen, Blocked
    ///     tepecik, izgara disinda dag duvari, etekte dere ve gol.
    ///   - Kesif izi: ReconOverlay'in dokusu arazi shader'ina verilir
    ///     (_ReconTex, dunya XY'den ornekleme); ayri sprite cizilmez.
    ///   - GridTileRenderer YEDEKTE kalir: BattlefieldViewBinder bu bilesen
    ///     yoksa ya da kapaliysa eski sprite zemini kurar.
    ///
    /// Yukseklik alani Battlefield.Heights'tan gelir; GridPick ve MapCamera
    /// ayni alani kullandigi icin dokunma secimi gorunenle ayni zemindedir.
    /// </summary>
    public sealed class TerrainView : MonoBehaviour
    {
        [Tooltip("Frontline/Terrain malzemesi.")]
        public Material terrainMaterial;

        [Tooltip("Frontline/Water malzemesi.")]
        public Material waterMaterial;

        private GameObject terrainGo;
        private GameObject waterGo;
        private Mesh terrainMesh;
        private Mesh waterMesh;
        private Material terrainInstance;   // varlik malzemesini kirletmemek icin kopya

        // Boyut bilgisi (ucgen testi / hata ayiklama).
        public int TerrainTriangles { get; private set; }
        public int WaterTriangles { get; private set; }

        private static readonly int ReconTexId = Shader.PropertyToID("_ReconTex");
        private static readonly int ReconRectId = Shader.PropertyToID("_ReconRect");

        /// <summary>Dunya kurulduktan sonra cagrilir.</summary>
        public void Build(BattleGrid grid, GridSpace space, TerrainHeightField heights, int seed)
        {
            ClearMeshes();
            if (terrainInstance == null && terrainMaterial != null)
                terrainInstance = new Material(terrainMaterial) { name = terrainMaterial.name + " (calisma)" };
            if (heights == null || heights.Lattice == null)
            {
                Debug.LogWarning("[TerrainView] Yukseklik alani duz; arazi mesh'i uretilmedi.");
                return;
            }

            ArtLibrary art = ArtLibrary.Instance;
            bool snow = art != null && art.theme == SceneryTheme.Snow;
            var palette = snow ? TerrainMeshBuilder.Palette.Winter() : TerrainMeshBuilder.Palette.Summer();
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;

            terrainMesh = TerrainMeshBuilder.BuildTerrain(heights.Lattice, palette, seed, linear);
            waterMesh = TerrainMeshBuilder.BuildWater(heights.Lattice, palette, linear);
            TerrainTriangles = terrainMesh.triangles.Length / 3;
            WaterTriangles = TerrainMeshBuilder.WaterTriangleCount(waterMesh);

            terrainGo = MakeChild("Terrain", terrainMesh, terrainInstance, false);
            if (waterMesh != null)
                waterGo = MakeChild("Water", waterMesh, waterMaterial, false);

            // Kesif izi dikdortgeni (dokuyla ayni): izgaranin sol-alt kosesi + 1/boyut.
            SetReconRect(space);
        }

        /// <summary>ReconOverlay'in dokusunu arazi shader'ina baglar.</summary>
        public void SetRecon(Texture2D texture)
        {
            if (terrainInstance == null) return;
            terrainInstance.SetTexture(ReconTexId, texture);
        }

        private void SetReconRect(GridSpace space)
        {
            if (terrainInstance == null) return;
            terrainInstance.SetVector(ReconRectId, new Vector4(
                space.Origin.x, space.Origin.y, 1f / space.WorldWidth, 1f / space.WorldHeight));
        }

        private GameObject MakeChild(string childName, Mesh mesh, Material material, bool shadows)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;

            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = shadows
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            mr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return go;
        }

        private void ClearMeshes()
        {
            if (terrainGo != null) Destroy(terrainGo);
            if (waterGo != null) Destroy(waterGo);
            if (terrainMesh != null) Destroy(terrainMesh);
            if (waterMesh != null) Destroy(waterMesh);
            terrainGo = waterGo = null;
            terrainMesh = waterMesh = null;
            TerrainTriangles = WaterTriangles = 0;
        }

        private void OnDestroy()
        {
            ClearMeshes();
            if (terrainInstance != null) Destroy(terrainInstance);
        }
    }
}
