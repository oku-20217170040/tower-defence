using System.Collections.Generic;
using UnityEngine;
using Frontline.Core;

namespace Frontline.Runtime
{
    /// <summary>
    /// Kaya ve agaclari cizer, yikilinca yerlerine cukur birakir.
    ///
    /// Hucre basina bir SpriteRenderer kullanilir - zemin gibi tek dokuya
    /// yazilamaz, cunku ortu tek tek yikiliyor ve her yikilista butun atlasi
    /// yeniden uretmek atisin ortasinda kare dusurur. Ortu sayisi yuzlerle
    /// olculur, binlerle degil; bu maliyet kabul edilebilir.
    ///
    /// Hasar geri bildirimi renkten gelir: cani azalan ortu kararir ve
    /// kuculur. Oyuncu vurdugunun ise yaradigini gormeli, yoksa kayaya ates
    /// etmeyi bir daha denemez.
    /// </summary>
    public sealed class SceneryView : MonoBehaviour
    {
        [Tooltip("Bos birakilirsa sahnedeki Battlefield bulunur.")]
        public Battlefield world;

        [Header("Sprite'lar (bos birakilabilir)")]
        [Tooltip("Agac gorseli. Yoksa daire cizilir.")]
        public Sprite treeSprite;

        [Tooltip("Kaya gorseli. Yoksa daire cizilir.")]
        public Sprite rockSprite;

        [Tooltip("Buyuk agac varyanti. Bos ise buyuk varyant hic secilmez, " +
                 "her zaman treeSprite kullanilir.")]
        public Sprite treeSpriteLarge;

        [Tooltip("Buyuk kaya varyanti. Bos ise buyuk varyant hic secilmez, " +
                 "her zaman rockSprite kullanilir.")]
        public Sprite rockSpriteLarge;

        [Tooltip("Bir hucrenin buyuk varyant secme olasiligi (0-1). " +
                 "Hucre index'inden turetilen deterministik bir sozde-rastgele " +
                 "deger kullanilir, ayni harita her uretimde ayni desende " +
                 "kucuk/buyuk karisimini verir.")]
        [Range(0f, 1f)]
        public float largeVariantChance = 0.3f;

        [Tooltip("Yikilan ortunun yerinde kalan cukur. Yoksa daire cizilir.")]
        public Sprite craterSprite;

        [Tooltip("Gecilemez (Blocked) hucrelerde gorunen dekoratif dag/kaya " +
                 "kutlesi. Bos ise cizilmez - harita yine calisir, sadece " +
                 "kenarlar 'bos' gorunur. Bu bir OYUN NESNESI DEGIL, saf " +
                 "dekor: hasar almaz, yikilmaz.")]
        public Sprite mountainSprite;

        [Tooltip("Dag gorselinin hucreye orani. 1,15 -> 0,75 (11 Aralik): 3,8 hucre " +
                 "genisligindeki daglar ust uste binip us ve kuleleri ortuyordu.")]
        public float mountainScale = 0.5f;

        [Tooltip("Harita DISINDAKI etek dagi olcegi ve halka sayisi.")]
        public float skirtScale = 0.9f;

        [Tooltip("Gecilemez hucredeki koy esyasinin olcegi.")]
        public float obstacleScale = 0.95f;

        public int skirtRings = 2;

        [Header("Dekor (yikilmaz)")]
        [Tooltip("Kurulum seridi hucresinde dekor tutami olasiligi.")]
        [Range(0f, 1f)]
        public float decorChance = 0.22f;

        [Tooltip("Gecilemez hucre kenarinda ucurum olasiligi.")]
        [Range(0f, 1f)]
        public float cliffChance = 0.18f;

        [Tooltip("Ucurum parcasinin hucreye orani (model 2,5 birim genis).")]
        public float cliffScale = 0.5f;

        [Tooltip("Dag katmaninin cizim sirasi. Zeminin uzerinde, ortunun " +
                 "altinda kalmali (dag gecilemez alani ISARETLER, ortuyle " +
                 "yarismaz).")]
        public int mountainSortingOrder = 1;

        [Header("Renkler")]
        public Color treeTint = new Color(0.33f, 0.52f, 0.28f);
        public Color rockTint = new Color(0.55f, 0.54f, 0.50f);

        [Tooltip("Cukur zemine gomulu durmali: koridordan koyu, seritten sicak.")]
        public Color craterTint = new Color(0.35f, 0.26f, 0.18f);

