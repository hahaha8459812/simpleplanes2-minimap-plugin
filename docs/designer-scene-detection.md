# 场景检测方案

## 目标

小地图只应该在飞行场景显示，在设计器、菜单和加载界面隐藏。

当前方案由 `GameSceneDetector` 负责判断 `Unknown`、`Designer`、`Flight` 三种状态，不承担 UI 绘制和玩家数据读取。

## 检测顺序

### 1. SceneManager

优先读取：

- `Assets.Scripts.Scenes.SceneManager.Instance.InFlightScene`
- `Assets.Scripts.Scenes.SceneManager.Instance.InDesigner`
- `Assets.Scripts.Scenes.SceneManager.Instance.InDesignerScene`

如果明确处于飞行场景，返回 `Flight`；如果明确处于设计器，返回 `Designer`。

### 2. 设计器 UI 对象

兜底查找：

- `Assets.Scripts.Design.UI.DesignerUIScript`
- `Assets.Scripts.Design.UI.Input.DesignerScreenInputScript`

只要找到激活对象，就认为当前在设计器。这个信号直接观察真实 UI 是否已经出现，适合避免小地图在设计器里误显示。

### 3. GameState

读取：

- `Assets.Scripts.GameState.Instance.IsInDesigner`
- `Assets.Scripts.GameState.Instance.IsInLevel`

如果前两个信号都不明确，再用 `GameState` 作为兼容兜底。

## 性能策略

`FindObjectsOfType(type)` 不应该每帧无脑扫，所以当前方案把 UI 对象扫描限制为每 0.5 秒一次。

类型解析失败时，每 2 秒重试一次，避免游戏加载过程中类型还没准备好导致永远失败。

## 插件接入示例

```csharp
private GameSceneDetector _sceneDetector;

private void Awake()
{
    _sceneDetector = new GameSceneDetector();
}

private void Update()
{
    _sceneDetector.Update();

    if (_sceneDetector.CurrentSceneMode != SceneMode.Flight)
    {
        // 这里隐藏小地图、清理鼠标拦截状态。
        return;
    }

    // 这里读取飞行目标数据并更新小地图 UI。
}
```

## 注意事项

- 不要强引用 SP2 的内部类型，保持反射查找，避免游戏更新后插件加载期直接崩溃。
- 如果玩家遇到小地图不显示，优先检查日志和反编译结果里这些类型名、属性名是否仍然存在。
