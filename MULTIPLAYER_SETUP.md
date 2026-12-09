# KitchenChaos 局域网联机指南

## 运行

- Windows：从 [GitHub Releases](https://github.com/xiaoxiaoguai0110/KitchenChaosProject/releases) 下载联机预览包。完整解压后打开 `KitchenChaosLobby.exe`。
- Unity：使用 Unity **2022.3.62f1c1** 打开仓库根目录，等待包解析后，从 `Assets/Scenes/0-GameMenu.unity` 进入 Play Mode。大厅和厨房已配置好，不需要重新运行旧版 Stage 1 的配置工具。双开测试可用两个 Windows 游戏进程，或 Unity Editor 加一个构建。

## 创建和加入房间

1. 房主选择「在线联机 → 创建房间」。在同一台电脑双开时选「本机双开」；两台电脑连同一个局域网时选「局域网」。
2. 房主复制房间码；加入者在「在线联机 → 加入房间」中粘贴。双方使用同一个游戏版本。
3. 房主在 `1 / 2` 时等待，双方加载完厨房后自动开始倒计时。每端控制自己的厨师。

房间码用于直连，不是公网中继。若无法加入，先确认双方使用同一版本、模式选择正确；用两台电脑时还要确认它们在同一局域网。

## 实现要点

- `LanRoomSession` 管理建房、加入和场景同步；房主等双方加载完成后才生成两名厨师并放行倒计时。
- `ContainerCounter` 把联机取料请求发给 `KitchenGameMultiplayer`。房主根据发送者识别玩家，从柜台配置读取食材并检查空手，直接生成到玩家手上。
- `KitchenObjectHolder` 记录各端的持有者，`FollowTransform` 让食材跟随厨师手部或柜台挂点。单机仍使用本地交互路径。

## 验证范围

本机双开已验证房间码入场、等待开局、双方同步看到客人取料和放取。跨电脑联机和完整的切菜、烹饪、餐盘、订单及结算流程尚未验收，不支持跨公网联机。
