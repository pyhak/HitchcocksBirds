using System;
using HitchcocksBirds.Core;
using UnityEngine;

namespace HitchcocksBirds.General
{
    // R6: HB_PERF=1 logs frame-time percentiles every 30 s ("[HB.PERF] …"), with or without the mod's
    // patches (enabled=off gives the vanilla baseline from the same build and seed).
    internal sealed class Perf : MonoBehaviour
    {
        const float Window = 30f;
        readonly FrameStats stats = new FrameStats();
        float next;

        internal static void Start(bool on)
        {
            if (!on) return;
            var go = new GameObject("HB.Perf");
            DontDestroyOnLoad(go);
            go.AddComponent<Perf>();
            Log.Out("[HB.PERF] sampling frame time, window=" + Window + "s");
        }

        bool indexed;

        // The `se` console command takes an index over EntityClass.list with userSpawnType (vanilla order),
        // not a name: log it for the equal-load baseline (`se 0 <index> <count>`).
        void Index()
        {
            if (indexed || EntityClass.list == null || EntityClass.list.Count == 0) return;
            indexed = true;
            int i = 0;
            var sb = new System.Text.StringBuilder("[HB.PERF] se index");
            foreach (var pair in EntityClass.list.Dict)
            {
                if ((int)pair.Value.userSpawnType == 0) continue;
                var n = pair.Value.entityClassName;
                if (n == "animalZombieVulture" || n == "zombieJoe" || n == "zombieArlene") sb.Append(' ').Append(n).Append('=').Append(i);
                i++;
            }
            Log.Out(sb.ToString());
        }

        void Update()
        {
            Index();
            stats.Add(Time.unscaledDeltaTime * 1000f);
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + Window;
            var w = GameManager.Instance != null ? GameManager.Instance.World : null;
            int ents = 0, birds = 0;
            if (w != null)
            {
                ents = w.Entities.list.Count;
                foreach (var e in w.Entities.list) if (e is EntityVulture && !((EntityAlive)e).IsDead()) birds++;
            }
            Log.Out("[HB.PERF] " + stats.Report() + " entities=" + ents + " birds=" + birds +
                    " enemies=" + GameStats.GetInt(EnumGameStats.EnemyCount) + " refused=" + Early.Refused);
        }
    }
}
