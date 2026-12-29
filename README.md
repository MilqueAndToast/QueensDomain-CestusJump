# Cestus Jump for Queen’s Domain

Use the Cestus uppercut without swapping weapons. Keep the Cestus in your inventory and press the key you choose. Your current weapon stays in hand, and its normal right-click action still works.

**Options → Controls → Keyboard / Mouse Bindings → Cestus Jump** appears directly below Jump. Both slots start empty. Pick a keyboard key, a mouse button, or both. Gamepad Bindings has a separate entry.

![Cestus Jump with V and Thumb Mouse Button 1 assigned in the keyboard and mouse menu](screenshots/keyboard-mouse.png)

Mouse 4 appears as **Thumb Mouse Button 1**. The stock game also uses it for Wind Dash, as shown above. Clear that assignment first if you want Mouse 4 to trigger only the uppercut. The mod leaves the original defaults alone. Resetting bindings clears Cestus Jump.

## Install on Windows

[**Download the installer for Windows x64**](https://github.com/MilqueAndToast/QueensDomain-CestusJump/releases/download/v1.0.0/CestusJump-1.0.0-win-x64.zip)

Tested with Steam version **1.01.08a**, build **27403092**. Close the game first. Keep a backup of your saves and settings in `%LOCALAPPDATA%\QueensDomain\Saved` before installing mods.

1. Extract the **entire release ZIP** and run **Install.exe**. Keep the tools folder beside it.
2. Check the game folder. If you have more than one copy, use the list, type a path, or click **Browse** and select the folder containing **QueensDomain.exe**.
3. Click **Install both** to download UE4SS and install the mod. If you already have UE4SS, click **Install** to add just the mod.
4. Start the game from Steam and choose your binding under **Options → Controls**. Cestus Jump starts unbound.

The installer includes its runtime and repak. It builds the menu locally from your own game files. No SDK, terminal or manual edits are needed.

### What changes

On a clean install, the installer downloads the [official UE4SS build](https://github.com/UE4SS-RE/RE-UE4SS/releases/tag/experimental2) **4.0.0-83-gbe802251** from GitHub, checks its SHA-256 before extraction, and installs it in **QueensDomain/Binaries/Win64**. It leaves the bundled example mods disabled. Internet access is required only for this download. UE4SS runs native code when you launch the game.

Existing standard UE4SS installations keep their loader and other mod settings. The installer enables **CestusJump : 1** in **ue4ss/Mods/mods.txt** and installs these files.

~~~text
QueensDomain/Content/Paks/CestusJump_P.pak
QueensDomain/Binaries/Win64/ue4ss/Mods/CestusJump/Scripts/main.lua
~~~

The installer backs up files it replaces under **%LOCALAPPDATA%/CestusJump/Backups**. It does not edit the stock archive or save files.

## Gamepad

![The game’s controller prompt asking for a button for Cestus Jump](screenshots/gamepad.png)

The controller picker was verified in the game. Physical controller input remains untested.

## Troubleshooting and removal

- **Loader conflict** — The installer stops if it finds a partial or nonstandard setup. Check for the standard dwmapi.dll proxy, ue4ss/UE4SS.dll, ue4ss/Mods/mods.txt and shared UEHelpers. The mod requires LoopInGameThreadAfterFrames. If the download is unavailable, install a compatible [UE4SS 4.x](https://github.com/UE4SS-RE/RE-UE4SS/releases) build manually.
- **No Cestus Jump row** — Check the pak path above. Other mods replacing the bindings list or default bindings data may conflict.
- **The key does nothing** — Check that you own the Cestus in this save and have landed since the previous uppercut. The mod respects the game’s attack lockouts. Look for **[CestusJump]** in **QueensDomain\Binaries\Win64\ue4ss\UE4SS.log**. The menu and Lua script are both required.
- **Game update** — The builder checks the two input assets against the tested version and stops if they changed. Disable the old pak before trying a new game version.
- **Uninstall** — Clear the binding, exit the game, remove the two added files, and remove the CestusJump line from mods.txt. Keep the loader if other mods use it.

## Building from source

For developers only. Install the .NET 10 SDK, PowerShell 7 and [repak CLI 0.2.2](https://github.com/trumank/repak/releases/tag/v0.2.2). Run these commands from the project root. The first build restores NuGet dependencies, including [UAssetAPI](https://github.com/atenfyr/UAssetAPI).

~~~powershell
# Run the Windows installer tests
dotnet run --project tests/InstallerTests

# Build the release ZIP including runtime, repak and notices
.\Package.ps1

# Optional manual build of just the mod from a supported local game directory
.\Build.ps1 -GameDir "C:\Program Files (x86)\Steam\steamapps\common\QueensDomain"
~~~

For a manual installation, merge the generated **out/QueensDomain** folder into the game folder beside QueensDomain.exe, then enable CestusJump in mods.txt. Use a fresh output folder for rebuilds with **-OutputDir**. Keep generated game files private. Only the installer ZIP produced by Package.ps1 is intended for distribution.

## Verification

Run **lua tests/test.lua** with Lua 5.4 from the repository root for mocked gameplay checks. The inventory check and uppercut were tested in gameplay with the original fixed binding. The menu version was tested separately on a fresh profile with V and Mouse 4, including restart, clearing, reset and input detection at the title screen.

## Credits and license

Created by MilqueAndToast with AI assistance from Codex (GPT-6.3 Astra in T3 Code). Thanks to the UE4SS, repak and UAssetAPI contributors.

[MIT](LICENSE) covers the original mod code. Queen’s Domain and the game content shown in the screenshots belong to their respective rights holders. This is an unofficial fan mod.
