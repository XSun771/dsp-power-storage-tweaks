using System;
using System.Globalization;

namespace PowerStorageTweaks.Tests
{
    internal static class ConfigRulesTests
    {
        private static int _passed;
        private static int _failed;

        private static void Check(bool condition, string message)
        {
            if (condition)
            {
                _passed++;
            }
            else
            {
                _failed++;
                Console.WriteLine("FAIL: " + message);
            }
        }

        private static void Equal<T>(T actual, T expected, string message)
        {
            Check(Equals(actual, expected), message + ": expected " + expected + ", got " + actual);
        }

        private static void InvalidPowerFallsBack(string raw)
        {
            ResolvedSettings result = ConfigRules.Resolve(raw, "2.25", "0.54", "54");
            ResolvedField field = result.AccumulatorMaxChargePower;
            Check(!field.IsValid, "charge '" + raw + "' should be invalid");
            Check(field.UsedVanillaFallback, "charge '" + raw + "' should use vanilla fallback");
            Equal(field.EffectiveValue, ConfigRules.VanillaAccumulatorMaxChargePowerMW, "charge fallback value for '" + raw + "'");
            Equal(field.InternalValue, 25000L, "charge fallback internal for '" + raw + "'");
            Check(!string.IsNullOrEmpty(field.Error), "charge '" + raw + "' should have an error message");
            Check(result.AccumulatorMaxDischargePower.IsValid, "discharge should stay valid when charge is '" + raw + "'");
        }

        private static void InvalidStoredEnergyFallsBack(string raw)
        {
            ResolvedSettings result = ConfigRules.Resolve("1.5", "2.25", raw, "54");
            ResolvedField field = result.AccumulatorMaxStoredEnergy;
            Check(!field.IsValid, "stored energy '" + raw + "' should be invalid");
            Check(field.UsedVanillaFallback, "stored energy '" + raw + "' should use vanilla fallback");
            Equal(field.EffectiveValue, ConfigRules.VanillaAccumulatorMaxStoredEnergyGJ, "stored fallback value for '" + raw + "'");
            Equal(field.InternalValue, 540000000L, "stored fallback internal for '" + raw + "'");
            Check(!string.IsNullOrEmpty(field.Error), "stored energy '" + raw + "' should have an error message");
        }