        [Header("Boyut")]
        [Tooltip("Ortunun hucreye orani. 1 = hucreyi tam doldurur.")]
        public float sceneryScale = 0.65f;

        [Tooltip("Cukurun hucreye orani. Ortuden kucuk olmali ki fark edilsin.")]
        public float craterScale = 0.75f;

        [Tooltip("Can bittikce gorselin kuculdugu oran. 0 = kuculmez.")]
        [Range(0f, 0.5f)]
        public float damageShrink = 0.25f;

        [Header("Cizim")]
        [Tooltip("Zeminin ustunde, birliklerin altinda olmali.")]
        public int sortingOrder = 2;

        public int craterSortingOrder = 1;

        private readonly Dictionary<int, SpriteRenderer> standing = new Dictionary<int, SpriteRenderer>();
        private readonly List<int> tracked = new List<int>();
        private Transform root;

        // 3D yolu (ArtLibrary.tree/rock/crater/mountainPrefabs): hucre -> model.
        private readonly Dictionary<int, Transform> standing3D = new Dictionary<int, Transform>();

        private static GameObject Pick(GameObject[] list, int cell)
        {
            if (list == null || list.Length == 0) return null;
            unchecked
            {
                uint h = (uint)cell * 2654435761u;
                h ^= h >> 13;
                return list[(int)(h % (uint)list.Length)];
            }
        }

        /// <summary>
        /// Prefab'i hucreye koyar. Mantik koku z=0'da; yukseklik YALNIZCA
        /// gorsel cocukta. Boyut modelin kendi sinirlarindan hucreye oturtulur
        /// (dosya adina/olcegine bagimli degil).
        /// </summary>
        private Transform Create3D(string name, int cell, GameObject prefab, float scale, bool fit, float turn = 360f)
        {
            return Create3DAt(name, cell, world.Space.CellToWorld(cell), prefab, scale, fit, turn);
        }

        private Transform Create3DAt(string name, int cell, Vector2 pos, GameObject prefab, float scale, bool fit, float turn = 360f)
        {
            var go = new GameObject(name + " " + cell);
            go.transform.SetParent(root, false);
            go.transform.position = pos;

            GameObject model = View3D.Attach(prefab, go.transform, "Model");
            if (ArtLibrary.Instance != null) ArtLibrary.Instance.ApplyTheme(model);
            float cellSize = world.Space.CellSize;
            float k = cellSize * scale;
            if (fit)
            {
                var rs = model.GetComponentsInChildren<Renderer>();
                if (rs.Length > 0)
                {
                    Bounds b = rs[0].bounds;
                    for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                    float w = Mathf.Max(b.size.x, b.size.y);
                    if (w > 0.0001f) k = cellSize * scale / w * Mathf.Min(1f, w / cellSize + 0.01f) * (w / Mathf.Min(w, cellSize));
                }
            }
            go.transform.localScale = new Vector3(k, k, k);
            go.transform.rotation = Quaternion.Euler(0f, 0f,
                (((uint)cell * 97u % 360u) / 360f - (turn < 360f ? 0.5f : 0f)) * turn);

            float ground = world.Heights != null ? world.Heights.HeightAt(pos.x, pos.y) : 0f;
            model.transform.localPosition = new Vector3(0f, 0f, -ground / Mathf.Max(0.0001f, k));
            return go.transform;
        }

        // --- Ayakta ortu: GPU instancing --------------------------------------
        // Her kaya/agac ayri draw call'di (golge gecidi dahil iki katina cikar).
        // Ayni mesh+malzeme tek RenderMeshInstanced cagrisiyla cizilir; GO ve
        // Renderer'lar yerinde kalir (konum/olcek/hasar kuculmesi icin) ama
        // kapali: cizimi biz yapariz. Instancing desteklenmezse Renderer acik kalir.
        private sealed class InstGroup
        {
            public Mesh mesh;
            public Material material;
            public readonly List<Transform> items = new List<Transform>();
            public Matrix4x4[] buffer = new Matrix4x4[64];
        }

        private readonly Dictionary<Mesh, InstGroup> groups = new Dictionary<Mesh, InstGroup>();
        private readonly Dictionary<Transform, InstGroup> groupOf = new Dictionary<Transform, InstGroup>();
        private readonly Dictionary<Transform, Transform> meshTransform = new Dictionary<Transform, Transform>();
        private readonly Plane[] frustum = new Plane[6];

