# KitchenChaos - 单人 / AI 协作 / 本地双人厨房模拟游戏

[![Build Status](https://github.com/xiaoxiaoguai0110/KitchenChaosProject/actions/workflows/build.yml/badge.svg)](https://github.com/xiaoxiaoguai0110/KitchenChaosProject/actions/workflows/build.yml)

基于 Unity 开发的厨房模拟游戏，支持单人挑战、AI 队友协作和本地双人合作，灵感来源于《胡闹厨房》。该项目从 Unity 教程项目起步，经过持续重构与扩展，已演变为一个包含 AI 队友系统、复杂决策逻辑和完整游戏循环的独立项目。

项目后续打磨计划与任务状态见 [ROADMAP.md](ROADMAP.md)。

---

## 项目亮点

### 1. AI 队友系统（核心玩法）
单人模式下 Player 2 由 AI 控制，实现了完整的"观察-决策-执行"循环：

**目标选择系统：**
- 根据手上物品 + 当前订单智能决策下一步目标
- 优先处理较早订单，并优先安排需要煎制、切制等耗时加工的食材
- 候选柜台按照交付、加工、取餐盘、取原料等行为价值评分，同类目标再结合距离选择
- 实时扫描场景柜台与两名角色手中的食材，并将生食材可加工出的成品计入当前进度
- 预约当前订单与目标食材；真人抢先接手同一食材时，AI 会取消预约并重新规划，避免重复制作
- 支持"原料追溯"——当订单需要加工后的成品（如 CookedMeat）时，自动反向查找配方链，追溯到对应的生原料（RawMeat）并完成加工流程
- 使用 `list.Contains()` 做差集运算实现"订单需要的 - 台子上已有的 = 真正缺的"
- **按订单锁定装盘**——盘子里已有食材是某个订单的子集时才继续装该订单的食材，杜绝混装

**模块化 AI 架构：**

| 模块 | 职责 |
|------|------|
| `AIPlayer` | Unity 生命周期、Idle / Moving / Acting 三态调度 |
| `AIPlayerTargetSelector` | 维护任务预约，并按行为价值和距离选择目标柜台 |
| `AIOrderPlanner` | 计算订单缺口、识别加工进度、确定食材优先级并反查原料 |
| `AIPlayerActionController` | 执行普通交互、切菜节奏和炉灶等待 |
| `AIPlayerMovement` | NavMeshAgent 路径跟随、脱困重规划、目标超时及 AI 移动状态反馈 |

- `AIPlayer` 从 500+ 行缩减为轻量入口，不再同时承担所有决策和动作细节
- 目标选择、订单推理、移动和加工均可独立修改，降低新增菜谱或行为时的影响范围
- 场景保留 `AIPlayer` 与 `NavMeshAgent` 组件，已有 ScriptableObject 配方引用无需迁移
- 真人仍由 `CharacterController.Move()` 驱动；AI 则由 `NavMeshAgent` 直接更新位置和行进中的朝向，避免两个组件抢同一个 Transform
- AI 的 `agent.velocity` 只回传给 `Player` 作为行走动画与脚步声状态，不再用于 CharacterController 位移
- 出生点偏离 NavMesh 时尝试采样可行走位置并 `Warp`；暂停保留路径，路径失败或持续卡住时重新规划
- 连续无有效位移时自动更换站位并重新规划；目标长期不可达时会放弃并重新选择

**碰撞检测与主动避让：**
- `AIPlayerTargetSelector.IsBlocked()` — 每帧检查目标柜台是否被玩家占用
- 通过 `CanAddKitchenObjectSO()` 预测交互是否成功，食材不合法/已存在时立即换目标
- 从根本上解决了 AI 与玩家选同一柜台时卡死不动的死循环问题

**技术挑战与解决方案：**
- 首次交互后 0.8s 冷却导致 AI 频繁发呆 → 优化为 0.15s，连贯性大幅提升
- `missingIngredients` 只包含成品食材，找不到对应的 ContainerCounter 导致死锁 → 新增配方反向查询
- 订单生成前 AI 乱拿原料 → 改为事件驱动，监听到第一个订单后再行动
- AI 与玩家选同一柜台后卡死不动 → 每帧检测柜台是否被占，提前换目标而非事后补救
- 代码膨胀（单文件 500+ 行）→ 按状态调度、目标决策、订单规划、动作和移动拆分为 5 个模块
- 游戏结束倒计时只到 1 不到 0 → 延迟一帧切状态 + UI 钳制 `Mathf.Max(0, timer)`
- AI 把不同订单的食材混装到一盘 → 按订单锁定装盘，盘子里食材必须是某个订单的子集才继续装

### 2. OOP 架构设计
- **多态继承体系**：`BaseCounter` 作为抽象基类，7 个子类各自重写 `Interact()` 实现不同柜台行为
- **ScriptableObject 数据驱动**：食材属性、切菜配方、烹饪配方、订单模板全部配置化，无需修改代码即可扩展新菜品
- **组件式设计**：AI 作为独立的 `MonoBehaviour` 组件挂载到 Player 2 上，由 `GameManager` 按游戏模式启停 AI、NavMeshAgent 与 Player 2 输入

### 3. 事件驱动架构
- 使用 C# `event` 关键字实现模块间解耦
  - `OrderManager.OnRecipeSpawned` → OrderListUI 刷新 + AI 启动决策
  - `CuttingCounter.OnCut` → SoundManager 播放音效
  - `KitchenObjectHolder.OnDrop / OnPickup` → 全局物品拾取/放下音效
- 避免直接依赖，新增 AI 等模块时不需要修改已有代码
- 静态事件在 `SubsystemRegistration` 阶段自动重置，支持关闭 Domain Reload 的快速 Play Mode
- 普通事件使用 `OnEnable` / `OnDisable` 对称订阅和解绑，避免重进场景后重复音效或重复 UI 回调

### 4. 双人输入系统
- Player 1 和 Player 2 都使用独立的 Unity Input System Action Map，并分别保存改键结果
- 键盘双人默认使用 `WASD + E/F` 与 `方向键 + 右 Ctrl/右 Shift`，数字小键盘仍作为 Player 2 备用键位
- 单手柄会自动分配给 Player 2；双手柄分别分配给 Player 1 / Player 2，避免一个手柄同时操纵两人
- 操作提示会根据玩家最后使用的键盘或手柄，切换对应的按键标识

### 5. 模式选择与菜单系统
- 主菜单提供“单人模式”和“本地双人”入口；单人模式可继续选择独自挑战或启用 AI 厨师
- `GameModeSelection` 在场景切换时保存当前模式，`GameManager` 根据模式分配 Player 2 / AI 控制权
- 菜单采用 1920×1080 参考分辨率和 `Scale With Screen Size`，兼容不同窗口尺寸
- 设置面板支持全屏/窗口切换，按钮提供鼠标与键盘选中反馈
- ICE TextMeshPro 字体使用动态多图集，新增中文文案不再显示缺字方框

### 6. 版本控制与工程实践
- 语义化版本号（v1.1 ~ v1.15），每次更新有明确版本记录
- 每次 commit 聚焦单一变更，commit message 规范化
- 从单文件逐步重构为清晰的方法分拆，保证可维护性
- SSH 部署，自动化推送流程

---

## 游戏玩法

### 游戏模式

- **单人挑战**：只启用 Player 1，不生成第二名角色控制逻辑
- **单人 + AI**：Player 1 由玩家控制，Player 2 交给 AI 队友
- **本地双人**：禁用 AI，由两名玩家共同操作 Player 1 和 Player 2

模式从 `Assets/Scenes/0-GameMenu.unity` 选择，进入游戏场景后由 `GameManager` 自动配置控制权。

### 核心循环

1. **拿食材** → ContainerCounter 获取原料
2. **加工处理** → CuttingCounter 切菜 / StoveCounter 烹饪
3. **组合装盘** → ClearCounter 将食材组合到盘子
4. **完成订单** → DeliveryCounter 送餐

---

## 运行项目

### 环境要求

- Unity `2022.3.62f1c1`（建议使用相同版本，避免资源重新序列化）
- Windows、macOS 或 Linux 上可运行 Unity Editor 的环境
- 双人游玩需要一套键盘；键位可在游戏设置中查看和调整

### 启动步骤

1. 克隆仓库：`git clone git@github.com:xiaoxiaoguai0110/KitchenChaosProject.git`
2. 在 Unity Hub 中选择 **Add project from disk**，打开仓库根目录
3. 等待 Unity 完成资源导入和脚本编译
4. 打开 `Assets/Scenes/0-GameMenu.unity`，点击 Play 开始运行

> 如果使用不同的 Unity 小版本，首次导入时间可能较长。请不要提交自动生成的 `Library/`、`Temp/`、`Logs/` 或 `obj/` 目录。

---

## 版本记录

### v1.17 - AI 移动改由 NavMeshAgent 驱动
- AI 模式下由 `NavMeshAgent` 直接更新角色位置和行进中的旋转，不再通过 `Player.MoveTowardsVelocity()` / `CharacterController.Move()` 驱动 AI
- 真人玩家继续使用 CharacterController；本地双人模式禁用 AI Agent，AI 模式关闭 Player 2 输入，避免重复控制
- `agent.velocity` 继续提供行走动画与脚步声所需的速度状态，暂停恢复时保留当前寻路目标
- 保留到达判断、路径失败、目标超时和卡住重规划；Agent 出生位置不在 NavMesh 上时尝试 `SamplePosition()` + `Warp()` 修正
- 静态代码检查通过；当前环境的 Unity Editor 无有效许可证，尚未完成本版本的编译与场景玩法验证

### v1.16 - AI 任务预约与目标优先级
- AI 目标选择由随机候选升级为“行为价值 + 距离”评分，优先交付、加工和继续半成品
- 优先处理较早订单，并优先制作煎制、切制等加工耗时更长的缺失食材
- 新增订单与食材任务预约，使 AI 在领取、加工和装盘阶段保持一致目标
- 场景柜台以及真人、AI 手中的原料和潜在加工产物统一计入制作进度
- 真人抢先领取或加工预约食材时，AI 会主动放弃原任务并重新规划，减少重复制作
- Windows x64 正式构建通过，成品可正常启动且启动日志无异常

### v1.15 - 移动手感、交互提示与即时反馈
- 真人与 AI 共用加减速后的实际水平速度，转向、行走动画和脚步声会随当前速度平滑变化
- 交互检测从单射线升级为范围候选评分，综合朝向、距离、遮挡和当前选择稳定性，减少柜台高亮跳动
- Player 1 / Player 2 新增独立交互提示，自动显示当前键盘或手柄按键；失败操作会给出明确原因
- 新增运行时反馈中心：拾取与放下弹跳、切菜粒子和轻微镜头震动、炉灶状态跳字、送餐成功/失败反馈
- 暂停期间统一冻结玩家、AI、订单、炉灶和盘子等玩法模拟，重新开始、返回菜单及结算时会恢复时间缩放
- 双人同时靠近柜台时分别维护选择状态，一名玩家移开不会错误关闭另一名玩家的柜台高亮

### v1.14 - 双玩家输入、结算统计与编码清理
- Player 1 / Player 2 全部迁移到 Input System Action Map，支持键盘双人和最多两个手柄
- Player 2 默认改用方向键、右 Ctrl、右 Shift，不再依赖数字小键盘，并可在设置页独立改键
- 设置页新增玩家切换按钮，交互提示根据最后使用的设备显示 `K`（键盘）或 `G`（手柄）标识
- 暂停页增加重新开始；结算页显示成功订单、失败订单和最终分数
- 成功订单计 `100` 分，错误上菜与倒计时结束时未完成订单各扣 `25` 分，最低为 `0`
- 所有 C# 脚本完成严格 UTF-8 扫描，修复乱码文字并增加 `.editorconfig` 编码约束

### v1.13 - AI NavMesh 寻路、脱困与事件生命周期
- AI 改用 NavMesh 计算完整路径，CharacterController 仍作为唯一实际位移入口
- 围绕柜台采样多个可交互站位并选择较短完整路径，不再沿直线穿越厨房布局
- 连续 `2s` 无有效位移时重新规划，最多重试 `2` 次；单目标到达时间超过 `12s` 时自动放弃
- 玩家移动时参与局部避障，停止后使用 NavMesh Carving；玩家占用的柜台会被 AI 短暂排除
- AI Agent 半径与 KitchenAgent 烘焙半径统一为 `0.65`，移动速度统一为 `5`
- 静态事件改用 `RuntimeInitializeOnLoadMethod(SubsystemRegistration)` 自动重置
- GameInput、Player、AI、Manager、UI 和按钮监听统一使用 `OnEnable` / `OnDisable` 管理
- 新增事件生命周期 EditMode 测试；AI 冒烟测试与 Unity 脚本编译均通过

### v1.12 - 游戏内 UI 重做与 NavMesh 基础配置
- 订单列表、倒计时、游戏时钟、暂停、设置和结算界面统一为主菜单的深棕、橙色、奶油白与青绿色视觉风格
- 订单改为卡片布局；游戏时钟固定在右上角，并在最后 10 秒切换警告色与脉冲反馈
- 暂停、设置和结算面板加入不受 `Time.timeScale` 影响的弹出动画
- 结算界面新增“再来一局”和“返回菜单”，设置界面改用百分比音量与整齐的按键绑定列表
- 新增 `UIPopupAnimator` 与 `GameSceneUIBuilder`，集中复用弹窗动效并支持重复应用游戏内 UI 风格
- 引入 Unity AI Navigation `1.1.7`，新增 `KitchenAgent`、`NavGround`、`NavObstacle`、`NavMeshSurface` 与厨房导航烘焙数据
- AI 角色已配置对应的 `NavMeshAgent`；当前版本完成寻路基础设施，路径跟随与卡住重规划仍列入后续实现
- 补充 UI 事件解绑、倒计时不再短暂显示 0，并修正游戏结束后时钟仍显示的问题

### v1.11 - 主菜单与游戏模式
- 重做主菜单视觉层级，新增悬停/选中反馈与响应式 Canvas 缩放
- 新增单人挑战、单人 + AI、本地双人三种游玩方式
- `GameManager` 按模式启用 Player 2 或 AI，避免真人输入与 AI 抢占同一角色
- 新增基础显示设置面板，支持全屏与窗口模式切换
- ICE SDF 改为动态多图集，修复新增中文文案显示方框的问题
- 新增 `ROADMAP.md`，记录后续打磨优先级和验收标准

### v1.10 - CharacterController 移动重构
- 玩家和 AI 从“动态 Rigidbody + 直接修改 Transform”迁移到 `CharacterController.Move()`
- 移除角色对象上的 Rigidbody 与独立 CapsuleCollider，避免物理系统和 Transform 同时控制位置
- 真人和 AI 复用 `Player.Move()` 移动入口，统一碰撞行为
- 玩家移动从 `FixedUpdate()` 调整到 `Update()`，与 CharacterController 的逐帧移动方式一致

### v1.9 - AI 玩家模块化重构
- 将单文件 AI 拆分为状态调度、目标选择、订单规划、动作控制和移动控制 5 个职责模块
- `AIPlayer` 仅保留 Unity 生命周期和 Idle / Moving / Acting 状态流转
- 保持原有 Inspector 配方字段及场景组件兼容，无需重新绑定预制体
- 补充事件解绑和配方列表空引用保护
- 通过 Unity 2022.3 批处理编译验证

### v1.8 - AI 智能装盘：按订单锁定，避免混装
- **按订单锁定装盘**：盘子里已有食材必须是某个订单的子集才继续装该订单
- 不再混装多个订单的食材到同一盘子，杜绝"永远凑不齐"的死锁
- **禁止随机放食材**：AI 不再把食材随手放到非目标 ClearCounter 上
- 回归默认 Unity 编译，移除测试程序集依赖

### v1.7 - AI 碰撞检测 + 倒计时修复 + GameOver 逻辑修正
- **`IsTargetCounterBlocked()`** — 每帧检测目标柜台是否被占，提前换目标
- **`CanAddKitchenObjectSO()`** — 无副作用预测食材能否装盘
- AI 启动时机：新增 `hasReceivedFirstOrder`，订单未加载前不行动
- `TurnToGameOver()` 修正：`EnablePlayer()` → `DisablePlayer()`
- 计时器归零延迟：保留一帧显示 0，UI 添加 `Mathf.Max` 钳制

### v1.6 - AIPlayer 状态机重构
- 显式状态机：`enum AIState` + `switch(data:Idle/MovingToTarget/Cutting/Waiting)`
- 删除旧 `AIActionType`，用统一 `ChangeState()` 管理状态切换
- `HandleActionAtCounter` 拆分为 `OnReachedTarget` + `UpdateCutting` + `UpdateWaiting`
- 每个状态逻辑完全隔离，降低维护成本和 Bug 风险

### v1.5 - AI 原料追溯与死锁修复
- 新增配方反向查询：AI 能自动将"成品需求"追溯为"原料需求"
- 实时场景扫描：统计 ClearCounter 上已有食材，只拿真正缺的
- 修复空目标死锁：`availableCounters` 为空时保底去 ContainerCounter
- 冷却时间优化：0.8s → 0.15s，AI 行动更连贯

### v1.4 - AI 代码重构与智能装盘
- 全面重构：`PickNewTarget` 拆分为 7 个语义化方法
- `IsPlateMatchingAnyOrder` 检查：只送完整匹配订单的菜品
- 按订单需求拿原料，不再随机拿食材
- Build 修复：删除 `UnityEditor.Rendering.CameraUI` 引用 + 8 处 `Destory` → `Destroy`

### v1.3 - AI 行为修复
- 新增 Waiting 状态，支持 StoveCounter 等待烹饪
- 碰撞修复：`Physics.IgnoreCollision` 防止 AI 与玩家碰撞旋转
- 修复 OrderManager 订单生成上限 log 错误

### v1.2 - AI 决策系统
- 根据手上物品智能选目标（状态机初步实现）
- 完整切菜流程 + RotateTowards 转向修复

### v1.1 - AI 玩家系统
- AIPlayer 组件首次引入，单人模式可用

---

## 项目结构

```
Assets/Script/
├── AIPlayer.cs                 # AI 生命周期与三态调度入口
├── AI/
│   ├── AIPlayerTargetSelector.cs    # 目标柜台选择与占用检测
│   ├── AIOrderPlanner.cs             # 订单匹配与原料规划
│   ├── AIPlayerActionController.cs   # 交互、切菜和炉灶等待
│   └── AIPlayerMovement.cs           # 移动、转向与动画状态
├── Player.cs                   # 玩家控制器
├── KitchenObjectHolder.cs      # 物品持有基类
├── KitchenObject.cs            # 物品基类
├── PlateKitchenObject.cs       # 盘子（物品容器）
├── Manager/
│   ├── GameManager.cs          # 全局状态机
│   ├── GameModeSelection.cs    # 菜单模式选择与场景间状态
│   ├── OrderManager.cs         # 订单系统
│   ├── SoundManager.cs         # 音效管理
│   └── MusicManager.cs         # 音乐管理
├── Counter/
│   ├── BaseCounter.cs          # 抽象基类
│   ├── ContainerCounter.cs     # 原料箱
│   ├── CuttingCounter.cs       # 切菜台
│   ├── StoveCounter.cs         # 灶台（状态机：Idle/Frying/Burning）
│   ├── ClearCounter.cs         # 操作台（食材组合逻辑）
│   ├── PlatesCounter.cs        # 盘子生成器
│   ├── DeliveryCounter.cs      # 送餐口
│   └── TrashCounter.cs         # 垃圾桶
├── ScriptObjects/              # 数据配置（ScriptableObject）
└── UI/
    ├── GameMenuUI.cs           # 主菜单、模式选择和显示设置
    ├── MenuButtonVisual.cs     # 菜单按钮悬停与选中动画
    ├── OrderListUI.cs          # 订单列表 UI
    └── RecipeUI.cs             # 订单模板 UI
```

---

## 技术栈

| 技术 | 用途 |
|------|------|
| Unity 2022.3 | 游戏引擎 |
| C# | 全部游戏逻辑 |
| ScriptableObject | 数据驱动架构 |
| Unity New Input System | 双玩家键盘、手柄与改键输入 |
| CharacterController | 真人玩家移动与碰撞控制 |
| NavMeshAgent | AI 路径跟随、位置/朝向驱动与局部避障 |
| SSH / Git | 版本控制 |
| GitHub Actions | CI/CD 持续集成 |
| C# Events | 模块通信 |
