# Progress Log — PowerStorageTweaks

## 2026-12-26

- Requirements spec v0.1 produced and reviewed by user.
- User confirmed all points except decimals: **integer-only**.
- Phase 1 authorized by user message: "其它我全部确认OK，请继续."
- Created planning files (`task_plan.md`, `findings.md`, `progress.md`).
- Next: update requirements to v0.2; initialize Git; inspect existing DSP scaffolds and game internals.

### Tests

#### 2026-12-26 — Git and research setup

- Updated requirements to v0.2 (integer-only) and recorded user confirmation.
- `git init -b main`; initial commit `bfdca82` (docs/requirements + plans + .gitignore).
- Created branch `stage/1-technical-validation`.
- Found existing DSP scaffold references: previous mods build with `dsp\tools\roslyn\tasks\net472\csc.exe` and .NET Framework 4.8 refs; BepInEx 5.4.23.3 installed.
- Fully decompiled Assembly-CSharp to `dsp\reference\decompiled\game-api-full` for read-only analysis.
- Found unit/default blocker and full-state/item behavior; see `docs/phase-1-interim-findings.md`.

#### Runtime probe attempt

- Built temporary `PowerStorageResearchProbe.dll` (outside repo) and placed in `BepInEx\plugins\PowerStorageResearchProbe`.
- Direct `DSPGAME.exe` launch reached BepInEx plugin load (10 plugins, probe loaded) but exited at ~30s with `SteamAPI_Init() failed` because Steam was not running. No PROBE data.
- Removed probe plugin folder; no game files/saves were changed. Need to retry via Steam after user resolves unit/default decision.

#### User decisions after interim findings

- Decimal MW/GJ allowed (Option A); defaults 1.5, 2.25, 0.54, 54.
- Full accumulator item HeatValue follows new capacity; accepted.
- Energy Exchanger uses one shared `MaxPowerMW` with an actual-power hard cap including proliferator/tech bonuses.
- Requirements updated to v0.3; Git docs commit to follow.

### 2026-12-26 — phase 1 config skeleton (in progress)

- Implemented `src/ConfigRules.cs` (pure parser, decimal MW/GJ validation, vanilla fallback, MW->J/tick and GJ->J conversions floored) plus `src/ModConfig.cs` / `src/Plugin.cs` BepInEx binding and logging; `build.ps1` uses Roslyn csc 9.0 and net48 refs.
- Config defaults: Accumulator 1.5 / 2.25 / 0.54; EnergyExchanger 54 (v0.3 semantics pending follow-up).
- `tests/run-tests.ps1`: 144 assertions passed, 0 failed. Build produced `bin\PowerStorageTweaks.dll` (16,896 bytes). No gameplay patches exist; phase 1 only.
- A Steam runtime probe was interrupted by the user; leftover test plugin folders were removed; no config file was generated and Steam/game are not running. Runtime verification still pending.

### 2026-12-26 — follow-up investigation after user questioned Energy Exchanger power

- Confirmed `energyPerTick` is actually used; see `docs/phase-1-followup-energy-exchanger.md`.
- Standalone accumulator has no live proliferator multiplier; Energy Exchanger has a live multiplier from accumulator item inc level applied to its own `energyPerTick`.
- Hard-cap semantics now conflict with default vanilla behavior; awaiting user choice of base vs hard-cap options.
- New: `maxPoolEnergy`/`maxExcEnergy` equals full accumulator item HeatValue; capacity change must link exchanger buffer. Awaiting confirmation.

### 2026-12-26 — v0.4 decisions and phase 1 runtime verification

- User confirmed Energy Exchanger Option A (base-value semantics), renamed key to `BasePowerMW` default 54, and accepted automatic Energy Exchanger buffer coupling to accumulator capacity. Requirements updated to v0.4.
- Renamed code constants/property/log from `MaxPowerMW` to `BasePowerMW`; unit tests **146 pass, 0 failed**.
- Steam runtime prefab probe (game 0.10.35, BepInEx 5.4.23.3) after waiting for `prefabDesc` to load:
  - id 2206 蓄电器: heat 0; inputJ=25000; outputJ=37500; maxAcuJ=540000000.
  - id 2207 蓄电器（满）: heat=540000000; inputJ=25000; outputJ=37500; maxAcuJ=540000000.
  - id 2209 能量枢纽: isExchanger=true; exchangeJ=900000; maxExcJ=540000000.
- First-start runtime test generated `BepInEx\config\PowerStorageTweaks.cfg` with four keys; default log matched the defaults.
- Invalid-config runtime test: `MaxChargePowerMW=2.5`, `MaxDischargePowerMW=abc`, `BasePowerMW=1e2`; logged one warning for abc and effective charge=2.5 MW (41666 J/tick), discharge=2.25 MW fallback, base=100 MW (1666666 J/tick). Game started normally. Final binary re-test shows warning once.
- Final smoke test: game + 9 existing mods (10 plugins incl. PowerStorageTweaks) loaded to main menu with zero warning/error lines; no changes to other mods. Test plugin folders removed afterwards; Steam and game shut down. Default generated config remains in game config folder. Save files not edited.
- Final report written: `docs/phase-1-technical-report.md`.
- Outstanding: user confirmation of phase 1 and of the tiny-value precision boundary (values mapping below 1 J/tick or 1 J are treated as invalid/fallback). Phase 2 not started.