        public static int Main()
        {
            try
            {
                ResolvedSettings defaults = ConfigRules.Resolve("1.5", "2.25", "0.54", "54");
                Check(defaults.AccumulatorMaxChargePower.IsValid, "default charge valid");
                Check(defaults.AccumulatorMaxDischargePower.IsValid, "default discharge valid");
                Check(defaults.AccumulatorMaxStoredEnergy.IsValid, "default stored energy valid");
                Check(defaults.EnergyExchangerBasePower.IsValid, "default exchanger base power valid");
                Equal(defaults.AccumulatorMaxChargePower.InternalValue, 25000L, "1.5 MW -> J/tick");
                Equal(defaults.AccumulatorMaxDischargePower.InternalValue, 37500L, "2.25 MW -> J/tick");
                Equal(defaults.AccumulatorMaxStoredEnergy.InternalValue, 540000000L, "0.54 GJ -> J");
                Equal(defaults.EnergyExchangerBasePower.InternalValue, 900000L, "54 MW -> J/tick");
                Check(defaults.Errors != null, "errors enumerable exists");

                Equal(ConfigRules.PowerMWToJoulesPerTick(0.01m), 166L, "0.01 MW floors to 166 J/tick");
                Equal(ConfigRules.StoredEnergyGJToJoules(0.000000001m), 1L, "0.000000001 GJ = 1 J");
                Equal(ConfigRules.PowerMWToJoulesPerTick(0.00006m), 1L, "minimum positive power = 1 J/tick");
                Equal(ConfigRules.VanillaSettings().EnergyExchangerBasePower.InternalValue, 900000L, "vanilla settings");

                ResolvedSettings max = ConfigRules.Resolve("1000000", "1000000", "1000000", "1000000");
                Check(max.AccumulatorMaxChargePower.IsValid, "max charge accepted");
                Check(max.AccumulatorMaxStoredEnergy.IsValid, "max capacity accepted");
                Equal(max.AccumulatorMaxChargePower.InternalValue, 16666666666L, "max charge conversion");
                Equal(max.EnergyExchangerBasePower.InternalValue, 16666666666L, "max exchanger conversion");
                Equal(max.AccumulatorMaxStoredEnergy.InternalValue, 1000000000000000L, "max capacity conversion");

                // Valid decimal / integer / whitespace / exponent forms.
                ResolvedSettings forms = ConfigRules.Resolve(" 1.5 ", "2.25", "0.54", "54");
                Check(forms.AccumulatorMaxChargePower.IsValid, "whitespace-trimmed decimal valid");
                Equal(forms.AccumulatorMaxChargePower.EffectiveValue, 1.5m, "whitespace decimal effective");
                ResolvedSettings integerForm = ConfigRules.Resolve("2", "2.25", "0.54", "54");
                Check(integerForm.AccumulatorMaxChargePower.IsValid, "integer form valid");
                Equal(integerForm.AccumulatorMaxChargePower.InternalValue, 33333L, "2 MW floors to 33333 J/tick");
                ResolvedSettings exponentForm = ConfigRules.Resolve("1e3", "2.25", "0.54", "54");
                Check(exponentForm.AccumulatorMaxChargePower.IsValid, "exponent form parsed as decimal");

                // Invalid power text/ranges.
                string[] invalidPower = { "", " ", "abc", "NaN", "Infinity", "-1", "0", "1,5", "1.5.3", "1000000.0001", "0.000059", "1e-5" };
                foreach (string raw in invalidPower) InvalidPowerFallsBack(raw);

                // Invalid stored energy text/ranges.
                string[] invalidStored = { "", "abc", "NaN", "-1", "0", "1,5", "1000001", "0.0000000005" };
                foreach (string raw in invalidStored) InvalidStoredEnergyFallsBack(raw);

                // Single-field fallback keeps all other valid values.
                ResolvedSettings mixed = ConfigRules.Resolve("abc", "2.25", "0.54", "54");
                Check(!mixed.AccumulatorMaxChargePower.IsValid, "mixed: invalid charge flagged");
                Check(mixed.AccumulatorMaxDischargePower.IsValid, "mixed: discharge still valid");
                Check(mixed.AccumulatorMaxStoredEnergy.IsValid, "mixed: stored energy still valid");
                Check(mixed.EnergyExchangerBasePower.IsValid, "mixed: exchanger power still valid");

                // Exchanger fallback stays per-field too.
                ResolvedSettings badExchanger = ConfigRules.Resolve("1.5", "2.25", "0.54", "0");
                Check(!badExchanger.EnergyExchangerBasePower.IsValid, "exchanger invalid flagged");
                Equal(badExchanger.EnergyExchangerBasePower.EffectiveValue, 54m, "exchanger fallback 54");
                Check(badExchanger.AccumulatorMaxChargePower.IsValid, "charge still valid when exchanger invalid");
                Check(badExchanger.EnergyExchangerBasePower.Error.Contains("EnergyExchanger.BasePowerMW"), "exchanger error uses BasePowerMW key");
                Equal(ConfigRules.FieldEnergyExchangerBasePower, "EnergyExchanger.BasePowerMW", "exchanger key name");

                // Error messages contain the key and fallback text.
                ResolvedField badField = ConfigRules.Resolve("0", "2.25", "0.54", "54").AccumulatorMaxChargePower;
                Check(badField.Error != null && badField.Error.Contains("Accumulator.MaxChargePowerMW"), "error contains key");
                Check(badField.Error.Contains("Using vanilla default"), "error mentions fallback");

                // Phase 4: real user-style large values, including the settings used for
                // the final in-game acceptance test (150 MW / 225 MW / 10.8 GJ / 540 MW).
                ResolvedSettings large = ConfigRules.Resolve("150", "225", "10.8", "540");
                Check(large.AccumulatorMaxChargePower.IsValid, "150 MW valid");
                Check(large.AccumulatorMaxDischargePower.IsValid, "225 MW valid");
                Check(large.AccumulatorMaxStoredEnergy.IsValid, "10.8 GJ valid");
                Check(large.EnergyExchangerBasePower.IsValid, "540 MW exchanger base valid");
                Equal(large.AccumulatorMaxChargePower.InternalValue, 2500000L, "150 MW -> J/tick");
                Equal(large.AccumulatorMaxDischargePower.InternalValue, 3750000L, "225 MW -> J/tick");
                Equal(large.AccumulatorMaxStoredEnergy.InternalValue, 10800000000L, "10.8 GJ -> J");
                Equal(large.EnergyExchangerBasePower.InternalValue, 9000000L, "540 MW exchanger base -> J/tick");

                // Exact smallest representable positive values are accepted.
                ResolvedSettings minimumPower = ConfigRules.Resolve("0.00006", "2.25", "0.54", "54");
                Check(minimumPower.AccumulatorMaxChargePower.IsValid, "0.00006 MW accepted");
                Equal(minimumPower.AccumulatorMaxChargePower.InternalValue, 1L, "0.00006 MW -> 1 J/tick");
                ResolvedSettings minimumStored = ConfigRules.Resolve("1.5", "2.25", "0.000000001", "54");
                Check(minimumStored.AccumulatorMaxStoredEnergy.IsValid, "0.000000001 GJ accepted");
                Equal(minimumStored.AccumulatorMaxStoredEnergy.InternalValue, 1L, "0.000000001 GJ -> 1 J");

                // Just below the smallest representable value falls back.
                InvalidPowerFallsBack("0.000059999");
                InvalidStoredEnergyFallsBack("0.0000000009");

                // All-invalid configuration falls back every field to vanilla.
                ResolvedSettings allInvalid = ConfigRules.Resolve("0", "abc", "-1", "1000001");
                Check(allInvalid.Fields[0].UsedVanillaFallback && allInvalid.Fields[1].UsedVanillaFallback
                    && allInvalid.Fields[2].UsedVanillaFallback && allInvalid.Fields[3].UsedVanillaFallback,
                    "all invalid fields use vanilla fallbacks");
                Equal(allInvalid.AccumulatorMaxStoredEnergy.InternalValue, 540000000L, "all-invalid capacity falls back");
                Equal(allInvalid.EnergyExchangerBasePower.InternalValue, 900000L, "all-invalid exchanger base falls back");
            }
            catch (Exception ex)
            {
                Console.WriteLine("UNHANDLED: " + ex);
                return 2;
            }

            Console.WriteLine("Passed " + _passed + ", failed " + _failed);
            return _failed == 0 ? 0 : 1;
        }
    }
}
