using System;
using UnityEngine;
using UnityEngine.UI;
using Frontline.Runtime.Audio;

namespace Frontline.Runtime.UI
{
    /// <summary>Telefon titresimi: yalniz koy hasar alinca ve dev bocek gelince.</summary>
    public static class Haptic
    {
        private const string Key = "koy.titresim";
        public static bool Enabled
        {
            get { return PlayerPrefs.GetInt(Key, 1) == 1; }
            set { PlayerPrefs.SetInt(Key, value ? 1 : 0); }
        }

        public static void Pulse()
        {
            if (!Enabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }

    /// <summary>Ayarlar: muzik, efekt, ekran sarsintisi. Menuden ve moladan acilir.</summary>
    public sealed class SettingsOverlay : MonoBehaviour
    {
        public static SettingsOverlay Open(RectTransform parent)
        {
            var go = new GameObject("AyarlarOverlay", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var overlay = go.AddComponent<SettingsOverlay>();
            RectTransform card = UiKit.Dialog((RectTransform)go.transform, "AYARLAR", 0.12f, 0.29f, 0.88f, 0.70f);
            AudioManager audio = AudioManager.Instance;
            Row(card, "Müzik", 0.74f, () => audio.MusicOn, audio.SetMusicOn);
            Row(card, "Ses efektleri", 0.58f, () => audio.SfxOn, audio.SetSfxOn);
            Row(card, "Ekran sarsıntısı", 0.42f, () => ScreenShake.Enabled, on => ScreenShake.Enabled = on);
            Row(card, "Titreşim", 0.26f, () => Haptic.Enabled, on => { Haptic.Enabled = on; Haptic.Pulse(); });
            UiKit.TextButton(card, "TAMAM", 54, UiKit.Green, 0.2f, 0.05f, 0.8f, 0.23f, () => Destroy(go));
            return overlay;
        }

        private static void Row(RectTransform card, string label, float y, Func<bool> get, Action<bool> set)
        {
            UiKit.TextAt(card, label, 50, UiKit.Ink, 0.08f, y, 0.62f, y + 0.14f, TextAnchor.MiddleLeft);
            Button b = UiKit.Button(label, card, UiKit.Green);
            UiKit.SetAnchors((RectTransform)b.transform, 0.64f, y + 0.01f, 0.92f, y + 0.14f);
            Text t = UiKit.Outlined(UiKit.TextAt(b.transform, "", 44, UiKit.Cream, 0.06f, 0.12f, 0.94f, 0.9f), 2f);
            Action refresh = () =>
            {
                t.text = get() ? "AÇIK" : "KAPALI";
                b.GetComponent<Image>().color = get() ? UiKit.Green : UiKit.Dim;
            };
            b.onClick.AddListener(() => { set(!get()); refresh(); });
            refresh();
        }
    }
}
