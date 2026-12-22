using System.IO;
using UnityEditor;
using UnityEngine;
using Frontline.Runtime;

namespace Frontline.EditorTools
{
    /// <summary>
    /// Magaza tanitim gorselinin ham karesi: ana kamerayi yatay bir dokuya cizer
    /// (arayuzsuz). Telefon kareleri FrontlineShots ile gercek ekrandan cekilir.
    /// Play modunda, bir dalga surerken cagrilir.
    /// </summary>
    public static class FrontlineStoreShots
    {
        public static string Feature(string file, Vector2 look, float distance)
        {
            Camera cam = Camera.main;
            Vector3 p = cam.transform.position; Quaternion q = cam.transform.rotation; float a = cam.aspect;
            float f0 = RenderSettings.fogStartDistance, f1 = RenderSettings.fogEndDistance;
            var rt = new RenderTexture(2048, 1000, 24) { antiAliasing = 4 };
            cam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 0.75f, 1f).normalized, Vector3.up);
            cam.transform.position = new Vector3(look.x, look.y, 0f) - cam.transform.forward * distance;
            cam.aspect = 2.048f;
            RenderSettings.fogStartDistance = distance * 1.3f; RenderSettings.fogEndDistance = distance * 3f;
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
            RenderTexture old = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(2048, 1000, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 2048, 1000), 0, 0); tex.Apply();
            RenderTexture.active = old;
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllBytes(file, tex.EncodeToPNG());
            cam.transform.position = p; cam.transform.rotation = q; cam.ResetAspect();
            RenderSettings.fogStartDistance = f0; RenderSettings.fogEndDistance = f1;
            Object.Destroy(tex); rt.Release();
            return file + " " + a;
        }
    }
}
