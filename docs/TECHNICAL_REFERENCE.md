# SimplePlanes 2 小地图插件 - 技术参考

## 游戏信息

- 游戏名称：SimplePlanes 2
- 引擎：Unity（Mono 后端）
- 游戏根目录：E:\Game\steam\steamapps\common\SimplePlanes 2
- 游戏代码程序集：SimplePlanes 2\SimplePlanes 2_Data\Managed\Game.dll

## BepInEx 插件开发环境

- BepInEx 5 Mono 版（x64）
- HarmonyX（BepInEx 自带）
- Unity IMGUI（游戏内置，通过 OnGUI() 画 UI）
- 需要引用的 DLL（均从游戏 Managed 目录获取）：
  - BepInEx.dll（BepInEx/core/）
  - 0Harmony.dll（BepInEx/core/）
  - UnityEngine.dll
  - UnityEngine.CoreModule.dll
  - UnityEngine.IMGUIModule.dll
  - Game.dll（SP2 主代码）
  - mscorlib.dll

## SP2 关键类型（已确认存在）

### 设计器入口

- Assets.Scripts.Design.Designer.Instance

说明：该入口只作为设计器状态或视角定位的候选入口。

### 相机相关（已验证可用）

- Assets.Scripts.Design.CameraController
  - _maxDistance（构造函数默认 75，桌面端 x2 = 150）
  - _defaultFarPlane
  - _cameras（Camera[]，需要同步 farClipPlane）
  - EnsureCameraIsInBounds()

### 飞行器/视角定位候选

- Assets.Scripts.Craft.Aircraft（飞行器根对象）
- Assets.Scripts.Design.Designer（设计器模式下的入口）
- UnityEngine.Transform（用于读取飞行器、相机或目标对象位置）

说明：小地图只需要定位“玩家/飞行器/设计器视角”在哪里，不承担载具数据编辑职责。

### 常规世界实体与战斗实体

- Assets.Scripts.Flight.WorldObjects.Vehicles.Sea.AircraftCarrierScript
  - 航母实体。
  - 当前已用于小地图常规实体标记：`AircraftCarrier`。
  - 反射确认属性包括 `IsSinkable`、`RigidBody`、`SinkableShip`。
- Assets.Scripts.Flight.WorldObjects.Vehicles.Sea.AircraftCarrierSyncScript
  - 航母同步相关类型。
  - 当前未直接用于标记；如果后续需要多人/网络同步状态，可从这里继续查。
- Assets.Scripts.Flight.WorldObjects.Vehicles.Sea.AircraftCarrierElevatorScript
  - 航母升降机相关类型。
  - 当前不作为小地图实体标记，避免把航母子结构误标成独立实体。
- Assets.Scripts.Flight.WorldObjects.Vehicles.Land.SimpleGroundVehicleScript
  - 路面车辆基类。
  - 当前已用于小地图常规实体标记：`RoadVehicle`。
  - 当前过滤规则：`IsDestroyed = true` 不显示，`IsHostile = true` 不显示，能读到 `IsOnRoad = false` 时不显示。
  - 反射确认属性包括 `IsDestroyed`、`IsHostile`、`IsOnRoad`、`ForwardVelocity`、`RigidBody`、`NavigationTarget`。
- Assets.Scripts.Flight.WorldObjects.Vehicles.Land.ParkedCarScript
  - 停放车辆类型。
  - 当前已并入小地图 `StaticEntity` 标记，和航母甲板上的静态飞机共用显示开关与颜色。
  - 不并入“道路车辆”，避免把停车场/路边静态车辆和路上行驶车辆混在一起。
- Assets.Scripts.Flight.WorldObjects.Vehicles.Land.VehicleInfoScript
  - 车辆 prefab 信息脚本。
  - 当前不直接标记；可作为后续识别车辆模型、轮子、质量等信息的候选。
- Assets.Scripts.Flight.WorldObjects.Vehicles.Land.FiretruckScript
  - 消防车类型，继承自网络区域实体相关基类。
  - 反射确认字段包含 `_vehicle`，指向 `SimpleGroundVehicleScript`。
  - 当前不作为常规路车单独识别；如果后续需要特殊服务车辆标记，可以从这里扩展。
- Assets.Scripts.Flight.WorldObjects.Vehicles.Land.ApcGroundVehicleScript
  - 继承自 `SimpleGroundVehicleScript`，带有 `Assets.Scripts.Flight.WorldObjects.Combat.ApcTurretScript _turret` 字段。
  - 当前常规路车标记会通过 `IsHostile` 过滤掉这类敌对/战斗车辆。
  - 后续如果要做敌对单位、地面威胁、战斗目标标记，可以从这个类型继续扩展。
- Assets.Scripts.Flight.WorldObjects.Vehicles.Sea.BuoyantVehicleScript
  - 海上浮力载具基类/组件，字段包含 `_body`、`_damageReceiver`、水面高度相关参数。
  - 当前不直接用于标记；潜艇暂未发现专门脚本，当前以 GameObject 名称 `submarine` 做保守兜底。
