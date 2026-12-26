using System;
using BepInEx.Logging;

namespace PowerStorageTweaks
{
    /// <summary>
    /// Runtime for phase 2/3: apply configured accumulator values and the
    /// Energy Exchanger base power, clamp stored energy, and keep the full
    /// accumulator item and Energy Exchanger buffer in sync with capacity.
    /// </summary>
    public static class AccumulatorRuntime
    {
        private static ResolvedSettings _settings;
        private static ManualLogSource _log;
        private static bool _definitionsApplied;
        private static bool _definitionErrorLogged;

        public static bool IsConfigured
        {
            get { return _settings != null; }
        }

        public static void Configure(ResolvedSettings settings, ManualLogSource log)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _log = log;
        }

        /// <summary>
        /// Updates game-wide item/prefab definitions once LDB prefabs are
        /// available. Also called from the Harmony postfixes so a save load
        /// cannot race ahead of the first Update.
        /// </summary>
        public static void EnsureDefinitions()
        {
            if (_definitionsApplied || _settings == null) return;
            try
            {
                ItemProtoSet items = LDB.items;
                if (items == null || items.dataArray == null || items.dataArray.Length == 0) return;

                ItemProto emptyAccumulator = items.Select(ItemProto.kAccumulator);
                ItemProto fullAccumulator = items.Select(ItemProto.kAccumulatorFull);
                if (emptyAccumulator == null || fullAccumulator == null) return;
                if (emptyAccumulator.prefabDesc == null || fullAccumulator.prefabDesc == null) return;

                int exchangerPrefabs = 0;
                foreach (ItemProto item in items.dataArray)
                {
                    if (item == null) continue;
                    PrefabDesc desc = item.prefabDesc;
                    if (desc != null && desc.isPowerExchanger) exchangerPrefabs++;
                }
                if (exchangerPrefabs == 0) return;

                long chargeJ = _settings.AccumulatorMaxChargePower.InternalValue;
                long dischargeJ = _settings.AccumulatorMaxDischargePower.InternalValue;
                long capacityJ = _settings.AccumulatorMaxStoredEnergy.InternalValue;
                long exchangerBaseJ = _settings.EnergyExchangerBasePower.InternalValue;

                ApplyAccumulatorPrefab(emptyAccumulator.prefabDesc, chargeJ, dischargeJ, capacityJ);
                ApplyAccumulatorPrefab(fullAccumulator.prefabDesc, chargeJ, dischargeJ, capacityJ);
                fullAccumulator.HeatValue = capacityJ;

                int updatedExchangers = 0;
                foreach (ItemProto item in items.dataArray)
                {
                    if (item == null) continue;
                    PrefabDesc desc = item.prefabDesc;
                    if (desc != null && desc.isPowerExchanger)
                    {
                        desc.maxExcEnergy = capacityJ;
                        desc.exchangeEnergyPerTick = exchangerBaseJ;
                        updatedExchangers++;
                    }
                }

                _definitionsApplied = true;
                if (_log != null)
                {
                    _log.LogInfo(
                        "PowerStorage definitions applied: accumulator charge=" + _settings.AccumulatorMaxChargePower.EffectiveValue
                        + " MW, discharge=" + _settings.AccumulatorMaxDischargePower.EffectiveValue
                        + " MW, capacity=" + _settings.AccumulatorMaxStoredEnergy.EffectiveValue
                        + " GJ; EnergyExchanger BasePower=" + _settings.EnergyExchangerBasePower.EffectiveValue
                        + " MW (" + exchangerBaseJ + " J/tick); full accumulator HeatValue="
                        + capacityJ + " J; Energy Exchanger buffer=" + capacityJ + " J");
                }
            }
            catch (Exception ex)
            {
                if (!_definitionErrorLogged && _log != null)
                {
                    _definitionErrorLogged = true;
                    _log.LogError("Accumulator definition update failed: " + ex);
                }
            }
        }

        public static void OnAccumulatorCreated(PowerSystem powerSystem, int index)
        {
            if (powerSystem == null) return;
            try
            {
                EnsureDefinitions();
                if (ApplyAccumulator(powerSystem, index) && _log != null)
                {
                    PowerAccumulatorComponent component = powerSystem.accPool[index];
                    _log.LogDebug(
                        "New accumulator configured: id=" + component.id + " entityId=" + component.entityId
                        + " charge=" + component.inputEnergyPerTick + " J/tick, discharge="
                        + component.outputEnergyPerTick + " J/tick, max=" + component.maxEnergy
                        + " J, cur=" + component.curEnergy + " J");
                }
            }
            catch (Exception ex)
            {
                if (_log != null) _log.LogError("New accumulator configuration failed: " + ex);
            }
        }

        public static void OnExchangerCreated(PowerSystem powerSystem, int index)
        {
            if (powerSystem == null) return;
            try
            {
                EnsureDefinitions();
                if (ApplyExchanger(powerSystem, index) && _log != null)
                {
                    PowerExchangerComponent component = powerSystem.excPool[index];
                    _log.LogDebug(
                        "New Energy Exchanger configured: id=" + component.id + " entityId=" + component.entityId
                        + " maxPoolEnergy=" + component.maxPoolEnergy + " J, currPoolEnergy=" + component.currPoolEnergy
                        + " J, energyPerTick=" + component.energyPerTick + " J/tick");
                }
            }
            catch (Exception ex)
            {
                if (_log != null) _log.LogError("New Energy Exchanger configuration failed: " + ex);
            }
        }

