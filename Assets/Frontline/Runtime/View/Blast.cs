using UnityEngine;
using Frontline.Core;

namespace Frontline.Runtime
{
    /// <summary>
    /// Butun patlama, toz, kivilcim ve parca efektleri. Efekt basina GameObject
    /// YOK: bicim basina TEK paylasilan ParticleSystem'e Emit edilir; ekranda ne
    /// kadar patlama olursa olsun en fazla alti cizim cagrisi olur (mobil butce).
    /// Dunya: zemin XY, yukari = -Z.
    /// </summary>
    public sealed class Blast : MonoBehaviour
    {
        private const float Gravity = 9f;
        private static Blast instance;
        private ParticleSystem fire, puff, ring, spark, chip, scorch, glow;

        private static readonly Color Smoke = new Color(0.36f, 0.32f, 0.31f);
        private static readonly Color Dust = new Color(0.80f, 0.68f, 0.50f);

        private static Blast I
        {
            get
            {
                if (instance != null) return instance;
                ArtLibrary art = ArtLibrary.Instance;
                if (art == null || art.particleMaterial == null) return null;
                instance = new GameObject("Blast").AddComponent<Blast>();
                instance.Build(art.particleMaterial);
                return instance;
            }
        }

        private void OnDestroy() { if (instance == this) instance = null; }

        private void Build(Material source)
        {
            fire = Make("Ates", source, 0, 160, ParticleSystemRenderSpace.View, 34);
            Curve(fire, 0.45f, 1f, 0.9f);
            Tint(fire, new Color(1f, 1f, 1f), new Color(1f, 0.62f, 0.34f), new Color(0.30f, 0.24f, 0.24f));
            puff = Make("Duman", source, 0, 260, ParticleSystemRenderSpace.View, 33);
            Curve(puff, 0.45f, 0.95f, 1.15f);
            Tint(puff, Color.white, new Color(0.93f, 0.92f, 0.92f), new Color(0.82f, 0.82f, 0.84f));
            ring = Make("Halka", source, 1, 40, ParticleSystemRenderSpace.World, 31);
            Curve(ring, 0.15f, 0.82f, 1f);
            Tint(ring, Color.white, Color.white, Color.white);
            spark = Make("Kivilcim", source, 2, 200, ParticleSystemRenderSpace.View, 36);
            Curve(spark, 1f, 0.8f, 0.15f);
            Tint(spark, Color.white, new Color(1f, 0.85f, 0.55f), new Color(1f, 0.45f, 0.25f));
            var sr = spark.GetComponent<ParticleSystemRenderer>();
            sr.renderMode = ParticleSystemRenderMode.Stretch;
            sr.velocityScale = 0.045f;
            sr.lengthScale = 1.6f;
            chip = Make("Parca", source, 3, 220, ParticleSystemRenderSpace.View, 35);
            Curve(chip, 1f, 1f, 0.6f);
            Tint(chip, Color.white, Color.white, new Color(0.9f, 0.9f, 0.9f));
            scorch = Make("Yanik", source, 4, 40, ParticleSystemRenderSpace.World, 1);
            Curve(scorch, 1f, 1f, 1f);
            Tint(scorch, Color.white, Color.white, Color.white);
            glow = Make("Parilti", source, 4, 60, ParticleSystemRenderSpace.View, 32);
            Curve(glow, 0.8f, 1f, 1.1f);
            Tint(glow, Color.white, Color.white, Color.white);

            Force(spark, 0.75f);
            Force(chip, 1f);
            Force(puff, -0.06f);
            Force(fire, -0.10f);
        }

