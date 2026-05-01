# SimplePlanes 2 Minimap Plugin

[English](README.en.md)

这是一个 `SimplePlanes 2` 游戏内小地图 / 大地图插件。它通过 BepInEx 5 在飞行场景内显示实时地形底图、玩家位置、实体标记、网格、比例尺和路径规划信息，目标是给飞行、开车、找路和观察地图时提供一个稳定可用的导航面板。

## 效果预览

![飞行小地图面板](docs/effect-previews/flight-minimap-panel.png)

![大地图与小地图](docs/effect-previews/large-map-and-minimap-overview.png)

![大地图路径与实体标记](docs/effect-previews/large-map-route-markers.png)

![世界地图网格概览](docs/effect-previews/world-map-grid-overview.png)

## 当前功能

### 小地图

- 飞行场景内显示实时小地图，默认在右上角。
- 支持折叠成圆角按钮，按钮和面板位置会保存。
- 支持拖拽移动、锁定位置、拖拽左下 / 右下角调整大小。
- 支持左上角 / 右上角作为位置原点。
- 支持独立设置地图宽度、高度、数据板高度和缩放。
- 鼠标悬浮在面板上时会拦截游戏点击，离开后恢复。

### 地形底图

- 使用独立隐藏相机实时渲染地形底图。
- 可设置底图分辨率、刷新间隔、缓冲倍率和边缘刷新阈值。
- 可在底图渲染时临时排除已知实体模型，减少航母、车辆等物体进入底图。
- 小地图折叠或插件不显示时会释放底图纹理，避免无意义性能消耗。

### 数据面板

- 显示线速度、地速、垂直速度、海拔和坐标。
- 支持公制 / 英制单位。
- 速度可在 `m/s` 与 `km/h` 或 `ft/s` 与 `mph` 之间切换。
- 垂直速度使用上正下负的符号显示。
- 调试模式下可显示地图刷新计数和底图纹理大小。

### 实体标记

- 支持常规实体圆形标记：
  - 航母
  - 静态实体
  - 道路车辆
  - 海港潜艇
- 支持分别开关不同类型标记。
- 支持分别设置不同类型标记颜色。
- 支持设置实体标记刷新率。
- 可选择超出小地图范围的实体隐藏或夹到边缘显示。

### 大地图

- 从小地图标题栏打开实时大地图。
- 大地图拥有独立底图、缩放、渲染倍率、旋转和实体图标刷新率。
- 鼠标滚轮缩放，`WASD` 按当前地图旋转方向平移视野。
- 可回到玩家位置。
- 可独立开关网格、玩家标记、实体图标和底图排除模型。
- 关闭大地图后会停止实体扫描、键盘捕获和底图渲染，并释放纹理。
- 大地图窗口位置、大小、缩放、旋转、渲染倍率和中心位置会保存。

### 路径规划

- 大地图支持编辑路径点。
- 支持撤销、清空路径点。
- 支持 16 种预设路径线颜色。
- 大地图显示各段路径距离和总距离。
- 小地图会同步显示路径线。

### 本地化

- 面板内置中文 / 英文切换。
- UI 文本会跟随设置即时切换。

## 安装

当前插件按 BepInEx 5 Mono x64 插件方式安装。你需要先让 `SimplePlanes 2` 游戏目录具备可用的 BepInEx 5 环境。

普通测试者请在 GitHub Releases 下载最新版：

https://github.com/hahaha8459812/simpleplanes2-minimap-plugin/releases

发布包不包含 BepInEx。本插件只提供 `SimplePlanes2Minimap.dll` 和安装目录结构；如果你还没有安装 BepInEx，请先安装 `BepInEx 5 Mono x64`。

下载 `SimplePlanes2Minimap-Release.zip` 后：

1. 关闭 `SimplePlanes 2`。
2. 解压压缩包。
3. 把压缩包里的内容放入 `SimplePlanes 2` 游戏根目录，也就是 `SimplePlanes 2.exe` 所在目录。
4. 启动游戏并进入飞行场景。
5. 小地图默认显示在右上角，可按 `F9` 开关。

