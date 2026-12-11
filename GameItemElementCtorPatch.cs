using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace FastLoad;

[HarmonyPatch(typeof(GameItemElement), MethodType.Constructor, typeof(string), typeof(string), typeof(string), typeof(PixelWindow))]
internal static class GameItemElementCtorPatch
{
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> list = instructions.ToList();
        HashSet<int> skip = new HashSet<int>();
        Dictionary<int, bool> replaceParent = new Dictionary<int, bool>();

        for (int i = 0; i < list.Count; i++)
        {
            if (!IsNoArgInstantiate(list[i], out bool isText))
            {
                continue;
            }

            int limit = Math.Min(list.Count, i + 10);
            for (int j = i + 1; j < limit; j++)
            {
                if (IsSetParent(list[j]))
                {
                    skip.Add(i);
                    replaceParent[j] = isText;
                    break;
                }

                if (!IsSimpleStackLoad(list[j]))
                {
                    break;
                }
            }
        }

        FastUiFactory.Replacements = replaceParent.Count;
        MethodInfo helper = AccessTools.Method(typeof(FastUiFactory), nameof(FastUiFactory.InstantiateDirect));
        for (int i = 0; i < list.Count; i++)
        {
            if (skip.Contains(i))
            {
                continue;
            }

            if (replaceParent.TryGetValue(i, out bool isText))
            {
                yield return new CodeInstruction(OpCodes.Ldc_I4, isText ? 1 : 0);
                yield return new CodeInstruction(OpCodes.Call, helper);
            }
            else
            {
                yield return list[i];
            }
        }
    }

    private static bool IsNoArgInstantiate(CodeInstruction code, out bool isText)
    {
        isText = false;
        if (code.opcode != OpCodes.Call || !(code.operand is MethodInfo method) || method.DeclaringType != typeof(TreeNodeRender))
        {
            return false;
        }

        if (method.Name == "Instantiate" && method.GetParameters().Length == 0)
        {
            return true;
        }

        if (method.Name == "InstantiateText" && method.GetParameters().Length == 0)
        {
            isText = true;
            return true;
        }

        return false;
    }

    private static bool IsSetParent(CodeInstruction code)
    {
        return code.opcode == OpCodes.Callvirt
            && code.operand is MethodInfo method
            && method.DeclaringType == typeof(TreeNodeRender)
            && method.Name == "SetParent"
            && method.GetParameters().Length == 1;
    }

    private static bool IsSimpleStackLoad(CodeInstruction code)
    {
        if (code.opcode == OpCodes.Call
            && code.operand is MethodInfo getter
            && getter.GetParameters().Length == 0
            && getter.Name.StartsWith("get_", StringComparison.Ordinal))
        {
            return true;
        }

        return code.opcode == OpCodes.Nop
            || code.opcode == OpCodes.Ldarg_0
            || code.opcode == OpCodes.Ldarg_1
            || code.opcode == OpCodes.Ldarg_2
            || code.opcode == OpCodes.Ldarg_3
            || code.opcode == OpCodes.Ldarg
            || code.opcode == OpCodes.Ldarg_S
            || code.opcode == OpCodes.Ldloc_0
            || code.opcode == OpCodes.Ldloc_1
            || code.opcode == OpCodes.Ldloc_2
            || code.opcode == OpCodes.Ldloc_3
            || code.opcode == OpCodes.Ldloc
            || code.opcode == OpCodes.Ldloc_S
            || code.opcode == OpCodes.Ldfld
            || code.opcode == OpCodes.Ldsfld
            || code.opcode == OpCodes.Castclass;
    }
}
