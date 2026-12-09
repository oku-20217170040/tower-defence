using System;
using UnityEngine;

namespace Frontline.Runtime
{
    /// <summary>
    /// Bocegin cani. Sifirlaninca UnitAgent.Kill() cagrilir; o da rotayi
    /// zayiflatir - olumle biten yol sonumlenir (spec 3.3).
    ///
    /// Can dalga ilerledikce artar. Bunun sebebi olcumle bulundu: sabit canli
    /// birliklerde tek kule YA HEPSINI oldurur YA HICBIRINI - arada gradyan yok.
    /// Bir birlik 4 yaricapli kulenin menzilinde ~3.2 saniye gecirir; dps 3'te
    /// toplam hasar 9.6 (sag kurtulur), dps 4'te 12.8 (olur). Esik keskin.
    /// Can dalga dalga artinca sabit bir tuzak zamanla yetersiz kalir ve
    /// oyuncu genisletmek, tasimak ya da yukseltmek zorunda kalir.
    /// </summary>
    public sealed class UnitHealth : MonoBehaviour
    {
        public float MaxHp { get; private set; }
        public float CurrentHp { get; private set; }
        public bool IsAlive => CurrentHp > 0f;

        /// <summary>Birlik oldu. Argument olen birliktir.</summary>
        public event Action<UnitHealth> Died;

        private UnitAgent agent;
        private SpriteRenderer spriteRenderer;
        private Color baseColor;

        // Vurus geri bildirimi: hasar BIRIKIR, hedef basina ~0,35 sn'de bir
        // sayi cikar (makineli tufek her kare hasar vurur; her biri sayi olsa
        // ekran dolar). Olumde kalan birikim hemen gosterilir.
        private const float NumberInterval = 0.35f;
        private float pendingDamage;
        private float nextNumberTime;

        public void Initialize(float maxHp)
        {
            MaxHp = Mathf.Max(1f, maxHp);
            CurrentHp = MaxHp;

            agent = GetComponent<UnitAgent>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null) baseColor = spriteRenderer.color;
        }

        private void ShowHitFeedback(float amount)
        {
            pendingDamage += amount;
            bool dying = CurrentHp <= 0f;
            if (!dying && Time.time < nextNumberTime) return;

            DamageNumber.Spawn(transform.position, Mathf.Max(1, Mathf.RoundToInt(pendingDamage)), dying);
            ScreenShake.Kick(dying ? ScreenShake.KillKick : ScreenShake.HitKick);
            pendingDamage = 0f;
            nextNumberTime = Time.time + NumberInterval;
        }

        public void TakeDamage(float amount)
        {
            if (amount <= 0f || !IsAlive) return;

            // Kirilganlik (Zaman Bozulmasi sv3): alandaki birlik HER kaynaktan
            // biraz daha fazla hasar alir. Tek yerde uygulanir ki hicbir
            // silah bunu unutamasin.
            if (agent != null) amount *= agent.DamageTakenMultiplier;

            CurrentHp -= amount;
            ShowHitFeedback(amount);

            // Hasar gorsel olarak okunmali; yoksa oyuncu tuzagin ise yarayip
            // yaramadigini goremez. Birlik yaralandikca kararir.
            if (spriteRenderer != null)
            {
                float t = Mathf.Clamp01(CurrentHp / MaxHp);
                spriteRenderer.color = Color.Lerp(new Color(0.5f, 0.1f, 0.1f), baseColor, t);
            }

            if (CurrentHp <= 0f)
            {
                CurrentHp = 0f;
                Frontline.Runtime.Audio.AudioManager.Instance.PlaySfx(
                    Frontline.Runtime.Audio.AudioManager.UnitDeath);
                if (Died != null) Died(this);
                if (agent != null) agent.Kill();
            }
        }
    }
}
