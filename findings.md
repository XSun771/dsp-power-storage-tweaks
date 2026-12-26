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

## 2026-12-26 — follow-up: Energy Exchanger power and proliferator (user questioned)

Detailed report: `docs/phase-1-followup-energy-exchanger.md`.

- `PowerExchangerComponent.energyPerTick` is real and used by PowerSystem every tick. `InputCaps`/`OutputCaps` and `InputUpdate`/`OutputUpdate` all use `CalculateActualEnergyPerTick`; it is loaded from `PrefabDesc.exchangeEnergyPerTick` in `NewExchangerComponent`/`Import`. Energy Exchanger charges/discharges its own `currPoolEnergy` and swaps one empty<->full accumulator item when the pool reaches `maxPoolEnergy`.
- Energy Exchanger does NOT read `PowerAccumulatorComponent.inputEnergyPerTick` / `outputEnergyPerTick`; those are only used in the standalone `accPool` branch of `PowerSystem.Update`. Changing accumulator config to 100 MW does not change exchanger speed.
- Standalone accumulators: `PowerAccumulatorComponent` has no inc/proliferator field, and the standalone power loop never calls `Cargo.accTableMilli`. A configured 100 MW building remains 100 MW.
- Energy Exchanger: `CalculateActualEnergyPerTick(isOutput=false)` takes an inc level from empty accumulator items via `split_inc`; output uses `poolInc`. Formula: `energyPerTick + (long)((double)energyPerTick * Cargo.accTableMilli[num] + 0.1)`. This is a live computation. `Cargo.accTableMilli = {0, .25, .5, .75, 1.0, ... 2.5}`; Mk.I/II/III inc levels 1/2/4 => +25%/+50%/+100%. Base 54 MW + Mk.III => 108 MW.
- The live bonus is applied to the Energy Exchanger's own base, not to the accumulator's configured 100 MW.
- Conflict: a single `MaxPowerMW` that both sets the base and is an actual hard cap cannot preserve unmodified vanilla 54→108 behavior. Options: A base semantics (recommended; default 54; actual can be 2× with Mk.III), B two keys base + actual cap (defaults 54/108), C cap only at 108 with base fixed 54 (cannot raise base). Awaiting user choice.
- New capacity coupling: `PrefabDesc` sets `maxExcEnergy = LDB.items.Select(fullId).HeatValue` (full accumulator item), and exchanger components get `maxPoolEnergy = desc.maxExcEnergy`. If accumulator capacity/full HeatValue changes, exchanger buffer must follow automatically or one cycle creates/destroys energy. Awaiting user confirmation.
- User interrupted a Steam runtime-probe attempt; temporary plugin folders were removed from the game, no config generated, no game/Steam process running. Runtime values still not verified locally.

## 2026-12-26 — v0.4 decisions and runtime-confirmed values

- User chose Energy Exchanger Option A (base semantics): key `BasePowerMW`, default 54, set base `energyPerTick`; live proliferator boost remains. User also accepted automatic Energy Exchanger buffer coupling to accumulator capacity. Requirements v0.4.
- Runtime probe (game 0.10.35, BepInEx 5.4.23.3) confirmed:
  - Item 2206 蓄电器: HeatValue 0, input 25,000 J/tick, output 37,500 J/tick, maxAcuEnergy 540,000,000 J.
  - Item 2207 蓄电器（满）: HeatValue 540,000,000 J, same accumulator prefab values.
  - Item 2209 能量枢纽: exchangeEnergyPerTick 900,000 (54 MW), maxExcEnergy 540,000,000 J (same as full item HeatValue).
- Actual Steam launch with final plugin generated `BepInEx\config\PowerStorageTweaks.cfg`; default log read all four effective settings. Invalid-field runtime test: abc invalid -> warning + fallback 2.25 MW/37,500 J/tick while 2.5 valid decimal and 1e2 valid numeric took effect. Default smoke test with 9 existing mods had zero warning/error lines.
- Rounding implementation: power J/tick = floor(MW*1,000,000/60); stored J = floor(GJ*1,000,000,000). Tiny positive values mapping below 1 J/tick (0.00006 MW = 60 W) or 1 J are treated as invalid/fallback; user confirmed (v0.5) and requires the `1 J/tick = 0.00006 MW` reference as a generated config comment. Added bilingual comment references to all power descriptions (and analogous `1 J = 0.000000001 GJ` for capacity).
- Phase 1 report: `docs/phase-1-technical-report.md`.