如果你只下载了 `SimplePlanes2Minimap.dll`，或者你想手动安装，只需要把插件 DLL 放到：

```text
SimplePlanes 2\
└─ BepInEx\
   └─ plugins\
      └─ SimplePlanes2Minimap\
         └─ SimplePlanes2Minimap.dll
```

完整路径示例：

```text
E:\Game\steam\steamapps\common\SimplePlanes 2\BepInEx\plugins\SimplePlanes2Minimap\SimplePlanes2Minimap.dll
```

插件配置文件会在首次启动后自动生成：

```text
BepInEx\config\com.codex.simpleplanes2.minimap.cfg
```

## 更新提示

更新插件时建议只覆盖 DLL：

```text
BepInEx\plugins\SimplePlanes2Minimap\SimplePlanes2Minimap.dll
```

不要删除配置文件，否则面板位置、大小、语言、单位、实体颜色、大地图状态等个人设置会重置：

```text
BepInEx\config\com.codex.simpleplanes2.minimap.cfg
```

如果游戏正在运行，DLL 可能会被占用，覆盖失败时请先退出游戏再安装。

## 构建

本地构建：

```powershell
cd E:\Code\simpleplanes2-minimap-plugin
.\build.ps1
```

构建产物：

```text
artifacts\SimplePlanes2Minimap.dll
```

直接构建并安装到本机游戏：

```powershell
.\build.ps1 -InstallToGame
```

默认游戏目录：

```text
E:\Game\steam\steamapps\common\SimplePlanes 2
```

如果游戏不在默认路径：

```powershell
.\build.ps1 -GameDir "D:\SteamLibrary\steamapps\common\SimplePlanes 2" -InstallToGame
```

构建脚本会从游戏目录读取 Unity 与 BepInEx 引用：

```text
SimplePlanes 2_Data\Managed
BepInEx\core
```

因此本机必须已经安装游戏，并且目标游戏目录里已经有 BepInEx。

## 运行时配置

主要配置项位于：

```text
BepInEx\config\com.codex.simpleplanes2.minimap.cfg
```

常用分组：

- `General`：启用状态、开关键、语言、调试模式。
- `Window`：小地图位置、大小、折叠状态、原点、锁定位置。
- `MapRendering`：小地图底图分辨率、刷新间隔、缓冲倍率、旋转。
- `Units`：公制 / 英制与速度单位。
- `EntityMarkers`：实体标记开关、刷新率、边缘显示和颜色。
- `LargeMap`：大地图窗口、缩放、渲染倍率、旋转、中心位置和显示选项。
- `Route`：路径线颜色。

不建议手动编辑配置时保持游戏运行。游戏内修改会热保存配置，手动改文件时最好先退出游戏。

## 技术路线

插件运行在 BepInEx 5 + Unity IMGUI 环境中，不强引用 `Game.dll`。

目标读取链路主要通过反射和 Unity 运行时对象完成：

```text
飞行场景
  -> 当前玩家 / 飞行目标
  -> 位置、速度、朝向、海拔
  -> 小地图 / 大地图渲染
```

地形底图使用隐藏相机渲染：

```text
隐藏正交相机
  -> 只在地图可见时渲染
  -> 渲染到独立 RenderTexture
  -> IMGUI 面板显示底图
```

大地图和小地图使用独立底图纹理，避免大地图高分辨率渲染影响小地图状态。

## 已知边界

- 插件主要面向飞行场景，不在设计器里显示小地图。
- 多人模式下其他玩家标记暂未启用，避免误判非本地载具导致兼容性问题。
- 路径点目前是运行时状态，暂不持久化到配置文件。
- 截图导出功能暂未实现。

## 项目原则

- 优先稳定和低打扰，不在面板关闭时消耗地图渲染资源。
- 小地图用于飞行中快速导航，大地图用于观察、规划和定位。
- UI 设置尽量游戏内可调，并即时保存。
- 对游戏内部类型保持弱依赖，游戏更新时尽量软失败。
- 不和汉化插件、零件编辑器插件共享运行状态。
