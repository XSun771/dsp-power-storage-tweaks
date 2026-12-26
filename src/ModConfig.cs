using System;
using BepInEx.Configuration;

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
        private const string PowerGranularityReference =
            "参考：1 J/tick = 0.00006 MW；换算后不足 1 J/tick 的正数按无效值处理并回退原版。\n"
            + "Reference: 1 J/tick = 0.00006 MW; positive values that convert to less than 1 J/tick are invalid and fall back to vanilla.";
        private const string StoredEnergyGranularityReference =
            "参考：1 J = 0.000000001 GJ；换算后不足 1 J 的正数按无效值处理并回退原版。\n"
            + "Reference: 1 J = 0.000000001 GJ; positive values that convert to less than 1 J are invalid and fall back to vanilla.";

        private readonly ConfigFile _file;
        private readonly ConfigEntry<string> _accumulatorCharge;
        private readonly ConfigEntry<string> _accumulatorDischarge;
        private readonly ConfigEntry<string> _accumulatorStored;
        private readonly ConfigEntry<string> _energyExchangerBasePower;

        public ModConfig(ConfigFile file)
        {
            _file = file;
            _accumulatorCharge = file.Bind(
                AccumulatorSection,
                "MaxChargePowerMW",
                "1.5",
                new ConfigDescription(
                    "蓄电器最大充电功率，单位 MW。有效范围 (0, 1000000]，允许小数；例如 1.5。修改后需重启游戏。\n"
                    + "Accumulator maximum charging power in MW; valid range (0, 1000000], decimals allowed; restart required.\n"
                    + PowerGranularityReference));

            _accumulatorDischarge = file.Bind(
                AccumulatorSection,
                "MaxDischargePowerMW",
                "2.25",
                new ConfigDescription(
                    "蓄电器最大放电功率，单位 MW。有效范围 (0, 1000000]，允许小数；例如 2.25。修改后需重启游戏。\n"
                    + "Accumulator maximum discharging power in MW; valid range (0, 1000000], decimals allowed; restart required.\n"
                    + PowerGranularityReference));

            _accumulatorStored = file.Bind(
                AccumulatorSection,
                "MaxStoredEnergyGJ",
                "0.54",
                new ConfigDescription(
                    "蓄电器最大蓄电量，单位 GJ。有效范围 (0, 1000000]，允许小数；例如 0.54。修改后需重启游戏。\n"
                    + "Accumulator maximum stored energy in GJ; valid range (0, 1000000], decimals allowed; restart required.\n"
                    + StoredEnergyGranularityReference));

            _energyExchangerBasePower = file.Bind(
                EnergyExchangerSection,
                "BasePowerMW",
                "54",
                new ConfigDescription(
                    "能量枢纽充电和放电共用的基础交换功率，单位 MW。有效范围 (0, 1000000]，允许小数；默认 54。喷涂增产剂后的实际功率由游戏按基础值现场计算；修改后需重启游戏。\n"
                    + "Energy Exchanger shared base exchange power in MW; valid range (0, 1000000], decimals allowed; default 54. Proliferator bonuses are still applied live by the game; restart required.\n"
                    + PowerGranularityReference));

            Settings = ConfigRules.Resolve(
                _accumulatorCharge.Value,
                _accumulatorDischarge.Value,
                _accumulatorStored.Value,
                _energyExchangerBasePower.Value);

        }

        public ResolvedSettings Settings { get; }

        public string ConfigFilePath
        {
            get { return _file.ConfigFilePath; }
        }

        public string AccumulatorChargeRaw { get { return _accumulatorCharge.Value; } }
        public string AccumulatorDischargeRaw { get { return _accumulatorDischarge.Value; } }
        public string AccumulatorStoredRaw { get { return _accumulatorStored.Value; } }
        public string EnergyExchangerBasePowerRaw { get { return _energyExchangerBasePower.Value; } }
    }
}
