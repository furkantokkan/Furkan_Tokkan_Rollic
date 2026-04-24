# Bus Jam by Furkan Tokkan

Bus Jam is a Unity case study built around three goals:

- recreating a readable Bus Jam style passenger sorting loop
- building a custom in-editor level authoring workflow
- keeping the runtime modular through pooled, event-driven systems

---

## Watch Full Demo

<p align="center">
  <a href="https://youtu.be/Vxmr_q9RvbY">
    <img src="https://img.youtube.com/vi/Vxmr_q9RvbY/0.jpg" width="50%" />
  </a>
</p>

Gameplay link: [YouTube](https://youtu.be/Vxmr_q9RvbY)

---

## Project Summary

The project recreates a Bus Jam style puzzle where colored passengers stand on a grid of walkable tiles. The player taps reachable passengers, sends them either to the waiting dock or directly to the active bus, and clears the level by matching every passenger color with buses arriving in a predefined order.

Each level is fully data-driven. Grid dimensions, time limit, placed characters, and bus order live in `LevelData` assets, are grouped through `LevelDatabase`, and are loaded by `LevelService` into runtime tile and character instances. The game starts on the first tap, tracks elapsed time, and resolves win or lose states from the remaining bus queue, dock capacity, and timer.

---

## Tools, Packages, and Systems Used

- `DOTween` for bus arrival, departure, and seating transitions.
- `UniRx` for input, level flow, bus lifecycle, timer, and UI event orchestration.
- `Odin Inspector` for debug actions and editor-side convenience.
- `TextMesh Pro` for HUD, timer, and level labels.
- `ScriptableObjects` for levels, environment skins, tile data, and grid object definitions.
- `ComponentPool<T>` as a custom pooling layer for buses, ground tiles, borders, and spawnable objects.
- `ServiceLocator` as a lightweight scene service registry.
- `Pathfinder` for front-row reachability checks and movement path building.
- `Color Atlas` for bus and passenger tinting plus clickable outlines.

### Why Each One Is There

- `DOTween` keeps movement readable without turning bus transitions and boarding into coroutine-heavy animation code.
- `UniRx` makes the project easy to split into focused systems that react to shared gameplay events.
- `ScriptableObject` content keeps level iteration fast and avoids hardcoding board data.
- `ComponentPool<T>` reduces repeated instantiate/destroy work when rebuilding boards and cycling buses.
- `Pathfinder` is central to the puzzle rules because only passengers that can reach the front row are valid moves.
- `Color Atlas` keeps recoloring and outline feedback consistent across buses and characters.

---

## Gameplay Loop

- The first player tap starts the timer and enables the active level session.
- A passenger can be selected only if it is reachable through the walkable grid to the board's front row.
- If the current collecting bus matches that passenger color and still has seats, the passenger is reserved for boarding.
- Otherwise the passenger is moved to the dock, where it waits for a matching bus.
- When a matching bus arrives, docked passengers of that color are promoted automatically to the bus.
- The level is won when every bus in the configured order has departed filled.
- The level is lost when the dock becomes full or the time limit expires.

---

## Level Creation Pipeline

- Open `Tools > BusJam > Level Editor`.
- Assign `LevelDatabase` and pick or create a `LevelData` asset directly from the editor window.
- Set board width, height, and time limit.
- Paint the grid with `Empty`, `Tile`, and passenger colors.
- Edit the bus sequence manually or use `Auto` to generate the order from painted passenger counts and the three-seat bus capacity.
- Use `Test Level` to assign the selected level to `LevelService` and jump straight into Play Mode.
- When Play Mode ends, the debug level assignment is cleared automatically so normal progression stays intact.

---

## Runtime Architecture

- `LevelService` loads the saved or debug-selected level, spawns the active environment skin, rebuilds the board, and publishes `LevelLoadedEvent`.
- `TileService` converts `LevelData` into a grid map, spawns pooled floor tiles and edge pieces, and creates passenger objects while tracking cell occupancy.
- `MovementService` handles click validation, BFS pathfinding to the front row, dock reservations, bus boarding, and outline refresh for valid moves.
- `BusService` manages the three-stage bus queue (`spawn`, `waiting`, `collecting`), promotes buses through the lane, and publishes completion when the configured order is exhausted.
- `GameManagerService` starts the run on first input, tracks elapsed time, and resolves `WinEvent` or `LoseEvent`.
- UI controllers subscribe to the same event stream for level text, timer updates, and result popups.

---

## Editor Workflow

Level editor link: [YouTube](https://youtu.be/Vxmr_q9RvbY)

<p align="center">
  <img src="README_FILES/Screenshot_5.jpg" width="35%" />
</p>

- Create, delete, and select levels without leaving the window.
- Paint directly on the grid with left click, erase with right click, and drag to draw continuously.
- Reorder buses with arrows, remove them individually, or clear the list entirely.
- Use `Fill Tiles` and `Clear All` for quick board setup.
- The editor palette can read custom display colors from `LevelDatabase.PlaceableObjects`.

---

## Technical Notes

- Bus instances are pooled and release boarded passengers back into the pool on despawn.
- Ground tiles, perimeter pieces, and placeable objects are reused through pooled spawn paths.
- Input first filters out UI hits before doing world raycasts, so gameplay taps and menu interactions stay separate.
- Level progression is stored with `PlayerPrefs`, and the current level index is restored on startup.
- Timer UI refreshes on a short interval and result popups report run duration when the level ends.

---

## Quick Start

1. Open `Assets/BusJam/Game/Scenes/Game.unity`.
2. Open `Tools > BusJam > Level Editor`.
3. Select `Assets/BusJam/Data/Level Database/LevelDatabase.asset`.
4. Create or choose a level, paint the board, and set the bus order.
5. Press `Test Level` in the editor or enter Play Mode from the scene.
6. Iterate on readability, dock pressure, bus order, and time limit balance.
