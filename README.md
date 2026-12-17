# Aeloria: Ashward Basin

A playable dark-fantasy prototype set in the ruins of Solvath. Explore Ashward Basin as a Tether-Walker, discover what wakes beneath the broken spire, and decide what becomes of Vaelen and the Root-Spire. This build contains one playable chapter, not the full Aeloria campaign.

## Play on Windows

Download the [v0.2.0 Windows x64 ZIP](https://github.com/Sumo4767/Aeloria/releases/tag/v0.2.0) and extract the entire archive. Open `Aeloria.exe` in the extracted folder. Keep the executable, `Aeloria_Data` folder, and accompanying files together. On the title screen, choose a local chronicle slot and select **Begin chronicle** or continue your existing chronicle. To remove a save, select the occupied slot, choose **Delete save**, then confirm the named chronicle. **Cancel** or **Esc** leaves it untouched.

## Open the Unity project

1. Install **Unity 6.7.0f1 (6000.7.0f1)** in Unity Hub. Install **Windows Build Support (Mono)** if you want to make a Windows build.
2. Clone or download this repository and add its top-level folder to Unity Hub.
3. Let Unity resolve packages, then open `Assets/Scenes/AshwardBasin.unity` and press Play. This is the scene included in Build Profiles. To make a standalone version, use the Windows x64 platform and choose Build.

## Controls

Open **Settings** from the title or pause menu (or press **F10** there) to rebind gameplay controls. **Audio & camera** has separate music and effects levels, mouse sensitivity, and an invert look option. In **Graphics**, choose **Low VFX**, **Medium**, **High** (default), or **Ultra**. The frame-rate slider offers caps from **30 FPS** to **360 FPS**, with **Unlimited** at the far right as the default. Drag it or use Left/Right; Home selects 30 and End selects Unlimited. These preferences are shared by all chronicles.

The Graphics tab is in the current Unity project. The published v0.2.0 Windows ZIP predates this tab.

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
| T | Cycle to the next known Solvath rune |
| Y | Cycle to the previous known Solvath rune |
| G | Cast the selected Solvath rune |
| F5 | Save the current chronicle |
| Esc | Pause; skip the opening when it is playing |
| M on the title screen | Open or close the soundtrack selector |

Click during recovery or soon after a swing to chain **sweep, backhand, and overhead chop**. The first two can catch multiple enemies; the overhead has more reach and a narrower arc.

## Local designer commands

In an active chronicle, press the backtick key (<code>`</code>) to open the console. Press Enter to run a command, Up or Down for history, and backtick or Esc to close. Gameplay stops while the panel is open. The console is available in the regular Windows game, not on the title or opening screens.

| Command | Result |
| --- | --- |
| `help`, `pos` | List commands or show your world coordinates and current chronicle |
| `heal`, `mana`, `refill` | Restore health, mana, or health/mana/guard together |
| `god on`, `god off` | Toggle combat damage immunity for the current session only; falls can still return you to safety |
| `places`, `goto <place>` | List destinations or travel to clear ground at a named place, without completing story choices |
| `give marks <1-99>` | Add guild marks, with a total balance cap of 99 |
| `spells`, `learn <name>`, `learn all` | List or learn the existing academy runes |
| `save` | Save the active chronicle; immunity is never saved |
| `clear`, `exit` | Clear console history display or close the panel |

Examples: `goto Charterlight Academy`, `goto Thorncross`, `learn Cinder Dart`.

## The Pilgrim Road

The route from Ashward's core to the Root-Spire is about 466 metres. Explore Cedarfell Bellcourt, cross Hollowglass Gorge, or rest and save at Lantern Refuge. Bracken, a horse, is hitched on the refuge approach. Use Interact to take his reins, then Interact again or H nearby to mount. After settling Vaelen's fate, follow the path beyond the skiff to High Lantern Overlook. The lookout is part of the playable landscape, with no forced cinematic. Follow the waystones down another roughly 287 metres through Reedwater to the River Gate. From River Gate, use Interact at the inner entrance to visit the lower city. An optional coach ride from Ashward also reaches those wards without advancing the main story.

The marked west trail links the high road and Reedwater via Hollowbark Abbey and a causeway at Alder Mere. The roughly 585 m loop has an optional 179 m overlook route. Both are traversable on foot or horseback. Two passes on the west edge of the loop lead without a loading screen into the wider Solvath frontier.

## Explore Solvath

The frontier measures 12 by 8 km (96 km²). Its terrain streams as you travel. Follow roughly 49 km of marked roads or leave them to explore. Thorncross, Reedhaven and Cairnwatch are closest to the old western passes. Icefall Reach, Marlwater and Emberwake are farther out. Stop for a meal, investigate a monument, solve the Thorncross bell order, recover ferry supplies for Reedhaven, or light the Cairnwatch beacon. All these activities are optional.

In the kingdom, the original square leads into winding neighborhoods and uphill lanes. Take Vesper Steps or climb toward the upper castle court. The original coach, River Gate, and academy entrance remain usable.

## Charterlight Academy

In lower Solvath, follow the signs northeast from Gate Square. Talk to the headmaster to enroll for free, then check the board and attend a class. At the practice desk, three optional lessons teach seven runes: Cinder Dart, Bark Ward, Mend Thread, Frost Seal, Iron Veil, Storm Link, and Sunfall.

Five more runes are discovered in outdoor chests: Lantern Step, Hush Sigil, Echo Lantern, Briar Fan, and Moonwell. Interact once to open a chest, then again to read the book. You do not need to enroll, finish a lesson, or awaken the core to read one. The spells share mana with existing Tethers. T, Y, and G are rebindable; if an old keymap already uses Y, Settings shows a free alternative.

## Build notes

The v0.2.0 Windows preview includes the expanded city, frontier, spellbook, and revised encounter. The title screen shows the build version. This preview keeps the same three local chronicle slots and settings.

- Directional pixel animation over 3D scenery, with a skippable opening.
- Vaelen starts hostile and returns adapted. His headless armor and shoulder-carried oxblood cross are original assets. His text-only surrender leads to Execute, Tether, or Bind. Threadwidow is reserved for a later region.
- Three independent local chronicle slots, original sound effects, and a two-page title picker with twelve original menu tracks. The second page has six new pieces for piano, strings, harp, organ, and ambient textures.

Early prototype: keyboard and mouse are the supported controls. Veridia, Khar-Vex, and the Drift are not playable in this build.
