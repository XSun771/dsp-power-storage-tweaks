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

## Phase 1 technical research

(To be filled after inspecting existing scaffolds, game assembly, and decompiled references.)
