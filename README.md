# PowerStorageTweaks

**版本 1.0.0** · 戴森球计划（Dyson Sphere Program）BepInEx 5 配置型模组

通过游戏外配置文件调整蓄电器的充电功率、放电功率、最大蓄电量，以及能量枢纽充放电共用的基础交换功率。无游戏内 UI；配置在游戏启动时读取一次，修改后需要重启游戏。

适用环境：Windows x64 · 戴森球计划 0.10.35 · BepInEx 5.4.23.3（当前版本目标环境）。

## 功能概览

- **蓄电器**：修改最大充电功率、最大放电功率、最大蓄电量。所有存档、所有星球上已有的和新建的蓄电器都生效。
- **蓄电器（满）**：与普通蓄电器共用同一组配置；满态物品的满容量也按配置重新定义。
- **能量枢纽**：修改充电/放电共用的基础交换功率，不拆分两个方向；喷涂增产剂的实时加速仍由游戏按原版公式计算。
- **容量联动**：能量枢纽内部缓存上限自动跟随蓄电器最大蓄电量，保证一个空蓄电器 ↔ 一个满蓄电器的能量守恒。
- 无效字段按字段回退到原版并写 BepInEx 警告；其他有效字段继续生效。
- 不改变蓄电器/能量枢纽的配方、建造成本、科技、模式、效率或电网供需逻辑。

## 安装

### Thunderstore / 模组管理器（推荐）

安装 `PowerStorageTweaks`，依赖的 BepInEx 会由模组管理器处理。Thunderstore 页面链接和依赖见发布 manifest。

### 手动安装

1. 安装 **BepInEx 5（x64）**。
2. 把 `PowerStorageTweaks.dll` 放到：

   `<游戏根目录>\BepInEx\plugins\PowerStorageTweaks\PowerStorageTweaks.dll`

3. 启动一次游戏。配置会自动生成到：

   `<游戏根目录>\BepInEx\config\PowerStorageTweaks.cfg`

> 只改配置、没有安装 DLL 时不会生效。请先确认插件目录中存在 `PowerStorageTweaks.dll`，并查看 `BepInEx\LogOutput.log` 是否出现 `PowerStorageTweaks x.y.z loaded`。

## 配置文件

路径：`BepInEx\config\PowerStorageTweaks.cfg`。首次启动自动生成；游戏启动时只读取一次，修改后必须重启。没有配置热重载，没有游戏内配置界面。

默认配置（恢复全部默认值即为原版行为）：

```ini
[Accumulator]
MaxChargePowerMW = 1.5
MaxDischargePowerMW = 2.25
MaxStoredEnergyGJ = 0.54

[EnergyExchanger]
BasePowerMW = 54
```

| Section | Key | 含义 | 单位 | 默认值 | 有效范围 |
| --- | --- | --- | --- | ---: | --- |
| `Accumulator` | `MaxChargePowerMW` | 蓄电器最大充电功率 | MW | `1.5` | `(0, 1000000]` |
| `Accumulator` | `MaxDischargePowerMW` | 蓄电器最大放电功率 | MW | `2.25` | `(0, 1000000]` |
| `Accumulator` | `MaxStoredEnergyGJ` | 蓄电器最大蓄电量 | GJ | `0.54` | `(0, 1000000]` |
| `EnergyExchanger` | `BasePowerMW` | 能量枢纽充电/放电共用的基础交换功率 | MW | `54` | `(0, 1000000]` |

### 数值格式与精度

- 允许整数和小数，使用英文小数点，例如 `1.5`、`2.25`、`0.54`、`54`；支持普通十进制和指数形式（如 `1e2`）。不要写千分位或单位后缀。
- 有效范围 `(0, 1000000]`，上限 1,000,000 包含在内。
- 功率换算到游戏内部整数：`floor(MW × 1,000,000 / 60)` J/tick。
- 容量换算到游戏内部整数：`floor(GJ × 1,000,000,000)` J。
- 换算后不足 `1 J/tick`（小于 `0.00006 MW = 60 W`）的功率，或不足 `1 J` 的容量按无效值处理并回退原版。
- 生成的配置注释中会给出参考换算 `1 J/tick = 0.00006 MW`（容量为 `1 J = 0.000000001 GJ`）。

### 无效值处理

- 0、负数、超出范围、空值、非数字文本等均为无效值。
- 无效字段**单独**回退到当前游戏原版值，并在 `BepInEx\LogOutput.log` 写入 `[Warning:PowerStorageTweaks]`；其他有效字段仍按配置生效。
- 配置错误不会阻止游戏启动。
- 不自动修正用户写在配置文件里的无效文本。

## 行为说明

### 蓄电器与容量

