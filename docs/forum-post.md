# SimplePlanes 2 Minimap Plugin

Hey everyone,

I made a minimap / large map plugin for SimplePlanes 2. It adds an in-game navigation panel in the flight scene, with realtime terrain rendering, grid lines, entity markers, player position, speed / altitude data, and a larger map view for route planning.

It also supports both Chinese and English UI.

Source code and build instructions:

https://github.com/hahaha8459812/simpleplanes2-minimap-plugin

In-game screenshots:

https://raw.githubusercontent.com/hahaha8459812/simpleplanes2-minimap-plugin/main/docs/effect-previews/flight-minimap-panel.png

https://raw.githubusercontent.com/hahaha8459812/simpleplanes2-minimap-plugin/main/docs/effect-previews/large-map-and-minimap-overview.png

https://raw.githubusercontent.com/hahaha8459812/simpleplanes2-minimap-plugin/main/docs/effect-previews/large-map-route-markers.png

https://raw.githubusercontent.com/hahaha8459812/simpleplanes2-minimap-plugin/main/docs/effect-previews/world-map-grid-overview.png

## Main Features

- Realtime minimap in the flight scene.
- A larger map window with independent zoom, rotation, render scale, and camera center.
- Grid lines, north marker, and scale bar.
- Player marker, route line, and route planning on the large map.
- Entity markers for aircraft carriers, static entities, road vehicles, and the harbor submarine.
- Configurable entity marker colors and refresh rates.
- Speed, ground speed, vertical speed, altitude, and position readout.
- Metric / imperial unit support.
- Chinese / English UI.
- The minimap panel can be moved, resized, locked, collapsed, and saved.

## Installation / Usage

This plugin uses BepInEx 5 Mono x64.

At the moment, the repository provides the plugin source code and build script. If you already have a working BepInEx 5 setup for SimplePlanes 2, install it like this:

1. Close SimplePlanes 2.
2. Make sure BepInEx 5 Mono x64 is installed in your SimplePlanes 2 game folder.
3. Create this folder if it does not already exist:

   BepInEx\plugins\SimplePlanes2Minimap

4. Copy SimplePlanes2Minimap.dll into that folder:

   BepInEx\plugins\SimplePlanes2Minimap\SimplePlanes2Minimap.dll

5. Start the game and enter the flight scene.
6. The minimap should appear in the top-right corner by default.
7. Press F9 to toggle the minimap.

The config file is generated here after the first launch:

BepInEx\config\com.codex.simpleplanes2.minimap.cfg

If you update the plugin later, I recommend replacing only the DLL and keeping the config file, otherwise your panel position, size, language, unit settings, colors, and large-map state may be reset.

## A Few Notes

- It only shows the minimap in the flight scene, not in the Designer.
- The large map can be opened from the minimap title bar.
- The large map uses WASD to pan and the mouse wheel to zoom.
- Route points are currently runtime-only and are not saved permanently yet.
- Other-player markers in multiplayer are currently disabled because reliable detection still needs more research.
- This plugin does not modify multiplayer gameplay.
- This is not an external memory editor. It is a managed BepInEx plugin running inside the game.

## Bug Reports & Feature Requests

If you run into bugs or have feature ideas, feel free to open an issue on GitHub:

https://github.com/hahaha8459812/simpleplanes2-minimap-plugin/issues

Please include screenshots, the game situation, and what settings you changed if the issue is related to map position, scaling, rotation, or entity markers.

## Technical Note

SP2 does not currently have an official modding API that I know of, so this plugin uses BepInEx, a common Unity / Mono plugin loader.

The plugin reads the current flight target and renders map panels with Unity IMGUI. The terrain image is rendered by a hidden orthographic camera into a RenderTexture, then drawn inside the minimap / large-map window.

The minimap and large map use separate terrain textures, so using a high-resolution large map should not overwrite the smaller minimap texture.

When the minimap is hidden or collapsed, and when the large map is closed, the plugin stops the related map rendering work and releases the map texture to avoid unnecessary overhead.

The source code is public, so anyone with security concerns can review it or build it from source.
