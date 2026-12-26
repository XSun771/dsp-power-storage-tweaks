using System;
using BepInEx.Configuration;
using BepInEx.Logging;

namespace PowerStorageTweaks
{
    /// <summary>
    /// Phase 1: BepInEx configuration binding, validation and vanilla fallback.
    /// This class does not modify any game component yet.
    /// </summary>
    public sealed class ModConfig
    {
        public const string FileName = "PowerStorageTweaks.cfg";
        public const string AccumulatorSection = "Accumulator";
        public const string EnergyExchangerSection = "EnergyExchanger";

        private readonly ConfigFile _file;
        private readonly ConfigEntry<string> _accumulatorCharge;
        private readonly ConfigEntry<string> _accumulatorDischarge;
        private readonly ConfigEntry<string> _accumulatorStored;
        private readonly ConfigEntry<string> _energyExchangerPower;

        public ModConfig(ConfigFile file, ManualLogSource log)
        {
            _file = file;
            _accumulatorCharge = file.Bind(
                AccumulatorSection,
                "MaxChargePowerMW",
                "1.5",
                new ConfigDescription(
                    "蓄电器最大充电功率，单位 MW。有效范围 (0, 1000000]，允许小数；例如 1.5。修改后需重启游戏。\n"
                    + "Accumulator maximum charging power in MW; valid range (0, 1000000], decimals allowed; restart required."));

            _accumulatorDischarge = file.Bind(
                AccumulatorSection,
                "MaxDischargePowerMW",
                "2.25",
                new ConfigDescription(
                    "蓄电器最大放电功率，单位 MW。有效范围 (0, 1000000]，允许小数；例如 2.25。修改后需重启游戏。\n"
                    + "Accumulator maximum discharging power in MW; valid range (0, 1000000], decimals allowed; restart required."));

            _accumulatorStored = file.Bind(
                AccumulatorSection,
                "MaxStoredEnergyGJ",
                "0.54",
                new ConfigDescription(
                    "蓄电器最大蓄电量，单位 GJ。有效范围 (0, 1000000]，允许小数；例如 0.54。修改后需重启游戏。\n"
                    + "Accumulator maximum stored energy in GJ; valid range (0, 1000000], decimals allowed; restart required."));

            _energyExchangerPower = file.Bind(
                EnergyExchangerSection,
                "MaxPowerMW",
                "54",
                new ConfigDescription(
                    "能量枢纽充电和放电共用的最大功率，单位 MW。有效范围 (0, 1000000]，允许小数；例如 54。修改后需重启游戏。\n"
                    + "Energy Exchanger shared charging/discharging maximum power in MW; valid range (0, 1000000], decimals allowed; restart required."));

            Settings = ConfigRules.Resolve(
                _accumulatorCharge.Value,
                _accumulatorDischarge.Value,
                _accumulatorStored.Value,
                _energyExchangerPower.Value);

            if (log != null)
            {
                foreach (ResolvedField field in Settings.Fields)
                {
                    if (!field.IsValid)
                    {
                        log.LogWarning(field.Error);
                    }
                }
            }
        }

        public ResolvedSettings Settings { get; }

        public string ConfigFilePath
        {
            get { return _file.ConfigFilePath; }
        }

        public string AccumulatorChargeRaw { get { return _accumulatorCharge.Value; } }
        public string AccumulatorDischargeRaw { get { return _accumulatorDischarge.Value; } }
        public string AccumulatorStoredRaw { get { return _accumulatorStored.Value; } }
        public string EnergyExchangerPowerRaw { get { return _energyExchangerPower.Value; } }
    }
}