## 2026-12-26 — phase 2 implementation findings

- Applied config through Harmony postfixes on `PowerSystem.NewAccumulatorComponent`, `NewExchangerComponent`, and `Import`; also update global prefab/item definitions after LDB prefabs load (`AccumulatorRuntime.EnsureDefinitions`).
- Updating prefabDesc fields for 2206/2207 and full item HeatValue, and every power-exchanger prefab maxExcEnergy, is needed for new/imported instances and reflected component fields. `Plugin.Update` applies definitions once prefabs are non-null.
- Synthetic New test confirmed Harmony postfix runs for new components with config 10/20/0.25: accumulator charge=166666/discharge=333333/max=250000000/cur=0; full-item path after curEnergy=HeatValue has cur=max=250000000; exchanger maxPoolEnergy=250000000, curr=0, energyPerTick=900000 unchanged; emptyId=2206/fullId=2207.
- Real-save import test confirmed 6 PowerSystem imports with 992 accumulators and 18 energy exchangers; all 992 accumulator curEnergy and all 18 exchanger currPoolEnergy were clamped to 250M (config 0.25 GJ). Logged sample fields match configured values and energyPerTick stayed 900000.
- Automated full save load after import hit a NullReferenceException at `DysonSphereSegmentRenderer.Init` (game renderer), not from PowerStorageTweaks. Full gameplay/tick-level tests remain unverified; see `docs/phase-2-report.md`.

## 2026-12-26 — user retest no effect: actual cause was missing plugin

- User live config had 150 MW / 225 MW / 54 GJ; live log had no PowerStorageTweaks lines and `BepInEx\plugins\PowerStorageTweaks` was absent. Changing the cfg without the DLL installed cannot change behavior.
- Installed the 0.2.0 candidate DLL, closed the game normally and restarted; log now shows module load, effective settings (150 MW = 2,500,000 J/tick; 225 MW = 3,750,000 J/tick; 54 GJ = 54,000,000,000 J) and definitions applied (HeatValue/buffer = 54,000,000,000 J). Game left running at main menu for the user to load the save and retest.

## 2026-12-26 — phase 3 Energy Exchanger base power

- User confirmed phase 2 in actual game after installing the 0.2.0 DLL (it was absent during the prior no-effect test). Phase 2 approved; phase 3 started.
- Phase 3 sets every `PowerExchangerComponent.energyPerTick` and prefab `exchangeEnergyPerTick` from `BasePowerMW`; retains live `CalculateActualEnergyPerTick` (proliferator acceleration) with no hard cap.
- Synthetic main-menu test at BasePowerMW=100: baseJ=1,666,666, no-proliferator both directions 1,666,666, Mk.III inc=4 both directions 3,333,332; stale values imported into same method become new base; maxPool follows capacity 5.4 GJ (5.4e9 J). See docs/phase-3-report.md.
- User config `150/225/5.4/54` restored after tests; plugin 0.3.0 installed; game/Steam closed; no save touched by phase3 test.

## 2026-12-26 — phase 4 hardening and release

- User confirmed phase 3; successful 0.3.0 user session log with current settings shows 10 plugins, 6 PowerSystem imports (992 accumulators, 18 Energy Exchangers), 25 accumulator clamps, 1 EEx buffer clamp, all EEx energyPerTick=9,000,000 (BasePowerMW 540), one preserved accumulator 3,174,344,239 J, new EEx and new accumulator; no PowerStorageTweaks warning/error.
- Final candidate 1.0.0: 172 parser assertions pass; final build hash 62AAABB85A05573A770456ABF18E01E7B17FD5F327ABF4352DBDC1D139CD8B10.
- Final 1.0.0 main-menu smoke with config 150/225/10.8/540 shows definitions applied and zero plugin warnings/errors.
- Release assets prepared outside repo: final package PowerStorageTweaks-1.0.0.zip hash CECA09965AA57533BE93554B1E62F568C8D6A5FD62224C176F5F4B3F55987007 (30,991 bytes, after adopting GitHub initial LICENSE); icon/thumbnail generated. User confirmed phase 4; v1.0.0 final tag and main merge. Thunderstore upload still not performed (no account authorization/token or CLI available).
- Residual known unverified areas (not new defects): full state dismantle/pickup/re-place, long-duration extreme-capacity behavior, very broad mod compatibility. Core paths user-confirmed.
