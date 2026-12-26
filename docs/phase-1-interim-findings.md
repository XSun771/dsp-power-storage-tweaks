# Phase 1 技术验证：中期发现与待确认项

- 日期：2026-12-26
- 状态：Phase 1 进行中，因需求与游戏原始数值冲突需要用户决定；**Phase 2 尚未开始**
- 需求依据：`docs/requirements.md` v0.2（用户已确认，只允许整数 MW/GJ）

## 已完成的技术检查

1. 阅读 `Assembly-CSharp.dll` 中与蓄电器、能量枢纽和电力系统相关的类型（本地反编译参考）：
   - `PowerSystem`
   - `PowerAccumulatorComponent`
   - `PowerExchangerComponent`
   - `PlanetFactory.CreateEntity` / `PlayerAction_Build.DoDismantleObject`
   - `UIAccumulatorWindow` / `UIPowerExchangerWindow`
   - `ItemProto` / `PrefabDesc`
2. 确认游戏内部的能量单位是**每 tick 的能量**（`long`），UI 显示功率时乘以 60；因此 UI 的 W 与内部 `*EnergyPerTick` 满足 `W = valuePerTick * 60`。
3. 建立 Git 仓库和阶段分支，记录需求修订；创建了临时探测插件验证插件可被 BepInEx 加载，但直接启动游戏时因 Steam 未运行导致 `SteamAPI_Init()` 失败、游戏提前退出；探测插件已从游戏插件目录移除。**本地运行时数值尚待通过 Steam 启动后确认。** 未修改任何游戏文件或存档。

## 发现 1：只允许整数 MW/GJ 无法表达游戏原版蓄电器数值

根据游戏控件的运算路径以及当前公开的 DSP 资料，蓄电器/能量枢纽的原始额定值为：

| 对象 | 游戏原版值 | 换算成整数 MW/GJ |
| --- | --- | --- |
| 蓄电器最大充电功率（Input Power） | 1.50 MW = 25,000 J/tick | 不是整数 MW |
| 蓄电器最大放电功率（Output Power） | 2.25 MW = 37,500 J/tick | 不是整数 MW |
| 蓄电器最大蓄电量（Accumulated） | 540 MJ = 540,000,000 J | 0.54 GJ，不是整数 GJ |
| 能量枢纽最大充电功率（基础） | 54.0 MW = 900,000 J/tick | 54 MW（整数） |
| 能量枢纽最大放电功率（基础） | 54.0 MW = 900,000 J/tick | 54 MW（整数） |