        private void RegisterInstanced(Transform scenery)
        {
            if (!SystemInfo.supportsInstancing) return;
            var rend = scenery.GetComponentInChildren<MeshRenderer>();
            var mf = scenery.GetComponentInChildren<MeshFilter>();
            if (rend == null || mf == null || mf.sharedMesh == null || rend.sharedMaterial == null) return;
            if (!rend.sharedMaterial.enableInstancing) return;

            InstGroup g;
            if (!groups.TryGetValue(mf.sharedMesh, out g) || g.material != rend.sharedMaterial)
            {
                g = new InstGroup { mesh = mf.sharedMesh, material = rend.sharedMaterial };
                groups[mf.sharedMesh] = g;
            }
            g.items.Add(rend.transform);
            groupOf[scenery] = g;
            meshTransform[scenery] = rend.transform;
            rend.enabled = false;
        }

        private void UnregisterInstanced(Transform scenery)
        {
            InstGroup g;
            Transform mt;
            if (!groupOf.TryGetValue(scenery, out g)) return;
            if (meshTransform.TryGetValue(scenery, out mt)) g.items.Remove(mt);
            groupOf.Remove(scenery);
            meshTransform.Remove(scenery);
        }

        // Hic kimildamayan sus (dekor, cit, tarla, etek tepeleri): matris bir kez
        // hesaplanir. Static batching telefonda ve sahne ikinci kez acildiginda
        // tutmuyordu: 127 parca = 127 cagri + golge.
        private struct Still { public Matrix4x4 m; public Vector3 c; public float r; }
        private sealed class StillGroup
        {
            public Mesh mesh; public Material material; public bool shadow;
            public readonly List<Still> items = new List<Still>();
            public Matrix4x4[] buffer;
        }
        private readonly List<StillGroup> stills = new List<StillGroup>();

        /// <summary>Kokun altindaki butun modelleri toplu cizime alir; alinamazsa eski yola duser.</summary>
        private void Bake(Transform parent)
        {
            if (!SystemInfo.supportsInstancing) { StaticBatchingUtility.Combine(parent.gameObject); return; }
            foreach (MeshRenderer rend in parent.GetComponentsInChildren<MeshRenderer>())
            {
                var mf = rend.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || rend.sharedMaterials.Length != 1 || rend.sharedMaterial == null || !rend.sharedMaterial.enableInstancing) continue;
                bool shadow = rend.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off;
                StillGroup g = null;
                for (int i = 0; i < stills.Count; i++)
                    if (stills[i].mesh == mf.sharedMesh && stills[i].material == rend.sharedMaterial && stills[i].shadow == shadow) { g = stills[i]; break; }
                if (g == null) { g = new StillGroup { mesh = mf.sharedMesh, material = rend.sharedMaterial, shadow = shadow }; stills.Add(g); }
                Bounds b = rend.bounds;
                g.items.Add(new Still { m = rend.transform.localToWorldMatrix, c = b.center, r = b.extents.magnitude + (shadow ? 2.5f : 0.2f) });
                g.buffer = null;
                rend.enabled = false;
            }
        }

        private void DrawStills()
        {
            for (int s = 0; s < stills.Count; s++)
            {
                StillGroup g = stills[s];
                if (g.buffer == null) g.buffer = new Matrix4x4[g.items.Count];
                int n = 0;
                for (int i = 0; i < g.items.Count; i++)
                {
                    Still it = g.items[i];
                    bool visible = true;
                    for (int p = 0; p < 6; p++)
                        if (frustum[p].GetDistanceToPoint(it.c) < -it.r) { visible = false; break; }
                    if (visible) g.buffer[n++] = it.m;
                }
                if (n == 0) continue;
                var rp = new RenderParams(g.material)
                {
                    shadowCastingMode = g.shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off,
                    receiveShadows = true, layer = gameObject.layer
                };
                Graphics.RenderMeshInstanced(rp, g.mesh, 0, g.buffer, n);
            }
        }