        private ParticleSystem Make(string label, Material source, int shape, int max, ParticleSystemRenderSpace align, int order)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            main.playOnAwake = false;
            main.startSpeed = 0f;
            main.loop = true;
            ParticleSystem.EmissionModule em = ps.emission; em.enabled = false;
            ParticleSystem.ShapeModule sh = ps.shape; sh.enabled = false;
            ParticleSystem.LimitVelocityOverLifetimeModule limit = ps.limitVelocityOverLifetime;
            if (shape == 0) { limit.enabled = true; limit.limit = 0.35f; limit.dampen = 0.16f; }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Shaped(source, shape);
            r.alignment = align;
            r.sortingOrder = order;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.maxParticleSize = 4f;
            ps.Play();
            return ps;
        }

        /// <summary>Bicimli malzeme kopyasi (varligi kirletmez).</summary>
        public static Material Shaped(Material source, int shape)
        {
            var m = new Material(source) { name = "FL_Particle_" + shape };
            m.SetFloat("_Shape", shape);
            return m;
        }

        private static void Curve(ParticleSystem ps, float a, float b, float c)
        {
            ParticleSystem.SizeOverLifetimeModule s = ps.sizeOverLifetime;
            s.enabled = true;
            s.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, a, 0f, 4f), new Keyframe(0.3f, b), new Keyframe(1f, c)));
        }

        private static void Tint(ParticleSystem ps, Color a, Color b, Color c)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 0.35f), new GradientColorKey(c, 0.8f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.95f, 0.4f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule m = ps.colorOverLifetime;
            m.enabled = true;
            m.color = g;
        }

        private static void Force(ParticleSystem ps, float share)
        {
            ParticleSystem.ForceOverLifetimeModule f = ps.forceOverLifetime;
            f.enabled = true;
            f.space = ParticleSystemSimulationSpace.World;
            f.z = Gravity * share;      // +Z = asagi
        }

        private static float R(float a, float b) { return Random.Range(a, b); }

        private static Vector3 Out(float angle, float speed, float up)
        {
            return new Vector3(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed, -up);
        }

        private static void Emit(ParticleSystem ps, Vector3 at, Vector3 v, Color c, float size, float life, bool spin = true)
        {
            var e = new ParticleSystem.EmitParams
            {
                position = at, velocity = v, startColor = c, startSize = size, startLifetime = life,
                rotation = spin ? R(0f, 360f) : 0f, angularVelocity = spin ? R(-60f, 60f) : 0f
            };
            ps.Emit(e, 1);
        }

        private void Ring(Vector3 at, float diameter, Color c, float life)
        {
            Emit(ring, new Vector3(at.x, at.y, -0.06f), Vector3.zero, c, diameter, life, false);
        }

        private void Burst(ParticleSystem ps, Vector3 at, int n, float speed, float up, Color a, Color b, float size, float life, float spread = 0.1f)
        {
            float o = R(0f, 6.28f);
            for (int i = 0; i < n; i++)
            {
                float ang = o + 6.283f * (i + R(-0.3f, 0.3f)) / n;
                Emit(ps, at + Out(ang, spread, 0f), Out(ang, speed * R(0.55f, 1.15f), up * R(0.5f, 1.2f)),
                     Color.Lerp(a, b, Random.value), size * R(0.7f, 1.2f), life * R(0.75f, 1.15f));
            }
        }

        // ------------------------------------------------------------ efektler

        /// <summary>Buyuk alevli patlama: cakma, sok halkasi, ates topu, siyah duman, kor ve parca.</summary>
        public static void Fireball(Vector3 at, float s, bool big)
        {
            Blast b = I; if (b == null) return;
            Emit(b.glow, at, Vector3.zero, new Color(1f, 0.80f, 0.42f, 0.95f), s * 3.6f, 0.22f, false);
            Emit(b.fire, at, Vector3.zero, new Color(1f, 0.97f, 0.80f), s * 1.5f, 0.20f);
            b.Ring(at, s * 3.4f, new Color(1f, 0.90f, 0.66f), 0.38f);
            b.Burst(b.fire, at, big ? 11 : 7, 2.4f * s, 1.7f * s, new Color(1f, 0.83f, 0.30f), new Color(1f, 0.52f, 0.16f), s * 0.95f, 0.55f, s * 0.2f);
            b.Burst(b.puff, at, big ? 9 : 5, 1.3f * s, 2.2f * s, Smoke, new Color(0.24f, 0.22f, 0.23f), s * 1.05f, 1.15f, s * 0.25f);
            b.Burst(b.spark, at, big ? 16 : 9, 5.2f * s, 4.2f, new Color(1f, 0.92f, 0.55f), new Color(1f, 0.66f, 0.25f), 0.12f, 0.55f);
            b.Burst(b.chip, at, big ? 12 : 6, 2.8f * s, 4.0f, new Color(0.30f, 0.23f, 0.19f), new Color(0.50f, 0.38f, 0.28f), 0.17f * Mathf.Max(0.7f, s), 0.8f);
            Emit(b.scorch, new Vector3(at.x, at.y, -0.03f), Vector3.zero, new Color(0.13f, 0.09f, 0.07f, 0.62f), s * 2.4f, 5f);
        }

        /// <summary>Mancinik tasi: toprak firlar, toz halkasi yayilir; yanan tasta alev de var.</summary>
        public static void Boulder(Vector2 center, float radius, bool burning)
        {
            Blast b = I; if (b == null) return;
            var at = new Vector3(center.x, center.y, -0.15f);
            if (burning) { Fireball(at, Mathf.Clamp(radius * 0.62f, 0.5f, 1.4f), false); }
            Emit(b.fire, at, Vector3.zero, new Color(1f, 0.95f, 0.78f), radius * 1.0f, 0.14f);
            b.Ring(at, radius * 2.25f, new Color(0.98f, 0.90f, 0.72f), 0.34f);
            b.Burst(b.puff, at, 10, 2.7f * radius, 0.35f, Dust, new Color(0.68f, 0.55f, 0.39f), 0.40f * radius, 0.60f, radius * 0.35f);
            b.Burst(b.puff, at, 5, 0.6f * radius, 2.4f, new Color(0.72f, 0.60f, 0.45f), new Color(0.56f, 0.45f, 0.34f), 0.48f * radius, 0.75f);
            b.Burst(b.chip, at, 10, 2.0f * radius, 4.6f, new Color(0.42f, 0.30f, 0.20f), new Color(0.62f, 0.60f, 0.57f), 0.13f, 0.90f);
            Emit(b.scorch, new Vector3(center.x, center.y, -0.03f), Vector3.zero, new Color(0.24f, 0.17f, 0.11f, 0.50f), radius * 1.9f, 4f);
        }

        /// <summary>Kucuk isabet (ok, ustun vurulmasi).</summary>
        public static void Hit(Vector3 at, float s, Color c)
        {
            Blast b = I; if (b == null) return;
            Emit(b.fire, at, Vector3.zero, Color.Lerp(c, Color.white, 0.55f), s * 0.85f, 0.13f);
            b.Burst(b.spark, at, 5, 3.0f, 2.0f, c, Color.white, 0.085f, 0.28f);
            if (s > 0.6f) b.Burst(b.puff, at, 5, 1.4f * s, 0.9f, Dust, Color.Lerp(Dust, c, 0.4f), 0.5f * s, 0.55f);
        }

        /// <summary>Gunes Aynasi: beyaz-altin yanma lekesi ve yukselen kivilcim.</summary>
        public static void Sun(Vector3 at, float s)
        {
            Blast b = I; if (b == null) return;
            Emit(b.glow, at, Vector3.zero, new Color(1f, 0.86f, 0.42f, 0.9f), Mathf.Max(1.1f, s * 1.9f), 0.30f, false);
            Emit(b.fire, at, Vector3.zero, new Color(1f, 0.98f, 0.82f), Mathf.Max(0.5f, s * 0.8f), 0.18f);
            b.Burst(b.spark, at, 9, 2.6f, 4.0f, new Color(1f, 0.95f, 0.60f), new Color(1f, 0.70f, 0.24f), 0.10f, 0.45f);
            b.Burst(b.puff, at, 3, 0.4f, 1.6f, new Color(0.95f, 0.90f, 0.78f), new Color(0.75f, 0.70f, 0.64f), 0.42f, 0.7f);
        }

        /// <summary>Bocek ezildi: kabuk parcalari, renkli puf. Dev bocekte zincir patlama.</summary>
        public static void Splat(Vector3 at, UnitType type, float s)
        {
            Blast b = I; if (b == null) return;
            Color c = ShellColor(type);
            var p = new Vector3(at.x, at.y, -0.28f * s);
            Emit(b.fire, p, Vector3.zero, new Color(1f, 0.97f, 0.86f), 0.62f * s, 0.12f);
            b.Burst(b.puff, p, 5, 1.2f * s, 0.9f, Color.Lerp(c, Color.white, 0.35f), Color.Lerp(c, Dust, 0.6f), 0.46f * s, 0.50f);
            b.Burst(b.chip, p, s > 1.5f ? 16 : 6, 2.1f * s, 3.3f, c, Color.Lerp(c, Color.black, 0.35f), 0.12f * Mathf.Sqrt(s), 0.70f);
            if (s <= 1.5f) return;
            Fireball(p, 1.5f, true);
            ScreenShake.Kick(0.7f);
        }

        private static Color ShellColor(UnitType type)
        {
            switch (type)
            {
                case UnitType.Scout: return new Color(0.56f, 0.76f, 0.26f);
                case UnitType.Soldier: return new Color(0.42f, 0.26f, 0.20f);
                case UnitType.Blind: return new Color(0.42f, 0.47f, 0.55f);
                case UnitType.Brood: return new Color(0.86f, 0.80f, 0.68f);
                case UnitType.Queen: return new Color(0.60f, 0.32f, 0.62f);
                case UnitType.Flyer: return new Color(0.95f, 0.74f, 0.20f);
                default: return new Color(0.66f, 0.27f, 0.18f);
            }
        }

        private static void SceneryColors(SceneryKind kind, out Color a, out Color b)
        {
            if (kind == SceneryKind.Rock) { a = new Color(0.55f, 0.55f, 0.56f); b = new Color(0.74f, 0.73f, 0.71f); }
            else if (kind == SceneryKind.House) { a = new Color(0.80f, 0.40f, 0.24f); b = new Color(0.60f, 0.42f, 0.26f); }
            else { a = new Color(0.33f, 0.52f, 0.24f); b = new Color(0.52f, 0.68f, 0.32f); }
        }

        /// <summary>Kule ortuyu yontarken ucusan kucuk parcalar.</summary>
        public static void Chips(Vector3 at, SceneryKind kind)
        {
            Blast i = I; if (i == null) return;
            Color a, b; SceneryColors(kind, out a, out b);
            i.Burst(i.chip, at, 4, 1.5f, 2.6f, a, b, 0.11f, 0.55f);
            Emit(i.puff, at, Vector3.zero, Color.Lerp(b, Color.white, 0.4f), 0.45f, 0.35f);
        }

        /// <summary>Agac / kaya / ev yikildi: parcalar, coken toz bulutu; evde ek olarak kivilcim.</summary>
        public static void Collapse(Vector3 at, SceneryKind kind)
        {
            Blast i = I; if (i == null) return;
            Color a, b; SceneryColors(kind, out a, out b);
            bool house = kind == SceneryKind.House;
            var p = new Vector3(at.x, at.y, -0.3f);
            i.Burst(i.chip, p, house ? 18 : 11, house ? 2.6f : 2.0f, 4.2f, a, b, house ? 0.20f : 0.16f, 0.95f, 0.2f);
            i.Burst(i.puff, new Vector3(at.x, at.y, -0.1f), house ? 9 : 6, 1.7f, 0.5f, Dust, new Color(0.90f, 0.85f, 0.76f), house ? 0.75f : 0.55f, 0.95f, 0.2f);
            i.Ring(at, house ? 2.4f : 1.6f, new Color(0.95f, 0.88f, 0.74f), 0.35f);
            if (house) { Emit(i.fire, p, Vector3.zero, new Color(1f, 0.90f, 0.62f), 1.0f, 0.18f); ScreenShake.Kick(0.18f); }
        }

        /// <summary>Kule kuruldu / yukseldi: alttan toz.</summary>
        public static void Land(Vector3 at, float s)
        {
            Blast i = I; if (i == null) return;
            i.Burst(i.puff, new Vector3(at.x, at.y, -0.06f), 8, 2.0f * s, 0.3f, Dust, new Color(0.92f, 0.86f, 0.74f), 0.42f * s, 0.55f, 0.35f);
            i.Ring(at, 1.9f * s, new Color(1f, 0.95f, 0.80f), 0.30f);
        }

        public static void Ember(Vector2 at, float radius)
        {
            Blast b = I; if (b == null) return;
            Emit(b.fire, new Vector3(at.x, at.y, -0.08f), new Vector3(R(-0.2f, 0.2f), R(-0.2f, 0.2f), -1.3f),
                 new Color(1f, 0.74f, 0.26f), R(0.26f, 0.46f), 0.55f);
            if (Random.value < 0.35f)
                Emit(b.puff, new Vector3(at.x, at.y, -0.5f), new Vector3(0.15f, 0f, -1.0f), Smoke, 0.45f, 0.9f);
        }

        /// <summary>Yildirim dustu.</summary>
        public static void Thunder(Vector3 at)
        {
            Blast b = I; if (b == null) return;
            Emit(b.glow, new Vector3(at.x, at.y, -0.4f), Vector3.zero, new Color(0.80f, 0.90f, 1f, 1f), 5.5f, 0.25f, false);
            b.Ring(at, 3.0f, new Color(0.86f, 0.94f, 1f), 0.35f);
            b.Burst(b.spark, new Vector3(at.x, at.y, -0.2f), 14, 4.4f, 3.6f, new Color(0.85f, 0.95f, 1f), Color.white, 0.12f, 0.45f);
            b.Burst(b.puff, new Vector3(at.x, at.y, -0.1f), 6, 1.6f, 0.9f, Smoke, new Color(0.62f, 0.62f, 0.68f), 0.65f, 0.8f);
            Emit(b.scorch, new Vector3(at.x, at.y, -0.03f), Vector3.zero, new Color(0.10f, 0.09f, 0.12f, 0.62f), 2.4f, 6f);
        }

        /// <summary>Su sicramasi (sel kopruyu goturdu, yagmur damlasi).</summary>
        public static void Splash(Vector3 at, float s)
        {
            Blast b = I; if (b == null) return;
            b.Ring(at, 1.6f * s, new Color(0.85f, 0.95f, 1f), 0.45f);
            if (s < 0.5f) return;
            b.Burst(b.puff, at, 7, 1.6f * s, 1.8f, new Color(0.78f, 0.90f, 0.96f), Color.white, 0.5f * s, 0.6f, 0.3f);
            b.Burst(b.spark, at, 10, 2.4f * s, 4.4f, new Color(0.72f, 0.88f, 0.97f), Color.white, 0.11f, 0.6f);
        }

        /// <summary>Uyanan yuvadan cikan toprak.</summary>
        public static void Burrow(Vector3 at)
        {
            Blast b = I; if (b == null) return;
            b.Burst(b.chip, new Vector3(at.x, at.y, -0.3f), 4, 0.9f, 3.2f, new Color(0.45f, 0.32f, 0.21f), new Color(0.62f, 0.47f, 0.31f), 0.13f, 0.7f, 0.25f);
            b.Burst(b.puff, new Vector3(at.x, at.y, -0.3f), 2, 0.4f, 1.2f, Dust, new Color(0.66f, 0.52f, 0.37f), 0.5f, 0.7f, 0.2f);
        }
    }
}
