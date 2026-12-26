# PowerStorageTweaks 阶段 1 技术验证报告

- 日期：2026-12-26
- 需求基线：`docs/requirements.md` v0.5（用户确认）
- 分支：`stage/1-technical-validation`
- 状态：**阶段 1 候选完成，等待用户确认；阶段 2 尚未开始**
- 本阶段不修改蓄电器或能量枢纽的实际运行行为；只完成技术验证、配置骨架、日志与测试。

## 1. 本阶段结论

1. 运行时确认本机游戏版本为 **0.10.35**，BepInEx 为 **5.4.23.3**。实际加载的蓄电器与能量枢纽 prefab 数值与公开资料一致，也与配置默认值一致。
2. 配置骨架已能在真实游戏启动过程中加载：首次启动生成 `BepInEx\config\PowerStorageTweaks.cfg`，包含四个字段和中文注释；日志输出有效配置。
3. 解析器支持小数；无效字段按字段回退原版并写警告，其他字段继续生效；配置缺失时自动生成。
4. 蓄电器“满态”是同一 `PowerAccumulatorComponent` 的能量状态，不是独立建筑类型。改变容量时真正需要联动的是满态物品的 `HeatValue` 及能量枢纽内部缓存。
5. 能量枢纽有真实、在用的基础字段 `PowerExchangerComponent.energyPerTick`。喷涂增产剂后的实际功率是在基础值上由游戏现场乘以加速系数；独立蓄电器建筑没有被该公式乘算。
6. 阶段 2/3 的行为修改尚未实现，也未在游戏中验证；本阶段只验证了代码路径和配置层。

## 2. 用户确认的需求口径

- 配置文件：`BepInEx\config\PowerStorageTweaks.cfg`，启动时读一次，修改后需重启。
- 数值允许小数，有效范围 `(0, 1000000]`；无效字段单独回退到原版，其他字段继续生效。
- 默认值：`Accumulator.MaxChargePowerMW = 1.5`、`MaxDischargePowerMW = 2.25`、`MaxStoredEnergyGJ = 0.54`；`EnergyExchanger.BasePowerMW = 54`。
- 配置换算采用向下取整到游戏内部整数 J/tick 或 J；极小正数（换算后不足 1 J/tick 或 1 J）按无效值回退并警告。配置注释中给出参考换算 `1 J/tick = 0.00006 MW`（容量另给出 `1 J = 0.000000001 GJ`）。
- 蓄电器和蓄电器（满）共用同一组配置；满物品的 `HeatValue` 也按新容量定义。
- 能量枢纽不拆分充电/放电，`BasePowerMW` 是两者共用的**基础交换功率**。增产剂加速由游戏现场计算；配置值不是喷涂后的硬上限。
- 能量枢纽内部缓存 `maxPoolEnergy` / `maxExcEnergy` 自动跟随蓄电器最大蓄电量配置（不是独立配置）。
- 修改后需重启，无游戏内 UI，不热重载。

## 3. 运行时验证证据

### 3.1 环境和兼容性

- 通过 Steam 启动游戏，Application.version 为 `0.10.35`。
- 与已安装的 9 个原有插件同时加载，加上本阶段插件共 10 个插件；日志有 `Chainloader startup complete`。
- 使用最终构建和默认配置的 smoke test 中，没有 `[Warning]` 或 `[Error]`；原有其他 mod 全部正常加载。
- 测试结束后已从游戏插件目录移除本阶段的测试插件和临时 probe；Steam 与游戏进程已关闭。游戏配置目录保留了生成的默认配置。未手动修改存档。

### 3.2 游戏实际 prefab 数值（运行时确认）

通过临时只读 probe 在游戏加载完 prefab 后读取 `LDB.items.dataArray`。probe 已移除，不在仓库中。

| 物品 ID | 名称 | HeatValue (J) | 相关 prefab 字段（J/tick 或 J） |
| ---: | --- | ---: | --- |
| 2206 | 蓄电器 | 0 | isAccumulator=true; inputEnergyPerTick=25,000; outputEnergyPerTick=37,500; maxAcuEnergy=540,000,000 |
| 2207 | 蓄电器（满） | 540,000,000 | isAccumulator=true; input=25,000; output=37,500; maxAcuEnergy=540,000,000 |
| 2209 | 能量枢纽 | 0 | isPowerExchanger=true; exchangeEnergyPerTick=900,000; maxExcEnergy=540,000,000 |

换算：

