# Mole Shot – Design Notes

*ImmersiWorks Games – Gameplay Prototype Assignment*

---

## Swipe-to-Velocity Mapping Approach

The mapping is intentionally **resolution-independent**: all screen deltas are
normalised by `Screen.height` before conversion, so the same physical swipe
distance produces the same launch speed on a 720p phone or a 4K tablet.

```
normalised  = screenDelta / Screen.height          // values roughly 0–1
worldVel    = ( normalised.x  × M,                 // lateral (X)
                |normalised.y| × R × M,            // vertical up (Y), always positive
                normalised.y  × M )                // forward (Z)
finalSpeed  = Clamp(|worldVel|, minSpeed, maxSpeed)
finalVel    = worldVel.normalized × finalSpeed
```

Where `M` = `SwipeVelocityMultiplier` and `R` = `VerticalLaunchRatio`.

The vertical component is clamped to always be positive (absolute value), so
the ball always arcs upward regardless of swipe angle — downward swipes are
rejected entirely. The `VerticalLaunchRatio` knob controls how much of the
forward energy becomes height, tunable without touching code.

---

## Key Tunable Parameters (all in `GameConfig.asset`)

| Parameter | Default | Effect |
|---|---|---|
| `SessionDuration` | 60 s | Total session length |
| `SwipeVelocityMultiplier` | 14 | Raw sensitivity — raise for faster ball |
| `MaxLaunchSpeed` / `MinLaunchSpeed` | 22 / 5 | Speed range clamp |
| `VerticalLaunchRatio` | 0.55 | Arc height vs. forward distance |
| `MinSwipePixels` | 30 px | Tap-rejection threshold |
| `TrajectoryPointCount` | 40 | Preview arc smoothness |
| `NormalVisibilityDuration` | 2.0 s | Normal mole window |
| `FastVisibilityDuration` | 0.75 s | Fast mole window |
| `NormalRiseSpeed` / `FastRiseSpeed` | 5 / 9 u/s | Pop-up animation speed |
| `InitialSpawnInterval` | 2.5 s | Spawn rate at session start |
| `MinimumSpawnInterval` | 0.7 s | Fastest possible spawn rate |
| `SpawnRateAcceleration` | 0.04 s/s | How quickly spawn rate ramps |
| `FastMoleChance` | 0.30 | Probability of fast mole per spawn |
| `ComboStartThreshold` | 3 hits | Consecutive hits to start combo |
| `ComboMultiplierStep` | 0.5× | Multiplier increase per threshold crossing |
| `MaxComboMultiplier` | 4× | Combo cap |

---

## Script / Component Structure

```
Scripts/
  Config/
    GameConfig.cs          – ScriptableObject; all tunable params, zero magic numbers
  Core/
    GameState.cs           – enum (Idle / Playing / GameOver)
    GameManager.cs         – Singleton state machine; owns session start/end/restart
    SessionTimer.cs        – Countdown; fires OnTimerTick + OnTimerExpired
    ScoreManager.cs        – Score + streak + combo multiplier logic
  Input/
    SwipeInputHandler.cs   – Touchscreen + Mouse; raw screen-space events only
  Ball/
    BallPool.cs            – Single-instance object pool (prevents GC on mobile)
    BallProjectile.cs      – Rigidbody physics; IMoleHittable detection; miss→pool
    BallLauncher.cs        – Swipe→velocity mapping; triggers TrajectoryPreview
  Trajectory/
    TrajectoryPreview.cs   – Analytic arc via P(t)=P₀+V₀t+½gt²; LineRenderer
  Mole/
    IMoleHittable.cs       – Interface decoupling ball from mole type
    MoleState.cs           – enum (Hidden/Rising/Visible/Descending)
    MoleController.cs      – Base: coroutine lifecycle; Template Method pattern
    FastMoleController.cs  – 3-line derived class: overrides timing + score
    MoleHole.cs            – Owns one mole; routes hit/expire to ScoreManager
    MoleSpawnManager.cs    – Timer + progressive difficulty; 6-hole orchestration
  Feedback/
    HitFeedbackView.cs     – Scale-punch + ScorePopup on StaticOnMoleHit
    MissFeedbackView.cs    – Red flash overlay + camera shake on BallMissed
  UI/
    HUD.cs                 – Score, timer, combo display via static events
    GameOverPanel.cs       – Final score, PlayerPrefs high score, restart
    ScorePopupView.cs      – World-space rising/fading "+100" text
  Audio/
    AudioManager.cs          – Event-driven SFX + BGM; pitch ramps on combo level-up
  UI/
    HUD.cs                   – Score, timer, combo display via static events
    GameOverPanel.cs         – Final score, PlayerPrefs high score, restart
    ScorePopupView.cs        – World-space rising/fading "+100" text
    AnnouncerView.cs         – Full-screen combo / difficulty text slams (DOTween)
    SplashController.cs      – Intro animation (meteor title, flash, studio label)
    MainMenuController.cs    – Tap-to-start gate; activates game section on tap
```