        public static void OnPowerSystemImported(PowerSystem powerSystem)
        {
            if (powerSystem == null) return;
            try
            {
                EnsureDefinitions();

                int accumulatorCount = 0;
                int accumulatorClamped = 0;
                PowerAccumulatorComponent[] accumulators = powerSystem.accPool;
                if (accumulators != null)
                {
                    int limit = Math.Min(powerSystem.accCursor, accumulators.Length);
                    for (int i = 1; i < limit; i++)
                    {
                        if (accumulators[i].id == 0) continue;
                        if (accumulators[i].curEnergy > _settings.AccumulatorMaxStoredEnergy.InternalValue)
                        {
                            accumulatorClamped++;
                        }
                        if (ApplyAccumulator(powerSystem, i)) accumulatorCount++;
                    }
                }

                int exchangerCount = 0;
                int exchangerClamped = 0;
                PowerExchangerComponent[] exchangers = powerSystem.excPool;
                if (exchangers != null)
                {
                    int limit = Math.Min(powerSystem.excCursor, exchangers.Length);
                    for (int i = 1; i < limit; i++)
                    {
                        if (exchangers[i].id == 0) continue;
                        if (exchangers[i].currPoolEnergy > _settings.AccumulatorMaxStoredEnergy.InternalValue)
                        {
                            exchangerClamped++;
                        }
                        if (ApplyExchanger(powerSystem, i)) exchangerCount++;
                    }
                }

                if (_log != null && (accumulatorCount > 0 || exchangerCount > 0))
                {
                    string accumulatorSample = "";
                    if (accumulatorCount > 0)
                    {
                        int sampleIndex = -1;
                        for (int i = 1; i < Math.Min(powerSystem.accCursor, powerSystem.accPool.Length); i++)
                        {
                            if (powerSystem.accPool[i].id != 0) { sampleIndex = i; break; }
                        }
                        if (sampleIndex >= 0)
                        {
                            PowerAccumulatorComponent sample = powerSystem.accPool[sampleIndex];
                            accumulatorSample = "; sample accumulator id=" + sample.id + " entityId=" + sample.entityId
                                + " charge=" + sample.inputEnergyPerTick + " J/tick, discharge="
                                + sample.outputEnergyPerTick + " J/tick, max=" + sample.maxEnergy
                                + " J, cur=" + sample.curEnergy + " J";
                        }
                    }

                    string exchangerSample = "";
                    if (exchangerCount > 0)
                    {
                        int sampleIndex = -1;
                        for (int i = 1; i < Math.Min(powerSystem.excCursor, powerSystem.excPool.Length); i++)
                        {
                            if (powerSystem.excPool[i].id != 0) { sampleIndex = i; break; }
                        }
                        if (sampleIndex >= 0)
                        {
                            PowerExchangerComponent sample = powerSystem.excPool[sampleIndex];
                            exchangerSample = "; sample exchanger id=" + sample.id + " entityId=" + sample.entityId
                                + " maxPoolEnergy=" + sample.maxPoolEnergy + " J, currPoolEnergy="
                                + sample.currPoolEnergy + " J, energyPerTick=" + sample.energyPerTick + " J/tick";
                        }
                    }

                    _log.LogDebug(
                        "PowerSystem import configured: accumulators=" + accumulatorCount
                        + " (capacity-clamped=" + accumulatorClamped + "), Energy Exchangers=" + exchangerCount
                        + " (buffer-clamped=" + exchangerClamped + ")" + accumulatorSample + exchangerSample);
                }
            }
            catch (Exception ex)
            {
                if (_log != null) _log.LogError("PowerSystem import configuration failed: " + ex);
            }
        }

        private static bool ApplyAccumulator(PowerSystem powerSystem, int index)
        {
            PowerAccumulatorComponent[] pool = powerSystem.accPool;
            if (pool == null || index <= 0 || index >= pool.Length) return false;
            PowerAccumulatorComponent component = pool[index];
            if (component.id == 0) return false;

            component.inputEnergyPerTick = _settings.AccumulatorMaxChargePower.InternalValue;
            component.outputEnergyPerTick = _settings.AccumulatorMaxDischargePower.InternalValue;
            component.maxEnergy = _settings.AccumulatorMaxStoredEnergy.InternalValue;
            if (component.curEnergy > component.maxEnergy)
            {
                component.curEnergy = component.maxEnergy;
            }
            pool[index] = component;
            return true;
        }

        private static bool ApplyExchanger(PowerSystem powerSystem, int index)
        {
            PowerExchangerComponent[] pool = powerSystem.excPool;
            if (pool == null || index <= 0 || index >= pool.Length) return false;
            PowerExchangerComponent component = pool[index];
            if (component.id == 0) return false;

            // Base-value semantics: set energyPerTick only. Do not clamp
            // CalculateActualEnergyPerTick; proliferator acceleration remains live.
            component.energyPerTick = _settings.EnergyExchangerBasePower.InternalValue;
            component.maxPoolEnergy = _settings.AccumulatorMaxStoredEnergy.InternalValue;
            if (component.currPoolEnergy > component.maxPoolEnergy)
            {
                component.currPoolEnergy = component.maxPoolEnergy;
            }
            pool[index] = component;
            return true;
        }

        private static void ApplyAccumulatorPrefab(PrefabDesc desc, long chargeJ, long dischargeJ, long capacityJ)
        {
            desc.inputEnergyPerTick = chargeJ;
            desc.outputEnergyPerTick = dischargeJ;
            desc.maxAcuEnergy = capacityJ;
        }
    }
}
