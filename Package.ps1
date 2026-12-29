# Maintainer build only. Requires the .NET 10 SDK and PowerShell 7.
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$work = Join-Path $PSScriptRoot ('build\release-' + [guid]::NewGuid().ToString('N'))
$dist = Join-Path $work 'CestusJump'
$licenses = Join-Path $dist 'licenses'
New-Item -ItemType Directory -Path $licenses,"$dist\tools" | Out-Null
function Get-VerifiedFile($url,$output,$hash) {
    Invoke-WebRequest -Uri $url -OutFile $output
    if ((Get-FileHash -LiteralPath $output).Hash -ne $hash) { throw "Unexpected download from $url" }
}
Get-VerifiedFile 'https://github.com/trumank/repak/releases/download/v0.2.2/repak_cli-x86_64-pc-windows-msvc.zip' "$work\repak.zip" 'B63EA4C243011901AEA148DE50B80F12FBA858ACB83CBF2E27C494B3ACDB2B40'
Expand-Archive "$work\repak.zip" "$work\repak"
Copy-Item "$work\repak\repak.exe" "$dist\tools"
foreach ($type in 'APACHE','MIT') { Copy-Item "$work\repak\LICENSE-$type" "$licenses\repak-$type.txt" }
Get-VerifiedFile 'https://raw.githubusercontent.com/atenfyr/UAssetAPI/73530811a9d91ffa8959a1a4cb74cc3b9c5c6bed/NOTICE.md' "$licenses\UAssetAPI-NOTICE.md" '7204D0428525638E2E7B408FF41F1EAB8585451B1CE66B140DE5CF558849A13A'
Get-VerifiedFile 'https://raw.githubusercontent.com/oleg-st/ZstdSharp/f8ec37192fa4037b6580a80ce83c5a7664a322f7/LICENSE' "$licenses\ZstdSharp.txt" '9A6A7216E532C4EE4F78881D31FB641C27148EB01B2D0E8E3235FFE9A70A662C'
dotnet publish Installer -c Release -r win-x64 --self-contained true -o "$work\publish" -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None
if ($LASTEXITCODE -ne 0) { throw 'Publish failed' }
Copy-Item "$work\publish\Install.exe", 'README.md', 'LICENSE' -Destination $dist
$assets = Get-Content Installer\obj\project.assets.json -Raw | ConvertFrom-Json -AsHashtable
$packages = $assets.project.restore.packagesPath
$runtime = ($assets.project.frameworks.Values.downloadDependencies | Where-Object name -eq 'Microsoft.NETCore.App.Runtime.win-x64').version.Split(',')[0].TrimStart('[')
Copy-Item "$packages\microsoft.netcore.app.runtime.win-x64\$runtime\LICENSE.TXT" "$licenses\dotnet.txt"
Copy-Item "$packages\microsoft.netcore.app.runtime.win-x64\$runtime\THIRD-PARTY-NOTICES.TXT" "$licenses\dotnet-notices.txt"
Copy-Item "$packages\microsoft.windowsdesktop.app.runtime.win-x64\$runtime\LICENSE" "$licenses\dotnet-desktop.txt"
Copy-Item "$packages\uassetapi\1.1.0\LICENSE" "$licenses\UAssetAPI.txt"
Copy-Item "$packages\newtonsoft.json\13.0.3\LICENSE.md" "$licenses\Newtonsoft.Json.md"
Copy-Item screenshots -Destination $dist -Recurse
$zip = Join-Path $work 'CestusJump-1.0.0-win-x64.zip'
Compress-Archive -Path $dist -DestinationPath $zip -CompressionLevel Fastest
Get-FileHash $zip | Format-List Hash,Path
