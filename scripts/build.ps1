$ErrorActionPreference = 'Stop'
& "$PSScriptRoot\bootstrap.ps1"
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'artifacts'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$previous = $env:CARGO_PROFILE_DEV_DEBUG
Push-Location "$root\external\loom-rs"
try {
    $env:CARGO_PROFILE_DEV_DEBUG = '0'
    cargo build --locked -j 1 -p loom-compile -p loom-page --target-dir target
    if ($LASTEXITCODE) { throw 'Loom compiler build failed.' }
    & '.\target\debug\loom-compile.exe' --contract -o "$out\bootstrap.loomp" "$root\ui\screens\bootstrap.loom"
    if ($LASTEXITCODE) { throw 'Loom page compilation failed.' }
} finally {
    Pop-Location
    $env:CARGO_PROFILE_DEV_DEBUG = $previous
}
