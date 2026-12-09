using UnityEngine;

namespace Frontline.Runtime
{
    /// <summary>
    /// Kucuk ekran sarsintisi (11 Aralik 2026, "his" gorevi). Kule atisinda
    /// titresim YOK; yalnizca VURUS aninda (hasar sayisiyla birlikte), patlamada
    /// ve us vurulunca kisa bir sarsinti. Ayarlardan kapatilabilir.
    ///
    /// "Trauma" modeli: Kick() birikir (tavan 1), zamanla sonumlenir, ofset
    /// trauma ile dogru orantilidir. Ofset MapCamera'ya KAMERANIN kendi
    /// eksenlerinde uygulanir (odak/sinir hesabina karismaz). Oyun hizi
    /// (x2/duraklat) sarsintiyi etkilemesin diye gercek zaman kullanilir.
    /// </summary>
    public static class ScreenShake
    {
        private const string PrefKey = "frontline_shake_on";

        public const float MaxOffset = 0.6f;        // trauma = 1'de dunya birimi
        public const float DecayPerSecond = 2.2f;
        public const float MaxTrauma = 1f;

        // Olay buyuklukleri (trauma). Vurus kucuk, us vurusu buyuk.
        public const float HitKick = 0.06f;
        public const float KillKick = 0.12f;
        public const float ExplosionKick = 0.2f;
        public const float BaseHitKick = 0.6f;

        private static bool loaded;
        private static bool enabled = true;
        private static float trauma;

        public static bool Enabled
        {
            get { Load(); return enabled; }
            set
            {
                Load();
                enabled = value;
                PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
                if (!value) trauma = 0f;
            }
        }

        public static float Trauma { get { return trauma; } }

        private static void Load()
        {
            if (loaded) return;
            loaded = true;
            enabled = PlayerPrefs.GetInt(PrefKey, 1) == 1;
        }

        public static void Kick(float amount)
        {
            if (!Enabled || amount <= 0f) return;
            trauma = Mathf.Min(MaxTrauma, trauma + amount);
        }

        public static void Reset() { trauma = 0f; }

        /// <summary>Saf: dt kadar sonumlenmis trauma.</summary>
        public static float Decay(float value, float dt)
        {
            return Mathf.Max(0f, value - DecayPerSecond * dt);
        }

        /// <summary>Saf: trauma'dan kamera ekseninde ofset (x, y), -1..1 gurultuyle.</summary>
        public static Vector2 Offset(float value, float time)
        {
            if (value <= 0f) return Vector2.zero;
            float nx = Mathf.PerlinNoise(time * 37f, 0.31f) * 2f - 1f;
            float ny = Mathf.PerlinNoise(0.77f, time * 41f) * 2f - 1f;
            return new Vector2(nx, ny) * (value * MaxOffset);
        }

        /// <summary>Her kare bir kez: sonumler ve guncel ofseti dondurur.</summary>
        public static Vector2 Step(float dt, float time)
        {
            if (trauma <= 0f) return Vector2.zero;
            Vector2 o = Offset(trauma, time);
            trauma = Decay(trauma, dt);
            return o;
        }
    }
}
