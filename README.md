# PowerStorageTweaks

戴森球计划（Dyson Sphere Program）BepInEx 配置型 mod。目标是通过游戏外配置调整蓄电器和能量枢纽的功率/容量参数；无游戏内 UI。

> **当前状态：阶段 3（能量枢纽基础功率）实现候选，等待用户确认。** 阶段 1、2 已获用户确认。当前构建会修改蓄电器的充放电功率、容量、满态物品容量，并联动能量枢纽内部缓存；`EnergyExchanger.BasePowerMW` 已应用为能量枢纽共用的基础交换功率。

## 配置

路径：`<游戏根目录>\BepInEx\config\PowerStorageTweaks.cfg`。首次启动自动生成；游戏启动时读取一次，修改需重启。

```ini
[Accumulator]
MaxChargePowerMW = 1.5
MaxDischargePowerMW = 2.25
MaxStoredEnergyGJ = 0.54

[EnergyExchanger]
BasePowerMW = 54
```

- 允许小数，有效范围 `(0, 1000000]`。
- 换算向下取整到游戏内部整数 J/tick 或 J；换算后不足 1 J/tick（`0.00006 MW`）或 1 J 的极小正数按无效值回退并警告。功率类字段的配置注释包含参考换算 `1 J/tick = 0.00006 MW`。
- 无效字段按字段回退原版并写 BepInEx 警告，其他字段继续生效。
- `EnergyExchanger.BasePowerMW` 是充放电共用的基础交换功率；喷涂增产剂后的实际功率仍由游戏按原版公式现场计算（Mk.III 可到基础值的 2 倍）。
- 能量枢纽内部缓存上限自动跟随蓄电器最大蓄电量配置；`BasePowerMW` 是能量枢纽基础交换功率，喷涂增产剂后的实际功率仍由游戏现场计算。
- 完整需求：`docs/requirements.md` v0.5。

## 构建与测试

环境：Windows x64、.NET Framework 4.8 引用程序集、Roslyn C# 9 `csc.exe`。无需 dotnet SDK。

```powershell
.\build.ps1 -GameDir 'E:\Games\SteamGames\steamapps\common\Dyson Sphere Program' -Csc 'C:\...\csc.exe'
.\tests\run-tests.ps1 -Csc 'C:\...\csc.exe'
```

输出 `bin\PowerStorageTweaks.dll`。`bin/` 与 `tests/bin/` 为忽略的构建产物。

## 文档

- `docs/phase-1-technical-report.md`：阶段 1 技术报告与运行时验证结果。
- `docs/phase-2-report.md`：阶段 2 蓄电器实现报告、运行时验证和已知测试限制。
- `docs/phase-3-report.md`：阶段 3 能量枢纽基础功率实现报告与运行时验证。
- `docs/requirements.md`：当前需求基线（v0.5，用户确认）。
- `docs/phase-1-interim-findings.md`、`docs/phase-1-followup-energy-exchanger.md`：阶段 1 决策过程记录。
