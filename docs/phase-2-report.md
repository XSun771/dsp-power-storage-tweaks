# PowerStorageTweaks 阶段 2 报告：蓄电器配置实现

- 日期：2026-12-26
- 需求基线：`docs/requirements.md` v0.5
- 分支：`stage/2-accumulator`
- 版本：`0.2.0`
- 状态：**阶段 2 实现候选完成，等待用户确认；阶段 3 尚未开始**
- 范围：蓄电器的充电功率、放电功率、最大蓄电量；满态物品容量联动；能量枢纽内部缓存容量联动。**尚未应用 `EnergyExchanger.BasePowerMW`。**

## 1. 用户已确认的蓄电器行为

- 蓄电器和蓄电器（满）共用同一组配置；所有存档/星球、已有和新建实例都生效。
- 最大充电功率、最大放电功率、最大蓄电量按配置生效；无效字段按字段回退原版。
- 换算向下取整到整数 J/tick 或 J（v0.5）。
- 容量降低：已有电量夹到新上限。
- 容量升高：保留当前电量，不瞬间补满；原满态成为未满，继续由游戏正常充电。
- “蓄电器（满）”物品的 `HeatValue` 设为新满容量（用户接受的满容量重定义）。
- 能量枢纽内部缓存 `maxPoolEnergy` / `maxExcEnergy` 自动跟随蓄电器容量（用户确认）。
- `BasePowerMW` 仍按 v0.4 的基础值语义，但属于阶段 3，尚未应用。

## 2. 代码改动

新增/修改：

- `src/AccumulatorRuntime.cs`：实际应用配置的核心逻辑。
- `src/AccumulatorPatches.cs`：Harmony postfix 补丁。
- `src/Plugin.cs`：安装 Harmony 补丁；每帧尝试在 LDB prefab 就绪后应用一次全局定义；卸载时 UnpatchSelf。
- `build.ps1`：补充 `BepInEx\core\0Harmony.dll` 引用。
- `src/ModInfo.cs`、`src/Properties/AssemblyInfo.cs`：版本升到 `0.2.0`。
- 现有阶段 1 配置解析逻辑未改（仍为 146 项断言通过）。

未实现：能量枢纽 `energyPerTick` 的 `BasePowerMW` 应用（阶段 3）；未修改模式、效率或其喷涂加速公式。

## 3. 运行机制

### 3.1 全局定义（LDB prefab 就绪后一次）

`AccumulatorRuntime.EnsureDefinitions()` 在 prefab 数据加载完成后执行一次；`Plugin.Update()` 每帧检查直到成功，Harmony postfix 中也会先调用它以确保在存档导入前生效。

以测试配置 `10 MW / 20 MW / 0.25 GJ` 为例：

- 物品 2206 蓄电器、2207 蓄电器（满）的 `prefabDesc`：
  - `inputEnergyPerTick = 166,666` J/tick
  - `outputEnergyPerTick = 333,333` J/tick
  - `maxAcuEnergy = 250,000,000` J
- 物品 2207 蓄电器（满）的 `HeatValue = 250,000,000` J。
- 所有 `isPowerExchanger` 物品的 `prefabDesc.maxExcEnergy = 250,000,000` J。
- 能量枢纽的 `exchangeEnergyPerTick` **未改**（阶段 3 才改）。

测试中的实际日志：

```text
Accumulator definitions applied: charge=10 MW, discharge=20 MW, capacity=0.25 GJ; full accumulator HeatValue=250000000 J; Energy Exchanger buffer=250000000 J
```

### 3.2 新建蓄电器

Harmony postfix 挂在 `PowerSystem.NewAccumulatorComponent` 之后：

- 对新建的组件设置 `inputEnergyPerTick`、`outputEnergyPerTick`、`maxEnergy`。
- 把 `curEnergy` 夹到 `maxEnergy`。
- 之后 `PlanetFactory.CreateEntity` 对满态物品设置的 `curEnergy = itemProto.HeatValue` 会使用已经更新的满容量。

合成测试（主菜单、VFPreload 完成后）新建空蓄电器、用满物品 prefab 新建并模拟 CreateEntity 的 HeatValue 赋值：