        private void DrawInstanced()
        {
            if (groups.Count == 0 && stills.Count == 0) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            GeometryUtility.CalculateFrustumPlanes(cam, frustum);
            DrawStills();

            foreach (var kv in groups)
            {
                InstGroup g = kv.Value;
                if (g.items.Count == 0) continue;
                if (g.buffer.Length < g.items.Count) g.buffer = new Matrix4x4[g.items.Count + 32];

                int n = 0;
                float r = g.mesh.bounds.extents.magnitude;
                for (int i = 0; i < g.items.Count; i++)
                {
                    Transform t = g.items[i];
                    if (t == null) continue;
                    Vector3 c = t.TransformPoint(g.mesh.bounds.center);
                    float rad = r * t.lossyScale.x + 2.5f;
                    bool visible = true;
                    for (int p = 0; p < 6; p++)
                        if (frustum[p].GetDistanceToPoint(c) < -rad) { visible = false; break; }
                    if (!visible) continue;
                    g.buffer[n++] = t.localToWorldMatrix;
                }
                if (n == 0) continue;

                var rp = new RenderParams(g.material)
                {
                    shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On,
                    receiveShadows = true,
                    layer = gameObject.layer
                };
                Graphics.RenderMeshInstanced(rp, g.mesh, 0, g.buffer, n);
            }
        }

        private bool Has3D(GameObject[] a) { return a != null && a.Length > 0 && a[0] != null; }

        private void Awake()
        {
            if (world == null) world = FindFirstObjectByType<Battlefield>();
            if (world == null) return;

            world.WorldRebuilt += Rebuild;
            world.SceneryCleared += OnCleared;

            if (world.Grid != null) Rebuild();
        }

        private void OnDestroy()
        {
            if (world == null) return;

            world.WorldRebuilt -= Rebuild;
            world.SceneryCleared -= OnCleared;
        }

        /// <summary>Can azaldikca ortuyu karart ve kucult. Yalnizca kozmetik.</summary>
        private void Update()
        {
            if (world == null || world.Scenery == null) return;

            DrawInstanced();
            if (tracked.Count == 0) return;

            for (int i = 0; i < tracked.Count; i++)
            {
                int cell = tracked[i];
                Transform t3;
                if (standing3D.TryGetValue(cell, out t3))
                {
                    if (t3 == null) continue;
                    float h3 = world.Scenery.HealthFraction(cell);
                    if (h3 >= 0.999f) continue;
                    float baseK = t3.GetComponent<SceneryScale3D>().baseScale;
                    float k3 = baseK * (1f - damageShrink * (1f - h3));
                    t3.localScale = new Vector3(k3, k3, k3);
                    continue;
                }
                SpriteRenderer renderer;
                if (!standing.TryGetValue(cell, out renderer) || renderer == null) continue;

                float health = world.Scenery.HealthFraction(cell);
                if (health >= 0.999f) continue;

                Color tint = BaseTint(world.Scenery.KindAt(cell));
                // Tamamen karartma: yikilmak uzere olan ortu hala okunabilmeli.
                float shade = 0.45f + 0.55f * health;
                renderer.color = new Color(tint.r * shade, tint.g * shade, tint.b * shade, 1f);

                float scale = sceneryScale * (1f - damageShrink * (1f - health));
                SetSize(renderer, scale);
            }
        }

        /// <summary>Harita yeniden uretildi: butun ortuyu bastan ciz.</summary>
        private void Rebuild()
        {
            ClearAll();

            if (world == null || world.Scenery == null || world.Space == null) return;

            root = new GameObject("Scenery").transform;
            root.SetParent(transform, false);

            IReadOnlyList<int> cells = world.Scenery.Occupied;
            for (int i = 0; i < cells.Count; i++)
                Spawn(cells[i]);

            SpawnMountains();
            SpawnDecor();
            SpawnRoadworks();
        }

