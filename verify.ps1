param(
    [string]$GameDir = "D:\game\Magicraft.v1.2.36\Magicraft.v1.2.36\Magicraft"
)

$ErrorActionPreference = "Stop"

$dll = Join-Path $GameDir "Magicraft_Data\Managed\Assembly-CSharp.dll"
if (-not (Test-Path $dll)) {
    throw "Not found: $dll"
}

dotnet run --project (Join-Path $PSScriptRoot "tools\ApiCheck") -c Release -- "$dll"
