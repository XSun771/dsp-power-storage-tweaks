# Phase 1 追加核查：能量枢纽的实际功率与增产剂

- 日期：2026-12-26
- 状态：后续已由用户确认（方案 A + 内部缓存联动），见文末；阶段 2 仍未开始
- 触发：用户提出能量枢纽可能只是使用蓄电器自身充放电功率，以及喷涂增产剂后的蓄电器功率是写死还是现场计算

## 结论摘要

1. **能量枢纽确实有自己的基础功率字段 `PowerExchangerComponent.energyPerTick`，不是只借用蓄电器组件的 `inputEnergyPerTick` / `outputEnergyPerTick`。**
2. **蓄电器建筑本身没有增产剂加速的运行时公式**；蓄电器建筑被设置成 100 MW 后，其充放电上限就是 100 MW。
3. **“喷涂蓄电器后加速”发生在能量枢纽内部**：实际功率是能量枢纽自己的 `energyPerTick` 基础值乘以物品的增产剂加速系数，运行时计算，不是写死的加速后数值。Mk.III 喷涂的蓄电器可让能量枢纽的基础 54 MW 变为实际 108 MW。
4. 这与之前已经确认的“能量枢纽配置是实际功率硬上限”发生冲突，需要重新选择语义。
5. 另外发现：能量枢纽内部缓存 `maxPoolEnergy` 等于一个满蓄电器物品的 `HeatValue`。若修改蓄电器满容量，必须同步该内部缓存，否则每次循环会凭空产生或销毁能量。

## 1. `energyPerTick` 是真实使用的能量枢纽功率

代码路径（当前本机游戏 Assembly-CSharp 反编译）：

- `PrefabDesc` 从能量枢纽预制体读取 `exchangeEnergyPerTick`，存入自己的 `exchangeEnergyPerTick`。
- `PowerSystem.NewExchangerComponent` / `Import` 把它赋给 `PowerExchangerComponent.energyPerTick`。
- `PowerExchangerComponent` 另外保存：
  - `currPoolEnergy`：能量枢纽内部正在充入/放出的那一个蓄电器对应的电量
  - `maxPoolEnergy`：内部缓存上限
  - `emptyCount` / `fullCount`：空、满蓄电器物品的数量
- `PowerSystem.Update` 在充电分支调用 `InputUpdate`，在放电分支调用 `OutputUpdate`。两者都以 `CalculateActualEnergyPerTick(...)` 作为每 tick 的最大能量，把电网能量充入 `currPoolEnergy` 或从 `currPoolEnergy` 放回电网。
- 当 `currPoolEnergy` 达到 `maxPoolEnergy`（充电）或耗尽（放电）时，才把一个空蓄电器物品换成满蓄电器物品，或反向转换。

**能量枢纽代码没有读取蓄电器建筑组件的 `inputEnergyPerTick` 或 `outputEnergyPerTick`。** 这两个字段的读取只出现在 `PowerSystem.Update` 的独立蓄电器分支，以及 UI/统计代码。

因此：

- 能量枢纽的 `energyPerTick` 是它自身的真实交换功率字段，不是遗留字段。
- 配置一只独立摆放的蓄电器为 100 MW 充电，**不会**让能量枢纽也以 100 MW 工作；能量枢纽仍按它自己的功率运行。
- 能量枢纽只有一个共用的基础 `energyPerTick`，充电和放电方向都使用它；之前“不拆分充放电”的判断仍然成立。

