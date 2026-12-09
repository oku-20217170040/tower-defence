using UnityEngine;

namespace Frontline.Runtime
{
    /// <summary>
    /// Dunya ile gorunum katmanlarini birbirine baglar ve kamerayi izgaraya oturtur.
    ///
    /// Ayri bir sinif olmasinin sebebi: Battlefield cizimden hicbir sey bilmemeli,
    /// gorunum katmanlari da harita uretiminden. Bu sinif ikisinin arasindaki
    /// tek bagdir; ilerde farkli bir gorunum denemek istersek yalnizca burasi degisir.
    /// </summary>
    public sealed class BattlefieldViewBinder : MonoBehaviour
    {
        public Battlefield world;
        [Tooltip("Aktifse 3D arazi cizilir; yoksa/kapaliysa eski sprite zemin (GridTileRenderer) yedekte.")]
        public TerrainView terrain;
        public GridTileRenderer tiles;
        public ReconOverlay overlay;
        public Camera targetCamera;

        [Tooltip("Izgaranin kenarlarinda birakilacak bosluk payi (dunya birimi).")]
        public float cameraPadding = 0.5f;

        private void Awake()
        {
            if (world == null) world = FindFirstObjectByType<Battlefield>();
            if (targetCamera == null) targetCamera = Camera.main;

            // Battlefield.Awake zaten calismis olabilir; bu yuzden hem event'e
            // abone oluruz hem de mevcut duruma bir kez uygulariz.
            if (world != null)
            {
                world.WorldRebuilt += Apply;
                if (world.Grid != null) Apply();
            }
        }

        private void OnDestroy()
        {
            if (world != null)
                world.WorldRebuilt -= Apply;
        }

        private void Apply()
        {
            if (world == null || world.Grid == null) return;

            // isActiveAndEnabled KULLANILMAZ: binder, TerrainView'dan ONCE
            // uyanirsa false doner ve arazi hic kurulmaz (sprite zemin kalir).
            bool use3D = terrain != null && terrain.enabled && terrain.gameObject.activeInHierarchy;

            if (tiles != null)
            {
                tiles.gameObject.SetActive(!use3D);
                if (!use3D) tiles.Build(world.Grid, world.Space);
            }

            if (use3D)
                terrain.Build(world.Grid, world.Space, world.Heights, world.TerrainSeed);

            if (overlay != null)
            {
                // 3D arazide iz sprite olarak degil arazi shader'inda cizilir.
                overlay.drawAsSprite = !use3D;
                overlay.Bind(world.Grid, world.Recon, world.Decoy, world.Space);
                if (use3D) terrain.SetRecon(overlay.Texture);
            }

            FitCamera();
        }

        private void FitCamera()
        {
            if (targetCamera == null) return;

            // Sahnede gezinme kamerasi varsa kadraj ONUNDUR. Ikisi ayni
            // kareyi ayarlarsa oyuncunun kaydirdigi kamera her harita
            // uretiminde geri firlar.
            if (MapCamera.Instance != null)
            {
                MapCamera.Instance.ResetView();
                return;
            }

            targetCamera.orthographic = true;
            targetCamera.transform.position = new Vector3(0f, 0f, -10f);

            float aspect = targetCamera.aspect;
            if (aspect <= 0f) aspect = 9f / 16f;

            targetCamera.orthographicSize =
                world.Space.RequiredOrthographicSize(aspect) + cameraPadding;
        }
    }
}