- 25,000 J/tick × 60 = 1,500,000 W = **1.5 MW**（蓄电器充电）。
- 37,500 J/tick × 60 = 2,250,000 W = **2.25 MW**（蓄电器放电）。
- 900,000 J/tick × 60 = 54,000,000 W = **54 MW**（能量枢纽基础交换功率，两个方向共用）。
- 540,000,000 J = **540 MJ = 0.54 GJ**。
- 满物品的 `HeatValue` 与能量枢纽 `maxExcEnergy` 相等（540,000,000 J），运行时证实了二者是同一个满蓄电器容量。

### 3.3 配置生成和读取

- 首次运行（配置文件不存在）时自动生成 `BepInEx\config\PowerStorageTweaks.cfg`；含四个字段、默认值、中文说明，并自动加 BepInEx 的 `Setting type` / `Default value` 注释。
- 默认配置下实际日志：

```text
[Info   :   BepInEx] Loading [PowerStorageTweaks 0.1.0]
[Info   :PowerStorageTweaks] PowerStorageTweaks 0.1.0 loaded. Config: ...\BepInEx\config\PowerStorageTweaks.cfg
[Info   :PowerStorageTweaks] PowerStorageTweaks effective settings: Accumulator charge=1.5 MW (25000 J/tick), discharge=2.25 MW (37500 J/tick), stored=0.54 GJ (540000000 J), EnergyExchanger BasePower=54 MW (900000 J/tick)
```

### 3.4 无效字段、有效小数字段与按字段回退

用最终构建修改配置后再次启动：

- `MaxChargePowerMW = 2.5`（有效小数）
- `MaxDischargePowerMW = abc`（无效文本）
- `MaxStoredEnergyGJ = 0.54`（有效）
- `BasePowerMW = 1e2`（有效数值，即 100 MW）

实际日志：

```text
[Warning:PowerStorageTweaks] Accumulator.MaxDischargePowerMW: invalid value 'abc': not a decimal number. Using vanilla default 2.25 MW (37500 J/tick).
[Info   :PowerStorageTweaks] PowerStorageTweaks effective settings: Accumulator charge=2.5 MW (41666 J/tick), discharge=2.25 MW (37500 J/tick), stored=0.54 GJ (540000000 J), EnergyExchanger BasePower=100 MW (1666666 J/tick)
```

结果：仅 `MaxDischargePowerMW` 回退到原版 2.25 MW，其他字段按配置生效，游戏正常启动。警告只输出一次。测试后已恢复默认配置。

## 4. 代码级技术结论

### 4.1 蓄电器/满态/能量物品

- 蓄电器建筑使用 `PowerAccumulatorComponent`，关键字段：`inputEnergyPerTick`、`outputEnergyPerTick`、`curEnergy`、`maxEnergy`、`curPower`（均为 `long`）。
- `PowerSystem.Update` 的独立蓄电器分支直接按 `InputCap()` / `OutputCap()` 充放电；这些函数使用上述字段。
- `PowerSystem.NewAccumulatorComponent` 和 `PowerSystem.Import` 都会从 prefab 重新赋值。**阶段 2 必须在新建和读档导入之后应用配置**，否则读档会把值覆盖回原版。
- “蓄电器（满）”建筑不是另一个建筑实体：建筑始终使用空的蓄电器 proto，满态由 `curEnergy == maxEnergy` 决定。
- 放置“蓄电器（满）”物品时，`PlanetFactory.CreateEntity` 读取 `itemProto.HeatValue` 作为 `curEnergy`；拆除时 `PlayerAction_Build.DoDismantleObject` 要求满物品的 `HeatValue == 当前 maxEnergy`，否则不返还满物品。因此必须同步 2207 的 `HeatValue`，否则会出现拾取/重放时掉电或状态不一致。
- 容量降低时需要把已有 `curEnergy` 夹到新的 `maxEnergy`；容量升高时保留当前 `curEnergy`，不补能量。原满电建筑在新上限更高时自然变成未满，游戏会继续正常充电，不需要也不能切换到另一栋建筑。
- 用户已接受满物品的 `HeatValue` 全局重定义；因此已有“蓄电器（满）”物品的满容量也随配置变化，这是已知语义，而不是运行时凭空补能。

### 4.2 能量枢纽

