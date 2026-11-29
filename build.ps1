param(
    [string]$GameDir = "D:\game\Magicraft.v1.2.36\Magicraft.v1.2.36\Magicraft"
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path (Join-Path $GameDir "BepInEx\core\BepInEx.dll"))) {
    Write-Warning "BepInEx 5 belum terpasang di '$GameDir'."
    Write-Warning "Jalankan dulu: .\install-bepinex.ps1 -GameDir `"$GameDir`""
}

$proj = Join-Path $PSScriptRoot "mod\MagicraftModMenu.csproj"
Write-Host "Building with GameDir = $GameDir"
dotnet build $proj -c Release -p:GameDir="$GameDir"

$dll = Join-Path $PSScriptRoot "mod\bin\Release\netstandard2.1\MagicraftModMenu.dll"
if (-not (Test-Path $dll)) {
    throw "Build output not found: $dll"
}

$plugins = Join-Path $GameDir "BepInEx\Plugins"
New-Item -ItemType Directory -Force $plugins | Out-Null
Copy-Item $dll $plugins -Force
Write-Host "Installed: $plugins\MagicraftModMenu.dll"
Write-Host "Start the game and press F1."