- Assets.Scripts.Flight.WorldObjects.Vehicles.Sea.NetworkedShipScript
  - 网络船只组件，字段包含 `_sinkableShip`、沉没状态相关字段。
  - 当前未直接标记，避免和航母、驱逐舰等船只类型重复。
- Assets.Scripts.Flight.WorldObjects.Vehicles.Sea.DestroyerScript
  - 驱逐舰类型，反射确认属性包括 `IsSinkable`、`SinkableShip`、`TargetingSystem`、`RigidBody`、`TopSpeed`、`WeaponSystems`。
  - 当前不属于用户这轮指定的四类常规实体，暂不显示。
- Assets.Scripts.Flight.WorldObjects.Vehicles.Air.BlimpScript
  - 飞艇类型，当前未接入标记。
- Assets.Scripts.Flight.WorldObjects.Vehicles.Air.DronePathScript
  - 空中无人机路径相关类型，当前未接入标记。

当前已接入的小地图常规实体类型：

- 航母：`AircraftCarrierScript`
- 静态实体：航母层级下按 GameObject 名称匹配 `aircraft`、`airplane`、`plane`、`jet`、`fighter` 的静态飞机，以及 `ParkedCarScript` 停车场车辆
- 路上的车：`SimpleGroundVehicleScript`，并过滤 destroyed/hostile/off-road
- 海港潜艇：暂未发现专门脚本，按 GameObject 名称 `submarine` 保守匹配

实体标记配置：

- `EntityMarkers.RefreshIntervalSeconds`
  - 控制实体扫描刷新间隔。
  - 默认 `1s`，设置页可按 `0.25s` 步进调整。
- `EntityMarkers.ClampOutOfRangeMarkersToEdge`
  - 默认 `false`。
  - `false`：超出当前地图视野的实体标记不渲染，避免边缘堆积。
  - `true`：超出范围的实体标记夹到地图边缘显示，用于需要方向提示的场景。

### 地形/世界相关（需要探索）

- Assets.Scripts.Flight.StartLocations.StartLocationData
- Assets.Scripts.Environment.Terrain（可能包含地形高度图）
- Assets.Scripts.Design.Designer（编辑器模式下的视角控制）

### 渲染相关

- Camera（Unity 原生，可用于 RenderToTexture）
- RenderTexture（渲染到纹理，用于小地图绘制）
- LayerMask（控制小地图相机看到哪些层）

### 地图底图相关研究

- Assets.Scripts.Flight.Gui.Minimap.MinimapScript
  - `MapTexture`：`UnityEngine.RenderTexture`
  - `PoiTexture`：`UnityEngine.RenderTexture`
  - `Size`：`float`
  - `UpdateType`：`MiniMapUpateType`
    - 枚举值：`RealTime`、`Manual`、`EdgeUpdate`
  - 结论：Game.dll 中存在类型，但实测飞行场景没有 `MinimapScript` 实例，无法作为常规底图来源。
- Assets.Scripts.Flight.Maps.Map
  - `MapName`、`Description`、`AllowSandbox`、`DefaultStartLocation`
  - 结论：更像地图/关卡元数据，不提供底图纹理。
- Assets.Scripts.Flight.Maps.MapBase / DefaultMap / ModMap
  - `MapId`、`Name`、`LoadMap()`
  - `ModMap` 额外包含 `MapInfo`，其中有 `PrefabPath`
  - 结论：负责加载地图 prefab，不直接提供可绘制底图。
- Assets.Scripts.Flight.StartLocations.StartLocationData
  - 包含 `Position`、`Rotation`、`DisplayName`、`AreaName`、`LocationType` 等出生点数据。
  - 结论：适合作为地图校准点、POI 或调试坐标参考，不是底图来源。
- Assets.Scripts.Flight.Proximity.ProximityLoader
  - `Terrains`：`List<UnityEngine.Terrain>`
  - 结论：实测飞行场景可读到动态加载的 Unity Terrain 块。当前已采用自建正交相机渲染真实世界底图。

当前底图实现：

1. `TerrainMapRenderer` 创建隐藏正交相机，从飞行目标上方渲染世界画面到 `RenderTexture`。
2. 渲染底图时会临时关闭已知实体类型层级下的 `Renderer`，渲染结束立即恢复，避免玩家飞机、路车、航母等实体进入底图。
3. 使用缓冲式实时底图：
   - 相机实际渲染范围为当前显示视野的 `1.75x`。
   - `MinimapWindow` 每帧按当前飞行目标和底图捕获中心的偏移裁切 UV，使低频刷新下的底图移动更平滑。
   - 如果飞行目标接近缓冲边缘，`TerrainMapRenderer` 会提前重渲染，不等固定刷新间隔。
4. `MinimapWindow` 将地图纹理绘制为底图，再叠加网格、实体标记、玩家方向和数据栏。
   - `MapRendering.RotationDegrees` 控制小地图独立旋转角，底图相机、网格、实体、玩家标记和路径线共用同一套世界到屏幕转换。
   - 小地图右上角绘制北标，右下角绘制长度标尺。