- `PowerExchangerComponent` 保存自己的 `energyPerTick`、`currPoolEnergy`、`maxPoolEnergy`、空/满蓄电器物品计数。
- `PowerSystem.Update` 通过 `InputUpdate` / `OutputUpdate` 使用 `CalculateActualEnergyPerTick` 充放自己的内部缓存；缓存满或空时才把一个空/满蓄电器物品互换。
- **它不使用独立蓄电器组件的 `inputEnergyPerTick` / `outputEnergyPerTick`**；修改独立蓄电器功率不会改变能量枢纽的交换速度。
- `energyPerTick` 来自能量枢纽自身的 prefab `exchangeEnergyPerTick`，是真实参与计算的字段。
- 喷涂加速是运行时的：`CalculateActualEnergyPerTick` 使用当前蓄电器物品的增产剂等级，按 `energyPerTick + floor(energyPerTick × Cargo.accTableMilli[inc] + 0.1)` 计算实际值。Mk.I/II/III 的常见增量为 +25% / +50% / +100%；因此默认 54 MW + Mk.III = 108 MW，基础配置 100 MW + Mk.III = 200 MW。没有写死的“喷涂后能量枢纽功率”字段。
- **独立蓄电器建筑**没有 `inc` 字段，`PowerAccumulatorComponent` 的计算路径也不读取 `Cargo.accTableMilli`。所以把蓄电器建筑充电功率配置为 100 MW 后，它的充电上限就是 100 MW，不会因喷涂变成更高。
- 因为采用基础值语义，阶段 3 只需设置能量枢纽的 `energyPerTick` 基础值，不能截断喷涂后的实际值。

### 4.3 容量与能量枢纽内部缓存的联动

- `PrefabDesc` 在初始化时将能量枢纽的 `maxExcEnergy` 设为满蓄电器物品的 `HeatValue`，即 540,000,000 J。
- `PowerExchangerComponent.maxPoolEnergy` 在新建/导入时取这个值。
- 如果只修改满物品容量而不修改能量枢纽内部缓存，充电时可能用旧的 540 MJ 产出一个更高容量的满物品（凭空增能），放电时反向丢失能量。
- 因此阶段 2/3 必须把满物品 `HeatValue` 与能量枢纽 `maxPoolEnergy` / `maxExcEnergy` 都同步到 `MaxStoredEnergyGJ` 对应的整数焦耳。用户已确认这个自动联动。

## 5. 配置骨架实现

代码（阶段 1，无 Harmony/无游戏数值写入）：

- `src/ConfigRules.cs`：纯解析、校验、换算；不依赖 BepInEx/Unity，可单独测试。
- `src/ModConfig.cs`：创建/绑定 BepInEx 配置项，提供解析结果。
- `src/Plugin.cs`：插件启动、配置文件生成、日志；当前没有任何 patch。
- `src/ModInfo.cs`、`src/Properties/AssemblyInfo.cs`：GUID `top.valiantxavier.powerstoragetweaks`，版本 `0.1.0`。
- `build.ps1`：用 Roslyn csc 9.0 编译为 `bin\PowerStorageTweaks.dll`；使用 `.NET Framework 4.8` 引用程序集和游戏/BepInEx 程序集。
- `tests/ConfigRulesTests.cs` + `tests/run-tests.ps1`：纯解析/换算测试。

字段、默认值、单位：

| Section | Key | 默认 | 单位 | 含义 |
| --- | --- | ---: | --- | --- |
| `Accumulator` | `MaxChargePowerMW` | 1.5 | MW | 蓄电器最大充电功率 |
| `Accumulator` | `MaxDischargePowerMW` | 2.25 | MW | 蓄电器最大放电功率 |
| `Accumulator` | `MaxStoredEnergyGJ` | 0.54 | GJ | 蓄电器最大蓄电量 |
| `EnergyExchanger` | `BasePowerMW` | 54 | MW | 能量枢纽充放电共用的基础交换功率 |

换算与精度规则（阶段 1 实现）：

- 使用 `decimal` 和不变区域性解析；支持普通整数、小数及指数形式（例如 `1e2`）。
- 上限为闭区间：恰好 `1000000` 合法；`0`、负数、上限之上、空值、非数字等无效。
- 功率：`floor(MW × 1,000,000 / 60)` 得整数 J/tick；容量：`floor(GJ × 1,000,000,000)` 得整数 J。向下取整整除，确保独立蓄电器的配置 MW 不被超过。
- 例如 `2` MW → `33,333` J/tick，实际为 1.99998 MW；默认值恰好是整数 J/tick。浮点误差被避免，因为解析/换算是 `decimal`。
- 结果低于 1 J/tick（功率）或 1 J（容量）的正数无法用游戏整数字段表示；实现按无效值处理并回退。用户已确认该边界和向下取整规则（v0.5）。
- 配置注释已加入参考换算 `1 J/tick = 0.00006 MW`，并说明不足 1 J/tick 的正数按无效值处理。实际首次启动生成的文件中，三个功率字段都包含该参考行；容量字段包含对应的 `1 J = 0.000000001 GJ` 参考行。

