# Pixie Pantry

A cozy top-down 3D sorting puzzle set in a fairy pantry, made in **Unity 6 (URP)**.
It plays in portrait on **Android, Windows and the web**.

Tap a garden crate and its food pours onto the pink **Ribbon Loop**. Each ingredient rides the
loop and hops into the recipe bowl that wants it. Serve every order to win, but release the
wrong crates and the conveyor jams.

<p align="center">
  <img src="Docs/screenshots/game/main_menu.jpg" width="200" alt="Main menu">
  <img src="Docs/screenshots/game/gameplay.jpg" width="200" alt="A level: crates, the Ribbon Loop and recipe bowls">
  <img src="Docs/screenshots/game/level_select.jpg" width="200" alt="Level Select with worlds and stars">
  <img src="Docs/screenshots/game/win.jpg" width="200" alt="Level complete screen with stars and coins">
</p>

## Features

- **50 hand-made levels in 10 worlds**, from Dewdrop Meadow to the Queen's Coronation, each with
  its own look, plus a boss level at the end of every world.
- **Endless mode** after Level 50: levels come back in new rounds ("Sugarplum Bakery II, III…")
  with a faster ribbon and a shorter clock each round.
- **Puzzle twists** that arrive one at a time: limited open bowls, leaf-covered crates,
  Freshness (food wilts into the Compost Pot), timers and bigger orders.
- **Shop with six upgrades**: Enchanted Shelf, Golden Spoon, Pixie Helper, Woven Ribbon,
  Queen's Blessing and Bowl Charms. Costs grow with every level, and each upgrade shows on the board.
- **Extras between levels**: a Daily Challenge, a daily gift basket, the Fairy Fortune Wheel,
  a Sticker Book, a Recipe Book, the Pixie Garden to decorate, Rush Hour and weekly events,
  and a Looks tab in the shop.
- **Progress is saved** the moment it changes: coins, upgrades, unlocked levels, best stars and settings.
- **Game feel**: sounds, music made in code, particles, camera shake, number pops, a serve streak
  and Queen Mirabel cheering when you win.

<p align="center">
  <img src="Docs/screenshots/game/boss_level.jpg" width="200" alt="A boss level">
  <img src="Docs/screenshots/game/shop.jpg" width="200" alt="The shop with six upgrades">
  <img src="Docs/screenshots/game/garden.jpg" width="200" alt="The Pixie Garden">
  <img src="Docs/screenshots/game/fortune_wheel.jpg" width="200" alt="The Fairy Fortune Wheel">
</p>

## How to play

| Action | Result |
|---|---|
| **Tap a front crate** | Its food queues at the green Drop Gate and enters the loop as empty slots pass. |
| **Watch the bowls** | Food hops into the bowl of its own type. A full bowl is served and takes the next order. |
| **Mind the loop count** | "Loop 7/9" turns amber, then red. A crate is refused ("No room!") when there is no free slot. |

- **Win:** serve every order. You get 1 to 3 stars for your time, plus coins.
- **Lose:** the conveyor jams, the Compost Pot overflows, or the clock runs out.
- **Freshness:** food that rides too many laps wilts into the Compost Pot. A one-item crate is
  replanted so the level stays winnable.

## Running the project

1. Open the folder in **Unity 6.3** (6000.3) or newer. It uses URP, uGUI, TextMeshPro, the Input
   System, Cinemachine and glTFast.
2. Open `Assets/_Game/Scenes/Menu.unity` and press **Play**. The Game view works best in portrait
   (1080×1920).
3. To rebuild the scenes and level assets, use **Pixie Pantry › Build Scene**.
4. Builds: **Pixie Pantry › Build › Windows (.exe)**, **Android APK** or **WebGL Browser**.
   The web build is a single `index.html` that opens with a double-click, with no server needed.

## How it works

- **Slot belt:** the loop is a ring of fixed slots sliding along a waypoint path. Food moves to its
  slot with `Vector3.MoveTowards`, so pieces never overlap and "conveyor full" means every slot is used.
- **Data-driven levels:** every level is a `PuzzleLevel` ScriptableObject and every world a
  `WorldEnvironment`. Upgrades are `UpgradeData` assets. Everything is tuned in the Inspector.
- **Level checking:** each level checks that its crates match its orders, and every level was
  simulated with careful and careless play, so it can be won and can also be lost.
- **One GameManager** with Menu / Playing / Paused / Won / Lost states. Gameplay scripts raise
  static `GameEvents`, and the HUD, sounds and effects only listen.
- **Saving:** one JSON save in PlayerPrefs, written as soon as something changes.
- **Object pool** for the number pops, and particles are emitted from one reused system, so nothing
  is created and destroyed every serve.
- **Icons from the models:** shop, garden and order icons are photographed from the 3D models at
  runtime, so they always match the art.
- **Scene builder:** an editor script creates the levels, materials and scenes in one click,
  wiring every reference. Every model is optional; without art the game uses coloured shapes.

Code lives in `Assets/_Game/Scripts` (`Core`, `Data`, `Gameplay`, `Feedback`, `UI`, `Util`, `Editor`).

## Credits

| Asset | Author | Licence |
|---|---|---|
| Food Kit models, Interface Sounds | [Kenney](https://kenney.nl) | CC0 |
| Restaurant Bits, Adventurers, Medieval Hexagon, Halloween Bits | [Kay Lousberg / KayKit](https://kaylousberg.com) | CC0 |
| "Blueberry" | Poly by Google, via [Poly Pizza](https://poly.pizza/m/0d9SDaJ0Ey9) | CC-BY |
| Fredoka font | Fredoka Project Authors | SIL Open Font License 1.1 |

Full list in [`Docs/CREDITS.md`](Docs/CREDITS.md). Each pack's licence file is kept next to its
files in `Assets/_Game/Art`. Music is generated in code.

---

Made by **Aliya Shahid**
