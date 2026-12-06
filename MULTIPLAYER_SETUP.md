# KitchenChaosProject NGO 联机接入指南（Stage 1）

当前分支：`feature/multiplayer`  
目标：在不破坏原有单机 / AI 协作 / 本地双人模式的前提下，接入 **Unity Netcode for GameObjects (NGO 1.11.0)**，跑通双人同屏移动、动画同步与食材网络生成基础框架。

---

## 一、已完成的代码改动

1. **依赖接入**：在 `Packages/manifest.json` 添加 `com.unity.netcode.gameobjects: 1.11.0`。
2. **网络基础模块（`Assets/Script/Multiplayer/`）**：
   - `ClientNetworkTransform.cs`：客户端权威位移同步。
   - `FollowTransform.cs`：联机食材贴合挂点，避免跨客户端改 `NetworkObject` 父节点。
   - `KitchenGameMultiplayer.cs`：Host/Client 启动管理与食材网络生成/转移/销毁 RPC。
   - `NetworkTestUI.cs`：开发调试用 Host / Client / 断开面板。
   - `Assets/Script/ScriptObjects/KitchenObjectListSO.cs`：食材配置索引表（用于 RPC 传递下标）。
3. **现有系统双模式兼容**：
   - `Player.cs`：支持 `IsOwner` 权限隔离、联机独立出生偏移、以及通过 `NetworkVariable` 同步行走动画与步速。
   - `KitchenObject.cs` & `KitchenObjectHolder.cs`：继承 `NetworkBehaviour`，联机时自动路由到 `KitchenGameMultiplayer` 的 RPC 路径，单机保持原行为。
   - `AIPlayer.cs`：联机时仅在房主（Server）端运行决策与寻路。
   - `Loader.cs`：新增 `LoadNetwork()` 网络切场景，并在返回主菜单时自动 `Shutdown()`。
   - `GameModeSelection.cs` & `GameManager.cs`：新增 `GameMode.OnlineMultiplayer`。

---

## 二、在 Unity 中的 3 步验收操作

1. **打开工程并等待包解析**
   - 使用 **Unity 2022.3.62f1c1** 打开 `C:\Users\85776\.gemini\antigravity\scratch\KitchenChaosProject`。
   - 等待 Unity Package Manager 自动下载 `com.unity.netcode.gameobjects` 并完成脚本编译。
2. **一键配置场景与预制体**
   - 打开场景：`Assets/Scenes/2-GameScene.unity`。
   - 点击顶部菜单：**Tools → KitchenChaos → Multiplayer → 一键配置当前场景与预制体（Stage 1）**。
   - 按 `Ctrl + S` 保存场景。
3. **本机双开联机测试**
   - 方式 A：打一个 Windows 窗口化包（`Ctrl + Shift + B`），运行 `.exe` 点左上角 **启动 Host**，再在 Unity Editor 点 Play 后点 **加入 Client**。
   - 方式 B：安装 **ParrelSync** 插件双开 Editor，一边点 **启动 Host**，一边点 **加入 Client**。
   - 验证点：两个窗口均可看到两名角色，各自用 WASD 控制自己角色移动，远端角色位置与行走动画实时同步。

---

## 三、下一阶段（Stage 2）规划

在 Stage 1 双人移动同步跑通后，可继续推进：
1. **柜台交互全同步**：将 `CuttingCounter`、`StoveCounter`、`PlateKitchenObject`、`DeliveryCounter` 的状态与进度通过 `ServerRpc / ClientRpc / NetworkVariable` 同步。
2. **订单与倒计时同步**：将 `OrderManager`、`GameManager` 改为 `NetworkBehaviour`，由房主同步订单生成、分数和倒计时。
3. **大厅与公网联机**：接入 `Unity Relay + Lobby` 实现房间码跨公网联机，并在 `0-GameMenu` 主菜单新增“在线联机”入口。
