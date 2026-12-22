param([switch]$Test, [switch]$FetchOnly)

if ($Test -and $FetchOnly) { throw 'Choose either -Test or -FetchOnly.' }

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$repo = Join-Path $root 'external\loom-rs'
$revision = '7422edd8182332ec33641d7ab4eb4ad5cb127de1'
$url = 'https://github.com/TelegramMessenger/loom-rs.git'

if (!(Test-Path -LiteralPath $repo)) {
    git clone --revision=$revision --depth 1 --no-tags $url $repo
    if ($LASTEXITCODE) { throw 'Could not clone loom-rs. Use Git 2.49 or newer.' }
}
if (!(Test-Path -LiteralPath "$repo\.git")) { throw "Expected a checkout at $repo" }
$remote = git -C $repo remote get-url origin
if ($LASTEXITCODE -or $remote -cne $url) { throw 'Unexpected loom-rs origin.' }
$head = git -C $repo rev-parse HEAD
if ($LASTEXITCODE -or $head -ne $revision) { throw "Expected loom-rs $revision. Existing checkout left untouched." }
$changes = git -C $repo status --porcelain
if ($LASTEXITCODE -or $changes) { throw 'Check the local changes in external/loom-rs before building.' }
Write-Host "Verified loom-rs $head"
if ($FetchOnly) { return }

$out = Join-Path $root 'artifacts'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$previous = $env:CARGO_PROFILE_DEV_DEBUG
Push-Location $repo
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

if ($Test) {
    $lib = "$repo\target\debug"
    $runner = "$out\bootstrap-test.exe"
    rustc --edition 2024 --test "$root\tests\bootstrap.rs" --extern "loom_page=$lib\libloom_page.rlib" -L "dependency=$lib\deps" -o $runner
    if ($LASTEXITCODE) { throw 'Runtime test build failed.' }
    & $runner
    if ($LASTEXITCODE) { throw 'Runtime test failed.' }
}
