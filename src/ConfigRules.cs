using System;
using System.Collections.Generic;
using System.Globalization;

namespace PowerStorageTweaks
{
    /// <summary>
    /// One configured field after parsing and validation. Invalid input is
    /// represented by EffectiveValue/InternalValue being the vanilla fallback.
    /// </summary>
    public sealed class ResolvedField
    {
        public ResolvedField(
            string name,
            string rawValue,
            bool isValid,
            decimal effectiveValue,
            long internalValue,
            bool usedVanillaFallback,
            string error)
        {
            Name = name;
            RawValue = rawValue;
            IsValid = isValid;
            EffectiveValue = effectiveValue;
            InternalValue = internalValue;
            UsedVanillaFallback = usedVanillaFallback;
            Error = error;
        }

        public string Name { get; }
        public string RawValue { get; }
        public bool IsValid { get; }
        public decimal EffectiveValue { get; }
        public long InternalValue { get; }
        public bool UsedVanillaFallback { get; }
        public string Error { get; }
    }

    public sealed class ResolvedSettings
    {
        public ResolvedSettings(
            ResolvedField accumulatorMaxChargePower,
            ResolvedField accumulatorMaxDischargePower,
            ResolvedField accumulatorMaxStoredEnergy,
            ResolvedField energyExchangerBasePower)
        {
            AccumulatorMaxChargePower = accumulatorMaxChargePower;
            AccumulatorMaxDischargePower = accumulatorMaxDischargePower;
            AccumulatorMaxStoredEnergy = accumulatorMaxStoredEnergy;
            EnergyExchangerBasePower = energyExchangerBasePower;
        }

        public ResolvedField AccumulatorMaxChargePower { get; }
        public ResolvedField AccumulatorMaxDischargePower { get; }
        public ResolvedField AccumulatorMaxStoredEnergy { get; }
        public ResolvedField EnergyExchangerBasePower { get; }

        public ResolvedField[] Fields
        {
            get
            {
                return new[]
                {
                    AccumulatorMaxChargePower,
                    AccumulatorMaxDischargePower,
                    AccumulatorMaxStoredEnergy,
                    EnergyExchangerBasePower
                };
            }
        }

        public IEnumerable<string> Errors
        {
            get
            {
                foreach (ResolvedField resolved in Fields)
                {
                    if (!resolved.IsValid) yield return resolved.Error;
                }
            }
        }
    }

    /// <summary>
    /// Pure configuration parsing/conversion rules. This type intentionally
    /// has no BepInEx or Unity dependency so it can be unit-tested separately.
    /// </summary>
    public static class ConfigRules
    {
        public const decimal MaxConfiguredValue = 1000000m;
        public const decimal TicksPerSecond = 60m;
        public const decimal WattsPerMegawatt = 1000000m;
        public const decimal JoulesPerGigajoule = 1000000000m;

        public const decimal VanillaAccumulatorMaxChargePowerMW = 1.5m;
        public const decimal VanillaAccumulatorMaxDischargePowerMW = 2.25m;
        public const decimal VanillaAccumulatorMaxStoredEnergyGJ = 0.54m;
        public const decimal VanillaEnergyExchangerBasePowerMW = 54m;

        public const string FieldAccumulatorMaxChargePower = "Accumulator.MaxChargePowerMW";
        public const string FieldAccumulatorMaxDischargePower = "Accumulator.MaxDischargePowerMW";
        public const string FieldAccumulatorMaxStoredEnergy = "Accumulator.MaxStoredEnergyGJ";
        public const string FieldEnergyExchangerBasePower = "EnergyExchanger.BasePowerMW";

