using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace HitchcocksBirds
{
    // Only the destination lookup is changed. The objective consumes the
    // selected prefab through its ordinary positioning/quest setup code.
    internal static class QuestTrial
    {
        const string Tag = "[HB.E1b.1] ";

        internal static void Install()
        {
            if (Environment.GetEnvironmentVariable("HB_E1B_QUEST") != "1") return;
            new Harmony("pyhak.hitchcocksbirds.questtrial").Patch(
                AccessTools.Method(typeof(ObjectiveRandomPOIGoto), "GetPosition",
                    new[] { typeof(EntityNPC), typeof(EntityPlayer), typeof(List<Vector2>), typeof(int) }),
                transpiler: new HarmonyMethod(typeof(QuestTrial), nameof(Rewrite)));
            Log.Out(Tag + "quest selection ready");
        }

        static IEnumerable<CodeInstruction> Rewrite(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            var original = AccessTools.Method(typeof(DynamicPrefabDecorator), "GetRandomPOINearWorldPos");
            int index = code.FindIndex(i => i.Calls(original));
            if (index < 0 || code.FindLastIndex(i => i.Calls(original)) != index)
                throw new InvalidOperationException("Quest lookup changed");
            var load = new CodeInstruction(OpCodes.Ldarg_0);
            load.labels.AddRange(code[index].labels);
            code[index].labels.Clear();
            code[index].opcode = OpCodes.Call;
            code[index].operand = AccessTools.Method(typeof(QuestTrial), nameof(Select));
            code.Insert(index, load);
            return code;
        }

        static PrefabInstance Select(Vector2 center, int min, int max,
            FastTags<TagGroup.Global> tags, byte tier, List<Vector2> used, int player,
            BiomeFilterTypes biomeType, string biome, ObjectiveRandomPOIGoto objective)
        {
            if (objective.OwnerQuest.ID == "tier1_clear" && tier == 1 &&
                GameManager.Instance.World != null && !GameManager.Instance.World.IsRemote())
            {
                var prefab = GameManager.Instance.GetDynamicPrefabDecorator().GetPrefabFromWorldPos(228, -892);
                if (Diagnostics.Area(prefab) == 2 &&
                    DynamicPrefabDecorator.ValidPrefabForQuest(null, prefab, tags, used, player, biomeType, biome))
                {
                    Log.Out(Tag + "quest selected test house");
                    return prefab;
                }
                Log.Out(Tag + "quest house rejected by vanilla eligibility");
            }
            return DynamicPrefabDecorator.GetRandomPOINearWorldPos(center, min, max, tags, tier, used, player, biomeType, biome);
        }
    }
}
