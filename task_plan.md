# PowerStorageTweaks — Task Plan

## Goal

Build the Dyson Sphere Program BepInEx mod **PowerStorageTweaks**:
global startup config for per-device accumulator charge/discharge power and stored-energy capacity,
plus energy exchanger shared charge/discharge max power. No in-game UI. Decimal values in MW/GJ, range `(0, 1000000]`.

## Control rules

- Work in the user-approved phases below. **Do not start the next phase until the user confirms the current phase summary.**
- Every phase gets commits, a concise summary, and a review gate.
- Requirements are in `docs/requirements.md` (user-confirmed v0.2, integer-only).
- Source repo: `C:\Users\77140\.dsh\cyberpunk2077\dsp-power-storage-tweaks`.
- Release zips / Thunderstore assets stay outside the source repo.

## Phase status

| Phase | Scope | Status |
| --- | --- | --- |
| Requirements | Requirements Q&A + written spec + user confirmation | v0.3 confirmed; EEx semantics reopened for confirmation |
| Phase 1 | Technical validation + config skeleton | in_progress |
| Phase 2 | Accumulator charge/discharge/capacity implementation | pending |
| Phase 3 | Energy Exchanger charge/discharge implementation | pending |
| Phase 4 | Hardening, compatibility, docs, release prep | pending |

## Phase 1 — approved scope and checklist

- [x] Update requirements through v0.3 and record user decisions.
- [x] Initialize Git, ignore build artifacts, make an initial commit.
- [x] Inspect existing DSP mod scaffolds/build setup and the installed game assembly/reference.
- [x] Locate accumulator, accumulator(full), energy exchanger types and fields/methods; record vanilla values where possible.
- [ ] Determine whether capacity changes can be applied safely, especially full→charging transitions.
- **PARTLY RESOLVED**: decimal MW/GJ defaults (`1.5`, `2.25`, `0.54`, `54`) and full accumulator item HeatValue following capacity are confirmed. Energy Exchanger power semantics reopened: `energyPerTick` is real, proliferator boost is live, and a hard cap conflicts with default vanilla behavior. See `docs/phase-1-followup-energy-exchanger.md`.
- [ ] Implement minimal BepInEx plugin: config path/sections/keys, decimal validation, fallback to vanilla, BepInEx logging. **Skeleton implemented and compiled; awaiting EEx semantics before finalizing.**
- [x] Build the plugin and run static/unit checks available without full gameplay. **144 parser/conversion assertions pass (see progress.md).**
- [ ] Attempt a minimal in-game/log validation if safe and feasible; record exactly what was and was not validated.
- [ ] Write `docs/phase-1-technical-report.md` (findings, unknowns, test evidence, risks, recommended approach for phase 2).
- [ ] Commit/tag phase 1, write phase summary, stop for user confirmation.

## Key choices already fixed

- Mod name: `PowerStorageTweaks`; repo `dsp-power-storage-tweaks`.
- Config: `BepInEx\config\PowerStorageTweaks.cfg`.
- Sections/keys in v0.3: `[Accumulator]` `MaxChargePowerMW`, `MaxDischargePowerMW`, `MaxStoredEnergyGJ`; `[EnergyExchanger]` `MaxPowerMW`. EEx key/semantics pending follow-up confirmation.
- Values: finite decimals allowed, `(0, 1000000]`; 0/negative/out-of-range/invalid text are invalid. Defaults: `1.5`, `2.25`, `0.54`, `54`.
- Invalid field: fall back to vanilla for that field only; log warning; other fields still apply.
- Scope: global, all saves/planets, existing + new, both accumulator states.
- Capacity raised: no free energy, full accumulator becomes not-full and resumes charging via the game's state machine.
- Capacity lowered: clamp current energy to new maximum.
- Full accumulator item: HeatValue also equals configured capacity (accepted by user; existing full items are redefined to new full capacity).
- Energy exchanger: one shared setting for both directions is confirmed (native has one `energyPerTick`). **PROVISIONAL / reopened:** whether it sets only the base value (default 54, proliferator still live up to ×2) or also a hard actual cap. One parameter cannot both preserve default vanilla and be an actual hard cap; user choice pending.

## Current blockers (2026-12-26 follow-up)

- Awaiting user choice: Energy Exchanger power semantics (base-only recommended vs base+hard-cap vs cap-only).
- Awaiting user confirmation: Energy Exchanger internal buffer (`maxPoolEnergy` / `maxExcEnergy`, currently one full accumulator = 540 MJ) must automatically follow configured accumulator capacity; otherwise full-item HeatValue changes create/destroy energy.

## Errors / lessons

- Runtime probe launch via `DSPGAME.exe` exited before main menu because Steam was not running (`SteamAPI_Init() failed`); no probe data collected. Probe DLL removed from game plugins. Retry through Steam after resolving the unit conflict.
- Requirements conflict discovered during phase 1: integer-only MW/GJ has no legal numeric default matching vanilla accumulator values. Paused for user choice.
- A later Steam runtime-probe attempt was interrupted by the user; its temporary test plugin folders were removed. No game/config file was generated by that attempt. Do not retry until new semantics are settled.
- Follow-up code inspection found `PowerExchangerComponent.CalculateActualEnergyPerTick` applies `Cargo.accTableMilli[inc]` live to the exchanger's own `energyPerTick`; standalone `PowerAccumulatorComponent` has no proliferator/inc field and no such multiplier. `PrefabDesc.maxExcEnergy` is the full accumulator item's `HeatValue`, so capacity changes must also update the exchanger buffer.

## Phase gate notes

- Phase 1 is not full implementation. Do not proceed to phase 2 accumulator behavior without user review.
- If full→charging state transition cannot be done safely, pause and report options instead of forcing a workaround.