        public static string FormatDecimal(decimal value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        public static ResolvedSettings Resolve(
            string accumulatorMaxChargePowerMW,
            string accumulatorMaxDischargePowerMW,
            string accumulatorMaxStoredEnergyGJ,
            string energyExchangerBasePowerMW)
        {
            return new ResolvedSettings(
                ResolvePower(FieldAccumulatorMaxChargePower, accumulatorMaxChargePowerMW, VanillaAccumulatorMaxChargePowerMW),
                ResolvePower(FieldAccumulatorMaxDischargePower, accumulatorMaxDischargePowerMW, VanillaAccumulatorMaxDischargePowerMW),
                ResolveStoredEnergy(FieldAccumulatorMaxStoredEnergy, accumulatorMaxStoredEnergyGJ, VanillaAccumulatorMaxStoredEnergyGJ),
                ResolvePower(FieldEnergyExchangerBasePower, energyExchangerBasePowerMW, VanillaEnergyExchangerBasePowerMW));
        }

        public static ResolvedSettings VanillaSettings()
        {
            return Resolve(
                FormatDecimal(VanillaAccumulatorMaxChargePowerMW),
                FormatDecimal(VanillaAccumulatorMaxDischargePowerMW),
                FormatDecimal(VanillaAccumulatorMaxStoredEnergyGJ),
                FormatDecimal(VanillaEnergyExchangerBasePowerMW));
        }

        /// <summary>
        /// Converts MW into the game's integer joules-per-tick unit. The value
        /// is floored so the configured MW remains a hard upper bound.
        /// </summary>
        public static long PowerMWToJoulesPerTick(decimal mw)
        {
            decimal raw = mw * WattsPerMegawatt / TicksPerSecond;
            return (long)decimal.Floor(raw);
        }

        /// <summary>
        /// Converts GJ into the game's integer joule unit (floored).
        /// </summary>
        public static long StoredEnergyGJToJoules(decimal gj)
        {
            decimal raw = gj * JoulesPerGigajoule;
            return (long)decimal.Floor(raw);
        }

        public static ResolvedField ResolvePower(string name, string rawValue, decimal vanillaMW)
        {
            string trimmed = rawValue == null ? null : rawValue.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                return FallbackPower(name, rawValue, vanillaMW, "empty value");
            }

            decimal mw;
            if (!decimal.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out mw))
            {
                return FallbackPower(name, rawValue, vanillaMW, "not a decimal number");
            }

            if (mw <= 0m || mw > MaxConfiguredValue)
            {
                return FallbackPower(name, rawValue, vanillaMW, "value outside (0, 1000000]");
            }

            decimal rawJoulesPerTick = mw * WattsPerMegawatt / TicksPerSecond;
            if (rawJoulesPerTick < 1m)
            {
                return FallbackPower(name, rawValue, vanillaMW, "below the minimum resolvable power of 1 J/tick (0.00006 MW)");
            }

            if (rawJoulesPerTick > long.MaxValue)
            {
                return FallbackPower(name, rawValue, vanillaMW, "too large for the game's 64-bit per-tick value");
            }

            // Deliberately floor: the configured MW is a hard upper bound.
            long joulesPerTick = (long)decimal.Floor(rawJoulesPerTick);
            return new ResolvedField(name, rawValue, true, mw, joulesPerTick, false, null);
        }

        public static ResolvedField ResolveStoredEnergy(string name, string rawValue, decimal vanillaGJ)
        {
            string trimmed = rawValue == null ? null : rawValue.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                return FallbackStoredEnergy(name, rawValue, vanillaGJ, "empty value");
            }

            decimal gj;
            if (!decimal.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out gj))
            {
                return FallbackStoredEnergy(name, rawValue, vanillaGJ, "not a decimal number");
            }

            if (gj <= 0m || gj > MaxConfiguredValue)
            {
                return FallbackStoredEnergy(name, rawValue, vanillaGJ, "value outside (0, 1000000]");
            }

            decimal rawJoules = gj * JoulesPerGigajoule;
            if (rawJoules < 1m)
            {
                return FallbackStoredEnergy(name, rawValue, vanillaGJ, "below the minimum resolvable energy of 1 J");
            }

            if (rawJoules > long.MaxValue)
            {
                return FallbackStoredEnergy(name, rawValue, vanillaGJ, "too large for the game's 64-bit energy value");
            }

            long joules = (long)decimal.Floor(rawJoules);
            return new ResolvedField(name, rawValue, true, gj, joules, false, null);
        }

        private static ResolvedField FallbackPower(string name, string rawValue, decimal vanillaMW, string reason)
        {
            long vanillaJoules = PowerMWToJoulesPerTick(vanillaMW);
            string error = name + ": invalid value '" + DisplayRaw(rawValue) + "': " + reason
                + ". Using vanilla default "
                + FormatDecimal(vanillaMW) + " MW (" + vanillaJoules + " J/tick).";
            return new ResolvedField(name, rawValue, false, vanillaMW, vanillaJoules, true, error);
        }

        private static ResolvedField FallbackStoredEnergy(string name, string rawValue, decimal vanillaGJ, string reason)
        {
            long vanillaJoules = StoredEnergyGJToJoules(vanillaGJ);
            string error = name + ": invalid value '" + DisplayRaw(rawValue) + "': " + reason
                + ". Using vanilla default "
                + FormatDecimal(vanillaGJ) + " GJ (" + vanillaJoules + " J).";
            return new ResolvedField(name, rawValue, false, vanillaGJ, vanillaJoules, true, error);
        }

        private static string DisplayRaw(string rawValue)
        {
            if (rawValue == null) return "<null>";
            if (rawValue.Length == 0) return "<empty>";
            return rawValue.Replace("\r", "\\r").Replace("\n", "\\n");
        }
    }
}
