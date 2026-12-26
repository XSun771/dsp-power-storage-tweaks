using HarmonyLib;

namespace PowerStorageTweaks
{
    [HarmonyPatch(typeof(PowerSystem), nameof(PowerSystem.NewAccumulatorComponent))]
    internal static class NewAccumulatorComponentPatch
    {
        [HarmonyPostfix]
        private static void Postfix(PowerSystem __instance, int __result)
        {
            AccumulatorRuntime.OnAccumulatorCreated(__instance, __result);
        }
    }

    [HarmonyPatch(typeof(PowerSystem), nameof(PowerSystem.NewExchangerComponent))]
    internal static class NewExchangerComponentPatch
    {
        [HarmonyPostfix]
        private static void Postfix(PowerSystem __instance, int __result)
        {
            AccumulatorRuntime.OnExchangerCreated(__instance, __result);
        }
    }

    [HarmonyPatch(typeof(PowerSystem), nameof(PowerSystem.Import))]
    internal static class ImportPowerSystemPatch
    {
        [HarmonyPostfix]
        private static void Postfix(PowerSystem __instance)
        {
            AccumulatorRuntime.OnPowerSystemImported(__instance);
        }
    }
}