```text
NEWACC-EMPTY id=1 entityId=1 charge=166666 discharge=333333 max=250000000 cur=0
NEWACC-FULL id=2 entityId=2 charge=166666 discharge=333333 max=250000000 curBeforeCreateEntityAssign=0
NEWACC-FULL afterHeatAssign cur=250000000 equalsMax=True
```

### 3.3 新建能量枢纽

Harmony postfix 挂在 `PowerSystem.NewExchangerComponent` 之后：

- `maxPoolEnergy` 设置为蓄电器配置容量（250,000,000 J）。
- `currPoolEnergy` 新建时为 0，不需要夹紧。
- `energyPerTick` 保持原版 900,000 J/tick（阶段 2 不修改）。
- `emptyId` / `fullId` 仍为 2206 / 2207。

合成测试日志：

```text
NEWEXC id=1 entityId=3 maxPoolEnergy=250000000 currPoolEnergy=0 energyPerTick=900000 emptyId=2206 fullId=2207
```

### 3.4 读档/已有实例

Harmony postfix 挂在 `PowerSystem.Import` 之后（游戏在 Import 内会从 prefab 覆盖字段，所以必须在其后应用）：

- 遍历 `PowerSystem.accPool` 中有效组件（`id != 0`）：
  - 设置三个配置字段；
  - 若 `curEnergy > maxEnergy`，设为 `maxEnergy`（容量降低时夹紧，否则保留当前电量）。
- 遍历 `PowerSystem.excPool` 中有效组件：
  - 设置 `maxPoolEnergy` 为配置容量；
  - 若 `currPoolEnergy > maxPoolEnergy`，夹到新上限；
  - 不改 `energyPerTick`。
- 各 `PowerSystem` 独立导入，因此覆盖所有这些实例；新建组件有独立补丁。

`PowerAccumulatorComponent` 在 Import 中从 prefab 读入字段的逻辑已经被 postfix 覆盖；`PowerExchangerComponent` 同理。

## 4. 运行时验证结果

### 4.1 构建和解析测试

- 编译成功：`bin\PowerStorageTweaks.dll`，版本 0.2.0，26,624 字节。
- SHA-256：`53CDD1433E67AE60629E4A5D148CA5A13B667797E771FC322BCD634ADC80A20F`。
- 单元测试：**146 项通过，0 失败**。

### 4.2 存档导入验证（使用复制的存档）

测试前完整备份了 `Documents\Dyson Sphere Program\Save`，然后复制 `_lastexit_.dsv` 为测试存档；测试配置设为：

- `MaxChargePowerMW = 10`
- `MaxDischargePowerMW = 20`
- `MaxStoredEnergyGJ = 0.25`
- `BasePowerMW = 54`

通过游戏实际的 **Continue 按钮处理器** 加载测试存档后，在 6 个 `PowerSystem.Import` 调用中触发了 postfix：

| PowerSystem 导入 | 蓄电器数量 | 其中被容量夹紧 | 能量枢纽数量 | 其中缓存被夹紧 |
| ---: | ---: | ---: | ---: | ---: |
| 1 | 291 | 291 | 0 | 0 |
| 2 | 376 | 376 | 0 | 0 |
| 3 | 25 | 25 | 0 | 0 |
| 4 | 25 | 25 | 1 | 1 |
| 5 | 275 | 275 | 16 | 16 |
| 6 | 0 | 0 | 1 | 1 |
| **合计** | **992** | **992** | **18** | **18** |

样本值（每个 PowerSystem 的日志均显示已设置）：

```text
sample accumulator id=1 ... charge=166666 J/tick, discharge=333333 J/tick, max=250000000 J, cur=250000000 J
sample exchanger id=1 ... maxPoolEnergy=250000000 J, currPoolEnergy=250000000 J, energyPerTick=900000 J/tick
```

结论：