        /// <summary>
        /// Yikilmaz dekor (3D dunya spec'i, dekor): serit uzerine cimen tutami /
        /// cicek / cali, gecilemez bolgenin kenarina ucurum. Hepsi kozmetik,
        /// deterministik (hucre hash'i), tek parcada birlestirilir (statik
        /// batching: birkac draw call). Tutamlar hucrenin KOSESINE konur ki
        /// kule kurulunca ustune binmesinler; kule ortada durur.
        /// </summary>
        private void SpawnDecor()
        {
            ArtLibrary art = ArtLibrary.Instance;
            if (art == null || world.Grid == null) return;
            bool small = Has3D(art.grassPrefabs) || Has3D(art.flowerPrefabs) || Has3D(art.bushPrefabs);
            bool cliffs = Has3D(art.cliffPrefabs);
            if (!small && !cliffs) return;

            var droot = new GameObject("Decor3D").transform;
            droot.SetParent(root, false);
            var keep = root;
            root = droot;

            BattleGrid grid = world.Grid;
            float cellSize = world.Space.CellSize;

            for (int i = 0; i < grid.CellCount; i++)
            {
                CellKind kind = grid.Get(i);
                uint h = (uint)(i + 1) * 2246822519u;
                h ^= h >> 15; h *= 2654435761u; h ^= h >> 13;
                float roll = (h % 1000u) / 1000f;

                if (kind == CellKind.BuildStrip && small)
                {
                    if (HomeBaseView.IsReservedCell(world, i)) continue;
                    if (world.Scenery != null && world.Scenery.IsStanding(i)) continue;
                    if (roll > decorChance) continue;

                    // Koseye it: hash'in baska bitleriyle yon secilir.
                    float sx = ((h >> 5) & 1u) == 0u ? -1f : 1f;
                    float sy = ((h >> 6) & 1u) == 0u ? -1f : 1f;

                    float pick = ((h >> 8) % 100u) / 100f;
                    GameObject[] list = pick < 0.45f ? art.grassPrefabs
                                      : pick < 0.80f ? art.flowerPrefabs : art.bushPrefabs;
                    if (!Has3D(list)) list = Has3D(art.grassPrefabs) ? art.grassPrefabs : art.flowerPrefabs;
                    if (!Has3D(list)) continue;

                    Transform t = Create3D("Decor", i, Pick(list, i + (int)(h >> 11)), 1f, false);
                    t.position += new Vector3(sx * 0.36f * cellSize, sy * 0.36f * cellSize, 0f);
                    continue;
                }

                if (kind == CellKind.Blocked && cliffs && !Has3D(art.obstaclePrefabs) && roll < cliffChance && TouchesPlayable(i))
                {
                    Create3D("Cliff", i, Pick(art.cliffPrefabs, i), cliffScale, false);
                }
            }

            if (cliffs && Has3D(art.obstaclePrefabs)) SpawnFences(art);

            root = keep;
            Bake(droot);
        }

        /// <summary>Tarla siniri: haritanin iki yanina ahsap cit, arada bosluk ve tabela.</summary>
        private void SpawnFences(ArtLibrary art)
        {
            BattleGrid grid = world.Grid;
            float cs = world.Space.CellSize;
            GameObject fence = art.cliffPrefabs[0];
            GameObject sign = art.cliffPrefabs[art.cliffPrefabs.Length - 1];
            for (int s = 0; s < 2; s++)
            {
                for (int y = 2; y < grid.Height - 1; y++)
                {
                    // Yan yuvanin agzina ve nehre cit cekilmez.
                    int edge = grid.Index(s == 0 ? 0 : grid.Width - 1, y);
                    if (grid.IsWalkable(edge) || grid.Get(edge) == CellKind.Water) continue;
                    uint h = (uint)(y * 2 + s + 7) * 2246822519u; h ^= h >> 15; h *= 2654435761u; h ^= h >> 13;
                    if (h % 5u == 0u) continue;
                    Vector2 c = world.Space.CellToWorld(grid.Index(s == 0 ? 0 : grid.Width - 1, y));
                    c.x += (s == 0 ? -0.62f : 0.62f) * cs;
                    bool post = h % 11u == 1u;
                    Transform t = Create3DAt("Fence", y * 2 + s, c, post ? sign : fence, 1f, false, 0f);
                    if (!post) t.rotation = Quaternion.Euler(0f, 0f, 90f + (h % 9u) - 4f);
                }
            }
        }

        private bool TouchesPlayable(int cell)
        {
            BattleGrid grid = world.Grid;
            int x = grid.X(cell), y = grid.Y(cell);
            for (int d = 0; d < 4; d++)
            {
                int nx = x + (d == 0 ? 1 : d == 1 ? -1 : 0);
                int ny = y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                if (!grid.InBounds(nx, ny)) continue;
                CellKind k = grid.Get(grid.Index(nx, ny));
                if (k == CellKind.Corridor || k == CellKind.BuildStrip) return true;
            }
            return false;
        }

