using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Frontline.Core;

namespace Frontline.Runtime
{
    /// <summary>
    /// Havanin gorunen ve isitilen yarisi: mevsim isigi, yagmur, sis, firtina,
    /// ruzgar, sicak, tipi, sel ve heyelan. Kurallar Core/Levels/Nature'da;
    /// burada yalniz yildirimin HASARI verilir (simulatorle ayni sabitler).
    /// Parcaciklar tek ParticleSystem, kameranin baktigi yere tasinir.
    /// </summary>
    public sealed class NatureView : MonoBehaviour
    {
        private Battlefield world;
        private UnitSpawner spawner;
        private RunController run;
        private Light sun;
        private Camera cam;
        private ParticleSystem air, fall, mist;
        private AudioSource loop;
        private LineRenderer bolt;

        private Color baseSun, baseFog, sunNow, fogNow;
        private float basePower, powerNow, flash, bolted, nextBolt;
        private Vector3 baseDir;
        private NatureKind kind;
        private readonly List<GameObject> props = new List<GameObject>();
        private readonly List<int> hiddenBridges = new List<int>();
        private SceneryView scenery;

        /// <summary>Sis / yagmur gorusu ne kadar kisaltir (MapCamera okur). 1 = acik hava.</summary>
        public static float Haze { get; private set; } = 1f;
        private float hazeWant = 1f;

        private void Start()
        {
            run = GetComponent<RunController>();
            world = run != null ? run.world : FindFirstObjectByType<Battlefield>();
            spawner = FindFirstObjectByType<UnitSpawner>();
            scenery = FindFirstObjectByType<SceneryView>();
            cam = Camera.main;
            foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) sun = l;
            Haze = 1f;
            Season();
            if (world != null) { world.WavePrepared += OnPrepared; world.NatureEnded += OnEnded; }
        }

        private void OnDestroy()
        {
            Haze = 1f;
            if (world != null) { world.WavePrepared -= OnPrepared; world.NatureEnded -= OnEnded; }
        }

        // ------------------------------------------------------------- mevsim

        private void Season()
        {
            ArtLibrary art = ArtLibrary.Instance;
            SceneryTheme theme = art != null ? art.theme : SceneryTheme.Default;
            baseSun = sun != null ? sun.color : Color.white;
            basePower = sun != null ? sun.intensity : 1f;
            baseFog = RenderSettings.fogColor;
            if (theme == SceneryTheme.Autumn) { baseSun = new Color(1f, 0.86f, 0.66f); baseFog = new Color(0.90f, 0.76f, 0.56f); }
            else if (theme == SceneryTheme.Snow) { baseSun = new Color(0.93f, 0.96f, 1f); baseFog = new Color(0.84f, 0.89f, 0.94f); }
            else if (theme == SceneryTheme.Night) { baseSun = new Color(0.56f, 0.68f, 1f); basePower *= 0.78f; baseFog = new Color(0.13f, 0.18f, 0.31f); }
            sunNow = baseSun; fogNow = baseFog; powerNow = basePower;
            Apply();

            Material m = art != null ? art.particleMaterial : null;
            if (m == null || cam == null) return;
            if (theme == SceneryTheme.Autumn)
                air = Drift("Yaprak", m, 3, 26, 5f, 0.11f, 0.17f, new Color(0.85f, 0.45f, 0.18f), new Color(0.93f, 0.72f, 0.25f), new Vector3(0.7f, -0.25f, 0.75f), 0.8f);
            else if (theme == SceneryTheme.Snow)
                air = Drift("Kar", m, 4, 70, 14f, 0.08f, 0.15f, Color.white, Color.white, new Vector3(0.35f, -0.2f, 1.0f), 0.4f);
            else if (theme == SceneryTheme.Night)
            {
                air = Drift("AtesBocegi", m, 4, 34, 7f, 0.13f, 0.22f, new Color(1f, 0.93f, 0.45f), new Color(0.75f, 1f, 0.45f), Vector3.zero, 0.9f);
                Lamp(world.BaseAnchor + Vector2.up * BaseGateGeometry.CenterUp * world.Space.CellSize, 7f);
            }
            else
                air = Drift("Polen", m, 4, 22, 3.5f, 0.05f, 0.09f, new Color(1f, 0.98f, 0.82f), Color.white, new Vector3(0.35f, 0.1f, 0f), 0.6f);
            air.transform.SetParent(transform, false);
        }

