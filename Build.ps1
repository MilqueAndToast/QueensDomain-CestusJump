# Build a private, installable folder from an owned Steam installation.
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$GameDir,
    [string]$OutputDir = (Join-Path $PSScriptRoot 'out')
)
$ErrorActionPreference = 'Stop'
$game = (Resolve-Path -LiteralPath $GameDir).ProviderPath
$stock = Join-Path $game 'QueensDomain\Content\Paks\QueensDomain-WindowsNoEditor.pak'
if (-not (Test-Path -LiteralPath $stock -PathType Leaf)) {
    throw 'Choose the game folder containing QueensDomain.exe.'
}
if (Test-Path -LiteralPath $OutputDir) { throw 'Output already exists. Use a new -OutputDir.' }
$destination = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDir)
if ($destination.StartsWith(($game.TrimEnd('\') + '\'),[StringComparison]::OrdinalIgnoreCase)) {
    throw 'Build outside the game folder.'
}
$repak = (Get-Command repak.exe -CommandType Application | Select-Object -First 1).Source
$dotnet = (Get-Command dotnet.exe -CommandType Application | Select-Object -First 1).Source
$job = Join-Path $PSScriptRoot ('build\' + [guid]::NewGuid().ToString('N'))
$inputRoot = Join-Path $job 'source'
$edited = Join-Path $job 'edited'
$includes = @()
foreach ($asset in 'Blueprints/InputSystem/DefaultBindings_DA','UI/Menus/OptionsMenu/OptionLists/Bindings_OptionsList') {
    foreach ($extension in 'uasset','uexp') {
        $includes += @('-i',"QueensDomain/Content/$asset.$extension")
    }
}
New-Item -ItemType Directory -Path $job | Out-Null
& $repak unpack $stock -o $inputRoot @includes
if ($LASTEXITCODE -ne 0) { throw 'Could not read the game archive.' }
$project = Join-Path $PSScriptRoot 'MenuBuilder\MenuBuilder.csproj'
& $dotnet run --project $project --configuration Release -- $inputRoot $edited
if ($LASTEXITCODE -ne 0) { throw 'Could not build the binding menu. Check the game build and .NET SDK.' }
$package = Join-Path $job 'CestusJump_P.pak'
& $repak pack --version V11 $edited $package
if ($LASTEXITCODE -ne 0) { throw 'Could not pack the local menu.' }
$check = Join-Path $job 'check'
& $repak unpack $package -o $check
if ($LASTEXITCODE -ne 0) { throw 'Could not validate the menu archive.' }
$assets = @(Get-ChildItem -LiteralPath $edited -Recurse -File)
if ($assets.Count -ne 4 -or @(Get-ChildItem -LiteralPath $check -Recurse -File).Count -ne 4) {
    throw 'Unexpected archive contents.'
}
foreach ($asset in $assets) {
    $other = Join-Path $check $asset.FullName.Substring($edited.Length + 1)
    if ((Get-FileHash -LiteralPath $asset.FullName).Hash -ne (Get-FileHash -LiteralPath $other).Hash) {
        throw 'Menu archive verification failed.'
    }
}
$root = Join-Path $destination 'QueensDomain'
$paks = Join-Path $root 'Content\Paks'
$scripts = Join-Path $root 'Binaries\Win64\ue4ss\Mods\CestusJump\Scripts'
New-Item -ItemType Directory -Path $paks,$scripts | Out-Null
Copy-Item -LiteralPath $package -Destination $paks
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'CestusJump\Scripts\main.lua') -Destination $scripts
Write-Output "Ready to install from $destination. See README.md. Keep the generated files private."
