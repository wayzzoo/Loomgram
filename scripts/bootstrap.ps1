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