        /// <summary>Gecede koyun isigi: tek yumusak ates rengi hale.</summary>
        private void Lamp(Vector2 at, float size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(go.GetComponent<Collider>());
            go.name = "KoyIsigi";
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(at.x, at.y, -0.10f);
            go.transform.localScale = Vector3.one * size;
            var mesh = Instantiate(go.GetComponent<MeshFilter>().sharedMesh);
            var c = new Color(1f, 0.70f, 0.30f, 0.34f);
            mesh.colors = new[] { c, c, c, c };
            go.GetComponent<MeshFilter>().mesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = Blast.Shaped(ArtLibrary.Instance.particleMaterial, 4);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.sortingOrder = 1;
        }

        private ParticleSystem Drift(string label, Material m, int shape, int max, float rate, float s0, float s1,
                                     Color a, Color b, Vector3 velocity, float wander, float life = 6f)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life * 1.2f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(s0, s1);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(18f, 26f, s1 > 3f ? 1f : 4f);
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(velocity.x - wander, velocity.x + wander);
            v.y = new ParticleSystem.MinMaxCurve(velocity.y - wander * 0.6f, velocity.y + wander * 0.6f);
            v.z = new ParticleSystem.MinMaxCurve(velocity.z * 0.8f - wander * 0.1f, velocity.z * 1.2f + wander * 0.1f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.18f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Blast.Shaped(m, shape);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortingOrder = 40;
            r.maxParticleSize = 3f;
            ps.Play();
            return ps;
        }

        // ------------------------------------------------------------- olaylar

        private void OnPrepared(int wave)
        {
            kind = world.Nature.Kind;
            nextBolt = NatureWave.LightningSeconds;
            Material m = ArtLibrary.Instance != null ? ArtLibrary.Instance.particleMaterial : null;
            if (kind == NatureKind.None || m == null) return;
            Stop(ref fall); Stop(ref mist);

            switch (kind)
            {
                case NatureKind.Rain:
                case NatureKind.Storm:
                case NatureKind.Flood:
                    fall = Drift("Yagmur", m, 2, 420, 520f, 0.045f, 0.07f, new Color(0.80f, 0.90f, 1f, 0.55f), new Color(0.90f, 0.96f, 1f, 0.75f),
                                 new Vector3(kind == NatureKind.Storm ? 3.4f : 1.2f, 0f, 15f), 0.3f, 0.6f);
                    var r = fall.GetComponent<ParticleSystemRenderer>();
                    r.renderMode = ParticleSystemRenderMode.Stretch;
                    r.velocityScale = 0.045f; r.lengthScale = 2f;
                    Loop("rain_loop", 0.5f);
                    hazeWant = 0.75f;
                    break;
                case NatureKind.Fog:
                    mist = Drift("Sis", m, 4, 26, 5f, 6f, 10f, new Color(0.93f, 0.95f, 0.95f, 0.20f), new Color(0.86f, 0.90f, 0.92f, 0.30f), new Vector3(0.45f, 0.05f, 0f), 0.2f, 7f);
                    mist.transform.localPosition = new Vector3(0f, 0f, -1.4f);
                    Loop("wind_loop", 0.18f);
                    // Yere paralel: kameraya donuk buyuk parca zemini keser, sert cizgi birakir.
                    mist.GetComponent<ParticleSystemRenderer>().alignment = ParticleSystemRenderSpace.World;
                    hazeWant = 0.62f;
                    break;
                case NatureKind.Wind:
                    fall = Drift("Toz", m, 2, 110, 70f, 0.05f, 0.09f, new Color(0.98f, 0.94f, 0.82f, 0.5f), new Color(1f, 1f, 1f, 0.7f), new Vector3(1.5f, -9f, 0f), 1.2f, 1.4f);
                    var w = fall.GetComponent<ParticleSystemRenderer>();
                    w.renderMode = ParticleSystemRenderMode.Stretch;
                    w.velocityScale = 0.12f; w.lengthScale = 2f;
                    Loop("wind_loop", 0.5f);
                    break;
                case NatureKind.Heat:
                    mist = Drift("Sicak", m, 4, 24, 6f, 3f, 5.5f, new Color(1f, 0.86f, 0.45f, 0.20f), new Color(1f, 0.70f, 0.32f, 0.26f), new Vector3(0f, 0f, -0.7f), 0.25f, 4f);
                    mist.GetComponent<ParticleSystemRenderer>().alignment = ParticleSystemRenderSpace.World;
                    break;
                case NatureKind.Blizzard:
                    fall = Drift("Tipi", m, 4, 420, 190f, 0.09f, 0.22f, Color.white, new Color(0.9f, 0.95f, 1f), new Vector3(6.5f, -2.2f, 3.4f), 1.4f, 2.0f);
                    Loop("wind_loop", 0.6f);
                    hazeWant = 0.55f;
                    break;
                case NatureKind.Rockfall:
                    Loop("wind_loop", 0.2f);
                    break;
            }
            if (world.Nature.Closed != null) StartCoroutine(Close(world.Nature.Closed));
        }

