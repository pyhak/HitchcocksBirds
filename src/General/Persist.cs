using System;
using System.Collections.Generic;
using System.IO;
using HitchcocksBirds.Core;

namespace HitchcocksBirds.General
{
    // E2.6: per-save perch records (src/Core/PerchStore.cs) in the save game folder. Loaded before the
    // first general spawn of a world, written atomically at most every WriteInterval seconds while
    // dirty and on world unload. The E1 fixture file (HitchcocksBirds-flock.txt) is left untouched.
    internal static class Persist
    {
        const string Tag = "[HB.E2.6] ";
        const double WriteInterval = 5.0;
        static string loadedScope;
        static bool dirty;
        static double lastWrite;

        static string PathFor()
        {
            try
            {
                var dir = GameIO.GetSaveGameDir();
                return string.IsNullOrEmpty(dir) || !Directory.Exists(dir) ? null : Path.Combine(dir, PerchStore.FileName);
            }
            catch (Exception) { return null; }
        }

        internal static void EnsureLoaded(double now)
        {
            var scope = Poi.WorldScope();
            if (scope == loadedScope) return;
            loadedScope = scope;
            dirty = false;
            var path = PathFor();
            if (path == null) { Log.Out(Tag + "load none reason=no-save-dir"); return; }
            try
            {
                int slots;
                string source;
                PerchStore.Load(path, Poi.Registry, scope, now, out slots, out source);
                Log.Out(Tag + "load source=" + source + " slots=" + slots + " contexts=" + Poi.Registry.Count);
            }
            catch (Exception e) { Log.Warning(Tag + "load failed " + e.GetType().Name + " – starting without records"); }
        }

        internal static void MarkDirty() { dirty = true; }

        internal static void Tick(double now)
        {
            if (dirty && now - lastWrite >= WriteInterval) Flush(now);
        }

        internal static void Flush(double now)
        {
            if (!dirty || loadedScope == null) return;
            var path = PathFor();
            if (path == null) return;
            try
            {
                var mine = new List<PoiContext<SlotState>>();
                foreach (var c in Poi.Registry.All) if (c.Key.World == loadedScope) mine.Add(c);
                PerchStore.Save(path, PerchStore.Write(mine));
                dirty = false;
                lastWrite = now;
            }
            catch (Exception e) { Log.Warning(Tag + "write failed " + e.GetType().Name); lastWrite = now; }
        }

        internal static void Unload(double now)
        {
            Flush(now);
            loadedScope = null;
        }
    }
}
