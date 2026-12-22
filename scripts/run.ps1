param([switch]$Capture)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$exe = Join-Path $root 'artifacts\loom-window.exe'
$page = Join-Path $root 'ui\screens\bootstrap.loom'
$expected = 'C8FA7A68423C99473237335CDE112B171BEB28BF4F7416EC0D5779DCE36C5624'
if (!(Test-Path -LiteralPath $exe -PathType Leaf)) {
    throw 'Missing artifacts\loom-window.exe. See docs/DEVELOPMENT.md.'
}
if ((Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash -ne $expected) {
    throw 'Unexpected loom-window.exe. Verify the build before updating the hash.'
}
if ($Capture) {
    $image = Join-Path $root 'artifacts\bootstrap.png'
    & $exe --capture $image $page
} else {
    & $exe $page
}
if ($LASTEXITCODE) { throw "loom-window exited with code $LASTEXITCODE" }
