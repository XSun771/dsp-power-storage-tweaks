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
| Phase 1 | Technical validation + config skeleton | complete — user approved 2026-12-26; merged to main |
| Phase 2 | Accumulator charge/discharge/capacity implementation | complete — user confirmed in-game retest 2026-12-26; merged to main (`4e65220`) |
| Phase 3 | Energy Exchanger base-power implementation | complete — user confirmed 2026-12-26; merged to main (`c9bf936`) |
| Phase 4 | Hardening, compatibility, docs, release prep | complete — user confirmed 2026-12-26; v1.0.0 release |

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
- Sections/keys in v0.5: `[Accumulator]` `MaxChargePowerMW`, `MaxDischargePowerMW`, `MaxStoredEnergyGJ`; `[EnergyExchanger]` `BasePowerMW`.
- Values: finite decimals allowed, `(0, 1000000]`; 0/negative/out-of-range/invalid text are invalid. Defaults: `1.5`, `2.25`, `0.54`, `54`.
- Invalid field: fall back to vanilla for that field only; log warning; other fields still apply.
- Scope: global, all saves/planets, existing + new, both accumulator states.
- Capacity raised: no free energy, full accumulator becomes not-full and resumes charging via the game's state machine.
- Capacity lowered: clamp current energy to new maximum.
- Full accumulator item: HeatValue also equals configured capacity (accepted by user; existing full items are redefined to new full capacity).
- Energy exchanger: one shared setting for both directions (native has one `energyPerTick`). User confirmed **base-value semantics**: `BasePowerMW` default 54 sets the base; live proliferator acceleration (Mk.III up to ×2) remains untouched. Internal buffer (`maxPoolEnergy`/`maxExcEnergy`) automatically follows accumulator capacity.

## Phase 2 — implementation checklist (candidate)

- [x] User approved phase 1 and authorized phase 2; phase 1 merged to `main` (`deb9d53`); new branch `stage/2-accumulator`.
- [x] Apply configured accumulator charge/discharge/capacity to prefab definitions (both accumulator/full items) and `AccumulatorRuntime.EnsureDefinitions` once prefab data is ready.
- [x] Update full accumulator item HeatValue and all energy exchanger prefab `maxExcEnergy` to configured capacity.
- [x] Harmony postfixes on `PowerSystem.NewAccumulatorComponent`, `NewExchangerComponent`, and `Import`; clamp curEnergy/currPoolEnergy when capacity is lower; do not alter `energyPerTick` in phase 2.
- [x] Build version 0.2.0; 146 parser/conversion assertions pass; no compile warnings.
- [x] Synthetic main-menu New tests at VFPreload complete: new accumulator/full/exchanger component fields and definitions correct.
- [x] Real-save Import test (copied save, config 10/20/0.25): 6 PowerSystem imports, 992 accumulators and 18 energy exchangers all applied/clamped; `energyPerTick` unchanged; evidence in `docs/phase-2-report.md`.
- [ ] Full automated save-load/tick-level verification list (charge/discharge over time, raising capacity without fill, full-state transition, pickup/re-place, save/load round-trip). Automated load hit a game-side `DysonSphereSegmentRenderer.Init` NullReferenceException after import; however, the user installed the plugin, loaded an old save and confirmed in-game that the modification now works (2026-12-26). The remaining deep tests stay in the phase 4 hardening list.
- [x] Write `docs/phase-2-report.md`; validate no gameplay-source changes beyond accumulator/buffer scope.
- [x] Restore original saves and default config; remove test plugins; shut down game/Steam.

## Phase 3 — implementation checklist (candidate)

- [x] User confirmed phase 2 passed and authorized phase 3; merged stage 2 to main (`4e65220`); created branch `stage/3-energy-exchanger`.
- [x] Extend `EnsureDefinitions` to set every power-exchanger prefab `exchangeEnergyPerTick = floor(BasePowerMW × 1,000,000 / 60)` while retaining `maxExcEnergy = capacityJ`.
- [x] Extend `ApplyExchanger` (used by `NewExchangerComponent` and `Import` postfixes) to set `component.energyPerTick = BasePowerJ`; do not touch `CalculateActualEnergyPerTick` or cap the live proliferator boost.
- [x] Version 0.3.0 built; 146 parser assertions pass.
- [x] Synthetic main-menu test with temporary `BasePowerMW=100`: prefab and new component baseJ=1,666,666; no-proliferator actual = 1,666,666 both directions; Mk.III (`inc=4`) actual = 3,333,332 both directions (not hard-capped); simulated stale import application → baseJ=1,666,666, buffer=5,400,000,000.
- [x] Restore user config (150 / 225 / 5.4 / 54) and remove test driver; leave 0.3.0 plugin installed; no save loaded/modified by phase 3 synthetic test.
- [x] Write `docs/phase-3-report.md`.
- [x] Real-save/load full-game confirmation of BasePowerMW. User confirmed phase 3 in real gameplay; their successful 0.3.0 session log (2026-12-26 16:25) shows 992 accumulators / 18 Energy Exchangers imported with `energyPerTick=9,000,000` (BasePowerMW=540), a new Energy Exchanger with `energyPerTick=9,000,000`, and no PowerStorageTweaks warning/error.
- [x] Commit/tag phase 3 candidate and wait for user confirmation.

