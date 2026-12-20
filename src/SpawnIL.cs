using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace HitchcocksBirds
{
    // b16 SleeperVolume.Spawn: after the original class check has succeeded the selected class id is on
    // the stack for EntityFactory.SetupEntityCreationData. Insert
    //   classId = callback(classId, this, world, spawnIndex, ref closure.spawnPos)
    // so class and position change together; the async creation callback reads the same field.
    internal static class SpawnIL
    {
        internal static MethodInfo Target()
        {
            var spawn = typeof(SleeperVolume).GetMethod("Spawn", new[] {
                typeof(World), typeof(int), typeof(int), typeof(BlockSleeper) });
            if (spawn == null || spawn.ReturnType != typeof(bool) || spawn.IsStatic)
                throw new MissingMethodException("SleeperVolume.Spawn");
            return spawn;
        }

        // R1: with a generator, a callback result of Defer (-1) makes Spawn return false before anything is
        // created: the vanilla "not spawned" path (walk-type exclusion), which keeps the respawn-map entry and
        // numSpawned unchanged, so the slot is tried again on a later tick.
        internal const int Defer = -1;

        internal static IEnumerable<CodeInstruction> Insert(IEnumerable<CodeInstruction> instructions, MethodInfo callback,
            ILGenerator deferLabel = null)
        {
            var code = new List<CodeInstruction>(instructions);
            var factory = typeof(EntityFactory).GetMethod("SetupEntityCreationData",
                new[] { typeof(int), typeof(Vector3), typeof(Vector3) });
            int call = code.FindIndex(i => i.Calls(factory));
            int start = call - 8;
            if (start < 0 || code.FindLastIndex(i => i.Calls(factory)) != call ||
                code[start].opcode != OpCodes.Ldarg_2 || code[start + 1].opcode != OpCodes.Ldloc_0 ||
                code[start + 2].opcode != OpCodes.Ldfld)
                throw new InvalidOperationException("Unexpected Spawn IL");
            var field = (FieldInfo)code[start + 2].operand;
            if (field.Name != "spawnPos" || field.FieldType != typeof(Vector3) ||
                field.DeclaringType.DeclaringType != typeof(SleeperVolume))
                throw new InvalidOperationException("Unexpected closure");
            code.InsertRange(start + 1, new[] {
                new CodeInstruction(OpCodes.Ldarg_0), new CodeInstruction(OpCodes.Ldarg_1),
                new CodeInstruction(OpCodes.Ldarg_3), new CodeInstruction(OpCodes.Ldloc_0),
                new CodeInstruction(OpCodes.Ldflda, field),
                new CodeInstruction(OpCodes.Call, callback) });
            if (deferLabel != null)
            {
                var go = deferLabel.DefineLabel();
                var cont = new CodeInstruction(OpCodes.Nop);
                cont.labels.Add(go);
                code.InsertRange(start + 7, new[] {
                    new CodeInstruction(OpCodes.Dup), new CodeInstruction(OpCodes.Ldc_I4_M1),
                    new CodeInstruction(OpCodes.Bne_Un, go),
                    new CodeInstruction(OpCodes.Pop), new CodeInstruction(OpCodes.Ldc_I4_0), new CodeInstruction(OpCodes.Ret),
                    cont });
            }
            return code;
        }
    }
}
