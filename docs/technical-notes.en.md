# ROGue Survivor — Technical notes

[简体中文](technical-notes.zh-CN.md) · **English** · [日本語](technical-notes.ja.md) · [Overview](../README.md)

<a id="source-map"></a>

## Modules and serialized connections

Code directory: [Assets/ROGue Survivor/Codes](../Assets/ROGue%20Survivor/Codes).

| Scripts | Responsibility |
| :--- | :--- |
| GameManager, Player, EnemyLogic | Run state, movement/damage, pursuit/hits/death. |
| ObjectManager, Spawner, Reposition | Three prefab pools, spawn stages, terrain/enemy relocation. |
| Weapon, Bullet, Scanner | Orbit/mouse fire, penetration/recycling, nearest-target scanning. |
| ItemData, Item, LevelUp, Gear | Five configurations, creation/upgrades, sampling, modifiers. |
| Hand, HUD, CameraFollow | Held-item visuals, five HUD values, player screen-position following. |
| Pause, Result, AudioManager | Time pause, result titles, BGM/SFX. |

All 19 scripts were checked against scene/prefab/assets. Weapon/Gear are added dynamically by Item, so no serialized reference does not mean unintegrated code. Four enemy death animations call `Dead`, ultimately deactivating objects for reuse.

[Scene](../Assets/Scenes/SampleScene.unity), [three prefabs](../Assets/ROGue%20Survivor/Prefabs), [five items](../Assets/ROGue%20Survivor/Data), [input](../Assets/ROGue%20Survivor/Player.inputactions).

<a id="combat"></a>

## Movement, pursuit, and projectiles

Player FixedUpdate uses inputVec×speed×fixedDeltaTime with MovePosition; serialized starting speed is 4. EnemyLogic directly follows the normalized player direction without obstacle planning, then clears velocity. Knockback applies an outward impulse of 3, not an elastic-collision solver:

```math
p_{t+1}=p_t+v\,\frac{p_{player}-p_t}{\lVert p_{player}-p_t\rVert}\Delta t
```

The melee weapon defaults to 150°/s; Batch places objects at radius 1.8 using `360f/count` angles. The pistol defaults to one shot per 0.5 s while left is held. Camera.ScreenToWorldPoint determines direction; runtime projection still needs review. There is no hitscan or automatic aim.

Enemy triggers decrement bullet perforation and deactivate at -1: initial 0 permits one hit, and initial -1 orbiting objects do not exhaust. Area exit also deactivates. Enemy death disables collision/physics, awards kills/experience and returns through animation events. Player contact damage now requires the Enemy tag, confirmed on the scene enemy prefab.

<a id="pool-map"></a>

## Pooling and terrain reuse

ObjectManager.Awake allocates empty Lists only. Get linearly searches inactive entries, otherwise instantiates and appends. Worst-case search is O(n), capacity is unbounded, and no zero-allocation guarantee exists. Scanner's per-physics-frame CircleCastAll, card arrays, new Weapon/Gear, and coroutines also need profiling.

The four 28 × 20 Ground tiles wrap at intervals of 56 and 40. `Reposition.LateUpdate` follows the camera after Cinemachine updates, including while it settles at the end of a run. With two tiles per axis, the minimum margin to the outer edge is 14 units horizontally and 10 vertically. `GameManager` raises the integer pixel zoom only when needed for coverage, with one source pixel of padding per edge. At 3840 × 1080 the zoom changes from 6 to 8. The 1920 × 1080 and 3440 × 1440 settings are unchanged. Enemy relocation still uses the Area exit event. At victory the cleanup trigger moves to the player before activation.

An active enemy leaving the area is translated relative to itself:

```math
p'_{enemy}=p_{enemy}+30\,v_{input}+\epsilon,\qquad \epsilon_x,\epsilon_y\sim U(-5,5)
```

This function does not renormalize input or sample a cone around the player; zero input leaves only random displacement.

<a id="progression"></a>

## Progression, stages, and pause

| Scene stage | Spawn interval s | Health | Speed |
| :--- | ---: | ---: | ---: |
| 0–60 s | 0.8 | 10 | 2 |
| 60–120 s | 0.6 | 15 | 2.8 |
| 120–180 s | 0.4 | 25 | 3.3 |
| After 180 s | 0.3 | 37 | 3.6 |

Source uses floor(gameTime/60), clamped to the last entry; levelTime is unused. This is not exponential adaptive difficulty. Enemy death directly grants experience, without pickup/magnet systems. Thresholds are 3/5/10/20/40/60/80/100/120/200 and then capped at 200.

Each kill increments both counters. Leveling up consumes only the current threshold. Further deaths in the same physics step still count. After each selection, any remaining experience can trigger another upgrade before play resumes. The pistol card previews damage and total pierces at each level (3/0, 5.1/1, 6/3, 7.2/6, 9/10).

Five items retain the five-level settings, initial baseDamage/baseCount, later base×(1+damages[level]) and accumulated count. Shoes use the Awake-captured baseline (4 in the current scene), computing `BaseSpeed*(1+rate)` without compounding prior upgrades. The glove card shows the increase in orbit speed and decrease in firing interval separately. At level 5, orbit speed rises from 150 to 262.5°/s and the pistol interval falls from 0.5 to 0.125 s.

Eligible items are filtered before selection; heal remains reusable but appears at most once per round. Sample up to three without replacement, showing the available count when fewer remain. There is no duplicate heal fallback or rejection loop. Empty upgrade arrays do not disable consumables, and exhausted stale clicks are rejected. After 300 s, enemies are cleared and results follow a short delay. `IsEnding` protects result transitions and prevents duplicate win/loss routines. Escape resumes only an actual pause, never the start menu, upgrades or result delay. Timeout takes priority over Escape in the same frame; retry restores the time scale before reloading the scene.

The direct Jump upgrade has been removed. Both input backends remain enabled; generic gamepad/touch InputActions bindings are not a complete platform-control acceptance test.

<a id="evidence"></a>

## Historical views and static checks

| Upgrade | Victory | Opening |
| :---: | :---: | :---: |
| ![Upgrade](images/demo_levelup_cards.png) | ![Victory](images/demo_victory_survived.png) | ![Opening](images/demo_gameplay_start.png) |

Manifest/lock/InputActions and scene GUID links were inspected. Forty-six non-project GUIDs resolve in local PackageCache; built-ins are separate. Three missing historical image/animation GUIDs occur only in Pal, Player0_*, and Stand1 resources outside the current scene asset graph. This is not a claim that every repository asset is complete.

All 19 application C# scripts compile with the installed Unity 2022.3.17f1c1 Roslyn compiler and existing assembly references, with outputs isolated in task cache. No Editor, Play Mode, platform export or Profiler run occurred. Enemy/terrain contact, all shoe levels and non-divisor orbit counts still need gameplay validation.
