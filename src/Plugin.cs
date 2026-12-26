using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;

namespace PowerStorageTweaks
{
    [BepInPlugin(ModInfo.GUID, ModInfo.NAME, ModInfo.VERSION)]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource StaticLog;
        internal static ModConfig ModSettings;

        public static ResolvedSettings Settings { get; private set; }

        private void Awake()
        {
            StaticLog = Logger;
            Settings = ConfigRules.VanillaSettings();

            try
            {
                Directory.CreateDirectory(Paths.ConfigPath);
                string configPath = Path.Combine(Paths.ConfigPath, ModConfig.FileName);
                ConfigFile file = new ConfigFile(configPath, true);
                ModSettings = new ModConfig(file, Logger);
                Settings = ModSettings.Settings;

                try
                {
                    file.Save();
                }
                catch (Exception saveException)
                {
                    Logger.LogWarning("PowerStorageTweaks could not save the config file: " + saveException.Message);
                }

                Logger.LogInfo("PowerStorageTweaks " + ModInfo.VERSION + " loaded. Config: " + ModSettings.ConfigFilePath);
                LogResolvedSettings();
            }
            catch (Exception ex)
            {
                // A config failure must not prevent the game from starting.
                Logger.LogError("PowerStorageTweaks config initialization failed; using vanilla values: " + ex);
                Settings = ConfigRules.VanillaSettings();
                LogResolvedSettings();
            }
        }

        private static void LogResolvedSettings()
        {
            foreach (ResolvedField field in Settings.Fields)
            {
                if (!field.IsValid)
                {
                    StaticLog.LogWarning(field.Error);
                }
            }

            StaticLog.LogInfo(
                "PowerStorageTweaks effective settings: "
                + "Accumulator charge=" + ConfigRules.FormatDecimal(Settings.AccumulatorMaxChargePower.EffectiveValue) + " MW ("
                + Settings.AccumulatorMaxChargePower.InternalValue + " J/tick), discharge="
                + ConfigRules.FormatDecimal(Settings.AccumulatorMaxDischargePower.EffectiveValue) + " MW ("
                + Settings.AccumulatorMaxDischargePower.InternalValue + " J/tick), stored="
                + ConfigRules.FormatDecimal(Settings.AccumulatorMaxStoredEnergy.EffectiveValue) + " GJ ("
                + Settings.AccumulatorMaxStoredEnergy.InternalValue + " J), "
                + "EnergyExchanger MaxPower=" + ConfigRules.FormatDecimal(Settings.EnergyExchangerMaxPower.EffectiveValue)
                + " MW (" + Settings.EnergyExchangerMaxPower.InternalValue + " J/tick)");
        }
    }
}
