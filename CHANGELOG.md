# Changelog / 更新日志

本文件记录 PowerStorageTweaks 的主要变更。

## [1.0.0] - 2026-12-26

### 中文

- 首个发布版本。
- 支持配置蓄电器的最大充电功率、最大放电功率、最大蓄电量；作用于所有存档、所有星球上已有的和新建的蓄电器。
- 支持蓄电器（满）物品的满容量重定义；容量降低时夹紧已有电量，容量升高时保留当前电量、不补能。
- 支持配置能量枢纽充电/放电共用的基础交换功率；喷涂增产剂后的实时加速保持原版公式，不设实际功率硬上限。
- 能量枢纽内部缓存上限自动跟随蓄电器容量配置。
- 提供 BepInEx 配置文件、中文/英文注释、小数支持、向下取整到内部整数单位、按字段回退原版及警告日志。
- 配置注释包含参考换算 `1 J/tick = 0.00006 MW`。
- 不提供游戏内 UI，不支持配置热重载；修改配置后需重启游戏。

### English

- Initial release.
- Configurable accumulator maximum charge power, discharge power, and stored energy capacity for all saves, planets, existing and newly built accumulators.
- The full accumulator item uses the configured full capacity; lowering capacity clamps stored energy, raising capacity preserves current energy without adding charge.
- Configurable shared base exchange power for the Energy Exchanger; the game's live proliferator acceleration formula is preserved with no hard actual-power cap.
- The Energy Exchanger internal buffer capacity follows the configured accumulator capacity.
- BepInEx config with Chinese/English comments, decimal support, floor conversion to internal integer units, per-field vanilla fallback and warning logs.
- Config comments include the reference conversion `1 J/tick = 0.00006 MW`.
- No in-game UI and no config hot-reload; restart the game after changing the config.
