using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace HitchcocksBirds
{
    // b16 only. The original class remains the vanilla respawn recipe.
    internal static class SingleBird
    {
        const string Tag = "[HB.E1b] ";
        const string Name = "animalZombieVulture";

        internal static void Install()
        {
            if (Environment.GetEnvironmentVariable("HB_E1B") != "1")
            {
                Log.Out(Tag + "vanilla");
                return;
            }
            try
            {
                var spawn = typeof(SleeperVolume).GetMethod("Spawn", new[] {
                    typeof(World), typeof(int), typeof(int), typeof(BlockSleeper) });
                if (spawn == null || spawn.ReturnType != typeof(bool) || spawn.IsStatic)
                    throw new MissingMethodException();
                new Harmony("pyhak.hitchcocksbirds.e1b").Patch(spawn,
                    transpiler: new HarmonyMethod(typeof(SingleBird), nameof(Rewrite)));
                Log.Out(Tag + "prototype");
                EarlyBird.Install();
            }
            catch (Exception ex) { Log.Out(Tag + "disabled reason=" + ex.GetType().Name); }
        }

        // At IL_00f2 the original class check (including walk type) has succeeded.
        // Leave the selected ID on the stack, then replace it and the captured
        // position together. The callback reads that same field after async creation.
        static IEnumerable<CodeInstruction> Rewrite(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            var factory = typeof(EntityFactory).GetMethod("SetupEntityCreationData",
                new[] { typeof(int), typeof(Vector3), typeof(Vector3) });
            int call = code.FindIndex(i => i.Calls(factory));
            int start = call - 8;
            if (start < 0 || code.FindLastIndex(i => i.Calls(factory)) != call ||
                code[start].opcode != OpCodes.Ldarg_2 || code[start+1].opcode != OpCodes.Ldloc_0 ||
                code[start+2].opcode != OpCodes.Ldfld)
                throw new InvalidOperationException("Unexpected Spawn IL");
            var field = (FieldInfo)code[start+2].operand;
            if (field.Name != "spawnPos" || field.FieldType != typeof(Vector3) ||
                field.DeclaringType.DeclaringType != typeof(SleeperVolume))
                throw new InvalidOperationException("Unexpected closure");
            code.InsertRange(start+1, new[] {
                new CodeInstruction(OpCodes.Ldarg_0), new CodeInstruction(OpCodes.Ldarg_1),
                new CodeInstruction(OpCodes.Ldarg_3), new CodeInstruction(OpCodes.Ldloc_0),
                new CodeInstruction(OpCodes.Ldflda, field),
                CodeInstruction.Call(typeof(SingleBird), nameof(Choose)) });
            return code;
        }

        static int Keep(int id, string reason)
        {
            Log.Out(Tag + "vanilla reason=" + reason);
            return id;
        }

        static int Choose(int original, SleeperVolume v, World world, int index, ref Vector3 position)
        {
            try
            {
                var p = v.prefabInstance;
                if (Diagnostics.Area(p) != 2 || world.IsRemote() ||
                    !ReferenceEquals(world, GameManager.Instance.World)) return original;
                var area = p.prefab.SleeperVolumeList[2];
                var min = p.boundingBoxPosition + area.startPos;
                if (!v.BoxMin.Equals(min) || !v.BoxMax.Equals(min + area.size))
                {
                    if (!Flock.Enabled) return original;
                    int flockId = EntityClass.FromString(Name);
                    EntityClass flockBird;
                    if (!EntityClass.list.TryGetValue(flockId, out flockBird) || flockBird.classname != typeof(EntityVulture))
                        return Keep(original, "class");
                    return Flock.Choose(original, v, world, index, flockId, ref position);
                }
                if (v.groupId != 2 || area.groupId != 2 || v.groupName != "GroupGenericZombie" ||
                    v.spawnCountMin != 1 || v.spawnCountMax != 1 || !v.isSpawning ||
                    index < 0 || index >= v.spawnPointList.Count || v.wasCleared)
                    return Keep(original, "scope");

                EntityClass selected, bird;
                if (!EntityClass.list.TryGetValue(original, out selected) || !selected.bIsEnemyEntity)
                    return Keep(original, "original");
                int old = -1;
                foreach (var entry in v.respawnMap)
                {
                    if (entry.Value.spawnPointIndex != index || entry.Value.className != selected.entityClassName ||
                        world.GetEntity(entry.Key) != null) return Keep(original, "ownership");
                    old = entry.Key;
                }
                if (!SingleSlot.Accept(v.numSpawned, v.respawnMap.Count, v.pendingSpawnMap.Count, old))
                    return Keep(original, "slot");

                int id = EntityClass.FromString(Name);
                if (!EntityClass.list.TryGetValue(id, out bird) || bird.entityClassName != Name ||
                    bird.classname != typeof(EntityVulture))
                    return Keep(original, "class");
                Vector3 point;
                int earlyId;
                if (EarlyBird.TryChoice(v, out point, out earlyId))
                {
                    position = point;
                    Log.Out(Tag + "early replace index=" + index + " original=" + original +
                        " classId=" + earlyId + " point=" + point);
                    return earlyId;
                }
                // E1d.9: with the flock, the area-2 bird returns to the street column it had as the
                // early bird (Flock keeps that spot reserved), e.g. after a save is loaded.
                if (!(Flock.Enabled && Perch(world, p, min.y, out point, true)) && !Perch(world, p, min.y, out point))
                    return Keep(original, "surface");
                Log.Out(Tag + "replace index=" + index + " old=" + old +
                    " original=" + original + " classId=" + id + " point=" + point);
                position = point;
                return id;
            }
            catch (Exception ex) { return Keep(original, ex.GetType().Name); }
        }

        // Hand-picked columns in this one prefab. No scans or persistent world state.
        static readonly int[,] Columns = { { 11, 14 }, { 11, 15 }, { 12, 14 }, { 21, 8 } };

        // E1c.1 saw (21,8) from the street (247,38,-900); (11,14) stayed unseen in E1c.4.
        const int StreetColumn = 3;

        internal static bool Perch(World w, PrefabInstance p, int floor, out Vector3 point, bool streetFirst = false)
        {
            string why;
            return Perch(w, p, floor, out point, out why, streetFirst);
        }

        // why lists each rejected column before the chosen one, e.g. "21,8:box".
        internal static bool Perch(World w, PrefabInstance p, int floor, out Vector3 point, out string why,
            bool streetFirst)
        {
            point = default(Vector3);
            why = "";
            var b = p.boundingBoxPosition;
            var size = p.boundingBoxSize;
            int count = Columns.GetLength(0);
            for (int n = 0; n < count; n++)
            {
                int i = streetFirst ? (StreetColumn + n) % count : n;
                int x = Columns[i,0], z = Columns[i,1];
                string tag = " " + x + "," + z + ":";
                if (x < 1 || z < 1 || x >= size.x - 1 || z >= size.z - 1) { why += tag + "range"; continue; }
                var top = new Vector3(b.x + x + .5f, b.y + size.y + 2, b.z + z + .5f);
                if (!w.IsChunkAreaCollidersLoaded(top))
                {
                    why += tag + "colliders";
                    // Early path: wait for the street column to load instead of taking a hidden one.
                    if (streetFirst && i == StreetColumn) return false;
                    continue;
                }
                RaycastHit hit;
                if (!Physics.Raycast(top - Origin.position, Vector3.down, out hit, top.y - floor + 3,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                { why += tag + "noHit"; continue; }
                var contact = hit.point + Origin.position;
                string at = "@" + contact.y.ToString("0.00");
                if (hit.normal.y < .99f) { why += tag + "slope" + at; continue; }
                if (hit.rigidbody != null || hit.collider == null || hit.collider.GetComponentInParent<Entity>() != null)
                { why += tag + "entity" + at; continue; }
                if (Mathf.Abs(contact.y - floor) > 1.05f) { why += tag + "height" + at; continue; }
                if (!w.IsChunkAreaCollidersLoaded(contact) ||
                    w.GetBlock(b.x+x, Mathf.FloorToInt(contact.y-.05f), b.z+z).isair) { why += tag + "air" + at; continue; }
                var local = hit.point + Vector3.up * .05f;
                if (Physics.CheckBox(local + Vector3.up * 1.5f, new Vector3(.48f,1.49f,.48f),
                    Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                { why += tag + "box" + at; continue; }
                point = contact + Vector3.up * .15f;
                return true;
            }
            return false;
        }
    }
}
