# Titan Frontier

**v0.1 Technical Prototype — Tested Gameplay Baseline + Release Tooling**

Titan Frontier is a turn-based space strategy / management prototype about Earth, the Moon, and Mars competing to establish the first permanent colony on Titan. This is my first game prototype.

## What this repository contains

The **28 original gameplay C# scripts are preserved byte-for-byte from the tested baseline**. No resource rebalance, AI-strategy rewrite, mission-cost change, travel-time change, or other gameplay-mechanic change is included.

Non-gameplay release improvements are included around that baseline:

- complete Unity/GitHub project structure,
- `Main.unity` and `GameConfig.asset`,
- Unity Build Settings,
- one-click macOS / Windows x64 / Linux x64 build menu,
- release validation command,
- build packaging scripts,
- tested-source SHA-256 verification,
- `.gitignore` and `.gitattributes`,
- README / changelog / known issues / release checklist,
- GitHub bug-report and pull-request templates.

## Tested baseline

The gameplay baseline previously:

- compiled with **0 red Unity Console errors**,
- passed the **Titan Frontier prototype sanity check**,
- completed a full game at approximately **turn 180**.

The long match length is documented as a balance issue and is deliberately **not changed in v0.1**.

## Gameplay

- Earth, Moon, and Mars factions.
- Five-resource economy.
- Infrastructure, Deep Space, Mining, and Trade technologies.
- Build, Research, Produce/Mining, and Trade actions.
- Earth/Mars trade routed through the Moon.
- Orbital, Interplanetary, and Deep Space rockets.
- Optional Europa side mission.
- Two-stage Titan colonization victory.
- Two rule-based AI opponents.
- Beginner, Realistic, and Alien difficulties.
- Random events.
- Save/load.
- Temporary Unity IMGUI prototype interface.

## Open the project

Open this repository folder as a Unity project, then open:

`Assets/Scenes/Main.unity`

Press Play. Runtime managers and the prototype HUD bootstrap automatically.

## Build

In Unity use:

`Titan Frontier -> Build -> Validate Release Project`

then:

`Titan Frontier -> Build -> Build Current Platform`

or choose a platform-specific build command. See [`BUILD.md`](BUILD.md).

## Verify that the tested gameplay code is unchanged

```bash
python3 Tools/verify-tested-scripts.py
```

Expected result:

`PASS: 28 tested baseline scripts are unchanged.`

## Repository status

This is a **technical prototype**, not a finished commercial demo. Final art, audio, onboarding, polished UI, balance tuning, platform integration, and leaderboard features remain future work.

## License

All Rights Reserved. See `LICENSE`.