        /// <summary>
        /// Gecilemez (Blocked) hucrelere sabit dag/kaya dekoru koyar.
        /// Kullanicinin "ortam/dag" istegi - Scenery (kaya/agac) sisteminden
        /// AYRI: hasar almaz, yikilmaz, sadece haritanin gecilemez kismini
        /// gorsel olarak zenginlestirir.
        /// </summary>
        private void SpawnMountains()
        {
            if (world.Grid == null) return;

            ArtLibrary art = ArtLibrary.Instance;
            if (art != null && Has3D(art.mountainPrefabs))
            {
                var mroot = new GameObject("Mountains3D").transform;
                mroot.SetParent(root, false);
                var keep = root;
                root = mroot;
                for (int i = 0; i < world.Grid.CellCount; i++)
                {
                    // Yikilamayan her sey DOGADIR; koy yapilari Spawn'da, yikilabilir.
                    if (world.Grid.Get(i) != CellKind.Blocked || world.Planned) continue;
                    Create3D("Mountain", i, Pick(art.mountainPrefabs, i), mountainScale, false);
                }
                if (world.Planned && Has3D(art.farmPrefabs)) SpawnFarms(art);
                SpawnSkirtMountains(art);
                root = keep;
                Bake(mroot);
                return;
            }

            if (mountainSprite == null) return;

            for (int i = 0; i < world.Grid.CellCount; i++)
            {
                if (world.Grid.Get(i) != CellKind.Blocked) continue;

                Create("Mountain", i, mountainSprite, Color.white,
                       mountainScale, mountainSortingOrder);
            }
        }

        /// <summary>
        /// Harita kenarinin DISINA (etek) buyuk daglar koyar: dag orada durur,
        /// kurulum seridi ve koridorlar temiz okunur. Hucre disi oldugu icin
        /// oyun mantigina dokunmaz.
        /// </summary>
        /// <summary>Koyun iki yanindaki tarlalar: 2x2 hucrelik kareler, harita disina da tasar.</summary>
        private void SpawnFarms(ArtLibrary art)
        {
            BattleGrid grid = world.Grid;
            float cs = world.Space.CellSize;
            Vector2 o = world.Space.CellToWorld(0);
            for (int by = -2; by <= 1; by++)
                for (int bx = -2; bx < grid.Width / 2 + 2; bx++)
                {
                    bool inside = bx >= 0 && bx < grid.Width / 2 && by >= 0;
                    if (inside && (by > 0 || grid.Get(grid.Index(bx * 2, 0)) != CellKind.Blocked)) continue;
                    int mid = grid.Width / 4;
                    if (Mathf.Abs(bx - mid) <= (by >= -1 ? 1 : 0)) continue;       // koyun onu ve avlusu acik
                    uint h = (uint)((bx + 9) * 73 + (by + 5) * 151 + world.TerrainSeed) * 2246822519u; h ^= h >> 15;
                    if (h % 5u == 0u) continue;                                     // nadas
                    Vector2 c = o + new Vector2(bx * 2 + 0.5f, by * 2 + 0.5f) * cs;
                    Create3DAt("Farm", (bx + 9) * 40 + by + 5, c, art.farmPrefabs[(int)((h >> 7) % (uint)art.farmPrefabs.Length)], 0.94f, false, 0f);
                }
        }