        private IEnumerator Close(List<int> cells)
        {
            Vector2 c = Vector2.zero;
            foreach (int i in cells) c += world.Space.CellToWorld(i);
            c /= cells.Count;
            if (MapCamera.Instance != null) MapCamera.Instance.Glance(c, 2.4f);
            yield return new WaitForSeconds(0.7f);
            Frontline.Runtime.Audio.AudioManager.Instance.PlaySfx("collapse");
            ScreenShake.Kick(0.5f);
            if (kind == NatureKind.Flood)
            {
                foreach (int i in cells)
                    if (scenery != null && scenery.ShowBridge(i, false))
                    {
                        hiddenBridges.Add(i);
                        Blast.Splash((Vector3)(world.Space.CellToWorld(i) + Vector2.one * 0.5f * world.Space.CellSize), 1.5f);
                    }
                yield break;
            }
            ArtLibrary art = ArtLibrary.Instance;
            if (art.rockPrefabs == null || art.rockPrefabs.Length == 0) yield break;
            foreach (int i in cells)
            {
                GameObject rock = View3D.Attach(art.rockPrefabs[i % art.rockPrefabs.Length], transform, "Heyelan");
                art.ApplyTheme(rock);
                Vector2 p = world.Space.CellToWorld(i);
                rock.transform.localScale *= 0.95f + 0.25f * Random.value;
                rock.transform.rotation = Quaternion.Euler(0f, 0f, Random.value * 360f) * rock.transform.rotation;
                props.Add(rock);
                StartCoroutine(Drop(rock.transform, p, Random.value * 0.35f));
            }
        }

        private IEnumerator Drop(Transform rock, Vector2 p, float wait)
        {
            float ground = world.Heights.HeightAt(p.x, p.y);
            rock.position = new Vector3(p.x, p.y, -40f);
            yield return new WaitForSeconds(wait);
            for (float t = 0f; t < 1f && rock != null; t += Time.deltaTime / 0.45f)
            {
                rock.position = new Vector3(p.x, p.y, -ground - 7f * (1f - t * t));
                yield return null;
            }
            if (rock == null) yield break;
            rock.position = new Vector3(p.x, p.y, -ground);
            Blast.Boulder(p, 0.8f, false);
            ScreenShake.Kick(0.22f);
        }

        private void OnEnded(NatureWave old)
        {
            kind = NatureKind.None;
            hazeWant = 1f;
            Stop(ref fall); Stop(ref mist);
            if (loop != null) loop.Stop();
            foreach (int i in hiddenBridges) scenery.ShowBridge(i, true);
            hiddenBridges.Clear();
            foreach (GameObject g in props)
            {
                if (g == null) continue;
                Blast.Collapse(g.transform.position, SceneryKind.Rock);
                Destroy(g);
            }
            props.Clear();
        }

        private static void Stop(ref ParticleSystem ps)
        {
            if (ps == null) return;
            ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            Destroy(ps.gameObject, 8f);
            ps = null;
        }

        private void Loop(string clip, float volume)
        {
            if (loop == null) { loop = gameObject.AddComponent<AudioSource>(); loop.loop = true; loop.playOnAwake = false; }
            loop.clip = Resources.Load<AudioClip>("Audio/" + clip);
            loop.volume = volume;
            if (loop.clip != null && Frontline.Runtime.Audio.AudioManager.Instance.SfxOn) loop.Play();
        }

        // ------------------------------------------------------------- her kare