> 公开数值来源：[DSP Wiki - Accumulator](https://dsp-wiki.com/Accumulator)、[DSP Wiki - Energy Exchanger](https://dsp-wiki.com/Energy_Exchanger)。游戏内部字段为 `inputEnergyPerTick`、`outputEnergyPerTick`、`maxAcuEnergy`、`energyPerTick`。

这意味着需求中的三条同时成立时有冲突：

- 数值只允许整数；
- 功率单位 MW、容量单位 GJ；
- 自动生成的默认配置值等于原版数值，不修改配置时行为与原版一致。

蓄电器的 1.50 MW、2.25 MW 和 0.54 GJ 都不是整数，**在“整数 MW/GJ”的配置格式里不存在能同时满足三条的默认值**。

### 可选处理方式（需要用户选择）

**方案 A：保留 MW/GJ，但允许小数。**

- 配置写成 `1.5`、`2.25`、`0.54`；默认值与游戏原版完全一致。
- 这会撤销用户之前“不允许小数”的决定；最大上限仍是 1,000,000 MW/GJ。

**方案 B：把配置单位改成 kW / MJ，整数填写。**

- 蓄电器：`1500` kW、`2250` kW、`540` MJ；能量枢纽：`54000` kW。
- 精确对应原版，同时支持整数和小数位更细的功率调节（1 kW 步进）。
- 需要把单位及最大上限从 MW/GJ 换算：若保留原来的物理上限 1,000,000 MW/GJ，配置上限是 1,000,000,000 kW/MJ；若只保留数字上限 1,000,000，则相当于最大 1,000 MW/1,000 GJ。

**方案 C：保留 MW/GJ 且只允许整数，但默认配置字段留空表示“使用原版”。**

- 例如：`MaxChargePowerMW =`（空）表示使用原版 1.5 MW；填写时只能写 `1`、`2`、`3` 等整数。
- 不修改配置时行为与原版完全一致；用户输入仍然只能整数并遵守 `(0, 1000000]`。
- 代价：配置字段不再有数字默认值，游戏原版的小数数值只能通过“留空”获得，不能手动写出 1.5 MW。

不推荐直接把默认值四舍五入为 2 MW 等：那会在用户未修改配置时改变原版行为。

## 发现 2：蓄电器“满”不是另一种建筑，而是同一组件的能量状态

代码事实：

- 蓄电器建筑只有一个 `PowerAccumulatorComponent`；判断是否“满”是 `curEnergy == maxEnergy`，没有单独的 `FullAccumulatorBuilding` 实体切换。
- 放置“蓄电器（满）”物品时，`PlanetFactory.CreateEntity` 会读取 `itemProto.HeatValue` 作为 `curEnergy`，然后把实体 protoId 调回普通蓄电器物品。
- 拆除时，`PlayerAction_Build.DoDismantleObject` 只有在 `满物品.HeatValue == 当前 maxEnergy` 时才把返还物品切换为“蓄电器（满）”；否则返还普通蓄电器物品。

因此：

1. **仅提高 maximum energy 时，已经充满的蓄电器建筑不会被转换成另一种建筑。** 它还是同一个蓄电器，只是 `curEnergy < maxEnergy`，在电网有富余时会正常再充电。用户担心的“满态建筑一下子变成普通蓄电器导致建筑状态 BUG”在建筑本体上不存在独立的切换路径。
2. 真正需要处理的是 **“蓄电器（满）”物品的 `HeatValue`（静态物品定义）**。如果运行时 `maxEnergy` 被改大、但满物品的 `HeatValue` 仍为旧值，拆除满电蓄电器时游戏的等值检查会失败，可能返还空物品并丢失电量；重新放置满物品也会按旧容量充能。
3. 满物品的 `HeatValue` 是物品类型的全局值；若把它对齐到新容量，**所有同为“蓄电器（满）”的物品都会同步变成新的满容量**。这会重新定义满物品携带的能量（容量变大/变小时能量随之改变），需要在阶段 2 测试并明确这是“容量重定义”，而不是额外凭空补能。

### 需要用户确认

- 是否接受**把“蓄电器（满）”物品也定义为新配置的满容量**（推荐：否则拆除/重放和容量一致性会出现问题）？
- 如果容量提高，原来已经满的物品/建筑会按“新容量下未满”的语义处理：建筑会继续充电，满物品的 `HeatValue` 改成新的满容量。是否接受？

## 发现 3：能量枢纽充放电共用一个基础字段，且增产剂会加速

代码事实：

- `PowerExchangerComponent` 只有一个 `energyPerTick`，充/放电方向共用；`CalculateActualEnergyPerTick(isOutput)` 在此基础上叠加 `Cargo.accTableMilli[...]` 的加速效果。当前资料显示基础为 54 MW，使用增产剂后可到 108 MW。
- 游戏界面用 `currEnergyPerTick` 显示实际速率。`PowerSystem.Update` 分别调用 `InputCaps()`（充电）和 `OutputCaps()`（放电）。
- 要分别配置最大充电功率和最大放电功率，阶段 3 不能只改一个 `energyPerTick`；需要根据充/放电方向分别限制实际每 tick 功率，并确保 `energyPerTick` 的基础值和增产剂加成逻辑都受配置上限控制。

### 需要用户确认

- 配置的 MW 应该成为**实际功率硬上限**（包含增产剂/科技加速带来的增益）吗？推荐“是”，否则在增产剂加速时实际功率可能超过用户设的最大值。
- 还是只替换界面/基础额定值，保留增产剂加成继续超过该值？

## 当前结论与下一步

- 阶段 2 的蓄电器数值修改在技术上可行：`inputEnergyPerTick`、`outputEnergyPerTick`、`maxEnergy` 都被明确暴露在 `PowerAccumulatorComponent` 中，且 `PowerSystem.Update` 直接按这三个字段计算充放电。
- 阶段 3 需要为能量枢纽实现充放电方向的独立限制，因为游戏原生没有分开的字段。
- 阶段 1 的配置骨架和默认值暂时被**单位/默认值冲突**阻塞；用户选定方案后才能实现并生成正确的配置默认值，再继续阶段 1 收尾。

当前 Git 分支：`stage/1-technical-validation`；Phase 1 尚未完成，不进入 Phase 2。
