# PowerStorageTweaks 阶段 4 报告：硬化、兼容性、文档与发布准备

- 日期：2026-12-26
- 需求基线：`docs/requirements.md` v0.5
- 分支：`stage/4-release`
- 版本：`1.0.0`（正式发布版）
- 状态：**阶段 4 已获用户最终确认（2026-12-26）；已合并 main 并创建最终 `v1.0.0` 标签。Thunderstore 实际上传尚未执行（环境无可用账号授权/令牌）。**
- 用户已确认阶段 1、2、3 通过；阶段 3 的确认发生于 2026-12-26。

## 1. 阶段 4 完成内容

- 升级版本为 **1.0.0**（`src/ModInfo.cs`、`src/Properties/AssemblyInfo.cs`）。
- 扩充配置边界测试：**146 → 172 项断言，全部通过**。
- 最终构建并完成 1.0.0 主菜单 smoke test。
- 补充完整用户文档：[README.md](../README.md)。
- 新增 [LICENSE](../LICENSE)（MIT）、[ACKNOWLEDGEMENTS.md](../ACKNOWLEDGEMENTS.md)、[CHANGELOG.md](../CHANGELOG.md)。
- 在源码仓库之外生成 Thunderstore 发布资产、icon、thumbnail 和 zip 发布包。
- 整理并记录实机确认证据、未覆盖的交互项、发布步骤。

阶段 4 未发现需要修改运行逻辑的缺陷；1.0.0 与 0.3.0 的目标框架/代码行为相同，差异是版本常量、扩充的测试和文档/发布资产。

## 2. 硬化与边界测试

### 2.1 代码审查结论

- 没有逐 tick 的 Harmony 补丁；`PowerSystem.Update` 的电力计算路径未被替换，只改组件配置字段。
- Harmony postfix 只在 `NewAccumulatorComponent`、`NewExchangerComponent`、`Import` 后运行。
- `Plugin.Update` 只在 LDB prefab 就绪前做初始化检查；`_definitionsApplied` 后立即返回，无持续全局扫描。
- 每个新建设备为 O(1) 设置字段；读档/导入为 O(n) 遍历该 `PowerSystem` 的池一次。
- 蓄电器、满态物品、交换器缓存的字段更新均有异常捕获；patch 设置失败会写日志，异常不会直接阻断游戏更新。
- 所有配置字段都在使用前经过解析/范围/换算校验；无效字段回退到原版（v0.5 规则）。
- 继续不修改 `CalculateActualEnergyPerTick`，不引入喷涂后的实际功率硬上限。

### 2.2 扩充后的边界断言

新增覆盖：

- 真实使用过的大数值配置 `150 / 225 / 10.8 / 540` → `2,500,000 / 3,750,000 / 10,800,000,000 / 9,000,000` 内部值。
- 精确最小正值：`0.00006 MW` 接受并换算为 `1 J/tick`；`0.000000001 GJ` 接受并换算为 `1 J`。
- 刚低于最小可表示值：`0.000059999 MW`、`0.0000000009 GJ` 回退原版。
- 所有字段同时无效时，四个字段全部回退原版。
- 沿用原有 146 项解析、单位换算、上下界、小数/整数/指数格式、逐字段回退、错误信息与默认值测试。

## 3. 实机确认证据（用户已确认阶段 2、3）

### 3.1 Stage 3/0.3.0 的旧存档实机日志（用户成功测试）

复制保存的用户成功会话日志（2026-12-26 16:25 左右）：

- 游戏加载了 **10 个插件**：Multifunction_mod、无限沙土、YummiHarness、Collector Deployer、LDBTool、DSP Custom Recipes、Station Logic Rules、PowerStorageTweaks 0.3.0、Quick Remote Storage Box、SmartWarningIcons。
- 日志中存在 `PowerStorageTweaks 0.3.0 loaded`、effective settings 和 `PowerStorage definitions applied`。
- 该会话使用 `150 MW / 225 MW / 5.4 GJ / BasePower 540 MW`：
  `charge=2,500,000 J/tick`、`discharge=3,750,000 J/tick`、容量 `5,400,000,000 J`、能量枢纽基准 `9,000,000 J/tick`。
- 6 个 `PowerSystem.Import` 调用：
  - 合计 **992 台蓄电器**、**18 台能量枢纽**。
  - 25 台蓄电器的当前电量高于新的 5.4 GJ 上限，被夹到 5.4 GJ；其余保留当前电量（样本 `cur=3,174,344,239 J` 保留）。
  - 18 台能量枢纽的 `maxPoolEnergy` 均为 5.4 GJ，`energyPerTick` 均为 9,000,000 J/tick；1 台缓存电量被夹到新上限，其余保留（样本 `currPoolEnergy=540,000,000 J`）。
- 存在实际新建组件记录：
  - `New Energy Exchanger configured: ... maxPoolEnergy=5400000000 J, energyPerTick=9000000 J/tick`。
  - `New accumulator configured: ... charge=2500000 J/tick, discharge=3750000 J/tick, max=5400000000 J, cur=0 J`。
- 用户成功会话的 `Player.log` 中没有 Exception/ERROR；BepInEx 日志中的 Warning 仅来自 Station Logic Rules（目标星球未加载规则暂停），没有 PowerStorageTweaks 的 warning/error。
- 用户随后明确确认“阶段3验收完毕，请继续阶段4”。

### 3.2 最终 1.0.0 smoke test

在用户当前配置（`MaxChargePowerMW=150`、`MaxDischargePowerMW=225`、`MaxStoredEnergyGJ=10.8`、`BasePowerMW=540`）下安装最终 1.0.0 构建并启动到主菜单：

