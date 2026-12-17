# Aeloria: Ashward Basin

A playable dark-fantasy prototype set in the ruins of Solvath. Explore Ashward Basin as a Tether-Walker, discover what wakes beneath the broken spire, and decide what becomes of Vaelen and the Root-Spire. This build contains one playable chapter, not the full Aeloria campaign.

## Play on Windows

Download the Windows x64 ZIP from Releases and extract the entire archive. Open `Aeloria.exe` in the extracted folder. Keep the executable, `Aeloria_Data` folder, and accompanying files together. On the title screen, choose a local chronicle slot and select **Begin chronicle** or continue your existing chronicle.

## Open the Unity project

1. Install **Unity 6.7.0f1 (6000.7.0f1)** in Unity Hub. Install **Windows Build Support (Mono)** if you want to make a Windows build.
2. Clone or download this repository and add its top-level folder to Unity Hub.
3. Let Unity resolve packages, then open `Assets/Scenes/AshwardBasin.unity` and press Play. This is the scene included in Build Profiles. To make a standalone version, use the Windows x64 platform and choose Build.

## Controls

Open **Settings** from the title or pause menu to rebind gameplay controls. The **Audio & camera** tab has separate music, effects, and dialogue levels, mouse sensitivity, and an invert look option.

| Input | Action |
| --- | --- |
| W, A, S, D | Move |
| Mouse | Look and orbit |
| Left Shift | Sprint |
| Space | Directional dash |
| F | Tap to parry frontal melee; hold to block |
| Left click | Sword attack; hold a movement direction to aim, or aim with the camera at rest |
| E | Interact |
| 1–4 | Select Root, Ember, Frost or Storm |
| Q | Cast the selected Tether after awakening |
| R | Cast Ember after awakening |
| F5 | Save the current chronicle |
| Esc | Pause; skip the opening when it is playing |
| M on the title screen | Open or close the soundtrack selector |

Click during recovery or soon after a swing to chain **sweep, backhand, and overhead chop**. The first two can catch multiple enemies; the overhead has more reach and a narrower arc.

## What's on main

The existing v0.1.0 Windows download predates the combat update described below. To try these changes, open the current Unity project.

- Directional pixel animation over 3D scenery, with a skippable opening.
- Vaelen starts hostile and returns adapted. His surrender scene leads to Execute, Tether, or Bind. Threadwidow is reserved for a later region.
- Three independent local chronicle slots and an original soundtrack arranged for piano, chapel organ, and strings, plus original sound effects.

Early prototype: keyboard and mouse are the supported controls. Areas beyond Ashward Basin are not playable in this build.
