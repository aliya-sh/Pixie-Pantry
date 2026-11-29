# Pixie Pantry

> 🚧 **Work in progress.** The core game is playable from start to finish. Menus, saving,
> more levels and a shop are still to come.

A cozy top-down 3D sorting puzzle set in a fairy pantry, made in **Unity 6 (URP)**.

Tap a garden crate and its food pours onto the pink **Ribbon Loop**. Each ingredient rides the
loop and hops into the recipe bowl that wants it. Serve every order to win, but release the
wrong crates and the conveyor jams.

<p align="center">
  <img src="Docs/screenshots/level2_honey_hollow.png" width="300" alt="Level 2, Honey Hollow: two bowls open and food riding the loop">
  &nbsp;&nbsp;
  <img src="Docs/screenshots/level3_wilting_garden.png" width="300" alt="Level 3, Wilting Garden: the compost pot and leaf-covered crates">
</p>

## How to play

| Action | Result |
|---|---|
| **Tap a front crate** | Its food queues at the green Drop Gate and enters the loop as empty slots pass. |
| **Watch the bowls** | Food hops into the bowl of its own type. A full bowl is served and takes the next order. |
| **Mind the loop count** | "Loop 7/9" turns amber, then red. A crate is refused ("No room!") when there is no free slot. |

- **Win:** serve every order. You get 1 to 3 stars depending on your time.
- **Lose:** the conveyor jams, because nothing a bowl wants can get on or off for a whole lap.
- **Twist — Freshness** (Level 3): food that rides too many laps wilts into the Compost Pot. A
  one-item crate is replanted so the level stays winnable, but the 4th wilt loses.
- **Restart** and **Next level** work at any time without leaving Play mode.

## Levels

| Level | Loop slots | Open bowls | Bowl size | Freshness |
|---|---|---|---|---|
| 1 · Dewdrop Breakfast | 12 | 3 | 6 | off |
| 2 · Honey Hollow | 9 | 2 | 3 | off |
| 3 · Wilting Garden | 10 | 3 | 3 | 3 laps, compost limit 3 |

Every level is a `PuzzleLevel` ScriptableObject, so levels are tuned in the Inspector, not in code.

## Running the project

1. Open the folder in **Unity 6.3** (6000.3) or newer. It uses URP, uGUI, the Input System and glTFast.
2. Open `Assets/_Game/Scenes/Pantry.unity`, or rebuild it with the menu **Pixie Pantry › Build Scene**.
3. Set the Game view to **1080×1920** (portrait) and press **Play**.

## How it works

- **Slot belt:** the loop is a ring of fixed slots sliding along a waypoint path. Food moves to its
  slot with `Vector3.MoveTowards`, so pieces never overlap and "conveyor full" means every slot is used.
- **Event-driven:** gameplay scripts raise static `GameEvents`. The HUD, sounds, particles and
  camera shake only listen.
- **Scene builder:** an editor script creates the levels, materials and the whole scene in one
  click, wiring every reference.
- **Greybox fallback:** every model is optional. Without art the game uses coloured primitives.

Code lives in `Assets/_Game/Scripts` (`Core`, `Data`, `Gameplay`, `Feedback`, `UI`, `Util`,
`Editor`). Design notes and mechanic cards are in `Docs/`.

## Roadmap

- [x] Core loop: crates, Ribbon Loop, recipe bowls, win and lose, restart
- [x] Freshness twist and Compost Pot
- [x] Low-poly art, sounds, Queen Mirabel and the result screen
- [ ] Main menu, level select and pause
- [ ] Saving progress, coins and best stars
- [ ] Two more levels and the Enchanted Shelf shop
- [ ] Settings, credits screen and Windows / Android builds

## Credits

| Asset | Author | Licence |
|---|---|---|
| Food Kit models, Interface Sounds | [Kenney](https://kenney.nl) | CC0 |
| Restaurant Bits, Adventurers, Medieval Hexagon, Halloween Bits | [Kay Lousberg / KayKit](https://kaylousberg.com) | CC0 |
| "Blueberry" | Poly by Google, via [Poly Pizza](https://poly.pizza/m/0d9SDaJ0Ey9) | CC-BY |
| Fredoka font | Fredoka Project Authors | SIL Open Font License 1.1 |

Full list in [`Docs/CREDITS.md`](Docs/CREDITS.md). Each pack's licence file is kept next to its
files in `Assets/_Game/Art`.

---

Made by **Aliya Shahid**
