# Aeloria Launcher (Windows x64)

Keep one copy of **AeloriaLauncher.exe**. Open it to check for new builds, then click **Install** or **Update** when you want one. **Play** starts the installed game without waiting for the network; **Play previous** starts the last usable older copy. The launcher never launches the game automatically. Close Aeloria before asking the launcher to install an update.

This is separate from the Unity project. It does not require Unity, GitHub sign-in, a PowerShell window, or administrator access. The executable uses the .NET Framework already included on Windows 11; use .NET Framework 4.8 on Windows 10.

## Build and test

From the repository root in PowerShell:

    .\Tools\Launcher\Build.ps1
    .\Tools\Launcher\Build.ps1 -Test

The single distributable binary is **Tools\Launcher\out\AeloriaLauncher.exe**. The test runner uses temporary installs, fixture HTTP responses and injected Play callbacks, not your game or chronicle. For an optional check against the current released package, pass a downloaded official v0.2.0 ZIP:

    .\Tools\Launcher\Build.ps1 -Test -FixtureZip "C:\path\Aeloria-v0.2.0-windows-x64.zip"

That test verifies the historical package's published SHA-256 and exact byte size, stages all files in an isolated folder, and never runs it. Build output is ignored by Git. No game source, Unity build cache, or saves are written by this tool.

## Publishing a compatible update

Publish a non-draft release at [Sumo4767/Aeloria Releases](https://github.com/Sumo4767/Aeloria/releases). A published preview marked as pre-release works too. Use a numeric tag such as **v0.3.0**, and upload exactly one **Aeloria-v0.3.0-windows-x64.zip**. The ZIP must contain a complete Windows player (Aeloria.exe, UnityPlayer.dll, Aeloria_Data and other build output), either at its root or inside one Aeloria folder. Do not replace an existing version’s ZIP with different bytes; use a new tag.

The launcher chooses the highest compatible version among up to 30 recent releases, not GitHub’s stable-only latest link. It requires the [GitHub release asset’s SHA-256 and exact size](https://docs.github.com/en/rest/releases/assets?apiVersion=2022-11-28); it does not trust arbitrary mirrors, source ZIPs, pasted links, or a checksum supplied from inside an archive. Downloads are verified before unpacking. The final activation is atomic: a failed, partial, or cancelled transfer cannot replace the current copy. Downloads are capped at 1 GiB, the unpacked archive at 3 GiB and 24,000 entries; ZIP64, multi-disk archives, link/reparse entries, Windows special names, and above-root paths are refused. The launcher does not update itself.

Installed builds live in version folders under **%LOCALAPPDATA%\AeloriaLauncher**. Old builds are intentionally kept. The launcher does not move, read, delete, or copy Unity save slots or settings. If you start an older build, its support for saves written by a newer game build may differ. Existing hand-extracted folders remain separate and are not automatically imported.
