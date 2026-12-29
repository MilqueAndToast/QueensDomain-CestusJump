# Cestus Jump for Queen’s Domain

Use the Cestus uppercut without swapping weapons. Keep the Cestus in your inventory and press the key you choose. Your current weapon stays in hand, and its normal right-click action still works.

**Options → Controls → Keyboard / Mouse Bindings → Cestus Jump** appears directly below Jump. Both slots start empty. Pick a keyboard key, a mouse button, or both. Gamepad Bindings has a separate entry.

![Cestus Jump with V and Thumb Mouse Button 1 assigned in the keyboard and mouse menu](screenshots/keyboard-mouse.png)

Mouse 4 appears as **Thumb Mouse Button 1**. The stock game also uses it for Wind Dash, as shown above. Clear that assignment first if you want Mouse 4 to trigger only the uppercut. The mod leaves the original defaults alone. Resetting bindings clears Cestus Jump.

## Install on Windows

Tested with Steam version **1.01.08a**, build **27403092**. Close the game and back up your saves and settings in `%LOCALAPPDATA%\QueensDomain\Saved` before installing.

1. In Steam, right-click Queen’s Domain and select **Manage → Browse local files**. The folder containing **QueensDomain.exe** is the game folder.
2. Install [UE4SS](https://github.com/UE4SS-RE/RE-UE4SS/releases/tag/experimental-latest) if you don’t already use it. The tested build was **4.0.0-83-gbe802251**. Use the standard Windows archive. Place **dwmapi.dll** and the **ue4ss** folder beside **QueensDomain-Win64-Shipping.exe** in **QueensDomain\Binaries\Win64**. Keep existing mods and loader settings if already installed. The mod requires the Lua API **LoopInGameThreadAfterFrames**. The bundled example mods are unnecessary.
3. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), [PowerShell 7](https://github.com/PowerShell/PowerShell/releases) and [repak CLI](https://github.com/trumank/repak/releases/tag/v0.2.2). Make sure **dotnet** and **repak** are on PATH. Download this repository using **Code → Download ZIP**, extract it outside your game folder, and open PowerShell in the extracted folder containing **Build.ps1**.
4. Run the following command, replacing the example path with your game folder.

~~~powershell
.\Build.ps1 -GameDir "C:\Program Files (x86)\Steam\steamapps\common\QueensDomain"
~~~

5. Copy the **QueensDomain** folder from **out** into the game folder beside **QueensDomain.exe**. Merge the folders. The two files added are listed below.
6. Add the line **CestusJump : 1** to **QueensDomain\Binaries\Win64\ue4ss\Mods\mods.txt**, launch the game, and choose a binding. Exit the menu to apply it.

~~~text
QueensDomain/Content/Paks/CestusJump_P.pak
QueensDomain/Binaries/Win64/ue4ss/Mods/CestusJump/Scripts/main.lua
~~~

The builder uses [UAssetAPI](https://github.com/atenfyr/UAssetAPI) and repak to generate the menu locally from your Steam installation. The first build restores NuGet dependencies. Keep **build** and **out** private. Use a fresh output directory for rebuilds, for example `-OutputDir .\out-new`.

## Gamepad

![The game’s controller prompt asking for a button for Cestus Jump](screenshots/gamepad.png)

The controller picker was verified in the game. Physical controller input remains untested.

## Troubleshooting and removal

- **No Cestus Jump row** — Check the pak path above. Other mods replacing the bindings list or default bindings data may conflict.
- **The key does nothing** — Check that you own the Cestus in this save and have landed since the previous uppercut. The mod respects the game’s attack lockouts. Look for **[CestusJump]** in **QueensDomain\Binaries\Win64\ue4ss\UE4SS.log**. The menu and Lua script are both required.
- **Game update** — The builder checks the two input assets against the tested version and stops if they changed. Disable the old pak before trying a new game version.
- **Uninstall** — Clear the binding, exit the game, remove the two added files, and remove the CestusJump line from mods.txt. Keep the loader if other mods use it.

## Verification

Run **lua tests/test.lua** with Lua 5.4 from the repository root for mocked gameplay checks. The inventory check and uppercut were tested in gameplay with the original fixed binding. The menu version was tested separately on a fresh profile with V and Mouse 4, including restart, clearing, reset and input detection at the title screen.

## Credits and license

Created by MilqueAndToast with AI assistance from Codex (GPT-6.3 Astra in T3 Code). Thanks to the UE4SS, repak and UAssetAPI contributors.

[MIT](LICENSE) covers the original mod code. Queen’s Domain and the game content shown in the screenshots belong to their respective rights holders. This is an unofficial fan mod.
