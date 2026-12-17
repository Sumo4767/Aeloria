# Aeloria: Ashward Basin

A playable dark-fantasy prototype set in the ruins of Solvath. Explore Ashward Basin as a Tether-Walker, discover what wakes beneath the broken spire, and decide what becomes of Vaelen and the Root-Spire. This build contains one playable chapter, not the full Aeloria campaign.

## Play on Windows

Download the Windows x64 ZIP from Releases and extract the entire archive. Open `Aeloria.exe` in the extracted folder. Keep the executable, `Aeloria_Data` folder, and accompanying files together. On the title screen, choose a local chronicle slot and select **Begin chronicle** or continue your existing chronicle.

## Open the Unity project

1. Install **Unity 6.7.0f1 (6000.7.0f1)** in Unity Hub. Install **Windows Build Support (Mono)** if you want to make a Windows build.
2. Clone or download this repository and add its top-level folder to Unity Hub.
3. Let Unity resolve packages, then open `Assets/Scenes/AshwardBasin.unity` and press Play. This is the scene included in Build Profiles. To make a standalone version, use the Windows x64 platform and choose Build.

## Controls

Open **Settings** from the title or pause menu to rebind gameplay controls. The **Audio & camera** tab has separate music and effects levels, mouse sensitivity, and an invert look option.

| Input | Action |
| --- | --- |
| W, A, S, D | Move |
| Mouse | Look and orbit |
| Left Shift | Sprint on foot; trot on horseback |
| Space | Directional dash |
| F | Tap to parry frontal melee; hold to block |
| Sword attack after a parry | Aim a quick riposte at the marked staggered enemy for one bonus hit |
| Left click | Sword attack; hold a movement direction to aim, or aim with the camera at rest |
| E | Interact |
| H | Mount/dismount Bracken; call him if he is parked away from you |
| 1–4 | Select Root, Ember, Frost or Storm |
| Q | Cast the selected Tether after awakening |
| R | Cast Ember after awakening |
| T | Cycle known Solvath Academy runes |
| G | Cast the selected Academy rune |
| F5 | Save the current chronicle |
| Esc | Pause; skip the opening when it is playing |
| M on the title screen | Open or close the soundtrack selector |

Click during recovery or soon after a swing to chain **sweep, backhand, and overhead chop**. The first two can catch multiple enemies; the overhead has more reach and a narrower arc.

## The Pilgrim Road

The route from Ashward's core to the Root-Spire is about 466 metres. Explore Cedarfell Bellcourt, cross Hollowglass Gorge, or rest and save at Lantern Refuge. Bracken, a horse, is hitched on the refuge approach. Use Interact to take his reins, then Interact again or H nearby to mount. After settling Vaelen's fate, follow the path beyond the skiff to High Lantern Overlook. The lookout is part of the playable landscape, with no forced cinematic. Follow the waystones down another roughly 287 metres through Reedwater to the River Gate. From River Gate, use Interact at the inner entrance to visit the lower city. An optional coach ride from Ashward also reaches those wards without advancing the main story.

The marked west trail links the high road and Reedwater via Hollowbark Abbey and a causeway at Alder Mere. The roughly 585 m loop has an optional 179 m overlook route. Both are traversable on foot or horseback.

## Charterlight Academy

In lower Solvath, follow the signs northeast from Gate Square. Talk to the headmaster to enroll for free, then check the board and attend a class. To learn combat magic, interact at the marked practice desk. Cinder Dart hits at a distance but cannot pass through walls, Bark Ward absorbs part of incoming damage, and Mend Thread heals until you take a hit. These optional runes use the same mana as your Tethers, which are unchanged.

## Build notes

The existing v0.1.0 Windows download predates these updates. Open the current source in Unity to try the lower city, trails, academy, and improved encounter.

- Directional pixel animation over 3D scenery, with a skippable opening.
- Vaelen starts hostile and returns adapted. His text-only surrender scene leads to Execute, Tether, or Bind. Threadwidow is reserved for a later region.
- Three independent local chronicle slots, original sound effects, and a two-page title picker with twelve original menu tracks. The second page has six new pieces for piano, strings, harp, organ, and ambient textures.

Early prototype: keyboard and mouse are the supported controls. Veridia, Khar-Vex, and the Drift are not playable in this build.
