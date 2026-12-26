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