```text
[Info   :   BepInEx] Loading [PowerStorageTweaks 1.0.0]
[Info   :PowerStorageTweaks] effective settings: Accumulator charge=150 MW (2500000 J/tick),
discharge=225 MW (3750000 J/tick), stored=10.8 GJ (10800000000 J),
EnergyExchanger BasePower=540 MW (9000000 J/tick)
[Info   :PowerStorageTweaks] PowerStorage definitions applied: accumulator charge=150 MW,
discharge=225 MW, capacity=10.8 GJ; EnergyExchanger BasePower=540 MW (9000000 J/tick);
full accumulator HeatValue=10800000000 J; Energy Exchanger buffer=10800000000 J
```

插件日志无 warning/error。游戏保持在该版本主菜单；未载入或改写游戏存档。

## 4. 兼容性、性能、日志检查

- **兼容性**：已与上述 9 个现有 mod 共同运行到实际旧存档，无新增异常；未承诺所有其他 mod/游戏版本。
- **性能**：按 2.1 的代码路径审查，无每 tick 新逻辑或持续全局扫描；没有单独的 CPU 微基准数据，阶段 4 结论基于代码结构与该会话无超时/错误。
- **日志**：用户实际成功会话与最终 1.0.0 smoke test 均无 PowerStorageTweaks Warning/Error；错误配置时的回退警告已在阶段 1 实际验证。
- **内存/线程**：所有补丁运行在游戏原有主线程调用（新建/导入）上；没有后台线程。
- **存档安全**：没有直接修改存档文件；组件修复在导入之后、游戏正常存读档流程内进行。

## 5. 发布资产（全部位于源码仓库之外）

位置：`C:\Users\77140\.dsh\cyberpunk2077\dsp-release-assets\power-storage-tweaks\`

| 文件 | 说明 / 哈希 |
| --- | --- |
| `thunderstore/manifest.json` | name `PowerStorageTweaks`, version `1.0.0`, description 221 字符, dependency `xiaoye97-BepInEx-5.4.17` |
| `thunderstore/icon.png` | 256×256 PNG, SHA-256 `D163641EE60FF173A80E0C961676D0651C46F51B0B6B4870F500DB0978971AA9` |
| `promo/thumbnail.png` | 1280×720 宣传图, SHA-256 `42B88BCAB82AE07FEA3E37A05C9C32EF69D8741E65957DBDB97C0FCB4500F080` |
| `packages/PowerStorageTweaks-1.0.0.zip` | 30,991 字节, SHA-256 `CECA09965AA57533BE93554B1E62F568C8D6A5FD62224C176F5F4B3F55987007` |
| `thunderstore/PUBLISHING.md` | 手动发布步骤（本次未上传） |

zip 内容：`manifest.json`、`icon.png`、`README.md`、`CHANGELOG.md`、`LICENSE`、`ACKNOWLEDGEMENTS.md`、`BepInEx\plugins\PowerStorageTweaks\PowerStorageTweaks.dll`。zip 内 DLL 与 `bin\PowerStorageTweaks.dll` 哈希相同。

- 最终 DLL：`bin\PowerStorageTweaks.dll`，26,624 字节，版本 1.0.0，SHA-256 `62AAABB85A05573A770456ABF18E01E7B17FD5F327ABF4352DBDC1D139CD8B10`。
- Thunderstore 元数据、icon、README、CHANGELOG、压缩包、thumbnail 均未加入源码仓库；源码仓库只包含 README、LICENSE、ACKNOWLEDGEMENTS、CHANGELOG 和 docs 等源码/开发文档。
- `website_url` 当前填 `https://github.com/XSun771/dsp-power-storage-tweaks`（参照前作仓库地址）；如实际仓库地址不同需更新。
- LICENSE 使用用户 GitHub 仓库的初始 MIT 许可证（`Copyright (c) 2026 X.Sun`）；GitHub 初始提交只包含该 LICENSE，合并时以远端的 LICENSE 为准。

## 6. 验收 / 已确认与未覆盖项

已由用户或实际操作确认：

- 阶段 1：配置生成、默认值、精度规则、注释、无效字段回退。
- 阶段 2：安装 DLL 后在旧存档里蓄电器修改生效（用户确认“修改成功了”）。
- 阶段 3：用户在实际游戏中验证并确认通过；成功会话日志见第 3.1 节。
- 最终 1.0.0 读取用户当前配置并应用定义的 smoke test。

仍未被自动化逐一覆盖的边界（建议记录为已知限制；不影响本次发布版功能范围）：

- 满态建筑实际拆除/拾取/重新放置后的逐项交互；物品形态的完整往返。
- 极大容量长时间充满/放空的连续运行；所有运行模式下的长期表现。
- 跨越多个存档的长期读档/存档往返。
- 与其他会修改同一字段的 mod 的冲突/加载顺序。
- 独立 CPU/帧率基准数据。

这些项目在阶段 1–3 的报告中已有说明；用户的实际旧存档测试确认了核心路径可运行。

## 7. Git 与最终确认

- 阶段 3 已确认；阶段 4 已获用户最终确认（“通过阶段4，发布吧。”）。
- 阶段 4 已合并到 `main`，并创建最终标签 `v1.0.0`；具体提交哈希见最终交付摘要。
- 发布 zip 已生成于源码仓库外；Thunderstore 上传未执行——当前环境没有可用 Thunderstore 账号授权/令牌或上传 CLI。zip 可直接作为上传文件；包页在最终确认时仍为未创建状态（HTTP 404）。
- 最终版本说明见 [CHANGELOG.md](../CHANGELOG.md) 和 [README.md](../README.md)。