---

## Design Patterns Used

| Pattern | Location | Rationale |
|---|---|---|
| **Singleton** | `GameManager` | Single authoritative state — simple, sufficient for a prototype |
| **ScriptableObject Config** | `GameConfig` | All parameters in one Inspector asset; tweakable at runtime in Play mode |
| **Object Pool** | `BallPool` | Avoids GC spikes from Instantiate/Destroy on every shot |
| **State Machine** (coroutine) | `MoleController` | Explicit, readable lifecycle stages with early-exit on hit |
| **Template Method** | `FastMoleController` | Only 3 property overrides — zero code duplication in lifecycle |
| **Interface** | `IMoleHittable` | Ball never imports MoleController; promotes Open/Closed principle |
| **Event-driven** | All systems | Static C# events replace direct coupling; each system is independently testable |

---

## What I Would Refactor for Production

1. **Dependency Injection over Singleton** — Replace `GameManager.Instance` calls
   with a lightweight service locator or constructor injection to make unit
   testing practical without scene setup.

2. **ScriptableObject Events** — Replace static C# events with
   `ScriptableObject`-based event channels (Ryan Hipple's pattern). Persists
   across scene loads, visible in the Inspector, editable per-build-configuration.

3. **MoleHole → FindFirstObjectByType removal** — The current `FindFirstObjectByType<ScoreManager>`
   in `MoleHole` is a smell. Production code would inject `ScoreManager` via a
   factory or the event bus, eliminating the scene-search cost entirely.

4. **Addressables for Prefabs** — On a live title, mole/ball prefabs would be
   Addressables assets, loaded asynchronously, supporting hot-swapping themed
   content packs without re-builds.

5. **Save System abstraction** — `PlayerPrefs` for high score works for a
   prototype but should be behind an `ISaveService` interface to swap in
   cloud saves, platform-specific stores, or encrypted local storage.

6. **Pooled Moles** — Current design `Instantiate`s moles per spawn. A true
   production build would pool all mole variants, trading memory for GC
   predictability over a long session.

---

## One Design Decision and Why

**Analytic trajectory preview (not physics simulation)**

I computed the arc preview using the kinematic formula
`P(t) = P₀ + V₀·t + ½·g·t²`
rather than running a Physics simulation in a temporary Rigidbody or stepping
through a shadow physics scene.

**Why**: The analytic approach is exact (modulo drag ≈ 0.05), runs in O(N)
with no physics overhead, allocates nothing at runtime (position array
pre-allocated in `Awake`), and — crucially — **the preview exactly matches
the ball's actual flight path** because Unity's Rigidbody with `useGravity =
true` uses the same kinematic equations internally. The player sees what they
get, which is the core goal of a trajectory guide.

A physics-simulation approach would be more flexible if drag varied wildly or
custom force fields were added, but those aren't requirements here, and the
simpler solution is clearly the right call for a prototype.
