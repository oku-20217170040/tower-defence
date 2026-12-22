using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Frontline.EditorTools
{
    /// <summary>
    /// Arayuz ikonlarini oyundaki 3D modellerden ceker (saydam PNG):
    /// Resources/UI/Icons/tower_*, enemy_*, deco_*, base. Model degisince
    /// menuden yeniden uretilir; ikon ile oyun hicbir zaman ayrismaz.
    /// </summary>
    public static class FrontlineIconBuilder
    {
        private const string Out = "Assets/Resources/UI/Icons";

        [MenuItem("Frontline/Ikonlari Uret")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Directory.CreateDirectory(Out);
            RenderSettings.fog = false;
            Shader.SetGlobalFloat("_FL_NoFog", 1f);

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.86f);
            sunGo.transform.rotation = Quaternion.LookRotation(new Vector3(0.45f, -0.1f, 0.8f).normalized, Vector3.back);

            var camGo = new GameObject("Cam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 20f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;

            Tower(cam, "ambush", "mg"); Tower(cam, "battery", "cn"); Tower(cam, "minefield", "tm");
            Tower(cam, "decoy", "rd"); Tower(cam, "beam", "sn");
            foreach (string u in new[] { "infantry", "scout", "soldier", "blind", "brood", "queen", "flyer" })
                Shot(cam, "enemy_" + u, 256, 52f, 25f, "units/" + u);
            Shot(cam, "deco_tree", 192, 50f, 0f, "trees/tree_large");
            Shot(cam, "deco_pine", 192, 50f, 0f, "trees/tree_pine");
            Shot(cam, "deco_hay", 192, 50f, 0f, "trees/tree_hay");
            Shot(cam, "deco_bush", 192, 50f, 0f, "bushes/bush_a");
            Shot(cam, "deco_scarecrow", 192, 50f, 0f, "obstacles/ob_scarecrow");
            Shot(cam, "deco_well", 192, 50f, 0f, "obstacles/ob_well");
            Shot(cam, "deco_cart", 192, 50f, 20f, "obstacles/ob_cart");
            Shot(cam, "base", 512, 50f, 0f, "base/home_castle");
            Object.DestroyImmediate(camGo);

            AssetDatabase.Refresh();
            foreach (string file in Directory.GetFiles(Out, "*.png")) AsSprite(file.Replace('\\', '/'), 256);
            Debug.Log("[FrontlineIcon] Ikonlar uretildi: " + Out);
        }

        private static void Tower(Camera cam, string name, string pre)
        {
            Shot(cam, "tower_" + name, 256, 48f, 20f, "towers/" + pre + "_base", "towers/" + pre + "_L1");
        }

        private static void Shot(Camera cam, string name, int size, float pitch, float yaw, params string[] prefabs)
        {
            var root = new GameObject(name);
            Transform mount = null;
            foreach (string p in prefabs)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Frontline3DPrefabBuilder.PrefabRoot + "/" + p + ".prefab");
                if (prefab == null) { Debug.LogWarning("[FrontlineIcon] yok: " + p); continue; }
                var go = (GameObject)Object.Instantiate(prefab, root.transform, false);
                if (mount != null) go.transform.position = mount.position;
                foreach (Transform t in go.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("Mount")) mount = t;
            }
            root.transform.rotation = Quaternion.Euler(0f, 0f, yaw);

            Bounds b = new Bounds();
            bool any = false;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
            {
                if (any) b.Encapsulate(r.bounds); else { b = r.bounds; any = true; }
            }
            if (any)
            {
                // Oyun kamerasiyla ayni duzen: guneyden bakar, yukari -Z.
                float a = pitch * Mathf.Deg2Rad;
                Vector3 look = new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a));
                cam.transform.rotation = Quaternion.LookRotation(look, Vector3.back);
                float ext = 0f;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    ext = Mathf.Max(ext, Mathf.Abs(Vector3.Dot(c, cam.transform.right)), Mathf.Abs(Vector3.Dot(c, cam.transform.up)));
                }
                cam.transform.position = b.center - look * (ext * 1.06f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) + b.extents.magnitude * 0.4f);

                var rt = new RenderTexture(size * 2, size * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                cam.targetTexture = rt;
                cam.Render();
                var small = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(rt, small);
                RenderTexture.active = small;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                // Kenar pikselleri siyahla karismis (premultiply) gelir: rengi geri ac.
                Color[] px = tex.GetPixels();
                for (int i = 0; i < px.Length; i++)
                    if (px[i].a > 0.02f) { float k = 1f / px[i].a; px[i] = new Color(px[i].r * k, px[i].g * k, px[i].b * k, px[i].a); }
                tex.SetPixels(px);
                File.WriteAllBytes(Out + "/" + name + ".png", tex.EncodeToPNG());
                RenderTexture.active = null;
                cam.targetTexture = null;
                RenderTexture.ReleaseTemporary(small);
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
            }
            Object.DestroyImmediate(root);
        }

        public static void AsSprite(string path, int max)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null || (imp.textureType == TextureImporterType.Sprite && imp.spriteImportMode == SpriteImportMode.Single && !imp.mipmapEnabled)) return;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
        }
    }
}
