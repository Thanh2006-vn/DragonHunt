# Dragon Hunt

Dragon Hunt is a small 2D top-down action game made in Unity as a game development learning project. Choose a Knight, Paladin, or Archer, travel through a forest tutorial, and fight an Ancient Dragon on a mountain summit. The game also has a direct boss mode with Easy, Normal, and Hard difficulty settings.

Play the WebGL edition on [itch.io](https://learnerdev2310.itch.io/dragon-hunt). A Windows 64-bit build is also available locally.

## Play

From the main menu, select a character with the arrow buttons. **HUNT** starts the dragon encounter; **TUTORIALS** starts in the forest and leads to the boss. **OPTIONS** contains audio and display settings.

| Control | Action |
| --- | --- |
| WASD or arrow keys | Move |
| Mouse | Aim |
| Left click | Attack |
| Space | Dash (Knight and Archer) |
| Hold Space | Block (Paladin) |
| Esc | Pause |

The **QUIT** button closes the Windows build. Browsers do not allow a WebGL game to close its own tab; close the browser tab to leave the web version.

## Build from source

- Unity Editor: **6000.6.11f1** (Unity 6.6)
- Render pipeline: Universal 2D (URP)
- Input: New Input System
- Scenes in order: `Assets/Scenes/MainMenu.unity`, `Forest.unity`, `DragonFight.unity`

Open the `KnightsJn` folder in Unity Hub. In **File > Build Profiles**, select a Windows or Web profile, check that the three scenes above are enabled, and build to a folder outside `Assets`.

For Windows, keep the generated `.exe`, matching `_Data` folder, `UnityPlayer.dll`, and the other files in the build directory together. For WebGL, upload a ZIP with `index.html` at its root. ZIP paths must use `/` separators so the game can load on itch.io.

Unity regenerates `Library`, `Temp`, and `Logs` after they are deleted. The first project open after cache cleanup may take longer while assets are imported again.

## Project layout

- `Assets/Scenes` — menu, forest, and dragon fight scenes
- `Assets/Scripts` — gameplay, enemy AI, UI, and shared systems
- `Assets/Art` — game art and asset credits
- `Assets/Editor` — editor import utility
- `Packages` and `ProjectSettings` — Unity package and project configuration

## Art credits and source distribution

The project uses sprites from **Pixel Knights** by Anemon Creative, **Free Pixel Art Dragons** by Magicae! Games, and **Tiny Tileset** packs. See [`Assets/Art/ASSET_CREDITS.md`](Assets/Art/ASSET_CREDITS.md) for links and license notes. The public source repository excludes third-party sprite packs, extracted runtime frames, and related animation assets because their licenses restrict redistribution of raw assets. A source checkout therefore needs those assets restored and scene references checked before it can reproduce the released game.

## Status

The WebGL and Windows builds were playtested on December 2, 2026. The game is a compact learning project; feedback on gameplay, controls, and overall feel is welcome.