## Phase 4 — release hardening checklist (candidate)

- [x] User confirmed phase 3 passed and authorized phase 4; merged stage 3 to `main` (`c9bf936`); created branch `stage/4-release`.
- [x] Bumped version to 1.0.0 (ModInfo + AssemblyInfo); rebuilt and verified ProductVersion.
- [x] Expanded parser/boundary tests from 146 to 172 assertions (large values, min representable power/capacity, just-below-min, all-invalid fallback); all pass.
- [x] Reviewed runtime path/performance/logging: no per-tick patches, postfixes only on new/import, Update early-returns after definitions; exception handling retained.
- [x] Reviewed the user's successful 0.3.0 real-session logs: 10 plugins, 6 PowerSystem imports, 992 accumulators (25 clamped, one preserved at 3,174,344,239 J), 18 Energy Exchangers (1 buffer clamped, energyPerTick=9,000,000 J/tick), new EEx/new accumulator configured; no PowerStorageTweaks warning/error; Player.log no Exception/ERROR.
- [x] Installed final 1.0.0 build and ran main-menu smoke test with current user config (150 / 225 / 10.8 / 540): effective settings and definitions logged, zero plugin warnings/errors. Game left running at main menu.
- [x] Expanded README into full user guide (install, config, semantics, precision, troubleshooting, verified environment, build/test, license).
- [x] Added LICENSE (MIT), ACKNOWLEDGEMENTS.md, CHANGELOG.md.
- [x] Wrote `docs/phase-4-report.md` with acceptance notes and known residual verification gaps.
- [x] Created release assets outside repo: `dsp-release-assets/power-storage-tweaks/thunderstore/*`, `promo/thumbnail.png`, `packages/PowerStorageTweaks-1.0.0.zip`; built and verified package/hash.
- [x] Copied repo README/CHANGELOG to release assets and updated release-assets root README.
- [x] User confirmed phase 4 (2026-12-26); stage 4 merged to `main` and final `v1.0.0` tag created. Local release artifacts complete. Thunderstore upload not performed (no account authorization/token in the environment).

## Errors / lessons

- Runtime probe launch via `DSPGAME.exe` exited before main menu because Steam was not running (`SteamAPI_Init() failed`); no probe data collected. Probe DLL removed from game plugins. Retry through Steam after resolving the unit conflict.
- Requirements conflict discovered during phase 1: integer-only MW/GJ has no legal numeric default matching vanilla accumulator values. Paused for user choice.
- A later Steam runtime-probe attempt was interrupted by the user; its temporary test plugin folders were later removed. Subsequent Steam runtime tests succeeded.
- Follow-up code inspection found `PowerExchangerComponent.CalculateActualEnergyPerTick` applies `Cargo.accTableMilli[inc]` live to the exchanger's own `energyPerTick`; standalone `PowerAccumulatorComponent` has no proliferator/inc field and no such multiplier. `PrefabDesc.maxExcEnergy` is the full accumulator item's `HeatValue`, so capacity changes must also update the exchanger buffer.
- Runtime test verified game 0.10.35 prefab values (accumulator 1.5/2.25 MW, 0.54 GJ; full item HeatValue 540 MJ; exchanger 54 MW, maxExcEnergy 540 MJ), config generation, valid decimals, invalid fallback, and 10-plugin coexistence.

## Phase gate notes

- All four phases are complete after user confirmation. `main` contains the final v1.0.0 release; final tag `v1.0.0` created.
- Release assets are prepared. Thunderstore upload has not been performed because no authenticated upload method/token was available; uploading the prepared zip is the only remaining external delivery step.
- If full→charging state transition cannot be done safely during implementation, pause and report options instead of forcing a workaround.
