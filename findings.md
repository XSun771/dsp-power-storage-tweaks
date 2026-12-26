# Findings — PowerStorageTweaks

## Requirements (user-approved, 2026-12-26)

- Integer-only values in MW / GJ; valid range `(0, 1000000]`; decimals invalid.
- Global config, all saves/planets, existing and new devices; all accumulator and energy exchanger instances.
- Accumulator and accumulator(full) share the same capacity/charge/discharge settings and may be handled as an item.
- No energy is created; capacity decrease clamps energy; capacity increase keeps current energy, so a formerly full accumulator becomes not-full and resumes charging through the game state machine.
- Energy exchanger: only maximum charge power and maximum discharge power; other parameters untouched.
- Config: `BepInEx\config\PowerStorageTweaks.cfg`; auto-generated; per-field fallback to vanilla + BepInEx warning; startup only; no hot reload, no in-game UI.
- Target: current installed DSP + BepInEx 5.4.23.3; coexist with installed mods such as SmartWarningIcons, QuickRemoteStorageBox, StationLogicRules.
- Development gates: Phase 1 technical validation + config skeleton; stop for user confirmation before phase 2.

## Phase 1 technical research (interim)

Detailed write-up: `docs/phase-1-interim-findings.md`.

- Game assembly (current local file): `DSPGAME_Data\Managed\Assembly-CSharp.dll`; BepInEx 5.4.23.3.
- Useful decompiled types in `C:\Users\77140\.dsh\cyberpunk2077\dsp\reference\decompiled\game-api-full\`:
  - `PowerSystem.cs` (accPool/excPool; Update charges/discharges; New/Import methods)
  - `PowerAccumulatorComponent.cs`, `PowerExchangerComponent.cs`, `PowerDesc.cs`, `PrefabDesc.cs`
  - `PlanetFactory.cs` CreateEntity lines ~994–1007
  - `PlayerAction_Build.cs` DoDismantleObject lines ~542–555
  - `UIAccumulatorWindow.cs`, `UIPowerExchangerWindow.cs`, `ItemProto.cs`
- Internal energy is per-tick (`long`). UI power W = per-tick value × 60.
- Published/current vanilla values: accumulator input 1.50 MW (25,000 J/tick), output 2.25 MW (37,500 J/tick), capacity 540 MJ (540,000,000 J = 0.54 GJ); energy exchanger base 54 MW both directions (900,000 J/tick). Sources: dsp-wiki Accumulator and Energy_Exchanger pages. Runtime verification still needed.
- **Blocker**: integer-only MW/GJ cannot represent vanilla accumulator defaults. Options A (allow decimals), B (kW/MJ integers), C (blank = vanilla; integer explicit values). Waiting for user choice.
- Accumulator building: one `PowerAccumulatorComponent`; full state is `curEnergy == maxEnergy`, not a separate building entity. Full item HeatValue is global; CreateEntity reads it on placement; DoDismantleObject compares full item HeatValue to current maxEnergy. Adjusting capacity must account for the full item HeatValue or pickup/place can lose energy.
- Energy exchanger: only one `energyPerTick` base for both directions; `CalculateActualEnergyPerTick(isOutput)` applies proliferator/tech bonus (`Cargo.accTableMilli`) up to 108 MW. Separate charge/discharge config needs direction-based patching/capping. Need user decision whether configured max is a hard cap including bonuses.
- Runtime probe: probe plugin built and loaded by BepInEx (10 plugins), but direct DSPGAME.exe launch exited with SteamAPI_Init failed because Steam was not running. Probe folder removed. Try via Steam after decision.

## 2026-12-26 — user decisions after interim findings

- Finding 1: user chose **Option A: keep MW/GJ and allow decimals**. Defaults `1.5`, `2.25`, `0.54`, `54`; valid range `(0, 1000000]`.
- Finding 2: user accepts full accumulator item `HeatValue` = new configured capacity; all existing full items are reconfigured to the new full capacity.
- Finding 3: user chose **not to split Energy Exchanger charge/discharge**. One shared `[EnergyExchanger] MaxPowerMW` (per device) applies to both directions and is an actual-power hard cap, including proliferator/tech bonuses.
- Requirements updated to v0.3. Config now has four fields.
