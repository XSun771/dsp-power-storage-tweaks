# PowerStorageTweaks — Task Plan

## Goal

Build the Dyson Sphere Program BepInEx mod **PowerStorageTweaks**:
global startup config for per-device accumulator charge/discharge power and stored-energy capacity,
plus energy exchanger shared base exchange power. No in-game UI. Decimal values in MW/GJ, range `(0, 1000000]`.

## Control rules

- Work in the user-approved phases below. **Do not start the next phase until the user confirms the current phase summary.**
- Every phase gets commits, a concise summary, and a review gate.
- Requirements are in `docs/requirements.md` (user-confirmed v0.5; energy exchanger base-power semantics + precision rules).
- Source repo: `C:\Users\77140\.dsh\cyberpunk2077\dsp-power-storage-tweaks`.
- Release zips / Thunderstore assets stay outside the source repo.

## Phase status

| Phase | Scope | Status |
| --- | --- | --- |
| Requirements | Requirements Q&A + written spec + user confirmation | v0.5 confirmed (2026-12-26) |
| Phase 1 | Technical validation + config skeleton | candidate complete; awaiting user confirmation |
| Phase 2 | Accumulator charge/discharge/capacity implementation | pending |
| Phase 3 | Energy Exchanger charge/discharge implementation | pending |
| Phase 4 | Hardening, compatibility, docs, release prep | pending |

## Phase 1 — approved scope and checklist

- [x] Update requirements through v0.4 and record user decisions.
- [x] Initialize Git, ignore build artifacts, make an initial commit.
- [x] Inspect existing DSP mod scaffolds/build setup and the installed game assembly/reference.
- [x] Locate accumulator, accumulator(full), energy exchanger types and fields/methods; record vanilla values where possible.
- [x] Determine whether capacity changes can be applied safely at code level; implementation details and validation requirements recorded in the phase 1 report.
- [x] Resolve requirement decisions: decimal MW/GJ defaults (`1.5`, `2.25`, `0.54`, `54`), full accumulator item HeatValue and energy exchanger buffer follow configured capacity, Energy Exchanger uses `BasePowerMW` base-value semantics with live proliferator acceleration.
- [x] Implement minimal BepInEx plugin: config path/sections/keys, decimal validation, fallback to vanilla, BepInEx logging. No gameplay patches in phase 1.
- [x] Build the plugin and run static/unit checks. **146 parser/conversion assertions pass.**
- [x] Run minimal in-game/log validation via Steam: config generation, decimal valid fields, invalid-field fallback warning, runtime prefab values, coexistence to main menu.
- [x] Write `docs/phase-1-technical-report.md` (findings, runtime evidence, unknowns, risks, recommended phase 2/3 approach).
- [x] Commit/tag phase 1 candidate, write phase summary, stop for user confirmation.

## Key choices already fixed

- Mod name: `PowerStorageTweaks`; repo `dsp-power-storage-tweaks`.
- Config: `BepInEx\config\PowerStorageTweaks.cfg`.
- Sections/keys in v0.4: `[Accumulator]` `MaxChargePowerMW`, `MaxDischargePowerMW`, `MaxStoredEnergyGJ`; `[EnergyExchanger]` `BasePowerMW`.
- Values: finite decimals allowed, `(0, 1000000]`; 0/negative/out-of-range/invalid text are invalid. Defaults: `1.5`, `2.25`, `0.54`, `54`.
- Invalid field: fall back to vanilla for that field only; log warning; other fields still apply.
- Scope: global, all saves/planets, existing + new, both accumulator states.
- Capacity raised: no free energy, full accumulator becomes not-full and resumes charging via the game's state machine.
- Capacity lowered: clamp current energy to new maximum.
- Full accumulator item: HeatValue also equals configured capacity (accepted by user; existing full items are redefined to new full capacity).
- Energy exchanger: one shared setting for both directions (native has one `energyPerTick`). User confirmed **base-value semantics**: `BasePowerMW` default 54 sets the base; live proliferator acceleration (Mk.III up to ×2) remains untouched. Internal buffer (`maxPoolEnergy`/`maxExcEnergy`) automatically follows accumulator capacity.

## Pre-next-phase confirmations

- User review of phase 1 report and gate: stage 2 must not start before confirmation.
- Precision rules confirmed (v0.5): floor to integer J/tick or J; values converting to below 1 J/tick (0.00006 MW = 60 W) or 1 J are invalid/fallback; config comments include the `1 J/tick = 0.00006 MW` reference. Stage 1 gate approval still pending.

## Errors / lessons

- Runtime probe launch via `DSPGAME.exe` exited before main menu because Steam was not running (`SteamAPI_Init() failed`); no probe data collected. Probe DLL removed from game plugins. Retry through Steam after resolving the unit conflict.
- Requirements conflict discovered during phase 1: integer-only MW/GJ has no legal numeric default matching vanilla accumulator values. Paused for user choice.
- A later Steam runtime-probe attempt was interrupted by the user; its temporary test plugin folders were later removed. Subsequent Steam runtime tests succeeded.
- Follow-up code inspection found `PowerExchangerComponent.CalculateActualEnergyPerTick` applies `Cargo.accTableMilli[inc]` live to the exchanger's own `energyPerTick`; standalone `PowerAccumulatorComponent` has no proliferator/inc field and no such multiplier. `PrefabDesc.maxExcEnergy` is the full accumulator item's `HeatValue`, so capacity changes must also update the exchanger buffer.
- Runtime test verified game 0.10.35 prefab values (accumulator 1.5/2.25 MW, 0.54 GJ; full item HeatValue 540 MJ; exchanger 54 MW, maxExcEnergy 540 MJ), config generation, valid decimals, invalid fallback, and 10-plugin coexistence.

## Phase gate notes

- Phase 1 is not full implementation. Do not proceed to phase 2 accumulator behavior without user review.
- If full→charging state transition cannot be done safely during implementation, pause and report options instead of forcing a workaround.
