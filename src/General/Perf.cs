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

        void Update()
        {
            stats.Add(Time.unscaledDeltaTime * 1000f);
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + Window;
            var w = GameManager.Instance != null ? GameManager.Instance.World : null;
            int ents = w != null ? w.Entities.list.Count : 0;
            Log.Out("[HB.PERF] " + stats.Report() + " entities=" + ents);
        }
    }
}
