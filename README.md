# Mole Shot

> Football swipe-shooting meets whack-a-mole — a 3D mobile arcade game built for the ImmersiWorks Games gameplay prototype assignment.

---

## Gameplay

Drag upward to aim and release to launch the ball. Hit moles before they duck back underground. Build a combo streak for a score multiplier. Survive 60 seconds.

- **Normal Mole** — 2-second window, 100 pts
- **Fast Mole** — 0.75-second window, 250 pts
- **Combo multiplier** — kicks in after 3 consecutive hits, grows every threshold crossed
- **Progressive difficulty** — spawn rate accelerates every few seconds until it floors out

---

## Deliverables

| | Link |
|---|---|
| **Playable APK** | [Download](https://drive.google.com/file/d/1W4TJCvRZ5MeJUzWObm9dVn3GEBI8SAY_/view?usp=sharing) |
| **Gameplay Video** | [Watch on YouTube](https://youtube.com/shorts/n6ilA8G0bW8?feature=share) |
| **Design Write-up** | [DESIGN_NOTES.md](DESIGN_NOTES.md) |

---

## Tech Stack

| | |
|---|---|
| Engine | Unity 6 (6000.2.0f1) |
| Render Pipeline | Universal Render Pipeline (URP) |
| Input | New Input System (v1.14.1) |
| Animation | DOTween Pro |
| Platform | Android (portrait) |
| Language | C# |

---

## Architecture Overview

All gameplay code lives under `Assets/_Game/Scripts/` in the `MoleShot.*` namespace, grouped by responsibility:

```
Scripts/
  Config/          GameConfig ScriptableObject — all tunables, zero magic numbers
  Core/            GameManager (state machine), SessionTimer, ScoreManager
  Input/           SwipeInputHandler — raw New Input System → normalised swipe events
  Ball/            BallLauncher (velocity mapping), BallProjectile, BallPool
  Trajectory/      TrajectoryPreview — analytic arc via P(t) = P₀ + V₀t + ½gt²
  Mole/            MoleController (coroutine state machine), FastMoleController,
                   MoleHole, MoleSpawnManager, IMoleHittable interface
  Feedback/        HitFeedbackView, MissFeedbackView
  Audio/           AudioManager — event-driven SFX + BGM
  UI/              HUD, GameOverPanel, AnnouncerView, SplashController,
                   MainMenuController, ScorePopupView
```

### Design Patterns

| Pattern | Where | Why |
|---|---|---|
| **Singleton** | `GameManager` | Single authoritative game state |
| **ScriptableObject Config** | `GameConfig` | All parameters in one Inspector asset, tweakable in Play Mode |
| **Object Pool** | `BallPool` | No GC spikes on mobile from Instantiate/Destroy per shot |
| **State Machine (coroutine)** | `MoleController` | Explicit Hidden → Rising → Visible → Descending lifecycle |
| **Template Method** | `FastMoleController` | 3-line derived class overrides timing + score, lifecycle is shared |
| **Interface** | `IMoleHittable` | Ball has zero knowledge of mole type — Open/Closed principle |
| **Event-driven** | All systems | Static C# events; no direct cross-system references |

---

## Swipe-to-Velocity Mapping

Screen-pixel deltas are normalised by `Screen.height` so the same physical swipe produces the same launch speed on any device resolution:

```
normalised  = screenDelta / Screen.height
worldVel    = ( normalised.x  × Multiplier,        // lateral
                |normalised.y| × VRatio × Mult,    // vertical (always up)
                normalised.y  × Multiplier )        // forward
launchSpeed = Clamp(|worldVel|, minSpeed, maxSpeed)
```

The trajectory arc is computed analytically with `P(t) = P₀ + V₀t + ½gt²` using `Physics.gravity`, so the dotted preview **exactly matches** the Rigidbody's actual flight path.

---

## Key Tunable Parameters

All values live in `Assets/_Game/Config/GameConfig.asset` — no code edits needed to balance the game.

| Parameter | Default | Effect |
|---|---|---|
| `SwipeVelocityMultiplier` | 14 | Swipe sensitivity |
| `VerticalLaunchRatio` | 0.55 | Arc height vs. forward distance |
| `MinLaunchSpeed / MaxLaunchSpeed` | 5 / 22 | Speed clamp |
| `NormalVisibilityDuration` | 2.0 s | Normal mole window |
| `FastVisibilityDuration` | 0.75 s | Fast mole window |
| `InitialSpawnInterval` | 2.5 s | Spawn rate at start |
| `MinimumSpawnInterval` | 0.7 s | Fastest possible spawn rate |
| `SpawnRateAcceleration` | 0.04 | Seconds shaved per real second elapsed |
| `FastMoleChance` | 0.30 | Probability a spawned mole is fast |
| `ComboStartThreshold` | 3 | Hits before multiplier activates |
| `ComboMultiplierStep` | 0.5× | Multiplier gain per threshold crossed |

---

## Building from Source

1. Open in **Unity 6** (6000.2.0f1 or newer)
2. Install packages if prompted: *New Input System*, *DOTween*
3. Open `Assets/Scenes/SampleScene.unity`
4. Switch platform to **Android** (File → Build Settings)
5. Player Settings → Default Orientation: **Portrait**
6. Build & Run

> The `GameConfig.asset` ScriptableObject holds all gameplay parameters — adjust freely in Play Mode without recompiling.

---

## Project Structure

```
Assets/
  _Game/
    Config/          GameConfig.asset
    Materials/       URP materials
    Models/          3D assets (ball, moles, environment)
    Prefabs/         Ball, NormalMole, FastMole, ScorePopup
    Scenes/          SampleScene.unity
    Scripts/         All gameplay code (see above)
    Sounds/          SFX + BGM audio clips
    Textures/        UI and environment textures
    UI/              Menu background and logo assets
```
