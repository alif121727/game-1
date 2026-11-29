param(
    [string]$GameDir = "D:\game\Magicraft.v1.2.36\Magicraft.v1.2.36\Magicraft"
)

$ErrorActionPreference = "Stop"

$ver      = "5.4.23.2"
$url      = "https://github.com/BepInEx/BepInEx/releases/download/v$ver/BepInEx_win_x64_$ver.zip"
$expected = "f752ce4e838f4c305b9da1404b6745f2cff23b8bfd494f79f0c84d0a01f59b46"
$zip      = Join-Path $env:TEMP "BepInEx_win_x64_$ver.zip"

if (-not (Test-Path (Join-Path $GameDir "Magicraft.exe"))) {
    throw "Magicraft.exe not found in '$GameDir'. Point -GameDir to the folder containing Magicraft.exe."
}

if (Test-Path (Join-Path $GameDir "BepInEx\core\BepInEx.dll")) {
    Write-Host "BepInEx is already installed in $GameDir"
    exit 0
}

Write-Host "Downloading BepInEx $ver (official release)..."
Invoke-WebRequest -Uri $url -OutFile $zip -UseBasicParsing

$actual = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
if ($actual -ne $expected) {
    Remove-Item $zip -Force -ErrorAction SilentlyContinue
    throw "SHA-256 mismatch. expected=$expected actual=$actual -- aborting."
}

Write-Host "SHA-256 OK. Extracting to $GameDir ..."
Expand-Archive -Path $zip -DestinationPath $GameDir -Force
Remove-Item $zip -Force

Write-Host ""
Write-Host "BepInEx $ver installed."
Write-Host "Next steps:"
Write-Host "  1) Run Magicraft once, then close it (creates BepInEx\Plugins and LogOutput.log)."
Write-Host "  2) .\verify.ps1 -GameDir `"$GameDir`""
Write-Host "  3) .\build.ps1  -GameDir `"$GameDir`""
