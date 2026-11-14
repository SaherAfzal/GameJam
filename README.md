# STATIC — Arcade: World Error

> *"Some places don't want to be forgotten."*

A 3D / 2D world-switching arcade adventure made in **Unity 6 (URP)** for the **Shift Game Jam** (NABDH MBZ, 13–15 November 2026).
**Jam theme:** *Between Two Worlds*

<!-- 📸 HERO IMAGE: drop a key-art / title screenshot here -->
<!-- ![STATIC title screen](Docs/images/hero.png) -->

---

## 🕹️ About the Game

An urban explorer stumbles into a forgotten arcade — *no entrance, no record, still powered.*
One cabinet, **WORLD ERROR**, is pulling the real world into itself. Step onto the glowing pad in front of it and Kip breaks apart into pixels, streaming into the screen.

The game is played across **two worlds at once**:

- **The Arcade (3D)** — a dusty, neon-lit room you explore in third person. Turn cranks, tilt levers and break walls.
- **The Cabinet (2D pixel world)** — a side-scrolling platformer inside the machine, where Kip runs, jumps and collects tickets.

Neither world can be solved alone. Get stuck inside the game? **Pop out**, change something in the real room, and hop back in to find the pixel world changed too.

<!-- 📸 SCREENSHOT: the 3D arcade room -->
<!-- ![The arcade room](Docs/images/arcade-room.png) -->

<!-- 📸 SCREENSHOT: Kip inside the 2D cabinet world -->
<!-- ![Inside the cabinet](Docs/images/pixel-world.png) -->

---

## ✨ Features

- **Two linked worlds** — 3D arcade room ↔ 2D pixel platformer, with puzzles that cross between them.
- **Pixel warp transition** — Kip shatters into blocky pixels that fly into the screen (hat last!) and reassemble on the way out.
- **Cross-world puzzles** — turn the crank to lower a bridge, tilt the cabinet to roll a boulder, break walls and more.
- **Tok, the talking token** — a tiny guide who lives in both worlds and nudges you toward the next goal.
- **Bonus mini-game cabinets** — play the other machines in the arcade for extra tickets:
  - 🥊 **PUNCH PALACE** — a tiny 90s-style 1-on-1 fighter
  - 🦔 **ZOOM DASH** — a speed-runner where you only press jump
  - 🧱 **MEGA BLOX** — a one-button tower stacker
- **Glitch finale** — a final rush where both worlds bleed together.

<!-- 📸 GIF: the pixel warp transition into the cabinet -->
<!-- ![Pixel warp transition](Docs/images/warp.gif) -->

<!-- 📸 SCREENSHOTS: mini-games -->
<!--
| Punch Palace | Zoom Dash | Mega Blox |
|:---:|:---:|:---:|
| ![](Docs/images/punch-palace.png) | ![](Docs/images/zoom-dash.png) | ![](Docs/images/mega-blox.png) |
-->

---

## 🎮 Controls

| Where | Action | Key |
|---|---|---|
| **Arcade room (3D)** | Move | `W` `A` `S` `D` |
| | Use crank / lever | `E` |
| | Enter / exit a cabinet | Step on the glowing pad, or `Q` |
| **Inside the cabinet (2D)** | Run | `A` `D` / arrow keys |
| | Jump | `Space` |
| | Pop out to the room | `Q` |
| **Punch Palace** | Walk / Punch / Kick / Block | `A` `D` / `Space` / `E` / `S` (hold) |
| **Zoom Dash, Mega Blox** | Jump / Drop | `Space` |

---

## 🛠️ Built With

- **Unity 6000.3.25f1** (Unity 6.3 LTS)
- **Universal Render Pipeline (URP)**
- **Input System** package
- C# — all gameplay scripts in [`Assets/Scripts`](Assets/Scripts)

## 📂 Project Structure

```
Assets/
├── Scenes/          Main game scene (SampleScene)
├── Opening/         Opening / intro scene
├── Scripts/
│   ├── Core/        Game state, world switching, cabinet warp, audio
│   ├── Player/      3D Kip + 2D pixel Kip controllers
│   ├── Puzzles/     Cross-world puzzles, tickets, enemies, finale
│   ├── Mini/        Bonus mini-game cabinets
│   ├── Rendering/   Pixel effect, cameras, ambience
│   ├── UI/          HUD, text cards, Tok guide, win screen
│   └── Editor/      Editor tools that build the levels
├── Art/ Audio/ Animation/ Material/ Prefabs/ Kart/ Revival/
```

## ▶️ Running the Project

1. Install **Git LFS** (`git lfs install`) — art, audio and models are stored with LFS.
2. Clone the repo:
   ```bash
   git clone https://github.com/SaherAfzal/GameJam.git
   ```
3. Open the folder in **Unity Hub** with Unity **6000.3.25f1** (or a newer 6.3 LTS).
4. Open `Assets/Opening/Opening.unity` and press **Play**.

---

## 👥 Team

<!-- Add team members and roles here -->
| Name | Role |
|---|---|
| Saher Afzal |Game Developer |
| Khulood Aqeel | Game & level Designer|
|Fathima Aqeel | Game Developer |
| Zainab Mujeeb |System/UI programmer|
| Zeba Mujeeb |Audio Tester |

<!-- 📸 Optional: team photo from the jam -->
<!-- ![Team](Docs/images/team.png) -->

---

*Made in ~48 hours for the Shift Game Jam 2026.*