- 已有存档中的蓄电器数量、充放电字段、容量和 curEnergy 夹紧全部按配置生效。
- 容量从原版 540 MJ 降至 250 MJ 时，992 台蓄电器的 curEnergy 全部被夹到 250 MJ；18 台能量枢纽的 currPoolEnergy 也全部夹到 250 MJ。
- 能量枢纽的 `energyPerTick` 保持 900,000 J/tick，阶段 2 没有提前改动阶段 3 的参数。
- 每个 PowerSystem 都独立应用（6 个），符合“所有星球/已有实例”要求。

### 4.3 完整存档加载的测试限制

在自动化测试中，上述存档导入完成后，游戏在 `GameData.Import` 的后续 `DysonSphere.Init` / `DysonSphereSegmentRenderer.Init` 处出现 NullReferenceException，未能完成整次存档加载；BepInEx 日志没有 PowerStorageTweaks 的异常/错误，异常堆栈属于游戏渲染器代码。该崩溃是否与测试时机的 VFPreload/主菜单状态有关，尚未隔离。后续带 VFPreload 等待的 Continue 尝试在触发加载前游戏已退出，也没有得到完整加载日志。

因此，**完整进入游戏后的持续充电/放电、容量提高后不补能、满态变未满、拆除/拾取/重放、存档再保存/读档等场景尚未在真实游戏中验证**。这些应在阶段 2 验收或后续手动测试中补做，不能把本报告当作这些场景已通过。

### 4.4 测试清理

- 已用完整备份恢复 `Save` 目录（17 个原始文件全部与备份哈希一致），删除测试用 `PST-stage2-test.*` 文件。
- 恢复默认配置：`1.5 / 2.25 / 0.54 / 54`（含配置注释）。
- 已从游戏插件目录移除 `PowerStorageTweaks` 和测试驱动插件；Steam 与游戏进程已关闭。

### 4.5 用户复测反馈与安装修复（2026-12-26）

- 用户把配置改为 `150 / 225 / 54`（MW/MW/GJ），在旧存档里放下新空蓄电器后，面板仍显示 1.50 MW。
- 检查发现：当时 `BepInEx\plugins\PowerStorageTweaks` 不存在，BepInEx 日志也没有任何 PowerStorageTweaks 行；仅修改 cfg 不会生效。原因是阶段 2 测试清理时移除了 DLL，之后没有装回游戏。
- 已将 `bin\PowerStorageTweaks.dll`（0.2.0）安装到 `BepInEx\plugins\PowerStorageTweaks\PowerStorageTweaks.dll`，正常关闭并重开游戏。新日志确认：加载 0.2.0；effective settings 为 `charge=150 MW (2,500,000 J/tick), discharge=225 MW (3,750,000 J/tick), stored=54 GJ (54,000,000,000 J)`；definitions applied，满物品 `HeatValue` 与能量枢纽缓存均为 54,000,000,000 J；没有插件 warning/error。
- 游戏已留在主菜单供用户继续加载旧存档复测。注意 54 GJ 是原版 0.54 GJ 的 100 倍；已有蓄电器保留当前电量，水波相对新上限会显得接近空（33.8 MJ 约 0.06%，161 MJ 约 0.30%），这是容量调高不补能的预期表现，不是未生效。

## 5. 已知未验证 / 后续

- 阶段 3 的 `BasePowerMW` 尚未应用；本阶段仍保持能量枢纽原版权宜值 54 MW。
- 容量**提高**时的保留电量路径与“满态变未满”依赖导入后的实际 tick，尚未看到完整运行结果。
- 满态物品的 `HeatValue` 已写入并通过合成新建测试确认；但实际背包/物流中的满物品及拆除返还的交互尚未完整运行时验证。
- 直接修改 `HeatValue` 也会影响把满蓄电器作为其他用途（如燃料/物品展示）时的数值，这是“满物品容量重定义”的已知语义；没有额外改动其定义。
- 完整加载测试受阻于游戏渲染器异常；需要在正常手动载入存档时确认。
- 阶段 2 获用户确认前不开始阶段 3。

## 6. Git

- 阶段 1 已获用户确认；已合并到 `main`（`deb9d53`）。
- 阶段 2 分支：`stage/2-accumulator`。
- 阶段 2 候选提交/标签：在本报告提交后记录于阶段总结。
