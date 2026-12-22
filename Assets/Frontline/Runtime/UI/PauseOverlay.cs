using UnityEngine;
using Frontline.Core;

namespace Frontline.Runtime.UI
{
    /// <summary>Duraklatma: devam, ayarlar, yeniden baslat, harita. Zamani durdurur, kapaninca geri verir.</summary>
    public sealed class PauseOverlay : MonoBehaviour
    {
        private float previousTimeScale = 1f;

        public static PauseOverlay Open(RectTransform parent, float resumeScale)
        {
            var go = new GameObject("DuraklatmaOverlay", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var overlay = go.AddComponent<PauseOverlay>();
            overlay.previousTimeScale = resumeScale > 0f ? resumeScale : 1f;
            Time.timeScale = 0f;

            RectTransform card = UiKit.Dialog((RectTransform)go.transform, "MOLA", 0.12f, 0.29f, 0.88f, 0.70f);
            LevelDefinition level = LevelSelection.Current();
            if (level != null)
                UiKit.TextAt(card, (Campaign.IndexOf(level.Name) + 1) + ". " + level.Title, 46, UiKit.Ink, 0.06f, 0.80f, 0.94f, 0.90f);
            UiKit.TextButton(card, "DEVAM ET", 60, UiKit.Green, 0.09f, 0.61f, 0.91f, 0.79f, overlay.Resume);
            UiKit.TextButton(card, "AYARLAR", 50, UiKit.Sky, 0.09f, 0.42f, 0.91f, 0.59f, () => SettingsOverlay.Open(parent));
            UiKit.TextButton(card, "YENİDEN BAŞLAT", 50, UiKit.Wood, 0.09f, 0.23f, 0.91f, 0.40f, RunScreen.Restart);
            UiKit.TextButton(card, "HARİTAYA DÖN", 50, UiKit.Brick, 0.09f, 0.04f, 0.91f, 0.21f, MainMenuScreen.OpenMap);
            return overlay;
        }

        public void Resume()
        {
            Time.timeScale = previousTimeScale;
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (Time.timeScale <= 0f) Time.timeScale = previousTimeScale;
        }
    }
}
