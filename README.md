# Bus Jam by Furkan Tokkan

Bus Jam is a Unity case study built around three goals:

- recreating a readable Bus Jam style passenger sorting loop
- building a custom in-editor level authoring workflow
- keeping the runtime modular through pooled, event-driven systems

---

## Watch Full Demo

<p align="center">
  <a href="https://youtube.com/shorts/nYoCnj8jdvU">
    <img src="https://img.youtube.com/vi/nYoCnj8jdvU/0.jpg" width="50%" />
  </a>
</p>

Gameplay link: [YouTube](https://youtube.com/shorts/nYoCnj8jdvU)

---

## Project Summary

The project recreates a Bus Jam style puzzle where colored passengers stand on a grid of walkable tiles. The player taps reachable passengers, sends them either to the waiting dock or directly to the active bus, and clears the level by matching every passenger color with buses arriving in a predefined order.

Each level is fully data-driven. Grid dimensions, time limit, placed characters, and bus order live in `LevelData` assets, are grouped through `LevelDatabase`, and are loaded by `LevelService` into runtime tile and character instances. The game starts on the first tap, tracks elapsed time, and resolves win or lose states from the remaining bus queue, dock capacity, and timer.

---

## Tools, Packages, Libraries, and Systems Used

- `DOTween` for bus arrival, departure, seat alignment, and movement polish.
- `UniRx` for gameplay events, timer flow, bus lifecycle, input handling, and UI subscriptions.
- `UniRx.Toolkit` as the base layer behind the custom `ComponentPool<T>` implementation.
- `Odin Inspector` for debug buttons, editor-side utilities, and faster iteration in development.
- `TextMesh Pro` for HUD text, level labels, timer rendering, and result popup text.
- `ScriptableObjects` for `LevelData`, `LevelDatabase`, environment skins, tile data, and placeable object definitions.
- `ComponentPool<T>` as a reusable pooling layer for buses, ground tiles, edge pieces, and spawned characters.
- `ServiceLocator` as a lightweight scene-level dependency registry.
- `Pathfinder` for grid-based BFS path queries and front-row reachability checks.
- `Color Atlas` for runtime recoloring and clickable outline feedback on buses and passengers.

### Why Each One Is There

- `DOTween` keeps bus arrivals, departures, and seating transitions readable without turning the codebase into animation-heavy glue logic.
- `UniRx` keeps bus, movement, level, and UI systems decoupled through message-driven flow.
- `UniRx.Toolkit` provides a stable object pool base so the custom pool implementation stays small and reusable.
- `Odin Inspector` speeds up development with inspector tooling and debug actions such as level stepping and save reset helpers.
- `TextMesh Pro` gives stable mobile-friendly text rendering for the HUD and popup layer.
- `ScriptableObject` content keeps the project editable from the editor and avoids hardcoding level layouts or object catalogs.
- `ComponentPool<T>` reduces instantiate/destroy churn when levels are rebuilt or buses rotate through the lane.
- `ServiceLocator` keeps scene systems easy to resolve without tightly coupling every runtime class together.
- `Pathfinder` is central to the puzzle rules because only passengers that can reach the front row are valid moves.
- `Color Atlas` keeps tinting and outline feedback consistent across all color variants.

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

## Optimization Techniques

- Buses, floor tiles, perimeter corner pieces, and placeable objects are recycled through `ComponentPool<T>` instead of being re-instantiated every time a level is rebuilt or a bus leaves the scene.
- `TileService` keeps grid occupancy in dictionaries keyed by cell, which makes walkability checks, occupant lookup, and move updates cheap and predictable.
- The runtime keeps only three live buses active at once (`spawn`, `waiting`, `collecting`) while the rest of the sequence stays as lightweight data in the level asset.
- Input reacts only on touch begin or mouse down, ignores UI hits first, and only then performs a world raycast, which avoids unnecessary interaction work.
- Passenger reachability uses grid BFS with early exit to the front row and runs only when a click or bus promotion actually needs a path decision.
- Timer UI refreshes on a configurable interval instead of rebuilding the label every frame.
- Win, lose, restart, next level, and bus flow are coordinated through `MessageBroker` events so most systems stay idle until a meaningful gameplay transition happens.
- Dock reservation and occupancy tracking prevent multiple characters from competing for the same spot and reduce correction work during chained moves.

---

## Editor Workflow

<p align="center">
  <a href="https://www.youtube.com/watch?v=Vxmr_q9RvbY">
    <img src="https://img.youtube.com/vi/Vxmr_q9RvbY/0.jpg" width="50%" />
  </a>
</p>

Level editor link: [YouTube](https://www.youtube.com/watch?v=Vxmr_q9RvbY)

<p align="center">
  <img src="README_FILES/Screenshot_5.jpg" width="35%" />
</p>

- Create, delete, and select levels without leaving the window.
- Paint directly on the grid with left click, erase with right click, and drag to draw continuously.
- Reorder buses with arrows, remove them individually, or clear the list entirely.
- Use `Fill Tiles` and `Clear All` for quick board setup.
- The editor palette can read custom display colors from `LevelDatabase.PlaceableObjects`.

---

## In Game View

<p align="center">
  <img src="README_FILES/GamePlay.jpg" width="28%" />
</p>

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