5. 当前渲染参数：
   - 纹理尺寸：`256 / 512 / 1024`，默认 `512`
   - 最小刷新间隔：默认 `0.25s`，仅在接近缓冲边缘后限制重渲染频率，不做固定周期刷新。
   - 相机高度：目标上方 `4200m`，最低世界高度 `3600m`
   - 显示视野：`120m * Zoom`
   - 实际渲染视野：`120m * Zoom * BufferMultiplier`，默认 `1.75`
   - 接近缓冲边缘提前刷新阈值：`EdgeRefreshRatio`，默认 `0.75`
   - `ExcludeEntities` 默认开启，底图渲染时临时排除已知实体 Renderer。
   - `DebugMode` 开启后，数据面板显示底图刷新计数和当前纹理尺寸。
6. 已移除单张缓存底图路线：固定分辨率缓存无法随面板尺寸和缩放保持清晰度，观感不满足使用要求。
7. 后续如果性能不理想，再考虑低频离线采样或分块瓦片缓存：按地形 bounds 和高度/材质生成简化 2D 图。

## 已知小地图实现思路

### 大地图实现

- `TerrainMapCapture`
  - 负责共享的地形底图捕获：创建隐藏正交相机、按指定中心/范围/纹理尺寸渲染到 `RenderTexture`。
  - 渲染时可临时关闭已知实体类型层级下的 `Renderer`，避免实体模型进入底图。
- `TerrainMapRenderer`
  - 小地图实时缓冲底图渲染器，内部复用 `TerrainMapCapture`。
- `LargeMapWindow`
  - 独立大地图窗口，通过小地图标题栏“大图”按钮打开。
  - WASD 移动大地图中心，鼠标滚轮缩放。
  - `LargeMap.RotationDegrees` 控制大地图独立旋转角。
  - 窗口位置、窗口尺寸、缩放倍率会写入配置并支持配置热重载。
  - 右下角拖曳手柄用于调整窗口尺寸。
  - 底图在 `Repaint` 阶段实时渲染；渲染纹理尺寸等于大地图内容区尺寸乘以 `LargeMap.RenderScale`，并限制在 `128..4096` 像素范围内。
  - 右上角绘制北标，右下角绘制长度标尺。
  - 路径规划由大地图侧栏控制：进入编辑模式后左键点击地图添加路径点，可撤销、清空，并从 16 个预设色切换路径线颜色。
  - 大地图底栏显示路径点分段距离和总距离；小地图显示同一条路径线。
  - 独立 `WorldEntityLocator`，独立实体图标刷新率和显示开关。
  - 暂未实现图片导出。

大地图配置：

- `LargeMap.IconRefreshIntervalSeconds`
- `LargeMap.WindowXRatio`
- `LargeMap.WindowYRatio`
- `LargeMap.WindowWidth`
- `LargeMap.WindowHeight`
- `LargeMap.Zoom`
- `LargeMap.RenderScale`
- `LargeMap.RotationDegrees`
- `LargeMap.ExcludeEntitiesFromBaseMap`
- `LargeMap.ShowGrid`
- `LargeMap.ShowPlayerMarker`
- `LargeMap.ShowIcons`
- `LargeMap.ShowAircraftCarriers`
- `LargeMap.ShowStaticEntities`
- `LargeMap.ShowRoadVehicles`
- `LargeMap.ShowHarborSubmarines`
- `Route.LineColorIndex`

### 方案 A：场景正交相机 + RenderToTexture

- 创建一个正交相机从上往下看。
- 用 RenderTexture 渲染到纹理。
- 在 IMGUI 或 UGUI 上显示这张纹理。
- 优点：可以显示地形、水面、飞行器。
- 难点：需要弄清楚 SP2 的地形渲染层和 LOD 系统，性能开销大。

### 方案 B：IMGUI 绘制简化地图

- 不渲染真实场景，只画简化标记。
- 从飞行器位置、地形数据或预存数据画出路线/标记。
- 优点：性能低，实现简单。
- 难点：没有现成的地形高度图，需要自己生成或预存。

### 方案 C：利用游戏内置的地图功能（如果有）

- SP2 是否有内置地图纹理或小地图系统，需要进一步反编译确认。
- 如果有，直接 Hook 显示。

## 关键技术问题

1. SP2 的地形数据如何获取？
   - 反编译 Game.dll 搜索 Terrain、HeightMap、Map 相关类。
   - 搜索 Assets.Scripts.Environment 命名空间下的类型。

2. 飞行器位置如何获取？
   - 飞行模式下：优先找玩家飞行器根对象或当前相机跟随目标。
   - 编辑器模式下：优先找设计器视角目标或相机跟随目标。

3. 性能预算？
   - 额外相机每帧渲染对 FPS 的影响。
   - IMGUI 的 OnGUI 每帧调用开销。
   - 小地图更新频率是否需要每帧。

4. Unity 层级（Layer）问题？
   - SP2 使用哪些 Layer？
   - 小地图相机应该看到哪些 Layer？
