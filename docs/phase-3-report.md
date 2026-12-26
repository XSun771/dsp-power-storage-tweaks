# PowerStorageTweaks 阶段 3 报告：能量枢纽基础功率实现

- 日期：2026-12-26
- 需求基线：`docs/requirements.md` v0.5
- 分支：`stage/3-energy-exchanger`
- 版本：`0.3.0`
- 状态：**阶段 3 实现候选完成，等待用户确认；阶段 4 尚未开始**
- 阶段 2 已获用户确认并在游戏中复测通过（用户报告“修改成功了”）。

## 1. 本阶段需求

- `[EnergyExchanger] BasePowerMW` 默认 `54`，允许小数，`(0, 1000000]`；无效时按字段回退原版。
- 该字段是能量枢纽充电/放电共用的**基础交换功率**，对应 `PowerExchangerComponent.energyPerTick`。
- 喷涂增产剂后的实际功率继续由游戏现场按原版公式计算（基础值 × 加速系数），**不设硬上限，不截断**。
- 所有存档、星球，已有的和新建的能量枢纽都应用；内部缓存 `maxPoolEnergy` / `maxExcEnergy` 继续跟随蓄电器容量配置。
- 不修改模式、效率、配方或喷涂加速公式的其他逻辑。

## 2. 代码改动

版本由 `0.2.0` 升到 `0.3.0`（`src/ModInfo.cs`、`src/Properties/AssemblyInfo.cs`）。

`src/AccumulatorRuntime.cs` 现在同时负责阶段 2 的蓄电器配置和阶段 3 的能量枢纽基础功率：

1. `EnsureDefinitions()`：
   - 对每个 `desc.isPowerExchanger` 的 prefab，除 `maxExcEnergy = capacityJ` 外，新增
     `exchangeEnergyPerTick = floor(BasePowerMW × 1,000,000 / 60)`。
   - 记录的新日志形如：`PowerStorage definitions applied: accumulator charge=...; EnergyExchanger BasePower=... (J/tick); ...`。
2. `OnExchangerCreated` / `OnPowerSystemImported` 调用的 `ApplyExchanger(...)`（原 `ApplyExchangerBuffer`）：
   - 新增 `component.energyPerTick = _settings.EnergyExchangerBasePower.InternalValue`。
   - 保留原有 `maxPoolEnergy = capacityJ` 与 `currPoolEnergy` 上限夹紧。
3. 明确不修改游戏原生的 `CalculateActualEnergyPerTick`。
   - `PowerExchangerComponent.CalculateActualEnergyPerTick(false/true)` 继续按 `energyPerTick + floor(energyPerTick × Cargo.accTableMilli[inc] + 0.1)` 现场计算。
   - Harmony 只继续挂在 `NewExchangerComponent` 与 `Import` 的 postfix 上，不新增对实际功率的截断。
4. 蓄电器配置、阶段 2 的 `Plugin.Awake` / `Update` / `OnDestroy` 流程不变。

## 3. 运行时验证

### 3.1 环境

- 游戏：0.10.35；BepInEx 5.4.23.3。
- 使用临时主菜单测试驱动，等待 `VFPreload.done` / `dbDone` 后创建合成 `PowerSystem`；不加载、不修改任何游戏存档。
- 测试配置临时把 `BasePowerMW` 从用户的 `54` 改成 `100`，其余保持用户当时的配置（`MaxChargePowerMW=150`、`MaxDischargePowerMW=225`、`MaxStoredEnergyGJ=5.4`）。测试后已精确恢复原配置文件。

### 3.2 实际日志

```text
[Info   :PowerStorageTweaks] PowerStorageTweaks 0.3.0 loaded.
[Info   :PowerStorageTweaks] effective settings: Accumulator charge=150 MW (2500000 J/tick),
discharge=225 MW (3750000 J/tick), stored=5.4 GJ (5400000000 J),
EnergyExchanger BasePower=100 MW (1666666 J/tick)
[Info   :PowerStorageTweaks] PowerStorage definitions applied: accumulator charge=150 MW,
discharge=225 MW, capacity=5.4 GJ; EnergyExchanger BasePower=100 MW (1666666 J/tick);
full accumulator HeatValue=5400000000 J; Energy Exchanger buffer=5400000000 J
```