        private void Update()
        {
            if (world == null || cam == null) return;
            if (loop != null) loop.mute = !Frontline.Runtime.Audio.AudioManager.Instance.SfxOn;
            Vector2 look = MapCamera.Instance != null ? MapCamera.Instance.Focus : (Vector2)cam.transform.position;
            Follow(air, look, -2f); Follow(fall, look, -4f); Follow(mist, look, kind == NatureKind.Heat ? -0.4f : -1.4f);

            Color sunWant = baseSun, fogWant = baseFog;
            float powerWant = basePower;
            if (kind == NatureKind.Rain || kind == NatureKind.Flood) { sunWant = baseSun * new Color(0.80f, 0.87f, 0.96f); powerWant *= 0.86f; fogWant = Color.Lerp(baseFog, new Color(0.62f, 0.68f, 0.74f), 0.6f); }
            else if (kind == NatureKind.Storm) { sunWant = baseSun * new Color(0.68f, 0.76f, 0.95f); powerWant *= 0.70f; fogWant = Color.Lerp(baseFog, new Color(0.36f, 0.41f, 0.50f), 0.75f); }
            else if (kind == NatureKind.Fog) { sunWant = baseSun * new Color(0.93f, 0.96f, 0.98f); powerWant *= 0.92f; fogWant = Color.Lerp(baseFog, new Color(0.86f, 0.89f, 0.89f), 0.7f); }
            else if (kind == NatureKind.Heat) { sunWant = baseSun * new Color(1f, 0.93f, 0.74f); powerWant *= 1.16f; fogWant = Color.Lerp(baseFog, new Color(1f, 0.85f, 0.58f), 0.6f); }
            else if (kind == NatureKind.Blizzard) { sunWant = baseSun * new Color(0.88f, 0.94f, 1f); powerWant *= 0.9f; fogWant = Color.Lerp(baseFog, new Color(0.90f, 0.94f, 0.98f), 0.8f); }

            float k = 1f - Mathf.Exp(-Time.deltaTime * 1.6f);
            sunNow = Color.Lerp(sunNow, sunWant, k);
            fogNow = Color.Lerp(fogNow, fogWant, k);
            powerNow = Mathf.Lerp(powerNow, powerWant, k);
            Haze = Mathf.Lerp(Haze, hazeWant, k);
            flash = Mathf.Max(0f, flash - Time.deltaTime * 4f);
            Apply();

            if (bolt != null && bolt.enabled && Time.time > bolted) bolt.enabled = false;
            if (kind == NatureKind.Storm && world.ActiveUnits.Count > 0 && run.State == RunState.Running && (nextBolt -= Time.deltaTime) <= 0f)
            {
                nextBolt = NatureWave.LightningSeconds;
                Strike();
            }
        }

        private void Apply()
        {
            if (sun != null) { sun.color = Color.Lerp(sunNow, Color.white, flash * 0.7f); sun.intensity = powerNow + flash * 0.9f; }
            RenderSettings.fogColor = fogNow;
            if (cam != null) cam.backgroundColor = fogNow;
        }

        private static void Follow(ParticleSystem ps, Vector2 look, float z)
        {
            if (ps != null) ps.transform.position = new Vector3(look.x, look.y + 4f, z);
        }

        /// <summary>Yildirim: rastgele bir bocegin tepesine; cevresindekiler ve agaclar da nasibini alir.</summary>
        private void Strike()
        {
            UnitAgent target = world.ActiveUnits[Random.Range(0, world.ActiveUnits.Count)];
            Vector2 at = target.transform.position;
            float cell = world.Space.CellSize;
            Blast.Thunder(at);
            Bolt(at);
            flash = 1f;
            ScreenShake.Kick(0.35f);
            Frontline.Runtime.Audio.AudioManager.Instance.PlaySfx("thunder");
            TowerWeapon.DamageInRadius(world, at, NatureWave.LightningRadius * cell, run.HpForWave(run.CurrentWave) * NatureWave.LightningHpShare);

            int hit;
            if (!world.Space.WorldToCell(at, out hit)) return;
            int hx = world.Grid.X(hit), hy = world.Grid.Y(hit);
            for (int y = hy - 1; y <= hy + 1; y++)
                for (int x = hx - 1; x <= hx + 1; x++)
                {
                    if (!world.Grid.InBounds(x, y)) continue;
                    int c = world.Grid.Index(x, y);
                    if (world.Scenery.KindAt(c) == SceneryKind.Tree) world.DamageScenery(c, 9999f);
                }
        }

        private void Bolt(Vector2 at)
        {
            if (bolt == null)
            {
                bolt = new GameObject("Yildirim").AddComponent<LineRenderer>();
                bolt.transform.SetParent(transform, false);
                bolt.sharedMaterial = ArtLibrary.Instance.fxMaterial;
                bolt.widthCurve = new AnimationCurve(new Keyframe(0f, 0.20f), new Keyframe(1f, 0.07f));
                bolt.startColor = Color.white;
                bolt.endColor = new Color(0.75f, 0.88f, 1f);
                bolt.numCornerVertices = 0;
                bolt.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            const int n = 11;
            bolt.positionCount = n;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / (n - 1), spread = t * 1.5f * (i == 0 ? 0f : 1f);
                bolt.SetPosition(i, new Vector3(at.x + Random.Range(-spread, spread) * 0.45f, at.y + Random.Range(-0.2f, 0.2f) * t, -9f * t));
            }
            bolt.enabled = true;
            bolted = Time.time + 0.16f;
        }
    }
}
