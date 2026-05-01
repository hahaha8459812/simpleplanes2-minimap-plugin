# SimplePlanes 2 Minimap Plugin

[中文](README.md)

This is an in-game minimap and large-map plugin for `SimplePlanes 2`. It uses BepInEx 5 to show realtime terrain, player position, entity markers, grid lines, scale bars, and route planning information in the flight scene. The goal is to provide a stable navigation panel for flying, driving, route planning, and world inspection.

## Preview

![Flight minimap panel](docs/effect-previews/flight-minimap-panel.png)

![Large map and minimap](docs/effect-previews/large-map-and-minimap-overview.png)

![Large map route and entity markers](docs/effect-previews/large-map-route-markers.png)

![World map grid overview](docs/effect-previews/world-map-grid-overview.png)

## Current Features

### Minimap

- Shows a realtime minimap in the flight scene, defaulting to the top-right corner.
- Can collapse into a rounded button. Button and panel positions are persisted.
- Supports dragging, position lock, and resize by dragging the lower corner.
- Supports top-left or top-right position anchoring.
- Supports independent width, height, data panel height, and zoom settings.
- Blocks game mouse clicks while the pointer is over the panel, then restores input after leaving it.

### Terrain Base Map

- Uses an independent hidden camera to render realtime terrain.
- Configurable base-map resolution, refresh interval, buffer multiplier, and edge refresh threshold.
- Can temporarily exclude known entity models while rendering the base map, so carriers, cars, and similar objects do not appear in the terrain image.
- Releases the minimap texture when the minimap is collapsed or hidden to avoid unnecessary overhead.

### Data Panel

- Shows linear speed, ground speed, vertical speed, altitude, and position.
- Supports metric and imperial units.
- Speed can switch between `m/s` and `km/h`, or between `ft/s` and `mph`.
- Vertical speed is signed: positive upward, negative downward.
- Debug mode can show map render count and terrain texture size.

### Entity Markers

- Supports circular markers for regular world entities:
  - Aircraft carriers
  - Static entities
  - Road vehicles
  - Harbor submarine
- Each entity type can be toggled separately.
- Each entity type has a configurable marker color.
- Entity marker refresh rate is configurable.
- Out-of-range minimap markers can either be hidden or clamped to the map edge.

### Large Map

- Opens from the minimap title bar.
- Uses independent terrain texture, zoom, render scale, rotation, and icon refresh settings.
- Mouse wheel zooms. `WASD` pans in the current rotated map direction.
- Can recenter on the player.
- Grid, player marker, entity icons, and base-map model exclusion can be toggled independently.
- Stops entity scanning, keyboard capture, and base-map rendering after it is closed, then releases the texture.
- Window position, size, zoom, rotation, render scale, and center position are persisted.

### Route Planning

- Add route waypoints on the large map.
- Supports undo and clear.
- Provides 16 preset route line colors.
- Shows segment distances and total distance on the large map.
- The minimap displays the route line as well.

### Localization

- Built-in Chinese and English UI switching.
- UI text updates according to the in-game setting.

## Install

This plugin is installed as a BepInEx 5 Mono x64 plugin. Your `SimplePlanes 2` game directory must already have a working BepInEx 5 setup.

Download the latest version from GitHub Releases:

https://github.com/hahaha8459812/simpleplanes2-minimap-plugin/releases

The release package does not include BepInEx. It only provides `SimplePlanes2Minimap.dll` and the plugin folder structure. If BepInEx is not installed yet, install `BepInEx 5 Mono x64` first.

After downloading `SimplePlanes2Minimap-Release.zip`:

1. Close `SimplePlanes 2`.
2. Extract the zip.
3. Place all extracted contents into the game root, the folder containing `SimplePlanes 2.exe`.
4. Start the game and enter the flight scene.
5. The minimap appears in the top-right corner by default. Press `F9` to toggle it.

If you only downloaded `SimplePlanes2Minimap.dll`, or if you want to install manually, place the plugin DLL here:

```text
SimplePlanes 2\
└─ BepInEx\
   └─ plugins\
      └─ SimplePlanes2Minimap\
         └─ SimplePlanes2Minimap.dll
```

Example full path:

```text
E:\Game\steam\steamapps\common\SimplePlanes 2\BepInEx\plugins\SimplePlanes2Minimap\SimplePlanes2Minimap.dll
```

The plugin config file is created automatically after the first launch:

```text
BepInEx\config\com.codex.simpleplanes2.minimap.cfg
```

## Update Notice

When updating the plugin, prefer replacing only the DLL:

```text
BepInEx\plugins\SimplePlanes2Minimap\SimplePlanes2Minimap.dll
```

Do not delete the config file unless you want to reset panel position, size, language, units, entity colors, large-map state, and other personal settings:

```text
BepInEx\config\com.codex.simpleplanes2.minimap.cfg
```

If the game is running, Windows may keep the DLL locked. Exit the game before installing if replacement fails.

## Build

Local build:

```powershell
cd E:\Code\simpleplanes2-minimap-plugin
.\build.ps1
```

Build output:

```text
artifacts\SimplePlanes2Minimap.dll
```

Build and install into the local game:

```powershell
.\build.ps1 -InstallToGame
```

Default game directory:

```text
E:\Game\steam\steamapps\common\SimplePlanes 2
```

Custom game directory:

```powershell
.\build.ps1 -GameDir "D:\SteamLibrary\steamapps\common\SimplePlanes 2" -InstallToGame
```

The build script reads Unity and BepInEx references from the game directory:

```text
SimplePlanes 2_Data\Managed
BepInEx\core
```

That means the game must be installed locally, and the target game directory must already contain BepInEx.

## Runtime Config

Main config file:

```text
BepInEx\config\com.codex.simpleplanes2.minimap.cfg
```

Common sections:

- `General`: enabled state, toggle key, language, and debug mode.
- `Window`: minimap position, size, collapsed state, anchor, and position lock.
- `MapRendering`: minimap base-map resolution, refresh interval, buffer multiplier, and rotation.
- `Units`: metric / imperial units and speed unit mode.
- `EntityMarkers`: marker toggles, refresh rate, edge behavior, and colors.
- `LargeMap`: large-map window, zoom, render scale, rotation, center position, and display options.
- `Route`: route line color.

Avoid editing the config file manually while the game is running. In-game setting changes are saved live; manual edits are safest after exiting the game.

## Technical Direction

The plugin runs on BepInEx 5 and Unity IMGUI. It does not strongly reference `Game.dll`.

Target-state reading is reflection-based and runtime-object based:

```text
Flight scene
  -> current player / flight target
  -> position, speed, heading, altitude
  -> minimap / large map rendering
```

Terrain base maps are rendered with hidden cameras:

```text
Hidden orthographic camera
  -> renders only while the map is visible
  -> writes into an independent RenderTexture
  -> displayed inside the IMGUI panel
```

The minimap and large map use independent base-map textures, so high-resolution large-map rendering does not overwrite the minimap state.

## Known Boundaries

- The plugin is designed for the flight scene. It does not show the minimap in the designer.
- Other-player markers in multiplayer are currently disabled to avoid fragile non-local craft detection.
- Route waypoints are runtime-only and are not persisted to the config file yet.
- Image export is not implemented yet.

## Project Principles

- Prefer stable behavior and low interference. Do not spend map rendering resources while panels are closed.
- Use the minimap for quick flight navigation, and the large map for inspection, route planning, and positioning.
- Keep UI settings adjustable in-game and save them immediately.
- Keep weak dependencies on game internals so game updates can fail softly.
- Do not share runtime state with the localization plugin or the part editor plugin.
