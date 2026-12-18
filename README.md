# Aeloria: Ashward Basin

A playable dark-fantasy game prototype set above a cloud sea. Explore Solvath as a Tether-Walker, follow Vaelen to the Root-Spire, and decide what its seal becomes.

**Current Unity development preview (0.7.0):** Explore Ashwatch and three bandit outposts. Win the Rootwarden fight, descend to the first floor of the Underkeep, defeat the Threadwidow, and claim its Nightweft Grimoire. The Arc I ending leads back to the dock; steer the wind-skiff down until the Conclave brings it down. In the Ash-Trenches, work with Marrow or take the Directorate route to open the Foundry Ring, its workshops and service walkway. After opening the relief bypass, reread the Night Bunks roster and take the Maintenance Vista lift to the Gilded Apex. Both approaches reach the glass observatory, rebuilt Conclave boardroom, and docks. The lift is an animated ride in both directions; the bridges on the east side lead up to the larger Upper Crown. After confirming the first shift with Iven, cross to the Upper Crown and speak with Scholar Mira by the East Lookout telescope. A bridge off Ashwatch adds Vesperglass Reach, with a shrine and clifftop paths. **M** opens the atlas and the current journal; **M** or **Esc** closes it. Swimming starts automatically in deep inland water.

## The Last Furnace

Both Apex outcomes lead to the Iron-Spire. The covert route supplies healing before each duel. The public audit strips Thorne of his reserve cells. Use **M** and select **Echoes and contacts** to check rivals and optional errands. Visit Nia at the Signal Exchange and Iri at the Pressure Guild for help before entering the southern court.

Touch the Iron-Spire in the southern court to enter the Hollow Anvil. Rusk takes the shape of the Thorn King and returns as the Furnace Maw. He resists the blow that forced him to withdraw, so switch between steel and spells. Thorne takes the shape of the Gilt Seraph. Watch the ground for attack warnings. Return to the gold ring to leave a duel. After choosing an ending, touch the Spire again to replay any of the three fights without changing your decision.

The final choice changes Veridia permanently for this chronicle. Preview the outcomes before confirming. Leaving the panel keeps the decision open.

## Play on Windows

In the Windows game, open **Settings > Graphics** to switch between Windowed and Borderless Fullscreen. The setting applies immediately and is shared by all chronicles. The window can be resized in Windowed mode.