合成测试输出：

```text
PSTDRIVER3 definitions: fullHeat=5400000000 accInJ=2500000 accOutJ=3750000 accMaxJ=5400000000
fullMaxJ=5400000000 excPrefabBaseJ=1666666 excMaxJ=5400000000
PSTDRIVER3 NEWEXC baseJ=1666666 maxPoolJ=5400000000 currPoolJ=0 emptyId=2206 fullId=2207
PSTDRIVER3 ACTUAL no-proliferator charge=1666666 output=1666666
PSTDRIVER3 ACTUAL Mk3 charge=3333332 output=3333332 (base=1666666)
PSTDRIVER3 IMPORT-APPLY baseJ=1666666 maxPoolJ=5400000000 currPoolJ=0
PSTDRIVER3 TESTS DONE
```

### 3.3 结果解释

- `BasePowerMW=100` 经向下取整换算为 `1,666,666 J/tick`；prefab 的 `exchangeEnergyPerTick` 与新建组件 `energyPerTick` 都是该值。
- 没有喷涂时，原生 `CalculateActualEnergyPerTick` 两个方向都返回 base = `1,666,666` J/tick（约 100 MW）。
- 设置物品增产剂等级为 Mk.III（`inc=4`，`accTableMilli=1.0`）时，充电与放电方向都返回 `3,333,332` J/tick（约 199.99992 MW）；说明喷涂加速仍由游戏现场乘算，没有被硬性截断。
- 模拟一份旧导入数据（旧 `energyPerTick=900000`、旧缓存上限 `540000000`），再调用阶段 3 的 `OnPowerSystemImported`，值被更新为 `1,666,666` J/tick 和 `5,400,000,000` J 缓存上限。
- prefab `maxExcEnergy` 仍随蓄电器容量为 `5.4 GJ`（5,400,000,000 J），阶段 2 的 buffer 联动未回退。
- 测试后恢复用户原配置（`BasePowerMW=54`）并将 `0.3.0` 插件保留在游戏插件目录。

## 4. 构建和测试

- `bin\PowerStorageTweaks.dll`：版本 0.3.0，26,624 字节。
- SHA-256：`A400E9ED439662B2650D6E21D0D230177AA229FED47A6D0AFC79E201FF1383B8`。
- 原 146 项解析/换算测试全部通过。
- 相位 3 运行时验证见第 3 节；没有修改游戏存档。
- 测试后已删除临时 `PSTStage3TestDriver`，恢复用户的配置（`150 / 225 / 5.4 / 54`）；游戏和 Steam 已关闭。

## 5. 尚未验证 / 限制

- 阶段 3 的运行时证据是主菜单合成测试：新建能量枢纽组件、prefab、两方向 `CalculateActualEnergyPerTick`，以及模拟导入应用；**没有再次完成一次完整真实存档加载后的能量枢纽 UI / 运行过程测试**。
- 阶段 2 的完整存档加载限制仍存在：自动化加载在该存档的 `DysonSphereSegmentRenderer.Init` 处出现游戏渲染器 NullReferenceException，导入 postfix 在异常前已执行。用户在自己的正常游戏中已确认阶段 2 生效；阶段 3 的最终真实体验仍建议用户重启后确认。
- 实际电网供需下长时间充放电、跨星球/读档后的实际功率表现、增产剂物品不同等级的边界表现，仍属于阶段 4 回归测试范围。
- 时间关系，阶段 3 只验证了 `BasePowerMW=100` 与默认 `54` 的读取；字段名仍为 `BasePowerMW`，不会把喷涂后的实际值写回配置。

## 6. Git

- 阶段 2 已获用户确认；`main` 更新到 `4e65220`。
- 阶段 3 分支：`stage/3-energy-exchanger`。
- 候选提交/标签在本报告提交后记录于阶段总结。