无效字段日志格式（实际输出已验证）：

```text
Accumulator.MaxDischargePowerMW: invalid value 'abc': not a decimal number. Using vanilla default 2.25 MW (37500 J/tick).
```

## 6. 验证结果、未验证项、已确认的精度规则

### 已通过

- 单元测试：**146 项断言，0 失败**（`tests/run-tests.ps1`）。
- 编译：成功输出 `bin\PowerStorageTweaks.dll`，18,944 字节；SHA-256 `FC6F8D699A6A3B84E95AC0B35F93DCE44E5D1B4C5BE19550281E4FF0630F7417`。
- 运行时配置生成、默认值读取、日志输出：通过（Steam 启动游戏并实际加载）。
- 运行时无效字段按字段回退、有效小数生效：通过（`abc` → 2.25 MW；`2.5` → 2.5 MW；`1e2` → 100 MW）。
- 运行时 prefab 数值读取：通过，见 3.2。
- 新增注释的运行时验证：删除旧配置后重新首次启动，实际生成的配置在功率字段前都有 `1 J/tick = 0.00006 MW` 的中英文参考注释，容量字段包含 `1 J = 0.000000001 GJ` 的对应注释；默认值读取正常，无 Warning/Error。
- 现有 mod 同时加载至主菜单：无新增 Warning/Error；原 mod 列表未变。

### 尚未验证（阶段 1 不实现，因此不声称生效）

- 蓄电器 max charge/discharge/capacity 的实际游戏修改、读档覆盖后的应用、新建/跨星球、容量夹紧、满物品 `HeatValue` 变更、拾取/重放、能量枢纽缓存同步。
- 能量枢纽基础功率的实际设定、独立喷涂加速是否仍按原版出现、模式/效率不变。
- 完整存档进入后的行为、与其他 mod 的长期共存。阶段 2/3 必须另行测试。

### 用户已确认的精度规则（v0.5）

游戏内部功率/电量是整数 `long`，因此解析器把换算后不足 1 J/tick 或 1 J 的极小正数视为无效并回退。例如 `0.00001 MW`（10 W）小于最小可表示的 `0.00006 MW`（60 W），会回退并警告。用户已接受向下取整规则、该技术下限，并要求把 `1 J/tick = 0.00006 MW` 的参考换算写入配置注释；均已实现并记录在 requirement v0.5。

## 7. 给阶段 2/3 的实现建议

阶段 2（蓄电器）建议：

- 在 `PowerSystem.NewAccumulatorComponent` 和 `PowerSystem.Import` 之后（postfix）对每个蓄电器应用三个整数值，避免读档/新建被 prefab 覆盖。
- 对每个已加载蓄电器设置新的 `maxEnergy`，把 `curEnergy` 夹到上限；其他电量保持。覆盖所有 `PowerSystem`（跨星球/读档/新建）。
- 把物品 2207（“蓄电器（满）”）的 `HeatValue` 设为新容量对应的整数 J；处理新建/拆除/拾取/重放一致性。
- 按用户确认，把能量枢纽的 prefab `maxExcEnergy` 以及每个 `PowerExchangerComponent.maxPoolEnergy` 同步到同一个容量值；否则蓄电器容量变更会破坏交换能量守恒。
- 验证满态变未满、满物品容量重定义、存档读档、旧存档已有设备等。

阶段 3（能量枢纽）建议：

- 设置每个 `PowerExchangerComponent.energyPerTick` 为 `floor(BasePowerMW × 1,000,000 / 60)`，同样在新建、导入之后应用；必须保留游戏现场计算喷涂加速的原逻辑，不另加硬截断。
- 验证默认 54 MW + Mk.III 仍到 108 MW；配置 100 MW 时 Mk.III 到 200 MW；同时验证内部缓存联动、模式、效率与电网供需行为。
- 两个方向共用同一 `energyPerTick`，不拆分。

## 8. Git 与阶段闸门

- 阶段 1 分支：`stage/1-technical-validation`；`main` 保持初始需求提交 `bfdca82`。
- 阶段 1 完成前不合并到 `main`，不开始阶段 2。
- 阶段 1 总结：配置骨架、146 项单元测试、真实游戏配置/回退/prefab 运行时验证、技术报告；本阶段没有行为修改。
- 下一步：等用户确认阶段 1 总结及第 6 节的小边界，再开始阶段 2。