Download **AeloriaLauncher.exe** once from the [Windows preview releases](https://github.com/Sumo4767/Aeloria/releases). Open it to check for updates; choose **Install** or **Update**, then **Play**. Close the game before updating. The launcher verifies the download, leaves your chronicles alone, and lets you play an installed build offline. The [launcher guide](Tools/Launcher/README.md) covers previous builds and storage.

You can also download the Windows x64 ZIP and extract the entire archive. Open **Aeloria.exe** from the extracted folder and keep it next to **Aeloria_Data** and the other files. To delete a chronicle, select an occupied title-screen slot, choose **Delete save**, and confirm the named slot. **Cancel** or **Esc** leaves it untouched.

## Open the Unity project

1. Install **Unity 6.7.0f1 (6000.7.0f1)** in Unity Hub. Install **Windows Build Support (Mono)** if you want to make a Windows build.
2. Clone or download this repository and add its top-level folder to Unity Hub.
3. Let Unity resolve packages, then open `Assets/Scenes/AshwardBasin.unity` and press Play. This is the scene included in Build Profiles. To make a standalone version, use the Windows x64 platform and choose Build.

## Controls

Open **Settings** from the title or pause menu (or press **F10** there) to rebind gameplay controls. **Audio & camera** has separate music and effects levels, mouse sensitivity, and an invert look option. In **Graphics**, choose **Low VFX**, **Medium**, **High** (default), or **Ultra**. The frame-rate slider offers caps from **30 FPS** to **360 FPS**, with **Unlimited** at the far right as the default. Drag it or use Left/Right; Home selects 30 and End selects Unlimited. These preferences are shared by all chronicles.

| Input | Action |
| --- | --- |
| W, A, S, D | Move |
| Mouse | Look and orbit |
| Middle click | Toggle hostile target lock; toggle again for free aim |
| Left Shift | Sprint on foot; trot on horseback |
| Space | Directional dash |
| F | Tap to parry frontal melee; hold to block |
| Sword attack after a parry | Aim a quick riposte at the marked staggered enemy for one bonus hit |
| Left click | Weapon attack; hold a movement direction to aim, or aim with the camera at rest |
| E | Interact |
| H | Mount/dismount Bracken; call him if he is parked away from you |
| 1–4 | Select Root, Ember, Frost or Storm |
| Q | Cast the selected Tether after awakening |
| R | Cast Ember after awakening |
| T | Cycle to the next known Solvath rune |
| Y | Cycle to the previous known Solvath rune |
| G | Cast the selected Solvath rune |
| I | Inventory, equipment preview, and stats (also in the Pause menu) |
| 5, 6, 7, 8 | Use one of four equipped sword skills (rebind under Controls) |
| M | Open the atlas; M or Esc closes it and resumes exploration |
| F5 | Save the current chronicle |
| Esc | Pause; skip the opening when it is playing |
| M on the title screen | Open or close the soundtrack selector; Page Up and Page Down change collections |

The atlas shows roads, water, buildings, and named landmarks. Scroll over the map to zoom around the pointer, or use + and -. Drag or use the arrow keys to pan. Find me returns to your position; Region view shows the overview. Attune waystones in person with Interact, then select a discovered stone in the atlas and press Travel to waystone. Travel stays within the current region and is unavailable during combat. Waystones are saved per chronicle. The atlas pauses movement, combat, and the city clock. Indoors, the chart marks the building entrance. Rebind **Local chart** in Settings; an older keymap already using M gets a free alternative shown on the minimap. Towns and trails use physical location signs; the gold story objective and atlas labels still work.

Click during recovery or soon after a swing to chain **sweep, backhand, and overhead chop**. The first two can catch multiple enemies; the overhead has more reach and a narrower arc.

**Tethers:** Ember throws a fireball that bursts on impact. Root launches a seed that briefly holds lesser enemies in place on impact. Frost launches a shard that slows on impact. Storm can jump to a second visible enemy. Obstacles can cut off casts. These are separate from the learned runes on **G**.

**Equipment:** Find gear and spellbooks in outdoor chests or talk to the smith and mage in Solvath. Select a weapon, armor, or grimoire in **I** to equip it and see it on your character. Vendors trade for guild marks. Earn stat points from discoveries, Vaelen milestones, and damage dealt in real combat, then spend them in **Stats** on Might (melee damage), Guard (damage reduction), Focus (mana cost), Vitality (maximum health), Endurance (guard capacity and recovery), or Agility (walking and sprinting). Each stat can reach 100; existing ranks carry over. Equipment, discoveries, and stats are saved per chronicle.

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
| `practice rootwarden`, `practice threadwidow` | Replay a cleared boss without changing your chronicle; leave through the entrance |
| `clear`, `exit` | Clear console history display or close the panel |

Examples: `goto Charterlight Academy`, `goto Thorncross`, `learn Cinder Dart`.

## The Pilgrim Road

The route from Ashward's core to the Root-Spire is about 466 metres. Explore Cedarfell Bellcourt, cross Hollowglass Gorge, or rest and save at Lantern Refuge. Bracken, a horse, is hitched on the refuge approach. Use Interact to take his reins, then Interact again or H nearby to mount. After settling Vaelen's fate, follow the path beyond the skiff to High Lantern Overlook. The lookout is part of the playable landscape, with no forced cinematic. Follow the waystones down another roughly 287 metres through Reedwater to the River Gate. From River Gate, use Interact at the inner entrance to visit the lower city. An optional coach ride from Ashward also reaches those wards without advancing the main story.

The marked west trail links the high road and Reedwater via Hollowbark Abbey and a causeway at Alder Mere. The roughly 585 m loop has an optional 179 m overlook route. Both are traversable on foot or horseback. Two passes on the west edge of the loop lead without a loading screen into the wider Solvath frontier.

## Explore Solvath

The frontier measures 12 by 8 km (96 km²). Its terrain streams as you travel. Follow roughly 49 km of marked roads or leave them to explore. Thorncross, Reedhaven and Cairnwatch are closest to the old western passes. Icefall Reach, Marlwater and Emberwake are farther out. Stop for a meal, investigate a monument, solve the Thorncross bell order, recover ferry supplies for Reedhaven, or light the Cairnwatch beacon. All these activities are optional.

In the kingdom, the original square leads into winding neighborhoods and uphill lanes. Take Vesper Steps or climb toward the upper castle court. The original coach and River Gate remain usable. The outdoor minimap shows local roads, water, buildings, and landmarks. Look for the door prompt to enter furnished city homes, shops and frontier cottages. Homes, workshops, shops, inns, archives, and halls use different room plans and furniture. Merchants open by day and walk home at night.

## Charterlight Academy

Follow Crown Lantern Road uphill from the city and turn onto the marked Charterlight Way beyond the north postern. Enroll for free at Charter Hall. Check the class schedule, attend lessons in their teaching rooms, and visit the Star Court tablets to learn Cinder Dart, Bark Ward, Mend Thread, Frost Seal, Iron Veil, Storm Link, and Sunfall. Practice on the warded targets in the Dueling Gallery. Hit all three different training wards for one stat point; the drill repeats. The old town registry now provides directions rather than lessons.

Five more runes are discovered in outdoor chests: Lantern Step, Hush Sigil, Echo Lantern, Briar Fan, and Moonwell. Interact once to open a chest, then again to read the book. You do not need to enroll, finish a lesson, or awaken the core to read one. Each equipped grimoire also grants two of its own spells, not a mana discount. Stowing or changing the book removes its equipped spells from the cycle without changing permanently learned spells. All spells share mana with existing Tethers. T, Y, and G are rebindable; if an old keymap already uses Y, Settings shows a free alternative.

## Build notes

The v0.3.0 Windows preview adds the walkable Academy campus, furnished buildings and city routines, interactive Tethers, equipment progression, and two new Vaelen attacks: Gravehook and Pale Vespers. The title screen shows the build version. This preview keeps the same three local chronicle slots and settings.

- Directional pixel animation over 3D scenery, with a skippable opening.
- Vaelen starts hostile and returns adapted. His headless armor and shoulder-carried oxblood cross are original assets. His text-only surrender leads to Execute, Tether, or Bind. The Threadwidow guards the first floor of the Underkeep.
- Three independent local chronicle slots, original sound effects, and a three-page title picker with eighteen original tracks. The third page, Afterlight Recordings, adds six pieces for piano, harp, cello, and layered chamber textures.

Early prototype: keyboard and mouse are the supported controls. Veridia is playable through the Ash-Trenches, Foundry Ring, the Gilded Apex and the Iron-Spire decision. Khar-Vex and the Drift are planned.
