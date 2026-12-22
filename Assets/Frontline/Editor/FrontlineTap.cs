using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Frontline.EditorTools
{
    /// <summary>
    /// Play modunda GERCEK dokunus zinciri: dugmenin ekran ortasina isin atar, en
    /// ustteki nesneye basar. onClick.Invoke'tan farki: ustunu orten panel, eksik
    /// EventSystem ya da kapali dugme burada yakalanir.
    /// </summary>
    public static class FrontlineTap
    {
        /// <summary>Basarida "ok", degilse neden olmadigini yazar.</summary>
        public static string Tap(string buttonName)
        {
            if (EventSystem.current == null) return buttonName + ": EventSystem yok";
            Button found = null;
            foreach (Button b in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
                if (b.name == buttonName) found = b;
            if (found == null) return buttonName + ": dugme yok";
            if (!found.interactable) return buttonName + ": kapali";

            var corners = new Vector3[4];
            ((RectTransform)found.transform).GetWorldCorners(corners);
            Vector2 at = (corners[0] + corners[2]) * 0.5f;
            if (at.x < 0f || at.y < 0f || at.x > Screen.width || at.y > Screen.height) return buttonName + ": ekran disinda " + at;

            var data = new PointerEventData(EventSystem.current) { position = at };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            if (hits.Count == 0) return buttonName + ": isin bos";
            GameObject target = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
            if (target != found.gameObject) return buttonName + ": ustunu orten var: " + hits[0].gameObject.name;
            ExecuteEvents.Execute(target, data, ExecuteEvents.pointerClickHandler);
            float mm = Mathf.Min(corners[2].x - corners[0].x, corners[2].y - corners[0].y) / Screen.width * 68f;
            return buttonName + ": ok (" + mm.ToString("0.0") + " mm)";
        }
    }
}
