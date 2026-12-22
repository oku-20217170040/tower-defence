using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Frontline.Core;
using Frontline.Runtime;
using Frontline.Runtime.UI;

namespace Frontline.EditorTools
{
    /// <summary>
    /// Play modunda bolumlerin tepeden goruntusunu sirayla ceker (gozle denetim
    /// ve magaza ekran goruntusu icin): FrontlineShots.Run("0,8,16", klasor, true).
    /// whole = butun harita tek karede; degilse oyunun kendi acilis kadraji.
    /// </summary>
    public static class FrontlineShots
    {
        private static Queue<string> queue;
        private static string folder;
        private static bool whole;
        private static double next;
        private static int step, current, wave;
        private static float fight;

        public static bool Busy { get { return queue != null; } }

        public static void Run(string levels, string dir, bool wholeMap)
        {
            queue = new Queue<string>();
            foreach (string s in levels.Split(',')) queue.Enqueue(s);
            folder = dir; whole = wholeMap; step = 0; next = 0;
            Directory.CreateDirectory(dir);
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying) { Done(); return; }
            if (EditorApplication.timeSinceStartup < next) return;
            if (step == 0)
            {
                if (queue.Count == 0) { Done(); return; }
                string[] job = queue.Dequeue().Split(':');       // bolum[:dalga[:saniye]]
                current = int.Parse(job[0]);
                wave = job.Length > 1 ? int.Parse(job[1]) : 0;
                fight = job.Length > 2 ? float.Parse(job[2], System.Globalization.CultureInfo.InvariantCulture) : 9f;
                RunScreen.Play(current);
                next = EditorApplication.timeSinceStartup + 2.0;
                step = 1;
            }
            else if (step == 1)
            {
                if (whole)
                {
                    var world = Object.FindFirstObjectByType<Battlefield>();
                    Object.FindFirstObjectByType<MapCamera>().enabled = false;
                    foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
                    RenderSettings.fogStartDistance = 200f;
                    RenderSettings.fogEndDistance = 400f;
                    Camera cam = Camera.main;
                    float h = world.Space.WorldHeight + 7f;
                    cam.farClipPlane = 300f;
                    cam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 0.42f, 1f).normalized, Vector3.up);
                    float d = Mathf.Max(h * 0.93f, (world.Space.WorldWidth + 4f) / cam.aspect) * 0.5f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                    cam.transform.position = new Vector3(0f, -1f, 0f) - cam.transform.forward * d;
                }
                next = EditorApplication.timeSinceStartup + 0.3;
                step = 2;
                if (wave > 0) { Stage(); next = EditorApplication.timeSinceStartup + fight; step = 5; }
            }
            else if (step == 5)
            {
                // Surunun ortasina bak.
                var w = Object.FindFirstObjectByType<Battlefield>();
                Vector2 sum = Vector2.zero;
                foreach (UnitAgent u in w.ActiveUnits) sum += (Vector2)u.transform.position;
                if (w.ActiveUnits.Count > 0) MapCamera.Instance.Glance(sum / w.ActiveUnits.Count, 1.2f);
                UnitAgent boss = Object.FindFirstObjectByType<UnitSpawner>().Boss;      // dev bocek varsa kadrajin ortasi o
                if (boss != null) MapCamera.Instance.Glance(boss.transform.position, 1.2f);
                next = EditorApplication.timeSinceStartup + 0.8;
                step = 2;
            }
            else
            {
                if (step == 2) ScreenCapture.CaptureScreenshot(folder + "/" + Campaign.Levels[current].Name + (wave > 0 ? "_d" + wave.ToString("00") : "") + ".png");
                next = EditorApplication.timeSinceStartup + 0.6;
                step = step == 2 ? 3 : 0;
            }
        }

        /// <summary>Istenen dalgayi kuleler kurulu halde baslatir (yalniz goruntu icin).</summary>
        private static void Stage()
        {
            var run = Object.FindFirstObjectByType<RunController>();
            var placer = Object.FindFirstObjectByType<TowerPlacer>();
            Battlefield world = run.world;
            typeof(RunController).GetProperty("CurrentWave").SetValue(run, wave - 1, null);
            world.PrepareWave(wave, run.totalWaves);
            List<int[]> spots = CampaignProbe.Spots(world.Grid, 1, current * 31 + 5);
            TowerKind[] kinds = { TowerKind.Ambush, TowerKind.Battery, TowerKind.Beam, TowerKind.Minefield, TowerKind.Battery, TowerKind.Decoy };
            for (int i = 0; i < 18 && i < spots.Count; i++)
            {
                int cell = world.Grid.Index(spots[i][0], spots[i][1]);
                if (!placer.CanBuild(cell)) continue;
                Emplacement t = placer.Place(kinds[i % kinds.Length], cell, 50);
                for (int k = 0; k < i % 3; k++) t.Upgrade();
            }
            run.CallWaveNow();
        }

        private static void Done()
        {
            EditorApplication.update -= Tick;
            queue = null;
        }
    }
}
