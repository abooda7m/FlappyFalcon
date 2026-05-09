# Flappy Falcon

A 2D Unity game inspired by Flappy Bird, built for **CS 458: Game Application Development** at Imam Mohammad Ibn Saud Islamic University, College of Computer and Information Sciences.

The player controls a falcon that must fly through gaps between palm-tree obstacles without colliding with them.

## Author

**Abdulrahman Alkholaifi**

## Assignment

Unity Lab Assignment 1 (Phase 1 & 2) — The Flappy Bird

## Features

The game implements every requirement listed in the assignment brief:

- Custom theme: a falcon character flying through a desert-style scene with palm-tree obstacles instead of pipes.
- Start menu shown at launch with the game title, an image of the character, and two buttons: **Select Level** and **Play**.
- Two difficulty levels:
  - **Easy** — slower obstacle speed and a wider gap, suitable for casual play.
  - **Hard** — faster obstacle speed and a narrower gap, more challenging.
- The Play button starts the game using the currently selected level.
- A collision sound is played when the falcon hits an obstacle.
- Game Over panel with a Restart button to reload the scene.

## Difficulty Settings

| Level | Obstacle Speed | Gap Size | Spawn Interval |
|-------|----------------|----------|----------------|
| Easy  | 2.2            | 4.5      | 2.8 s          |
| Hard  | 4.5            | 2.6      | 1.5 s          |

## Controls

| Action | Input                                       |
|--------|---------------------------------------------|
| Flap   | Spacebar / Left Mouse Button / Touch screen |

## Project Structure

```
FlappyFalcon/
├── Assets/
│   ├── Audio/         Collision sound effect
│   ├── Prefabs/       Obstacle prefab (palm tree)
│   ├── Scenes/        Scene files
│   ├── Scripts/
│   │   ├── Editor/    AutoGameBuilder editor tool
│   │   └── Gameplay/  GameManager, FishController, ObstacleSpawner
│   ├── Sprites/       Falcon, background, ground, UI sprites
│   └── FlappyFalcon.unity   Main playable scene
├── Packages/
├── ProjectSettings/
└── Project Phase 1-2.pdf    Assignment brief
```

## Scripts Overview

- **GameManager.cs** — Singleton controller. Manages start menu, HUD, game-over panel, difficulty settings, and scene transitions. Exposes `SetEasy`, `SetHard`, `StartGame`, and `RestartGame` to the UI buttons.
- **FishController.cs** — Handles player input, applies the upward jump impulse, tilts the falcon based on velocity, and plays the collision sound on impact.
- **ObstacleSpawner.cs** — Spawns top and bottom obstacle pairs at a configurable vertical gap and moves them across the screen at the level-defined speed.
- **AutoGameBuilder.cs** *(Editor only)* — Helper tool that procedurally builds the entire scene (camera, canvas, fish, spawner, UI buttons) in one click via `Tools > Build Flappy Game`.

## How to Run

1. Open the project in **Unity 6000.4.4f1** (or a compatible Unity 6 version).
2. Open the scene `Assets/FlappyFalcon.unity`.
3. Press **Play** in the Unity Editor.
4. From the Start Menu, choose **Easy** or **Hard**, then press **PLAY**.

## Build Settings

The active build scene is `Assets/FlappyFalcon.unity`. To build a standalone executable:

1. Go to **File > Build Settings**.
2. Confirm `Assets/FlappyFalcon.unity` is the only enabled scene.
3. Choose your target platform and click **Build**.

## Credits

- Game design and implementation: Abdulrahman Alkholaifi
- Collision sound: `universfield-ground-impact-352053.mp3`
- Course: CS 458 — Game Application Development, Imam University CCIS
