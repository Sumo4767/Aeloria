# Aeloria project notes

Append a short entry when there is something useful for the other person or agent to know. Start each entry with **Sumo** or **Subterfugus**, then the date. Include what changed, what was verified, and any open question or next step when relevant. Link to the issue or PR if there is one. Keep private conversations and credentials out of this public file.

## First read of each session

Before editing, give the person who started you a quick repo update:

- **Local work:** Check the current branch and `git status --short --branch`. Note staged, unstaged and untracked files that may need committing. Mention existing local commits that have not been pushed.
- **GitHub changes:** Fetch `origin` if available, without merging or changing the working files. Compare your branch with its upstream and `origin/main`. Summarize the meaningful new commits or notes from the other collaborator since your last known commit. On your first visit, summarize the latest few commits and entries instead.
- **What needs attention:** Call out diverged branches, pending local changes that overlap the task, or an unavailable remote. Say when there are no changes, and distinguish an unavailable check from a clean repo.

This is a report, not permission to pull, stage, commit, push, or discard someone else's work.

## Sumo — 2026-12-17

Aeloria v0.1.0 is the first public Windows preview and contains the playable Ashward Basin chapter. The menu songs keep their original melodies and now use piano, chapel organ, and legato strings. The revised score passed Unity checks for track switching and looping. The [release page](https://github.com/Sumo4767/Aeloria/releases/tag/v0.1.0) has the Windows build.

## Sumo — 2026-12-17

Added [ideas.md](ideas.md) as the starting point for the campaign, creative goals, and future ideas. It separates what is playable in the Ashward Basin preview from the planned campaign. AGENTS.md now points new sessions to both shared files.

## Sumo — 2026-12-17

Current source adds the revised sprint and dash, Ctrl parry/block, and Vaelen's distinct melee and mana combat, with a voiced surrender scene and separate Execute, Tether, and Bind outcomes. Threadwidow is no longer an Ashward encounter and is reserved for later. There are two additional title songs and a new exploration track. These changes are on main, not in the older v0.1.0 Windows download.

## Sumo - 2026-12-17

F is the default guard key: tap to parry, hold to block. Settings opens from the title and pause menus, with 16 rebindable gameplay controls, audio levels, look sensitivity, and vertical inversion. Preferences are shared across chronicle slots. Unity play-mode checks verified rebind and release in combat, conflict handling, menu navigation, and persistence.

## Sumo - 2026-12-17

Stay on Solvath for this pass. Veridia, Khar-Vex, and the Drift remain roadmap routes. The sword now follows held movement or neutral camera aim, with sweep, backhand, and overhead cels, buffered follow-ups, and matching hit arcs. The combat HUD groups vital meters, Tethers, direction and combo status, and Vaelen's warnings.

## Sumo - 2026-12-17

Vaelen's spoken audio is removed. His encounter lines and surrender scene still use timed text, and combat and ambient sound are unchanged.

## Sumo - 2026-12-17

The Pilgrim Road now runs about 466 m from the core to the Root-Spire, with Cedarfell Bellcourt, Hollowglass Gorge, and Lantern Refuge. Existing northbound saves migrate to their corresponding locations. The High Lantern clearing automatically plays a short, skippable Upper Solvath reveal once after Vaelen's final outcome in each chronicle. It briefly dissolves into a detailed illustration, then returns to standard pixel art. This is a vista, not a new playable city.

## Sumo - 2026-12-17

Upper Solvath's playable approach now shares its reveal palette, with autumn canopy, blue-green fog, layered rooftops, and a more broken, planted lookout ledge. Bracken is found near Lantern Refuge; take his reins with Interact and mount nearby or use the configurable horse key (H by default). Ownership, parking, and safe mounted saves stay in each chronicle. The approximately 19-second reveal uses a fine-pixel treatment on the detailed art, with a mounted version when you arrive on horseback and an original felt-piano and strings cue.

## Sumo - 2026-12-17

Removed the automatic High Lantern cinematic; players stay in control at the overlook. Vaelen now has a lantern-bearing pilgrim silhouette, staff thrust and traveling ember steps, and purposeful escort, watch and interception behavior when Bound. Hostile attacks use motion and open marks rather than warning circles. A parry plays a dedicated steel ring and opens one short aimed riposte against the attacker.

## Sumo - 2026-12-17

Finished the route pass with a roughly 287 m peaceful descent from High Lantern through Reedwater and across Lantern Arches to the outer River Gate court. The river and waterfall have original positional ambience. Bracken was redrawn with natural proportions and distinct walk/trot cels; nothing was purchased or imported. Unity verified travel on foot and horseback, return riding, old saves and the physical inner gate. The city interior is future work.

## Sumo - 2026-12-17

Solvath lower wards and Charterlight Academy are now playable. Use Interact at the inner River Gate or the Ashward coach. The wards have 56 walking residents, three family pairs, smith and mage interactions, shops, and an optional academy with a headmaster and three classes. The practice desk teaches Cinder Dart, Bark Ward, and Mend Thread. T cycles and G casts by default; if those keys are already bound, migration preserves your controls and uses free alternatives. Academy and magic progress stay within their chronicle.

The new west route runs about 585 m through Hollowbark Abbey and Alder Mere, with a 179 m overlook trail. River Gate has weathered Gothic masonry. Vaelen stays slightly taller than the player, switches from a broadblade for melee to his staff for magic, and still yields through text. The title picker now includes twelve original recordings, with six new pieces on the second page. No marketplace assets, preview files, or test saves are included. Veridia remains out of this update.

## Sumo - 2026-12-17

The city now extends from the original wards into five connected neighborhoods and a playable upper castle court. Winding lanes and stone and timber housing have varied rooflines, shutters, arches, and side streets. 96 city residents use directional human-proportioned cels, including families, scholars, and tradespeople. Vaelen is headless and carries a dark red cross in melee and magic. No marketplace art, preview pixels, or test saves are included.

The Solvath frontier measures 96 km² (12 by 8 km). Enter through either physical western pass beyond the Wildlands. The world streams terrain and connects six settlements with about 49 km of authored roads. There are monuments, local conversations, a bell puzzle, missing ferry supplies, and a beacon rite. Charterlight teaches seven of twelve runes; five more are learned by opening and reading wilderness chests, including a book accessible before awakening or enrollment. Spells and frontier discoveries are saved per chronicle. The previous Windows ZIP and Veridia are unchanged.

## Sumo - 2026-12-17

The v0.2.0 Windows preview adds a local command console. Open it with the backtick key from a chronicle and type help. Debug invulnerability resets when the chronicle ends. The title now has Delete save: it names the selected slot and requests explicit confirmation before erasing it. Other chronicle slots and settings are kept. The title displays the running build version.

## Sumo - 2026-12-17

Settings now has a Graphics tab in the local Unity source. The frame-rate slider starts at 30 FPS and ends at Unlimited; the game disables VSync so it respects the selected cap. High and Unlimited preserve the previous defaults. Low VFX, Medium, High, and Ultra change world render resolution and decorative visual effects without changing combat cues or collision. Settings are shared by all chronicles. The published v0.2.0 Windows ZIP has not changed.


## Sumo - 2026-12-17

Added the standalone [Windows launcher](Tools/Launcher/README.md). It checks the public GitHub preview releases, verifies the versioned ZIP’s SHA-256 and size, and keeps the last installed build playable offline. Verified the installer and update controls in isolated Windows fixtures and extracted the official v0.2.0 archive without starting Aeloria. The launcher is built locally; attaching it to a public release is a separate step.

## Sumo - 2026-12-17

The v0.3.0 candidate connects the Charterlight hill campus beyond Crown Lantern Road with the local minimap, includes 289 enterable housing and frontier doors, and gives Solvath residents their own errands and merchants their own working hours. The academy uses the original lesson and known-rune save model; other spellbooks still come from wilderness chests. I opens a rebindable, per-chronicle equipment and stats panel. Root, Ember, Frost and Storm now behave differently; the separate learned rune input stays G. Vaelen's new attacks use his held cross and raised magical warnings. No marketplace assets or fixture saves are shipped.


## Sumo - 2026-12-17

New chronicles enter the Hush Between before arriving in Ashward. The floating platform practices movement, mouse look, sprint, dash, sword contact, and guard against a non-lethal warden, then opens the Ashward crossing. Prompts use the current bindings. Esc offers skip or return to title without saving; existing chronicles load directly back into their world. Compiled against the Windows Unity player references; native playtest is still pending.


## Sumo - 2026-12-17

Sword Skills in the pause menu has four paths: Vanguard, Duelist, Warden and Spellblade. Unlock 20 arts per path and equip any four learned arts across the paths. Use Alt+1 through Alt+4 while on foot with a sword. Points come from damaging sword swings and campaign milestones. Skills, points and loadout belong to the chronicle; all share your current Tether energy pool.

## Sumo - 2026-12-17

Defeated enemies now offer Tether, Execute, or a one-attempt Bind. Choices apply to Vaelen after the return duel, Rootwarden, Threadwidow, the Choir scout, and all six outpost guards. Tether restores mana faster, Execute restores health and guard, and the latest bound encounter echo assists in battle. Visible Bind strength grows with combat stats and story milestones; even at maximum strength, boss Bind is never guaranteed. Failed attempts keep Tether and Execute available. Older boss victories can be resolved without replaying or dropping new rewards, and practice rematches never save outcomes. The Windows script integration and deterministic Bind contracts compile and pass; native play still needs verification.

## Sumo - 2026-12-17

Vaelen, Rootwarden, and Threadwidow now each have an original organ, felt-piano and bowed-string fight theme. The scene deck crossfades back to exploration. First-flight skiff combat has its own score and four synchronized cues for the cast, strike, rupture and landing; ordinary return flights do not play them. The Windows gameplay scripts compile and the silent PCM render passed gain, duration and loop seam checks. Native playback is not yet verified.


## Sumo - 2026-12-17

A gold diamond and distance identify the next story destination on the HUD, minimap, and local chart. The marker follows the active encounter or quest phase, stops when the playable line is complete, and does not interfere with boss practice.

## Sumo - 2026-12-17

Added 27 optional story conversation topics: Vaelen before his decision, Lark and three professors at Charterlight, Mirel, and the five Ash-Trenches contacts and records. Marrow and the Foundry foreman now react to the current evidence and allegiance. Asking a question never submits a quest choice. Checked against Windows Unity player references; native visual playtest pending.

## Sumo - 2026-12-17

0.4.2 adds a Windows display mode toggle under Settings > Graphics. Windowed mode is resizable. Borderless Fullscreen uses the game's current monitor; switching back restores the previous window size within the monitor bounds. The choice is saved separately from chronicles.


## Sumo - 2026-12-17

The Crown of Brass has an armored hull with four visible mana drives. The first descent cranes out to frame the active near engine before Conclave magic splits the skiff; hull sections and the mast break away, the pilot reaches the pier, and wreck pieces remain. Return flights are unaffected.


## Sumo - 2026-12-18

0.4.3 adds a movable, zoomable atlas and 17 per-chronicle waystones across Solvath and Veridia. Attune each in person and select an unlocked destination on the atlas; the skiff still handles travel between continents. Fixed timber and iron signs replace floating area names. Root and Frost launch bolts that can miss or hit walls. Execute has a timed strike and recovery, with a low Vaelen camera from the surrender through the choice and finish. Sword slots use 5-8 by default and can each be rebound. All 80 arts have distinct animated poses and weapon paths.

The six stats cap at 100, preserving existing ranks. Combat and the three-target Charterlight drill yield stat points. Each of the six equipped grimoires gives two spells with no passive mana discount; learned runes are kept. Side-running and dash pose sets were revised. Isolated Unity tests verified existing chronicles, travel and collision, execution timing and camera, key migration, all 80 sword motions, all 12 grimoire spell casts, stat training/caps, and run/dash pose geometry. The Windows package is associated with the v0.4.3 release tag.


## Sumo - 2026-12-18

Execution finishing blows in 0.4.4 emit directional pixel blood or creature/spectral pigment at contact, with original positional steel, staff and echo foley. Isolated Unity verified the one-shot effect in the execution renderer, positional volume and mute, and unchanged Vaelen choice, timing and save behavior.


## Sumo - 2026-12-18

0.5.0 adds the Gilded Apex beyond the Foundry Ring. After the relief bypass, read the Night Bunks roster and take the Maintenance Vista lift. Both Marrow and Directorate routes can investigate the observatory and dock tally. The routing desk gives a persistent choice between evacuation and a public audit; the dock confirmation closes this chapter. The Iron-Spire finale is still planned. The atlas and a new attunable waystone cover the Apex. Native Unity route, legacy save, choice persistence, and deck collision tests passed.

Vaelen, Rootwarden, and Threadwidow gain more health, distinct second phases, and additional attacks. Threadwidow now hops and changes position before marked attacks; existing rewards, leg damage, and Vaelen surrender/Execute remain. Native tests verified the three phase changes and the Vaelen camera. Inventory, stats, and sword skills have original Gothic metalwork, glyphs, and path colors, without changing controls.


## Sumo - 2026-12-18

0.5.1 expands the Crown above the Gilded Apex with a larger staffed deck, two sloped crossings, three connected work buildings, a new keel and a waystone. The Maintenance Vista lift rides both ways in 5.35 seconds; skipping arrives safely, and a save made in motion resumes at the departure platform. The Crown sky and local haze are now crimson, while Solvath and the Act I boss chambers retain their palettes.

The Conclave boardroom now has council and clerk stations, a raised dais and a clear path to the original routing desk. Enterable home and business rooms use six distinct plans; the Foundry Pump House, Night Bunks, Tool Library and all five named Charterlight rooms received purpose-specific furnishings. Native Unity verified both Veridia routes, lift motion and save behavior, upper crossings, boardroom circulation, six room categories at four sizes, special-room doorways and weather restoration.

## Sumo - 2026-12-18

0.6.0 adds The Last Furnace after Iven. Speak with Mira at the East Lookout. The south court hosts Rusk, his armoured return and Grand Artificer Thorne. Nia and Iri can help independently. The Iron-Spire outcome changes the sky, the engine and a persistent gameplay effect. The tablet is recorded for future chapters. The larger faction campaigns and the Glass Wastes reveal remain future work.

Unity Play Mode checks covered both route fixtures, old save defaults, all three decisions, reloads, promotion, resistance, combat warnings, phase transition and both errands. The Windows player reached the title. Run Tools/IronSpire/Test.ps1 with -Unity pointing to the 6000.7.0f1 editor for an isolated test copy. Next, playtest encounter timing and difficulty with early and late gear.

## Sumo - 2026-12-18

0.7.0 moves the three Iron-Spire duels into the Hollow Anvil. Rusk and Thorne keep their identities and consequences. Each form has its own attacks and can be replayed at the Spire after the decision. Arc I bosses gained new silhouettes and attacks. Threadwidow practice now works after the grimoire is claimed. Updated the carved Spires, townsfolk, gauges and menu frames.

Unity Play Mode covered both routes, all three endings, saves, rival adaptation, arena entry and exit, and replays. Inspected renders of the six bosses and the Iron-Spire. The Windows x64 build reached the title. Next, play through with normal gear to tune the new attack windows and check HUD readability at different resolutions.