### 2026-12-26 — v0.5 precision confirmation and config comments

- User accepted floor conversion to integer J/tick or J and the rule that positive values below 1 J/tick or 1 J are invalid/fallback; requires `1 J/tick = 0.00006 MW` as a comment in the generated config.
- Added bilingual granularity references to all three power field descriptions (`1 J/tick = 0.00006 MW`) and a capacity analog (`1 J = 0.000000001 GJ`). Requirements updated to v0.5.
- Unit tests: 146 pass. Final build `bin\PowerStorageTweaks.dll`: 18,944 bytes, SHA-256 `FC6F8D699A6A3B84E95AC0B35F93DCE44E5D1B4C5BE19550281E4FF0630F7417`.
- Runtime first-start test with plugin + Steam: game 0.10.35 loaded; regenerated config comments contain the conversion references for all power fields and the capacity field; effective settings defaults logged; no warning/error. Test plugin removed, Steam/game shut down; regenerated default config left in `BepInEx\config\PowerStorageTweaks.cfg`.
- Stage 1 gate still pending explicit user approval; phase 2 not started.

### 2026-12-26 — phase 2: accumulator implementation

- User approved phase 1 and authorized phase 2. Fast-forwarded `main` to `deb9d53` and created branch `stage/2-accumulator`.
- Added `src/AccumulatorRuntime.cs` (global prefab definitions, new component/import hooks, clamp, logging) and `src/AccumulatorPatches.cs` (Harmony postfixes for `PowerSystem.NewAccumulatorComponent`, `NewExchangerComponent`, `Import`).
- `Plugin.Awake` installs Harmony patches; `Update` calls EnsureDefinitions until LDB prefabs are ready; `OnDestroy` unpatches. Build refs include `0Harmony.dll`; version 0.2.0. Phase 2 does not modify `energyPerTick`.
- Build: 26,624 bytes, SHA-256 `53CDD1433E67AE60629E4A5D148CA5A13B667797E771FC322BCD634ADC80A20F`; 146 parser assertions pass.
- Synthetic main-menu test (after VFPreload.done) with config 10/20/0.25 GJ:
  - prefab definitions: both accumulator prefabs input 166666, output 333333, max 250000000; full HeatValue 250000000; exchanger maxExcEnergy 250000000.
  - new empty accumulator: charge/discharge/max correct; new full accumulator (new + later curEnergy=HeatValue) cur=250000000=max; new exchanger maxPoolEnergy=250000000, curr=0, energyPerTick=900000. Markers: PSTDRIVER SYNTHETIC DONE.
- Real-save import test (copy of `_lastexit_.dsv`, config 10/20/0.25 GJ): 6 PowerSystem import postfix logs: accumulators 291, 376, 25, 25, 275, 0 = 992; all 992 clamped to 250,000,000 J; Energy Exchangers 0, 0, 0, 1, 16, 1 = 18; all 18 currPoolEnergy clamped to 250,000,000 J; sample `energyPerTick=900000` unchanged.
- Full load did NOT complete: after imports the game hit `DysonSphereSegmentRenderer.Init` NullReferenceException; no PowerStorageTweaks error. Subsequent attempts to load with the actual Continue handler after VFPreload wait ended before invocation. So gameplay/tick-level tests remain unverified.
- Test cleanup: restored full `Save` directory from identical backup (17 files hash-match); removed `PST-stage2-test.*`; restored default config 1.5/2.25/0.54/54; removed PowerStorageTweaks and test driver from game plugins; Steam/game off.
- Wrote `docs/phase-2-report.md`. Awaiting user confirmation; phase 3 not started.

### 2026-12-26 — user retest reported no effect (root cause: plugin not installed)

- User set `MaxChargePowerMW = 150`, `MaxDischargePowerMW = 225`, `MaxStoredEnergyGJ = 54`, loaded an old save and placed a new empty accumulator; panel still showed 1.5 MW and old-style capacity wave.
- Root cause: `BepInEx\plugins\PowerStorageTweaks` did not exist, and the live BepInEx log had no PowerStorageTweaks lines. The stage 2 build was removed during earlier test cleanup and was not installed back into the game; editing the cfg alone does nothing.
- Fix: copied `bin\PowerStorageTweaks.dll` (0.2.0, SHA-256 53CDD143...) to `BepInEx\plugins\PowerStorageTweaks\PowerStorageTweaks.dll`, gracefully closed the game (normal window close; it auto-saved to last exit), restarted it.
- Fresh log verifies: Loading [PowerStorageTweaks 0.2.0], effective charge=150 MW (2,500,000 J/tick), discharge=225 MW (3,750,000 J/tick), stored=54 GJ (54,000,000,000 J), BasePower=54 MW; accumulator runtime patches applied; definitions applied with full accumulator HeatValue=54,000,000,000 J and Energy Exchanger buffer=54,000,000,000 J. No plugin warning/error.
- Left the game running at the main menu with the plugin installed for the user to Continue/load the old save and retest. Config values left untouched.
- Note for retest: 54 GJ = 100 × original 0.54 GJ; old accumulators keep current energy (33.8 MJ / 161 MJ screenshots), so the water wave relative to 54 GJ will look near empty (about 0.06% / 0.30%) — expected until charged.