        /// <summary>Kopruler ve yuvalar (sel kopruyu goturdugunde gizlenir).</summary>
        private void SpawnRoadworks()
        {
            ArtLibrary art = ArtLibrary.Instance;
            BattleGrid grid = world.Grid;
            if (art == null || !world.Planned) return;
            float cs = world.Space.CellSize;
            if (art.bridgePrefab != null)
                for (int y = 0; y + 1 < grid.Height; y += 2)
                    for (int x = 0; x + 1 < grid.Width; x += 2)
                    {
                        int cell = grid.Index(x, y);
                        if (!grid.IsBridge(cell)) continue;
                        bool across = x > 1 && grid.IsWalkable(grid.Index(x - 1, y));
                        Transform t = Create3DAt("Bridge", cell, world.Space.CellToWorld(cell) + Vector2.one * 0.5f * cs, art.bridgePrefab, 1f, false, 0f);
                        t.GetChild(0).localPosition = Vector3.zero;                  // guverte yuksekligi modelin icinde
                        if (across) t.rotation = Quaternion.Euler(0f, 0f, 90f);
                        bridges[cell] = t.gameObject;
                    }
            if (art.nestPrefab == null) return;
            for (int g = 0; g < world.Gates.Count; g++)
            {
                Vector2 c = world.GateWorld(g), way = world.GateOut(g);
                Transform t = Create3DAt("Nest", 700 + g, c + way * 0.75f * cs, art.nestPrefab, 1f, false, 0f);
                t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg - 90f);
            }
        }

        private readonly Dictionary<int, SceneryKind> kinds = new Dictionary<int, SceneryKind>();
        private readonly Dictionary<int, GameObject> bridges = new Dictionary<int, GameObject>();

        /// <summary>Sel: bu hucredeki kopru parcasini goster / gizle. Kopru yoksa false.</summary>
        public bool ShowBridge(int cell, bool visible)
        {
            GameObject b;
            if (!bridges.TryGetValue(cell, out b) || b == null) return false;
            b.SetActive(visible);
            return true;
        }

        private void SpawnSkirtMountains(ArtLibrary art)
        {
            BattleGrid grid = world.Grid;
            float cs = world.Space.CellSize;
            Vector2 o = world.Space.CellToWorld(grid.Index(0, 0));
            Vector2 dx = world.Space.CellToWorld(grid.Index(1, 0)) - o;
            Vector2 dy = world.Space.CellToWorld(grid.Index(0, 1)) - o;

            int salt = 100000;
            for (int ring = 0; ring < skirtRings; ring++)
            {
                float off = 1.6f + ring * 1.9f;
                // Sinir cevresinde dolas: x=-off..W-1+off, y=-off..H-1+off kenarlari.
                float x0 = -off, x1 = grid.Width - 1 + off;
                float y0 = -off, y1 = grid.Height - 1 + off;
                float step = 1.9f;
                for (float x = x0; x <= x1 + 0.01f; x += step)
                {
                    salt++; // alt kenar (us/kamera onu) bos kalir
                    SkirtOne(art, o, dx, dy, x, y1, salt++);
                }
                for (float y = y0 + step * 0.5f; y < y1 - 0.01f; y += step)
                {
                    SkirtOne(art, o, dx, dy, x0, y, salt++);
                    SkirtOne(art, o, dx, dy, x1, y, salt++);
                }
            }
        }

        private void SkirtOne(ArtLibrary art, Vector2 o, Vector2 dx, Vector2 dy, float x, float y, int salt)
        {
            uint h = (uint)salt * 2246822519u; h ^= h >> 15; h *= 2654435761u; h ^= h >> 13;
            // Hafif oynat: duz sira gibi durmasin.
            float jx = (((h >> 3) % 100u) / 100f - 0.5f) * 0.9f;
            float jy = (((h >> 10) % 100u) / 100f - 0.5f) * 0.9f;
            float sc = skirtScale * (0.85f + ((h >> 17) % 40u) / 100f);
            Vector2 pos = o + dx * (x + jx) + dy * (y + jy);
            // Yuva agzi ve nehir vadisi acik kalir; koyun iki yani tarladir.
            float cs = world.Space.CellSize;
            for (int g = 0; g < world.Gates.Count; g++)
                if ((world.GateWorld(g) - pos).magnitude < 2.6f * cs) return;
            BattleGrid grid = world.Grid;
            int ex = Mathf.Clamp(Mathf.RoundToInt(x + jx), 0, grid.Width - 1), ey = Mathf.Clamp(Mathf.RoundToInt(y + jy), 0, grid.Height - 1);
            for (int k = -1; k <= 1; k++)
            {
                int nx = x < 0 || x > grid.Width - 1 ? ex : Mathf.Clamp(ex + k, 0, grid.Width - 1);
                int ny = nx == ex ? Mathf.Clamp(ey + k, 0, grid.Height - 1) : ey;
                if (grid.Get(grid.Index(nx, ny)) == CellKind.Water) return;
            }
            if (world.Planned && y < 5f) return;
            Create3DAt("Skirt", salt, pos, Pick(art.mountainPrefabs, salt), sc, false, 40f);
        }

        private void Spawn(int cell)
        {
            SceneryKind kind = world.Scenery.KindAt(cell);
            if (kind == SceneryKind.None) return;
            kinds[cell] = kind;

            bool isRock = kind == SceneryKind.Rock, isHouse = kind == SceneryKind.House;

            ArtLibrary art = ArtLibrary.Instance;
            GameObject[] list = art == null ? null : (isHouse ? art.obstaclePrefabs : isRock ? art.rockPrefabs : art.treePrefabs);
            if (Has3D(list))
            {
                Transform t = Create3D(isHouse ? "House" : isRock ? "Rock" : "Tree", cell, Pick(list, cell),
                                       isHouse ? obstacleScale : sceneryScale, false, isHouse ? 30f : 360f);
                t.gameObject.AddComponent<SceneryScale3D>().baseScale = t.localScale.x;
                RegisterInstanced(t);
                standing3D[cell] = t;
                tracked.Add(cell);
                return;
            }

            Sprite small = isRock ? rockSprite : treeSprite;
            Sprite large = isRock ? rockSpriteLarge : treeSpriteLarge;
            Sprite sprite = UseLargeVariant(cell, large) ? large : small;

            var renderer = Create(
                isRock ? "Rock" : "Tree",
                cell, sprite, BaseTint(kind), sceneryScale, sortingOrder);

            standing[cell] = renderer;
            tracked.Add(cell);
        }

        /// <summary>
        /// Deterministik sozde-rastgele: ayni hucre her uretimde ayni sonucu
        /// verir (kaydedilebilir/tekrarlanabilir gorsel), gercek Random
        /// state'ini bozmaz. large sprite atanmamissa hep false doner.
        /// </summary>
        private bool UseLargeVariant(int cell, Sprite large)
        {
            if (large == null || largeVariantChance <= 0f) return false;

            unchecked
            {
                uint h = (uint)cell * 2654435761u;
                h ^= h >> 15;
                float frac = (h % 10000u) / 10000f;
                return frac < largeVariantChance;
            }
        }

        /// <summary>Ortu yikildi: gorseli kaldir, yerine cukur birak.</summary>
        private void OnCleared(int cell)
        {
            SceneryKind fallen;
            if (!kinds.TryGetValue(cell, out fallen)) fallen = SceneryKind.Tree;
            Transform t3;
            if (standing3D.TryGetValue(cell, out t3))
            {
                if (t3 != null)
                {
                    Blast.Collapse(world.Space.CellToWorld(cell), fallen);
                    UnregisterInstanced(t3);
                    Destroy(t3.gameObject);
                }
                standing3D.Remove(cell);
                tracked.Remove(cell);
                ArtLibrary art = ArtLibrary.Instance;
                if (root != null && art != null && Has3D(art.craterPrefabs) && !HomeBaseView.IsReservedCell(world, cell))
                    Create3D("Crater", cell, Pick(art.craterPrefabs, cell), craterScale, false);
                return;
            }

            SpriteRenderer renderer;
            if (standing.TryGetValue(cell, out renderer))
            {
                if (renderer != null) Destroy(renderer.gameObject);
                standing.Remove(cell);
                tracked.Remove(cell);
            }

            if (root == null) return;

            Create("Crater", cell, craterSprite, craterTint, craterScale, craterSortingOrder);
        }

        private SpriteRenderer Create(
            string name, int cell, Sprite sprite, Color tint, float scale, int order)
        {
            var go = new GameObject(name + " " + cell);
            go.transform.SetParent(root, false);
            go.transform.position = world.Space.CellToWorld(cell);

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite != null ? sprite : PrimitiveSprites.Circle();
            renderer.color = tint;
            renderer.sortingOrder = order;

            SetSize(renderer, scale);
            return renderer;
        }

        /// <summary>
        /// Sprite'i hucre boyutuna oturtur. Sprite'in kendi piksel yogunlugu
        /// bilinmedigi icin dunya boyutundan geri hesaplanir; boylece Blender'dan
        /// gelen farkli cozunurlukteki gorseller ayni boyu tutar.
        /// </summary>
        private void SetSize(SpriteRenderer renderer, float scale)
        {
            if (renderer.sprite == null) return;

            Vector2 size = renderer.sprite.bounds.size;
            if (size.x <= 0.0001f || size.y <= 0.0001f) return;

            float target = world.Space.CellSize * scale;
            renderer.transform.localScale = new Vector3(target / size.x, target / size.y, 1f);
        }

        /// <summary>
        /// Tema aktifse (ArtLibrary.theme == Snow) kar renklerine duser,
        /// aksi halde mevcut varsayilan tint alanlari kullanilir - Default
        /// tema mevcut davranisla BIREBIR aynidir (3 Eylul gece plani,
        /// FAZ 1 harita temasi maddesi).
        /// </summary>
        private Color BaseTint(SceneryKind kind)
        {
            ArtLibrary art = ArtLibrary.Instance;
            if (art != null && art.theme == SceneryTheme.Snow)
                return kind == SceneryKind.Rock ? art.snowRockTint : art.snowTreeTint;

            return kind == SceneryKind.Rock ? rockTint : treeTint;
        }

        private void ClearAll()
        {
            standing.Clear();
            standing3D.Clear();
            kinds.Clear();
            bridges.Clear();
            groups.Clear();
            stills.Clear();
            tracked.Clear();

            if (root != null) Destroy(root.gameObject);
            root = null;
        }
    }
}

namespace Frontline.Runtime
{
    /// <summary>3D ortunun taban olcegi (hasarla kuculmek icin).</summary>
    public sealed class SceneryScale3D : UnityEngine.MonoBehaviour
    {
        public float baseScale = 1f;
    }
}
