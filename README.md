# GameJam15 — Unity 6 WebGL 派对多人联机空框架（6~8人 + 自动补人机）

基于 **Unity 6 (`6000.3.10f1`) + Netcode for GameObjects + Unity Relay (WebSocket)** 的零成本 GameJam 网页多人空框架。
网络环境、6~8人槽位、自动补人机、WebGL 模板与 Vercel 部署已全部搭好，后续开发只需把具体小游戏玩法填进去即可。

## 目录结构

```text
Assets/
├── Editor/
│   ├── PartyFrameworkSetup.cs       # 一键生成联机空框架场景 (PartyFramework.unity) 与玩家预制体
│   └── WebGLBuilder.cs              # 一键构建 Dev/Release WebGL 及自动打 itch.io Zip 包
├── Plugins/WebGL/
│   └── WebGLBridge.jslib            # 浏览器原生能力桥接（移动端检测、剪贴板、全屏）
├── Scripts/
│   ├── Core/
│   │   ├── GameManager.cs           # 游戏状态机 (Title/Playing/Paused/GameOver/Victory)
│   │   ├── AudioManager.cs          # BGM/SFX 管理器（含 WebGL iframe 容错）
│   │   └── SceneLoader.cs           # 异步场景切换工具
│   ├── Multiplayer/
│   │   └── PartyNetworkSession.cs   # 单人离线+人机 / Unity Relay (wss) 创建与加入房间
│   ├── Party/
│   │   ├── PartySlotData.cs         # 6~8人槽位同步数据结构（真人/人机统一）
│   │   ├── PartyLobbyManager.cs     # 房间槽位管理、自动补人机、断线接管、角色生成
│   │   ├── IPartyInput.cs           # 统一输入接口（后续扩展玩法的核心入口）
│   │   ├── PartyPlayerController.cs # 真人/人机共用角色控制器（WASD+空格 / AI漫游）
│   │   └── PartyStarterUI.cs        # 开箱即用的联机测试大厅 UI（单人补人机 / 房间码联机）
│   └── Web/
│       └── WebGLBridge.cs           # C# 侧 WebGL 桥接封装
└── WebGLTemplates/
    └── GameJamWeb/                  # 自适应网页模板 + 自动附带 vercel.json (gzip/wasm 响应头)
scripts/
├── serve_webgl.py                   # 本地 WebGL 预览服务器
└── build_and_deploy_vercel.sh       # Unity CLI 一键构建 WebGL + Vercel 发布脚本
```

## 快速跑通空框架（4 步）

### 第 1 步：安装 WebGL 构建模块（首次必做）
可通过 Unity Hub 图形界面（Installs -> `6000.3.10f1` -> Add Modules -> **Web Build Support**），或直接用 Unity Hub CLI 安装：

```bash
"/Applications/Unity Hub.app/Contents/MacOS/Unity Hub" -- --headless install-modules --version 6000.3.10f1 -m webgl
```

### 第 2 步：让 Unity 自动拉取联机包并一键生成空框架场景
1. 打开 Unity 编辑器（会自动下载 `Packages/manifest.json` 中已配好的 `Netcode for GameObjects`、`Relay`、`Authentication`）。
2. 点击顶部菜单：**`GameJam -> Setup Party Framework Scene (一键搭建联机框架场景)`**。
3. 此时会生成 `Assets/Scenes/PartyFramework.unity` 和 `Assets/Prefabs/PartyPlayer.prefab`。
4. 直接点 **Play**，点击界面上的 **「1. 单人快速开局 (1真人 + 自动补满人机)」**，即可立刻看到 8 个角色生成，WASD 移动自己、空格触发动作，其余 7 个 Bot 自动跑动！

### 第 3 步：开通免费的 Unity Relay（实现跨设备房间码联机）
1. 在 Unity 菜单 `Edit -> Project Settings -> Services` 登录并关联你的 Unity Cloud 项目。
2. 在 [cloud.unity.com](https://cloud.unity.com) 对应项目的 **Products** 中免费启用 **Relay**（50 CCU 免费额度）。
3. 启用后，点 **「2. 创建联机房间」** 会生成 6 位房间码，朋友在网页端输入房间码即可直接通过 WebSocket (`wss`) 进房联机。

### 第 4 步：一键打包 WebGL 并部署到 Vercel
- **在 Unity 内打包**：菜单 `GameJam -> Build WebGL (Release - Gzip + 兼容回退)`，然后终端运行：
  ```bash
  npx vercel Builds/WebGL --prod
  ```
- **或者直接用命令行一条龙（需先关闭 Unity 编辑器窗口）**：
  ```bash
  ./scripts/build_and_deploy_vercel.sh --deploy
  ```
- **本地浏览器测试**：
  ```bash
  python3 scripts/serve_webgl.py
  ```

## 后续开发游戏往哪里填？

1. **角色玩法与技能**：扩展或继承 [PartyPlayerController.cs](file:///Users/yibo/Public/GameJam15/Assets/Scripts/Party/PartyPlayerController.cs) 中的 `OnPrimaryActionServer()` 和 `UpdateBotMovement()`（真人和 Bot 自动共享同步逻辑）。
2. **回合/计分/淘汰规则**：在 [PartyLobbyManager.cs](file:///Users/yibo/Public/GameJam15/Assets/Scripts/Party/PartyLobbyManager.cs) 的 `Slots`（含 `Score` 字段）和 `MatchPhase` 基础上挂载你的玩法管理器。
3. **正式 UI 美术**：用 uGUI / UI Toolkit 替换 [PartyStarterUI.cs](file:///Users/yibo/Public/GameJam15/Assets/Scripts/Party/PartyStarterUI.cs)，调用 `PartyNetworkSession.Instance` 和 `PartyLobbyManager.Instance` 暴露的方法即可。