### 2026-12-26 — phase 2 approved; phase 3 Energy Exchanger base power

- User confirmed: after installing the DLL and reloading, phase 2 modification worked; phase 2 approved and phase 3 authorized. Fast-forwarded `main` to `4e65220`; created branch `stage/3-energy-exchanger`.
- Extended `AccumulatorRuntime.EnsureDefinitions` to set power-exchanger prefab `exchangeEnergyPerTick = floor(BasePowerMW × 1,000,000 / 60)` while preserving `maxExcEnergy = capacityJ`.
- Extended `ApplyExchanger` (called from `PowerSystem.NewExchangerComponent` and `PowerSystem.Import` postfixes) to set `energyPerTick = BasePowerJ`; no clamping of `CalculateActualEnergyPerTick`, so proliferator boost stays live. Version 0.3.0.
- Build: 26,624 bytes, SHA-256 `A400E9ED439662B2650D6E21D0D230177AA229FED47A6D0AFC79E201FF1383B8`; 146 parser assertions pass.
- Phase 3 synthetic main-menu test (VFPreload.done) with temporary config `MaxChargePowerMW=150`, `MaxDischargePowerMW=225`, `MaxStoredEnergyGJ=5.4`, `BasePowerMW=100` (only BasePower changed from user's live 54):
  - definitions: `excPrefabBaseJ=1666666`, `excMaxJ=5400000000`, accumulator prefab 2,500,000 / 3,750,000 / 5.4e9; fullHeat 5.4e9.
  - new exchanger: baseJ=1,666,666; maxPoolJ=5.4e9; currPool=0; emptyId=2206/fullId=2207.
  - actual no-proliferator charge/output both 1,666,666; Mk.III inc=4 charge/output both 3,333,332 (≈199.99992 MW, live ×2, not capped).
  - simulated stale import values (900000/540000000) then `OnPowerSystemImported`: baseJ=1,666,666, maxPoolJ=5.4e9, currPool=0.
  - PSTDRIVER3 TESTS DONE. Plugin 0.3.0 installed; driver removed; user config restored exactly (150/225/5.4/54); Steam/game closed; no save loaded/modified in phase 3 synthetic test.
- Wrote `docs/phase-3-report.md`; awaiting user confirmation of phase 3; phase 4 not started.

### 2026-12-26 — phase 4 hardening and release candidate

- User confirmed “阶段3验收完毕，请继续阶段4”; merged stage 3 into `main` (`c9bf936`) and created branch `stage/4-release`.
- Final release candidate version **1.0.0**; expanded parser tests 146 → **172 pass** (large real-style values, min resolution, just-below-min, all-invalid fallback).
- Final build `bin\PowerStorageTweaks.dll`: 26,624 bytes, SHA-256 `62AAABB85A05573A770456ABF18E01E7B17FD5F327ABF4352DBDC1D139CD8B10`, ProductVersion 1.0.0.
- Reviewed user's successful 0.3.0 session logs with config 150/225/5.4/540: 10 plugins loaded; 6 PowerSystem imports covering 992 accumulators (25 clamped; one preserved at 3,174,344,239 J) and 18 Energy Exchangers (1 buffer clamped; all energyPerTick=9,000,000 J/tick); new EEx (`maxPoolEnergy=5.4e9`, `energyPerTick=9e6`) and new accumulator (`charge=2.5e6`, discharge=3.75e6, max=5.4e9, cur=0) configured; no PowerStorageTweaks warnings/errors, Player.log no Exception/ERROR.
- Installed final 1.0.0 and started game with current config 150/225/10.8/540: log confirms effective settings and definitions (stored 10.8e9 J, BasePower 9,000,000 J/tick, full HeatValue/buffer 10.8e9 J), zero plugin warnings/errors. Game remains at the main menu.
- Updated repo README, added LICENSE/ACKNOWLEDGEMENTS/CHANGELOG, wrote `docs/phase-4-report.md`.
- Prepared release assets outside repo under `dsp-release-assets\power-storage-tweaks`: manifest, icon.png (256×256), README/CHANGELOG, PUBLISHING.md, build.ps1, promo/thumbnail.png (1280×720), packages/PowerStorageTweaks-1.0.0.zip (final package after GitHub LICENSE merge: 30,991 bytes, SHA-256 CECA09965AA57533BE93554B1E62F568C8D6A5FD62224C176F5F4B3F55987007). Package DLL hash equals bin. No release upload performed.
- User confirmed phase 4 and instructed release (“通过阶段4，发布吧。”); merged stage 4 to `main` and tagged `v1.0.0`. Local release complete. Thunderstore upload could not be executed because no authenticated account/token or upload CLI is available in the environment (package page still 404); final zip is ready for manual upload.