- **站立蓄电器**的充放电只使用组件字段；独立蓄电器没有增产剂加成的动态公式。给蓄电器建筑设置 100 MW，充电上限就是 100 MW。
- 容量**调低**：已有电量夹到新上限。
- 容量**调高**：保留当前电量，不瞬间补满；原满电蓄电器会按游戏自身逻辑成为未满并继续充电。请注意：从旧存档的少量电量提高到很大的新容量时，电量水波会显得非常低，这是正常现象。
- **“蓄电器（满）”物品**：所有同类物品共享 `HeatValue`；配置后，所有满物品的满容量也按新值计算。拆除、拾取、重新放置满蓄电器时会使用新的满容量。
- 独立蓄电器的配置不会改变能量枢纽的充放电速度；能量枢纽使用自己的基础交换功率。

### 能量枢纽

- `BasePowerMW` 同时用于充电和放电方向，没有分开的两个字段。
- 它设置的是**基础值** `energyPerTick`，**不是包含增产剂加成后的实际硬上限**。
- 游戏对喷涂增产剂的蓄电器会现场计算加速：实际值 = 基础值 ×（1 + 增产剂加速系数）。Mk.I / Mk.II / Mk.III 为 +25% / +50% / +100%。
  - 默认基础 54 MW + Mk.III → 原版 108 MW。
  - 配置基础 100 MW + Mk.III → 实际约 200 MW（受向下取整影响，约为 199.99992 MW）。
- 实际功率仍受电网供需、可用电量、内部缓存等原版逻辑约束，不能强制达到基础值。
- 能量枢纽内部缓存上限（`maxPoolEnergy` / `maxExcEnergy`）自动跟随 `MaxStoredEnergyGJ`，不是独立配置项；降低容量时其当前缓存电量也会夹到新上限。
- 不修改能量枢纽的运行模式、效率、配方或其他参数。

## 故障排查

- **改了配置但完全没有变化**
  1. 确认 `BepInEx\plugins\PowerStorageTweaks\PowerStorageTweaks.dll` 存在。只复制 cfg 不会生效。
  2. 修改配置后完全退出并重启游戏；不要只退回主菜单。
  3. 查看 `BepInEx\LogOutput.log`，应出现 `PowerStorageTweaks ... loaded`、`effective settings` 和 `PowerStorage definitions applied`。
- **出现 `invalid value` 警告**：该字段填写无效，已回退原版。检查数值是否是纯数字、是否在 `(0, 1000000]` 内，以及是否小于 1 J/tick / 1 J 的最小可表示值。
- **水波看起来很小**：`MaxStoredEnergyGJ` 的单位是 GJ。原版是 `0.54 GJ`（540 MJ）；写成 `54` 就是 100 倍。容量调高后旧电量保留，水波按新上限显示，因此会显得更低。
- **能量枢纽实际功率高于 BasePowerMW**：这是原版喷涂增产剂的实时加速；本模组不会截断它，也没有独立的“实际硬上限”字段。
- **超出电网能力的功率**：最大功率只是能力上限；没有足够电网富余/需求时仍按原版电网规则运行。
- **配置无效/文件不可写**：游戏仍会启动；查看日志确认具体字段和回退结果。缺少配置文件时会自动重新生成默认配置。

## 已验证环境与兼容性

- 戴森球计划 **0.10.35**、BepInEx **5.4.23.3**、Windows x64。
- 与作者当前安装的 9 个插件同时加载验证，包括 `Multifunction_mod`、`Infinite Soil`、`YummiHarness`、`Collector Deployer`、`LDBTool`、`DSP Custom Recipes`、`Station Logic Rules`、`Quick Remote Storage Box`、`SmartWarningIcons`。
- 已在真实旧存档中验证蓄电器配置、能量枢纽容量联动和能量枢纽基础功率的读取与应用；更细的验证记录与尚未覆盖的交互场景见 `docs/phase-2-report.md`、`docs/phase-3-report.md`、`docs/phase-4-report.md`。
- 不同游戏版本、其他加载器/平台未做兼容承诺；使用其他修改蓄电器/能量枢纽的模组时可能存在加载顺序差异。

## 构建与测试

环境要求：Windows x64、.NET Framework 4.8 引用程序集、Roslyn C# 9 `csc.exe`（不需要 dotnet SDK）。

```powershell
.\build.ps1 -GameDir '<Dyson Sphere Program 游戏目录>' -Csc '<csc.exe 路径>'
.\tests\run-tests.ps1 -Csc '<csc.exe 路径>'
```

- `build.ps1` 输出 `bin\PowerStorageTweaks.dll`。
- `tests\run-tests.ps1` 运行配置解析/换算/边界/回退测试：**172 项断言全部通过**（1.0.0 发布候选）。
- `bin/`、`tests/bin/` 为忽略的构建产物，不提交到源码仓库。

## 文档与许可

- `docs/requirements.md`：需求基线 v0.5 及确认记录。
- `docs/phase-1-technical-report.md`：技术验证与配置骨架。
- `docs/phase-2-report.md`：蓄电器配置实现。
- `docs/phase-3-report.md`：能量枢纽基础功率实现。
- `docs/phase-4-report.md`：发布前硬化、兼容性、发布资产与验收记录。
- 许可证：MIT（见 `LICENSE`）。依赖 BepInEx 5 与 HarmonyX；发布包只包含本模组自己的 DLL。