公开资料也描述了这一机制：基础 54 MW；给蓄电器喷涂 Mk.III 增产剂后可到 108 MW；满充一个蓄电器在基础 54 MW 下需要 10 秒（540 MJ / 54 MW）。见 [DSP Wiki - Energy Exchanger](https://dsp-wiki.com/Energy_Exchanger)。

## 2. 喷涂增产剂的系数是现场计算的

### 独立蓄电器建筑

- `PowerAccumulatorComponent` 只有充放电功率、当前电量、最大电量等字段，**没有增产剂等级字段**。
- `PowerSystem.Update` 的独立蓄电器循环直接调用 `InputCap()` / `OutputCap()`，它们只使用 `inputEnergyPerTick`、`outputEnergyPerTick`、`curEnergy`、`maxEnergy`。
- 该循环没有读取 `Cargo.accTableMilli`，也没有任何代码把蓄电器建筑的功率乘以增产剂系数。

结论：**如果把蓄电器建筑的最大充电功率配置为 100 MW，那么它的充放电上限就是 100 MW，喷涂增产剂不会在建筑本体上把它乘以任何系数。**（建筑实体也不保存物品的喷涂等级。）

### 能量枢纽

- 能量枢纽处理空/满蓄电器时，会使用这些物品的增产剂等级 `inc`（保存在 `emptyInc` / `fullInc` / `poolInc` 中）。
- `PowerExchangerComponent.CalculateActualEnergyPerTick(isOutput)` 的计算为：

  `实际值 = energyPerTick + floor(energyPerTick × Cargo.accTableMilli[当前物品的增产剂等级] + 0.1)`

- `Cargo.accTableMilli` 的等级系数包括 `0.25 / 0.50 / 0.75 / 1.00 ...`。游戏里的 Mk.I / Mk.II / Mk.III 喷涂对应等级 1 / 2 / 4，所以常见加速为 +25% / +50% / +100%。
- 这是**每次处理时按物品当前喷涂等级现场计算**的，不是预制体里预先写死的“增产剂后功率”。基础值仍然是能量枢纽自己的 `energyPerTick`，不是蓄电器的 100 MW。

所以，如果一个 **100 MW 基础值**的能量枢纽处理 Mk.III 喷涂蓄电器，实际值可达 **200 MW**（在没有被其他上限截断时）。

## 3. 与“实际功率硬上限”的冲突

上一版 v0.3 接受了：能量枢纽使用一个共用 `MaxPowerMW`，并且它是包含增产剂/科技加成的实际功率硬上限。

新发现使这条需求出现矛盾：

- 如果 `MaxPowerMW` 既代表基础值又硬性截断实际值，默认 `54` 会把原版喷涂后可以到达的 `108 MW` 压回 `54 MW`；等于未修改配置时也改变了原版行为。
- 如果硬上限默认设为 `108`、基础值仍固定为原版 `54`，那么这一个参数只能限低，不能通过提高基础值把能量枢纽调强。
- 如果只改基础值、不在喷涂后截断，默认 `54` 能保持原版行为，配置 `100` 时喷涂后实际可到 `200`；这符合“现场计算，只改基础值即可”，但不再是“实际功率硬上限”。

### 可选方案

**方案 A（推荐，符合“只要改到基础值”）：基础值语义。**

- 配置只设置能量枢纽的基础 `energyPerTick`，默认 `54 MW`。
- 喷涂加速继续由游戏现场计算：实际值 = 基础值 ×（1 + 增产剂加速系数）。
- 优点：默认不修改时与原版完全一致；逻辑最简单；喷涂后能超过基础值（如配置 100 MW + Mk.III 可到 200 MW）。
- 建议把键名改成更准确的 `BasePowerMW`；默认仍为 `54`。

**方案 B：基础值 + 硬上限两个配置。**

- `BasePowerMW` 默认 `54`，`MaxPowerMW`（实际硬上限）默认 `108`。
- 实际每 tick 功率 = `min(基础值经过喷涂加速后的结果, 硬上限)`。
- 这样可以既提高基础值又限制最终最大值，但配置从一个值变成两个值，且用户需要同时理解两个参数。

**方案 C：只保留硬上限，不改基础值。**

- 基础值固定为原版 `54 MW`，`MaxPowerMW` 默认 `108` 才不改变原版。
- 只能把实际上限调低，不能提高基础交换能力。不推荐。

请选择 A / B / C；如果选 A，也请确认是否把键名改为 `BasePowerMW`。

## 4. 新发现：能量枢纽内部缓存与蓄电器容量必须联动

- `PrefabDesc` 设置能量枢纽的 `maxExcEnergy` 时，读取的是 `LDB.items.Select(fullId).HeatValue`，其中 `fullId` 是满蓄电器物品。
- 能量枢纽组件导入/新建时令 `maxPoolEnergy = desc.maxExcEnergy`。
- 当前原版对应 `540 MJ` 的满蓄电器物品 `HeatValue`，因此能量枢纽内部缓存也是 `540 MJ`。

用户已接受：把“蓄电器（满）”物品的 `HeatValue` 定义为新配置的满容量。此时如果能量枢纽的 `maxPoolEnergy` 仍保留旧的 `540 MJ`，就会出现：

- 充电：只花 540 MJ 就生产一个写着更高容量的“满”物品 → 凭空增能；
- 放电：消耗一个写着更高容量的“满”物品，却只放出 540 MJ → 凭空丢能。

因此必须让能量枢纽的内部缓存（`maxPoolEnergy` / `maxExcEnergy`）**自动跟随蓄电器最大蓄电量配置**，而不是保留旧值。它不是新的独立配置项，而是同一容量配置在能量枢纽缓存上的必要同步。

请确认是否接受这个自动联动。若拒绝，则在“满物品 HeatValue 也随容量改变”的前提下，无法保证能量守恒，阶段 2 的容量功能无法安全实现。

## 当前状态

- 阶段 1 的配置解析代码骨架和单元测试已建立（等待这轮语义确认后调整）；未实现任何游戏行为修改。
- 用户中止的上一次运行时探测没有完成；临时测试插件已从游戏目录移除，游戏进程与 Steam 均未运行，未生成配置文件。
- 在新的能量枢纽语义确认前，阶段 1 不标记完成，不进入阶段 2。

## 用户确认结果（2026-12-26，随后）

- 采用**方案 A：基础值语义**，键名改为 `BasePowerMW`，默认 `54`；喷涂增产剂后的实际功率继续由游戏现场计算，不再把配置当作包含喷涂加成的实际硬上限。
- 接受能量枢纽内部缓存 `maxPoolEnergy` / `maxExcEnergy` 自动跟随蓄电器最大蓄电量配置。
- 需求文档更新为 v0.4；两项确认均已记录在 `docs/requirements.md`。
