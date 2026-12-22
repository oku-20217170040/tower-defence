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
    /// GERCEK oyunu Play modunda kendi oynar (simulator degil): bolumleri sirayla
    /// acar, kule kurar/yukseltir, hediye secer, sonucu Temp/autoplay.txt'ye yazar.
    /// Play modundayken: FrontlineAutoPlay.Run("0,1,2", 8f). Oyuncunun yildiz ve
    /// tohum kaydi basta saklanir, sonda geri yuklenir.
    /// </summary>
    public static class FrontlineAutoPlay
    {
        public const string Report = "Temp/autoplay.txt";
        private static readonly TowerKind[] Wish =
        {
            TowerKind.Ambush, TowerKind.Ambush, TowerKind.Battery, TowerKind.Ambush, TowerKind.Beam,
            TowerKind.Minefield, TowerKind.Battery, TowerKind.Ambush, TowerKind.Decoy, TowerKind.Beam
        };

        private static Queue<int> queue;
        private static int current = -1;
        private static float speed;
        private static float nextAct;
        private static List<int[]> spots;
        private static int placed;
        private static double started;
        private static RunController seen;
        private static readonly Dictionary<string, int> stars = new Dictionary<string, int>();
        private static string metaBackup;
        private static readonly string[] Counters = { "bocek", "yikim", "dev", "kusursuz", "gunluk.sayi", "gunluk.son", "sonsuz.rekor" };
        private static readonly Dictionary<string, int> counts = new Dictionary<string, int>();

        public static bool Busy { get { return queue != null; } }

        public static void Run(string levels, float timeScale)
        {
            queue = new Queue<int>();
            foreach (string s in levels.Split(',')) queue.Enqueue(int.Parse(s));
            speed = timeScale;
            stars.Clear();
            foreach (LevelDefinition l in Campaign.Levels) stars[l.Name] = LevelProgress.Stars(l.Name);
            counts.Clear();
            foreach (string c in Counters) counts[c] = LevelProgress.Stat(c);
            metaBackup = JsonUtility.ToJson(new Box { data = File.Exists(MetaPath) ? File.ReadAllText(MetaPath) : null });
            File.WriteAllText(Report, "");
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Next();
        }

        [System.Serializable] private class Box { public string data; }

        private static string MetaPath { get { return MetaProgressStore.DefaultPath; } }

        private static void Next()
        {
            seen = null;
            if (queue.Count == 0) { Stop("BITTI"); return; }
            current = queue.Dequeue();
            started = EditorApplication.timeSinceStartup;
            RunScreen.Play(current);
        }

        private static void Stop(string why)
        {
            EditorApplication.update -= Tick;
            queue = null;
            foreach (var s in stars) PlayerPrefs.SetInt("koy.yildiz." + s.Key, s.Value);
            foreach (var c in counts) PlayerPrefs.SetInt("koy.sayac." + c.Key, c.Value);
            PlayerPrefs.Save();
            string old = JsonUtility.FromJson<Box>(metaBackup).data;
            if (!string.IsNullOrEmpty(old)) File.WriteAllText(MetaPath, old);
            else MetaProgressStore.Clear();
            Time.timeScale = 1f;
            File.AppendAllText(Report, why + "\n");
        }

        /// <summary>Siradan oyuncu gibi: bedava kule varsa onu alir, yoksa ilkini.</summary>
        private static int Pick(DraftView draft)
        {
            for (int i = 0; i < draft.Options.Count; i++)
                if (draft.Options[i].Kind == DraftOptionKind.FreeTower) return i;
            return 0;
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying) { Stop("PLAY KAPANDI"); return; }
            var run = Object.FindFirstObjectByType<RunController>();
            if (run == null) return;
            var world = Object.FindFirstObjectByType<Battlefield>();
            LevelDefinition level = Campaign.Levels[current];
            if (run != seen)
            {
                if (world.Grid == null || run.State != RunState.Running) return;
                seen = run;
                placed = 0;
                nextAct = 0f;
                spots = CampaignProbe.Spots(world.Grid, 1, current * 31 + 5);
                return;
            }

            var home = Object.FindFirstObjectByType<HomeBaseHealth>();
            if (run.State != RunState.Running)
            {
                File.AppendAllText(Report, level.Name + " " + run.State + " dalga " + run.CurrentWave + "/" + run.totalWaves +
                    " can " + home.CurrentHp + "/" + home.maxHp + " kule " + placed + " yildiz " + Campaign.StarsFor(home.CurrentHp, home.maxHp) +
                    " oldurulen " + Object.FindFirstObjectByType<UnitSpawner>().TotalKilled +
                    " sure " + (int)(EditorApplication.timeSinceStartup - started) + "sn\n");
                Next();
                return;
            }

            Time.timeScale = speed;
            var draft = Object.FindFirstObjectByType<DraftView>();
            if (draft.IsOpen) { draft.ChooseIndex(Pick(draft)); return; }
            if (Time.time < nextAct) return;
            nextAct = Time.time + 0.7f;

            var menu = RadialBuildMenu.Instance;
            var economy = Object.FindFirstObjectByType<EconomyRunner>();
            var placer = Object.FindFirstObjectByType<TowerPlacer>();
            Emplacement[] towers = Object.FindObjectsByType<Emplacement>(FindObjectsSortMode.None);
            bool grow = placed < 4 + run.CurrentWave && placed < spots.Count;
            if (grow)
            {
                TowerKind kind = Wish[placed % Wish.Length];
                if (!Campaign.IsTowerOpen(level, kind)) kind = TowerKind.Ambush;
                foreach (TowerKind k in Campaign.TowerOrder) if (economy.FreeTowersFor(k) > 0) kind = k;
                if (!economy.CanAfford(kind)) return;
                menu.Open(world.Grid.Index(spots[placed][0], spots[placed][1]));
                menu.ChooseTower(kind);
                menu.Close();
                placed++;
                return;
            }
            foreach (Emplacement t in towers) if (placer.TryUpgrade(t)) return;
        }
    }
}
