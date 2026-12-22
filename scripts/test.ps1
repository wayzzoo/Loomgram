$ErrorActionPreference = 'Stop'
& "$PSScriptRoot\build.ps1"
$root = Split-Path $PSScriptRoot -Parent
$lib = "$root\external\loom-rs\target\debug"
$test = "$root\artifacts\bootstrap-test.exe"
rustc --edition 2024 --test "$root\tests\bootstrap.rs" --extern "loom_page=$lib\libloom_page.rlib" -L "dependency=$lib\deps" -o $test
if ($LASTEXITCODE) { throw 'Runtime test build failed.' }
& $test
if ($LASTEXITCODE) { throw 'Runtime test failed.' }
