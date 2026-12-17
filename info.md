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
